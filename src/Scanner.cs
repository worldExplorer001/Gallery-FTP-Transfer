using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace GalleryFtpTransfer
{
    internal static class PhoneScanner
    {
        private const int MaximumDepth = 64;
        private static readonly string[] LikelyMediaNames =
        {
            "dcim", "camera", "pictures", "picture", "photo", "photos",
            "screenshots", "screenshot", "screenrecord", "screenrecords",
            "movies", "movie", "videos", "video", "music", "recordings",
            "recording", "record", "download", "downloads", "wechat", "weixin",
            "tencent", "qq", "bluetooth", "share", "album", "albums",
            "相机", "相册", "图片", "照片", "截屏", "截图", "屏幕录制", "录屏",
            "视频", "电影", "音乐", "录音", "下载", "微信", "文档"
        };

        public static DeviceInfo DetectDevice(FtpClient client)
        {
            DeviceInfo info = new DeviceInfo
            {
                Endpoint = client.Host + ":" + client.Port.ToString(CultureInfo.InvariantCulture),
                ResolvedPort = client.Port,
                ServerSystem = client.ServerSystem,
                ServerGreeting = client.ServerGreeting
            };

            try
            {
                System.Net.IPHostEntry host = System.Net.Dns.GetHostEntry(client.Host);
                info.HostName = host.HostName == client.Host ? "" : host.HostName;
            }
            catch
            {
            }

            Dictionary<string, string> properties = new Dictionary<string, string>(
                StringComparer.OrdinalIgnoreCase);
            string[] candidates =
            {
                "/system/build.prop",
                "/vendor/build.prop",
                "/product/build.prop",
                "/odm/etc/build.prop",
                "/system_ext/build.prop",
                "/prop.default",
                "/default.prop"
            };
            foreach (string candidate in candidates)
            {
                string text = client.TryReadSmallTextFile(candidate, 1024 * 1024);
                if (String.IsNullOrWhiteSpace(text))
                {
                    continue;
                }
                foreach (string line in text.Replace("\r\n", "\n").Split('\n'))
                {
                    int equals = line.IndexOf('=');
                    if (equals <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, equals).Trim();
                    string value = line.Substring(equals + 1).Trim();
                    if (key.Length > 0 && value.Length > 0 && !properties.ContainsKey(key))
                    {
                        properties[key] = value;
                    }
                }
            }

            info.Model = FirstProperty(
                properties,
                "ro.product.marketname",
                "ro.product.model",
                "ro.product.vendor.model",
                "ro.product.system.model",
                "ro.product.odm.model");
            info.Brand = FirstProperty(
                properties,
                "ro.product.brand",
                "ro.product.vendor.brand",
                "ro.product.system.brand");
            info.Manufacturer = FirstProperty(
                properties,
                "ro.product.manufacturer",
                "ro.product.vendor.manufacturer");
            info.Product = FirstProperty(properties, "ro.product.name", "ro.product.device");
            info.Device = FirstProperty(properties, "ro.product.device", "ro.boot.hardware");
            info.Abi = FirstProperty(properties, "ro.product.cpu.abi", "ro.product.cpu.abilist");
            info.AndroidVersion = FirstProperty(
                properties,
                "ro.build.version.release",
                "ro.system.build.version.release",
                "ro.build.version.release_or_codename");
            info.Sdk = FirstProperty(
                properties,
                "ro.build.version.sdk",
                "ro.system.build.version.sdk");
            info.SystemVersion = FirstProperty(
                properties,
                "ro.miui.ui.version.name",
                "ro.mi.os.version.name",
                "ro.build.display.id",
                "ro.build.version.incremental",
                "ro.build.description");
            info.BuildFingerprint = FirstProperty(
                properties,
                "ro.build.fingerprint",
                "ro.system.build.fingerprint");
            info.SecurityPatch = FirstProperty(
                properties,
                "ro.build.version.security_patch",
                "ro.system.build.version.security_patch");
            return info;
        }

        public static InitialPhoneListing BrowseRoot(FtpClient client, DeviceInfo device)
        {
            InitialPhoneListing listing = new InitialPhoneListing { Device = device };
            IList<RemoteEntry> entries = client.ListDirectory("/");
            foreach (RemoteEntry entry in entries)
            {
                if (entry.IsDirectory)
                {
                    string relative = MediaRules.NormalizeRelative(entry.Name);
                    bool excluded = MediaRules.ShouldSkipDirectory(relative);
                    listing.Folders.Add(new FolderInfo
                    {
                        Name = entry.Name,
                        RemotePath = entry.FullPath,
                        ParentPath = "/",
                        Depth = 1,
                        Modified = entry.Modified,
                        IsLink = entry.IsLink,
                        IsExcluded = excluded || entry.IsLink,
                        IsScanned = excluded || entry.IsLink,
                        Status = entry.IsLink
                            ? "已跳过（符号链接）"
                            : excluded ? "已排除（缓存/应用数据）" : "等待扫描"
                    });
                    continue;
                }
                string category = MediaRules.CategoryFor(entry.Name);
                if (category != null)
                {
                    listing.RootMedia.Add(ToMediaItem(entry, category));
                }
            }
            listing.Device.TopLevelFolderCount = listing.Folders.Count;
            return listing;
        }

        public static ScanReport ScanIncremental(
            FtpClient client,
            IEnumerable<string> priorityFolders,
            ScanCallbacks callbacks,
            Func<bool> isCancelled,
            string startFolder = "/")
        {
            ScanCallbacks safeCallbacks = callbacks ?? new ScanCallbacks();
            string rootPath = NormalizeFolder(startFolder);
            ScanReport report = new ScanReport
            {
                StartedAt = DateTime.Now,
                Device = DetectDevice(client),
                RootPath = rootPath
            };
            if (priorityFolders != null)
            {
                foreach (string path in priorityFolders)
                {
                    string normalized = NormalizeFolder(path);
                    if (normalized != "/" && !report.PriorityFolders.Contains(normalized))
                    {
                        report.PriorityFolders.Add(normalized);
                    }
                }
            }

            Dictionary<string, FolderInfo> folders =
                new Dictionary<string, FolderInfo>(StringComparer.OrdinalIgnoreCase);
            FolderInfo root = CreateFolder(
                rootPath,
                rootPath == "/" ? "手机存储" : Path.GetFileName(rootPath),
                0,
                DateTime.MinValue,
                false,
                false);
            root.Status = "正在读取";
            folders[root.RemotePath] = root;
            report.Folders.Add(root);
            RaiseFolderDiscovered(safeCallbacks, root);

            List<FolderTask> tasks = new List<FolderTask>
            {
                new FolderTask { Folder = root, Priority = 0 }
            };
            while (tasks.Count > 0)
            {
                if (isCancelled())
                {
                    report.Cancelled = true;
                    break;
                }
                tasks.Sort(delegate(FolderTask left, FolderTask right)
                {
                    int priority = left.Priority.CompareTo(right.Priority);
                    return priority != 0
                        ? priority
                        : left.Folder.RemotePath.CompareTo(right.Folder.RemotePath);
                });
                FolderTask task = tasks[0];
                tasks.RemoveAt(0);
                FolderInfo folder = task.Folder;
                if (folder.IsExcluded || folder.IsLink || folder.IsScanned)
                {
                    continue;
                }
                if (safeCallbacks.Progress != null)
                {
                    int scannedCount = report.Folders.Count(item => item.IsScanned);
                    int knownCount = scannedCount + tasks.Count + 1;
                    int estimatedPercent = knownCount <= 0
                        ? 0
                        : (int)Math.Min(95, Math.Round(scannedCount * 100.0 / knownCount));
                    safeCallbacks.Progress(new ScanProgress
                    {
                        FolderCount = scannedCount,
                        MediaCount = report.Media.Count,
                        ErrorCount = report.Errors.Count,
                        EstimatedPercent = estimatedPercent,
                        CurrentFolder = folder.RemotePath
                    });
                }

                IList<RemoteEntry> entries;
                try
                {
                    entries = client.ListDirectory(folder.RemotePath);
                }
                catch (OperationCanceledException)
                {
                    report.Cancelled = true;
                    break;
                }
                catch (Exception ex)
                {
                    folder.IsError = true;
                    folder.IsScanned = true;
                    folder.Status = "读取失败";
                    folder.ErrorMessage = FriendlyError(ex);
                    report.Errors.Add(folder.RemotePath + "：" + folder.ErrorMessage);
                    RaiseFolderUpdated(safeCallbacks, folder);
                    if (folder.Depth == 0)
                    {
                        throw;
                    }
                    continue;
                }

                List<RemoteEntry> childDirectories = new List<RemoteEntry>();
                folder.DirectFileCount = 0;
                folder.DirectMediaCount = 0;
                folder.DirectBytes = 0;
                foreach (RemoteEntry entry in entries)
                {
                    if (isCancelled())
                    {
                        report.Cancelled = true;
                        break;
                    }
                    if (entry.IsDirectory)
                    {
                        string relative = MediaRules.NormalizeRelative(
                            folder.RemotePath.TrimStart('/') + "/" + entry.Name);
                        bool excluded = MediaRules.ShouldSkipDirectory(relative);
                        if (folders.ContainsKey(entry.FullPath))
                        {
                            continue;
                        }
                        FolderInfo child = CreateFolder(
                            entry.FullPath,
                            entry.Name,
                            folder.Depth + 1,
                            entry.Modified,
                            excluded,
                            entry.IsLink);
                        child.ParentPath = folder.RemotePath;
                        child.Status = entry.IsLink
                            ? "已跳过（符号链接）"
                            : excluded ? "已排除（缓存/应用数据）" : "等待扫描";
                        folders[child.RemotePath] = child;
                        report.Folders.Add(child);
                        folder.ChildFolderCount++;
                        RaiseFolderDiscovered(safeCallbacks, child);
                        if (!child.IsExcluded && !child.IsLink)
                        {
                            childDirectories.Add(entry);
                        }
                        continue;
                    }

                    folder.DirectFileCount++;
                    if (entry.Size > 0)
                    {
                        folder.DirectBytes += entry.Size;
                    }
                    string category = MediaRules.CategoryFor(entry.Name);
                    if (category == null)
                    {
                        continue;
                    }
                    folder.DirectMediaCount++;
                    MediaItem item = ToMediaItem(entry, category);
                    report.Media.Add(item);
                    AddMediaTotals(
                        folders,
                        folder.RemotePath,
                        1,
                        entry.Size > 0 ? entry.Size : 0);
                    if (safeCallbacks.MediaFound != null)
                    {
                        safeCallbacks.MediaFound(item);
                    }
                }
                if (report.Cancelled)
                {
                    break;
                }

                AddFileTotals(folders, folder.RemotePath, folder.DirectFileCount, folder.DirectBytes);
                folder.IsScanned = true;
                folder.Status = folder.DirectMediaCount > 0
                    ? "已扫描 · 含媒体"
                    : childDirectories.Count > 0 ? "已扫描 · 等待子文件夹" : "已扫描 · 未发现媒体";
                RaiseFolderUpdated(safeCallbacks, folder);
                UpdateAncestors(safeCallbacks, folders, folder.ParentPath);

                foreach (RemoteEntry childEntry in childDirectories)
                {
                    FolderInfo child;
                    if (!folders.TryGetValue(childEntry.FullPath, out child))
                    {
                        continue;
                    }
                    int priority = PriorityFor(
                        child,
                        folder.DirectMediaCount > 0,
                        report.PriorityFolders);
                    child.IsDeferred = priority >= 8;
                    if (child.IsDeferred)
                    {
                        child.Status = "稍后扫描（未发现直接媒体）";
                        RaiseFolderUpdated(safeCallbacks, child);
                    }
                    tasks.Add(new FolderTask { Folder = child, Priority = priority });
                }
            }

            report.FinishedAt = DateTime.Now;
            report.Cancelled = report.Cancelled || isCancelled();
            report.Completed = !report.Cancelled;
            foreach (FolderInfo folder in report.Folders)
            {
                if (folder.IsExcluded || folder.IsLink)
                {
                    continue;
                }
                if (!folder.IsScanned)
                {
                    folder.Status = report.Cancelled ? "未完成（扫描已停止）" : "未完成";
                }
                else if (!folder.IsError && folder.MediaCount == 0)
                {
                    folder.Status = "无媒体（已跳过）";
                }
            }
            report.Device.TopLevelFolderCount =
                report.Folders.Count(folder => folder.Depth == 1);
            return report;
        }

        public static List<MediaItem> ScanAll(
            FtpClient client,
            Action<ScanProgress> progress,
            Func<bool> isCancelled)
        {
            ScanReport report = ScanIncremental(
                client,
                new string[0],
                new ScanCallbacks { Progress = progress },
                isCancelled);
            return report.Media
                .OrderBy(item => item.Album, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        private static int PriorityFor(
            FolderInfo folder,
            bool parentContainsMedia,
            IList<string> manualPriority)
        {
            if (manualPriority.Any(path => IsSameOrInside(folder.RemotePath, path)))
            {
                return 1;
            }
            string name = folder.Name.ToLowerInvariant();
            if (LikelyMediaNames.Any(likely =>
                name == likely || name.IndexOf(likely, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return 2;
            }
            if (parentContainsMedia)
            {
                return 3;
            }
            return folder.Depth <= 2 ? 4 : 8;
        }

        private static bool IsSameOrInside(string candidate, string container)
        {
            string first = NormalizeFolder(candidate);
            string second = NormalizeFolder(container);
            return first.Equals(second, StringComparison.OrdinalIgnoreCase) ||
                first.StartsWith(second + "/", StringComparison.OrdinalIgnoreCase);
        }

        private static void AddFileTotals(
            IDictionary<string, FolderInfo> folders,
            string folderPath,
            int fileCount,
            long bytes)
        {
            string current = NormalizeFolder(folderPath);
            while (!String.IsNullOrWhiteSpace(current))
            {
                FolderInfo folder;
                if (folders.TryGetValue(current, out folder))
                {
                    folder.TotalFileCount += fileCount;
                    folder.TotalFileBytes += bytes;
                }
                if (current == "/")
                {
                    break;
                }
                current = ParentOf(current);
            }
        }

        private static void AddMediaTotals(
            IDictionary<string, FolderInfo> folders,
            string folderPath,
            int mediaCount,
            long mediaBytes)
        {
            string current = NormalizeFolder(folderPath);
            while (!String.IsNullOrWhiteSpace(current))
            {
                FolderInfo folder;
                if (folders.TryGetValue(current, out folder))
                {
                    folder.MediaCount += mediaCount;
                    folder.MediaBytes += mediaBytes;
                }
                if (current == "/")
                {
                    break;
                }
                current = ParentOf(current);
            }
        }

        private static void UpdateAncestors(
            ScanCallbacks callbacks,
            IDictionary<string, FolderInfo> folders,
            string folderPath)
        {
            string current = NormalizeFolder(folderPath);
            while (!String.IsNullOrWhiteSpace(current))
            {
                FolderInfo folder;
                if (folders.TryGetValue(current, out folder))
                {
                    RaiseFolderUpdated(callbacks, folder);
                }
                if (current == "/")
                {
                    break;
                }
                current = ParentOf(current);
            }
        }

        private static void RaiseFolderDiscovered(ScanCallbacks callbacks, FolderInfo folder)
        {
            if (callbacks != null && callbacks.FolderDiscovered != null)
            {
                callbacks.FolderDiscovered(folder);
            }
        }

        private static void RaiseFolderUpdated(ScanCallbacks callbacks, FolderInfo folder)
        {
            if (callbacks != null && callbacks.FolderUpdated != null)
            {
                callbacks.FolderUpdated(folder);
            }
        }

        private static FolderInfo CreateFolder(
            string path,
            string name,
            int depth,
            DateTime modified,
            bool excluded,
            bool isLink)
        {
            string normalized = NormalizeFolder(path);
            return new FolderInfo
            {
                Name = String.IsNullOrWhiteSpace(name)
                    ? (normalized == "/" ? "手机存储" : Path.GetFileName(normalized))
                    : name,
                RemotePath = normalized,
                ParentPath = normalized == "/" ? "" : ParentOf(normalized),
                Depth = depth,
                Modified = modified,
                IsExcluded = excluded,
                IsLink = isLink,
                IsScanned = excluded || isLink,
                Status = excluded
                    ? "已排除（缓存/应用数据）"
                    : isLink ? "已跳过（符号链接）" : "等待扫描"
            };
        }

        private static MediaItem ToMediaItem(RemoteEntry entry, string category)
        {
            return new MediaItem
            {
                Name = entry.Name,
                RemotePath = entry.FullPath,
                Album = MediaRules.AlbumFor(entry.FullPath),
                Category = category,
                Extension = Path.GetExtension(entry.Name).ToLowerInvariant(),
                Size = entry.Size,
                Modified = entry.Modified
            };
        }

        private static string NormalizeFolder(string path)
        {
            string normalized = (path ?? "").Replace('\\', '/').Trim();
            if (normalized.Length == 0)
            {
                return "/";
            }
            if (!normalized.StartsWith("/", StringComparison.Ordinal))
            {
                normalized = "/" + normalized;
            }
            normalized = normalized.TrimEnd('/');
            return normalized.Length == 0 ? "/" : normalized;
        }

        private static string ParentOf(string path)
        {
            string normalized = NormalizeFolder(path);
            int slash = normalized.LastIndexOf('/');
            return slash <= 0 ? "/" : normalized.Substring(0, slash);
        }

        private static string FriendlyError(Exception ex)
        {
            if (ex is FtpException)
            {
                return ex.Message.Split('\n')[0];
            }
            return ex is OperationCanceledException ? "已取消" : ex.Message;
        }

        private static string FirstProperty(
            IDictionary<string, string> properties,
            params string[] keys)
        {
            foreach (string key in keys)
            {
                string value;
                if (properties.TryGetValue(key, out value) && !String.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
            return "";
        }

        private sealed class FolderTask
        {
            public FolderInfo Folder;
            public int Priority;
        }
    }
}
