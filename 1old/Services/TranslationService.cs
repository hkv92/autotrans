using System;
using System.Text;
using System.Text.Json;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;

namespace AutoTrans.POC.Services
{
    /// <summary>
    /// Translation Service implementation - giống 1old Google Translate API
    /// </summary>
    public class TranslationService : ITranslationService, IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly LanguageDetectionService _languageDetection;
        private bool _isDisposed = false;

        public event Action<TranslationResult>? TranslationCompleted;

        public TranslationService()
        {
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36");

            _languageDetection = new LanguageDetectionService();
        }

        /// <summary>
        /// Smart Translation with automatic language detection and routing
        /// </summary>
        public async Task<TranslationResult> TranslateSmartAsync(string text, string language1, string language2)
        {
            var result = new TranslationResult
            {
                OriginalText = text,
                IsSuccess = false
            };

            try
            {
                if (string.IsNullOrWhiteSpace(text))
                {
                    result.ErrorMessage = "Empty text";
                    return result;
                }

                // Detect source language
                var detection = _languageDetection.DetectLanguage(text);
                result.DetectedLanguage = detection.DetectedLanguage;
                result.DetectionConfidence = detection.Confidence;

                // Determine target language using smart logic
                var targetLanguage = _languageDetection.DetermineTargetLanguage(text, language1, language2);
                result.TargetLanguage = targetLanguage;

                // Perform translation
                var translationResult = await TranslateAsync(text, targetLanguage);

                result.TranslatedText = translationResult.TranslatedText;
                result.IsSuccess = translationResult.IsSuccess;
                result.ErrorMessage = translationResult.ErrorMessage;

                // Add smart routing info
                result.SmartRouting = $"{detection.DetectedLanguage} → {targetLanguage} (confidence: {detection.Confidence:F2})";

                TranslationCompleted?.Invoke(result);
                return result;
            }
            catch (Exception ex)
            {
                result.ErrorMessage = $"Smart translation error: {ex.Message}";
                return result;
            }
        }

        /// <summary>
        /// Translate text using Google Translate API - giống 1old implementation
        /// </summary>
        public async Task<TranslationResult> TranslateAsync(string text, string targetLanguage = "vi")
        {
            var result = new TranslationResult
            {
                OriginalText = text,
                TargetLanguage = targetLanguage
            };

            try
            {
                if (string.IsNullOrWhiteSpace(text))
                {
                    result.ErrorMessage = "Text is empty";
                    return result;
                }

                // ENCODING FIX: Normalize input text to prevent corruption
                text = text.Normalize(System.Text.NormalizationForm.FormC);

                // CHUNKING SYSTEM like 1old - handle large text properly
                if (text.Length > 5000)
                {
                    Console.WriteLine($"[TRANSLATION] Large text detected: {text.Length} chars - using chunking");
                    return await TranslateTextChunks(text, targetLanguage);
                }

                // Build Google Translate URL - giống 1old
                var url = "https://translate.googleapis.com/translate_a/single";
                var queryParams = new Dictionary<string, string>
                {
                    ["client"] = "gtx",
                    ["sl"] = "auto",
                    ["tl"] = GetLanguageCode(targetLanguage),
                    ["dt"] = "t",
                    ["q"] = text
                };

                // ENCODING FIX: Ensure proper UTF-8 encoding for URL parameters
                var queryString = string.Join("&", queryParams.Select(kvp =>
                {
                    var encodedValue = Uri.EscapeDataString(kvp.Value);
                    return $"{kvp.Key}={encodedValue}";
                }));
                var fullUrl = $"{url}?{queryString}";

                // Make request
                System.Diagnostics.Debug.WriteLine($"Translation URL: {fullUrl}");
                var response = await _httpClient.GetAsync(fullUrl);
                System.Diagnostics.Debug.WriteLine($"Response Status: {response.StatusCode}");
                response.EnsureSuccessStatusCode();

                // ENCODING FIX: Ensure proper UTF-8 response handling
                var responseBytes = await response.Content.ReadAsByteArrayAsync();
                var responseContent = System.Text.Encoding.UTF8.GetString(responseBytes);
                System.Diagnostics.Debug.WriteLine($"Response Content: {responseContent.Substring(0, Math.Min(200, responseContent.Length))}...");

                // Parse response - giống 1old format
                var translatedText = ParseGoogleTranslateResponse(responseContent);

                if (!string.IsNullOrEmpty(translatedText))
                {
                    // ENCODING FIX: Normalize translated text
                    translatedText = translatedText.Normalize(System.Text.NormalizationForm.FormC);
                    result.TranslatedText = translatedText;
                    result.IsSuccess = true;
                    
                    // Trigger event
                    TranslationCompleted?.Invoke(result);
                }
                else
                {
                    result.ErrorMessage = "Failed to parse translation response";
                }
            }
            catch (Exception ex)
            {
                result.ErrorMessage = $"Translation failed: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"Translation Exception: {ex}");
            }

            return result;
        }

        /// <summary>
        /// Parse Google Translate response - giống 1old implementation
        /// Format: [[["translated text","original text",null,null,1]],null,"en"]
        /// </summary>
        private string ParseGoogleTranslateResponse(string responseContent)
        {
            try
            {
                // Try JSON parsing first
                var jsonDoc = JsonDocument.Parse(responseContent);
                if (jsonDoc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    var outerArray = jsonDoc.RootElement;
                    if (outerArray.GetArrayLength() > 0)
                    {
                        var translationsArray = outerArray[0];
                        if (translationsArray.ValueKind == JsonValueKind.Array)
                        {
                            var translatedText = new StringBuilder();
                            foreach (var item in translationsArray.EnumerateArray())
                            {
                                if (item.ValueKind == JsonValueKind.Array && item.GetArrayLength() > 0)
                                {
                                    var translation = item[0].GetString();
                                    if (!string.IsNullOrEmpty(translation))
                                    {
                                        translatedText.Append(translation);
                                    }
                                }
                            }
                            return translatedText.ToString();
                        }
                    }
                }
            }
            catch
            {
                // Fallback to regex parsing như 1old
                var regex = new System.Text.RegularExpressions.Regex(@"\[\[\[""(.*?)""");
                var match = regex.Match(responseContent);
                if (match.Success)
                {
                    var translatedText = match.Groups[1].Value;
                    // Handle escape characters
                    translatedText = translatedText.Replace("\\n", "\n")
                                                 .Replace("\\\"", "\"")
                                                 .Replace("\\\\", "\\");
                    return translatedText;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Translate large text using chunking system (1old approach)
        /// </summary>
        private async Task<TranslationResult> TranslateTextChunks(string text, string targetLanguage)
        {
            var result = new TranslationResult();

            try
            {
                Console.WriteLine($"[CHUNKING] Starting chunked translation for {text.Length} chars");

                // Split text into chunks like 1old
                var chunks = SplitTextIntoChunks(text);
                Console.WriteLine($"[CHUNKING] Split into {chunks.Count} chunks");

                var translatedChunks = new List<string>();

                // Translate each chunk sequentially (like 1old)
                for (int i = 0; i < chunks.Count; i++)
                {
                    Console.WriteLine($"[CHUNKING] Translating chunk {i + 1}/{chunks.Count} ({chunks[i].Length} chars)");

                    var chunkResult = await TranslateSingleChunk(chunks[i], targetLanguage);
                    if (chunkResult.IsSuccess)
                    {
                        translatedChunks.Add(chunkResult.TranslatedText);
                        Console.WriteLine($"[CHUNKING] Chunk {i + 1} completed successfully");
                    }
                    else
                    {
                        Console.WriteLine($"[CHUNKING] Chunk {i + 1} failed: {chunkResult.ErrorMessage}");
                        result.ErrorMessage = $"Chunk {i + 1} failed: {chunkResult.ErrorMessage}";
                        return result;
                    }
                }

                // Join chunks with separator like 1old
                result.TranslatedText = string.Join("\n\n", translatedChunks);
                result.IsSuccess = true;

                Console.WriteLine($"[CHUNKING] ✅ All chunks completed. Final length: {result.TranslatedText.Length} chars");
            }
            catch (Exception ex)
            {
                result.ErrorMessage = $"Chunked translation failed: {ex.Message}";
                Console.WriteLine($"[CHUNKING] ❌ Error: {ex.Message}");
            }

            return result;
        }

        /// <summary>
        /// Split text into chunks (1old approach)
        /// </summary>
        private List<string> SplitTextIntoChunks(string text)
        {
            var chunks = new List<string>();
            const int targetSize = 4000;        // Target chunk size like 1old
            const int minSize = 2000;           // Minimum acceptable chunk
            const int maxSize = 4800;           // Hard limit (buffer from 5000)

            int start = 0;
            int textLength = text.Length;

            Console.WriteLine($"[CHUNKING] Splitting {textLength} chars with target={targetSize}, min={minSize}, max={maxSize}");

            while (start < textLength)
            {
                int end = start + targetSize;

                if (end >= textLength)
                {
                    // Last chunk - take everything remaining
                    string lastChunk = text.Substring(start).Trim();
                    if (!string.IsNullOrEmpty(lastChunk))
                    {
                        chunks.Add(lastChunk);
                        Console.WriteLine($"[CHUNKING] Last chunk: {lastChunk.Length} chars");
                    }
                    break;
                }

                // Find best break point like 1old
                int breakPoint = FindBestBreakPoint(text, start, end);

                // Ensure minimum chunk size
                if (breakPoint - start < minSize && start + minSize < textLength)
                {
                    breakPoint = start + minSize;
                }

                // Ensure maximum chunk size
                if (breakPoint - start > maxSize)
                {
                    breakPoint = start + maxSize;
                }

                string chunk = text.Substring(start, breakPoint - start).Trim();
                if (!string.IsNullOrEmpty(chunk))
                {
                    chunks.Add(chunk);
                    Console.WriteLine($"[CHUNKING] Chunk {chunks.Count}: {chunk.Length} chars");
                }

                start = breakPoint;
            }

            return chunks;
        }

        /// <summary>
        /// Find best break point for chunking (1old approach)
        /// </summary>
        private int FindBestBreakPoint(string text, int start, int maxEnd)
        {
            // Look for natural break points like 1old
            string[] breakChars = { "\n\n", "\n", ". ", "! ", "? ", "; ", ", " };

            foreach (string breakChar in breakChars)
            {
                int lastIndex = text.LastIndexOf(breakChar, maxEnd - 1, maxEnd - start);
                if (lastIndex > start)
                {
                    return lastIndex + breakChar.Length;
                }
            }

            // No good break point found, use maxEnd
            return maxEnd;
        }

        /// <summary>
        /// Translate single chunk (1old approach)
        /// </summary>
        private async Task<TranslationResult> TranslateSingleChunk(string chunk, string targetLanguage)
        {
            // Use existing TranslateAsync method for single chunk
            return await TranslateAsync(chunk, targetLanguage);
        }

        /// <summary>
        /// Detect language of text
        /// </summary>
        public async Task<string> DetectLanguageAsync(string text)
        {
            try
            {
                // Use same API with English target to detect source language
                var url = "https://translate.googleapis.com/translate_a/single";
                var queryParams = new Dictionary<string, string>
                {
                    ["client"] = "gtx",
                    ["sl"] = "auto",
                    ["tl"] = "en",
                    ["dt"] = "t",
                    ["q"] = text.Length > 500 ? text.Substring(0, 500) : text
                };

                var queryString = string.Join("&", queryParams.Select(kvp =>
                    $"{kvp.Key}={Uri.EscapeDataString(kvp.Value)}"));
                var fullUrl = $"{url}?{queryString}";

                var response = await _httpClient.GetAsync(fullUrl);
                response.EnsureSuccessStatusCode();

                var responseContent = await response.Content.ReadAsStringAsync();
                
                // Parse detected language from response
                var jsonDoc = JsonDocument.Parse(responseContent);
                if (jsonDoc.RootElement.ValueKind == JsonValueKind.Array && 
                    jsonDoc.RootElement.GetArrayLength() >= 3)
                {
                    var detectedLang = jsonDoc.RootElement[2].GetString();
                    return detectedLang ?? "auto";
                }
            }
            catch
            {
                // Ignore detection errors
            }

            return "auto";
        }

        /// <summary>
        /// Get text from clipboard - FIXED for WPF
        /// </summary>
        public async Task<string> GetClipboardTextAsync()
        {
            try
            {
                // Must run on UI thread for clipboard access
                return await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    try
                    {
                        // PRIORITY FIX: Try UnicodeText first for better encoding support
                        if (System.Windows.Clipboard.ContainsText(System.Windows.TextDataFormat.UnicodeText))
                        {
                            var text = System.Windows.Clipboard.GetText(System.Windows.TextDataFormat.UnicodeText);
                            System.Diagnostics.Debug.WriteLine($"Clipboard GetUnicodeText result: '{text}' (Length: {text?.Length ?? 0})");

                            // Validate encoding - ensure proper UTF-16 handling
                            if (!string.IsNullOrEmpty(text))
                            {
                                // Normalize Unicode text to prevent encoding issues
                                text = text.Normalize(System.Text.NormalizationForm.FormC);
                                return text;
                            }
                        }

                        // Fallback to regular text format
                        if (System.Windows.Clipboard.ContainsText(System.Windows.TextDataFormat.Text))
                        {
                            var text = System.Windows.Clipboard.GetText(System.Windows.TextDataFormat.Text);
                            System.Diagnostics.Debug.WriteLine($"Clipboard GetText result: '{text}' (Length: {text?.Length ?? 0})");

                            // Convert to UTF-16 and normalize
                            if (!string.IsNullOrEmpty(text))
                            {
                                // Ensure proper encoding by converting through UTF-8
                                var bytes = System.Text.Encoding.UTF8.GetBytes(text);
                                text = System.Text.Encoding.UTF8.GetString(bytes);
                                text = text.Normalize(System.Text.NormalizationForm.FormC);
                                return text;
                            }
                        }

                        System.Diagnostics.Debug.WriteLine("Clipboard does not contain text");
                        return string.Empty;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Clipboard access exception: {ex.Message}");
                        return string.Empty;
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Clipboard dispatcher exception: {ex.Message}");
                return string.Empty;
            }
        }

        /// <summary>
        /// Get language code for Google Translate
        /// </summary>
        private string GetLanguageCode(string language)
        {
            return language.ToLower() switch
            {
                "vietnamese" or "tiếng việt" or "vi" => "vi",
                "english" or "tiếng anh" or "en" => "en",
                "chinese" or "tiếng trung" or "zh" => "zh",
                "japanese" or "tiếng nhật" or "ja" => "ja",
                "korean" or "tiếng hàn" or "ko" => "ko",
                "french" or "tiếng pháp" or "fr" => "fr",
                "german" or "tiếng đức" or "de" => "de",
                "spanish" or "tiếng tây ban nha" or "es" => "es",
                _ => language
            };
        }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _httpClient?.Dispose();
                _isDisposed = true;
            }
            GC.SuppressFinalize(this);
        }
    }
}
