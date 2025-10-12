using cutV.Models;

namespace cutV.Services
{
    /// <summary>
    /// Interface for OpenRouter API Service
    /// </summary>
    public interface IOpenRouterService
    {
        /// <summary>
        /// Generate AI response using OpenRouter API (Legacy - for video naming)
        /// </summary>
        Task<AiGenerationResult> GenerateAsync(
            string content,
            string model,
            string template,
            string customPrompt,
            double temperature,
            int maxTokens,
            int maxRetries = 3,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Generate AI response for pure chat (NEW - no template processing)
        /// </summary>
        Task<AiGenerationResult> GenerateChatAsync(
            string userMessage,
            string model,
            string systemPrompt,
            double temperature,
            int maxTokens,
            int maxRetries = 3,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Test API connection with current settings
        /// </summary>
        Task<bool> TestConnectionAsync(string apiKey, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get available OpenRouter models
        /// </summary>
        List<string> GetAvailableModels();

        /// <summary>
        /// Check if OpenRouter is configured and enabled
        /// </summary>
        bool IsConfigured();

        /// <summary>
        /// Get current OpenRouter settings
        /// </summary>
        OpenRouterSettings GetCurrentSettings();

        /// <summary>
        /// Save OpenRouter settings
        /// </summary>
        void SaveSettings(OpenRouterSettings settings);

        /// <summary>
        /// Get account credits information
        /// </summary>
        Task<OpenRouterCreditsData?> GetCreditsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Get API key information and limits
        /// </summary>
        Task<OpenRouterKeyData?> GetKeyInfoAsync(CancellationToken cancellationToken = default);
    }
}
