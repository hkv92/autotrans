using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoTrans.Core.Models;

namespace AutoTrans.Core.Interfaces
{
    /// <summary>
    /// Enterprise translation service contract
    /// Defines translation capabilities với enterprise patterns (ported from 3old)
    /// </summary>
    public interface ITranslationService
    {
        /// <summary>
        /// Smart translation với automatic language detection
        /// </summary>
        /// <param name="text">Text to translate</param>
        /// <param name="sourceLanguage">Source language code</param>
        /// <param name="targetLanguage">Target language code</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Translation result với metadata</returns>
        Task<TranslationResult> TranslateAsync(
            string text,
            string sourceLanguage,
            string targetLanguage,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Smart translation với auto-detection
        /// </summary>
        /// <param name="text">Text to translate</param>
        /// <param name="primaryLanguage">Primary language preference</param>
        /// <param name="secondaryLanguage">Secondary language preference</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Smart translation result</returns>
        Task<SmartTranslationResult> TranslateSmartAsync(
            string text,
            string primaryLanguage,
            string secondaryLanguage,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Detect language của input text
        /// </summary>
        /// <param name="text">Text to analyze</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Detected language với confidence score</returns>
        Task<LanguageDetectionResult> DetectLanguageAsync(
            string text,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get supported languages
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>List of supported languages</returns>
        Task<IEnumerable<SupportedLanguage>> GetSupportedLanguagesAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Health check cho translation service
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Health status</returns>
        Task<ServiceHealthResult> CheckHealthAsync(
            CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Interface cho dịch vụ lưu trữ lịch sử dịch thuật
    /// </summary>
    public interface ITranslationHistoryService
    {
        /// <summary>
        /// Lưu bản dịch vào lịch sử
        /// </summary>
        /// <param name="translation">Bản dịch cần lưu</param>
        Task SaveTranslationAsync(TranslationModel translation);

        /// <summary>
        /// Lấy lịch sử dịch thuật
        /// </summary>
        /// <param name="limit">Số lượng bản ghi tối đa</param>
        /// <returns>Danh sách lịch sử dịch thuật</returns>
        Task<List<TranslationModel>> GetHistoryAsync(int limit = 100);

        /// <summary>
        /// Xóa lịch sử dịch thuật
        /// </summary>
        Task ClearHistoryAsync();

        /// <summary>
        /// Đánh dấu/bỏ đánh dấu yêu thích
        /// </summary>
        /// <param name="translationId">ID của bản dịch</param>
        /// <param name="isFavorite">Trạng thái yêu thích</param>
        Task ToggleFavoriteAsync(int translationId, bool isFavorite);
    }
}
