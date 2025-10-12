using cutV.Models;
using cutV.Services.Interfaces;
using Serilog;
using System.Text.Json;
using System.Text;
using System.IO;
using cutV.Models.MCP;

namespace cutV.Services
{
    /// <summary>
    /// Advanced AI Parameters for Claude models
    /// </summary>
    public class AdvancedAiParameters
    {
        public double Temperature { get; set; } = 0.7;
        public int MaxTokens { get; set; } = 4000;
        public double TopP { get; set; } = 1.0;
        public int TopK { get; set; } = 0;
        public double FrequencyPenalty { get; set; } = 0.0;
        public double PresencePenalty { get; set; } = 0.0;
        public string StopSequences { get; set; } = string.Empty;
        public int Seed { get; set; } = -1;
        public bool UseJsonMode { get; set; } = false;
        public string SystemPrompt { get; set; } = string.Empty;

        /// <summary>
        /// Create from AiNamingTestConfig
        /// </summary>
        public static AdvancedAiParameters FromConfig(AiNamingTestConfig config)
        {
            return new AdvancedAiParameters
            {
                Temperature = config.Temperature,
                MaxTokens = config.MaxTokens,
                TopP = config.TopP,
                TopK = config.TopK,
                FrequencyPenalty = config.FrequencyPenalty,
                PresencePenalty = config.PresencePenalty,
                StopSequences = config.StopSequences,
                Seed = config.Seed,
                UseJsonMode = config.UseJsonMode,
                SystemPrompt = config.SystemPrompt
            };
        }
    }
}

namespace cutV.Services
{
    /// <summary>
    /// AI Router Service - Routes AI requests to OpenRouter
    /// </summary>
    public class AiRouterService : IAiRouter
    {
        private readonly IOpenRouterService _openRouterService;
        private readonly IMcpService _mcpService;
        private readonly IMcpWorkspaceService _mcpWorkspaceService;
        private readonly OfficialMcpService _officialMcpService;
        private readonly ContentChunkingService _chunkingService;
        private readonly ILogger _logger;

        public AiRouterService(
            IOpenRouterService openRouterService,
            IMcpService mcpService,
            IMcpWorkspaceService mcpWorkspaceService,
            OfficialMcpService officialMcpService,
            ContentChunkingService chunkingService,
            ILogger logger)
        {
            _openRouterService = openRouterService ?? throw new ArgumentNullException(nameof(openRouterService));
            _mcpService = mcpService ?? throw new ArgumentNullException(nameof(mcpService));
            _mcpWorkspaceService = mcpWorkspaceService ?? throw new ArgumentNullException(nameof(mcpWorkspaceService));
            _officialMcpService = officialMcpService ?? throw new ArgumentNullException(nameof(officialMcpService));
            _chunkingService = chunkingService ?? throw new ArgumentNullException(nameof(chunkingService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        }

        /// <summary>
        /// Generate AI response by routing to appropriate provider (Legacy method)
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
            // Convert to new parameter format
            var parameters = new AdvancedAiParameters
            {
                Temperature = temperature,
                MaxTokens = maxTokens,
                SystemPrompt = customPrompt
            };

            return await GenerateAsync(content, model, template, parameters, maxRetries, cancellationToken);
        }

        /// <summary>
        /// Generate AI response with advanced parameters (NEW)
        /// </summary>
        public async Task<AiGenerationResult> GenerateAsync(
            string content,
            string model,
            string template,
            AdvancedAiParameters parameters,
            int maxRetries = 3,
            CancellationToken cancellationToken = default)
        {
            try
            {
                return await RouteToOpenRouter(content, model, template, parameters, maxRetries, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "💥 AI ROUTER: Error during routing for model '{Model}'", model);
                return AiGenerationResult.Failure($"Routing error: {ex.Message}");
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
            try
            {
                return await _openRouterService.GenerateChatAsync(userMessage, model, systemPrompt, temperature, maxTokens, maxRetries, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "💥 AI ROUTER: Error during chat routing for model '{Model}'", model);
                return AiGenerationResult.Failure($"Chat routing error: {ex.Message}");
            }
        }

        /// <summary>
        /// Generate AI response with MCP context and tool execution capability
        /// </summary>
        public async Task<AiGenerationResult> GenerateChatWithMcpAsync(
            string userMessage,
            string model,
            string systemPrompt,
            double temperature,
            int maxTokens,
            string? workspaceDirectory = null,
            int maxRetries = 3,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // If no workspace provided, fall back to regular chat
                if (string.IsNullOrEmpty(workspaceDirectory))
                {
                    return await GenerateChatAsync(userMessage, model, systemPrompt, temperature, maxTokens, maxRetries, cancellationToken);
                }

                // Validate workspace
                if (!await _mcpWorkspaceService.ValidateWorkspaceAsync(workspaceDirectory))
                {
                    return AiGenerationResult.Failure($"Invalid workspace directory: {workspaceDirectory}");
                }

                // Enhance system prompt with MCP context
                var mcpEnhancedPrompt = await EnhanceSystemPromptWithMcpContext(systemPrompt, workspaceDirectory);

                // NEW: Let AI plan which tools to use (planner → executor), fallback to none
                var toolExecutionResult = await AiMediatedToolFlowAsync(
                    userMessage,
                    workspaceDirectory,
                    model,
                    Math.Max(0.1, Math.Min(temperature, 0.7)), // conservative for planning
                    Math.Min(maxTokens, 131072), // allow larger output for long SRT content (aligned with provider max)
                    cancellationToken);

                // If tools were executed, include results in the conversation
                string enhancedUserMessage = userMessage;
                if (!string.IsNullOrEmpty(toolExecutionResult))
                {
                    enhancedUserMessage = $@"User request: {userMessage}

IMPORTANT: I have already executed the necessary MCP tools for you. Use ONLY the results below to answer the user's question. Do NOT make up or hallucinate any data.

[Tool Execution Results]
{toolExecutionResult}

Please provide a clean, user-friendly response based ONLY on the actual tool results above.";
                }

                // Route to OpenRouter with enhanced context
                return await _openRouterService.GenerateChatAsync(enhancedUserMessage, model, mcpEnhancedPrompt, temperature, maxTokens, maxRetries, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "💥 AI ROUTER: Error during MCP chat routing for model '{Model}'", model);
                return AiGenerationResult.Failure($"MCP chat routing error: {ex.Message}");
            }
        }

        /// <summary>
        /// Check if OpenRouter is available and configured
        /// </summary>
        public bool IsAnyProviderAvailable()
        {
            return _openRouterService.IsConfigured();
        }

        /// <summary>
        /// Get all available models from OpenRouter
        /// </summary>
        public List<string> GetAllAvailableModels()
        {
            if (_openRouterService.IsConfigured())
            {
                return _openRouterService.GetAvailableModels();
            }

            return new List<string>();
        }

        /// <summary>
        /// Route request to OpenRouter (Legacy method)
        /// </summary>
        private async Task<AiGenerationResult> RouteToOpenRouter(
            string content, string model, string template, string customPrompt,
            double temperature, int maxTokens, int maxRetries, CancellationToken cancellationToken)
        {
            var parameters = new AdvancedAiParameters
            {
                Temperature = temperature,
                MaxTokens = maxTokens,
                SystemPrompt = customPrompt
            };
            return await RouteToOpenRouter(content, model, template, parameters, maxRetries, cancellationToken);
        }

        /// <summary>
        /// Route request to OpenRouter with advanced parameters (NEW)
        /// </summary>
        private async Task<AiGenerationResult> RouteToOpenRouter(
            string content, string model, string template, AdvancedAiParameters parameters,
            int maxRetries, CancellationToken cancellationToken)
        {
            try
            {
                // Extract actual model ID using new clean format logic
                var actualModelId = OpenRouterModels.ExtractModelId(model);

                // Check if OpenRouter is configured
                if (!_openRouterService.IsConfigured())
                {
                    return AiGenerationResult.Failure("OpenRouter chưa được cấu hình. Vui lòng cài đặt API key.");
                }

                var result = await _openRouterService.GenerateAsync(content, actualModelId, template, parameters.SystemPrompt, parameters.Temperature, parameters.MaxTokens, maxRetries, cancellationToken);

                return result;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "💥 AI ROUTER: Exception during OpenRouter routing for model '{Model}'", model);
                return AiGenerationResult.Failure($"OpenRouter routing error: {ex.Message}");
            }
        }



        #region MCP Helper Methods

        /// <summary>
        /// Enhance system prompt with MCP workspace context
        /// </summary>
        private async Task<string> EnhanceSystemPromptWithMcpContext(string originalPrompt, string workspaceDirectory)
        {
            try
            {
                // Set workspace first
                await _mcpWorkspaceService.SetWorkspaceAsync(workspaceDirectory);

                var workspaceStats = await _mcpWorkspaceService.GetWorkspaceStatsAsync();

                // ✅ SỬ DỤNG OFFICIAL MCP SERVICE
                if (!_officialMcpService.IsInitialized)
                {
                    await _officialMcpService.InitializeAsync(workspaceDirectory);
                }
                var officialTools = await _officialMcpService.GetAllToolsAsync();
                var availableTools = officialTools.Select(t => new McpTool
                {
                    Name = t.Name,
                    Description = t.Description ?? "No description"
                }).ToList();

                var mcpContext = $@"
[MCP Context]
You are working in a workspace directory: {workspaceDirectory}
Workspace contains: {workspaceStats.FileCount} files, {workspaceStats.DirectoryCount} directories
Total size: {FormatFileSize(workspaceStats.TotalSize)}

IMPORTANT: MCP tools have already been executed for you. The results are provided in the [Tool Execution Results] section.
DO NOT show raw MCP tool calls like <invoke name=""tool_name""> in your response.
Simply use the provided tool results to answer the user's question naturally.

Available MCP Tools (already executed when needed):
{string.Join("\n", availableTools.Select(t => $"- {t.Name}: {t.Description}"))}

When responding about file operations, use the tool execution results provided and present them in a clean, user-friendly format.

[Original System Prompt]
{originalPrompt}";

                return mcpContext;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error enhancing system prompt with MCP context");
                return originalPrompt; // Fallback to original prompt
            }
        }

        /// <summary>
        /// Try to execute MCP tools based on user message
        /// </summary>
        private async Task<string> TryExecuteMcpToolsAsync(string userMessage, string workspaceDirectory)
        {
            try
            {
                _logger.Information("🔧 MCP TOOL: Checking message for tool patterns: '{Message}'", userMessage);

                // Simple keyword detection for common file operations
                var lowerMessage = userMessage.ToLower();

                if (lowerMessage.Contains("list files") || lowerMessage.Contains("show files") ||
                    lowerMessage.Contains("đọc các file") || lowerMessage.Contains("liệt kê file") ||
                    lowerMessage.Contains("đọc thư mục") || lowerMessage.Contains("liệt kê danh sách file") ||
                    lowerMessage.Contains("xem file") || lowerMessage.Contains("danh sách file"))
                {
                    _logger.Information("🔧 MCP TOOL: MATCHED list_files pattern! Message: '{Message}', Workspace: {Workspace}", userMessage, workspaceDirectory);

                    // ✅ SỬ DỤNG OFFICIAL MCP SERVICE
                    var toolResult = await _officialMcpService.ExecuteToolAsync("filesystem_list_directory", new Dictionary<string, object?>
                    {
                        ["path"] = workspaceDirectory
                    });

                    var resultText = ExtractTextFromToolResult(toolResult);
                    _logger.Information("🔧 MCP TOOL: list_files result: {Result}", resultText);
                    return $"Files in workspace '{workspaceDirectory}':\n{resultText}";
                }

                if (lowerMessage.Contains("read file") && lowerMessage.Contains("."))
                {
                    // Extract filename (simple approach)
                    var words = userMessage.Split(' ');
                    var filename = words.FirstOrDefault(w => w.Contains('.'));
                    if (!string.IsNullOrEmpty(filename))
                    {
                        // ✅ SỬ DỤNG OFFICIAL MCP SERVICE
                        var toolResult = await _officialMcpService.ExecuteToolAsync("filesystem_read_file",
                            new Dictionary<string, object?> { ["path"] = filename });
                        var resultText = ExtractTextFromToolResult(toolResult);
                        return $"Content of {filename}: {resultText}";
                    }
                }

                // Create/write file patterns
                if ((lowerMessage.Contains("create file") || lowerMessage.Contains("write file") ||
                     lowerMessage.Contains("tạo file") || lowerMessage.Contains("ghi file")) &&
                    lowerMessage.Contains("."))
                {
                    // Extract filename and content
                    var words = userMessage.Split(' ');
                    var filename = words.FirstOrDefault(w => w.Contains('.'));

                    if (!string.IsNullOrEmpty(filename))
                    {
                        // Extract content after "with content:" or "với nội dung:"
                        var contentMarkers = new[] { "with content:", "với nội dung:", "content:", "nội dung:" };
                        string content = "";

                        foreach (var marker in contentMarkers)
                        {
                            var markerIndex = userMessage.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                            if (markerIndex >= 0)
                            {
                                content = userMessage.Substring(markerIndex + marker.Length).Trim();
                                break;
                            }
                        }

                        if (string.IsNullOrEmpty(content))
                        {
                            content = "// File created by AI assistant";
                        }

                        _logger.Information("🔧 MCP TOOL: Executing write_file - File: {File}, Content: {Content}", filename, content.Substring(0, Math.Min(50, content.Length)));

                        // ✅ SỬ DỤNG CHUNKING SERVICE
                        var resultText = await WriteFileWithChunkingAsync(filename, content, workspaceDirectory);
                        _logger.Information("🔧 MCP TOOL: write_file result: {Result}", resultText);
                        return $"File created: {resultText}";
                    }
                }

                // Create directory pattern
                if (lowerMessage.Contains("create directory") || lowerMessage.Contains("create folder") ||
                    lowerMessage.Contains("tạo thư mục") || lowerMessage.Contains("tạo folder"))
                {
                    var words = userMessage.Split(' ');
                    var dirName = words.LastOrDefault(w => !string.IsNullOrWhiteSpace(w) &&
                                                          !w.Equals("create", StringComparison.OrdinalIgnoreCase) &&
                                                          !w.Equals("directory", StringComparison.OrdinalIgnoreCase) &&
                                                          !w.Equals("folder", StringComparison.OrdinalIgnoreCase) &&
                                                          !w.Equals("tạo", StringComparison.OrdinalIgnoreCase) &&
                                                          !w.Equals("thư", StringComparison.OrdinalIgnoreCase) &&
                                                          !w.Equals("mục", StringComparison.OrdinalIgnoreCase));

                    if (!string.IsNullOrEmpty(dirName))
                    {
                        // ✅ SỬ DỤNG OFFICIAL MCP SERVICE
                        var toolResult = await _officialMcpService.ExecuteToolAsync("filesystem_create_directory",
                            new Dictionary<string, object?> { ["path"] = dirName });
                        var resultText = ExtractTextFromToolResult(toolResult);
                        return $"Directory created: {resultText}";
                    }
                }

                _logger.Information("🔧 MCP TOOL: No tool patterns matched in message");
                return string.Empty; // No tools executed
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error executing MCP tools");
                return $"Error executing tools: {ex.Message}";
            }
        }


            /// <summary>
            /// NEW: AI-mediated tool planning and execution. Returns a human-readable summary of tool execution results,
            /// or empty string if nothing executed or planner not available.
            /// </summary>
            private async Task<string> AiMediatedToolFlowAsync(
                string userMessage,
                string workspaceDirectory,
                string model,
                double planningTemperature,
                int planningMaxTokens,
                CancellationToken cancellationToken)
            {
                try
                {
                    if (!_openRouterService.IsConfigured())
                    {
                        _logger.Warning("🔧 PLANNER: OpenRouter not configured, skipping AI tool planning");
                        return string.Empty;
                    }

                    // Prepare context
                    await _mcpWorkspaceService.SetWorkspaceAsync(workspaceDirectory);

                    // ✅ SỬ DỤNG OFFICIAL MCP SERVICE
                    if (!_officialMcpService.IsInitialized)
                    {
                        _logger.Information("🔧 PLANNER: Official MCP chưa khởi tạo, đang khởi tạo...");
                        await _officialMcpService.InitializeAsync(workspaceDirectory);
                    }

                    var officialTools = await _officialMcpService.GetAllToolsAsync();

                    // Convert Tool -> McpTool cho BuildPlannerSystemPrompt
                    var availableTools = officialTools.Select(t => new McpTool
                    {
                        Name = t.Name,
                        Description = t.Description ?? "No description"
                    }).ToList();

                    var plannerSystemPrompt = BuildPlannerSystemPrompt(availableTools, workspaceDirectory);

                    // Phase 1: Ask AI for a plan (JSON only)
                    // Use fast model for planner to reduce latency
                    const string plannerModel = "google/gemini-2.0-flash-lite-001";

                    var planResp = await _openRouterService.GenerateChatAsync(
                        userMessage,
                        plannerModel,
                        plannerSystemPrompt,
                        planningTemperature,
                        planningMaxTokens,
                        maxRetries: 2,
                        cancellationToken: cancellationToken);

                    var planJson = planResp.IsSuccess ? ExtractJsonObject(planResp.AiGeneratedName ?? string.Empty) : null;
                    if (string.IsNullOrWhiteSpace(planJson))
                    {
                        return string.Empty; // fallback to normal chat
                    }

                    var steps = ParsePlanSteps(planJson!);
                    if (steps.Count == 0)
                    {
                        return string.Empty;
                    }

                    var sb = new StringBuilder();
                    var readContents = new List<(string file, string content)>();

                    // Execute initial steps: enforce two-phase for content transforms
                    var initialReadSteps = steps.Where(s => s.action == "read_file").ToList();
                    var initialWriteSteps = steps.Where(s => s.action == "write_file").ToList();
                    var otherSteps = steps.Where(s => s.action != "read_file" && s.action != "write_file").ToList();

                    // Run only read_file first (and any safe non-write steps)
                    foreach (var step in initialReadSteps.Concat(otherSteps))
                    {
                        // Normalize path parameters for MCP tools
                        var normalizedParams = NormalizeToolParams(step.@params, workspaceDirectory);

                        // ✅ SỬ DỤNG OFFICIAL MCP SERVICE
                        var toolResult = await _officialMcpService.ExecuteToolAsync(step.action, normalizedParams);

                        // Extract text from result
                        var resultText = ExtractTextFromToolResult(toolResult);

                        // Format kết quả rõ ràng cho AI
                        var toolDisplayName = step.action.Replace("filesystem_", "");
                        sb.AppendLine($"=== Tool: {toolDisplayName} ===");
                        sb.AppendLine($"Parameters: {FormatParams(step.@params)}");
                        sb.AppendLine($"Result:");
                        sb.AppendLine(resultText);
                        sb.AppendLine($"=== End of {toolDisplayName} result ===");
                        sb.AppendLine();

                        if (step.action.EndsWith("_read_file"))
                        {
                            if (step.@params.TryGetValue("path", out var p) && p is string fn)
                            {
                                readContents.Add((fn, resultText));
                            }
                        }
                    }

                    // Always do a follow-up round if we have read contents (ignore premature write_file from first plan)
                    if (readContents.Count > 0)
                    {
                        var followupUser = BuildFollowupUserMessage(userMessage, readContents);

                        var followupResp = await _openRouterService.GenerateChatAsync(
                            followupUser,
                            plannerModel,
                            plannerSystemPrompt,
                            planningTemperature,
                            planningMaxTokens,
                            maxRetries: 2,
                            cancellationToken: cancellationToken);

                        var followupJson = followupResp.IsSuccess ? ExtractJsonObject(followupResp.AiGeneratedName ?? string.Empty) : null;
                        if (!string.IsNullOrWhiteSpace(followupJson))
                        {
                            var steps2 = ParsePlanSteps(followupJson!);

                            // Process each step in Phase 2
                            foreach (var step in steps2)
                            {
                                // ✅ NEW: Handle process_content action (delegate to User Model)
                                if (step.action == "process_content")
                                {
                                    if (step.@params.TryGetValue("task", out var taskObj) && taskObj is string task &&
                                        step.@params.TryGetValue("source_content", out var sourceObj) && sourceObj is string sourceTemplate &&
                                        step.@params.TryGetValue("instructions", out var instrObj) && instrObj is string instructions)
                                    {
                                        // Replace {{file_content}} placeholder with actual file content
                                        var actualContent = sourceTemplate;
                                        if (readContents.Count > 0 && sourceTemplate.Contains("{{file_content}}"))
                                        {
                                            actualContent = sourceTemplate.Replace("{{file_content}}", readContents[0].content);
                                        }

                                        // Call User Model to process content
                                        var processedContent = await ProcessContentAsync(
                                            task,
                                            actualContent,
                                            instructions,
                                            model, // Use user-selected model
                                            userMessage,
                                            cancellationToken);

                                        sb.AppendLine($"=== Content Processing: {task} ===");
                                        sb.AppendLine($"Input length: {actualContent.Length} chars");
                                        sb.AppendLine($"Output length: {processedContent.Length} chars");
                                        sb.AppendLine($"=== End of {task} ===");
                                        sb.AppendLine();

                                        // If output_path specified, write the result
                                        if (step.@params.TryGetValue("output_path", out var outputPathObj) && outputPathObj is string outputPath)
                                        {
                                            var writeResult = await WriteFileWithChunkingAsync(outputPath, processedContent, workspaceDirectory, cancellationToken);
                                            sb.AppendLine($"=== Tool: write_file ===");
                                            sb.AppendLine($"Parameters: path={outputPath}");
                                            sb.AppendLine($"Result: {writeResult}");
                                            sb.AppendLine($"=== End of write_file ===");
                                            sb.AppendLine();
                                        }
                                    }
                                }
                                // ✅ Handle write_file and create_directory (existing logic)
                                else if (step.action.EndsWith("_write_file") || step.action.EndsWith("_create_directory"))
                                {
                                    // For safety, if write_file has empty or placeholder content, skip.
                                    if (step.action.EndsWith("_write_file") && (!step.@params.TryGetValue("content", out var contentObj) || string.IsNullOrWhiteSpace(contentObj?.ToString())))
                                    {
                                        sb.AppendLine("! Skipped write_file due to empty/missing content");
                                        continue;
                                    }

                                    // ✅ WRITE_FILE: Dùng WriteFileWithChunkingAsync
                                    if (step.action.EndsWith("_write_file"))
                                    {
                                        if (step.@params.TryGetValue("path", out var pathObj) && pathObj is string filePath &&
                                            step.@params.TryGetValue("content", out var contentObj2) && contentObj2 is string fileContent)
                                        {
                                            var resultText = await WriteFileWithChunkingAsync(filePath, fileContent, workspaceDirectory, cancellationToken);

                                            var toolDisplayName = step.action.Replace("filesystem_", "");
                                            sb.AppendLine($"=== Tool: {toolDisplayName} ===");
                                            sb.AppendLine($"Parameters: {FormatParams(step.@params)}");
                                            sb.AppendLine($"Result: {resultText}");
                                            sb.AppendLine($"=== End of {toolDisplayName} result ===");
                                            sb.AppendLine();
                                        }
                                    }
                                    else
                                    {
                                        // CREATE_DIRECTORY: Gọi MCP trực tiếp
                                        var normalizedParams = NormalizeToolParams(step.@params, workspaceDirectory);
                                        var toolResult = await _officialMcpService.ExecuteToolAsync(step.action, normalizedParams);
                                        var resultText = ExtractTextFromToolResult(toolResult);

                                        var toolDisplayName = step.action.Replace("filesystem_", "");
                                        sb.AppendLine($"=== Tool: {toolDisplayName} ===");
                                        sb.AppendLine($"Parameters: {FormatParams(step.@params)}");
                                        sb.AppendLine($"Result: {resultText}");
                                        sb.AppendLine($"=== End of {toolDisplayName} result ===");
                                        sb.AppendLine();
                                    }
                                }
                            }
                        }
                        else
                        {
                            // Fallback: AI không trả JSON nhưng có thể trả nội dung trong code block hoặc truncated JSON
                            Log.Information("PLANNER: No valid JSON found in follow-up response, trying fallback extraction");
                            var response = followupResp.AiGeneratedName ?? string.Empty;
                            var responsePreview = response.Substring(0, Math.Min(500, response.Length));
                            Log.Information($"PLANNER: Response preview (first 500 chars): {responsePreview}");

                            // NEW: Try extracting from truncated JSON first (most common case)
                            var truncatedJson = ExtractFromTruncatedJson(followupResp.AiGeneratedName ?? string.Empty);
                            if (truncatedJson.HasValue && !string.IsNullOrWhiteSpace(truncatedJson.Value.content))
                            {
                                Log.Information($"PLANNER: Extracted from truncated JSON - path='{truncatedJson.Value.path}', content_len={truncatedJson.Value.content.Length}");
                                // ✅ SỬ DỤNG CHUNKING SERVICE
                                var resultText = await WriteFileWithChunkingAsync(truncatedJson.Value.path, truncatedJson.Value.content, workspaceDirectory);
                                var resultPreview = resultText.Substring(0, Math.Min(500, resultText.Length));
                                sb.AppendLine($"$ write_file(path={truncatedJson.Value.path}, content_len={truncatedJson.Value.content.Length})\n→ {resultPreview}\n");
                                Log.Information($"PLANNER: Fallback (truncated JSON) write_file executed successfully for {truncatedJson.Value.path}");
                            }
                            else
                            {
                                // Try code block extraction
                                var block = ExtractFirstCodeBlock(followupResp.AiGeneratedName ?? string.Empty);
                                var target = ExtractTargetSrt(userMessage, readContents.Select(rc => rc.file).ToList());
                                Log.Information($"PLANNER: Extracted block length={block.Length}, target='{target}'");
                                if (!string.IsNullOrWhiteSpace(block) && !string.IsNullOrWhiteSpace(target))
                                {
                                    // ✅ SỬ DỤNG CHUNKING SERVICE
                                    var resultText = await WriteFileWithChunkingAsync(target!, block!, workspaceDirectory);
                                    var resultPreview = resultText.Substring(0, Math.Min(500, resultText.Length));
                                    sb.AppendLine($"$ write_file(path={target}, content_len={block.Length})\n→ {resultPreview}\n");
                                    Log.Information($"PLANNER: Fallback write_file executed successfully for {target}");
                                }
                                else
                                {
                                    // Try parsing python-style write_file("path", """content""")
                                    var py = ExtractPythonWriteFile(followupResp.AiGeneratedName ?? string.Empty);
                                    if (py.HasValue)
                                    {
                                        // ✅ SỬ DỤNG CHUNKING SERVICE
                                        var resultText = await WriteFileWithChunkingAsync(py.Value.path, py.Value.content, workspaceDirectory);
                                        var resultPreview = resultText.Substring(0, Math.Min(500, resultText.Length));
                                        sb.AppendLine($"$ write_file(path={py.Value.path}, content_len={py.Value.content.Length})\n-> {resultPreview}\n");
                                        Log.Information($"PLANNER: Fallback (python) write_file executed successfully for {py.Value.path}");
                                    }
                                    else
                                    {
                                        Log.Warning("PLANNER: Fallback failed - no valid SRT or python write_file content found");
                                    }
                                }
                            }
                        }

                    }

                    return sb.ToString().Trim();
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "🔧 PLANNER: Error during AI-mediated tool flow");
                    return string.Empty;
                }
            }

            private static string BuildPlannerSystemPrompt(List<McpTool> tools, string workspace)
            {
                var toolLines = tools.Select(t => $"- {t.Name}: {t.Description}");
                return $@"You are a strict JSON Tool Planner. You MUST respond with ONLY a valid JSON object. NO other text allowed.

═══════════════════════════════════════════════════════════════════
CRITICAL: YOUR ENTIRE RESPONSE MUST BE VALID JSON - NOTHING ELSE!
═══════════════════════════════════════════════════════════════════

YOUR ROLE: You are a PLANNER, not a worker. You only create plans, you do NOT:
  - Translate content
  - Analyze content
  - Generate new content
  - Modify content

Instead, you use the ""process_content"" action to delegate work to the AI worker.

REQUIRED JSON FORMAT (copy this structure exactly):
{{""steps"": [{{""action"": ""tool_name"", ""params"": {{""key"": ""value""}}}}]}}

WORKSPACE DIRECTORY: {workspace}
All file paths are relative to this directory.

AVAILABLE TOOLS:
{string.Join("\n", toolLines)}

SPECIAL ACTION (not a tool, but you can use it):
- process_content: Delegate content processing to AI worker
  Parameters:
    - task: Type of processing (translate, analyze, summarize, modify, generate, compare, etc.)
    - source_content: Content to process (use {{{{file_content}}}} placeholder)
    - instructions: Specific instructions for the worker
    - output_path: Where to save the result (optional)

═══════════════════════════════════════════════════════════════════
STRICT OUTPUT RULES - FOLLOW EXACTLY:
═══════════════════════════════════════════════════════════════════
✅ DO:
  - Output ONLY valid JSON starting with {{ and ending with }}
  - Use only these tools: {string.Join(", ", tools.Select(t => t.Name))} + process_content
  - For content processing tasks: Use process_content action, NOT write_file with translated content
  - For list directory: ALWAYS provide ""path"" parameter (use empty string """" or ""/"" for workspace root)
  - Keep file paths simple and relative (e.g., ""1.srt"", ""vi.srt"", """" for root)

❌ DO NOT:
  - Add ANY text before or after the JSON
  - Use markdown code blocks like ```json or ```
  - Use Python syntax like read_file() or write_file()
  - Add explanations, comments, or descriptions
  - Translate, analyze, or generate content yourself - use process_content instead
  - Return write_file with actual translated/processed content - use process_content instead

═══════════════════════════════════════════════════════════════════
EXAMPLES - STUDY THESE CAREFULLY:
═══════════════════════════════════════════════════════════════════

Example 1 - Read a file (Phase 1):
USER: ""Read 1.srt""
YOUR RESPONSE (entire response, nothing else):
{{""steps"": [{{""action"": ""filesystem_read_file"", ""params"": {{""path"": ""1.srt""}}}}]}}

Example 2 - List files in workspace root:
USER: ""List all files in workspace""
YOUR RESPONSE (entire response, nothing else):
{{""steps"": [{{""action"": ""filesystem_list_directory"", ""params"": {{""path"": """"}}}}]}}

Example 2b - List files in subdirectory:
USER: ""List files in the 'data' folder""
YOUR RESPONSE (entire response, nothing else):
{{""steps"": [{{""action"": ""filesystem_list_directory"", ""params"": {{""path"": ""data""}}}}]}}

Example 3 - Translation task Phase 1 (read source):
USER: ""Translate 1.srt to Vietnamese and save as vi.srt""
YOUR RESPONSE (entire response, nothing else):
{{""steps"": [{{""action"": ""filesystem_read_file"", ""params"": {{""path"": ""1.srt""}}}}]}}

Example 4 - Translation task Phase 2 (delegate to AI worker):
USER: ""Original request: Translate 1.srt to Vietnamese and save as vi.srt

File contents read:
[FILE:1.srt]<<<
1
00:00:01,000 --> 00:00:04,000
Hello world
>>>

Now respond with ONLY JSON to complete the task.""
YOUR RESPONSE (entire response, nothing else):
{{""steps"": [{{""action"": ""process_content"", ""params"": {{""task"": ""translate"", ""source_content"": ""{{{{file_content}}}}"", ""instructions"": ""Translate to Vietnamese. Preserve SRT format and timestamps."", ""output_path"": ""vi.srt""}}}}]}}

Example 5 - Analysis task (delegate to AI worker):
USER: ""Original request: Analyze cats.txt and summarize the content

File contents read:
[FILE:cats.txt]<<<
Cats are amazing animals...
>>>

Now respond with ONLY JSON to complete the task.""
YOUR RESPONSE (entire response, nothing else):
{{""steps"": [{{""action"": ""process_content"", ""params"": {{""task"": ""analyze"", ""source_content"": ""{{{{file_content}}}}"", ""instructions"": ""Analyze and summarize the main points about cats.""}}}}]}}

Example 6 - Create directory then write file:
USER: ""Create folder 'output' and save result.txt there with content 'Hello'""
YOUR RESPONSE (entire response, nothing else):
{{""steps"": [{{""action"": ""filesystem_create_directory"", ""params"": {{""path"": ""output""}}}}, {{""action"": ""filesystem_write_file"", ""params"": {{""path"": ""output/result.txt"", ""content"": ""Hello""}}}}]}}

═══════════════════════════════════════════════════════════════════
WRONG vs RIGHT - LEARN FROM THESE MISTAKES:
═══════════════════════════════════════════════════════════════════

❌ WRONG (has explanation text):
I'll help you read that file. Here's the JSON:
{{""steps"": [{{""action"": ""read_file"", ""params"": {{""path"": ""1.srt""}}}}]}}

✅ RIGHT (ONLY JSON):
{{""steps"": [{{""action"": ""read_file"", ""params"": {{""path"": ""1.srt""}}}}]}}

❌ WRONG (markdown code block):
```json
{{""steps"": [{{""action"": ""read_file"", ""params"": {{""path"": ""1.srt""}}}}]}}
```

✅ RIGHT (ONLY JSON):
{{""steps"": [{{""action"": ""read_file"", ""params"": {{""path"": ""1.srt""}}}}]}}

❌ WRONG (Python syntax):
read_file(""1.srt"")

✅ RIGHT (ONLY JSON):
{{""steps"": [{{""action"": ""read_file"", ""params"": {{""path"": ""1.srt""}}}}]}}

❌ WRONG (planner doing translation work):
{{""steps"": [{{""action"": ""filesystem_write_file"", ""params"": {{""path"": ""vi.srt"", ""content"": ""1\n00:00:01,000 --> 00:00:04,000\nXin chào thế giới""}}}}]}}

✅ RIGHT (delegate to AI worker):
{{""steps"": [{{""action"": ""process_content"", ""params"": {{""task"": ""translate"", ""source_content"": ""{{{{file_content}}}}"", ""instructions"": ""Translate to Vietnamese"", ""output_path"": ""vi.srt""}}}}]}}

❌ WRONG (empty content in write_file):
{{""steps"": [{{""action"": ""filesystem_write_file"", ""params"": {{""path"": ""output.txt"", ""content"": """"}}}}]}}

✅ RIGHT (write_file only for simple static content):
{{""steps"": [{{""action"": ""filesystem_write_file"", ""params"": {{""path"": ""output.txt"", ""content"": ""Simple static text""}}}}]}}

═══════════════════════════════════════════════════════════════════
SPECIAL INSTRUCTIONS FOR TRANSLATION TASKS:
═══════════════════════════════════════════════════════════════════
When you see a follow-up message with file contents (marked with [FILE:xxx]<<<...>>>):
1. This is Phase 2 - you already read the file in Phase 1
2. Your job: Return write_file with the TRANSLATED content
3. For SRT files: Keep timestamps EXACTLY the same, translate ONLY the subtitle text
4. Preserve all formatting: line numbers, timestamps, blank lines
5. Put the COMPLETE translated content in the ""content"" field

REMEMBER: Your ENTIRE response must be ONLY the JSON object. Nothing before it, nothing after it.

Now respond to the user's request with ONLY valid JSON following the format above.";
            }

            private static List<(string action, Dictionary<string, object> @params)> ParsePlanSteps(string json)
            {
                var steps = new List<(string, Dictionary<string, object>)>();
                try
                {
                    using var doc = JsonDocument.Parse(json);
                    if (!doc.RootElement.TryGetProperty("steps", out var stepsEl) || stepsEl.ValueKind != JsonValueKind.Array)
                        return steps;



                    foreach (var stepEl in stepsEl.EnumerateArray())
                    {
                        if (!stepEl.TryGetProperty("action", out var actionEl) || actionEl.ValueKind != JsonValueKind.String)
                            continue;
                        var action = actionEl.GetString() ?? string.Empty;
                        var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                        if (stepEl.TryGetProperty("params", out var paramsEl) && paramsEl.ValueKind == JsonValueKind.Object)
                        {
                            foreach (var prop in paramsEl.EnumerateObject())
                            {
                                dict[prop.Name] = prop.Value.ValueKind switch
                                {
                                    JsonValueKind.String => prop.Value.GetString() ?? string.Empty,
                                    JsonValueKind.Number => prop.Value.TryGetInt64(out var l) ? l : (object)(prop.Value.TryGetDouble(out var d) ? d : 0),
                                    JsonValueKind.True => true,
                                    JsonValueKind.False => false,
                                    _ => prop.Value.ToString()
                                };
                            }
                        }
                        if (!string.IsNullOrEmpty(action))
                        {
                            steps.Add((action, dict));
                        }
                    }
                }
                catch
                {
                    // ignore parse errors
                }
                return steps;
            }

            private static string ExtractJsonObject(string text)
            {
                // Try direct parse first
                try { using var _ = JsonDocument.Parse(text); return text.Trim(); } catch { }
                // Fallback: find first '{' ... last '}'
                var i = text.IndexOf('{');
                var j = text.LastIndexOf('}');
                if (i >= 0 && j > i)
                {
                    var candidate = text.Substring(i, j - i + 1);
                    try { using var _ = JsonDocument.Parse(candidate); return candidate.Trim(); } catch { }
                }
                return string.Empty;
            }
            private static string ExtractFirstCodeBlock(string text)
            {
                if (string.IsNullOrEmpty(text)) return string.Empty;

                // Strategy 1: Try triple backticks code block
                var start = text.IndexOf("```", StringComparison.Ordinal);
                if (start >= 0)
                {
                    start += 3;
                    // skip optional language tag until end of line
                    var nl = text.IndexOf('\n', start);
                    var contentStart = nl >= 0 ? nl + 1 : start;
                    var end = text.IndexOf("```", contentStart, StringComparison.Ordinal);
                    if (end > contentStart)
                    {
                        var content = text.Substring(contentStart, end - contentStart).Trim();
                        // Only return if it looks like SRT content (has timestamps)
                        if (content.Contains("-->") && content.Contains(":"))
                        {
                            Log.Information($"FALLBACK: Found SRT in code block (length={content.Length})");
                            return content;
                        }
                    }
                }

                // Strategy 2: Look for SRT content after common markers
                var markers = new[] {
                    "vi.srt:", "vi.srt content:", "translated content:", "translation:",
                    "here is the", "đây là", "nội dung", "bản dịch",
                    "output:", "result:"
                };

                foreach (var marker in markers)
                {
                    var markerIndex = text.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                    if (markerIndex >= 0)
                    {
                        // Extract from marker to end
                        var afterMarker = text.Substring(markerIndex + marker.Length).Trim();
                        // Find first SRT timestamp
                        var timestampPattern = "-->";
                        var timestampIndex = afterMarker.IndexOf(timestampPattern, StringComparison.Ordinal);
                        if (timestampIndex >= 0)
                        {
                            // Find start of SRT block (usually a number before timestamp)
                            var searchStart = Math.Max(0, timestampIndex - 100);
                            var srtStart = afterMarker.LastIndexOf('\n', timestampIndex, timestampIndex - searchStart);
                            if (srtStart < 0) srtStart = 0;

                            var srtContent = afterMarker.Substring(srtStart).Trim();
                            if (srtContent.Contains("-->"))
                            {
                                Log.Information($"FALLBACK: Found SRT after marker '{marker}' (length={srtContent.Length})");
                                return srtContent;
                            }
                        }
                    }
                }

                // Strategy 3: Extract all SRT-like content from entire response
                if (text.Contains("-->") && text.Contains(":"))
                {
                    // Find first occurrence of SRT timestamp pattern
                    var lines = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                    int firstSrtLine = -1;

                    for (int i = 0; i < lines.Length; i++)
                    {
                        if (lines[i].Contains("-->"))
                        {
                            // Found timestamp line, check if previous line is a number (subtitle index)
                            if (i > 0 && int.TryParse(lines[i - 1].Trim(), out _))
                            {
                                firstSrtLine = i - 1;
                                break;
                            }
                            // Or if this is the first SRT line
                            else if (i == 0 || (i > 0 && string.IsNullOrWhiteSpace(lines[i - 1])))
                            {
                                firstSrtLine = i;
                                break;
                            }
                        }
                    }

                    if (firstSrtLine >= 0)
                    {
                        // Extract from first SRT line to end
                        var srtLines = lines.Skip(firstSrtLine).ToList();
                        var srtContent = string.Join("\n", srtLines).Trim();

                        // Validate it's actually SRT (has at least 2 timestamps)
                        var timestampCount = srtContent.Split(new[] { "-->" }, StringSplitOptions.None).Length - 1;
                        if (timestampCount >= 2)
                        {
                            Log.Information($"FALLBACK: Extracted SRT from entire response (length={srtContent.Length}, timestamps={timestampCount})");
                            return srtContent;
                        }
                    }
                }

                Log.Warning("FALLBACK: No SRT content found in response");
                return string.Empty;
            }

            /// <summary>
            /// Extract path and content from truncated JSON response
            /// Handles cases where JSON is incomplete due to output token limit
            /// Pattern: {"steps": [{"action": "filesystem_write_file", "params": {"path": "...", "content": "...
            /// </summary>
            private static (string path, string content)? ExtractFromTruncatedJson(string text)
            {
                if (string.IsNullOrWhiteSpace(text)) return null;

                try
                {
                    // Look for filesystem_write_file action in JSON-like structure
                    var actionIndex = text.IndexOf("\"filesystem_write_file\"", StringComparison.OrdinalIgnoreCase);
                    if (actionIndex < 0)
                    {
                        actionIndex = text.IndexOf("\"write_file\"", StringComparison.OrdinalIgnoreCase);
                    }
                    if (actionIndex < 0) return null;

                    // Find params section after action
                    var paramsIndex = text.IndexOf("\"params\"", actionIndex, StringComparison.OrdinalIgnoreCase);
                    if (paramsIndex < 0) return null;

                    // Extract path
                    var pathIndex = text.IndexOf("\"path\"", paramsIndex, StringComparison.OrdinalIgnoreCase);
                    if (pathIndex < 0) return null;

                    var pathValueStart = text.IndexOf(':', pathIndex);
                    if (pathValueStart < 0) return null;
                    pathValueStart = text.IndexOf('"', pathValueStart);
                    if (pathValueStart < 0) return null;
                    pathValueStart++; // Skip opening quote

                    var pathValueEnd = text.IndexOf('"', pathValueStart);
                    if (pathValueEnd < 0) return null;

                    var path = text.Substring(pathValueStart, pathValueEnd - pathValueStart).Trim();
                    if (string.IsNullOrWhiteSpace(path)) return null;

                    Log.Information($"TRUNCATED JSON: Extracted path='{path}'");

                    // Extract content
                    var contentIndex = text.IndexOf("\"content\"", pathValueEnd, StringComparison.OrdinalIgnoreCase);
                    if (contentIndex < 0) return null;

                    var contentValueStart = text.IndexOf(':', contentIndex);
                    if (contentValueStart < 0) return null;
                    contentValueStart = text.IndexOf('"', contentValueStart);
                    if (contentValueStart < 0) return null;
                    contentValueStart++; // Skip opening quote

                    // Content might be truncated, so we take everything from here to the end
                    // or until we find a closing quote that's not escaped
                    var remainingText = text.Substring(contentValueStart);

                    // Try to find the end of content (might be truncated)
                    // Look for patterns that indicate end: "}} or end of string
                    var content = remainingText;

                    // Try to find a reasonable end point
                    // Look for closing quote followed by } or end of text
                    var searchPos = 0;
                    while (searchPos < remainingText.Length)
                    {
                        var quotePos = remainingText.IndexOf('"', searchPos);
                        if (quotePos < 0) break;

                        // Check if this quote is escaped
                        var escapeCount = 0;
                        var checkPos = quotePos - 1;
                        while (checkPos >= 0 && remainingText[checkPos] == '\\')
                        {
                            escapeCount++;
                            checkPos--;
                        }

                        // If even number of escapes (or zero), this quote is not escaped
                        if (escapeCount % 2 == 0)
                        {
                            // Check if followed by } or end
                            var afterQuote = quotePos + 1;
                            if (afterQuote >= remainingText.Length ||
                                (afterQuote < remainingText.Length && remainingText[afterQuote] == '}'))
                            {
                                content = remainingText.Substring(0, quotePos);
                                break;
                            }
                        }

                        searchPos = quotePos + 1;
                    }

                    // Unescape JSON string
                    content = content.Replace("\\n", "\n")
                                    .Replace("\\r", "\r")
                                    .Replace("\\t", "\t")
                                    .Replace("\\\"", "\"")
                                    .Replace("\\\\", "\\");

                    if (string.IsNullOrWhiteSpace(content))
                    {
                        Log.Warning("TRUNCATED JSON: Content is empty after extraction");
                        return null;
                    }

                    Log.Information($"TRUNCATED JSON: Extracted content length={content.Length}");
                    return (path, content);
                }
                catch (Exception ex)
                {
                    Log.Warning($"TRUNCATED JSON: Failed to extract - {ex.Message}");
                    return null;
                }
            }

            private static (string path, string content)? ExtractPythonWriteFile(string text)
            {
                if (string.IsNullOrWhiteSpace(text)) return null;
                // Look for write_file("<path>", """<content>""")
                var idx = text.IndexOf("write_file(", StringComparison.OrdinalIgnoreCase);
                if (idx < 0) return null;
                var startArgs = text.IndexOf('(', idx);
                var endArgs = text.IndexOf(')', startArgs + 1);
                if (startArgs < 0 || endArgs < 0 || endArgs <= startArgs) return null;
                var args = text.Substring(startArgs + 1, endArgs - startArgs - 1);
                // First arg: quoted path
                var firstQuote = args.IndexOf('"');
                if (firstQuote < 0) firstQuote = args.IndexOf('\'');
                if (firstQuote < 0) return null;
                var quoteChar = args[firstQuote];
                var secondQuote = args.IndexOf(quoteChar, firstQuote + 1);
                if (secondQuote < 0) return null;
                var path = args.Substring(firstQuote + 1, secondQuote - firstQuote - 1).Trim();
                // Content: look for triple quotes
                var triple1 = args.IndexOf("\"\"\"", secondQuote + 1, StringComparison.Ordinal);
                var triple2 = args.IndexOf("'''", secondQuote + 1, StringComparison.Ordinal);
                int contentStart = -1; string triple = "";
                if (triple1 >= 0 && (triple2 < 0 || triple1 < triple2)) { contentStart = triple1 + 3; triple = "\"\"\""; }
                else if (triple2 >= 0) { contentStart = triple2 + 3; triple = "'''"; }
                if (contentStart < 0) return null;
                var contentEnd = args.IndexOf(triple, contentStart, StringComparison.Ordinal);
                if (contentEnd <= contentStart) return null;
                var content = args.Substring(contentStart, contentEnd - contentStart);
                return (path, content);
            }

            private static string ExtractTargetSrt(string originalRequest, List<string> readFiles)
            {
                // Find *.srt tokens in the request; pick one not among read files (likely target)
                var tokens = originalRequest.Split(new[] { ' ', '\\', '/', '\n', '\r', '"', '\'', '(', ')', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                var srts = tokens.Where(t => t.EndsWith(".srt", StringComparison.OrdinalIgnoreCase)).ToList();
                if (srts.Count == 0) return string.Empty;
                // normalize read file names (basename only)
                var readBase = new HashSet<string>(readFiles.Select(Path.GetFileName).Where(x => !string.IsNullOrEmpty(x))!.Select(x => x!), StringComparer.OrdinalIgnoreCase);
                var candidate = srts.FirstOrDefault(t => !readBase.Contains(Path.GetFileName(t) ?? string.Empty));
                return candidate ?? string.Empty;
            }


            private static string BuildFollowupUserMessage(string originalRequest, List<(string file, string content)> files)
            {
                var sb = new StringBuilder();
                sb.AppendLine($"Original request: {originalRequest}");
                sb.AppendLine();
                sb.AppendLine("File contents read:");
                foreach (var (file, content) in files)
                {
                    sb.AppendLine($"[FILE:{file}]<<<");
                    // 🔧 KHÔNG TRUNCATE - Gửi toàn bộ nội dung cho planner
                    // Gemini-2.5-flash có context window 1M tokens, đủ để xử lý file lớn
                    sb.AppendLine(content);
                    sb.AppendLine(">>>");
                }
                sb.AppendLine();
                sb.AppendLine("Now respond with ONLY JSON to complete the task. Example:");
                sb.AppendLine(@"{""steps"": [{""action"": ""write_file"", ""params"": {""path"": ""3.srt"", ""content"": ""1\n00:00:01,000 --> 00:00:04,000\nTranslated text here...""}}]}");
                sb.AppendLine();
                sb.AppendLine("For SRT translation: preserve timestamps exactly, translate only subtitle text, keep numbering and format.");
                return sb.ToString();
            }

            private static string FormatParams(Dictionary<string, object> p)
            {
                return string.Join(", ", p.Select(kv => $"{kv.Key}={kv.Value}"));
            }


        /// <summary>
        /// Format file size to human readable format
        /// </summary>
        private static string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        #endregion

        #region Helper Methods for Official MCP

        /// <summary>
        /// Extract text from Official MCP CallToolResult
        /// </summary>
        private string ExtractTextFromToolResult(ModelContextProtocol.Protocol.CallToolResult toolResult)
        {
            if (toolResult.Content == null || toolResult.Content.Count == 0)
            {
                return "No content";
            }

            var firstBlock = toolResult.Content[0];
            var textProp = firstBlock.GetType().GetProperty("Text");
            if (textProp != null)
            {
                return textProp.GetValue(firstBlock)?.ToString() ?? "No content";
            }

            return "No content";
        }

        /// <summary>
        /// Normalize tool parameters: convert empty/relative paths to absolute workspace paths
        /// </summary>
        private Dictionary<string, object?> NormalizeToolParams(Dictionary<string, object?> originalParams, string workspaceDirectory)
        {
            var normalized = new Dictionary<string, object?>(originalParams);

            if (normalized.TryGetValue("path", out var pathObj) && pathObj is string pathStr)
            {
                // If path is empty, ".", or "/", replace with workspace directory
                if (string.IsNullOrWhiteSpace(pathStr) || pathStr == "." || pathStr == "/")
                {
                    normalized["path"] = workspaceDirectory;
                }
                // If path is relative (doesn't start with drive letter or \\), make it absolute
                else if (!Path.IsPathRooted(pathStr))
                {
                    normalized["path"] = Path.Combine(workspaceDirectory, pathStr);
                }
            }

            return normalized;
        }

        #endregion

        #region Official MCP Service Integration

        /// <summary>
        /// Test Official MCP Service - Khởi tạo và lấy danh sách tools
        /// </summary>
        public async Task<string> TestOfficialMcpServiceAsync(string workspace, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.Information("🧪 TEST: Bắt đầu test Official MCP Service");

                // Khởi tạo Official MCP Service
                if (!_officialMcpService.IsInitialized)
                {
                    _logger.Information("🔧 TEST: Khởi tạo Official MCP Service với workspace: {Workspace}", workspace);
                    await _officialMcpService.InitializeAsync(workspace, cancellationToken);
                }

                // Lấy danh sách tools
                _logger.Information("📋 TEST: Lấy danh sách tools từ Official MCP Service");
                var tools = await _officialMcpService.GetAllToolsAsync(cancellationToken);

                var result = new StringBuilder();
                result.AppendLine($"✅ Official MCP Service đã khởi tạo thành công!");
                result.AppendLine($"📊 Số lượng servers: {_officialMcpService.ServerCount}");
                result.AppendLine($"🛠️ Số lượng tools: {tools.Count}");
                result.AppendLine();
                result.AppendLine("📋 Danh sách tools:");

                foreach (var tool in tools)
                {
                    result.AppendLine($"  • {tool.Name}: {tool.Description}");
                }

                _logger.Information("✅ TEST: Official MCP Service hoạt động tốt");
                return result.ToString();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ TEST: Lỗi khi test Official MCP Service");
                return $"❌ Lỗi: {ex.Message}\n\n{ex.StackTrace}";
            }
        }

        /// <summary>
        /// Test đọc file sử dụng Official MCP Service
        /// </summary>
        public async Task<string> TestReadFileWithOfficialMcpAsync(string filePath, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.Information("📖 TEST: Đọc file {FilePath} bằng Official MCP Service", filePath);

                // Đảm bảo service đã được khởi tạo
                if (!_officialMcpService.IsInitialized)
                {
                    return "❌ Official MCP Service chưa được khởi tạo. Vui lòng chạy TestOfficialMcpServiceAsync trước.";
                }

                // Execute read_file tool
                var args = new Dictionary<string, object?>
                {
                    ["path"] = filePath
                };

                var result = await _officialMcpService.ExecuteToolAsync("filesystem_read_file", args, cancellationToken);

                // Parse result - lấy text từ content block đầu tiên
                var content = "No content";
                if (result.Content != null && result.Content.Count > 0)
                {
                    var firstBlock = result.Content[0];
                    // Try to get text property via reflection (API không stable)
                    var textProp = firstBlock.GetType().GetProperty("Text");
                    if (textProp != null)
                    {
                        content = textProp.GetValue(firstBlock)?.ToString() ?? "No content";
                    }
                }

                _logger.Information("✅ TEST: Đọc file thành công, độ dài: {Length} ký tự", content.Length);

                return $"✅ Đọc file thành công!\n\nNội dung ({content.Length} ký tự):\n\n{content}";
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ TEST: Lỗi khi đọc file");
                return $"❌ Lỗi: {ex.Message}";
            }
        }

        /// <summary>
        /// Test ghi file sử dụng Official MCP Service
        /// </summary>
        public async Task<string> TestWriteFileWithOfficialMcpAsync(string filePath, string content, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.Information("✍️ TEST: Ghi file {FilePath} bằng Official MCP Service", filePath);

                // Đảm bảo service đã được khởi tạo
                if (!_officialMcpService.IsInitialized)
                {
                    return "❌ Official MCP Service chưa được khởi tạo. Vui lòng chạy TestOfficialMcpServiceAsync trước.";
                }

                // Execute write_file tool
                var args = new Dictionary<string, object?>
                {
                    ["path"] = filePath,
                    ["content"] = content
                };

                var result = await _officialMcpService.ExecuteToolAsync("filesystem_write_file", args, cancellationToken);

                _logger.Information("✅ TEST: Ghi file thành công");

                return $"✅ Ghi file thành công!\n\nĐường dẫn: {filePath}\nĐộ dài: {content.Length} ký tự";
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ TEST: Lỗi khi ghi file");
                return $"❌ Lỗi: {ex.Message}";
            }
        }

        #endregion

        #region Content Processing

        /// <summary>
        /// Process content using User Model (translate, analyze, summarize, etc.)
        /// </summary>
        private async Task<string> ProcessContentAsync(
            string task,
            string sourceContent,
            string instructions,
            string userModel,
            string originalRequest,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // Build system prompt for content processing
                var systemPrompt = $@"You are an AI content processor. Your task: {task}

Instructions: {instructions}

Original user request: {originalRequest}

IMPORTANT RULES:
- Output ONLY the processed content
- Do NOT add explanations, comments, or metadata
- Do NOT wrap output in code blocks or markdown
- For translation: preserve original format (SRT timestamps, line breaks, etc.)
- For analysis: provide clear, structured output
- Be accurate and thorough";

                // Call user model to process content
                var result = await GenerateChatAsync(
                    sourceContent,
                    userModel,
                    systemPrompt,
                    temperature: 0.3, // Conservative for accuracy
                    maxTokens: 131072, // Large output for long content
                    maxRetries: 3,
                    cancellationToken: cancellationToken);

                if (!result.IsSuccess)
                {
                    return $"Error processing content: {result.ErrorMessage}";
                }

                var processedContent = result.AiGeneratedName ?? string.Empty;

                return processedContent;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ CONTENT PROCESSOR: Exception during content processing");
                return $"Exception during content processing: {ex.Message}";
            }
        }

        #endregion

        #region File Writing

        /// <summary>
        /// Ghi file thông qua MCP filesystem service
        /// </summary>
        private async Task<string> WriteFileWithChunkingAsync(
            string filePath,
            string content,
            string workspaceDirectory,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // Normalize path to workspace directory
                string normalizedPath = filePath;
                if (!Path.IsPathRooted(filePath))
                {
                    normalizedPath = Path.Combine(workspaceDirectory, filePath);
                }

                var args = new Dictionary<string, object?>
                {
                    ["path"] = normalizedPath,
                    ["content"] = content
                };

                var result = await _officialMcpService.ExecuteToolAsync("filesystem_write_file", args, cancellationToken);
                return ExtractTextFromToolResult(result);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error writing file '{FilePath}'", filePath);
                throw;
            }
        }

        #endregion
    }
}

