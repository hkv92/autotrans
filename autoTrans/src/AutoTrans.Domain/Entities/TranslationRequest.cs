using System.ComponentModel.DataAnnotations;

namespace AutoTrans.Domain.Entities;

/// <summary>
/// Domain entity representing a translation request
/// Lightweight design for RAM optimization
/// </summary>
public class TranslationRequest
{
    public Guid Id { get; init; } = Guid.NewGuid();
    
    [Required]
    [MaxLength(10000)]
    public string SourceText { get; init; } = string.Empty;
    
    [Required]
    [MaxLength(10)]
    public string SourceLanguage { get; init; } = "auto";
    
    [Required]
    [MaxLength(10)]
    public string TargetLanguage { get; init; } = "vi";
    
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    
    public string? UserId { get; init; }
    
    /// <summary>
    /// Validates the translation request
    /// </summary>
    public bool IsValid()
    {
        return !string.IsNullOrWhiteSpace(SourceText) &&
               !string.IsNullOrWhiteSpace(SourceLanguage) &&
               !string.IsNullOrWhiteSpace(TargetLanguage) &&
               SourceText.Length <= 10000;
    }
    
    /// <summary>
    /// Creates a cache key for this request
    /// </summary>
    public string GetCacheKey()
    {
        return $"{SourceLanguage}:{TargetLanguage}:{SourceText.GetHashCode()}";
    }
}
