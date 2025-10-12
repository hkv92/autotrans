using System.Text.Json.Serialization;

namespace cutV.Models
{
    /// <summary>
    /// OpenRouter API Request Model
    /// </summary>
    public class OpenRouterRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("messages")]
        public List<OpenRouterMessage> Messages { get; set; } = new();

        [JsonPropertyName("temperature")]
        public double? Temperature { get; set; }

        [JsonPropertyName("max_tokens")]
        public int? MaxTokens { get; set; }

        [JsonPropertyName("stream")]
        public bool Stream { get; set; } = false;

        [JsonPropertyName("response_format")]
        public OpenRouterResponseFormat? ResponseFormat { get; set; }
    }

    public class OpenRouterResponseFormat
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "json_object"; // or "json_schema"

        [JsonPropertyName("json_schema")]
        public Dictionary<string, object>? JsonSchema { get; set; }
    }


    /// <summary>
    /// OpenRouter Message Model
    /// </summary>
    public class OpenRouterMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }

    /// <summary>
    /// OpenRouter API Response Model
    /// </summary>
    public class OpenRouterResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("choices")]
        public List<OpenRouterChoice> Choices { get; set; } = new();

        [JsonPropertyName("usage")]
        public OpenRouterUsage? Usage { get; set; }

        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("created")]
        public long Created { get; set; }
    }

    /// <summary>
    /// OpenRouter Choice Model
    /// </summary>
    public class OpenRouterChoice
    {
        [JsonPropertyName("message")]
        public OpenRouterMessage? Message { get; set; }

        [JsonPropertyName("finish_reason")]
        public string? FinishReason { get; set; }

        [JsonPropertyName("error")]
        public OpenRouterError? Error { get; set; }
    }

    /// <summary>
    /// OpenRouter Usage Model
    /// </summary>
    public class OpenRouterUsage
    {
        [JsonPropertyName("prompt_tokens")]
        public int PromptTokens { get; set; }

        [JsonPropertyName("completion_tokens")]
        public int CompletionTokens { get; set; }

        [JsonPropertyName("total_tokens")]
        public int TotalTokens { get; set; }
    }

    /// <summary>
    /// OpenRouter Error Model
    /// </summary>
    public class OpenRouterError
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("metadata")]
        public Dictionary<string, object>? Metadata { get; set; }
    }

    /// <summary>
    /// OpenRouter Settings Model
    /// </summary>
    public class OpenRouterSettings
    {
        public string ApiKey { get; set; } = string.Empty;
        public string SiteUrl { get; set; } = "cutV-app";
        public string SiteTitle { get; set; } = "cutV Video Processing Tool";
        public bool IsEnabled { get; set; } = false;
    }

    /// <summary>
    /// OpenRouter Credits Response Model
    /// </summary>
    public class OpenRouterCreditsResponse
    {
        [JsonPropertyName("data")]
        public OpenRouterCreditsData Data { get; set; } = new();
    }

    /// <summary>
    /// OpenRouter Credits Data Model
    /// </summary>
    public class OpenRouterCreditsData
    {
        [JsonPropertyName("total_credits")]
        public double TotalCredits { get; set; }

        [JsonPropertyName("total_usage")]
        public double TotalUsage { get; set; }

        /// <summary>
        /// Calculate remaining credits
        /// </summary>
        public double RemainingCredits => TotalCredits - TotalUsage;
    }

    /// <summary>
    /// OpenRouter Key Info Response Model
    /// </summary>
    public class OpenRouterKeyResponse
    {
        [JsonPropertyName("data")]
        public OpenRouterKeyData Data { get; set; } = new();
    }

    /// <summary>
    /// OpenRouter Key Data Model
    /// </summary>
    public class OpenRouterKeyData
    {
        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [JsonPropertyName("usage")]
        public double Usage { get; set; }

        [JsonPropertyName("limit")]
        public double? Limit { get; set; }

        [JsonPropertyName("is_free_tier")]
        public bool IsFreeTier { get; set; }

        /// <summary>
        /// Calculate remaining credits for this key (if has limit)
        /// </summary>
        public double? KeyRemainingCredits => Limit.HasValue ? Limit.Value - Usage : null;
    }

    /// <summary>
    /// Available OpenRouter Models
    /// </summary>
    public static class OpenRouterModels
    {
        // Mapping từ display name (ngắn gọn) sang actual API model ID
        // Thứ tự hiển thị trong dropdown theo đúng danh sách yêu cầu
        public static readonly Dictionary<string, string> SupportedModels = new()
        {
            // OpenAI models
            ["gpt-5-codex"] = "openai/gpt-5-codex",
            ["gpt-5"] = "openai/gpt-5",
            ["gpt-4.1"] = "openai/gpt-4.1",
            ["gpt-4o"] = "openai/gpt-4o",

            // X.AI models
            ["grok-4"] = "x-ai/grok-4",
            ["grok-4-fast"] = "x-ai/grok-4-fast",
            ["grok-3-mini"] = "x-ai/grok-3-mini",
            ["grok-code-fast-1"] = "x-ai/grok-code-fast-1",

            // Anthropic models
            ["claude-sonnet-4.5"] = "anthropic/claude-sonnet-4.5",
            ["claude-sonnet-4"] = "anthropic/claude-sonnet-4",
            ["claude-3.5-haiku"] = "anthropic/claude-3.5-haiku",

            // Google models
            ["gemini-2.5-pro"] = "google/gemini-2.5-pro",
            ["gemini-2.5-flash"] = "google/gemini-2.5-flash",

            // Z.AI models
            ["glm-4.6"] = "z-ai/glm-4.6",
            ["glm-4.5"] = "z-ai/glm-4.5",
            ["glm-4.5-air"] = "z-ai/glm-4.5-air",
            ["glm-4.5v"] = "z-ai/glm-4.5v",

            // DeepSeek models
            ["deepseek-v3.2-exp"] = "deepseek/deepseek-v3.2-exp",

            // Qwen models
            ["qwen3-vl-235b-a22b-thinking"] = "qwen/qwen3-vl-235b-a22b-thinking"
        };

        // Free models - models có pricing miễn phí (không còn hiển thị hậu tố)
        public static readonly HashSet<string> FreeModels = new()
        {
            "glm-4.5-air"
        };

        // Backward compatibility - danh sách model IDs đầy đủ
        public static readonly List<string> SupportedModelIds = SupportedModels.Values.ToList();

        /// <summary>
        /// Get display name for dropdown - luôn hiển thị short name sạch (không hậu tố)
        /// </summary>
        public static string GetDisplayName(string modelId)
        {
            // Nếu là full model ID, tìm short name tương ứng
            var shortName = SupportedModels.FirstOrDefault(x => x.Value == modelId).Key;
            if (!string.IsNullOrEmpty(shortName))
            {
                // Không thêm hậu tố nào nữa; luôn trả short name sạch
                return shortName;
            }

            // Fallback: nếu không tìm thấy, dùng model ID nguyên bản (clean format)
            return modelId;
        }

        /// <summary>
        /// Check if model is OpenRouter model - hỗ trợ tương thích ngược với "(free)"
        /// </summary>
        public static bool IsOpenRouterModel(string modelName)
        {
            // Strip hậu tố cũ nếu có
            var cleanName = modelName.EndsWith("(free)") ? modelName.Substring(0, modelName.Length - 6) : modelName;
            return SupportedModels.ContainsKey(cleanName);
        }

        /// <summary>
        /// Extract actual model ID từ display name - hỗ trợ tương thích ngược với "(free)"
        /// </summary>
        public static string ExtractModelId(string displayName)
        {
            // Remove "(free)" suffix if present
            var cleanName = displayName.EndsWith("(free)") ? displayName.Substring(0, displayName.Length - 6) : displayName;

            // Convert short name to full API model ID
            if (SupportedModels.TryGetValue(cleanName, out var fullModelId))
            {
                return fullModelId;
            }

            // Fallback: return original display name if not found in mapping
            return displayName;
        }

        /// <summary>
        /// Get all display names cho dropdown - luôn trả về short name sạch (không hậu tố)
        /// </summary>
        public static List<string> GetAllDisplayNames()
        {
            return SupportedModels.Keys.ToList();
        }
    }
}
