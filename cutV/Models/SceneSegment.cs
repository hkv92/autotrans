using System;

namespace cutV.Models
{
    /// <summary>
    /// Đại diện cho một đoạn cảnh trong video
    /// </summary>
    public class SceneSegment
    {
        /// <summary>
        /// Thời điểm bắt đầu của cảnh
        /// </summary>
        public TimeSpan StartTime { get; set; }

        /// <summary>
        /// Thời điểm kết thúc của cảnh
        /// </summary>
        public TimeSpan EndTime { get; set; }

        /// <summary>
        /// Thời lượng của cảnh
        /// </summary>
        public TimeSpan Duration => EndTime - StartTime;

        /// <summary>
        /// Tên của cảnh (từ SRT hoặc tự động tạo)
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Mô tả chi tiết của cảnh
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Độ tin cậy của việc phát hiện cảnh (0.0 - 1.0)
        /// </summary>
        public double Confidence { get; set; }

        /// <summary>
        /// Đường dẫn đến file video đã cắt (nếu có)
        /// </summary>
        public string OutputFilePath { get; set; } = string.Empty;

        /// <summary>
        /// Có phải là cảnh được phát hiện tự động không
        /// </summary>
        public bool IsAutoDetected { get; set; } = true;

        /// <summary>
        /// Nội dung subtitle tương ứng với cảnh này
        /// </summary>
        public string SubtitleContent { get; set; } = string.Empty;

        /// <summary>
        /// Trạng thái xử lý của cảnh
        /// </summary>
        public SceneStatus Status { get; set; } = SceneStatus.Detected;

        /// <summary>
        /// Tạo tên file output dựa trên tên cảnh
        /// </summary>
        /// <param name="originalFileName">Tên file gốc</param>
        /// <param name="outputDirectory">Thư mục output</param>
        /// <returns>Đường dẫn file output</returns>
        public string GenerateOutputFileName(string originalFileName, string outputDirectory)
        {
            var baseName = System.IO.Path.GetFileNameWithoutExtension(originalFileName);
            var extension = System.IO.Path.GetExtension(originalFileName);
            var safeName = string.IsNullOrEmpty(Name) ? $"Scene_{StartTime:hhmm}" : 
                          System.IO.Path.GetInvalidFileNameChars()
                              .Aggregate(Name, (current, c) => current.Replace(c, '_'));
            
            return System.IO.Path.Combine(outputDirectory, $"{baseName}_{safeName}{extension}");
        }
    }

    /// <summary>
    /// Trạng thái xử lý của cảnh
    /// </summary>
    public enum SceneStatus
    {
        Detected,       // Đã phát hiện
        Processing,     // Đang cắt video
        Completed,      // Đã hoàn thành
        Error,          // Có lỗi
        Skipped         // Bỏ qua
    }
}
