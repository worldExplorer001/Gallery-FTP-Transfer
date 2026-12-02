using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace GalleryFtpTransfer
{
    internal static class CopyService
    {
        public static CopyResult CopySelected(
            FtpClient client,
            IList<MediaItem> items,
            string destination,
            bool preserveFolders,
            string conflictPolicy,
            bool moveMode,
            Action<TransferProgress> progress,
            Func<bool> isCancelled)
        {
            CopyResult result = new CopyResult { MoveMode = moveMode };
            for (int index = 0; index < items.Count; index++)
            {
                if (isCancelled())
                {
                    break;
                }

                MediaItem item = items[index];
                string temporaryPath = null;
                try
                {
                    string relative = preserveFolders
                        ? MediaRules.SafeRelativePath(item.RemotePath)
                        : MediaRules.SafeFileName(item.Name);
                    string target = Path.GetFullPath(Path.Combine(destination, relative));
                    if (!MediaRules.IsWithinDirectory(target, destination))
                    {
                        throw new IOException("目标路径超出所选文件夹");
                    }
                    string directory = Path.GetDirectoryName(target);
                    if (!String.IsNullOrWhiteSpace(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }
                    target = ResolveConflict(target, conflictPolicy);
                    if (target == null)
                    {
                        result.Skipped++;
                        Report(progress, index, items.Count, item, "已跳过", 1, new TransferMeter());
                        continue;
                    }

                    temporaryPath = target + ".xiaomi-" + Guid.NewGuid().ToString("N") + ".part";
                    TransferMeter lastMeter = new TransferMeter();
                    Report(progress, index, items.Count, item, "正在读取", 0, lastMeter);
                    client.DownloadFile(
                        item.RemotePath,
                        temporaryPath,
                        delegate(TransferMeter meter)
                        {
                            meter.ExpectedBytes = item.Size;
                            lastMeter = meter;
                            double fraction = item.Size > 0
                                ? Math.Max(0, Math.Min(1.0, (double)meter.FileBytes / item.Size))
                                : 0;
                            Report(
                                progress,
                                index,
                                items.Count,
                                item,
                                "正在传输",
                                fraction,
                                meter);
                        });
                    long localSize = new FileInfo(temporaryPath).Length;
                    if (item.Size >= 0 && localSize != item.Size)
                    {
                        throw new IOException(String.Format(
                            CultureInfo.CurrentCulture,
                            "文件大小校验失败（手机 {0:N0} 字节，电脑 {1:N0} 字节）",
                            item.Size,
                            localSize));
                    }
                    if (item.Modified != DateTime.MinValue)
                    {
                        TrySetLastWriteTime(temporaryPath, item.Modified);
                    }

                    if (File.Exists(target))
                    {
                        if (conflictPolicy == "覆盖")
                        {
                            File.Copy(temporaryPath, target, true);
                            File.Delete(temporaryPath);
                            temporaryPath = null;
                        }
                        else
                        {
                            throw new IOException("目标文件在复制过程中已存在");
                        }
                    }
                    else
                    {
                        File.Move(temporaryPath, target);
                        temporaryPath = null;
                    }
                    if (item.Modified != DateTime.MinValue)
                    {
                        TrySetLastWriteTime(target, item.Modified);
                    }
                    result.Success++;
                    result.Bytes += localSize;
                    if (moveMode)
                    {
                        try
                        {
                            client.DeleteFile(item.RemotePath);
                            result.Deleted++;
                            Report(progress, index, items.Count, item, "移动完成", 1, lastMeter);
                        }
                        catch (Exception deleteError)
                        {
                            result.DeleteFailed++;
                            if (result.Errors.Count < 30)
                            {
                                result.Errors.Add(
                                    item.RemotePath + "：电脑文件已保存，但手机原文件删除失败：" +
                                    deleteError.Message);
                            }
                            Report(progress, index, items.Count, item, "已复制，手机删除失败", 1, lastMeter);
                        }
                    }
                    else
                    {
                        Report(progress, index, items.Count, item, "完成", 1, lastMeter);
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (isCancelled())
                    {
                        break;
                    }
                    if (!client.IsConnected)
                    {
                        result.ConnectionLost = true;
                        if (result.Errors.Count < 30)
                        {
                            result.Errors.Add(
                                item.RemotePath + "：连接已中断，后续文件未继续处理：" + ex.Message);
                        }
                        break;
                    }
                    result.Failed++;
                    if (result.Errors.Count < 30)
                    {
                        result.Errors.Add(item.RemotePath + "：" + ex.Message);
                    }
                    Report(progress, index, items.Count, item, "失败", 1, new TransferMeter());
                }
                finally
                {
                    if (!String.IsNullOrWhiteSpace(temporaryPath))
                    {
                        try
                        {
                            if (File.Exists(temporaryPath))
                            {
                                File.Delete(temporaryPath);
                            }
                        }
                        catch
                        {
                        }
                    }
                }
            }
            return result;
        }

        private static void Report(
            Action<TransferProgress> progress,
            int zeroBasedIndex,
            int total,
            MediaItem item,
            string state,
            double fraction,
            TransferMeter meter)
        {
            if (progress != null)
            {
                progress(new TransferProgress
                {
                    FileIndex = zeroBasedIndex,
                    Total = total,
                    FileFraction = fraction,
                    FileName = item.Name,
                    Album = item.Album,
                    State = state,
                    Meter = meter ?? new TransferMeter()
                });
            }
        }

        private static string ResolveConflict(string path, string policy)
        {
            if (!File.Exists(path) || policy == "覆盖")
            {
                return path;
            }
            if (policy == "跳过")
            {
                return null;
            }

            string directory = Path.GetDirectoryName(path);
            string baseName = Path.GetFileNameWithoutExtension(path);
            string extension = Path.GetExtension(path);
            for (int number = 1; number < 100000; number++)
            {
                string candidate = Path.Combine(
                    directory,
                    baseName + " (" + number + ")" + extension);
                if (!File.Exists(candidate))
                {
                    return candidate;
                }
            }
            throw new IOException("无法生成不重复的文件名");
        }

        private static void TrySetLastWriteTime(string path, DateTime modified)
        {
            try
            {
                File.SetLastWriteTime(path, modified);
            }
            catch
            {
            }
        }
    }
}
