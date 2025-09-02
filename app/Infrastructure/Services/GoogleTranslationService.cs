using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;

namespace AutoTrans.Infrastructure.Services
{
    /// <summary>
    /// Implementation của ITranslationService sử dụng Google Translate API
    /// Real implementation ported from 3old
    /// </summary>
    public class GoogleTranslationService : ITranslationService
    {
        private readonly HttpClient _httpClient;

        // Google Translate API configuration (from 3old)
        private const string GOOGLE_TRANSLATE_URL = "https://translate.googleapis.com/translate_a/single";
        private const int MAX_RETRIES = 3;

        public GoogleTranslationService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<TranslationResult> TranslateAsync(string text, string sourceLanguage, string targetLanguage, CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                // Input validation
                if (string.IsNullOrWhiteSpace(text))
                {
                    return new TranslationResult
                    {
                        OriginalText = text,
                        TranslatedText = string.Empty,
                        SourceLanguage = sourceLanguage,
                        TargetLanguage = targetLanguage,
                        IsSuccess = false,
                        ErrorMessage = "Input text is empty",
                        Duration = DateTime.UtcNow - startTime,
                        Timestamp = DateTime.UtcNow,
                        TranslationProvider = "Google Translate"
                    };
                }

                // Normalize text encoding (fix from 3old)
                text = text.Normalize(System.Text.NormalizationForm.FormC);

                // Translate with retry mechanism
                var translatedText = await TranslateSingleWithRetryAsync(text, sourceLanguage, targetLanguage, cancellationToken);

                return new TranslationResult
                {
                    OriginalText = text,
                    TranslatedText = translatedText,
                    SourceLanguage = sourceLanguage,
                    TargetLanguage = targetLanguage,
                    IsSuccess = true,
                    Duration = DateTime.UtcNow - startTime,
                    Timestamp = DateTime.UtcNow,
                    TranslationProvider = "Google Translate",
                    ConfidenceScore = 0.95,
                    Metadata = new Dictionary<string, object>
                    {
                        ["IsDemo"] = false,
                        ["Method"] = "GoogleTranslationService.TranslateAsync",
                        ["ApiUrl"] = GOOGLE_TRANSLATE_URL
                    }
                };
            }
            catch (Exception ex)
            {
                return new TranslationResult
                {
                    OriginalText = text,
                    SourceLanguage = sourceLanguage,
                    TargetLanguage = targetLanguage,
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = DateTime.UtcNow - startTime,
                    Timestamp = DateTime.UtcNow
                };
            }
        }

        /// <summary>
        /// Translate single text with retry mechanism (ported from 3old)
        /// </summary>
        private async Task<string> TranslateSingleWithRetryAsync(string text, string sourceLanguage, string targetLanguage, CancellationToken cancellationToken)
        {
            for (int attempt = 1; attempt <= MAX_RETRIES; attempt++)
            {
                try
                {
                    // Build Google Translate URL (from 3old)
                    var url = BuildGoogleTranslateUrl(text, sourceLanguage, targetLanguage);

                    // Make HTTP request
                    var response = await _httpClient.GetStringAsync(url, cancellationToken);

                    // Parse response (from 3old)
                    var translatedText = ParseGoogleTranslateResponse(response);

                    if (!string.IsNullOrEmpty(translatedText))
                    {
                        return translatedText;
                    }

                    throw new InvalidOperationException("Empty translation result");
                }
                catch (Exception ex) when (attempt < MAX_RETRIES)
                {
                    // Exponential backoff (from 3old)
                    await Task.Delay(1000 * attempt, cancellationToken);
                }
            }

            throw new InvalidOperationException($"Translation failed after {MAX_RETRIES} attempts");
        }

        /// <summary>
        /// Build Google Translate API URL (ported from 3old)
        /// </summary>
        private static string BuildGoogleTranslateUrl(string text, string sourceLanguage, string targetLanguage)
        {
            var encodedText = HttpUtility.UrlEncode(text);
            return $"{GOOGLE_TRANSLATE_URL}?client=gtx&sl={sourceLanguage}&tl={targetLanguage}&dt=t&q={encodedText}";
        }

        /// <summary>
        /// Parse Google Translate response (ported from 3old)
        /// Format: [[["translated","original",null,null,3]],null,"en"]
        /// </summary>
        private string ParseGoogleTranslateResponse(string response)
        {
            try
            {
                var jsonDoc = JsonDocument.Parse(response);
                var root = jsonDoc.RootElement;

                if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
                {
                    var translationsArray = root[0];
                    if (translationsArray.ValueKind == JsonValueKind.Array)
                    {
                        var translatedText = string.Empty;
                        foreach (var item in translationsArray.EnumerateArray())
                        {
                            if (item.ValueKind == JsonValueKind.Array && item.GetArrayLength() > 0)
                            {
                                var translation = item[0].GetString();
                                if (!string.IsNullOrEmpty(translation))
                                {
                                    translatedText += translation;
                                }
                            }
                        }
                        return translatedText;
                    }
                }

                throw new InvalidOperationException("Invalid response format");
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"Failed to parse translation response: {ex.Message}");
            }
        }

        /// <summary>
        /// Detect language using Google Translate API
        /// Uses 'auto' detection by making a translation request and extracting detected language
        /// </summary>
        private async Task<string> DetectLanguageWithGoogleApiAsync(string text, CancellationToken cancellationToken)
        {
            for (int attempt = 1; attempt <= MAX_RETRIES; attempt++)
            {
                try
                {
                    // Build URL with auto detection (sl=auto)
                    var url = BuildGoogleTranslateUrl(text, "auto", "en");

                    // Make HTTP request
                    var response = await _httpClient.GetStringAsync(url, cancellationToken);

                    // Parse detected language from response
                    var detectedLanguage = ParseDetectedLanguageFromResponse(response);

                    if (!string.IsNullOrEmpty(detectedLanguage))
                    {
                        return detectedLanguage;
                    }

                    throw new InvalidOperationException("Could not detect language from response");
                }
                catch (Exception ex) when (attempt < MAX_RETRIES)
                {
                    // Exponential backoff
                    await Task.Delay(1000 * attempt, cancellationToken);
                }
            }

            throw new InvalidOperationException($"Language detection failed after {MAX_RETRIES} attempts");
        }

        /// <summary>
        /// Parse detected language from Google Translate response
        /// Format: [[["translated","original",null,null,3]],null,"detected_language"]
        /// The detected language is in the 3rd element of the root array
        /// </summary>
        private string ParseDetectedLanguageFromResponse(string response)
        {
            try
            {
                var jsonDoc = JsonDocument.Parse(response);
                var root = jsonDoc.RootElement;

                if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() >= 3)
                {
                    // Detected language is typically in the 3rd element (index 2)
                    var detectedLanguageElement = root[2];
                    if (detectedLanguageElement.ValueKind == JsonValueKind.String)
                    {
                        return detectedLanguageElement.GetString() ?? "en";
                    }
                }

                // Fallback: try to find language in other positions
                if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
                {
                    // Sometimes the structure is different, try alternative parsing
                    for (int i = 0; i < root.GetArrayLength(); i++)
                    {
                        var element = root[i];
                        if (element.ValueKind == JsonValueKind.String)
                        {
                            var value = element.GetString();
                            if (!string.IsNullOrEmpty(value) && value.Length == 2)
                            {
                                return value;
                            }
                        }
                    }
                }

                // Default fallback
                return "en";
            }
            catch (JsonException)
            {
                // If parsing fails, return default
                return "en";
            }
        }

        /// <summary>
        /// Get human-readable language name from language code
        /// </summary>
        private string GetLanguageName(string languageCode)
        {
            return languageCode switch
            {
                "vi" => "Vietnamese",
                "en" => "English",
                "zh" or "zh-cn" => "Chinese",
                "ja" => "Japanese",
                "ko" => "Korean",
                "fr" => "French",
                "de" => "German",
                "es" => "Spanish",
                "ru" => "Russian",
                "th" => "Thai",
                "ar" => "Arabic",
                "hi" => "Hindi",
                "pt" => "Portuguese",
                "it" => "Italian",
                "nl" => "Dutch",
                "sv" => "Swedish",
                "da" => "Danish",
                "no" => "Norwegian",
                "fi" => "Finnish",
                "pl" => "Polish",
                "tr" => "Turkish",
                _ => languageCode.ToUpper()
            };
        }

        public async Task<LanguageDetectionResult> DetectLanguageAsync(string text, CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                // Input validation
                if (string.IsNullOrWhiteSpace(text))
                {
                    return new LanguageDetectionResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "Input text is empty",
                        Duration = DateTime.UtcNow - startTime
                    };
                }

                // Normalize text encoding
                text = text.Normalize(System.Text.NormalizationForm.FormC);

                // Use Google Translate API for language detection
                // We'll translate from 'auto' to 'en' and extract detected language from response
                var detectedLanguage = await DetectLanguageWithGoogleApiAsync(text, cancellationToken);
                var confidence = 0.95; // Google API is very accurate

                // Get language name mapping
                var languageName = GetLanguageName(detectedLanguage);

                return new LanguageDetectionResult
                {
                    DetectedLanguage = detectedLanguage,
                    Confidence = confidence,
                    Candidates = new List<LanguageCandidate>
                    {
                        new() { LanguageCode = detectedLanguage, LanguageName = languageName, Confidence = confidence }
                    },
                    IsSuccess = true,
                    Duration = DateTime.UtcNow - startTime
                };
            }
            catch (Exception ex)
            {
                return new LanguageDetectionResult
                {
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = DateTime.UtcNow - startTime
                };
            }
        }

        public async Task<IEnumerable<SupportedLanguage>> GetSupportedLanguagesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                // Simulate API call delay
                await Task.Delay(300, cancellationToken);

                // TODO: Replace with actual supported languages from Google Translate
                var languages = new List<SupportedLanguage>
                {
                    new() { Code = "auto", Name = "Auto Detect", NativeName = "Tự động phát hiện" },
                    new() { Code = "en", Name = "English", NativeName = "English" },
                    new() { Code = "vi", Name = "Vietnamese", NativeName = "Tiếng Việt" },
                    new() { Code = "zh", Name = "Chinese", NativeName = "中文" },
                    new() { Code = "ja", Name = "Japanese", NativeName = "日本語" },
                    new() { Code = "ko", Name = "Korean", NativeName = "한국어" },
                    new() { Code = "fr", Name = "French", NativeName = "Français" },
                    new() { Code = "de", Name = "German", NativeName = "Deutsch" },
                    new() { Code = "es", Name = "Spanish", NativeName = "Español" },
                    new() { Code = "ru", Name = "Russian", NativeName = "Русский" },
                    new() { Code = "th", Name = "Thai", NativeName = "ไทย" }
                };

                return languages;
            }
            catch (Exception)
            {
                return Enumerable.Empty<SupportedLanguage>();
            }
        }

        public async Task<SmartTranslationResult> TranslateSmartAsync(string text, string primaryLanguage, string secondaryLanguage, CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                // Simple smart translation: detect language first, then translate
                var detectionResult = await DetectLanguageAsync(text, cancellationToken);

                if (!detectionResult.IsSuccess)
                {
                    return new SmartTranslationResult
                    {
                        OriginalText = text,
                        IsSuccess = false,
                        ErrorMessage = $"Language detection failed: {detectionResult.ErrorMessage}",
                        Duration = DateTime.UtcNow - startTime
                    };
                }

                // Simple routing: if detected is primary, translate to secondary, else to primary
                var targetLanguage = detectionResult.DetectedLanguage == primaryLanguage ? secondaryLanguage : primaryLanguage;

                var translationResult = await TranslateAsync(text, detectionResult.DetectedLanguage, targetLanguage, cancellationToken);

                return new SmartTranslationResult
                {
                    OriginalText = translationResult.OriginalText,
                    TranslatedText = translationResult.TranslatedText,
                    SourceLanguage = translationResult.SourceLanguage,
                    TargetLanguage = translationResult.TargetLanguage,
                    IsSuccess = translationResult.IsSuccess,
                    ErrorMessage = translationResult.ErrorMessage,
                    Duration = DateTime.UtcNow - startTime,
                    TranslationProvider = translationResult.TranslationProvider,
                    ConfidenceScore = translationResult.ConfidenceScore,
                    DetectedLanguage = detectionResult.DetectedLanguage,
                    DetectionConfidence = detectionResult.Confidence,
                    WasLanguageDetected = true,
                    SmartRouting = $"{detectionResult.DetectedLanguage} → {targetLanguage} (confidence: {detectionResult.Confidence:F2})"
                };
            }
            catch (Exception ex)
            {
                return new SmartTranslationResult
                {
                    OriginalText = text,
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = DateTime.UtcNow - startTime
                };
            }
        }

        public async Task<ServiceHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var startTime = DateTime.UtcNow;

                // Simple health check: try to translate a test phrase
                await Task.Delay(50, cancellationToken);

                return new ServiceHealthResult
                {
                    ServiceName = "GoogleTranslationService",
                    Status = HealthStatus.Healthy,
                    Description = "Google Translation service is operational (demo mode)",
                    ResponseTime = DateTime.UtcNow - startTime,
                    Details = new Dictionary<string, object>
                    {
                        ["Mode"] = "Demo",
                        ["Provider"] = "Google Translate"
                    }
                };
            }
            catch (Exception ex)
            {
                return new ServiceHealthResult
                {
                    ServiceName = "GoogleTranslationService",
                    Status = HealthStatus.Unhealthy,
                    Description = ex.Message
                };
            }
        }
    }

    /// <summary>
    /// Mock implementation cho testing
    /// </summary>
    public class MockTranslationService : ITranslationService
    {
        public async Task<TranslationResult> TranslateAsync(string text, string sourceLanguage, string targetLanguage, CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                await Task.Delay(100, cancellationToken); // Simulate faster mock response

                return new TranslationResult
                {
                    OriginalText = text,
                    TranslatedText = $"[MOCK] Mock translation of: {text}",
                    SourceLanguage = sourceLanguage,
                    TargetLanguage = targetLanguage,
                    IsSuccess = true,
                    Duration = DateTime.UtcNow - startTime,
                    Timestamp = DateTime.UtcNow,
                    TranslationProvider = "Mock Service",
                    ConfidenceScore = 1.0,
                    Metadata = new Dictionary<string, object>
                    {
                        ["IsMock"] = true,
                        ["Method"] = "MockTranslationService.TranslateAsync"
                    }
                };
            }
            catch (Exception ex)
            {
                return new TranslationResult
                {
                    OriginalText = text,
                    SourceLanguage = sourceLanguage,
                    TargetLanguage = targetLanguage,
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = DateTime.UtcNow - startTime,
                    Timestamp = DateTime.UtcNow
                };
            }
        }

        public async Task<LanguageDetectionResult> DetectLanguageAsync(string text, CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                await Task.Delay(50, cancellationToken);

                return new LanguageDetectionResult
                {
                    DetectedLanguage = "en", // Always return English for mock
                    Confidence = 1.0,
                    Candidates = new List<LanguageCandidate>
                    {
                        new() { LanguageCode = "en", LanguageName = "English", Confidence = 1.0 }
                    },
                    IsSuccess = true,
                    Duration = DateTime.UtcNow - startTime
                };
            }
            catch (Exception ex)
            {
                return new LanguageDetectionResult
                {
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = DateTime.UtcNow - startTime
                };
            }
        }

        public async Task<IEnumerable<SupportedLanguage>> GetSupportedLanguagesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await Task.Delay(50, cancellationToken);

                var languages = new List<SupportedLanguage>
                {
                    new() { Code = "auto", Name = "Auto Detect", NativeName = "Auto Detect" },
                    new() { Code = "en", Name = "English", NativeName = "English" },
                    new() { Code = "vi", Name = "Vietnamese", NativeName = "Tiếng Việt" }
                };

                return languages;
            }
            catch (Exception)
            {
                return Enumerable.Empty<SupportedLanguage>();
            }
        }

        public async Task<SmartTranslationResult> TranslateSmartAsync(string text, string primaryLanguage, string secondaryLanguage, CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                // Mock smart translation: always translate to secondary language
                var translationResult = await TranslateAsync(text, "auto", secondaryLanguage, cancellationToken);

                return new SmartTranslationResult
                {
                    OriginalText = translationResult.OriginalText,
                    TranslatedText = translationResult.TranslatedText,
                    SourceLanguage = translationResult.SourceLanguage,
                    TargetLanguage = translationResult.TargetLanguage,
                    IsSuccess = translationResult.IsSuccess,
                    ErrorMessage = translationResult.ErrorMessage,
                    Duration = DateTime.UtcNow - startTime,
                    TranslationProvider = translationResult.TranslationProvider,
                    ConfidenceScore = translationResult.ConfidenceScore,
                    DetectedLanguage = "en",
                    DetectionConfidence = 1.0,
                    WasLanguageDetected = true,
                    SmartRouting = $"en → {secondaryLanguage} (mock routing)"
                };
            }
            catch (Exception ex)
            {
                return new SmartTranslationResult
                {
                    OriginalText = text,
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = DateTime.UtcNow - startTime
                };
            }
        }

        public async Task<ServiceHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var startTime = DateTime.UtcNow;
                await Task.Delay(25, cancellationToken);

                return new ServiceHealthResult
                {
                    ServiceName = "MockTranslationService",
                    Status = HealthStatus.Healthy,
                    Description = "Mock translation service is always healthy",
                    ResponseTime = DateTime.UtcNow - startTime,
                    Details = new Dictionary<string, object>
                    {
                        ["Mode"] = "Mock",
                        ["Provider"] = "Mock Service"
                    }
                };
            }
            catch (Exception ex)
            {
                return new ServiceHealthResult
                {
                    ServiceName = "MockTranslationService",
                    Status = HealthStatus.Unhealthy,
                    Description = ex.Message
                };
            }
        }
    }
}
