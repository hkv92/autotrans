using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Services;

public class TranslationService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TranslationService> _logger;
    private readonly SettingsService _settingsService;

    // Chunking constants (migrated from old versions)
    private const int MAX_CHUNK_SIZE = 4500; // Safe limit for Google Translate URL

    public TranslationService(HttpClient httpClient, ILogger<TranslationService> logger, SettingsService settingsService)
    {
        _httpClient = httpClient;
        _logger = logger;
        _settingsService = settingsService;
        _httpClient.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
    }

    /// <summary>
    /// Initialize service với settings (gọi sau khi settings đã load)
    /// </summary>
    public void Initialize()
    {
        // Set timeout từ settings
        _httpClient.Timeout = TimeSpan.FromMilliseconds(_settingsService.Current.RequestTimeoutMs);
        _logger.LogInformation("🔧 TRANSLATION: Initialized with timeout {TimeoutMs}ms, endpoint {Endpoint}",
            _settingsService.Current.RequestTimeoutMs, _settingsService.Current.GoogleTranslateEndpoint);
    }
    
    public async Task<string> TranslateAsync(string text, string fromLang, string toLang)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            // Handle large text with chunking
            if (text.Length > MAX_CHUNK_SIZE)
            {
                _logger.LogInformation("🔄 CHUNKING: Text too long ({Length} chars), using chunked translation", text.Length);
                return await TranslateChunkedAsync(text, fromLang, toLang);
            }

            // Sử dụng endpoint từ settings
            var endpoint = _settingsService.Current.GoogleTranslateEndpoint;
            var url = $"{endpoint}?client=gtx&sl={fromLang}&tl={toLang}&dt=t&q={Uri.EscapeDataString(text)}";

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
            var endpoint = _settingsService.Current.GoogleTranslateEndpoint;
            var url = $"{endpoint}?client=gtx&sl=auto&tl=en&dt=t&q={Uri.EscapeDataString(text)}";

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

            var translatedText = result.ToString();

            // Post-process to fix subtitle formatting issues
            return PostProcessSubtitleTranslation(translatedText);
        }
        catch
        {
            return "Failed to parse translation";
        }
    }

    /// <summary>
    /// Post-process translated text to fix subtitle formatting issues
    /// </summary>
    private string PostProcessSubtitleTranslation(string translatedText)
    {
        if (string.IsNullOrEmpty(translatedText))
            return translatedText;

        // Fix timestamp formatting with multiple patterns
        // Pattern 1: "00: 00: 00.000 -> 00: 00: 03.416" (with dots and single arrow)
        var timestampPattern1 = @"(\d{2}):\s*(\d{2}):\s*(\d{2})[,.](\d{3})\s*->\s*(\d{2}):\s*(\d{2}):\s*(\d{2})[,.](\d{3})";
        translatedText = Regex.Replace(translatedText, timestampPattern1, "$1:$2:$3,$4 --> $5:$6:$7,$8");

        // Pattern 2: "00: 00: 00,000 --> 00: 00: 03,416" (with spaces and double arrow)
        var timestampPattern2 = @"(\d{2}):\s*(\d{2}):\s*(\d{2})[,.](\d{3})\s*-->\s*(\d{2}):\s*(\d{2}):\s*(\d{2})[,.](\d{3})";
        translatedText = Regex.Replace(translatedText, timestampPattern2, "$1:$2:$3,$4 --> $5:$6:$7,$8");

        // Pattern 3: Handle cases where only some parts have spaces
        var timestampPattern3 = @"(\d{2}:\d{2}:\d{2}[,.]?\d{3})\s*->\s*(\d{2}:\d{2}:\d{2}[,.]?\d{3})";
        translatedText = Regex.Replace(translatedText, timestampPattern3, "$1 --> $2");

        // Fix dots back to commas in milliseconds
        var millisecondsPattern = @"(\d{2}:\d{2}:\d{2})\.(\d{3})";
        translatedText = Regex.Replace(translatedText, millisecondsPattern, "$1,$2");

        // Fix extra spaces around numbers at start of lines (subtitle sequence numbers)
        translatedText = Regex.Replace(translatedText, @"^\s*(\d+)\s*$", "$1", RegexOptions.Multiline);

        // Fix multiple consecutive empty lines
        translatedText = Regex.Replace(translatedText, @"\r?\n\s*\r?\n\s*\r?\n+", "\r\n\r\n");

        // Ensure proper line endings for subtitles
        translatedText = Regex.Replace(translatedText, @"\r?\n", "\r\n");

        return translatedText;
    }

    /// <summary>
    /// Join translated chunks with proper formatting
    /// </summary>
    private string JoinTranslatedChunks(string[] translatedChunks, string originalText)
    {
        if (translatedChunks == null || translatedChunks.Length == 0)
            return string.Empty;

        if (translatedChunks.Length == 1)
            return translatedChunks[0];

        // Check if original text is subtitle format
        if (IsSubtitleFormat(originalText))
        {
            // For subtitles, join with double newline separator
            var result = new StringBuilder();
            for (int i = 0; i < translatedChunks.Length; i++)
            {
                var chunk = translatedChunks[i]?.Trim();
                if (!string.IsNullOrEmpty(chunk))
                {
                    result.Append(chunk);

                    // Add separator between chunks (but not after the last one)
                    if (i < translatedChunks.Length - 1)
                    {
                        // Ensure proper spacing between subtitle entries
                        if (!chunk.EndsWith("\r\n\r\n") && !chunk.EndsWith("\n\n"))
                        {
                            result.Append("\r\n\r\n");
                        }
                    }
                }
            }
            return result.ToString();
        }
        else
        {
            // For regular text, join without separator
            return string.Join("", translatedChunks);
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

            // Note: Removed 10,000 character limit to support long text translation
            _logger.LogInformation("🔄 SMART TRANSLATION: Processing text with {Length} characters", text.Length);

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

    /// <summary>
    /// Handle large text with chunking (migrated from old versions)
    /// </summary>
    private async Task<string> TranslateChunkedAsync(string text, string fromLang, string toLang)
    {
        try
        {
            var chunks = SplitTextIntoChunks(text, MAX_CHUNK_SIZE);
            _logger.LogInformation("🔄 CHUNKING: Split text into {ChunkCount} chunks", chunks.Count);

            // Translate chunks in parallel with concurrency limit
            var semaphore = new SemaphoreSlim(3, 3); // Max 3 concurrent translations
            var translatedChunks = new string[chunks.Count];

            var tasks = chunks.Select(async (chunk, index) =>
            {
                await semaphore.WaitAsync();
                try
                {
                    _logger.LogInformation("🔄 CHUNKING: Translating chunk {Index}/{Total} ({Length} chars)",
                        index + 1, chunks.Count, chunk.Length);

                    var chunkResult = await TranslateSingleAsync(chunk, fromLang, toLang);
                    translatedChunks[index] = chunkResult;
                }
                finally
                {
                    semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);

            // Join chunks with proper separator for subtitles
            var result = JoinTranslatedChunks(translatedChunks, text);
            _logger.LogInformation("✅ CHUNKING: Completed chunked translation - {InputLength} → {OutputLength} chars",
                text.Length, result.Length);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ CHUNKING: Chunked translation failed");
            return $"Chunked translation failed: {ex.Message}";
        }
    }

    /// <summary>
    /// Translate single chunk without further chunking
    /// </summary>
    private async Task<string> TranslateSingleAsync(string text, string fromLang, string toLang)
    {
        try
        {
            var endpoint = _settingsService.Current.GoogleTranslateEndpoint;
            var url = $"{endpoint}?client=gtx&sl={fromLang}&tl={toLang}&dt=t&q={Uri.EscapeDataString(text)}";
            var response = await _httpClient.GetStringAsync(url);
            return ParseGoogleResponse(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Single chunk translation failed");
            return text; // Return original text if translation fails
        }
    }

    /// <summary>
    /// Split text into chunks with subtitle-aware splitting
    /// </summary>
    private static List<string> SplitTextIntoChunks(string text, int maxChunkSize)
    {
        var chunks = new List<string>();

        if (text.Length <= maxChunkSize)
        {
            chunks.Add(text);
            return chunks;
        }

        // Check if text looks like subtitle format (SRT/VTT)
        if (IsSubtitleFormat(text))
        {
            return SplitSubtitleIntoChunks(text, maxChunkSize);
        }

        // Fallback to sentence-based splitting for regular text
        return SplitRegularTextIntoChunks(text, maxChunkSize);
    }

    /// <summary>
    /// Check if text appears to be in subtitle format
    /// </summary>
    private static bool IsSubtitleFormat(string text)
    {
        // Look for subtitle patterns:
        // 1. Numeric sequence at start of line
        // 2. Timestamp format (SRT: 00:00:00,000 --> 00:00:03,416 or VTT: 00:00:00.000 --> 00:00:03.416)
        var subtitlePattern = @"^\d+\s*\r?\n\d{2}:\d{2}:\d{2}[,.]\d{3}\s*-->\s*\d{2}:\d{2}:\d{2}[,.]\d{3}";
        return Regex.IsMatch(text, subtitlePattern, RegexOptions.Multiline);
    }

    /// <summary>
    /// Split subtitle text into chunks while preserving subtitle entry boundaries
    /// </summary>
    private static List<string> SplitSubtitleIntoChunks(string text, int maxChunkSize)
    {
        var chunks = new List<string>();

        // Split into subtitle entries (number + timestamp + content + empty line)
        var subtitlePattern = @"(\d+\s*\r?\n\d{2}:\d{2}:\d{2}[,.]\d{3}\s*-->\s*\d{2}:\d{2}:\d{2}[,.]\d{3}\s*\r?\n(?:(?!\d+\s*\r?\n\d{2}:\d{2}:\d{2}).)*?)(?=\r?\n\r?\n\d+\s*\r?\n|\r?\n*$)";
        var matches = Regex.Matches(text, subtitlePattern, RegexOptions.Multiline | RegexOptions.Singleline);

        if (matches.Count == 0)
        {
            // Fallback if regex doesn't match - split by double newlines
            var fallbackEntries = text.Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
            return SplitEntriesIntoChunks(fallbackEntries, maxChunkSize);
        }

        var entries = matches.Cast<Match>().Select(m => m.Value.Trim()).ToArray();
        return SplitEntriesIntoChunks(entries, maxChunkSize);
    }

    /// <summary>
    /// Split subtitle entries into chunks
    /// </summary>
    private static List<string> SplitEntriesIntoChunks(string[] entries, int maxChunkSize)
    {
        var chunks = new List<string>();
        var currentChunk = new StringBuilder();

        foreach (var entry in entries)
        {
            var entryWithSeparator = entry + "\r\n\r\n";

            // If adding this entry would exceed chunk size and we have content, start new chunk
            if (currentChunk.Length + entryWithSeparator.Length > maxChunkSize && currentChunk.Length > 0)
            {
                chunks.Add(currentChunk.ToString().TrimEnd());
                currentChunk.Clear();
            }

            // If single entry is too large, split it by sentences as fallback
            if (entryWithSeparator.Length > maxChunkSize)
            {
                if (currentChunk.Length > 0)
                {
                    chunks.Add(currentChunk.ToString().TrimEnd());
                    currentChunk.Clear();
                }

                // Split large entry by sentences
                var largeSentenceChunks = SplitRegularTextIntoChunks(entry, maxChunkSize);
                chunks.AddRange(largeSentenceChunks);
            }
            else
            {
                currentChunk.Append(entryWithSeparator);
            }
        }

        if (currentChunk.Length > 0)
        {
            chunks.Add(currentChunk.ToString().TrimEnd());
        }

        return chunks;
    }

    /// <summary>
    /// Split regular text into chunks using sentence boundaries
    /// </summary>
    private static List<string> SplitRegularTextIntoChunks(string text, int maxChunkSize)
    {
        var chunks = new List<string>();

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
