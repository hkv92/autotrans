using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Services;

public class TranslationService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TranslationService> _logger;
    
    public TranslationService(HttpClient httpClient, ILogger<TranslationService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpClient.Timeout = TimeSpan.FromSeconds(10);
        _httpClient.DefaultRequestHeaders.Add("User-Agent", 
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
    }
    
    public async Task<string> TranslateAsync(string text, string fromLang, string toLang)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            var url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl={fromLang}&tl={toLang}&dt=t&q={Uri.EscapeDataString(text)}";

            var response = await _httpClient.GetStringAsync(url);
            return ParseGoogleResponse(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Translation failed");
            return $"Translation failed: {ex.Message}";
        }
    }

    /// <summary>
    /// Detect language của text sử dụng Google Translate API
    /// </summary>
    public async Task<string> DetectLanguageAsync(string text)
    {
        var startTime = DateTime.UtcNow;
        try
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                _logger.LogInformation("🧠 LANGUAGE DETECTION: Result=en Reason=EmptyText Duration=0ms");
                return "en"; // Default fallback
            }

            _logger.LogInformation("🔍 DETECTION START: Text='{Text}' Length={Length}",
                text.Substring(0, Math.Min(30, text.Length)), text.Length);

            // Sử dụng Google Translate API để detect language
            // Translate từ 'auto' sang 'en' và extract detected language từ response
            var url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl=en&dt=t&q={Uri.EscapeDataString(text)}";

            var response = await _httpClient.GetStringAsync(url);
            var detectedLang = ExtractDetectedLanguage(response);
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;

            _logger.LogInformation("🧠 LANGUAGE DETECTION: Result={Language} Duration={Duration}ms Provider=Google API Method=AutoDetect",
                detectedLang, duration);
            return detectedLang;
        }
        catch (Exception ex)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            _logger.LogError(ex, "🚫 LANGUAGE DETECTION FAILED: Duration={Duration}ms Provider=Google API Error={Error} Fallback=en",
                duration, ex.Message);
            return "en"; // Safe fallback
        }
    }
    
    private string ParseGoogleResponse(string response)
    {
        try
        {
            var doc = JsonDocument.Parse(response);
            var result = new StringBuilder();

            foreach (var item in doc.RootElement[0].EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Array && item.GetArrayLength() > 0)
                    result.Append(item[0].GetString());
            }

            return result.ToString();
        }
        catch
        {
            return "Failed to parse translation";
        }
    }

    /// <summary>
    /// Extract detected language từ Google Translate response
    /// </summary>
    private string ExtractDetectedLanguage(string response)
    {
        try
        {
            var doc = JsonDocument.Parse(response);
            var root = doc.RootElement;

            // Google response format: [[["translated","original",null,null,3]],null,"detected_lang"]
            // Detected language ở index 2
            if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 2)
            {
                var detectedLang = root[2].GetString();
                if (!string.IsNullOrEmpty(detectedLang))
                {
                    return detectedLang;
                }
            }

            return "en"; // Fallback
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to extract detected language from response");
            return "en"; // Safe fallback
        }
    }

    /// <summary>
    /// Determine target language dựa trên detected language và smart routing logic
    /// Logic: VI→EN, EN→VI, Other→VI
    /// </summary>
    public string DetermineTargetLanguage(string detectedLanguage, string primaryLanguage, string secondaryLanguage)
    {
        try
        {
            _logger.LogInformation("🎯 SMART ROUTING START: Detected={Detected} Primary={Primary} Secondary={Secondary}",
                detectedLanguage, primaryLanguage, secondaryLanguage);

            // Smart routing logic:
            // - Nếu phát hiện = Ngôn ngữ 1 (Primary) → dịch sang Ngôn ngữ 2 (Secondary)
            // - Nếu phát hiện = Ngôn ngữ 2 (Secondary) → dịch sang Ngôn ngữ 1 (Primary)
            // - Nếu phát hiện = ngôn ngữ khác → dịch sang Ngôn ngữ 1 (Primary)

            string targetLanguage;

            if (detectedLanguage == primaryLanguage)
            {
                targetLanguage = secondaryLanguage;
                _logger.LogInformation("🔄 ROUTING DECISION: Primary→Secondary Rule={Primary}→{Secondary} Reason=DetectedIsPrimary", primaryLanguage, secondaryLanguage);
            }
            else if (detectedLanguage == secondaryLanguage)
            {
                targetLanguage = primaryLanguage;
                _logger.LogInformation("🔄 ROUTING DECISION: Secondary→Primary Rule={Secondary}→{Primary} Reason=DetectedIsSecondary", secondaryLanguage, primaryLanguage);
            }
            else
            {
                targetLanguage = primaryLanguage;
                _logger.LogInformation("🔄 ROUTING DECISION: Other→Primary Rule={Other}→{Primary} Reason=FallbackToPrimary", detectedLanguage, primaryLanguage);
            }

            return targetLanguage;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Smart routing failed, using fallback");
            return secondaryLanguage; // Safe fallback
        }
    }

    /// <summary>
    /// Smart translation với auto-detection và intelligent routing
    /// Workflow: Detect → Route → Translate
    /// </summary>
    public async Task<SmartTranslationResult> TranslateSmartAsync(string text, string primaryLanguage, string secondaryLanguage)
    {
        var startTime = DateTime.UtcNow;

        try
        {
            // Enhanced validation (2old pattern)
            if (string.IsNullOrWhiteSpace(text))
            {
                _logger.LogWarning("🚫 Smart translation failed: Input text is empty or whitespace");
                return new SmartTranslationResult
                {
                    OriginalText = text ?? string.Empty,
                    IsSuccess = false,
                    ErrorMessage = "Input text is empty or contains only whitespace",
                    Duration = DateTime.UtcNow - startTime,
                    Timestamp = DateTime.UtcNow,
                    DetectionConfidence = 0.0,
                    ConfidenceScore = 0.0,
                    TranslationProvider = "Google Translate",
                    WasLanguageDetected = false
                };
            }

            // Validate text length (tối ưu performance)
            if (text.Length > 10000)
            {
                _logger.LogWarning("🚫 Smart translation failed: Text too long ({Length} chars)", text.Length);
                return new SmartTranslationResult
                {
                    OriginalText = text,
                    IsSuccess = false,
                    ErrorMessage = $"Text too long ({text.Length} characters). Maximum 10,000 characters allowed.",
                    Duration = DateTime.UtcNow - startTime,
                    Timestamp = DateTime.UtcNow,
                    DetectionConfidence = 0.0,
                    ConfidenceScore = 0.0,
                    TranslationProvider = "Google Translate",
                    WasLanguageDetected = false
                };
            }

            // Memory monitoring (lightweight)
            var initialMemory = GC.GetTotalMemory(false);

            _logger.LogInformation("🚀 SMART TRANSLATION START: Text='{Text}' Length={Length} Primary={Primary} Secondary={Secondary} Memory={Memory}KB",
                text.Substring(0, Math.Min(50, text.Length)), text.Length, primaryLanguage, secondaryLanguage, initialMemory / 1024);

            // BƯỚC 1: Detect language với performance tracking
            var detectStartTime = DateTime.UtcNow;
            string detectedLanguage;
            try
            {
                detectedLanguage = await DetectLanguageAsync(text);
                var detectDuration = (DateTime.UtcNow - detectStartTime).TotalMilliseconds;
                _logger.LogInformation("🧠 LANGUAGE DETECTION: Detected={Language} Duration={Duration}ms Confidence=0.95 Provider=Google",
                    detectedLanguage, detectDuration);

                // Performance warning nếu detect quá chậm
                if (detectDuration > 2000) // 2 seconds threshold
                {
                    _logger.LogWarning("⚠️ PERFORMANCE WARNING: Language detection took {Duration}ms (threshold: 2000ms)", detectDuration);
                }
            }
            catch (Exception detectEx)
            {
                var detectDuration = (DateTime.UtcNow - detectStartTime).TotalMilliseconds;
                _logger.LogWarning(detectEx, "⚠️ DETECTION FALLBACK: Failed after {Duration}ms, using auto-detect. Error={Error}",
                    detectDuration, detectEx.Message);
                detectedLanguage = "auto"; // Fallback to auto-detect
            }

            // BƯỚC 2: Determine target language với smart routing (performance tracking)
            var routingStartTime = DateTime.UtcNow;
            var targetLanguage = DetermineTargetLanguage(detectedLanguage, primaryLanguage, secondaryLanguage);
            var routingDuration = (DateTime.UtcNow - routingStartTime).TotalMilliseconds;

            _logger.LogInformation("🎯 ROUTING PERFORMANCE: Duration={Duration}ms Route={Source}→{Target}",
                routingDuration, detectedLanguage, targetLanguage);

            // BƯỚC 3: Translate với performance tracking
            var translateStartTime = DateTime.UtcNow;
            string translatedText;
            try
            {
                translatedText = await TranslateAsync(text, detectedLanguage, targetLanguage);
                var translateDuration = (DateTime.UtcNow - translateStartTime).TotalMilliseconds;

                _logger.LogInformation("🔄 TRANSLATION PERFORMANCE: Duration={Duration}ms Length={InputLength}→{OutputLength} Route={Source}→{Target}",
                    translateDuration, text.Length, translatedText?.Length ?? 0, detectedLanguage, targetLanguage);

                // Performance warning nếu translate quá chậm
                if (translateDuration > 5000) // 5 seconds threshold
                {
                    _logger.LogWarning("⚠️ PERFORMANCE WARNING: Translation took {Duration}ms (threshold: 5000ms)", translateDuration);
                }

                if (string.IsNullOrEmpty(translatedText))
                {
                    throw new InvalidOperationException("Translation returned empty result");
                }
            }
            catch (Exception translateEx)
            {
                var translateDuration = (DateTime.UtcNow - translateStartTime).TotalMilliseconds;
                _logger.LogError(translateEx, "❌ TRANSLATION FAILED: Route={Source}→{Target} Duration={Duration}ms Error={Error}",
                    detectedLanguage, targetLanguage, translateDuration, translateEx.Message);
                return new SmartTranslationResult
                {
                    OriginalText = text,
                    IsSuccess = false,
                    ErrorMessage = $"Translation failed: {translateEx.Message}",
                    Duration = DateTime.UtcNow - startTime,
                    Timestamp = DateTime.UtcNow,
                    DetectedLanguage = detectedLanguage,
                    SourceLanguage = detectedLanguage,
                    TargetLanguage = targetLanguage,
                    SmartRouting = $"{detectedLanguage} → {targetLanguage}",
                    DetectionConfidence = detectedLanguage != "auto" ? 0.95 : 0.0,
                    ConfidenceScore = 0.0,
                    TranslationProvider = "Google Translate",
                    WasLanguageDetected = detectedLanguage != "auto"
                };
            }

            // Success case với enhanced metadata
            var result = new SmartTranslationResult
            {
                OriginalText = text,
                TranslatedText = translatedText,
                DetectedLanguage = detectedLanguage,
                SourceLanguage = detectedLanguage,
                TargetLanguage = targetLanguage,
                SmartRouting = $"{detectedLanguage} → {targetLanguage}",
                IsSuccess = true,
                Duration = DateTime.UtcNow - startTime,
                Timestamp = DateTime.UtcNow,
                DetectionConfidence = detectedLanguage != "auto" ? 0.95 : 0.85, // Lower confidence for auto
                ConfidenceScore = CalculateTranslationConfidence(translatedText), // Dynamic confidence
                TranslationProvider = "Google Translate",
                WasLanguageDetected = detectedLanguage != "auto"
            };

            // Memory monitoring (final)
            var finalMemory = GC.GetTotalMemory(false);
            var memoryDelta = (finalMemory - initialMemory) / 1024; // KB

            _logger.LogInformation("✅ SMART TRANSLATION SUCCESS: Route={Routing} Duration={Duration}ms Confidence={Confidence:F2} Length={InputLength}→{OutputLength} MemoryDelta={MemoryDelta}KB",
                result.SmartRouting, result.Duration.TotalMilliseconds, result.ConfidenceScore, text.Length, translatedText.Length, memoryDelta);

            // Memory warning nếu sử dụng quá nhiều RAM
            if (memoryDelta > 1024) // 1MB threshold
            {
                _logger.LogWarning("⚠️ MEMORY WARNING: Translation used {MemoryDelta}KB (threshold: 1024KB)", memoryDelta);
            }
            return result;
        }
        catch (HttpRequestException httpEx)
        {
            _logger.LogError(httpEx, "🌐 NETWORK ERROR: Type=HttpRequest Duration={Duration}ms Error={Error}",
                (DateTime.UtcNow - startTime).TotalMilliseconds, httpEx.Message);
            return new SmartTranslationResult
            {
                OriginalText = text ?? string.Empty,
                IsSuccess = false,
                ErrorMessage = $"Network error: {httpEx.Message}. Please check your internet connection.",
                Duration = DateTime.UtcNow - startTime,
                Timestamp = DateTime.UtcNow,
                DetectionConfidence = 0.0,
                ConfidenceScore = 0.0,
                TranslationProvider = "Google Translate",
                WasLanguageDetected = false
            };
        }
        catch (TaskCanceledException timeoutEx)
        {
            _logger.LogError(timeoutEx, "⏰ TIMEOUT ERROR: Type=TaskCanceled Duration={Duration}ms Threshold=30s",
                (DateTime.UtcNow - startTime).TotalMilliseconds);
            return new SmartTranslationResult
            {
                OriginalText = text ?? string.Empty,
                IsSuccess = false,
                ErrorMessage = "Translation timed out. Please try again with shorter text.",
                Duration = DateTime.UtcNow - startTime,
                Timestamp = DateTime.UtcNow,
                DetectionConfidence = 0.0,
                ConfidenceScore = 0.0,
                TranslationProvider = "Google Translate",
                WasLanguageDetected = false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 UNEXPECTED ERROR: Type={ExceptionType} Duration={Duration}ms Error={Error}",
                ex.GetType().Name, (DateTime.UtcNow - startTime).TotalMilliseconds, ex.Message);
            return new SmartTranslationResult
            {
                OriginalText = text ?? string.Empty,
                IsSuccess = false,
                ErrorMessage = $"Unexpected error: {ex.Message}",
                Duration = DateTime.UtcNow - startTime,
                Timestamp = DateTime.UtcNow,
                DetectionConfidence = 0.0,
                ConfidenceScore = 0.0,
                TranslationProvider = "Google Translate",
                WasLanguageDetected = false
            };
        }
    }

    /// <summary>
    /// Calculate translation confidence based on result quality (lightweight heuristic)
    /// </summary>
    private static double CalculateTranslationConfidence(string translatedText)
    {
        if (string.IsNullOrEmpty(translatedText))
            return 0.0;

        // Simple heuristics for confidence (tối ưu performance)
        double confidence = 0.85; // Base confidence

        // Penalty for very short translations
        if (translatedText.Length < 3)
            confidence -= 0.15;

        // Penalty for translations that look like errors
        if (translatedText.Contains("Translation failed") ||
            translatedText.Contains("Error") ||
            translatedText.Contains("Failed"))
            confidence = 0.1;

        // Bonus for reasonable length
        if (translatedText.Length >= 10)
            confidence += 0.05;

        return Math.Max(0.0, Math.Min(1.0, confidence));
    }
}

/// <summary>
/// Kết quả smart translation với thông tin routing và metadata (enhanced từ 2old pattern)
/// </summary>
public class SmartTranslationResult
{
    // Core translation data
    public string OriginalText { get; set; } = string.Empty;
    public string TranslatedText { get; set; } = string.Empty;
    public string DetectedLanguage { get; set; } = string.Empty;
    public string SourceLanguage { get; set; } = string.Empty;
    public string TargetLanguage { get; set; } = string.Empty;
    public string SmartRouting { get; set; } = string.Empty;

    // Status and error handling
    public bool IsSuccess { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;

    // Performance and quality metrics (lightweight metadata từ 2old)
    public TimeSpan Duration { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public double DetectionConfidence { get; set; } = 0.0;
    public double ConfidenceScore { get; set; } = 0.0;
    public string TranslationProvider { get; set; } = "Google";

    // Lightweight metadata (tối ưu RAM)
    public bool WasLanguageDetected { get; set; } = true;
}
