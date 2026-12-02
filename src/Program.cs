using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace GalleryFtpTransfer
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                HandleUnexpectedException(e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                Exception exception = e.ExceptionObject as Exception;
                HandleUnexpectedException(exception ?? new Exception("未知运行错误"));
            };

            if (args.Length > 0 && args[0] == "--scan-json")
            {
                RunHeadlessScan(args);
                return;
            }
            if (args.Length > 0 && args[0] == "--download-json")
            {
                RunHeadlessDownload(args);
                return;
            }
            if (args.Length > 0 && args[0] == "--copy-all-json")
            {
                RunHeadlessCopyAll(args);
                return;
            }
            if (args.Length > 0 && args[0] == "--report-json")
            {
                RunHeadlessReport(args);
                return;
            }
            if (args.Length > 0 && args[0] == "--ui-integration")
            {
                RunUiIntegration(args);
                return;
            }
            if (args.Length > 0 &&
                (args[0] == "--automation" || args[0] == "--prefill"))
            {
                RunAutomationEntry(args);
                return;
            }
            if (args.Length > 0 && args[0] == "--notice-window")
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                MainForm noticeForm = new MainForm();
                noticeForm.Shown += delegate
                {
                    System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 350 };
                    timer.Tick += delegate
                    {
                        timer.Stop();
                        timer.Dispose();
                        noticeForm.AutomationShowNotification(
                            "扫描结果",
                            "扫描完成：11 个文件夹，8 个媒体文件。可继续在窗口内勾选文件夹或文件进行操作。");
                    };
                    timer.Start();
                };
                Application.Run(noticeForm);
                return;
            }
            if (args.Length > 1 && args[0] == "--snapshot")
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (MainForm form = new MainForm())
                {
                    form.Show();
                    bool showNotice = false;
                    if (args.Length > 2 &&
                        args[2].Equals("light", StringComparison.OrdinalIgnoreCase))
                    {
                        form.AutomationSetTheme(false);
                    }
                    else if (args.Length > 2 &&
                        args[2].Equals("notice", StringComparison.OrdinalIgnoreCase))
                    {
                        showNotice = true;
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        Application.DoEvents();
                        Thread.Sleep(40);
                    }
                    if (showNotice)
                    {
                        form.AutomationShowNotification(
                            "扫描通知",
                            "已扫描 218 个文件夹，发现 6547 个文件。当前仍可继续勾选文件夹或文件进行操作。");
                        File.WriteAllText(args[1] + ".state.txt", form.AutomationNotificationState);
                    }
                    for (int i = 0; i < 12; i++)
                    {
                        Application.DoEvents();
                        Thread.Sleep(50);
                    }
                    using (System.Drawing.Bitmap bitmap =
                        new System.Drawing.Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(bitmap, new System.Drawing.Rectangle(
                            0, 0, form.Width, form.Height));
                        bitmap.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                    }
                    form.Close();
                }
                return;
            }
            if (args.Length > 1 && args[0] == "--automation-snapshot")
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (AutomationDialog form = new AutomationDialog(
                    new ConnectionSpec
                    {
                        Host = "192.168.1.100",
                        Port = 2121,
                        User = "demo",
                        Password = "demo"
                    },
                    @"D:\PhoneBackup",
                    true))
                {
                    form.Show();
                    for (int i = 0; i < 12; i++)
                    {
                        Application.DoEvents();
                        Thread.Sleep(50);
                    }
                    using (System.Drawing.Bitmap bitmap =
                        new System.Drawing.Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(
                            bitmap,
                            new System.Drawing.Rectangle(0, 0, form.Width, form.Height));
                        bitmap.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                    }
                    form.Close();
                }
                return;
            }
            if (args.Length > 1 && args[0] == "--notification-snapshot")
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                bool dark = args.Length < 3 ||
                    !args[2].Equals("light", StringComparison.OrdinalIgnoreCase);
                using (ThemedMessageBoxForm form = ThemedMessageBoxForm.CreatePreview(
                    "示例通知：复制已完成，共 128 个文件。\r\n读取 12.4 MB/s · 传输 9.8 MB/s · 写入 85.1 MB/s。",
                    "传输结果",
                    dark))
                {
                    form.Show();
                    for (int i = 0; i < 12; i++)
                    {
                        Application.DoEvents();
                        Thread.Sleep(50);
                    }
                    using (System.Drawing.Bitmap bitmap =
                        new System.Drawing.Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(
                            bitmap,
                            new System.Drawing.Rectangle(0, 0, form.Width, form.Height));
                        bitmap.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                    }
                    form.Close();
                }
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }

        private static void HandleUnexpectedException(Exception exception)
        {
            string logPath = "";
            try
            {
                string directory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GalleryFTPTransfer");
                Directory.CreateDirectory(directory);
                logPath = Path.Combine(directory, "ui-crash.log");
                File.AppendAllText(
                    logPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) +
                    Environment.NewLine + exception + Environment.NewLine + Environment.NewLine,
                    new UTF8Encoding(true));
            }
            catch
            {
            }
            try
            {
                MessageBox.Show(
                    "程序遇到未预期错误，当前任务已停止。\n\n" +
                    "已完成文件会保留，未完成临时文件会在任务退出时清理。\n" +
                    "错误详情已写入：" + (String.IsNullOrWhiteSpace(logPath) ? "程序日志" : logPath) +
                    "\n\n" + exception.Message,
                    "程序错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch
            {
            }
            Application.Exit();
        }

        private static void RunHeadlessScan(string[] args)
        {
            if (args.Length < 6)
            {
                WriteHeadlessResult(args.Length > 5 ? args[5] : null,
                    "{\"ok\":false,\"error\":\"参数不足\"}");
                return;
            }

            string host = args[1];
            int port = Int32.Parse(args[2], CultureInfo.InvariantCulture);
            string user = args[3];
            string password = args[4];
            string outputPath = args[5];

            try
            {
                using (FtpClient client = new FtpClient(host, port, user, password))
                {
                    client.Connect();
                    DeviceInfo info = PhoneScanner.DetectDevice(client);
                    List<MediaItem> items = PhoneScanner.ScanAll(
                        client,
                        delegate { },
                        delegate { return false; });
                    StringBuilder json = new StringBuilder();
                    json.Append("{\"ok\":true");
                    json.Append(",\"model\":\"").Append(EscapeJson(info.Model)).Append("\"");
                    json.Append(",\"android\":\"").Append(EscapeJson(info.AndroidVersion)).Append("\"");
                    json.Append(",\"count\":").Append(items.Count.ToString(CultureInfo.InvariantCulture));
                    json.Append(",\"items\":[");
                    for (int i = 0; i < items.Count; i++)
                    {
                        if (i > 0)
                        {
                            json.Append(',');
                        }
                        MediaItem item = items[i];
                        json.Append("{\"name\":\"").Append(EscapeJson(item.Name)).Append("\"");
                        json.Append(",\"path\":\"").Append(EscapeJson(item.RemotePath)).Append("\"");
                        json.Append(",\"album\":\"").Append(EscapeJson(item.Album)).Append("\"");
                        json.Append(",\"category\":\"").Append(EscapeJson(item.Category)).Append("\"");
                        json.Append(",\"size\":").Append(item.Size.ToString(CultureInfo.InvariantCulture));
                        json.Append('}');
                    }
                    json.Append("]}");
                    WriteHeadlessResult(outputPath, json.ToString());
                }
            }
            catch (Exception ex)
            {
                WriteHeadlessResult(
                    outputPath,
                    "{\"ok\":false,\"error\":\"" + EscapeJson(ex.Message) + "\"}");
            }
        }

        private static void RunAutomationEntry(string[] args)
        {
            string error;
            AutomationOptions options = AutomationOptions.Parse(args, out error);
            if (!String.IsNullOrWhiteSpace(error))
            {
                string path = String.IsNullOrWhiteSpace(options.ResultJson)
                    ? Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "GalleryFTPTransfer",
                        "last-automation-result.json")
                    : options.ResultJson;
                WriteHeadlessResult(
                    path,
                    "{\"ok\":false,\"error\":\"" + EscapeJson(error) + "\"}");
                Environment.ExitCode = 2;
                return;
            }
            if (options.Prefill)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                MainForm form = new MainForm();
                form.ApplyAutomationPrefill(options);
                Application.Run(form);
                return;
            }

            try
            {
                Directory.CreateDirectory(options.Destination);
                WriteAutomationStatus(options, "connecting", 0, 0, 0, 0, 0, 0, 0, "");
                FtpClient client = null;
                int resolvedPort = 0;
                List<string> failures = new List<string>();
                foreach (int port in AutomationOptions.ParsePorts(options.Port))
                {
                    FtpClient candidate = new FtpClient(
                        options.Host,
                        port,
                        options.User,
                        options.Password);
                    try
                    {
                        candidate.Connect();
                        client = candidate;
                        resolvedPort = port;
                        break;
                    }
                    catch (Exception ex)
                    {
                        failures.Add(port + "：" + ex.Message);
                        candidate.Dispose();
                    }
                }
                if (client == null)
                {
                    throw new IOException(
                        "无法连接手机 FTP。\n" + String.Join("\n", failures.ToArray()));
                }

                using (client)
                {
                    WriteAutomationStatus(options, "scanning", 0, 0, 0, 0, 0, 0, 0, "");
                    DateTime lastScanStatus = DateTime.MinValue;
                    ScanReport report = PhoneScanner.ScanIncremental(
                        client,
                        new string[0],
                        new ScanCallbacks
                        {
                            Progress = delegate(ScanProgress progress)
                            {
                                if ((DateTime.Now - lastScanStatus).TotalMilliseconds < 300)
                                {
                                    return;
                                }
                                lastScanStatus = DateTime.Now;
                                WriteAutomationStatus(
                                    options,
                                    "scanning",
                                    progress.FolderCount,
                                    0,
                                    progress.FolderCount,
                                    0,
                                    0,
                                    0,
                                    0,
                                    progress.ErrorCount == 0
                                        ? progress.CurrentFolder
                                        : progress.CurrentFolder + " · 读取错误 " + progress.ErrorCount);
                            }
                        },
                        delegate { return false; });
                    ReportPaths reportPaths = ReportWriter.Save(report, options.ReportDirectory);
                    List<MediaItem> selected = report.Media
                        .Where(item => options.Folders.Count == 0 ||
                            options.Folders.Any(folder =>
                                item.RemotePath.Equals(folder, StringComparison.OrdinalIgnoreCase) ||
                                item.RemotePath.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase)))
                        .Where(item => options.Types.Count == 0 ||
                            options.Types.Contains(item.Category))
                        .ToList();
                    if (selected.Count == 0)
                    {
                        throw new InvalidOperationException("扫描完成，但选定文件夹中没有可传输文件");
                    }

                    int completed = 0;
                    double lastReadSpeed = 0;
                    double lastTransferSpeed = 0;
                    double lastWriteSpeed = 0;
                    DateTime lastStatus = DateTime.MinValue;
                    CopyResult result = CopyService.CopySelected(
                        client,
                        selected,
                        Path.GetFullPath(options.Destination),
                        true,
                        options.ConflictPolicy,
                        options.Move,
                        delegate(TransferProgress progress)
                        {
                            bool terminal =
                                progress.State.IndexOf("完成", StringComparison.Ordinal) >= 0 ||
                                progress.State.IndexOf("失败", StringComparison.Ordinal) >= 0 ||
                                progress.State.IndexOf("跳过", StringComparison.Ordinal) >= 0;
                            if (!terminal &&
                                (DateTime.Now - lastStatus).TotalMilliseconds < 350)
                            {
                                return;
                            }
                            lastStatus = DateTime.Now;
                            completed = progress.FileIndex + 1;
                            lastReadSpeed = progress.Meter.ReadBytesPerSecond;
                            lastTransferSpeed = progress.Meter.TransferBytesPerSecond;
                            lastWriteSpeed = progress.Meter.WriteBytesPerSecond;
                            WriteAutomationStatus(
                                options,
                                progress.State,
                                completed,
                                selected.Count,
                                report.Folders.Count,
                                progress.Meter.FileBytes,
                                progress.Meter.ReadBytesPerSecond,
                                progress.Meter.TransferBytesPerSecond,
                                progress.Meter.WriteBytesPerSecond,
                                progress.FileName);
                        },
                        delegate { return false; });
                    WriteAutomationStatus(
                        options,
                        result.ConnectionLost ? "connection-lost" : "completed",
                        result.Success + result.Skipped,
                        selected.Count,
                        report.Folders.Count,
                        result.Bytes,
                        lastReadSpeed,
                        lastTransferSpeed,
                        lastWriteSpeed,
                        "");
                    string transferErrorsJson = "[" +
                        String.Join(
                            ",",
                            result.Errors
                                .Select(itemError => "\"" + EscapeJson(itemError) + "\"")
                                .ToArray()) +
                        "]";
                    string scanErrorsJson = "[" +
                        String.Join(
                            ",",
                            report.Errors
                                .Select(scanError => "\"" + EscapeJson(scanError) + "\"")
                                .ToArray()) +
                        "]";
                    string resultJson =
                        "{\"ok\":true" +
                        ",\"host\":\"" + EscapeJson(options.Host) + "\"" +
                        ",\"port\":" + resolvedPort.ToString(CultureInfo.InvariantCulture) +
                        ",\"device\":\"" + EscapeJson(report.Device.DisplayName()) + "\"" +
                        ",\"android\":\"" + EscapeJson(report.Device.AndroidVersion) + "\"" +
                        ",\"folders\":" + report.Folders.Count.ToString(CultureInfo.InvariantCulture) +
                        ",\"scanned\":" + report.Media.Count.ToString(CultureInfo.InvariantCulture) +
                        ",\"selected\":" + selected.Count.ToString(CultureInfo.InvariantCulture) +
                        ",\"success\":" + result.Success.ToString(CultureInfo.InvariantCulture) +
                        ",\"skipped\":" + result.Skipped.ToString(CultureInfo.InvariantCulture) +
                        ",\"failed\":" + result.Failed.ToString(CultureInfo.InvariantCulture) +
                        ",\"deleted\":" + result.Deleted.ToString(CultureInfo.InvariantCulture) +
                        ",\"bytes\":" + result.Bytes.ToString(CultureInfo.InvariantCulture) +
                        ",\"readSpeed\":" + lastReadSpeed.ToString("0", CultureInfo.InvariantCulture) +
                        ",\"transferSpeed\":" + lastTransferSpeed.ToString("0", CultureInfo.InvariantCulture) +
                        ",\"writeSpeed\":" + lastWriteSpeed.ToString("0", CultureInfo.InvariantCulture) +
                        ",\"errors\":" + transferErrorsJson +
                        ",\"scanErrors\":" + scanErrorsJson +
                        ",\"connectionLost\":" + (result.ConnectionLost ? "true" : "false") +
                        ",\"report\":\"" + EscapeJson(reportPaths.TextPath) + "\"" +
                        ",\"destination\":\"" + EscapeJson(Path.GetFullPath(options.Destination)) + "\"}";
                    WriteHeadlessResult(options.ResultJson, resultJson);
                    Environment.ExitCode =
                        result.Failed > 0 || result.DeleteFailed > 0 || result.ConnectionLost ? 5 : 0;
                }
            }
            catch (Exception ex)
            {
                WriteAutomationStatus(options, "failed", 0, 0, 0, 0, 0, 0, 0, ex.Message);
                WriteHeadlessResult(
                    options.ResultJson,
                    "{\"ok\":false,\"error\":\"" + EscapeJson(ex.Message) + "\"}");
                Environment.ExitCode = 3;
            }
        }

        private static void WriteAutomationStatus(
            AutomationOptions options,
            string state,
            int current,
            int total,
            int folders,
            long bytes,
            double readSpeed,
            double transferSpeed,
            double writeSpeed,
            string currentItem)
        {
            if (String.IsNullOrWhiteSpace(options.StatusJson))
            {
                return;
            }
            try
            {
                string directory = Path.GetDirectoryName(options.StatusJson);
                if (!String.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                File.WriteAllText(
                    options.StatusJson,
                    "{\"state\":\"" + EscapeJson(state) +
                    "\",\"current\":" + current.ToString(CultureInfo.InvariantCulture) +
                    ",\"total\":" + total.ToString(CultureInfo.InvariantCulture) +
                    ",\"folders\":" + folders.ToString(CultureInfo.InvariantCulture) +
                    ",\"bytes\":" + bytes.ToString(CultureInfo.InvariantCulture) +
                    ",\"readSpeed\":" + readSpeed.ToString("0", CultureInfo.InvariantCulture) +
                    ",\"transferSpeed\":" + transferSpeed.ToString("0", CultureInfo.InvariantCulture) +
                    ",\"writeSpeed\":" + writeSpeed.ToString("0", CultureInfo.InvariantCulture) +
                    ",\"currentItem\":\"" + EscapeJson(currentItem) +
                    "\",\"updatedAt\":\"" +
                    DateTime.Now.ToString("O", CultureInfo.InvariantCulture) + "\"}",
                    new UTF8Encoding(true));
            }
            catch
            {
            }
        }

        private static void WriteHeadlessResult(string outputPath, string text)
        {
            if (!String.IsNullOrWhiteSpace(outputPath))
            {
                File.WriteAllText(outputPath, text, new UTF8Encoding(true));
            }
        }

        private static void RunHeadlessDownload(string[] args)
        {
            if (args.Length < 7)
            {
                return;
            }
            try
            {
                using (FtpClient client = new FtpClient(
                    args[1],
                    Int32.Parse(args[2], CultureInfo.InvariantCulture),
                    args[3],
                    args[4]))
                {
                    client.Connect();
                    client.DownloadFile(args[5], args[6]);
                    WriteHeadlessResult(
                        args[6] + ".result.json",
                        "{\"ok\":true,\"length\":" +
                        new FileInfo(args[6]).Length.ToString(CultureInfo.InvariantCulture) +
                        "}");
                }
            }
            catch (Exception ex)
            {
                WriteHeadlessResult(
                    args[6] + ".result.json",
                    "{\"ok\":false,\"error\":\"" + EscapeJson(ex.Message) + "\"}");
            }
        }

        private static void RunHeadlessCopyAll(string[] args)
        {
            if (args.Length < 6)
            {
                return;
            }
            string resultPath = args[5] + ".copy-result.json";
            try
            {
                using (FtpClient client = new FtpClient(
                    args[1],
                    Int32.Parse(args[2], CultureInfo.InvariantCulture),
                    args[3],
                    args[4]))
                {
                    client.Connect();
                    List<MediaItem> items = PhoneScanner.ScanAll(
                        client,
                        delegate { },
                        delegate { return false; });
                    Directory.CreateDirectory(args[5]);
                    bool move = args.Length > 6 &&
                        args[6].Equals("move", StringComparison.OrdinalIgnoreCase);
                    CopyResult result = CopyService.CopySelected(
                        client,
                        items,
                        Path.GetFullPath(args[5]),
                        true,
                        "自动重命名",
                        move,
                        delegate(TransferProgress progress) { },
                        delegate { return false; });
                    WriteHeadlessResult(
                        resultPath,
                        "{\"ok\":true,\"success\":" +
                        result.Success.ToString(CultureInfo.InvariantCulture) +
                        ",\"skipped\":" +
                        result.Skipped.ToString(CultureInfo.InvariantCulture) +
                        ",\"failed\":" +
                        result.Failed.ToString(CultureInfo.InvariantCulture) +
                        ",\"bytes\":" +
                        result.Bytes.ToString(CultureInfo.InvariantCulture) +
                        ",\"deleted\":" +
                        result.Deleted.ToString(CultureInfo.InvariantCulture) +
                        ",\"deleteFailed\":" +
                        result.DeleteFailed.ToString(CultureInfo.InvariantCulture) +
                        "}");
                }
            }
            catch (Exception ex)
            {
                WriteHeadlessResult(
                    resultPath,
                    "{\"ok\":false,\"error\":\"" + EscapeJson(ex.Message) + "\"}");
            }
        }

        private static void RunHeadlessReport(string[] args)
        {
            if (args.Length < 7)
            {
                return;
            }
            string resultPath = args[6];
            try
            {
                using (FtpClient client = new FtpClient(
                    args[1],
                    Int32.Parse(args[2], CultureInfo.InvariantCulture),
                    args[3],
                    args[4]))
                {
                    client.Connect();
                    ScanReport report = PhoneScanner.ScanIncremental(
                        client,
                        new string[0],
                        new ScanCallbacks(),
                        delegate { return false; });
                    ReportPaths paths = ReportWriter.Save(report, args[5]);
                    WriteHeadlessResult(
                        resultPath,
                        "{\"ok\":true,\"folders\":" +
                        report.Folders.Count.ToString(CultureInfo.InvariantCulture) +
                        ",\"media\":" +
                        report.Media.Count.ToString(CultureInfo.InvariantCulture) +
                        ",\"errors\":" +
                        report.Errors.Count.ToString(CultureInfo.InvariantCulture) +
                        ",\"report\":\"" + EscapeJson(paths.TextPath) + "\"}");
                }
            }
            catch (Exception ex)
            {
                WriteHeadlessResult(
                    resultPath,
                    "{\"ok\":false,\"error\":\"" + EscapeJson(ex.Message) + "\"}");
            }
        }

        private static void RunUiIntegration(string[] args)
        {
            if (args.Length < 8)
            {
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string destination = args[5];
            string snapshotPath = args[6];
            string resultPath = args[7];
            string mode = args.Length > 8 ? args[8] : "copy";
            Stopwatch stopwatch = Stopwatch.StartNew();
            try
            {
                using (MainForm form = new MainForm())
                {
                    form.Show();
                    PumpUi(400);
                    form.AutomationConnect(args[1], args[2], args[3], args[4]);
                    if (!PumpUntilIdle(form, 20000))
                    {
                        throw new TimeoutException("连接测试超时");
                    }
                    form.AutomationStartScan();
                    if (mode.IndexOf("during", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        PumpUi(150);
                        form.AutomationSelectFolder("/Download");
                        form.AutomationCheckSelectedFolder(true);
                        DateTime selectionLimit = DateTime.Now.AddSeconds(8);
                        while (DateTime.Now < selectionLimit && form.AutomationSelectedCount == 0)
                        {
                            Application.DoEvents();
                            Thread.Sleep(30);
                        }
                        if (form.AutomationSelectedCount == 0)
                        {
                            throw new TimeoutException("扫描中未发现可选择文件");
                        }
                        form.AutomationTransferCurrentSelection(destination);
                    }
                    if (!PumpUntilIdle(form, 60000))
                    {
                        throw new TimeoutException("扫描测试超时");
                    }
                    if (mode.IndexOf("refresh", StringComparison.OrdinalIgnoreCase) >= 0 &&
                        form.AutomationSelectFolder("/Download"))
                    {
                        form.AutomationRefreshSelectedFolder();
                        if (!PumpUntilIdle(form, 60000))
                        {
                            throw new TimeoutException("文件夹刷新测试超时");
                        }
                    }
                    if (mode.IndexOf("refresh", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        form.AutomationRefreshPhoneFolders();
                        if (!PumpUntilIdle(form, 20000))
                        {
                            throw new TimeoutException("手机目录刷新测试超时");
                        }
                    }
                    int mediaCount = form.AutomationMediaCount;
                    form.AutomationSortBySize(false);
                    if (!form.AutomationSizeSortIsCorrect())
                    {
                        throw new InvalidOperationException("文件大小排序校验失败");
                    }
                    if (mediaCount > 0 &&
                        !mode.Equals("scanonly", StringComparison.OrdinalIgnoreCase) &&
                        mode.IndexOf("during", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        form.AutomationTransfer(destination);
                        if (!PumpUntilIdle(form, 60000))
                        {
                            throw new TimeoutException("复制测试超时");
                        }
                    }
                    if (mode.IndexOf("light", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        form.AutomationSetTheme(false);
                        PumpUi(250);
                    }
                    if (mode.IndexOf("preview", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        form.AutomationSanitizePreviewData();
                        PumpUi(120);
                    }
                    using (System.Drawing.Bitmap bitmap =
                        new System.Drawing.Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(
                            bitmap,
                            new System.Drawing.Rectangle(0, 0, form.Width, form.Height));
                        bitmap.Save(snapshotPath, System.Drawing.Imaging.ImageFormat.Png);
                    }
                    int copiedFiles = Directory.Exists(destination)
                        ? Directory.GetFiles(destination, "*", SearchOption.AllDirectories).Length
                        : 0;
                    WriteHeadlessResult(
                        resultPath,
                        "{\"ok\":true,\"media\":" +
                        mediaCount.ToString(CultureInfo.InvariantCulture) +
                        ",\"copied\":" +
                        copiedFiles.ToString(CultureInfo.InvariantCulture) +
                        ",\"elapsedMs\":" +
                        stopwatch.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) +
                        "}");
                }
            }
            catch (Exception ex)
            {
                WriteHeadlessResult(
                    resultPath,
                    "{\"ok\":false,\"error\":\"" + EscapeJson(ex.Message) + "\"}");
            }
        }

        private static bool PumpUntilIdle(MainForm form, int timeoutMs)
        {
            DateTime limit = DateTime.Now.AddMilliseconds(timeoutMs);
            while (DateTime.Now < limit)
            {
                Application.DoEvents();
                if (!form.AutomationBusy)
                {
                    PumpUi(300);
                    return true;
                }
                Thread.Sleep(35);
            }
            return false;
        }

        private static void PumpUi(int milliseconds)
        {
            DateTime limit = DateTime.Now.AddMilliseconds(milliseconds);
            while (DateTime.Now < limit)
            {
                Application.DoEvents();
                Thread.Sleep(20);
            }
        }

        private static string EscapeJson(string text)
        {
            if (text == null)
            {
                return "";
            }
            return text
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t");
        }
    }
}
