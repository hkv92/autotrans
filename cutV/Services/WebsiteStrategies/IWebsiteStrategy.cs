using OpenQA.Selenium;
using Serilog;
using System.Collections.Generic;

namespace cutV.Services.WebsiteStrategies
{
    /// <summary>
    /// Interface cho strategy pattern - mỗi website có cách tương tác khác nhau
    /// </summary>
    public interface IWebsiteStrategy
    {
        /// <summary>
        /// Tên website (Gemini, LMArena, ChatGPT, etc.)
        /// </summary>
        string WebsiteName { get; }

        /// <summary>
        /// Lấy danh sách selectors cho input box
        /// </summary>
        List<By> GetInputSelectors();

        /// <summary>
        /// Lấy danh sách selectors cho nút Send
        /// </summary>
        List<By> GetSendButtonSelectors();

        /// <summary>
        /// Lấy danh sách selectors cho nút Stop
        /// </summary>
        List<By> GetStopButtonSelectors();

        /// <summary>
        /// Lấy danh sách selectors cho response content
        /// </summary>
        List<By> GetResponseContentSelectors();

        /// <summary>
        /// Kiểm tra xem website có hỗ trợ nút Stop không
        /// Nếu false, sẽ dùng refresh page thay vì click Stop
        /// </summary>
        bool SupportsStopButton();

        /// <summary>
        /// Kiểm tra xem website có hỗ trợ chọn model không
        /// </summary>
        bool SupportsModelSelection();

        /// <summary>
        /// Lấy danh sách selectors cho model dropdown/select
        /// (DEPRECATED - Dùng SelectModelAsync thay thế)
        /// </summary>
        List<By> GetModelSelectors();

        /// <summary>
        /// Chọn model trên website (mỗi website có logic riêng)
        /// </summary>
        /// <param name="driver">WebDriver instance</param>
        /// <param name="modelName">Tên model cần chọn (ví dụ: "gemini-2.5-flash", "claude-opus-4")</param>
        /// <param name="logger">Logger để ghi log</param>
        /// <returns>True nếu chọn thành công, False nếu thất bại</returns>
        bool SelectModel(IWebDriver driver, string modelName, ILogger logger);
    }
}

