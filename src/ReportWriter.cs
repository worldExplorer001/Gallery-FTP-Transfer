using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace GalleryFtpTransfer
{
    internal sealed class ReportPaths
    {
        public string TextPath;
        public string CsvPath;
    }

    internal static class ReportWriter
    {
        public static ReportPaths Save(ScanReport report, string directory)
        {
            if (report == null)
            {
                throw new ArgumentNullException("report");
            }
            Directory.CreateDirectory(directory);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            string baseName = "扫描报告_" + stamp;
            string textPath = Path.Combine(directory, baseName + ".md");
            string csvPath = Path.Combine(directory, baseName + "_文件列表.csv");
            File.WriteAllText(textPath, BuildText(report), new UTF8Encoding(true));
            File.WriteAllText(csvPath, BuildCsv(report), new UTF8Encoding(true));
            return new ReportPaths { TextPath = textPath, CsvPath = csvPath };
        }

        public static string DefaultDirectory()
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            return Path.Combine(documents, "GalleryFTPTransferReports");
        }

        private static string BuildText(ScanReport report)
        {
            StringBuilder text = new StringBuilder();
            DeviceInfo device = report.Device ?? new DeviceInfo();
            int folderCount = report.Folders.Count(folder => !folder.IsExcluded && !folder.IsLink);
            int emptyCount = report.Folders.Count(folder =>
                !folder.IsExcluded && !folder.IsLink && folder.MediaCount == 0);
            int skippedCount = report.Folders.Count(folder => folder.IsExcluded || folder.IsLink);
            long mediaBytes = report.Media.Sum(item => item.Size > 0 ? item.Size : 0);

            text.AppendLine("# 手机媒体扫描报告");
            text.AppendLine();
            text.AppendLine("- 开始时间：" + report.StartedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture));
            text.AppendLine("- 结束时间：" + report.FinishedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture));
            text.AppendLine("- 扫描结果：" + (report.Cancelled ? "用户停止" : report.Completed ? "完成" : "未完成"));
            text.AppendLine("- 连接地址：" + device.Endpoint);
            text.AppendLine("- 设备：" + device.DisplayName());
            text.AppendLine("- 系统：" + device.SystemName() +
                (String.IsNullOrWhiteSpace(device.Sdk) ? "" : " / API " + device.Sdk));
            text.AppendLine("- 系统版本：" + (String.IsNullOrWhiteSpace(device.SystemVersion) ? "未公开" : device.SystemVersion));
            text.AppendLine("- 主机名：" + (String.IsNullOrWhiteSpace(device.HostName) ? "未公开" : device.HostName));
            text.AppendLine("- FTP 服务：" + (String.IsNullOrWhiteSpace(device.ServerSystem) ? "未公开" : CleanLine(device.ServerSystem)));
            text.AppendLine("- 文件夹：" + folderCount + " 个（无媒体 " + emptyCount + " 个，排除 " + skippedCount + " 个）");
            text.AppendLine("- 媒体：" + report.Media.Count + " 个，" + MediaRules.FormatSize(mediaBytes));
            text.AppendLine("- 读取错误：" + report.Errors.Count + " 个");
            if (report.PriorityFolders.Count > 0)
            {
                text.AppendLine("- 手动优先文件夹：" + String.Join("、", report.PriorityFolders.ToArray()));
            }
            text.AppendLine();

            if (report.Errors.Count > 0)
            {
                text.AppendLine("## 读取错误");
                text.AppendLine();
                foreach (string error in report.Errors)
                {
                    text.AppendLine("- " + CleanLine(error));
                }
                text.AppendLine();
            }

            text.AppendLine("## 文件夹结果");
            text.AppendLine();
            text.AppendLine("| 文件夹 | 状态 | 媒体数 | 媒体大小 | 文件总数 | 文件夹总大小 | 修改时间 |");
            text.AppendLine("|---|---|---:|---:|---:|---:|---|");
            foreach (FolderInfo folder in report.Folders)
            {
                text.AppendLine(String.Format(
                    CultureInfo.CurrentCulture,
                    "| {0} | {1} | {2} | {3} | {4} | {5} | {6} |",
                    EscapeMarkdown(folder.RemotePath),
                    EscapeMarkdown(folder.Status),
                    folder.MediaCount,
                    MediaRules.FormatSize(folder.MediaBytes),
                    folder.TotalFileCount,
                    MediaRules.FormatSize(folder.TotalFileBytes),
                    folder.Modified == DateTime.MinValue
                        ? "未知"
                        : folder.Modified.ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture)));
            }
            text.AppendLine();

            text.AppendLine("## 媒体文件");
            text.AppendLine();
            text.AppendLine("| 类型 | 文件名 | 大小 | 修改时间 | 手机路径 |");
            text.AppendLine("|---|---|---:|---|---|");
            foreach (MediaItem item in report.Media)
            {
                text.AppendLine(String.Format(
                    CultureInfo.CurrentCulture,
                    "| {0} | {1} | {2} | {3} | {4} |",
                    EscapeMarkdown(item.Category),
                    EscapeMarkdown(item.Name),
                    MediaRules.FormatSize(item.Size),
                    item.Modified == DateTime.MinValue
                        ? "未知"
                        : item.Modified.ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture),
                    EscapeMarkdown(item.RemotePath)));
            }
            return text.ToString();
        }

        private static string BuildCsv(ScanReport report)
        {
            StringBuilder csv = new StringBuilder();
            csv.AppendLine("类型,文件名,扩展名,大小字节,大小,修改时间,手机相册,手机完整路径");
            foreach (MediaItem item in report.Media)
            {
                csv.Append(Csv(item.Category)).Append(',');
                csv.Append(Csv(item.Name)).Append(',');
                csv.Append(Csv(item.Extension)).Append(',');
                csv.Append(item.Size.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(Csv(MediaRules.FormatSize(item.Size))).Append(',');
                csv.Append(Csv(item.Modified == DateTime.MinValue
                    ? "未知"
                    : item.Modified.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture))).Append(',');
                csv.Append(Csv(item.Album)).Append(',');
                csv.Append(Csv(item.RemotePath));
                csv.AppendLine();
            }
            return csv.ToString();
        }

        private static string Csv(string value)
        {
            return "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        }

        private static string EscapeMarkdown(string value)
        {
            return CleanLine(value).Replace("|", "\\|");
        }

        private static string CleanLine(string value)
        {
            return (value ?? "").Replace("\r", " ").Replace("\n", " ");
        }
    }
}
