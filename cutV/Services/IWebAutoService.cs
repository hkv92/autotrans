using cutV.Models;

namespace cutV.Services
{
    /// <summary>
    /// Interface cho Web Automation Service - Tự động hóa tương tác với các website AI
    /// Hỗ trợ nhiều website: Gemini, LMArena, ChatGPT, v.v.
    /// </summary>
    public interface IWebAutoService
    {
        /// <summary>
        /// Khởi tạo WebDriver với browser và URL chỉ định
        /// </summary>
        /// <param name="browser">Loại browser (Chrome, Firefox, etc.)</param>
        /// <param name="showBrowser">Hiển thị browser hay chạy headless</param>
        /// <param name="initialUrl">URL ban đầu để mở (optional)</param>
        /// <param name="cancellationToken">Token để hủy quá trình khởi tạo</param>
        Task<bool> InitializeAsync(string browser, bool showBrowser, string? initialUrl = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Mở trang web AI (Gemini, LMArena, ChatGPT, etc.)
        /// </summary>
        /// <param name="targetUrl">URL của trang web AI cần mở</param>
        Task<bool> OpenGeminiAsync(string? targetUrl = null);

        /// <summary>
        /// Gửi prompt đến website AI hiện tại
        /// </summary>
        /// <param name="prompt">Nội dung prompt cần gửi</param>
        /// <param name="cancellationToken">Token để hủy quá trình gửi</param>
        Task<bool> SendPromptAsync(string prompt, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy response từ website AI hiện tại
        /// </summary>
        /// <param name="cancellationToken">Token để hủy quá trình lấy response</param>
        Task<string> GetResponseAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Đóng browser và giải phóng tài nguyên
        /// </summary>
        Task CloseAsync();

        /// <summary>
        /// Ngắt kết nối với browser nhưng KHÔNG đóng browser (giữ Chrome chạy)
        /// </summary>
        Task DetachAsync();

        /// <summary>
        /// Lấy trạng thái kết nối hiện tại
        /// </summary>
        ConnectionStatus GetStatus();

        /// <summary>
        /// Kiểm tra browser đã được khởi tạo chưa
        /// </summary>
        bool IsInitialized { get; }

        /// <summary>
        /// Kết nối với Chrome đang chạy (qua debugging port)
        /// </summary>
        Task<bool> ConnectToExistingBrowserAsync();

        /// <summary>
        /// Lấy URL hiện tại của browser
        /// </summary>
        string? GetCurrentUrl();

        /// <summary>
        /// Lấy URL hiện tại của browser (async version)
        /// </summary>
        Task<string?> GetCurrentUrlAsync();

        /// <summary>
        /// Cố gắng dừng nhẹ nhàng việc AI đang phản hồi (soft stop)
        /// </summary>
        /// <param name="cancellationToken">Token để hủy quá trình dừng</param>
        Task TryAbortGenerationAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Kiểm tra và recovery nếu trang bị về about:blank hoặc trống
        /// </summary>
        /// <param name="targetUrl">URL để recovery (mặc định: Gemini)</param>
        Task<bool> CheckAndRecoverPageAsync(string targetUrl = "https://gemini.google.com");

        /// <summary>
        /// Làm mới trang hiện tại
        /// </summary>
        Task RefreshPageAsync();

        /// <summary>
        /// Chọn model trên website (chỉ hỗ trợ LMArena)
        /// </summary>
        /// <param name="modelName">Tên model cần chọn</param>
        /// <param name="cancellationToken">Token để hủy quá trình chọn model</param>
        Task<bool> SelectModelAsync(string modelName, CancellationToken cancellationToken = default);
    }
}


