using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace cutV.Models
{
    /// <summary>
    /// Kết quả xử lý video scene detection
    /// </summary>
    public class ProcessingResult
    {
        /// <summary>
        /// Thông tin video gốc
        /// </summary>
        public VideoInfo OriginalVideo { get; set; } = new VideoInfo();

        /// <summary>
        /// Danh sách các cảnh đã phát hiện
        /// </summary>
        public List<SceneSegment> DetectedScenes { get; set; } = new List<SceneSegment>();

        /// <summary>
        /// Danh sách subtitles từ file SRT
        /// </summary>
        public SrtSubtitleCollection Subtitles { get; set; } = new SrtSubtitleCollection();

        /// <summary>
        /// Thời gian bắt đầu xử lý
        /// </summary>
        public DateTime StartTime { get; set; }

        /// <summary>
        /// Thời gian kết thúc xử lý
        /// </summary>
        public DateTime EndTime { get; set; }

        /// <summary>
        /// Tổng thời gian xử lý
        /// </summary>
        public TimeSpan ProcessingDuration => EndTime - StartTime;

        /// <summary>
        /// Trạng thái xử lý tổng thể
        /// </summary>
        public ProcessingStatus Status { get; set; } = ProcessingStatus.NotStarted;

        /// <summary>
        /// Thông báo lỗi (nếu có)
        /// </summary>
        public string ErrorMessage { get; set; } = string.Empty;

        /// <summary>
        /// Thư mục chứa các file video đã cắt
        /// </summary>
        public string OutputDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Danh sách đường dẫn các file đã tạo
        /// </summary>
        public List<string> GeneratedFiles { get; set; } = new List<string>();

        /// <summary>
        /// Thống kê xử lý
        /// </summary>
        public ProcessingStatistics Statistics { get; set; } = new ProcessingStatistics();

        /// <summary>
        /// Cấu hình đã sử dụng cho xử lý
        /// </summary>
        public ProcessingConfiguration Configuration { get; set; } = new ProcessingConfiguration();

        /// <summary>
        /// Kiểm tra xử lý có thành công không
        /// </summary>
        public bool IsSuccessful => Status == ProcessingStatus.Completed && 
                                   DetectedScenes.Count > 0 && 
                                   string.IsNullOrEmpty(ErrorMessage);

        /// <summary>
        /// Tạo báo cáo tóm tắt
        /// </summary>
        /// <returns>Chuỗi báo cáo</returns>
        public string GenerateSummaryReport()
        {
            var report = $"=== BÁO CÁO XỬ LÝ VIDEO ===\n";
            report += $"Video: {OriginalVideo.FileName}\n";
            report += $"Thời lượng: {OriginalVideo.Duration:hh\\:mm\\:ss}\n";
            report += $"Số cảnh phát hiện: {DetectedScenes.Count}\n";
            report += $"Số subtitle: {Subtitles.Count}\n";
            report += $"Thời gian xử lý: {ProcessingDuration:hh\\:mm\\:ss}\n";
            report += $"Trạng thái: {Status}\n";
            
            if (!string.IsNullOrEmpty(ErrorMessage))
                report += $"Lỗi: {ErrorMessage}\n";
            
            report += $"File đã tạo: {GeneratedFiles.Count}\n";
            
            return report;
        }
    }

    /// <summary>
    /// Trạng thái xử lý tổng thể
    /// </summary>
    public enum ProcessingStatus
    {
        NotStarted,         // Chưa bắt đầu
        LoadingVideo,       // Đang load video
        DetectingScenes,    // Đang phát hiện cảnh
        ParseingSrt,        // Đang phân tích SRT
        MappingContent,     // Đang map nội dung
        GeneratingFiles,    // Đang tạo file
        Completed,          // Hoàn thành
        Error,              // Có lỗi
        Cancelled           // Đã hủy
    }

    /// <summary>
    /// Thống kê xử lý
    /// </summary>
    public class ProcessingStatistics
    {
        /// <summary>
        /// Số cảnh được phát hiện tự động
        /// </summary>
        public int AutoDetectedScenes { get; set; }

        /// <summary>
        /// Số cảnh có subtitle tương ứng
        /// </summary>
        public int ScenesWithSubtitles { get; set; }

        /// <summary>
        /// Độ chính xác trung bình của scene detection
        /// </summary>
        public double AverageConfidence { get; set; }

        /// <summary>
        /// Tổng dung lượng file đã tạo (bytes)
        /// </summary>
        public long TotalOutputSize { get; set; }

        /// <summary>
        /// Tốc độ xử lý (MB/s)
        /// </summary>
        public double ProcessingSpeed { get; set; }
    }

    /// <summary>
    /// Cấu hình xử lý - Đơn giản theo pattern 1old
    /// </summary>
    public class ProcessingConfiguration : INotifyPropertyChanged
    {
        private double _sceneThreshold = 0.2; // Giá trị mặc định tối ưu

        /// <summary>
        /// Ngưỡng phát hiện cảnh (0.0 - 1.0) - official FFmpeg select+scene range
        /// </summary>
        public double SceneThreshold
        {
            get => _sceneThreshold;
            set => SetProperty(ref _sceneThreshold, value);
        }



        private double _minSceneDuration = 2.0;
        /// <summary>
        /// Độ dài tối thiểu của một cảnh (giây) - đơn giản như 2old
        /// </summary>
        public double MinSceneDuration
        {
            get => _minSceneDuration;
            set => SetProperty(ref _minSceneDuration, value);
        }

        /// <summary>
        /// Có tự động đặt tên file theo SRT không
        /// </summary>
        public bool AutoNameFromSrt { get; set; } = false;

        /// <summary>
        /// Format video output
        /// </summary>
        public string OutputFormat { get; set; } = "mp4";

        private int _outputQuality = 23; // CRF 23 - FFmpeg H.264 default recommended

        /// <summary>
        /// Chất lượng video output (CRF value: 0-51, lower = better quality)
        /// Default: 23 (FFmpeg H.264 recommended)
        /// </summary>
        public int OutputQuality
        {
            get => _outputQuality;
            set => SetProperty(ref _outputQuality, value);
        }

        /// <summary>
        /// FEATURE FLAG: Sử dụng real scene detection thay vì mock scenes
        /// Default: false (safe fallback to mock scenes)
        /// TEMPORARILY ENABLED FOR TESTING
        /// </summary>
        public bool UseRealSceneDetection { get; set; } = true;

        /// <summary>
        /// FEATURE FLAG: Method scene detection sử dụng
        /// "mock" = Mock scenes (fallback, safe)
        /// "select+scene" = FFmpeg select+scene method (current implementation)
        /// </summary>
        public string SceneDetectionMethod { get; set; } = "select+scene";

        /// <summary>
        /// Encoding method được chọn (CPU, GPU, etc.)
        /// DEPRECATED: Use GpuConfigurationService.Instance.GetPreferredOption() instead
        /// Kept for backward compatibility with settings.json
        /// </summary>
        public string SelectedEncodingMethod { get; set; } = "CPU";

        /// <summary>
        /// Codec được chọn (libx264, h264_nvenc, h264_qsv, h264_amf)
        /// DEPRECATED: Use GpuConfigurationService.Instance.GetPreferredCodec() instead
        /// Kept for backward compatibility with settings.json
        /// </summary>
        public string SelectedCodec { get; set; } = "libx264";

        /// <summary>
        /// Có sử dụng AI để đặt tên scenes không
        /// </summary>
        public bool UseAiNaming { get; set; } = false;

        /// <summary>
        /// Model AI được chọn
        /// </summary>
        public string AiModel { get; set; } = "qwen2.5:7b";

        /// <summary>
        /// Temperature cho AI (0.0 - 1.0)
        /// </summary>
        public double AiTemperature { get; set; } = 0.3;

        /// <summary>
        /// Max tokens cho AI response
        /// </summary>
        public int AiMaxTokens { get; set; } = 30;

        /// <summary>
        /// Template prompt được chọn
        /// </summary>
        public string SelectedPromptTemplate { get; set; } = "Cơ bản";

        /// <summary>
        /// Custom prompt (nếu template = "Tùy chỉnh")
        /// </summary>
        public string CustomPrompt { get; set; } = string.Empty;

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        #endregion
    }
}
