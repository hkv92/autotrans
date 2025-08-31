using AutoTrans.Domain.Entities;

namespace AutoTrans.Domain.Interfaces;

/// <summary>
/// Domain interface for translation services
/// Clean contract without infrastructure dependencies
/// </summary>
public interface ITranslationService
{
    /// <summary>
    /// Translates text asynchronously
    /// </summary>
    Task<TranslationResult> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets supported languages
    /// </summary>
    Task<IReadOnlyList<string>> GetSupportedLanguagesAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Detects the language of the given text
    /// </summary>
    Task<string> DetectLanguageAsync(string text, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets the service provider name
    /// </summary>
    string ProviderName { get; }
    
    /// <summary>
    /// Indicates if the service is available
    /// </summary>
    bool IsAvailable { get; }
}
