using cutV.Models;
using static cutV.Services.AdvancedAiParameters;

namespace cutV.Services
{
    /// <summary>
    /// Interface for AI Router Service - Routes AI requests to OpenRouter
    /// </summary>
    public interface IAiRouter
    {
        /// <summary>
        /// Generate AI response by routing to OpenRouter - Legacy method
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
        /// Generate AI response with advanced parameters (NEW)
        /// </summary>
        Task<AiGenerationResult> GenerateAsync(
            string content,
            string model,
            string template,
            AdvancedAiParameters parameters,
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
        /// Generate AI response with MCP context and tool execution capability
        /// </summary>
        Task<AiGenerationResult> GenerateChatWithMcpAsync(
            string userMessage,
            string model,
            string systemPrompt,
            double temperature,
            int maxTokens,
            string? workspaceDirectory = null,
            int maxRetries = 3,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Check if OpenRouter is available and configured
        /// </summary>
        bool IsAnyProviderAvailable();

        /// <summary>
        /// Get all available models from OpenRouter
        /// </summary>
        List<string> GetAllAvailableModels();
    }
}
