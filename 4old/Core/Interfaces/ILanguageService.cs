using System.Collections.Generic;
using System.Threading.Tasks;
using AutoTrans.Core.Models;

namespace AutoTrans.Core.Interfaces
{
    /// <summary>
    /// Interface cho service quản lý ngôn ngữ
    /// </summary>
    public interface ILanguageService
    {
        /// <summary>
        /// Lấy danh sách tất cả ngôn ngữ được hỗ trợ
        /// </summary>
        /// <returns>Danh sách ngôn ngữ</returns>
        Task<List<LanguageItem>> GetSupportedLanguagesAsync();

        /// <summary>
        /// Lấy thông tin ngôn ngữ theo code
        /// </summary>
        /// <param name="languageCode">Mã ngôn ngữ (vi, en, zh-CN, etc.)</param>
        /// <returns>Thông tin ngôn ngữ hoặc null nếu không tìm thấy</returns>
        Task<LanguageItem?> GetLanguageByCodeAsync(string languageCode);

        /// <summary>
        /// Lấy tên hiển thị của ngôn ngữ
        /// </summary>
        /// <param name="languageCode">Mã ngôn ngữ</param>
        /// <returns>Tên hiển thị</returns>
        string GetLanguageDisplayName(string languageCode);

        /// <summary>
        /// Kiểm tra ngôn ngữ có được hỗ trợ không
        /// </summary>
        /// <param name="languageCode">Mã ngôn ngữ</param>
        /// <returns>True nếu được hỗ trợ</returns>
        bool IsLanguageSupported(string languageCode);

        /// <summary>
        /// Lấy danh sách ngôn ngữ phổ biến (top languages)
        /// </summary>
        /// <returns>Danh sách ngôn ngữ phổ biến</returns>
        Task<List<LanguageItem>> GetPopularLanguagesAsync();

        /// <summary>
        /// Tìm kiếm ngôn ngữ theo tên
        /// </summary>
        /// <param name="searchTerm">Từ khóa tìm kiếm</param>
        /// <returns>Danh sách ngôn ngữ phù hợp</returns>
        Task<List<LanguageItem>> SearchLanguagesAsync(string searchTerm);

        /// <summary>
        /// Lấy ngôn ngữ mặc định của hệ thống
        /// </summary>
        /// <returns>Mã ngôn ngữ mặc định</returns>
        string GetSystemDefaultLanguage();

        /// <summary>
        /// Validate language code format
        /// </summary>
        /// <param name="languageCode">Mã ngôn ngữ cần validate</param>
        /// <returns>True nếu format hợp lệ</returns>
        bool ValidateLanguageCode(string languageCode);
    }
}
