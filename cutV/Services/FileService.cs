using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using cutV.Utils;

namespace cutV.Services
{
    /// <summary>
    /// Service quản lý file I/O operations
    /// </summary>
    public class FileService
    {
        private static readonly string[] VideoExtensions = { ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm", ".m4v" };
        private static readonly string[] SubtitleExtensions = { ".srt", ".vtt", ".ass", ".ssa" };

        /// <summary>
        /// Kiểm tra file có phải là video không
        /// </summary>
        /// <param name="filePath">Đường dẫn file</param>
        /// <returns>True nếu là video</returns>
        public bool IsVideoFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                return false;

            var extension = Path.GetExtension(filePath).ToLower();
            return VideoExtensions.Contains(extension);
        }

        /// <summary>
        /// Kiểm tra file có phải là subtitle không
        /// </summary>
        /// <param name="filePath">Đường dẫn file</param>
        /// <returns>True nếu là subtitle</returns>
        public bool IsSubtitleFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                return false;

            var extension = Path.GetExtension(filePath).ToLower();
            return SubtitleExtensions.Contains(extension);
        }

        /// <summary>
        /// Lấy danh sách extension video được hỗ trợ
        /// </summary>
        /// <returns>Danh sách extension</returns>
        public List<string> GetSupportedVideoExtensions()
        {
            return VideoExtensions.ToList();
        }

        /// <summary>
        /// Lấy danh sách extension subtitle được hỗ trợ
        /// </summary>
        /// <returns>Danh sách extension</returns>
        public List<string> GetSupportedSubtitleExtensions()
        {
            return SubtitleExtensions.ToList();
        }

        /// <summary>
        /// Tạo tên file an toàn (loại bỏ ký tự không hợp lệ)
        /// </summary>
        /// <param name="fileName">Tên file gốc</param>
        /// <param name="maxLength">Độ dài tối đa</param>
        /// <returns>Tên file an toàn</returns>
        public string CreateSafeFileName(string fileName, int maxLength = 100)
        {
            if (string.IsNullOrEmpty(fileName))
                return "untitled";

            // Loại bỏ ký tự không hợp lệ
            var invalidChars = Path.GetInvalidFileNameChars();
            var safeName = invalidChars.Aggregate(fileName, (current, c) => current.Replace(c, '_'));

            // Loại bỏ khoảng trắng thừa
            safeName = System.Text.RegularExpressions.Regex.Replace(safeName, @"\s+", "_");

            // Cắt ngắn nếu quá dài
            if (safeName.Length > maxLength)
                safeName = safeName.Substring(0, maxLength);

            // Loại bỏ dấu chấm ở cuối
            safeName = safeName.TrimEnd('.');

            return string.IsNullOrEmpty(safeName) ? "untitled" : safeName;
        }

        /// <summary>
        /// Tạo đường dẫn output duy nhất (tránh trùng lặp)
        /// </summary>
        /// <param name="directory">Thư mục</param>
        /// <param name="fileName">Tên file</param>
        /// <param name="extension">Extension</param>
        /// <returns>Đường dẫn duy nhất</returns>
        public string CreateUniqueFilePath(string directory, string fileName, string extension)
        {
            var safeFileName = CreateSafeFileName(fileName);
            var basePath = Path.Combine(directory, safeFileName + extension);

            if (!File.Exists(basePath))
                return basePath;

            // Tìm tên file duy nhất
            int counter = 1;
            string uniquePath;
            do
            {
                uniquePath = Path.Combine(directory, $"{safeFileName}_{counter}{extension}");
                counter++;
            } while (File.Exists(uniquePath));

            return uniquePath;
        }

        /// <summary>
        /// Tạo thư mục nếu chưa tồn tại
        /// </summary>
        /// <param name="directoryPath">Đường dẫn thư mục</param>
        /// <returns>True nếu thành công</returns>
        public bool EnsureDirectoryExists(string directoryPath)
        {
            try
            {
                if (!Directory.Exists(directoryPath))
                {
                    Directory.CreateDirectory(directoryPath);
                    Logger.Info("Đã tạo thư mục: {DirectoryPath}", directoryPath);
                }
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Lỗi khi tạo thư mục: {DirectoryPath}", directoryPath);
                return false;
            }
        }

        /// <summary>
        /// Lấy thông tin kích thước file
        /// </summary>
        /// <param name="filePath">Đường dẫn file</param>
        /// <returns>Kích thước file (bytes)</returns>
        public long GetFileSize(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    var fileInfo = new FileInfo(filePath);
                    return fileInfo.Length;
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Lỗi khi lấy kích thước file: {FilePath}", filePath);
            }
            return 0;
        }

        /// <summary>
        /// Format kích thước file thành string dễ đọc
        /// </summary>
        /// <param name="bytes">Kích thước (bytes)</param>
        /// <returns>String format (KB, MB, GB)</returns>
        public string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        /// <summary>
        /// Xóa file an toàn
        /// </summary>
        /// <param name="filePath">Đường dẫn file</param>
        /// <returns>True nếu thành công</returns>
        public bool DeleteFileSafely(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    Logger.Info("Đã xóa file: {FilePath}", filePath);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Lỗi khi xóa file: {FilePath}", filePath);
            }
            return false;
        }

        /// <summary>
        /// Copy file với progress callback
        /// </summary>
        /// <param name="sourcePath">File nguồn</param>
        /// <param name="destinationPath">File đích</param>
        /// <param name="progressCallback">Callback báo tiến độ</param>
        /// <returns>True nếu thành công</returns>
        public async Task<bool> CopyFileWithProgressAsync(string sourcePath, string destinationPath, 
            Action<double>? progressCallback = null)
        {
            try
            {
                const int bufferSize = 1024 * 1024; // 1MB buffer
                var buffer = new byte[bufferSize];

                using var source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read);
                using var destination = new FileStream(destinationPath, FileMode.Create, FileAccess.Write);

                long totalBytes = source.Length;
                long totalBytesRead = 0;
                int bytesRead;

                while ((bytesRead = await source.ReadAsync(buffer, 0, buffer.Length)) > 0)
                {
                    await destination.WriteAsync(buffer, 0, bytesRead);
                    totalBytesRead += bytesRead;

                    if (progressCallback != null && totalBytes > 0)
                    {
                        double progress = (double)totalBytesRead / totalBytes * 100;
                        progressCallback(progress);
                    }
                }

                Logger.Info("Đã copy file: {SourcePath} -> {DestinationPath}", sourcePath, destinationPath);
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Lỗi khi copy file: {SourcePath} -> {DestinationPath}", sourcePath, destinationPath);
                return false;
            }
        }

        /// <summary>
        /// Tìm file SRT tương ứng với video
        /// </summary>
        /// <param name="videoPath">Đường dẫn video</param>
        /// <returns>Đường dẫn SRT nếu tìm thấy</returns>
        public string? FindMatchingSrtFile(string videoPath)
        {
            if (string.IsNullOrEmpty(videoPath) || !File.Exists(videoPath))
                return null;

            var directory = Path.GetDirectoryName(videoPath);
            var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(videoPath);

            if (string.IsNullOrEmpty(directory))
                return null;

            // Tìm file SRT cùng tên
            var srtPath = Path.Combine(directory, fileNameWithoutExtension + ".srt");
            if (File.Exists(srtPath))
                return srtPath;

            // Tìm file SRT trong cùng thư mục
            var srtFiles = Directory.GetFiles(directory, "*.srt");
            if (srtFiles.Length == 1)
                return srtFiles[0];

            return null;
        }
    }
}
