using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Web;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;

namespace AutoTrans.Infrastructure.Services
{
    /// <summary>
    /// Enterprise translation service implementation
    /// Migrated from 3old với Google Translate API integration
    /// </summary>
    public class TranslationService : ITranslationService
    {
        private readonly ILogger<TranslationService> _logger;
        private readonly HttpClient _httpClient;
        private readonly GoogleTranslationService _googleService;

        // Google Translate API configuration
        private const string GOOGLE_TRANSLATE_URL = "https://translate.googleapis.com/translate_a/single";
        private const int MAX_CHUNK_SIZE = 4500; // Google API limit
        private const int MAX_RETRIES = 3;

        public TranslationService(
            ILogger<TranslationService> logger,
            HttpClient httpClient,
            GoogleTranslationService googleService)
        {
            _logger = logger;
            _httpClient = httpClient;
            _googleService = googleService;

            // Configure HttpClient
            _httpClient.DefaultRequestHeaders.Add("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        }

        /// <summary>
        /// Translate text với Google Translate API (migrated from 3old)
        /// </summary>
        public async Task<TranslationResult> TranslateAsync(
            string text,
            string sourceLanguage,
            string targetLanguage,
            CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                _logger.LogInformation("Starting translation: {Text} from {Source} to {Target}",
                    text.Substring(0, Math.Min(50, text.Length)), sourceLanguage, targetLanguage);

                // DETAILED DEBUG: Log input to translation service
                _logger.LogInformation("🔍 DEBUG TRANSLATION SERVICE INPUT: FullText='{Text}', Length={Length}",
                    text, text.Length);
                _logger.LogInformation("🔍 DEBUG TRANSLATION SERVICE INPUT: Hex bytes=[{HexBytes}]",
                    string.Join(" ", System.Text.Encoding.UTF8.GetBytes(text).Select(b => $"0x{b:X2}")));
                _logger.LogInformation("🔍 DEBUG TRANSLATION SERVICE INPUT: First 3 chars=[{FirstChars}]",
                    string.Join(", ", text.Take(3).Select(c => $"'{c}'(U+{(int)c:X4})")));

                // Input validation
                if (string.IsNullOrWhiteSpace(text))
                {
                    return new TranslationResult
                    {
                        OriginalText = text,
                        SourceLanguage = sourceLanguage,
                        TargetLanguage = targetLanguage,
                        IsSuccess = false,
                        ErrorMessage = "Input text is empty"
                    };
                }

                // Normalize encoding (fix from 3old)
                text = NormalizeText(text);

                // Handle large text với chunking
                if (text.Length > MAX_CHUNK_SIZE)
                {
                    return await TranslateChunkedAsync(text, sourceLanguage, targetLanguage, cancellationToken);
                }

                // Single translation
                var translatedText = await TranslateSingleAsync(text, "auto", targetLanguage, cancellationToken);

                // DETAILED DEBUG: Log translation output from Google
                _logger.LogInformation("🔍 DEBUG TRANSLATION SERVICE OUTPUT: TranslatedText='{Text}', Length={Length}",
                    translatedText, translatedText?.Length ?? 0);
                if (!string.IsNullOrEmpty(translatedText))
                {
                    _logger.LogInformation("🔍 DEBUG TRANSLATION SERVICE OUTPUT: Hex bytes=[{HexBytes}]",
                        string.Join(" ", System.Text.Encoding.UTF8.GetBytes(translatedText).Select(b => $"0x{b:X2}")));
                    _logger.LogInformation("🔍 DEBUG TRANSLATION SERVICE OUTPUT: First 3 chars=[{FirstChars}]",
                        string.Join(", ", translatedText.Take(3).Select(c => $"'{c}'(U+{(int)c:X4})")));
                }

                var result = new TranslationResult
                {
                    OriginalText = text,
                    TranslatedText = translatedText,
                    SourceLanguage = sourceLanguage,
                    TargetLanguage = targetLanguage,
                    IsSuccess = true,
                    Duration = DateTime.UtcNow - startTime,
                    TranslationProvider = "Google",
                    ConfidenceScore = 0.95
                };

                _logger.LogInformation("Translation completed successfully in {Duration}ms",
                    result.Duration.TotalMilliseconds);

                // FINAL DEBUG: Log comparison
                _logger.LogInformation("🔍 DEBUG FINAL COMPARISON: INPUT='{Input}'({InputLen}) → OUTPUT='{Output}'({OutputLen})",
                    text, text.Length, translatedText, translatedText?.Length ?? 0);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Translation failed for text: {Text}", text);

                return new TranslationResult
                {
                    OriginalText = text,
                    SourceLanguage = sourceLanguage,
                    TargetLanguage = targetLanguage,
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = DateTime.UtcNow - startTime
                };
            }
        }

        /// <summary>
        /// Smart translation với auto-detection (migrated from 3old)
        /// </summary>
        public async Task<SmartTranslationResult> TranslateSmartAsync(
            string text,
            string primaryLanguage,
            string secondaryLanguage,
            CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                _logger.LogInformation("Starting smart translation for text: {Text} (Length: {Length})",
                    text.Substring(0, Math.Min(50, text.Length)), text.Length);

                // Check if text needs chunking (3old compatible: >4800 chars)
                if (text.Length > 4800)
                {
                    _logger.LogInformation("Text too long ({Length} chars), using chunked translation", text.Length);
                    return await TranslateSmartChunkedAsync(text, primaryLanguage, secondaryLanguage, cancellationToken);
                }

                // Detect language first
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

                // Smart routing logic (from 3old)
                var targetLanguage = DetermineTargetLanguage(
                    detectionResult.DetectedLanguage, primaryLanguage, secondaryLanguage);

                var reasoning = $"Detected '{detectionResult.DetectedLanguage}' → routing to '{targetLanguage}'";

                // Perform translation - Use "auto" for Google Translate to handle mixed content
                var translationResult = await TranslateAsync(
                    text, "auto", targetLanguage, cancellationToken);

                // Create smart result (3old compatible format)
                var smartResult = new SmartTranslationResult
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
                    // Clean SmartRouting format: "en → vi"
                    SmartRouting = $"{detectionResult.DetectedLanguage} → {targetLanguage}"
                };

                _logger.LogInformation("Smart translation completed: {Reasoning}", reasoning);
                return smartResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Smart translation failed");

                return new SmartTranslationResult
                {
                    OriginalText = text,
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = DateTime.UtcNow - startTime
                };
            }
        }

        /// <summary>
        /// Detect language của text using Google Translate API (updated to use Google only)
        /// </summary>
        public async Task<LanguageDetectionResult> DetectLanguageAsync(
            string text,
            CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                _logger.LogInformation("🔍 Language detection starting via Google Translate API for text: {Text}",
                    text.Substring(0, Math.Min(30, text.Length)));

                // Use Google Translate API for language detection
                var detectionResult = await _googleService.DetectLanguageAsync(text, cancellationToken);

                _logger.LogInformation("🧠 Using Google Translate API detection: {Language} (confidence: {Confidence:F2})",
                    detectionResult.DetectedLanguage, detectionResult.Confidence);

                return new LanguageDetectionResult
                {
                    DetectedLanguage = detectionResult.DetectedLanguage,
                    Confidence = detectionResult.Confidence,
                    Candidates = detectionResult.Candidates?.Select(c => new LanguageCandidate
                    {
                        LanguageCode = c.LanguageCode,
                        LanguageName = c.LanguageName,
                        Confidence = c.Confidence
                    }).ToList() ?? new List<LanguageCandidate>(),
                    IsSuccess = detectionResult.IsSuccess,
                    ErrorMessage = detectionResult.ErrorMessage,
                    Duration = DateTime.UtcNow - startTime
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Google Translate language detection failed");

                return new LanguageDetectionResult
                {
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = DateTime.UtcNow - startTime
                };
            }
        }

        /// <summary>
        /// Get supported languages
        /// </summary>
        public async Task<IEnumerable<SupportedLanguage>> GetSupportedLanguagesAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                // TODO: Load from configuration or API
                await Task.Delay(50, cancellationToken);

                var languages = new List<SupportedLanguage>
                {
                    new() { Code = "en", Name = "English", NativeName = "English" },
                    new() { Code = "vi", Name = "Vietnamese", NativeName = "Tiếng Việt" },
                    new() { Code = "ja", Name = "Japanese", NativeName = "日本語" },
                    new() { Code = "ko", Name = "Korean", NativeName = "한국어" },
                    new() { Code = "zh", Name = "Chinese", NativeName = "中文" },
                    new() { Code = "fr", Name = "French", NativeName = "Français" },
                    new() { Code = "de", Name = "German", NativeName = "Deutsch" },
                    new() { Code = "es", Name = "Spanish", NativeName = "Español" },
                    new() { Code = "ru", Name = "Russian", NativeName = "Русский" },
                    new() { Code = "th", Name = "Thai", NativeName = "ไทย" }
                };

                return languages;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get supported languages");
                return Enumerable.Empty<SupportedLanguage>();
            }
        }

        /// <summary>
        /// Health check
        /// </summary>
        public async Task<ServiceHealthResult> CheckHealthAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var startTime = DateTime.UtcNow;
                
                // Simple health check: try to translate a test phrase
                var testResult = await TranslateAsync("Hello", "en", "vi", cancellationToken);
                
                return new ServiceHealthResult
                {
                    ServiceName = "TranslationService",
                    Status = testResult.IsSuccess ? HealthStatus.Healthy : HealthStatus.Degraded,
                    Description = testResult.IsSuccess ? "Translation service is operational" : $"Translation test failed: {testResult.ErrorMessage}",
                    ResponseTime = DateTime.UtcNow - startTime
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Translation service health check failed");
                
                return new ServiceHealthResult
                {
                    ServiceName = "TranslationService",
                    Status = HealthStatus.Unhealthy,
                    Description = ex.Message
                };
            }
        }

        #region Private Methods

        /// <summary>
        /// Translate single chunk (migrated from 3old)
        /// </summary>
        private async Task<string> TranslateSingleAsync(string text, string sourceLanguage, string targetLanguage, CancellationToken cancellationToken)
        {
            for (int attempt = 1; attempt <= MAX_RETRIES; attempt++)
            {
                try
                {
                    // Build Google Translate URL
                    var url = BuildGoogleTranslateUrl(text, sourceLanguage, targetLanguage);

                    _logger.LogDebug("Calling Google Translate API (attempt {Attempt}): {Url}", attempt, url);

                    // Make HTTP request
                    var response = await _httpClient.GetStringAsync(url, cancellationToken);

                    // DETAILED DEBUG: Log raw Google response
                    _logger.LogInformation("🔍 DEBUG GOOGLE RAW RESPONSE: Length={Length}, Content='{Content}'",
                        response?.Length ?? 0, response?.Substring(0, Math.Min(200, response?.Length ?? 0)));

                    // Parse response
                    var translatedText = ParseGoogleTranslateResponse(response);

                    // DETAILED DEBUG: Log parsed result
                    _logger.LogInformation("🔍 DEBUG GOOGLE PARSED RESULT: TranslatedText='{Text}', Length={Length}",
                        translatedText, translatedText?.Length ?? 0);
                    if (!string.IsNullOrEmpty(translatedText))
                    {
                        _logger.LogInformation("🔍 DEBUG GOOGLE PARSED RESULT: Hex bytes=[{HexBytes}]",
                            string.Join(" ", System.Text.Encoding.UTF8.GetBytes(translatedText).Select(b => $"0x{b:X2}")));
                        _logger.LogInformation("🔍 DEBUG GOOGLE PARSED RESULT: First 3 chars=[{FirstChars}]",
                            string.Join(", ", translatedText.Take(3).Select(c => $"'{c}'(U+{(int)c:X4})")));
                    }

                    if (!string.IsNullOrEmpty(translatedText))
                    {
                        return translatedText;
                    }

                    throw new InvalidOperationException("Empty translation result");
                }
                catch (Exception ex) when (attempt < MAX_RETRIES)
                {
                    _logger.LogWarning("Translation attempt {Attempt} failed: {Error}. Retrying...", attempt, ex.Message);
                    await Task.Delay(1000 * attempt, cancellationToken); // Exponential backoff
                }
            }

            throw new InvalidOperationException($"Translation failed after {MAX_RETRIES} attempts");
        }

        /// <summary>
        /// Build Google Translate API URL (migrated from 3old)
        /// </summary>
        private static string BuildGoogleTranslateUrl(string text, string sourceLanguage, string targetLanguage)
        {
            var encodedText = HttpUtility.UrlEncode(text);
            return $"{GOOGLE_TRANSLATE_URL}?client=gtx&sl={sourceLanguage}&tl={targetLanguage}&dt=t&q={encodedText}";
        }

        /// <summary>
        /// Parse Google Translate response (migrated from 3old)
        /// </summary>
        private string ParseGoogleTranslateResponse(string response)
        {
            try
            {
                // DETAILED DEBUG: Log parsing process
                _logger.LogInformation("🔍 DEBUG PARSE START: Response length={Length}", response?.Length ?? 0);

                // Google returns JSON array format: [[["translated","original",null,null,3]],null,"en"]
                var jsonDoc = JsonDocument.Parse(response);
                var root = jsonDoc.RootElement;

                _logger.LogInformation("🔍 DEBUG PARSE: Root is array={IsArray}, Length={Length}",
                    root.ValueKind == JsonValueKind.Array, root.ValueKind == JsonValueKind.Array ? root.GetArrayLength() : 0);

                if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
                {
                    var firstElement = root[0];
                    _logger.LogInformation("🔍 DEBUG PARSE: FirstElement is array={IsArray}",
                        firstElement.ValueKind == JsonValueKind.Array);

                    if (firstElement.ValueKind == JsonValueKind.Array)
                    {
                        var translations = new StringBuilder();
                        int partIndex = 0;

                        foreach (var item in firstElement.EnumerateArray())
                        {
                            if (item.ValueKind == JsonValueKind.Array && item.GetArrayLength() > 0)
                            {
                                var translatedPart = item[0].GetString();
                                _logger.LogInformation("🔍 DEBUG PARSE: Part[{Index}]='{Part}', Length={Length}",
                                    partIndex, translatedPart, translatedPart?.Length ?? 0);

                                if (!string.IsNullOrEmpty(translatedPart))
                                {
                                    _logger.LogInformation("🔍 DEBUG PARSE: Part[{Index}] hex bytes=[{HexBytes}]",
                                        partIndex, string.Join(" ", System.Text.Encoding.UTF8.GetBytes(translatedPart).Select(b => $"0x{b:X2}")));
                                    translations.Append(translatedPart);
                                }
                                partIndex++;
                            }
                        }

                        var finalResult = translations.ToString();
                        _logger.LogInformation("🔍 DEBUG PARSE FINAL: Result='{Result}', Length={Length}",
                            finalResult, finalResult.Length);
                        _logger.LogInformation("🔍 DEBUG PARSE FINAL: Hex bytes=[{HexBytes}]",
                            string.Join(" ", System.Text.Encoding.UTF8.GetBytes(finalResult).Select(b => $"0x{b:X2}")));

                        return finalResult;
                    }
                }

                throw new InvalidOperationException("Unexpected response format");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to parse Google Translate response: {Response}", response);
                throw new InvalidOperationException($"Failed to parse translation response: {ex.Message}");
            }
        }

        /// <summary>
        /// Normalize text encoding (migrated from 3old)
        /// </summary>
        private static string NormalizeText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            // Fix encoding issues
            text = text.Normalize(NormalizationForm.FormC);

            // Remove BOM if present
            if (text.Length > 0 && text[0] == '\uFEFF')
                text = text.Substring(1);

            return text;
        }

        /// <summary>
        /// Handle large text với chunking (migrated from 3old)
        /// </summary>
        private async Task<TranslationResult> TranslateChunkedAsync(string text, string sourceLanguage, string targetLanguage, CancellationToken cancellationToken)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                _logger.LogInformation("Text too long ({Length} chars), using chunking", text.Length);

                var chunks = SplitTextIntoChunks(text, MAX_CHUNK_SIZE);
                _logger.LogInformation("Split text into {ChunkCount} chunks", chunks.Count);

                // Translate chunks in parallel với concurrency limit (from 3old)
                var semaphore = new SemaphoreSlim(3, 3); // Max 3 concurrent translations

                var tasks = chunks.Select(async (chunk, index) =>
                {
                    await semaphore.WaitAsync(cancellationToken);
                    try
                    {
                        _logger.LogInformation("Translating chunk {Index}/{Total} ({Length} chars)",
                            index + 1, chunks.Count, chunk.Length);

                        var chunkResult = await TranslateSingleAsync(chunk, "auto", targetLanguage, cancellationToken);
                        return new { Index = index, Result = chunkResult };
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });

                var results = await Task.WhenAll(tasks);

                // Reassemble translated text in correct order
                var orderedResults = results.OrderBy(r => r.Index).ToList();
                var finalTranslation = string.Join("", orderedResults.Select(r => r.Result));

                return new TranslationResult
                {
                    OriginalText = text,
                    TranslatedText = finalTranslation,
                    SourceLanguage = sourceLanguage,
                    TargetLanguage = targetLanguage,
                    IsSuccess = true,
                    Duration = DateTime.UtcNow - startTime,
                    TranslationProvider = "Google",
                    ConfidenceScore = 0.95,
                    Metadata = new Dictionary<string, object>
                    {
                        ["ChunkCount"] = chunks.Count,
                        ["OriginalLength"] = text.Length,
                        ["TranslatedLength"] = finalTranslation.Length,
                        ["ParallelProcessing"] = true,
                        ["ConcurrencyLimit"] = 3
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Chunked translation failed");

                return new TranslationResult
                {
                    OriginalText = text,
                    SourceLanguage = sourceLanguage,
                    TargetLanguage = targetLanguage,
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = DateTime.UtcNow - startTime
                };
            }
        }

        /// <summary>
        /// Split text into chunks (migrated from 3old)
        /// </summary>
        private static List<string> SplitTextIntoChunks(string text, int maxChunkSize)
        {
            var chunks = new List<string>();

            if (text.Length <= maxChunkSize)
            {
                chunks.Add(text);
                return chunks;
            }

            // Try to split on sentence boundaries first
            var sentences = Regex.Split(text, @"(?<=[.!?])\s+", RegexOptions.Multiline);
            var currentChunk = new StringBuilder();

            foreach (var sentence in sentences)
            {
                if (currentChunk.Length + sentence.Length > maxChunkSize && currentChunk.Length > 0)
                {
                    chunks.Add(currentChunk.ToString());
                    currentChunk.Clear();
                }

                if (sentence.Length > maxChunkSize)
                {
                    // Split long sentence by words
                    var words = sentence.Split(' ');
                    foreach (var word in words)
                    {
                        if (currentChunk.Length + word.Length + 1 > maxChunkSize && currentChunk.Length > 0)
                        {
                            chunks.Add(currentChunk.ToString());
                            currentChunk.Clear();
                        }

                        if (currentChunk.Length > 0)
                            currentChunk.Append(' ');
                        currentChunk.Append(word);
                    }
                }
                else
                {
                    currentChunk.Append(sentence);
                }
            }

            if (currentChunk.Length > 0)
            {
                chunks.Add(currentChunk.ToString());
            }

            return chunks;
        }

        /// <summary>
        /// Determine target language based on detection (corrected logic)
        /// </summary>
        private string DetermineTargetLanguage(string detectedLanguage, string primaryLanguage, string secondaryLanguage)
        {
            // Smart routing logic:
            // - If detected = primary → translate to secondary
            // - If detected = secondary → translate to primary
            // - If detected = other language → translate to primary (fallback to language 1)
            if (detectedLanguage == primaryLanguage)
                return secondaryLanguage;
            else if (detectedLanguage == secondaryLanguage)
                return primaryLanguage;
            else
                return primaryLanguage; // CORRECTED: Default to primary (language 1) for unknown languages
        }

        /// <summary>
        /// Simple language detection heuristic
        /// </summary>
        private string DetectLanguageHeuristic(string text)
        {
            // Simple heuristic for common languages
            if (Regex.IsMatch(text, @"[\u4e00-\u9fff]")) return "zh"; // Chinese
            if (Regex.IsMatch(text, @"[\u3040-\u309f\u30a0-\u30ff]")) return "ja"; // Japanese
            if (Regex.IsMatch(text, @"[\uac00-\ud7af]")) return "ko"; // Korean
            if (Regex.IsMatch(text, @"[\u0e00-\u0e7f]")) return "th"; // Thai
            if (Regex.IsMatch(text, @"[\u0400-\u04ff]")) return "ru"; // Russian
            if (Regex.IsMatch(text, @"[àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđ]")) return "vi"; // Vietnamese

            return "en"; // Default to English
        }

        /// <summary>
        /// Get language name from code
        /// </summary>
        private string GetLanguageName(string languageCode)
        {
            return languageCode switch
            {
                "en" => "English",
                "vi" => "Vietnamese",
                "zh" => "Chinese",
                "ja" => "Japanese",
                "ko" => "Korean",
                "th" => "Thai",
                "ru" => "Russian",
                "fr" => "French",
                "de" => "German",
                "es" => "Spanish",
                _ => "Unknown"
            };
        }

        /// <summary>
        /// Smart translation với chunking cho long text (3old compatible)
        /// </summary>
        private async Task<SmartTranslationResult> TranslateSmartChunkedAsync(
            string text,
            string primaryLanguage,
            string secondaryLanguage,
            CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                // Detect language using first 500 chars (3old optimization)
                var sampleText = text.Substring(0, Math.Min(500, text.Length));
                var detectionResult = await DetectLanguageAsync(sampleText, cancellationToken);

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

                // Smart routing logic
                var targetLanguage = DetermineTargetLanguage(
                    detectionResult.DetectedLanguage, primaryLanguage, secondaryLanguage);

                // Use regular chunked translation
                var translationResult = await TranslateChunkedAsync(text, detectionResult.DetectedLanguage, targetLanguage, cancellationToken);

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
                    SmartRouting = $"{detectionResult.DetectedLanguage} → {targetLanguage}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Chunked smart translation failed");
                return new SmartTranslationResult
                {
                    OriginalText = text,
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Duration = DateTime.UtcNow - startTime
                };
            }
        }

        #endregion
    }
}
