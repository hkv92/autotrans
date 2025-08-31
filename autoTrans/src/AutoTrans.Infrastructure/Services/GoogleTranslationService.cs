using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Web;
using AutoTrans.Domain.Entities;
using AutoTrans.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Infrastructure.Services;

/// <summary>
/// Google Translate service implementation
/// Optimized for minimal memory usage
/// </summary>
public class GoogleTranslationService : ITranslationService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<GoogleTranslationService> _logger;
    private const string BaseUrl = "https://translate.googleapis.com/translate_a/single";
    
    public string ProviderName => "Google Translate";
    public bool IsAvailable { get; private set; } = true;
    
    public GoogleTranslationService(HttpClient httpClient, ILogger<GoogleTranslationService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        
        // Configure HttpClient for optimal performance
        _httpClient.Timeout = TimeSpan.FromSeconds(10);
        _httpClient.DefaultRequestHeaders.Add("User-Agent", 
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
    }
    
    public async Task<TranslationResult> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            if (!request.IsValid())
            {
                return TranslationResult.Failure(
                    request.Id,
                    "Invalid translation request",
                    ProviderName,
                    stopwatch.Elapsed);
            }
            
            var url = BuildTranslationUrl(request.SourceText, request.SourceLanguage, request.TargetLanguage);
            
            _logger.LogDebug("Sending translation request to Google Translate");
            
            var response = await _httpClient.GetStringAsync(url, cancellationToken);
            var result = ParseResponse(response, request, stopwatch.Elapsed);
            
            _logger.LogDebug("Translation completed in {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);
            
            return result;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error during translation");
            IsAvailable = false;
            return TranslationResult.Failure(request.Id, $"Network error: {ex.Message}", ProviderName, stopwatch.Elapsed);
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Translation request timed out");
            return TranslationResult.Failure(request.Id, "Request timed out", ProviderName, stopwatch.Elapsed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during translation");
            return TranslationResult.Failure(request.Id, $"Translation failed: {ex.Message}", ProviderName, stopwatch.Elapsed);
        }
    }
    
    public async Task<IReadOnlyList<string>> GetSupportedLanguagesAsync(CancellationToken cancellationToken = default)
    {
        // Return commonly supported languages to avoid additional API calls
        return new List<string>
        {
            "auto", "vi", "en", "zh", "ja", "ko", "fr", "de", "es", "ru", "th",
            "ar", "hi", "pt", "it", "nl", "sv", "da", "no", "fi", "pl", "tr"
        }.AsReadOnly();
    }
    
    public async Task<string> DetectLanguageAsync(string text, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new TranslationRequest
            {
                SourceText = text,
                SourceLanguage = "auto",
                TargetLanguage = "en" // Dummy target for detection
            };
            
            var result = await TranslateAsync(request, cancellationToken);
            return result.IsSuccess ? result.DetectedSourceLanguage : "unknown";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Language detection failed");
            return "unknown";
        }
    }
    
    private string BuildTranslationUrl(string text, string sourceLang, string targetLang)
    {
        var encodedText = HttpUtility.UrlEncode(text);
        return $"{BaseUrl}?client=gtx&sl={sourceLang}&tl={targetLang}&dt=t&q={encodedText}";
    }
    
    private TranslationResult ParseResponse(string response, TranslationRequest request, TimeSpan processingTime)
    {
        try
        {
            // Google Translate returns a complex JSON array
            // We'll parse it manually for better performance
            var jsonDoc = JsonDocument.Parse(response);
            var root = jsonDoc.RootElement;
            
            if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0)
            {
                throw new InvalidOperationException("Invalid response format");
            }
            
            var translationsArray = root[0];
            var translatedText = new StringBuilder();
            
            foreach (var translation in translationsArray.EnumerateArray())
            {
                if (translation.ValueKind == JsonValueKind.Array && translation.GetArrayLength() > 0)
                {
                    translatedText.Append(translation[0].GetString());
                }
            }
            
            // Try to get detected language (if available)
            var detectedLang = request.SourceLanguage;
            if (root.GetArrayLength() > 2 && root[2].ValueKind == JsonValueKind.String)
            {
                detectedLang = root[2].GetString() ?? request.SourceLanguage;
            }
            
            return TranslationResult.Success(
                request.Id,
                translatedText.ToString(),
                detectedLang,
                ProviderName,
                processingTime,
                0.95); // Assume high confidence for Google Translate
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse translation response");
            throw new InvalidOperationException("Failed to parse translation response", ex);
        }
    }
}
