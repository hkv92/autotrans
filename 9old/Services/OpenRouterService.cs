using System.Net.Http;
using System.Text;
using System.Text.Json;
using cutV.Models;
using Serilog;

namespace cutV.Services
{
    /// <summary>
    /// OpenRouter API Service Implementation
    /// </summary>
    public class OpenRouterService : IOpenRouterService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger _logger;
        private readonly SettingsService _settingsService;

        private const string BaseUrl = "https://openrouter.ai/api/v1/chat/completions";

        public OpenRouterService(HttpClient httpClient, ILogger logger, SettingsService settingsService)
        {
            _httpClient = httpClient;
            _logger = logger;
            _settingsService = settingsService;
        }

        /// <summary>
        /// Generate AI response using OpenRouter API (Legacy - for video naming)
        /// </summary>
        public async Task<AiGenerationResult> GenerateAsync(
            string content,
            string model,
            string template,
            string customPrompt,
            double temperature,
            int maxTokens,
            int maxRetries = 3,
            CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                if (!IsConfigured())
                {
                    return AiGenerationResult.Failure("OpenRouter chưa được cấu hình. Vui lòng thiết lập API Key.");
                }

                // Extract actual model ID from display name
                var actualModelId = OpenRouterModels.ExtractModelId(model);
                
                _logger.Information("🌐 OPENROUTER: Starting generation with model {Model}", actualModelId);

                // Build prompt from template
                var prompt = BuildPrompt(template, customPrompt, content, maxTokens);

                // Create request
                var request = new OpenRouterRequest
                {
                    Model = actualModelId,
                    Messages = new List<OpenRouterMessage>
                    {
                        new OpenRouterMessage
                        {
                            Role = "user",
                            Content = prompt
                        }
                    },
                    Temperature = temperature,
                    MaxTokens = maxTokens
                };

                // Attempt generation with retries
                for (int attempt = 1; attempt <= maxRetries; attempt++)
                {
                    try
                    {
                        _logger.Information("🌐 OPENROUTER: Attempt {Attempt}/{MaxRetries} with model {Model}", 
                            attempt, maxRetries, actualModelId);

                        var response = await CallOpenRouterApiAsync(request, cancellationToken);
                        
                        if (response != null && response.Choices?.Any() == true)
                        {
                            var choice = response.Choices.First();
                            
                            if (choice.Error != null)
                            {
                                _logger.Warning("🌐 OPENROUTER: API returned error: {Error}", choice.Error.Message);
                                if (attempt == maxRetries)
                                {
                                    return AiGenerationResult.Failure($"OpenRouter API Error: {choice.Error.Message}");
                                }
                                continue;
                            }

                            if (choice.Message?.Content != null)
                            {
                                var processingTime = (DateTime.UtcNow - startTime).TotalMilliseconds;
                                
                                _logger.Information("✅ OPENROUTER: Generation successful in {Time}ms", processingTime);
                                
                                return AiGenerationResult.Success(
                                    choice.Message.Content.Trim(),
                                    (int)processingTime
                                );
                            }
                        }

                        _logger.Warning("🌐 OPENROUTER: Empty response on attempt {Attempt}", attempt);
                        
                        if (attempt < maxRetries)
                        {
                            await Task.Delay(1000 * attempt, cancellationToken); // Exponential backoff
                        }
                    }
                    catch (HttpRequestException ex)
                    {
                        _logger.Warning(ex, "🌐 OPENROUTER: HTTP error on attempt {Attempt}: {Error}", attempt, ex.Message);
                        
                        if (attempt == maxRetries)
                        {
                            return AiGenerationResult.Failure($"Network error: {ex.Message}");
                        }
                        
                        await Task.Delay(2000 * attempt, cancellationToken);
                    }
                    catch (TaskCanceledException)
                    {
                        _logger.Warning("🌐 OPENROUTER: Request cancelled on attempt {Attempt}", attempt);
                        return AiGenerationResult.Failure("Request was cancelled");
                    }
                }

                return AiGenerationResult.Failure($"Failed after {maxRetries} attempts");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "💥 OPENROUTER: Unexpected error during generation");
                return AiGenerationResult.Failure($"Unexpected error: {ex.Message}");
            }
        }

        /// <summary>
        /// Generate AI response for pure chat (NEW - no template processing)
        /// </summary>
        public async Task<AiGenerationResult> GenerateChatAsync(
            string userMessage,
            string model,
            string systemPrompt,
            double temperature,
            int maxTokens,
            int maxRetries = 3,
            CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                if (!IsConfigured())
                {
                    return AiGenerationResult.Failure("OpenRouter chưa được cấu hình. Vui lòng thiết lập API Key.");
                }

                // Extract actual model ID from display name
                var actualModelId = OpenRouterModels.ExtractModelId(model);

                _logger.Information("💬 OPENROUTER CHAT: Starting chat with model {Model}", actualModelId);

                // Create messages array for chat
                var messages = new List<OpenRouterMessage>();

                // Add system message if provided
                if (!string.IsNullOrWhiteSpace(systemPrompt))
                {
                    messages.Add(new OpenRouterMessage
                    {
                        Role = "system",
                        Content = systemPrompt
                    });
                }

                // Add user message
                messages.Add(new OpenRouterMessage
                {
                    Role = "user",
                    Content = userMessage
                });

                // Create request
                var request = new OpenRouterRequest
                {
                    Model = actualModelId,
                    Messages = messages,
                    Temperature = temperature,
                    MaxTokens = maxTokens
                };

                // If planner requires strict JSON, enable JSON mode (OpenRouter structured outputs)
                if (!string.IsNullOrWhiteSpace(systemPrompt) && systemPrompt.Contains("JSON Tool Planner", StringComparison.OrdinalIgnoreCase))
                {
                    request.ResponseFormat = new OpenRouterResponseFormat { Type = "json_object" };
                }

                // Call API with retry logic
                OpenRouterResponse? response = null;
                Exception? lastException = null;

                for (int attempt = 1; attempt <= maxRetries; attempt++)
                {
                    try
                    {
                        response = await CallOpenRouterApiAsync(request, cancellationToken);
                        if (response?.Choices?.Any() == true)
                        {
                            break; // Success
                        }
                    }
                    catch (Exception ex)
                    {
                        lastException = ex;
                        _logger.Warning("⚠️ OPENROUTER CHAT: Attempt {Attempt}/{MaxRetries} failed: {Error}", attempt, maxRetries, ex.Message);

                        if (attempt < maxRetries)
                        {
                            await Task.Delay(1000 * attempt, cancellationToken); // Exponential backoff
                        }
                    }
                }

                // Process response
                if (response?.Choices?.Any() == true)
                {
                    var choice = response.Choices.First();
                    if (choice.Message != null)
                    {
                        var processingTime = (int)(DateTime.UtcNow - startTime).TotalMilliseconds;
                        _logger.Information("✅ OPENROUTER CHAT: Generation successful in {Time}ms", processingTime);

                        return AiGenerationResult.Success(choice.Message.Content, processingTime);
                    }
                }

                // If we get here, all attempts failed
                var errorMessage = lastException?.Message ?? "Unknown error occurred";
                _logger.Error("❌ OPENROUTER CHAT: All {MaxRetries} attempts failed. Last error: {Error}", maxRetries, errorMessage);
                return AiGenerationResult.Failure($"OpenRouter chat failed after {maxRetries} attempts: {errorMessage}");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "💥 OPENROUTER CHAT: Unexpected error during chat generation");
                return AiGenerationResult.Failure($"Unexpected error: {ex.Message}");
            }
        }

        /// <summary>
        /// Test API connection
        /// </summary>
        public async Task<bool> TestConnectionAsync(string apiKey, CancellationToken cancellationToken = default)
        {
            try
            {
                var testRequest = new OpenRouterRequest
                {
                    Model = "openai/gpt-4o-mini", // Use a small, fast model for testing
                    Messages = new List<OpenRouterMessage>
                    {
                        new OpenRouterMessage
                        {
                            Role = "user",
                            Content = "Hello"
                        }
                    },
                    MaxTokens = 5
                };

                var tempSettings = new OpenRouterSettings
                {
                    ApiKey = apiKey,
                    SiteUrl = "cutV-app",
                    SiteTitle = "cutV Video Processing Tool",
                    IsEnabled = true
                };
                var response = await CallOpenRouterApiAsync(testRequest, cancellationToken, tempSettings);
                
                return response?.Choices?.Any() == true;
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "🌐 OPENROUTER: Connection test failed");
                return false;
            }
        }

        /// <summary>
        /// Get available OpenRouter models
        /// </summary>
        public List<string> GetAvailableModels()
        {
            return OpenRouterModels.GetAllDisplayNames();
        }

        /// <summary>
        /// Check if OpenRouter is configured
        /// </summary>
        public bool IsConfigured()
        {
            var settings = _settingsService.Current;
            return !string.IsNullOrEmpty(settings.OpenRouterApiKey) && settings.OpenRouterIsEnabled;
        }

        /// <summary>
        /// Call OpenRouter API
        /// </summary>
        private async Task<OpenRouterResponse?> CallOpenRouterApiAsync(
            OpenRouterRequest request, 
            CancellationToken cancellationToken,
            OpenRouterSettings? customSettings = null)
        {
            var settings = customSettings ?? GetOpenRouterSettings();
            
            var json = JsonSerializer.Serialize(request, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BaseUrl)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

            // Add required headers
            httpRequest.Headers.Add("Authorization", $"Bearer {settings.ApiKey}");
            
            // Add optional headers for ranking
            if (!string.IsNullOrEmpty(settings.SiteUrl))
            {
                httpRequest.Headers.Add("HTTP-Referer", settings.SiteUrl);
            }
            
            if (!string.IsNullOrEmpty(settings.SiteTitle))
            {
                httpRequest.Headers.Add("X-Title", settings.SiteTitle);
            }

            var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.Warning("🌐 OPENROUTER: API error {StatusCode}: {Error}", 
                    response.StatusCode, errorContent);
                throw new HttpRequestException($"OpenRouter API error: {response.StatusCode}");
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            
            return JsonSerializer.Deserialize<OpenRouterResponse>(responseContent, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
        }

        /// <summary>
        /// Build prompt from template - CONSISTENT with OllamaService
        /// </summary>
        private string BuildPrompt(string templateName, string customPrompt, string content, int maxLength)
        {
            // Nếu là template "Tùy chỉnh" và có custom prompt, dùng custom prompt
            if (templateName == "Tùy chỉnh" && !string.IsNullOrEmpty(customPrompt))
            {
                return customPrompt
                    .Replace("{content}", content)
                    .Replace("{max_length}", maxLength.ToString());
            }

            // Dùng template có sẵn - SAME AS OLLAMA for consistency
            var templates = new Dictionary<string, string>
            {
                ["Cơ bản"] = "Tạo tên ngắn gọn cho đoạn video:\n\"{content}\"\n\nTên:",
                ["Chi tiết"] = "Phân tích nội dung phụ đề và tạo tên có ý nghĩa:\nNội dung: \"{content}\"\nYêu cầu: Tối đa {max_length} ký tự, tiếng Việt tự nhiên\nTên:",
                ["Sáng tạo"] = "Dựa vào nội dung sau, hãy tạo tên thu hút và sáng tạo:\n\"{content}\"\nTên sáng tạo:",
                ["Chuyên nghiệp"] = "Tạo tiêu đề chuyên nghiệp cho video dựa trên transcript:\n\nTranscript: \"{content}\"\n\nYêu cầu:\n- Tối đa {max_length} ký tự\n- Ngôn ngữ chuyên nghiệp\n- Súc tích và rõ ràng\n\nTiêu đề:",
                ["YouTube Style"] = "Tạo tiêu đề YouTube hấp dẫn:\n\"{content}\"\n\nYêu cầu:\n- Tối đa {max_length} ký tự\n- Thu hút người xem\n- Có thể dùng emoji phù hợp\n\nTiêu đề YouTube:"
            };

            var template = templates.GetValueOrDefault(templateName, templates["Cơ bản"]);

            return template
                .Replace("{content}", content)
                .Replace("{max_length}", maxLength.ToString());
        }

        /// <summary>
        /// Convert AppSettings to OpenRouterSettings
        /// </summary>
        private OpenRouterSettings GetOpenRouterSettings()
        {
            var appSettings = _settingsService.Current;
            return new OpenRouterSettings
            {
                ApiKey = appSettings.OpenRouterApiKey,
                SiteUrl = appSettings.OpenRouterSiteUrl,
                SiteTitle = appSettings.OpenRouterSiteTitle,
                IsEnabled = appSettings.OpenRouterIsEnabled
            };
        }

        /// <summary>
        /// Get current OpenRouter settings
        /// </summary>
        public OpenRouterSettings GetCurrentSettings()
        {
            return GetOpenRouterSettings();
        }

        /// <summary>
        /// Save settings to configuration
        /// </summary>
        public void SaveSettings(OpenRouterSettings settings)
        {
            var appSettings = _settingsService.Current;
            appSettings.OpenRouterApiKey = settings.ApiKey;
            appSettings.OpenRouterSiteUrl = settings.SiteUrl;
            appSettings.OpenRouterSiteTitle = settings.SiteTitle;
            appSettings.OpenRouterIsEnabled = settings.IsEnabled;

            // Save to file asynchronously
            _ = Task.Run(async () => await _settingsService.SaveAsync());
        }

        /// <summary>
        /// Get account credits information
        /// </summary>
        public async Task<OpenRouterCreditsData?> GetCreditsAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (!IsConfigured())
                {
                    _logger.Warning("🌐 OPENROUTER CREDITS: Service not configured");
                    return null;
                }

                var settings = GetOpenRouterSettings();
                using var httpRequest = new HttpRequestMessage(HttpMethod.Get, "https://openrouter.ai/api/v1/credits");

                // Add authorization header
                httpRequest.Headers.Add("Authorization", $"Bearer {settings.ApiKey}");

                var response = await _httpClient.SendAsync(httpRequest, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                    _logger.Warning("🌐 OPENROUTER CREDITS: API error {StatusCode}: {Error}",
                        response.StatusCode, errorContent);
                    return null;
                }

                var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
                var creditsResponse = JsonSerializer.Deserialize<OpenRouterCreditsResponse>(responseContent, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                _logger.Information("💰 OPENROUTER CREDITS: Retrieved credits info - Total: {Total}, Used: {Used}, Remaining: {Remaining}",
                    creditsResponse?.Data.TotalCredits, creditsResponse?.Data.TotalUsage, creditsResponse?.Data.RemainingCredits);

                return creditsResponse?.Data;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "💥 OPENROUTER CREDITS: Error getting credits info");
                return null;
            }
        }

        /// <summary>
        /// Get API key information and limits
        /// </summary>
        public async Task<OpenRouterKeyData?> GetKeyInfoAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (!IsConfigured())
                {
                    _logger.Warning("🌐 OPENROUTER KEY: Service not configured");
                    return null;
                }

                var settings = GetOpenRouterSettings();
                using var httpRequest = new HttpRequestMessage(HttpMethod.Get, "https://openrouter.ai/api/v1/key");

                // Add authorization header
                httpRequest.Headers.Add("Authorization", $"Bearer {settings.ApiKey}");

                var response = await _httpClient.SendAsync(httpRequest, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                    _logger.Warning("🌐 OPENROUTER KEY: API error {StatusCode}: {Error}",
                        response.StatusCode, errorContent);
                    return null;
                }

                var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
                var keyResponse = JsonSerializer.Deserialize<OpenRouterKeyResponse>(responseContent, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                _logger.Information("🔑 OPENROUTER KEY: Retrieved key info - Label: {Label}, Usage: {Usage}, Limit: {Limit}, Free: {Free}",
                    keyResponse?.Data.Label, keyResponse?.Data.Usage, keyResponse?.Data.Limit, keyResponse?.Data.IsFreeTier);

                return keyResponse?.Data;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "💥 OPENROUTER KEY: Error getting key info");
                return null;
            }
        }
    }
}
