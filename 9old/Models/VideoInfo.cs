using System;

namespace cutV.Models
{
    /// <summary>
    /// Thông tin cơ bản về video
    /// </summary>
    public class VideoInfo
    {
        /// <summary>
        /// Đường dẫn đến file video
        /// </summary>
        public string FilePath { get; set; } = string.Empty;

        /// <summary>
        /// Tên file video (không bao gồm đường dẫn)
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// Thời lượng video
        /// </summary>
        public TimeSpan Duration { get; set; }

        /// <summary>
        /// Độ phân giải video (width x height)
        /// </summary>
        public string Resolution { get; set; } = string.Empty;

        /// <summary>
        /// Frame rate của video
        /// </summary>
        public double FrameRate { get; set; }

        /// <summary>
        /// Kích thước file (bytes)
        /// </summary>
        public long FileSize { get; set; }

        /// <summary>
        /// Format video (mp4, avi, mkv, etc.)
        /// </summary>
        public string Format { get; set; } = string.Empty;

        /// <summary>
        /// Đường dẫn đến file SRT tương ứng
        /// </summary>
        public string SrtFilePath { get; set; } = string.Empty;

        /// <summary>
        /// Trạng thái xử lý video
        /// </summary>
        public VideoProcessingStatus Status { get; set; } = VideoProcessingStatus.NotStarted;
    }

    /// <summary>
    /// Trạng thái xử lý video
    /// </summary>
    public enum VideoProcessingStatus
    {
        NotStarted,     // Chưa bắt đầu
        Processing,     // Đang xử lý
        Completed,      // Hoàn thành
        Error,          // Có lỗi
        Cancelled       // Đã hủy
    }
}
