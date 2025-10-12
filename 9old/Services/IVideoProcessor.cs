using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using cutV.Models;

namespace cutV.Services
{
    /// <summary>
    /// Interface cho video processing service
    /// </summary>
    public interface IVideoProcessor
    {
        /// <summary>
        /// Event báo tiến độ xử lý
        /// </summary>
        event EventHandler<ProgressEventArgs>? ProgressChanged;

        /// <summary>
        /// Event báo trạng thái xử lý
        /// </summary>
        event EventHandler<StatusEventArgs>? StatusChanged;

        /// <summary>
        /// Phân tích thông tin video
        /// </summary>
        /// <param name="videoPath">Đường dẫn video</param>
        /// <param name="cancellationToken">Token hủy tác vụ</param>
        /// <returns>Thông tin video</returns>
        Task<VideoInfo> AnalyzeVideoAsync(string videoPath, CancellationToken cancellationToken = default);

        /// <summary>
        /// Phát hiện các cảnh trong video
        /// </summary>
        /// <param name="videoPath">Đường dẫn video</param>
        /// <param name="threshold">Ngưỡng phát hiện (0.0 - 1.0)</param>
        /// <param name="cancellationToken">Token hủy tác vụ</param>
        /// <returns>Danh sách cảnh đã phát hiện</returns>
        Task<List<SceneSegment>> DetectScenesAsync(string videoPath, double threshold = 0.3, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cắt video thành các đoạn theo danh sách cảnh với configuration đầy đủ
        /// </summary>
        /// <param name="videoPath">Đường dẫn video gốc</param>
        /// <param name="scenes">Danh sách cảnh cần cắt</param>
        /// <param name="outputDirectory">Thư mục output</param>
        /// <param name="configuration">Cấu hình xử lý (bao gồm OutputQuality)</param>
        /// <param name="cancellationToken">Token hủy tác vụ</param>
        /// <returns>Danh sách đường dẫn file đã tạo</returns>
        Task<List<string>> SplitVideoAsync(string videoPath, List<SceneSegment> scenes, string outputDirectory, ProcessingConfiguration configuration, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xử lý video hoàn chỉnh (phát hiện cảnh + cắt video)
        /// </summary>
        /// <param name="videoPath">Đường dẫn video</param>
        /// <param name="srtPath">Đường dẫn file SRT (optional)</param>
        /// <param name="outputDirectory">Thư mục output</param>
        /// <param name="configuration">Cấu hình xử lý</param>
        /// <param name="cancellationToken">Token hủy tác vụ</param>
        /// <returns>Kết quả xử lý</returns>
        Task<ProcessingResult> ProcessVideoAsync(string videoPath, string? srtPath, string outputDirectory, ProcessingConfiguration configuration, CancellationToken cancellationToken = default);

        /// <summary>
        /// Kiểm tra file video có hợp lệ không
        /// </summary>
        /// <param name="videoPath">Đường dẫn video</param>
        /// <returns>True nếu hợp lệ</returns>
        Task<bool> IsValidVideoAsync(string videoPath);

        /// <summary>
        /// Lấy danh sách format video được hỗ trợ
        /// </summary>
        /// <returns>Danh sách extension</returns>
        List<string> GetSupportedFormats();

        /// <summary>
        /// Hủy tất cả tác vụ đang chạy
        /// </summary>
        void CancelAllOperations();
    }

    /// <summary>
    /// Event args cho báo tiến độ
    /// </summary>
    public class ProgressEventArgs : EventArgs
    {
        /// <summary>
        /// Phần trăm hoàn thành (0-100)
        /// </summary>
        public double Percentage { get; set; }

        /// <summary>
        /// Thông báo chi tiết
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Tác vụ hiện tại
        /// </summary>
        public string CurrentTask { get; set; } = string.Empty;

        /// <summary>
        /// Thời gian ước tính còn lại
        /// </summary>
        public TimeSpan? EstimatedTimeRemaining { get; set; }
    }

    /// <summary>
    /// Event args cho báo trạng thái
    /// </summary>
    public class StatusEventArgs : EventArgs
    {
        /// <summary>
        /// Trạng thái hiện tại
        /// </summary>
        public ProcessingStatus Status { get; set; }

        /// <summary>
        /// Thông báo trạng thái
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Có phải là lỗi không
        /// </summary>
        public bool IsError { get; set; }

        /// <summary>
        /// Exception (nếu có)
        /// </summary>
        public Exception? Exception { get; set; }
    }
}
