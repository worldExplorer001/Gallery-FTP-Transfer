using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace GalleryFtpTransfer
{
    internal sealed class FtpException : Exception
    {
        public readonly int Code;

        public FtpException(string message, int code)
            : base(message)
        {
            Code = code;
        }
    }

    internal sealed class FtpReply
    {
        public int Code;
        public string Message;
    }

    internal sealed class FtpClient : IDisposable
    {
        private const int DefaultConnectTimeoutMs = 8000;
        private const int ControlReadTimeoutMs = 15000;
        private const int DataReadTimeoutMs = 120000;
        private readonly object _sync = new object();
        private TcpClient _control;
        private NetworkStream _controlStream;
        private TcpClient _data;
        private Encoding _encoding = new UTF8Encoding(false);
        private volatile bool _cancelled;
        private bool _loggedIn;

        public readonly string Host;
        public readonly int Port;
        public readonly string UserName;
        public readonly string Password;
        public string ServerSystem = "";
        public string ServerFeatures = "";
        public string ServerGreeting = "";

        public bool IsConnected
        {
            get
            {
                try
                {
                    return _loggedIn && _control != null && _control.Connected;
                }
                catch
                {
                    return false;
                }
            }
        }

        public FtpClient(string host, int port, string userName, string password)
        {
            Host = host;
            Port = port;
            UserName = userName == null ? "" : userName;
            Password = password == null ? "" : password;
        }

        public void Connect()
        {
            lock (_sync)
            {
                if (_loggedIn)
                {
                    return;
                }
                _cancelled = false;
                _control = ConnectTcp(Host, Port, DefaultConnectTimeoutMs);
                _control.ReceiveTimeout = ControlReadTimeoutMs;
                _control.SendTimeout = ControlReadTimeoutMs;
                _controlStream = _control.GetStream();

                FtpReply greeting = ReadReply();
                Require(greeting, new int[] { 220 }, "FTP 服务未正常响应");
                ServerGreeting = greeting.Message;

                FtpReply utf8Reply = SendCommand("OPTS UTF8 ON");
                if (utf8Reply.Code >= 200 && utf8Reply.Code < 300)
                {
                    _encoding = new UTF8Encoding(false);
                }
                else
                {
                    try
                    {
                        _encoding = Encoding.GetEncoding(936);
                    }
                    catch
                    {
                        _encoding = Encoding.UTF8;
                    }
                }

                FtpReply syst = SendCommand("SYST");
                if (syst.Code >= 200 && syst.Code < 300)
                {
                    ServerSystem = syst.Message;
                }

                FtpReply features = SendCommand("FEAT");
                if (features.Code >= 200 && features.Code < 300)
                {
                    ServerFeatures = features.Message;
                }

                string user = UserName.Length == 0 ? "anonymous" : UserName;
                FtpReply userReply = SendCommand("USER " + user);
                if (userReply.Code == 331 || userReply.Code == 332)
                {
                    FtpReply passReply = SendCommand("PASS " + Password);
                    Require(passReply, new int[] { 202, 230 }, "账号或密码不正确");
                }
                else if (userReply.Code == 202 || userReply.Code == 230)
                {
                    // Anonymous login without a password.
                }
                else
                {
                    Require(userReply, new int[] { 202, 230, 331, 332 }, "FTP 登录被拒绝");
                }

                FtpReply type = SendCommand("TYPE I");
                Require(type, new int[] { 200, 201, 202, 250 }, "无法切换 FTP 二进制模式");
                _loggedIn = true;
            }
        }

        public IList<RemoteEntry> ListDirectory(string remoteDirectory)
        {
            lock (_sync)
            {
                EnsureConnected();
                string normalized = NormalizeAbsolutePath(remoteDirectory);
                FtpReply cwd = SendCommand("CWD " + normalized);
                Require(cwd, new int[] { 200, 250, 257 }, "无法进入手机目录：" + normalized);

                string listText;
                try
                {
                    listText = OpenDataTransferAndReadText("LIST", DataReadTimeoutMs);
                }
                catch (FtpException)
                {
                    // A few minimal servers do not accept a bare LIST after CWD.
                    listText = OpenDataTransferAndReadText("LIST -a", DataReadTimeoutMs);
                }

                return ParseList(listText, normalized);
            }
        }

        public string TryReadSmallTextFile(string remotePath, int maximumBytes)
        {
            lock (_sync)
            {
                EnsureConnected();
                TcpClient dataClient = null;
                try
                {
                    int dataPort;
                    string passiveHost;
                    EnterPassive(out passiveHost, out dataPort);
                    dataClient = ConnectTcp(passiveHost, dataPort, DefaultConnectTimeoutMs);
                    dataClient.ReceiveTimeout = DataReadTimeoutMs;
                    _data = dataClient;

                    WriteLine("RETR " + NormalizeAbsolutePath(remotePath));
                    FtpReply preliminary = ReadReply();
                    if (preliminary.Code != 125 && preliminary.Code != 150)
                    {
                        return null;
                    }

                    MemoryStream memory = new MemoryStream();
                    NetworkStream stream = dataClient.GetStream();
                    byte[] buffer = new byte[4096];
                    int total = 0;
                    while (total < maximumBytes)
                    {
                        ThrowIfCancelled();
                        int count = stream.Read(buffer, 0, Math.Min(buffer.Length, maximumBytes - total));
                        if (count <= 0)
                        {
                            break;
                        }
                        memory.Write(buffer, 0, count);
                        total += count;
                    }

                    CloseDataClient();
                    FtpReply completion = ReadReply();
                    if (completion.Code >= 400)
                    {
                        return null;
                    }
                    byte[] bytes = memory.ToArray();
                    return _encoding.GetString(bytes).TrimStart('\uFEFF');
                }
                catch
                {
                    return null;
                }
                finally
                {
                    if (_data != null)
                    {
                        SafeCloseData();
                    }
                }
            }
        }

        public void DownloadFile(string remotePath, string localPath)
        {
            DownloadFile(remotePath, localPath, null);
        }

        public long DownloadFile(
            string remotePath,
            string localPath,
            Action<TransferMeter> progress)
        {
            lock (_sync)
            {
                EnsureConnected();
                TcpClient dataClient = null;
                try
                {
                    int dataPort;
                    string passiveHost;
                    EnterPassive(out passiveHost, out dataPort);
                    dataClient = ConnectTcp(passiveHost, dataPort, DefaultConnectTimeoutMs);
                    dataClient.ReceiveTimeout = DataReadTimeoutMs;
                    _data = dataClient;

                    WriteLine("RETR " + NormalizeAbsolutePath(remotePath));
                    FtpReply preliminary = ReadReply();
                    Require(preliminary, new int[] { 125, 150 }, "手机拒绝读取文件");

                    using (FileStream output = new FileStream(
                        localPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536))
                    {
                        Stopwatch overall = Stopwatch.StartNew();
                        Stopwatch operation = new Stopwatch();
                        Stopwatch reportTimer = Stopwatch.StartNew();
                        double readMilliseconds = 0;
                        double writeMilliseconds = 0;
                        long fileBytes = 0;
                        NetworkStream input = dataClient.GetStream();
                        byte[] buffer = new byte[65536];
                        while (true)
                        {
                            ThrowIfCancelled();
                            operation.Restart();
                            int count = input.Read(buffer, 0, buffer.Length);
                            operation.Stop();
                            readMilliseconds += operation.Elapsed.TotalMilliseconds;
                            if (count <= 0)
                            {
                                break;
                            }
                            operation.Restart();
                            output.Write(buffer, 0, count);
                            output.Flush();
                            operation.Stop();
                            writeMilliseconds += operation.Elapsed.TotalMilliseconds;
                            fileBytes += count;
                            if (progress != null && reportTimer.ElapsedMilliseconds >= 180)
                            {
                                reportTimer.Restart();
                                progress(BuildMeter(
                                    fileBytes,
                                    -1,
                                    readMilliseconds,
                                    writeMilliseconds,
                                    overall.Elapsed.TotalMilliseconds));
                            }
                        }
                        if (progress != null)
                        {
                            progress(BuildMeter(
                                fileBytes,
                                -1,
                                readMilliseconds,
                                writeMilliseconds,
                                overall.Elapsed.TotalMilliseconds));
                        }
                    }

                    CloseDataClient();
                    FtpReply completion = ReadReply();
                    if (completion.Code >= 400)
                    {
                        throw new FtpException(completion.Message, completion.Code);
                    }
                    return new FileInfo(localPath).Length;
                }
                finally
                {
                    if (_data != null)
                    {
                        SafeCloseData();
                    }
                }
            }
        }

        private static TransferMeter BuildMeter(
            long bytes,
            long expectedBytes,
            double readMilliseconds,
            double writeMilliseconds,
            double overallMilliseconds)
        {
            return new TransferMeter
            {
                FileBytes = bytes,
                ExpectedBytes = expectedBytes,
                ReadBytesPerSecond = Rate(bytes, readMilliseconds),
                WriteBytesPerSecond = Rate(bytes, writeMilliseconds),
                TransferBytesPerSecond = Rate(bytes, overallMilliseconds)
            };
        }

        private static double Rate(long bytes, double milliseconds)
        {
            return milliseconds <= 0 ? 0 : bytes / (milliseconds / 1000.0);
        }

        public void DeleteFile(string remotePath)
        {
            lock (_sync)
            {
                EnsureConnected();
                FtpReply reply = SendCommand("DELE " + NormalizeAbsolutePath(remotePath));
                Require(reply, new int[] { 200, 202, 250 }, "手机未能删除原文件");
            }
        }

        public void Cancel()
        {
            _cancelled = true;
            try
            {
                if (_data != null)
                {
                    _data.Close();
                }
            }
            catch
            {
            }
            try
            {
                if (_control != null)
                {
                    _control.Close();
                }
            }
            catch
            {
            }
        }

        private void EnterPassive(out string passiveHost, out int passivePort)
        {
            FtpReply reply = SendCommand("PASV");
            Require(reply, new int[] { 227 }, "手机不支持被动数据连接");
            Match match = Regex.Match(
                reply.Message,
                @"(\d{1,3}),\s*(\d{1,3}),\s*(\d{1,3}),\s*(\d{1,3}),\s*(\d{1,3}),\s*(\d{1,3})");
            if (!match.Success)
            {
                throw new FtpException("无法解析 FTP 被动模式端口：" + reply.Message, 227);
            }
            int a = Int32.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            int b = Int32.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            int c = Int32.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
            int d = Int32.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture);
            int p1 = Int32.Parse(match.Groups[5].Value, CultureInfo.InvariantCulture);
            int p2 = Int32.Parse(match.Groups[6].Value, CultureInfo.InvariantCulture);
            passiveHost = String.Format(CultureInfo.InvariantCulture, "{0}.{1}.{2}.{3}", a, b, c, d);
            passivePort = p1 * 256 + p2;
            if (passiveHost == "0.0.0.0" || passiveHost.StartsWith("127."))
            {
                passiveHost = Host;
            }
        }

        private string OpenDataTransferAndReadText(string command, int timeoutMs)
        {
            TcpClient dataClient = null;
            try
            {
                int dataPort;
                string passiveHost;
                EnterPassive(out passiveHost, out dataPort);
                dataClient = ConnectTcp(passiveHost, dataPort, DefaultConnectTimeoutMs);
                dataClient.ReceiveTimeout = timeoutMs;
                _data = dataClient;

                WriteLine(command);
                FtpReply preliminary = ReadReply();
                Require(preliminary, new int[] { 125, 150 }, "手机拒绝列出目录");

                MemoryStream memory = new MemoryStream();
                NetworkStream stream = dataClient.GetStream();
                byte[] buffer = new byte[16384];
                while (true)
                {
                    ThrowIfCancelled();
                    int count = stream.Read(buffer, 0, buffer.Length);
                    if (count <= 0)
                    {
                        break;
                    }
                    memory.Write(buffer, 0, count);
                }

                CloseDataClient();
                FtpReply completion = ReadReply();
                if (completion.Code >= 400)
                {
                    throw new FtpException(completion.Message, completion.Code);
                }
                return DecodeListBytes(memory.ToArray());
            }
            finally
            {
                if (_data != null)
                {
                    SafeCloseData();
                }
                else if (dataClient != null)
                {
                    try
                    {
                        dataClient.Close();
                    }
                    catch
                    {
                    }
                }
            }
        }

        private string DecodeListBytes(byte[] bytes)
        {
            if (bytes.Length == 0)
            {
                return "";
            }
            try
            {
                UTF8Encoding strictUtf8 = new UTF8Encoding(false, true);
                return strictUtf8.GetString(bytes);
            }
            catch
            {
                try
                {
                    _encoding = Encoding.GetEncoding(936);
                    return _encoding.GetString(bytes);
                }
                catch
                {
                    return Encoding.UTF8.GetString(bytes);
                }
            }
        }

        private IList<RemoteEntry> ParseList(string text, string parentPath)
        {
            List<RemoteEntry> entries = new List<RemoteEntry>();
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            foreach (string rawLine in lines)
            {
                string line = rawLine.TrimEnd();
                if (line.Length == 0 || line.StartsWith("total ", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                RemoteEntry entry = ParseUnixLine(line, parentPath);
                if (entry == null)
                {
                    entry = ParseDosLine(line, parentPath);
                }
                if (entry != null && entry.Name != "." && entry.Name != "..")
                {
                    entries.Add(entry);
                }
            }
            return entries;
        }

        private RemoteEntry ParseUnixLine(string line, string parentPath)
        {
            Match match = Regex.Match(
                line,
                @"^\s*([bcdlps-][rwxStTs-]{9})[+@.]?\s+\d+\s+(\S+)\s+(\S+)\s+(\d+)\s+([A-Za-z]{3})\s+(\d{1,2})\s+(\d{4}|\d{1,2}:\d{2})\s+(.+)$");
            if (!match.Success)
            {
                return null;
            }

            string permissions = match.Groups[1].Value;
            string name = match.Groups[8].Value.Trim();
            bool isLink = permissions[0] == 'l';
            if (isLink)
            {
                int arrow = name.IndexOf(" -> ", StringComparison.Ordinal);
                if (arrow >= 0)
                {
                    name = name.Substring(0, arrow);
                }
            }

            long size;
            if (!Int64.TryParse(
                match.Groups[4].Value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out size))
            {
                size = -1;
            }

            return new RemoteEntry
            {
                Name = name,
                FullPath = CombineAbsolute(parentPath, name),
                Size = size,
                Modified = ParseUnixDate(
                    match.Groups[5].Value,
                    match.Groups[6].Value,
                    match.Groups[7].Value),
                IsDirectory = permissions[0] == 'd',
                IsLink = isLink
            };
        }

        private RemoteEntry ParseDosLine(string line, string parentPath)
        {
            Match match = Regex.Match(
                line,
                @"^\s*(\d{2})-(\d{2})-(\d{2}|\d{4})\s+(\d{1,2}:\d{2}\s*[AP]M)\s+(<DIR>|\d+)\s+(.+)$",
                RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                return null;
            }

            DateTime modified = DateTime.MinValue;
            try
            {
                string yearText = match.Groups[3].Value;
                int year = Int32.Parse(yearText, CultureInfo.InvariantCulture);
                if (yearText.Length == 2)
                {
                    year += 2000;
                }
                DateTime parsed = DateTime.ParseExact(
                    String.Format(
                        CultureInfo.InvariantCulture,
                        "{0}-{1}-{2} {3}",
                        year,
                        match.Groups[1].Value,
                        match.Groups[2].Value,
                        match.Groups[4].Value.Replace(" ", "")),
                    "yyyy-MM-dd h:mmtt",
                    CultureInfo.InvariantCulture);
                modified = parsed;
            }
            catch
            {
            }

            bool isDirectory = match.Groups[5].Value.Equals("<DIR>", StringComparison.OrdinalIgnoreCase);
            long size = -1;
            if (!isDirectory)
            {
                Int64.TryParse(
                    match.Groups[5].Value,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out size);
            }
            string name = match.Groups[6].Value.Trim();
            return new RemoteEntry
            {
                Name = name,
                FullPath = CombineAbsolute(parentPath, name),
                Size = size,
                Modified = modified,
                IsDirectory = isDirectory,
                IsLink = false
            };
        }

        private static DateTime ParseUnixDate(string monthText, string dayText, string yearOrTime)
        {
            DateTime now = DateTime.Now;
            try
            {
                DateTime month = DateTime.ParseExact(
                    monthText,
                    "MMM",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AllowWhiteSpaces);
                int day = Int32.Parse(dayText, CultureInfo.InvariantCulture);
                if (yearOrTime.Contains(":"))
                {
                    TimeSpan time = TimeSpan.ParseExact(
                        yearOrTime,
                        new string[] { @"h\:mm", @"hh\:mm" },
                        CultureInfo.InvariantCulture);
                    DateTime result = new DateTime(now.Year, month.Month, day)
                        .AddHours(time.Hours)
                        .AddMinutes(time.Minutes);
                    if (result > now.AddDays(1))
                    {
                        result = result.AddYears(-1);
                    }
                    return result;
                }
                int year = Int32.Parse(yearOrTime, CultureInfo.InvariantCulture);
                return new DateTime(year, month.Month, day);
            }
            catch
            {
                return DateTime.MinValue;
            }
        }

        private FtpReply SendCommand(string command)
        {
            EnsureConnected();
            WriteLine(command);
            return ReadReply();
        }

        private void WriteLine(string command)
        {
            if (command.IndexOf('\r') >= 0 || command.IndexOf('\n') >= 0)
            {
                throw new InvalidOperationException("FTP 命令不能包含换行符");
            }
            byte[] payload = _encoding.GetBytes(command + "\r\n");
            _controlStream.Write(payload, 0, payload.Length);
            _controlStream.Flush();
        }

        private FtpReply ReadReply()
        {
            List<string> lines = new List<string>();
            int expectedCode = -1;
            while (true)
            {
                ThrowIfCancelled();
                string line = ReadControlLine();
                if (line == null)
                {
                    throw new IOException("手机提前关闭了 FTP 连接");
                }
                lines.Add(line);
                if (line.Length >= 3 &&
                    Char.IsDigit(line[0]) &&
                    Char.IsDigit(line[1]) &&
                    Char.IsDigit(line[2]))
                {
                    int code = Int32.Parse(line.Substring(0, 3), CultureInfo.InvariantCulture);
                    if (expectedCode < 0)
                    {
                        expectedCode = code;
                    }
                    if (line.Length == 3 ||
                        (line.Length >= 4 && line[3] == ' ' && code == expectedCode))
                    {
                        return new FtpReply
                        {
                            Code = expectedCode,
                            Message = String.Join("\n", lines.ToArray())
                        };
                    }
                }
            }
        }

        private string ReadControlLine()
        {
            MemoryStream bytes = new MemoryStream();
            while (true)
            {
                int value = _controlStream.ReadByte();
                if (value < 0)
                {
                    return bytes.Length == 0 ? null : _encoding.GetString(bytes.ToArray());
                }
                if (value == '\n')
                {
                    break;
                }
                if (value != '\r')
                {
                    bytes.WriteByte((byte)value);
                }
            }
            return _encoding.GetString(bytes.ToArray());
        }

        private void EnsureConnected()
        {
            ThrowIfCancelled();
            if (_control == null || _controlStream == null)
            {
                throw new IOException("FTP 连接尚未建立");
            }
        }

        private void ThrowIfCancelled()
        {
            if (_cancelled)
            {
                throw new OperationCanceledException("操作已取消");
            }
        }

        private void CloseDataClient()
        {
            try
            {
                if (_data != null)
                {
                    _data.Close();
                }
            }
            catch
            {
            }
            _data = null;
        }

        private void SafeCloseData()
        {
            try
            {
                if (_data != null)
                {
                    _data.Close();
                }
            }
            catch
            {
            }
            _data = null;
        }

        private static TcpClient ConnectTcp(string host, int port, int timeoutMs)
        {
            TcpClient client = new TcpClient();
            IAsyncResult result = client.BeginConnect(host, port, null, null);
            if (!result.AsyncWaitHandle.WaitOne(timeoutMs) || !client.Connected)
            {
                try
                {
                    client.Close();
                }
                catch
                {
                }
                throw new SocketException((int)SocketError.TimedOut);
            }
            client.EndConnect(result);
            client.NoDelay = true;
            return client;
        }

        private static void Require(FtpReply reply, int[] allowed, string prefix)
        {
            if (allowed.Contains(reply.Code))
            {
                return;
            }
            string message = prefix + "（FTP " + reply.Code + "）";
            throw new FtpException(message + "\n" + reply.Message, reply.Code);
        }

        private static string NormalizeAbsolutePath(string path)
        {
            if (String.IsNullOrWhiteSpace(path))
            {
                return "/";
            }
            string normalized = path.Replace('\\', '/');
            if (!normalized.StartsWith("/", StringComparison.Ordinal))
            {
                normalized = "/" + normalized;
            }
            List<string> parts = new List<string>();
            foreach (string part in normalized.Split('/'))
            {
                if (part.Length == 0 || part == ".")
                {
                    continue;
                }
                if (part == "..")
                {
                    if (parts.Count > 0)
                    {
                        parts.RemoveAt(parts.Count - 1);
                    }
                    continue;
                }
                parts.Add(part);
            }
            return "/" + String.Join("/", parts.ToArray());
        }

        private static string CombineAbsolute(string parent, string name)
        {
            string cleanName = name.Replace('\\', '/').Trim('/');
            return NormalizeAbsolutePath(parent + "/" + cleanName);
        }

        public void Dispose()
        {
            try
            {
                if (_loggedIn && _controlStream != null)
                {
                    WriteLine("QUIT");
                }
            }
            catch
            {
            }
            try
            {
                if (_data != null)
                {
                    _data.Close();
                }
            }
            catch
            {
            }
            try
            {
                if (_control != null)
                {
                    _control.Close();
                }
            }
            catch
            {
            }
            _control = null;
            _controlStream = null;
            _loggedIn = false;
        }
    }
}
