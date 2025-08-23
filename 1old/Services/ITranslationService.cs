using System.Text.Json.Serialization;

namespace AutoTrans.POC.Services
{
    /// <summary>
    /// Translation result model with smart detection
    /// </summary>
    public class TranslationResult
    {
        public string OriginalText { get; set; } = string.Empty;
        public string TranslatedText { get; set; } = string.Empty;
        public string SourceLanguage { get; set; } = "auto";
        public string TargetLanguage { get; set; } = "vi";
        public bool IsSuccess { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;

        // Smart detection fields
        public string DetectedLanguage { get; set; } = string.Empty;
        public double DetectionConfidence { get; set; }
        public string SmartRouting { get; set; } = string.Empty;
    }

    /// <summary>
    /// Google Translate API response structure
    /// </summary>
    public class GoogleTranslateResponse
    {
        [JsonPropertyName("sentences")]
        public List<TranslationSentence>? Sentences { get; set; }

        [JsonPropertyName("src")]
        public string? SourceLanguage { get; set; }
    }

    public class TranslationSentence
    {
        [JsonPropertyName("trans")]
        public string? Translation { get; set; }

        [JsonPropertyName("orig")]
        public string? Original { get; set; }
    }

    /// <summary>
    /// Interface cho Translation Service - giống 1old
    /// </summary>
    public interface ITranslationService
    {
        /// <summary>
        /// Translate text using Google Translate API
        /// </summary>
        Task<TranslationResult> TranslateAsync(string text, string targetLanguage = "vi");

        /// <summary>
        /// Detect language of text
        /// </summary>
        Task<string> DetectLanguageAsync(string text);

        /// <summary>
        /// Get text from clipboard
        /// </summary>
        Task<string> GetClipboardTextAsync();

        /// <summary>
        /// Event khi translation hoàn thành
        /// </summary>
        event Action<TranslationResult>? TranslationCompleted;
    }
}
