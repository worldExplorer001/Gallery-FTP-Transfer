using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace GalleryFtpTransfer
{
    internal sealed class AutomationOptions
    {
        public string Host = "";
        public string Port = "auto";
        public string User = "";
        public string Password = "";
        public string Destination = "";
        public string Operation = "copy";
        public string ConflictPolicy = "自动重命名";
        public string ResultJson = "";
        public string StatusJson = "";
        public string ReportDirectory = "";
        public bool Silent;
        public bool Confirmed;
        public bool AutoStart;
        public bool Prefill;
        public bool SelectAll;
        public readonly List<string> Folders = new List<string>();
        public readonly List<string> Types = new List<string>();

        public bool Move
        {
            get { return Operation.Equals("move", StringComparison.OrdinalIgnoreCase); }
        }

        public static AutomationOptions Parse(string[] args, out string error)
        {
            error = null;
            AutomationOptions options = new AutomationOptions();
            for (int index = 0; index < args.Length; index++)
            {
                string key = args[index];
                if (key == "--host" || key == "--ip")
                {
                    options.Host = NextValue(args, ref index);
                }
                else if (key == "--port")
                {
                    options.Port = NextValue(args, ref index);
                }
                else if (key == "--user" || key == "--account")
                {
                    options.User = NextValue(args, ref index);
                }
                else if (key == "--password")
                {
                    options.Password = NextValue(args, ref index);
                }
                else if (key == "--destination")
                {
                    options.Destination = NextValue(args, ref index);
                }
                else if (key == "--operation")
                {
                    options.Operation = NextValue(args, ref index);
                }
                else if (key == "--folders")
                {
                    string value = NextValue(args, ref index);
                    foreach (string folder in value.Split(new char[] { ',', ';' }))
                    {
                        string normalized = NormalizeFolder(folder);
                        if (normalized.Length > 0 && !options.Folders.Contains(normalized))
                        {
                            options.Folders.Add(normalized);
                        }
                    }
                }
                else if (key == "--types")
                {
                    string value = NextValue(args, ref index);
                    foreach (string type in value.Split(new char[] { ',', ';' }))
                    {
                        string trimmed = (type ?? "").Trim();
                        if (trimmed.Length > 0 && !options.Types.Contains(trimmed))
                        {
                            options.Types.Add(trimmed);
                        }
                    }
                }
                else if (key == "--result-json")
                {
                    options.ResultJson = NextValue(args, ref index);
                }
                else if (key == "--status-json")
                {
                    options.StatusJson = NextValue(args, ref index);
                }
                else if (key == "--report-dir")
                {
                    options.ReportDirectory = NextValue(args, ref index);
                }
                else if (key == "--silent")
                {
                    options.Silent = true;
                }
                else if (key == "--yes")
                {
                    options.Confirmed = true;
                }
                else if (key == "--auto")
                {
                    options.AutoStart = true;
                }
                else if (key == "--prefill")
                {
                    options.Prefill = true;
                }
                else if (key == "--all")
                {
                    options.Folders.Clear();
                    options.SelectAll = true;
                }
                else if (key == "--overwrite")
                {
                    options.ConflictPolicy = "覆盖";
                }
                else if (key == "--skip")
                {
                    options.ConflictPolicy = "跳过";
                }
                else if (key == "--auto-rename")
                {
                    options.ConflictPolicy = "自动重命名";
                }
            }

            if (String.IsNullOrWhiteSpace(options.Host))
            {
                error = "缺少 --host";
                return options;
            }
            if (options.Host.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase))
            {
                Uri uri;
                if (!Uri.TryCreate(options.Host, UriKind.Absolute, out uri))
                {
                    error = "--host 的 FTP 地址格式不正确";
                    return options;
                }
                options.Host = uri.Host;
                if (options.Port.Equals("auto", StringComparison.OrdinalIgnoreCase) &&
                    !uri.IsDefaultPort)
                {
                    options.Port = uri.Port.ToString(CultureInfo.InvariantCulture);
                }
            }
            else if (options.Port.Equals("auto", StringComparison.OrdinalIgnoreCase) &&
                options.Host.Count(character => character == ':') == 1)
            {
                string[] hostParts = options.Host.Split(':');
                int embeddedPort;
                if (Int32.TryParse(hostParts[1], out embeddedPort) &&
                    embeddedPort > 0 &&
                    embeddedPort <= 65535)
                {
                    options.Host = hostParts[0];
                    options.Port = embeddedPort.ToString(CultureInfo.InvariantCulture);
                }
            }
            if (String.IsNullOrWhiteSpace(options.Destination))
            {
                error = "缺少 --destination";
                return options;
            }
            if (!options.Operation.Equals("copy", StringComparison.OrdinalIgnoreCase) &&
                !options.Operation.Equals("move", StringComparison.OrdinalIgnoreCase))
            {
                error = "--operation 只能是 copy 或 move";
                return options;
            }
            if (options.Move && !options.Confirmed && !options.Prefill)
            {
                error = "自动移动会删除手机文件，必须额外传入 --yes";
                return options;
            }
            if (String.IsNullOrWhiteSpace(options.ResultJson))
            {
                options.ResultJson = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GalleryFTPTransfer",
                    "last-automation-result.json");
            }
            if (String.IsNullOrWhiteSpace(options.StatusJson))
            {
                options.StatusJson = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GalleryFTPTransfer",
                    "automation-progress.json");
            }
            if (String.IsNullOrWhiteSpace(options.ReportDirectory))
            {
                options.ReportDirectory = ReportWriter.DefaultDirectory();
            }
            return options;
        }

        public static int[] ParsePorts(string portText)
        {
            int port;
            if (!String.IsNullOrWhiteSpace(portText) &&
                !portText.Equals("auto", StringComparison.OrdinalIgnoreCase) &&
                Int32.TryParse(portText, NumberStyles.Integer, CultureInfo.InvariantCulture, out port) &&
                port > 0 && port <= 65535)
            {
                return new int[] { port };
            }
            return new int[] { 2121, 21 };
        }

        private static string NextValue(string[] args, ref int index)
        {
            if (index + 1 >= args.Length)
            {
                return "";
            }
            index++;
            return args[index] ?? "";
        }

        private static string NormalizeFolder(string folder)
        {
            string value = (folder ?? "").Trim().Replace('\\', '/');
            if (value.Length == 0)
            {
                return "";
            }
            if (!value.StartsWith("/", StringComparison.Ordinal))
            {
                value = "/" + value;
            }
            value = value.TrimEnd('/');
            return value.Length == 0 ? "/" : value;
        }
    }
}
