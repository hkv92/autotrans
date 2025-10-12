using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using cutV.Models.MCP;
using cutV.Services.Interfaces;

namespace cutV.Services.MCP
{
    /// <summary>
    /// Core MCP service for communication with MCP servers
    /// </summary>
    public class McpService : IMcpService, IDisposable
    {
        private readonly ILogger<McpService> _logger;
        private readonly IMcpWorkspaceService _workspaceService;
        private Process? _serverProcess;
        private McpServer? _currentServer;
        private readonly List<McpTool> _availableTools = new();
        private bool _isConnected = false;
        private readonly CancellationTokenSource _cancellationTokenSource = new();

        public bool IsConnected => _isConnected;
        public McpServer? CurrentServer => _currentServer;

        public McpService(ILogger<McpService> logger, IMcpWorkspaceService workspaceService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _workspaceService = workspaceService ?? throw new ArgumentNullException(nameof(workspaceService));
        }

        /// <summary>
        /// Initialize MCP service
        /// </summary>
        public async Task InitializeAsync()
        {
            try
            {
                _logger.LogInformation("Initializing MCP Service");
                
                // Initialize default filesystem server
                var defaultServer = new McpServer
                {
                    Name = "filesystem",
                    Description = "File system operations",
                    Command = "node",
                    Arguments = new List<string> { "-e", GetFileSystemServerScript() },
                    WorkingDirectory = _workspaceService.GetCurrentWorkspace(),
                    IsEnabled = true,
                    Capabilities = new List<string> { "tools", "resources" }
                };

                await ConnectToServerAsync(defaultServer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing MCP service");
            }
        }

        /// <summary>
        /// Connect to MCP server
        /// </summary>
        public async Task<bool> ConnectToServerAsync(McpServer server)
        {
            try
            {
                if (server == null)
                {
                    _logger.LogWarning("Cannot connect to null server");
                    return false;
                }

                _logger.LogInformation("Connecting to MCP server: {ServerName}", server.Name);
                server.Status = McpServerStatus.Connecting;
                server.LastConnectionAttempt = DateTime.UtcNow;

                // Disconnect existing connection
                await DisconnectAsync();

                // Start server process (simulated for now)
                _currentServer = server;
                _isConnected = await SimulateServerConnection(server);

                if (_isConnected)
                {
                    server.Status = McpServerStatus.Connected;
                    server.LastSuccessfulConnection = DateTime.UtcNow;
                    server.LastError = null;
                    
                    // Load available tools
                    await LoadAvailableToolsAsync();
                    
                    _logger.LogInformation("Successfully connected to MCP server: {ServerName}", server.Name);
                }
                else
                {
                    server.Status = McpServerStatus.Error;
                    server.LastError = "Failed to establish connection";
                    _logger.LogWarning("Failed to connect to MCP server: {ServerName}", server.Name);
                }

                return _isConnected;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error connecting to MCP server: {ServerName}", server?.Name);
                if (server != null)
                {
                    server.Status = McpServerStatus.Error;
                    server.LastError = ex.Message;
                }
                return false;
            }
        }

        /// <summary>
        /// Disconnect from MCP server
        /// </summary>
        public async Task DisconnectAsync()
        {
            try
            {
                if (_serverProcess != null && !_serverProcess.HasExited)
                {
                    _serverProcess.Kill();
                    await _serverProcess.WaitForExitAsync();
                    _serverProcess.Dispose();
                    _serverProcess = null;
                }

                _isConnected = false;
                if (_currentServer != null)
                {
                    _currentServer.Status = McpServerStatus.Disconnected;
                }
                _availableTools.Clear();

                _logger.LogInformation("Disconnected from MCP server");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disconnecting from MCP server");
            }
        }

        /// <summary>
        /// Get available tools from MCP server
        /// </summary>
        public async Task<List<McpTool>> GetAvailableToolsAsync()
        {
            try
            {
                if (!_isConnected)
                {
                    _logger.LogWarning("Not connected to MCP server");
                    return new List<McpTool>();
                }

                return await Task.FromResult(new List<McpTool>(_availableTools));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting available tools");
                return new List<McpTool>();
            }
        }

        /// <summary>
        /// Execute MCP tool
        /// </summary>
        public async Task<object> ExecuteToolAsync(string toolName, Dictionary<string, object> parameters)
        {
            try
            {
                if (!_isConnected)
                {
                    throw new InvalidOperationException("Not connected to MCP server");
                }

                var tool = _availableTools.Find(t => t.Name == toolName);
                if (tool == null)
                {
                    throw new ArgumentException($"Tool not found: {toolName}");
                }

                _logger.LogInformation("Executing MCP tool: {ToolName}", toolName);

                // Simulate tool execution based on tool type
                var result = await SimulateToolExecution(tool, parameters);
                
                tool.LastExecuted = DateTime.UtcNow;
                tool.ExecutionCount++;

                _logger.LogInformation("Tool execution completed: {ToolName}", toolName);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing tool: {ToolName}", toolName);
                throw;
            }
        }

        /// <summary>
        /// Send message to MCP server
        /// </summary>
        public async Task<string> SendMessageAsync(string message)
        {
            try
            {
                if (!_isConnected)
                {
                    return "MCP server not connected";
                }

                _logger.LogDebug("Sending message to MCP server: {Message}", message);
                
                // Simulate message processing
                await Task.Delay(100);
                
                var response = $"MCP Server Response: Processed message '{message}' successfully";
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message to MCP server");
                return $"Error: {ex.Message}";
            }
        }

        private async Task<bool> SimulateServerConnection(McpServer server)
        {
            // Simulate connection delay
            await Task.Delay(1000);
            
            // Check if workspace is valid
            var workspace = _workspaceService.GetCurrentWorkspace();
            if (string.IsNullOrEmpty(workspace))
            {
                _logger.LogWarning("No workspace set for MCP server");
                return false;
            }

            return true;
        }

        private async Task LoadAvailableToolsAsync()
        {
            try
            {
                _availableTools.Clear();
                
                // Add default filesystem tools
                _availableTools.AddRange(new[]
                {
                    new McpTool
                    {
                        Name = "read_file",
                        Description = "Read contents of a file",
                        Category = "FileSystem",
                        Parameters = new Dictionary<string, McpParameter>
                        {
                            ["path"] = new McpParameter { Name = "path", Type = "string", Required = true, Description = "File path to read" }
                        }
                    },
                    new McpTool
                    {
                        Name = "write_file",
                        Description = "Write contents to a file",
                        Category = "FileSystem",
                        Parameters = new Dictionary<string, McpParameter>
                        {
                            ["path"] = new McpParameter { Name = "path", Type = "string", Required = true, Description = "File path to write" },
                            ["content"] = new McpParameter { Name = "content", Type = "string", Required = true, Description = "Content to write" }
                        }
                    },
                    new McpTool
                    {
                        Name = "list_files",
                        Description = "List files in directory",
                        Category = "FileSystem",
                        Parameters = new Dictionary<string, McpParameter>
                        {
                            ["path"] = new McpParameter { Name = "path", Type = "string", Required = false, Description = "Directory path (default: current workspace)" }
                        }
                    },
                    new McpTool
                    {
                        Name = "create_directory",
                        Description = "Create a new directory",
                        Category = "FileSystem",
                        Parameters = new Dictionary<string, McpParameter>
                        {
                            ["path"] = new McpParameter { Name = "path", Type = "string", Required = true, Description = "Directory path to create" }
                        }
                    }
                });

                _logger.LogInformation("Loaded {Count} MCP tools", _availableTools.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading available tools");
            }
        }

        private async Task<object> SimulateToolExecution(McpTool tool, Dictionary<string, object> parameters)
        {
            var workspace = _workspaceService.GetCurrentWorkspace();
            
            switch (tool.Name)
            {
                case "read_file":
                    if (parameters.TryGetValue("path", out var pathObj))
                    {
                        var filePath = Path.Combine(workspace, pathObj.ToString() ?? "");
                        if (File.Exists(filePath))
                        {
                            return await File.ReadAllTextAsync(filePath);
                        }
                        return $"File not found: {filePath}";
                    }
                    break;

                case "write_file":
                    if (parameters.TryGetValue("path", out var writePathObj) && 
                        parameters.TryGetValue("content", out var contentObj))
                    {
                        var filePath = Path.Combine(workspace, writePathObj.ToString() ?? "");
                        await File.WriteAllTextAsync(filePath, contentObj.ToString() ?? "");
                        return $"File written successfully: {filePath}";
                    }
                    break;

                case "list_files":
                    var dirPath = workspace;
                    if (parameters.TryGetValue("path", out var dirPathObj))
                    {
                        var pathStr = dirPathObj.ToString() ?? "";
                        dirPath = Path.IsPathRooted(pathStr) ? pathStr : Path.Combine(workspace, pathStr);
                    }
                    if (Directory.Exists(dirPath))
                    {
                        var files = Directory.GetFiles(dirPath);
                        var names = files.Select(Path.GetFileName).ToArray();
                        _logger.LogInformation("🔧 MCP list_files: Found {Count} files in {Path}", names.Length, dirPath);
                        return string.Join("\n", names);
                    }
                    _logger.LogWarning("🔧 MCP list_files: Directory not found: {Path}", dirPath);
                    break;

                case "create_directory":
                    if (parameters.TryGetValue("path", out var createPathObj))
                    {
                        var createDirPath = Path.Combine(workspace, createPathObj.ToString() ?? "");
                        Directory.CreateDirectory(createDirPath);
                        return $"Directory created: {createDirPath}";
                    }
                    break;
            }

            return $"Tool {tool.Name} executed with parameters: {JsonSerializer.Serialize(parameters)}";
        }

        private string GetFileSystemServerScript()
        {
            return @"
                console.log('MCP FileSystem Server Started');
                process.stdin.on('data', (data) => {
                    const message = JSON.parse(data.toString());
                    console.log(JSON.stringify({result: 'processed', message}));
                });
            ";
        }

        public void Dispose()
        {
            _cancellationTokenSource?.Cancel();
            DisconnectAsync().Wait(5000);
            _cancellationTokenSource?.Dispose();
            _serverProcess?.Dispose();
        }
    }
}
