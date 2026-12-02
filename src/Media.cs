using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GalleryFtpTransfer
{
    internal sealed class RemoteEntry
    {
        public string Name;
        public string FullPath;
        public long Size;
        public DateTime Modified;
        public bool IsDirectory;
        public bool IsLink;
    }

    internal sealed class MediaItem
    {
        public string Name;
        public string RemotePath;
        public string Album;
        public string Category;
        public string Extension;
        public long Size;
        public DateTime Modified;

        public override string ToString()
        {
            return Name;
        }
    }

    internal sealed class DeviceInfo
    {
        public string HostName = "";
        public string Model = "";
        public string Brand = "";
        public string Manufacturer = "";
        public string Product = "";
        public string Device = "";
        public string Abi = "";
        public string AndroidVersion = "";
        public string Sdk = "";
        public string SystemVersion = "";
        public string BuildFingerprint = "";
        public string SecurityPatch = "";
        public string ServerSystem = "";
        public string ServerGreeting = "";
        public string Endpoint = "";
        public int ResolvedPort;
        public int TopLevelFolderCount;

        public string DisplayName()
        {
            string name = !String.IsNullOrWhiteSpace(Model) ? Model : HostName;
            if (String.IsNullOrWhiteSpace(name))
            {
                name = "Android 手机（FTP 未公开型号）";
            }
            if (!String.IsNullOrWhiteSpace(Brand) &&
                name.IndexOf(Brand, StringComparison.CurrentCultureIgnoreCase) < 0)
            {
                name = Brand + " " + name;
            }
            else if (!String.IsNullOrWhiteSpace(Manufacturer) &&
                name.IndexOf(Manufacturer, StringComparison.CurrentCultureIgnoreCase) < 0)
            {
                name = Manufacturer + " " + name;
            }
            return name;
        }

        public string SystemName()
        {
            return String.IsNullOrWhiteSpace(AndroidVersion)
                ? "Android 版本未公开"
                : "Android " + AndroidVersion;
        }
    }

    internal sealed class ScanProgress
    {
        public int FolderCount;
        public int MediaCount;
        public int ErrorCount;
        public int EstimatedPercent;
        public string CurrentFolder = "";
    }

    internal sealed class FolderInfo
    {
        public string Name = "";
        public string RemotePath = "";
        public string ParentPath = "";
        public int Depth;
        public DateTime Modified = DateTime.MinValue;
        public bool IsScanned;
        public bool IsExcluded;
        public bool IsLink;
        public bool IsError;
        public bool IsDeferred;
        public int ChildFolderCount;
        public int DirectFileCount;
        public int DirectMediaCount;
        public int TotalFileCount;
        public int MediaCount;
        public long DirectBytes;
        public long TotalFileBytes;
        public long MediaBytes;
        public string Status = "等待扫描";
        public string ErrorMessage = "";
    }

    internal sealed class ScanReport
    {
        public DateTime StartedAt;
        public DateTime FinishedAt;
        public bool Completed;
        public bool Cancelled;
        public DeviceInfo Device;
        public string RootPath = "/";
        public readonly List<FolderInfo> Folders = new List<FolderInfo>();
        public readonly List<MediaItem> Media = new List<MediaItem>();
        public readonly List<string> Errors = new List<string>();
        public readonly List<string> PriorityFolders = new List<string>();
    }

    internal sealed class InitialPhoneListing
    {
        public DeviceInfo Device;
        public string RootPath = "/";
        public readonly List<FolderInfo> Folders = new List<FolderInfo>();
        public readonly List<MediaItem> RootMedia = new List<MediaItem>();
    }

    internal sealed class ScanCallbacks
    {
        public Action<FolderInfo> FolderDiscovered;
        public Action<FolderInfo> FolderUpdated;
        public Action<MediaItem> MediaFound;
        public Action<ScanProgress> Progress;
    }

    internal sealed class CopyResult
    {
        public int Success;
        public int Skipped;
        public int Failed;
        public int Deleted;
        public int DeleteFailed;
        public long Bytes;
        public bool ConnectionLost;
        public bool MoveMode;
        public readonly List<string> Errors = new List<string>();
    }

    internal sealed class TransferMeter
    {
        public long FileBytes;
        public long ExpectedBytes;
        public double ReadBytesPerSecond;
        public double TransferBytesPerSecond;
        public double WriteBytesPerSecond;
    }

    internal sealed class TransferProgress
    {
        public int FileIndex;
        public int Total;
        public double FileFraction;
        public string FileName = "";
        public string Album = "";
        public string State = "";
        public TransferMeter Meter = new TransferMeter();
    }

    internal sealed class ConnectionSpec
    {
        public string Host;
        public int Port;
        public string User;
        public string Password;
    }

    internal static class MediaRules
    {
        private static readonly HashSet<string> ImageExtensions = new HashSet<string>(
            new string[]
            {
                ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".heic", ".heif",
                ".tif", ".tiff", ".dng", ".raw", ".arw", ".cr2", ".cr3", ".nef",
                ".orf", ".rw2", ".raf", ".srw", ".pef"
            },
            StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> VideoExtensions = new HashSet<string>(
            new string[]
            {
                ".mp4", ".3gp", ".mkv", ".avi", ".mov", ".m4v", ".webm", ".ts",
                ".mts", ".m2ts", ".flv", ".wmv", ".mpg", ".mpeg", ".rm", ".rmvb"
            },
            StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> AudioExtensions = new HashSet<string>(
            new string[]
            {
                ".mp3", ".aac", ".flac", ".wav", ".m4a", ".ogg", ".opus", ".wma",
                ".ape", ".amr"
            },
            StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> DocumentExtensions = new HashSet<string>(
            new string[]
            {
                ".pdf", ".txt", ".md", ".doc", ".docx", ".xls", ".xlsx",
                ".ppt", ".pptx", ".csv", ".epub"
            },
            StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> ArchiveExtensions = new HashSet<string>(
            new string[]
            {
                ".zip", ".rar", ".7z", ".tar", ".gz", ".bz2"
            },
            StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> PackageExtensions = new HashSet<string>(
            new string[]
            {
                ".apk", ".apks", ".xapk"
            },
            StringComparer.OrdinalIgnoreCase);

        public static string CategoryFor(string fileName)
        {
            string extension = Path.GetExtension(fileName);
            if (ImageExtensions.Contains(extension))
            {
                return "图片";
            }
            if (VideoExtensions.Contains(extension))
            {
                return "视频";
            }
            if (AudioExtensions.Contains(extension))
            {
                return "音频";
            }
            if (DocumentExtensions.Contains(extension))
            {
                return "文档";
            }
            if (ArchiveExtensions.Contains(extension))
            {
                return "压缩包";
            }
            if (PackageExtensions.Contains(extension))
            {
                return "安装包";
            }
            return null;
        }

        public static string FormatSize(long bytes)
        {
            if (bytes < 0)
            {
                return "未知";
            }
            if (bytes < 1024)
            {
                return bytes.ToString("N0") + " B";
            }
            double value = bytes;
            string[] units = { "KB", "MB", "GB", "TB" };
            for (int i = 0; i < units.Length; i++)
            {
                value /= 1024.0;
                if (value < 1024.0 || i == units.Length - 1)
                {
                    return value.ToString(value >= 100 ? "N0" : "N1") + " " + units[i];
                }
            }
            return bytes.ToString("N0") + " B";
        }

        public static string FormatRate(double bytesPerSecond)
        {
            if (Double.IsNaN(bytesPerSecond) || Double.IsInfinity(bytesPerSecond) || bytesPerSecond <= 0)
            {
                return "0 B/s";
            }
            return FormatSize((long)Math.Round(bytesPerSecond)) + "/s";
        }

        public static bool ShouldSkipDirectory(string relativePath)
        {
            string normalized = NormalizeRelative(relativePath).ToLowerInvariant();
            if (normalized.Length == 0)
            {
                return false;
            }

            string name = normalized.Split('/').Last();
            string[] skippedNames =
            {
                ".thumbnails", "thumbnails", ".trash", "trash", ".recycle",
                "recycle", "lost+found", ".cache"
            };
            if (skippedNames.Contains(name))
            {
                return true;
            }

            string[] skippedPrefixes =
            {
                "android/data", "android/obb", "android/cache",
                ".miui_gallery/.cache", ".filemanager/cache"
            };
            return skippedPrefixes.Any(prefix =>
                normalized == prefix || normalized.StartsWith(prefix + "/", StringComparison.Ordinal));
        }

        public static string AlbumFor(string remotePath)
        {
            string normalized = NormalizeRelative(remotePath);
            int slash = normalized.LastIndexOf('/');
            if (slash <= 0)
            {
                return "根目录";
            }
            return normalized.Substring(0, slash);
        }

        public static string NormalizeRelative(string path)
        {
            if (String.IsNullOrWhiteSpace(path))
            {
                return "";
            }
            string replaced = path.Replace('\\', '/');
            List<string> parts = new List<string>();
            foreach (string part in replaced.Split('/'))
            {
                if (part.Length == 0 || part == ".")
                {
                    continue;
                }
                if (part == "..")
                {
                    continue;
                }
                parts.Add(part);
            }
            return String.Join("/", parts.ToArray());
        }

        public static string SafeRelativePath(string remotePath)
        {
            string normalized = NormalizeRelative(remotePath);
            if (normalized.Length == 0)
            {
                return "media";
            }

            string[] parts = normalized.Split('/');
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = SafeFileName(parts[i]);
            }
            return Path.Combine(parts);
        }

        public static string SafeFileName(string name)
        {
            if (String.IsNullOrWhiteSpace(name))
            {
                return "_";
            }
            char[] invalid = Path.GetInvalidFileNameChars();
            char[] characters = name.ToCharArray();
            for (int i = 0; i < characters.Length; i++)
            {
                if (invalid.Contains(characters[i]))
                {
                    characters[i] = '_';
                }
            }
            string result = new string(characters).Trim().TrimEnd('.', ' ');
            if (result.Length == 0)
            {
                result = "_";
            }

            string bare = Path.GetFileNameWithoutExtension(result).ToUpperInvariant();
            string[] reserved =
            {
                "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4",
                "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2",
                "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
            };
            if (reserved.Contains(bare))
            {
                result = "_" + result;
            }
            return result;
        }

        public static bool IsWithinDirectory(string candidate, string directory)
        {
            string fullDirectory = Path.GetFullPath(directory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            string fullCandidate = Path.GetFullPath(candidate);
            return fullCandidate.StartsWith(fullDirectory, StringComparison.OrdinalIgnoreCase);
        }
    }
}
