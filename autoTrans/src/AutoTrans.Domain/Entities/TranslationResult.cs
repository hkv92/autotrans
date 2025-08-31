namespace AutoTrans.Domain.Entities;

/// <summary>
/// Domain entity representing a translation result
/// Immutable design for thread safety and memory efficiency
/// </summary>
public record TranslationResult
{
    public Guid RequestId { get; init; }
    
    public string TranslatedText { get; init; } = string.Empty;
    
    public string DetectedSourceLanguage { get; init; } = string.Empty;
    
    public double Confidence { get; init; } = 0.0;
    
    public string Provider { get; init; } = string.Empty;
    
    public TimeSpan ProcessingTime { get; init; }
    
    public DateTime CompletedAt { get; init; } = DateTime.UtcNow;
    
    public bool IsSuccess { get; init; } = true;
    
    public string? ErrorMessage { get; init; }
    
    /// <summary>
    /// Creates a successful translation result
    /// </summary>
    public static TranslationResult Success(
        Guid requestId,
        string translatedText,
        string detectedLanguage,
        string provider,
        TimeSpan processingTime,
        double confidence = 1.0)
    {
        return new TranslationResult
        {
            RequestId = requestId,
            TranslatedText = translatedText,
            DetectedSourceLanguage = detectedLanguage,
            Provider = provider,
            ProcessingTime = processingTime,
            Confidence = confidence,
            IsSuccess = true
        };
    }
    
    /// <summary>
    /// Creates a failed translation result
    /// </summary>
    public static TranslationResult Failure(
        Guid requestId,
        string errorMessage,
        string provider,
        TimeSpan processingTime)
    {
        return new TranslationResult
        {
            RequestId = requestId,
            ErrorMessage = errorMessage,
            Provider = provider,
            ProcessingTime = processingTime,
            IsSuccess = false
        };
    }
}
