using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using cutV.Services.Interfaces;
using ModelContextProtocol.Protocol;
using Serilog;

namespace cutV.Services
{
    /// <summary>
    /// Orchestrator để điều phối giữa Web AI Browser và MCP
    /// Workflow: User → Browser (Planning) → MCP Tools → Browser (Final Response) → User
    /// </summary>
    public class McpOrchestrator
    {
        private readonly IWebAutoService _geminiService;
        private readonly OfficialMcpService _mcpService;
        private readonly IMcpWorkspaceService _workspaceService;
        private readonly ILogger _logger;

        /// <summary>
        /// Flag để track MCP có đang EXECUTE TOOLS không
        /// GeminiService sẽ check flag này để biết có nên đợi thêm không
        /// CHỈ set true khi đang execute tools, KHÔNG set khi đang ask AI
        /// </summary>
        public bool IsMcpExecutingTools { get; private set; }

        /// <summary>
        /// Feature flag: Ưu tiên parse JSON trước khi kiểm tra "từ chối/dừng"
        /// Mặc định: true (an toàn hơn, ít bỏ sót tool)
        /// </summary>
        private const bool PARSE_JSON_FIRST = true;

        /// <summary>
        /// Whitelist các tool được phép thực thi (an toàn)
        /// </summary>
        private static readonly HashSet<string> ALLOWED_TOOLS = new HashSet<string>
        {
            "filesystem_read_text_file",
            "filesystem_write_file",
            "filesystem_edit_file",
            "filesystem_list_directory",
            "filesystem_create_directory",
            "filesystem_move_file",
            "filesystem_search_files",
            "filesystem_get_file_info",
            "filesystem_read_multiple_files",
            "filesystem_directory_tree"
        };

        /// <summary>
        /// Giới hạn số bước tối đa trong một kế hoạch (tránh vòng lặp vô hạn)
        /// </summary>
        private const int MAX_STEPS_PER_PLAN = 10;

        // ⚠️ PLANNING_PROMPT_TEMPLATE đã bị XÓA - BẮT BUỘC dùng file prompt từ MCP Settings
        // Xem McpSettingsViewModel.McpPromptFilePath để cấu hình file prompt

        public McpOrchestrator(
            IWebAutoService geminiService,
            OfficialMcpService mcpService,
            IMcpWorkspaceService workspaceService)
        {
            _geminiService = geminiService ?? throw new ArgumentNullException(nameof(geminiService));
            _mcpService = mcpService ?? throw new ArgumentNullException(nameof(mcpService));
            _workspaceService = workspaceService ?? throw new ArgumentNullException(nameof(workspaceService));
            _logger = Log.ForContext<McpOrchestrator>();
        }

        /// <summary>
        /// Xử lý user message với MCP support
        /// </summary>
        public async Task<string> ProcessWithMcpAsync(
            string userMessage,
            string workspaceDirectory,
            CancellationToken cancellationToken = default)
        {
            return await ProcessWithMcpAsync(userMessage, workspaceDirectory, null, cancellationToken);
        }

        /// <summary>
        /// Xử lý user message với MCP support và custom prompt template PATH (hoặc content)
        /// </summary>
        /// <param name="userMessage">User message (prompt thuần, không có system prompt)</param>
        /// <param name="workspaceDirectory">Workspace directory</param>
        /// <param name="customPromptTemplate">PATH đến file prompt (hoặc nội dung prompt nếu không phải path)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        public async Task<string> ProcessWithMcpAsync(
            string userMessage,
            string workspaceDirectory,
            string? customPromptTemplate,
            CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.Information("🎭 ORCHESTRATOR: Starting MCP-enabled processing for message: {Message}",
                    userMessage.Substring(0, Math.Min(50, userMessage.Length)));

                // 🔍 LOG DEBUG DUPLICATE - ORCHESTRATOR RECEIVED PARAMETERS
                _logger.Information("🔍 DEBUG DUPLICATE: ========== ORCHESTRATOR RECEIVED ==========");
                _logger.Information("🔍 DEBUG DUPLICATE: userMessage length = {Length}", userMessage.Length);
                _logger.Information("🔍 DEBUG DUPLICATE: userMessage preview: {Preview}", userMessage.Substring(0, Math.Min(150, userMessage.Length)));
                _logger.Information("🔍 DEBUG DUPLICATE: customPromptTemplate parameter = {Param}", customPromptTemplate ?? "NULL");
                _logger.Information("🔍 DEBUG DUPLICATE: Is file path? {IsFile}", !string.IsNullOrEmpty(customPromptTemplate) && File.Exists(customPromptTemplate));

                // Step 1: Initialize MCP
                await InitializeMcpAsync(workspaceDirectory, cancellationToken);

                // Step 2: Get available tools
                var tools = await GetAvailableToolsAsync();
                _logger.Information("🔧 ORCHESTRATOR: Found {Count} available MCP tools", tools.Count);

                // Step 3: Load custom prompt template if it's a file path
                string? promptContent = customPromptTemplate;
                if (!string.IsNullOrEmpty(customPromptTemplate) && File.Exists(customPromptTemplate))
                {
                    try
                    {
                        _logger.Information("🔍 DEBUG DUPLICATE: ⚠️ READING FILE: {Path}", customPromptTemplate);
                        promptContent = await File.ReadAllTextAsync(customPromptTemplate, cancellationToken);
                        _logger.Information("📄 ORCHESTRATOR: Loaded custom prompt from file: {Path} ({Length} chars)",
                            customPromptTemplate, promptContent.Length);
                        _logger.Information("🔍 DEBUG DUPLICATE: promptContent loaded from file = {Length} chars", promptContent.Length);
                        _logger.Information("🔍 DEBUG DUPLICATE: promptContent preview: {Preview}", promptContent.Substring(0, Math.Min(100, promptContent.Length)));
                    }
                    catch (Exception ex)
                    {
                        _logger.Warning(ex, "⚠️ ORCHESTRATOR: Failed to load custom prompt file, using as content");
                    }
                }
                else
                {
                    _logger.Information("🔍 DEBUG DUPLICATE: NOT reading file, using customPromptTemplate as content");
                }

                // Step 4: Ask AI to create a plan (KHÔNG set flag, vì đang ask AI)
                var plan = await CreateExecutionPlanAsync(userMessage, workspaceDirectory, tools, promptContent, cancellationToken);

                // Step 4: Execute tools if needed
                string toolResults = string.Empty;
                if (plan.NeedsTools && plan.Steps.Count > 0)
                {
                    _logger.Information("🔨 ORCHESTRATOR: Executing {Count} tool steps", plan.Steps.Count);

                    // Set flag: Bắt đầu execute tools
                    IsMcpExecutingTools = true;
                    _logger.Information("🔧 ORCHESTRATOR: Set IsMcpExecutingTools = true");

                    try
                    {
                        toolResults = await ExecuteToolStepsAsync(plan.Steps, cancellationToken);
                    }
                    finally
                    {
                        // Clear flag: Execute tools xong
                        IsMcpExecutingTools = false;
                        _logger.Information("🏁 ORCHESTRATOR: Set IsMcpExecutingTools = false");
                    }

                    // Step 5: Get final response from AI with tool results (KHÔNG set flag, vì đang ask AI)
                    // Loop để xử lý trường hợp AI yêu cầu thêm tools sau khi nhận kết quả
                    var finalResponse = await GetFinalResponseAsync(userMessage, toolResults, cancellationToken);

                    // Kiểm tra xem response có yêu cầu thêm tools không
                    int maxIterations = 5; // Giới hạn số lần lặp để tránh vòng lặp vô hạn
                    int iteration = 0;

                    while (iteration < maxIterations)
                    {
                        iteration++;
                        _logger.Information("🔍 ORCHESTRATOR: Checking if response needs more tools (iteration {Iteration}/{Max})", iteration, maxIterations);

                        // Parse response để kiểm tra needsTools
                        var parsedResponse = ParseExecutionPlan(finalResponse);

                        if (parsedResponse.NeedsTools && parsedResponse.Steps.Count > 0)
                        {
                            _logger.Information("🔨 ORCHESTRATOR: Response needs {Count} more tool(s), executing...", parsedResponse.Steps.Count);

                            // Set flag: Bắt đầu execute tools
                            IsMcpExecutingTools = true;
                            _logger.Information("🔧 ORCHESTRATOR: Set IsMcpExecutingTools = true");

                            try
                            {
                                var additionalToolResults = await ExecuteToolStepsAsync(parsedResponse.Steps, cancellationToken);

                                // QUAN TRỌNG: Clear flag TRƯỚC KHI gọi GetFinalResponseAsync
                                // Nếu không, GeminiService sẽ thấy flag = true và bỏ qua response của AI
                                IsMcpExecutingTools = false;
                                _logger.Information("🏁 ORCHESTRATOR: Set IsMcpExecutingTools = false (before GetFinalResponseAsync)");

                                // Gọi lại GetFinalResponseAsync với kết quả mới
                                finalResponse = await GetFinalResponseAsync(userMessage, additionalToolResults, cancellationToken);
                            }
                            catch
                            {
                                // Đảm bảo clear flag nếu có lỗi
                                IsMcpExecutingTools = false;
                                _logger.Information("🏁 ORCHESTRATOR: Set IsMcpExecutingTools = false (on error)");
                                throw;
                            }
                        }
                        else
                        {
                            _logger.Information("✅ ORCHESTRATOR: No more tools needed, response is final");
                            break;
                        }
                    }

                    if (iteration >= maxIterations)
                    {
                        _logger.Warning("⚠️ ORCHESTRATOR: Reached max iterations ({Max}), stopping tool execution loop", maxIterations);
                    }

                    _logger.Information("✅ ORCHESTRATOR: Processing completed successfully");
                    return finalResponse;
                }
                else
                {
                    // No tools needed - return error message
                    _logger.Warning("⚠️ ORCHESTRATOR: AI returned needsTools: false - Invalid format");
                    return "❌ AI trả về không đúng format!";
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ ORCHESTRATOR: Error during MCP processing");
                // ❌ THROW EXCEPTION thay vì return error string
                throw; // Re-throw để caller xử lý
            }
        }

        /// <summary>
        /// Initialize MCP service với workspace
        /// </summary>
        private async Task InitializeMcpAsync(string workspaceDirectory, CancellationToken cancellationToken)
        {
            _logger.Information("🔧 ORCHESTRATOR: Initializing MCP with workspace: {Workspace}", workspaceDirectory);

            // Validate workspace
            if (!await _workspaceService.ValidateWorkspaceAsync(workspaceDirectory))
            {
                throw new InvalidOperationException($"Invalid workspace directory: {workspaceDirectory}");
            }

            // Set workspace
            await _workspaceService.SetWorkspaceAsync(workspaceDirectory);

            // Initialize MCP service
            if (!_mcpService.IsInitialized)
            {
                await _mcpService.InitializeAsync(workspaceDirectory, cancellationToken);
            }

            _logger.Information("✅ ORCHESTRATOR: MCP initialized successfully");
        }

        /// <summary>
        /// Get available MCP tools
        /// </summary>
        private async Task<List<ToolInfo>> GetAvailableToolsAsync()
        {
            var mcpTools = await _mcpService.GetAllToolsAsync();
            return mcpTools.Select(t => new ToolInfo
            {
                Name = t.Name,
                Description = t.Description ?? "No description",
                InputSchema = t.InputSchema
            }).ToList();
        }

        /// <summary>
        /// Ask AI to create execution plan - Với retry logic
        /// </summary>
        private async Task<ExecutionPlan> CreateExecutionPlanAsync(
            string userMessage,
            string workspaceDirectory,
            List<ToolInfo> tools,
            string? customPromptTemplate,
            CancellationToken cancellationToken)
        {
            const int MAX_RETRIES = 2;

            for (int attempt = 0; attempt <= MAX_RETRIES; attempt++)
            {
                try
                {
                    if (attempt > 0)
                    {
                        _logger.Information("🔄 ORCHESTRATOR: Retry attempt {Attempt}/{Max}", attempt, MAX_RETRIES);
                        await Task.Delay(1000 * attempt, cancellationToken); // Exponential backoff
                    }

                    _logger.Information("🧠 ORCHESTRATOR: Asking AI to create execution plan (attempt {Attempt})", attempt + 1);

                    // ⚠️ BẮT BUỘC phải có custom prompt từ file
                    if (string.IsNullOrEmpty(customPromptTemplate))
                    {
                        var errorMsg = "❌ ORCHESTRATOR: Không có file prompt! Vui lòng cấu hình file prompt trong Tab 'Cấu hình MCP' → 'File Prompt cho MCP'";
                        _logger.Error(errorMsg);
                        throw new InvalidOperationException(errorMsg);
                    }

                    _logger.Information("📄 ORCHESTRATOR: Using custom prompt template from file ({Length} chars)", customPromptTemplate.Length);

                    // 🔍 LOG DEBUG DUPLICATE - BEFORE BUILDING PLANNING PROMPT
                    _logger.Information("🔍 DEBUG DUPLICATE: ========== BUILDING PLANNING PROMPT ==========");
                    _logger.Information("🔍 DEBUG DUPLICATE: customPromptTemplate length = {Length}", customPromptTemplate.Length);
                    _logger.Information("🔍 DEBUG DUPLICATE: customPromptTemplate preview: {Preview}", customPromptTemplate.Substring(0, Math.Min(100, customPromptTemplate.Length)));
                    _logger.Information("🔍 DEBUG DUPLICATE: userMessage length = {Length}", userMessage.Length);
                    _logger.Information("🔍 DEBUG DUPLICATE: userMessage preview: {Preview}", userMessage.Substring(0, Math.Min(100, userMessage.Length)));

                    // Build planning prompt: Append userMessage vào cuối prompt từ file (KHÔNG thêm "YÊU CẦU:")
                    var planningPrompt = $"{customPromptTemplate}\n\n{userMessage}";

                    _logger.Information("📏 ORCHESTRATOR: Planning prompt length: {Length} chars", planningPrompt.Length);
                    _logger.Information("🔍 DEBUG DUPLICATE: ⚠️ FINAL planningPrompt length = {Length} chars", planningPrompt.Length);
                    _logger.Information("🔍 DEBUG DUPLICATE: ⚠️ FORMULA: {Template} + {Separator} + {User} = {Total}",
                        customPromptTemplate.Length, 2, userMessage.Length, planningPrompt.Length);
                    _logger.Information("🔍 DEBUG DUPLICATE: planningPrompt preview: {Preview}", planningPrompt.Substring(0, Math.Min(150, planningPrompt.Length)));

                    // Send to Gemini for planning
                    var sendSuccess = await _geminiService.SendPromptAsync(planningPrompt);
                    if (!sendSuccess)
                    {
                        _logger.Warning("⚠️ ORCHESTRATOR: Failed to send planning prompt");
                        if (attempt < MAX_RETRIES) continue;
                        throw new InvalidOperationException("Failed to send planning prompt to Gemini");
                    }

                    // Get plan from Gemini
                    var planJson = await _geminiService.GetResponseAsync(cancellationToken);
                    _logger.Information("📋 ORCHESTRATOR: Received plan from AI (length: {Length})", planJson.Length);
                    _logger.Information("📄 ORCHESTRATOR: FULL PLAN JSON: {Plan}", planJson);

                    // Parse plan
                    _logger.Information("🔍 ORCHESTRATOR: Calling ParseExecutionPlan...");
                    var plan = ParseExecutionPlan(planJson);
                    _logger.Information("✅ ORCHESTRATOR: ParseExecutionPlan returned - NeedsTools: {NeedsTools}, Steps: {Steps}",
                        plan.NeedsTools, plan.Steps.Count);

                    // Validate plan - nếu invalid và còn retry thì thử lại
                    if (plan.NeedsTools && plan.Steps.Count == 0)
                    {
                        _logger.Warning("⚠️ ORCHESTRATOR: Plan indicates needsTools=true but has no steps");
                        if (attempt < MAX_RETRIES)
                        {
                            _logger.Information("🔄 ORCHESTRATOR: Will retry to get valid plan");
                            continue;
                        }
                    }

                    if (plan.NeedsTools && plan.Steps.Count > 0)
                    {
                        _logger.Information("✅ ORCHESTRATOR: Plan parsed successfully - NeedsTools: true, Steps: {Steps}",
                            plan.Steps.Count);
                        foreach (var step in plan.Steps)
                        {
                            _logger.Information("   📌 Step: {Tool} - {Purpose}", step.Tool, step.Purpose);
                        }
                    }
                    else
                    {
                        _logger.Information("ℹ️ ORCHESTRATOR: Plan parsed - NeedsTools: {NeedsTools}, Steps: {Steps}",
                            plan.NeedsTools, plan.Steps.Count);
                    }

                    return plan;
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "❌ ORCHESTRATOR: Error creating execution plan (attempt {Attempt})", attempt + 1);

                    if (attempt >= MAX_RETRIES)
                    {
                        _logger.Error("❌ ORCHESTRATOR: All retry attempts exhausted");
                        return new ExecutionPlan { NeedsTools = false, Steps = new List<ToolStep>() };
                    }
                }
            }

            // Fallback
            return new ExecutionPlan { NeedsTools = false, Steps = new List<ToolStep>() };
        }

        /// <summary>
        /// Fix Windows path escaping trong JSON - Gemini thường trả về C:\Users thay vì C:\\Users
        /// </summary>
        private string FixWindowsPathEscaping(string json)
        {
            try
            {
                // Generic fix: Escape any Windows-style paths inside JSON string values (e.g., in reasoning/purpose)
                // Match sequences like C:\Something\... up to the end quote/newline, then double the backslashes
                var genericPathPattern = new Regex(@"[A-Za-z]:\\[^""\r\n]*");
                json = genericPathPattern.Replace(json, match =>
                {
                    var value = match.Value;
                    // If already escaped (contains \\) the regex wouldn't match double slashes as single, but keep safe-guard
                    if (value.Contains("\\\\")) return value;
                    var escaped = value.Replace("\\", "\\\\");
                    _logger.Information("🔧 ORCHESTRATOR: Escaped Windows path in text: '{Original}' → '{Escaped}'", value, escaped);
                    return escaped;
                });

                // Specific fix: only for path field values "path": "C:\\Users\\..."
                var pathPattern = new Regex(@"""path""\s*:\s*""([^""]+)""");
                json = pathPattern.Replace(json, match =>
                {
                    var pathValue = match.Groups[1].Value;
                    if (pathValue.Contains("\\\\"))
                    {
                        return match.Value;
                    }
                    var escapedPath = pathValue.Replace("\\", "\\\\");
                    _logger.Information("🔧 ORCHESTRATOR: Fixed path escaping: '{Original}' → '{Escaped}'", pathValue, escapedPath);
                    return $"\"path\":\"{escapedPath}\"";
                });

                return json;
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "⚠️ ORCHESTRATOR: Failed to fix path escaping, using original JSON");
                return json;
            }
        }

        /// <summary>
        /// Parse execution plan từ JSON response - Cải thiện với validation và edge cases
        /// </summary>
        private ExecutionPlan ParseExecutionPlan(string jsonResponse)
        {
            try
            {
                _logger.Information("🔍 ORCHESTRATOR: Parsing response (length: {Length})", jsonResponse.Length);

                // Edge case 1: Response quá ngắn hoặc bị interrupt
                if (jsonResponse.Length < 20)
                {
                    _logger.Warning("⚠️ ORCHESTRATOR: Response too short ({Length} chars), likely interrupted",
                        jsonResponse.Length);
                    return new ExecutionPlan { NeedsTools = false, Steps = new List<ToolStep>() };
                }

                _logger.Information("📄 ORCHESTRATOR: Raw response preview: {Preview}",
                    jsonResponse.Substring(0, Math.Min(300, jsonResponse.Length)));

                string json = jsonResponse.Trim();
                string textOutsideJson = ""; // Phần text ngoài JSON để kiểm tra refusal

                // Method 1: Remove markdown code blocks nếu có
                if (json.Contains("```json"))
                {
                    _logger.Information("🔧 ORCHESTRATOR: Detected markdown json block, extracting...");
                    var match = Regex.Match(json, @"```json\s*([\s\S]*?)\s*```", RegexOptions.Multiline);
                    if (match.Success)
                    {
                        json = match.Groups[1].Value.Trim();
                        _logger.Information("✅ ORCHESTRATOR: Extracted JSON from markdown block");
                    }
                }
                else if (json.Contains("```"))
                {
                    _logger.Information("🔧 ORCHESTRATOR: Detected markdown code block, extracting...");
                    var match = Regex.Match(json, @"```\s*([\s\S]*?)\s*```", RegexOptions.Multiline);
                    if (match.Success)
                    {
                        json = match.Groups[1].Value.Trim();
                        _logger.Information("✅ ORCHESTRATOR: Extracted JSON from code block");
                    }
                }

                // Method 2: Extract JSON object từ text (tìm { ... } ngoài cùng)
                if (!json.StartsWith("{"))
                {
                    _logger.Information("🔧 ORCHESTRATOR: JSON không bắt đầu bằng {{, trying to extract...");
                    var jsonMatch = Regex.Match(json, @"\{(?:[^{}]|(?<open>\{)|(?<-open>\}))+(?(open)(?!))\}", RegexOptions.Multiline);
                    if (jsonMatch.Success)
                    {
                        // Lưu phần text ngoài JSON để kiểm tra refusal
                        int jsonStart = jsonMatch.Index;
                        int jsonEnd = jsonMatch.Index + jsonMatch.Length;
                        textOutsideJson = jsonResponse.Substring(0, jsonStart) +
                                         (jsonEnd < jsonResponse.Length ? jsonResponse.Substring(jsonEnd) : "");

                        json = jsonMatch.Value;
                        _logger.Information("✅ ORCHESTRATOR: Extracted JSON object from text");
                    }
                    else
                    {
                        _logger.Warning("⚠️ ORCHESTRATOR: No JSON object found in response");
                        _logger.Warning("📄 ORCHESTRATOR: Full response: {Response}", jsonResponse);
                        return new ExecutionPlan { NeedsTools = false, Steps = new List<ToolStep>() };
                    }
                }
                else
                {
                    // JSON bắt đầu từ đầu, không có text ngoài
                    textOutsideJson = "";
                }

                // Edge case 3: JSON quá ngắn sau extraction
                if (json.Length < 10)
                {
                    _logger.Warning("⚠️ ORCHESTRATOR: Extracted JSON too short ({Length} chars)", json.Length);
                    return new ExecutionPlan { NeedsTools = false, Steps = new List<ToolStep>() };
                }

                // Fix Windows path escaping issue: C:\Users → C:\\Users
                // Gemini trả về path Windows không escape, cần fix trước khi parse
                json = FixWindowsPathEscaping(json);

                // Log JSON trước khi parse
                _logger.Information("📋 ORCHESTRATOR: JSON to parse: {Json}",
                    json.Substring(0, Math.Min(500, json.Length)));

                // Parse JSON với options robust
                var plan = System.Text.Json.JsonSerializer.Deserialize<ExecutionPlan>(json,
                    new System.Text.Json.JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        AllowTrailingCommas = true,
                        ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip
                    });

                if (plan == null)
                {
                    _logger.Warning("⚠️ ORCHESTRATOR: Deserialized plan is null");
                    return new ExecutionPlan { NeedsTools = false, Steps = new List<ToolStep>() };
                }

                // Validate plan structure
                if (plan.Steps == null)
                {
                    _logger.Warning("⚠️ ORCHESTRATOR: Plan.Steps is null, initializing empty list");
                    plan.Steps = new List<ToolStep>();
                }

                _logger.Information("✅ ORCHESTRATOR: Successfully parsed plan - NeedsTools: {NeedsTools}, Steps: {Steps}",
                    plan.NeedsTools, plan.Steps.Count);

                // PARSE_JSON_FIRST: Kiểm tra refusal SAU khi parse thành công
                if (PARSE_JSON_FIRST)
                {
                    // Nếu có kế hoạch hợp lệ (needsTools=true và có steps), ưu tiên thực thi
                    if (plan.NeedsTools && plan.Steps.Count > 0)
                    {
                        _logger.Information("✅ ORCHESTRATOR: Valid plan found, skipping refusal check (PARSE_JSON_FIRST=true)");

                        // Validate steps: tool whitelist, path trong workspace, giới hạn số bước
                        var validatedPlan = ValidatePlan(plan);
                        return validatedPlan;
                    }
                }

                // Kiểm tra refusal CHỈ trong phần text ngoài JSON
                if (!string.IsNullOrEmpty(textOutsideJson))
                {
                    var refusalPatterns = new[] {
                        "dừng câu trả lời",
                        "stopped this response",
                        "I cannot",
                        "I can't",
                        "I'm unable",
                        "không thể thực hiện"
                    };

                    if (refusalPatterns.Any(p => textOutsideJson.Contains(p, StringComparison.OrdinalIgnoreCase)))
                    {
                        _logger.Warning("⚠️ ORCHESTRATOR: Detected refusal pattern in text outside JSON");
                        _logger.Warning("📄 ORCHESTRATOR: Text outside JSON: {Text}",
                            textOutsideJson.Substring(0, Math.Min(200, textOutsideJson.Length)));
                        return new ExecutionPlan { NeedsTools = false, Steps = new List<ToolStep>() };
                    }
                }

                return plan;
            }
            catch (System.Text.Json.JsonException ex)
            {
                _logger.Error(ex, "❌ ORCHESTRATOR: JSON parsing error");
                _logger.Warning("⚠️ JSON không parse được: {Message}", ex.Message);
                _logger.Warning("⚠️ JSON content: {Content}", 
                    jsonResponse.Substring(0, Math.Min(500, jsonResponse.Length)));
                
                // ❌ THROW EXCEPTION thay vì return NeedsTools=false
                throw new InvalidOperationException($"Failed to parse JSON response: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ ORCHESTRATOR: Unexpected error parsing execution plan");
                throw new InvalidOperationException($"Failed to parse execution plan: {ex.Message}");
            }
        }

        /// <summary>
        /// Validate execution plan: tool whitelist, path trong workspace, giới hạn số bước
        /// </summary>
        private ExecutionPlan ValidatePlan(ExecutionPlan plan)
        {
            try
            {
                // Giới hạn số bước
                if (plan.Steps.Count > MAX_STEPS_PER_PLAN)
                {
                    _logger.Warning("⚠️ ORCHESTRATOR: Plan has {Count} steps, exceeding limit {Limit}. Truncating.",
                        plan.Steps.Count, MAX_STEPS_PER_PLAN);
                    plan.Steps = plan.Steps.Take(MAX_STEPS_PER_PLAN).ToList();
                }

                // Validate từng step
                var validSteps = new List<ToolStep>();
                foreach (var step in plan.Steps)
                {
                    // Check tool whitelist
                    if (!ALLOWED_TOOLS.Contains(step.Tool))
                    {
                        _logger.Warning("⚠️ ORCHESTRATOR: Tool '{Tool}' not in whitelist, skipping step", step.Tool);
                        continue;
                    }

                    // Check path trong workspace (nếu có argument "path")
                    if (step.Arguments != null && step.Arguments.ContainsKey("path"))
                    {
                        var pathObj = step.Arguments["path"];
                        var pathStr = pathObj?.ToString() ?? "";

                        if (!string.IsNullOrEmpty(pathStr))
                        {
                            // Normalize path
                            var normalizedPath = System.IO.Path.GetFullPath(pathStr);
                            var workspacePath = System.IO.Path.GetFullPath(_workspaceService.GetCurrentWorkspace() ?? "");

                            if (!string.IsNullOrEmpty(workspacePath) &&
                                !normalizedPath.StartsWith(workspacePath, StringComparison.OrdinalIgnoreCase))
                            {
                                _logger.Warning("⚠️ ORCHESTRATOR: Path '{Path}' outside workspace '{Workspace}', skipping step",
                                    normalizedPath, workspacePath);
                                continue;
                            }
                        }
                    }

                    validSteps.Add(step);
                }

                plan.Steps = validSteps;
                _logger.Information("✅ ORCHESTRATOR: Validated plan - {Valid}/{Total} steps passed",
                    validSteps.Count, plan.Steps.Count);

                return plan;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ ORCHESTRATOR: Error validating plan");
                return plan; // Trả về plan gốc nếu lỗi
            }
        }

        /// <summary>
        /// Execute tool steps
        /// </summary>
        private async Task<string> ExecuteToolStepsAsync(List<ToolStep> steps, CancellationToken cancellationToken)
        {
            var results = new StringBuilder();

            for (int i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                _logger.Information("🔨 ORCHESTRATOR: Executing step {Index}/{Total}: {Tool}",
                    i + 1, steps.Count, step.Tool);

                try
                {
                    // Execute tool via MCP service
                    var result = await _mcpService.ExecuteToolAsync(
                        step.Tool,
                        step.Arguments,
                        cancellationToken);

                    // Extract text content from CallToolResult
                    var resultText = ExtractTextFromCallToolResult(result);

                    // Format ngắn gọn: "Kết quả thực thi MCP Tools: tool_name"
                    if (i > 0) results.Append("\n\n");
                    results.Append($"Kết quả thực thi MCP Tools: {step.Tool}\n");
                    results.Append($"Mục đích: {step.Purpose}\n\n");
                    results.Append("Kết quả:\n\n```\n");
                    results.Append(resultText?.Trim());
                    results.Append("\n```");

                    _logger.Information("✅ ORCHESTRATOR: Step {Index} completed successfully", i + 1);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "❌ ORCHESTRATOR: Error executing step {Index}: {Tool}", i + 1, step.Tool);
                    if (i > 0) results.Append("\n\n");
                    results.Append($"Kết quả thực thi MCP Tools: {step.Tool}\nLỖI: {ex.Message}");
                }
            }

            // QUAN TRỌNG: innerText converts \n to <br> tags
            // Mỗi <br> render với line-height lớn → khoảng cách xa
            // Giải pháp: Thay multiple newlines thành SINGLE newline
            var output = results.ToString().Replace("\r\n", "\n");

            // Thay 2+ newlines liên tiếp thành 1 newline DUY NHẤT
            // Ví dụ: "\n\n\n" → "\n", "\n\n" → "\n"
            output = System.Text.RegularExpressions.Regex.Replace(output, @"\n{2,}", "\n");

            return output;
        }

        /// <summary>
        /// Get final response từ AI với tool results
        /// </summary>
        private async Task<string> GetFinalResponseAsync(
            string userMessage,
            string toolResults,
            CancellationToken cancellationToken)
        {
            try
            {
                _logger.Information("💬 ORCHESTRATOR: Getting final response from AI");

                string finalPrompt;
                if (!string.IsNullOrEmpty(toolResults))
                {
                    finalPrompt = $@"{toolResults}

⚠️ BẮT BUỘC: Trả về JSON theo format sau (KHÔNG được trả text thuần):
- Nếu cần thêm tools: {{""needsTools"": true, ""reasoning"": ""..."", ""steps"": [...]}}
- Nếu hoàn thành: {{""success"": true, ""message"": ""...""}}

🚫 NGHIÊM CẤM:
- KHÔNG giải thích bên ngoài JSON
- KHÔNG trả về nội dung đã xử lý trực tiếp (dịch, tóm tắt...)
- KHÔNG viết ""Dưới đây là..."", ""Bây giờ tôi..."", ""Nội dung file..."", v.v.
- KHÔNG hiển thị kết quả xử lý trên màn hình

✅ CHỈ trả về JSON thuần túy, không có gì khác!
✅ Kết quả xử lý phải đưa vào trường ""content"" của tool write_file, không hiển thị ra ngoài!";
                }
                else
                {
                    finalPrompt = userMessage;
                }

                // Send final prompt
                var sendSuccess = await _geminiService.SendPromptAsync(finalPrompt);
                if (!sendSuccess)
                {
                    throw new InvalidOperationException("Failed to send final prompt to Gemini");
                }

                // Get final response - QUAN TRỌNG: Pass CancellationToken để có thể cancel
                var response = await _geminiService.GetResponseAsync(cancellationToken);
                _logger.Information("✅ ORCHESTRATOR: Final response received ({Length} chars)", response.Length);

                // Validate response - nếu rỗng nhưng đã có tool results, tạo response mặc định
                if (string.IsNullOrWhiteSpace(response) || response.Length < 10)
                {
                    if (!string.IsNullOrEmpty(toolResults))
                    {
                        // Đã có tool execution thành công, tạo response thành công
                        _logger.Warning("⚠️ ORCHESTRATOR: AI response is empty/invalid but tools executed successfully. Creating default success response.");

                        // Tạo response ngắn gọn (không hiển thị chi tiết tool results)
                        response = $"✅ Hoàn thành";
                        _logger.Information("✅ ORCHESTRATOR: Created default success response ({Length} chars)", response.Length);
                    }
                    else
                    {
                        // Không có tool execution, response rỗng là lỗi thực sự
                        _logger.Error("❌ ORCHESTRATOR: AI response is empty/invalid and no tools were executed");
                        throw new InvalidOperationException($"AI returned invalid response (length: {response?.Length ?? 0})");
                    }
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ ORCHESTRATOR: Error getting final response");
                return $"Error getting final response: {ex.Message}";
            }
        }

        /// <summary>
        /// Extract text content from CallToolResult
        /// </summary>
        private string ExtractTextFromCallToolResult(ModelContextProtocol.Protocol.CallToolResult result)
        {
            try
            {
                if (result?.Content == null || result.Content.Count == 0)
                {
                    _logger.Warning("⚠️ ORCHESTRATOR: CallToolResult has no content");
                    return "(No content returned)";
                }

                var textBuilder = new StringBuilder();
                foreach (var contentBlock in result.Content)
                {
                    // Use reflection to get Text property (API is not stable)
                    if (contentBlock.Type == "text")
                    {
                        var textProp = contentBlock.GetType().GetProperty("Text");
                        if (textProp != null)
                        {
                            var text = textProp.GetValue(contentBlock)?.ToString();
                            if (!string.IsNullOrEmpty(text))
                            {
                                textBuilder.AppendLine(text);
                            }
                        }
                        else
                        {
                            _logger.Warning("⚠️ ORCHESTRATOR: ContentBlock has no Text property");
                            textBuilder.AppendLine("(No text property)");
                        }
                    }
                    else
                    {
                        _logger.Warning("⚠️ ORCHESTRATOR: Unknown content type: {Type}", contentBlock.Type);
                        textBuilder.AppendLine($"(Content type: {contentBlock.Type})");
                    }
                }

                var extractedText = textBuilder.ToString().Trim();
                _logger.Information("✅ ORCHESTRATOR: Extracted {Length} chars from CallToolResult", extractedText.Length);
                return extractedText;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ ORCHESTRATOR: Error extracting text from CallToolResult");
                return $"(Error extracting result: {ex.Message})";
            }
        }

        #region Helper Classes

        private class ToolInfo
        {
            public string Name { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public object? InputSchema { get; set; }
        }

        private class ExecutionPlan
        {
            public bool NeedsTools { get; set; }
            public string Reasoning { get; set; } = string.Empty;
            public List<ToolStep> Steps { get; set; } = new();
        }

        private class ToolStep
        {
            public string Tool { get; set; } = string.Empty;
            public Dictionary<string, object> Arguments { get; set; } = new();
            public string Purpose { get; set; } = string.Empty;
        }

        #endregion
    }
}

