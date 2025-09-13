using System;
using System.Threading.Tasks;

namespace AutoTrans.Services
{
    /// <summary>
    /// Interface for translation service
    /// </summary>
    public interface ITranslationService
    {
        /// <summary>
        /// Initialize the translation service
        /// </summary>
        Task InitializeAsync();

        /// <summary>
        /// Translate text to target language
        /// </summary>
        Task<string> TranslateAsync(string text, string targetLanguage);

        /// <summary>
        /// Event fired when translation is completed
        /// </summary>
        event EventHandler<TranslationCompletedEventArgs> TranslationCompleted;

        /// <summary>
        /// Event fired when translation fails
        /// </summary>
        event EventHandler<TranslationFailedEventArgs> TranslationFailed;
    }

    /// <summary>
    /// Event args for translation completed
    /// </summary>
    public class TranslationCompletedEventArgs : EventArgs
    {
        public string OriginalText { get; set; } = string.Empty;
        public string TranslatedText { get; set; } = string.Empty;
        public string TargetLanguage { get; set; } = string.Empty;
    }

    /// <summary>
    /// Event args for translation failed
    /// </summary>
    public class TranslationFailedEventArgs : EventArgs
    {
        public string OriginalText { get; set; } = string.Empty;
        public string Error { get; set; } = string.Empty;
        public Exception? Exception { get; set; }
    }
}
