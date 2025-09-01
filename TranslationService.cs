using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace AutoTrans;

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
}
