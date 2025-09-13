using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace autoTrans.Services;

public class TranslationService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TranslationService> _logger;
    private readonly SettingsService _settingsService;

    // Chunking constants (migrated from AutoTrans WPF)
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
            _logger.LogError(ex, "🚫 TRANSLATION: Failed to translate text");
            return $"Translation failed: {ex.Message}";
        }
    }

    /// <summary>
    /// Detect language của text sử dụng Google Translate API
    /// </summary>
    public async Task<string> DetectLanguageAsync(string text)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(text))
                return "unknown";

            var startTime = DateTime.UtcNow;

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
            _logger.LogError(ex, "🚫 LANGUAGE DETECTION: Failed to detect language");
            return "unknown";
        }
    }

    /// <summary>
    /// Chunked translation cho text dài
    /// </summary>
    private async Task<string> TranslateChunkedAsync(string text, string fromLang, string toLang)
    {
        try
        {
            var chunks = SplitTextIntoChunks(text, MAX_CHUNK_SIZE);
            var translatedChunks = new List<string>();

            _logger.LogInformation("🔄 CHUNKING: Split text into {ChunkCount} chunks", chunks.Count);

            for (int i = 0; i < chunks.Count; i++)
            {
                var chunk = chunks[i];
                _logger.LogDebug("🔄 CHUNKING: Translating chunk {Index}/{Total} ({Length} chars)", 
                    i + 1, chunks.Count, chunk.Length);

                var translatedChunk = await TranslateAsync(chunk, fromLang, toLang);
                translatedChunks.Add(translatedChunk);

                // Small delay between chunks to avoid rate limiting
                if (i < chunks.Count - 1)
                {
                    await Task.Delay(100);
                }
            }

            var result = string.Join(" ", translatedChunks);
            _logger.LogInformation("✅ CHUNKING: Completed chunked translation ({Length} chars → {ResultLength} chars)", 
                text.Length, result.Length);
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🚫 CHUNKING: Failed chunked translation");
            return $"Chunked translation failed: {ex.Message}";
        }
    }

    /// <summary>
    /// Split text into chunks while preserving sentence boundaries
    /// </summary>
    private List<string> SplitTextIntoChunks(string text, int maxChunkSize)
    {
        var chunks = new List<string>();
        
        if (text.Length <= maxChunkSize)
        {
            chunks.Add(text);
            return chunks;
        }

        // Try to split by sentences first
        var sentences = text.Split(new[] { '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries);
        
        var currentChunk = new StringBuilder();
        
        foreach (var sentence in sentences)
        {
            var sentenceWithPunctuation = sentence.Trim() + ".";
            
            // If adding this sentence would exceed the limit
            if (currentChunk.Length + sentenceWithPunctuation.Length > maxChunkSize)
            {
                // Save current chunk if it has content
                if (currentChunk.Length > 0)
                {
                    chunks.Add(currentChunk.ToString().Trim());
                    currentChunk.Clear();
                }
                
                // If single sentence is too long, split by words
                if (sentenceWithPunctuation.Length > maxChunkSize)
                {
                    var words = sentenceWithPunctuation.Split(' ');
                    var wordChunk = new StringBuilder();
                    
                    foreach (var word in words)
                    {
                        if (wordChunk.Length + word.Length + 1 > maxChunkSize)
                        {
                            if (wordChunk.Length > 0)
                            {
                                chunks.Add(wordChunk.ToString().Trim());
                                wordChunk.Clear();
                            }
                        }
                        
                        if (wordChunk.Length > 0) wordChunk.Append(" ");
                        wordChunk.Append(word);
                    }
                    
                    if (wordChunk.Length > 0)
                    {
                        currentChunk.Append(wordChunk.ToString());
                    }
                }
                else
                {
                    currentChunk.Append(sentenceWithPunctuation);
                }
            }
            else
            {
                if (currentChunk.Length > 0) currentChunk.Append(" ");
                currentChunk.Append(sentenceWithPunctuation);
            }
        }
        
        // Add remaining chunk
        if (currentChunk.Length > 0)
        {
            chunks.Add(currentChunk.ToString().Trim());
        }
        
        return chunks;
    }

    /// <summary>
    /// Parse Google Translate API response
    /// </summary>
    private string ParseGoogleResponse(string response)
    {
        try
        {
            // Google Translate response format: [[["translated text","original text",null,null,3]],null,"detected_lang"]
            var jsonDoc = JsonDocument.Parse(response);
            var root = jsonDoc.RootElement;
            
            if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
            {
                var firstArray = root[0];
                if (firstArray.ValueKind == JsonValueKind.Array && firstArray.GetArrayLength() > 0)
                {
                    var translations = new StringBuilder();
                    
                    foreach (var item in firstArray.EnumerateArray())
                    {
                        if (item.ValueKind == JsonValueKind.Array && item.GetArrayLength() > 0)
                        {
                            var translatedText = item[0].GetString();
                            if (!string.IsNullOrEmpty(translatedText))
                            {
                                translations.Append(translatedText);
                            }
                        }
                    }
                    
                    return translations.ToString();
                }
            }
            
            _logger.LogWarning("🚫 PARSING: Unexpected Google Translate response format");
            return "Parsing failed: Unexpected response format";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🚫 PARSING: Failed to parse Google Translate response");
            return $"Parsing failed: {ex.Message}";
        }
    }

    /// <summary>
    /// Extract detected language from Google Translate response
    /// </summary>
    private string ExtractDetectedLanguage(string response)
    {
        try
        {
            // Google response format: [[["translated","original",null,null,3]],null,"detected_lang"]
            var jsonDoc = JsonDocument.Parse(response);
            var root = jsonDoc.RootElement;
            
            if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() >= 3)
            {
                var detectedLang = root[2].GetString();
                return detectedLang ?? "unknown";
            }
            
            return "unknown";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🚫 LANGUAGE DETECTION: Failed to extract detected language");
            return "unknown";
        }
    }
}
