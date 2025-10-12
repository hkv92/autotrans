using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace cutV.Services;

/// <summary>
/// Service quản lý MCP clients sử dụng Official MCP SDK
/// </summary>
public class OfficialMcpService : IDisposable
{
    private readonly ILogger<OfficialMcpService> _logger;
    private readonly Dictionary<string, McpClient> _clients = new();
    private readonly Dictionary<string, Process> _serverProcesses = new();
    private bool _isInitialized = false;
    private string _currentWorkspace = string.Empty; // Track current workspace

    public OfficialMcpService(ILogger<OfficialMcpService> logger)
    {
        _logger = logger;
    }


    /// <summary>
    /// Khởi tạo MCP clients với multi-drive access (workspace parameter giữ lại để backward compatible, nhưng sẽ quét tất cả drives)
    /// </summary>
    public async Task InitializeAsync(string workspace, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("🔧 OFFICIAL MCP INIT: Called with workspace: '{Workspace}' | IsInitialized: {IsInit}",
            workspace, _isInitialized);

        // Nếu đã initialized, skip (không cần reinit vì multi-drive luôn giống nhau)
        if (_isInitialized)
        {
            _logger.LogInformation("✅ OFFICIAL MCP INIT: Already initialized with multi-drive access, skipping");
            return;
        }

        _logger.LogInformation("🚀 OFFICIAL MCP INIT: Starting initialization with multi-drive access...");

        try
        {
            // Quét tất cả ổ cứng
            var drives = DriveInfo.GetDrives()
                .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
                .Select(d => d.RootDirectory.FullName)
                .ToList();

            _logger.LogInformation("📁 OFFICIAL MCP INIT: Found {Count} drive(s): {Drives}", 
                drives.Count, string.Join(", ", drives));

            // Thêm Filesystem server với tất cả drives
            await AddFilesystemServerAsync(drives, cancellationToken);

            _currentWorkspace = string.Join(";", drives); // Lưu danh sách drives
            _isInitialized = true;
            _logger.LogInformation("✅ OFFICIAL MCP INIT: Initialization successful with multi-drive access ({Count} drive(s))", drives.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 OFFICIAL MCP INIT ERROR: Failed to initialize");
            throw;
        }
    }



    /// <summary>
    /// Dispose all MCP clients
    /// </summary>
    private async Task DisposeClientsAsync()
    {
        _logger.LogInformation("🧹 DISPOSE CLIENTS: Disposing {Count} client(s)", _clients.Count);

        foreach (var kvp in _clients)
        {
            try
            {
                _logger.LogInformation("🧹 DISPOSE CLIENTS: Disposing client '{Name}'", kvp.Key);
                // McpClient implements IDisposable, cast to dispose
                (kvp.Value as IDisposable)?.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 DISPOSE CLIENTS ERROR: Failed to dispose client '{Name}'", kvp.Key);
            }
        }

        _clients.Clear();
        _logger.LogInformation("✅ DISPOSE CLIENTS: All clients disposed");

        await Task.CompletedTask;
    }

    /// <summary>
    /// Thêm Filesystem MCP server với multi-drive access
    /// </summary>
    private async Task AddFilesystemServerAsync(List<string> drives, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("📁 ADD FILESYSTEM SERVER: Creating transport with {Count} drive(s): {Drives}", 
                drives.Count, string.Join(", ", drives));

            // Tạo arguments: ["-y", "@modelcontextprotocol/server-filesystem", "C:\", "D:\", "E:\"]
            var args = new List<string> { "-y", "@modelcontextprotocol/server-filesystem" };
            args.AddRange(drives);

            _logger.LogInformation("📁 ADD FILESYSTEM SERVER: Command: npx {Args}", string.Join(" ", args));

            // Tạo StdioClientTransport cho filesystem server
            var transport = new StdioClientTransport(new StdioClientTransportOptions
            {
                Name = "filesystem",
                Command = "npx",
                Arguments = args.ToArray()
            });

            _logger.LogInformation("🔌 ADD FILESYSTEM SERVER: Creating MCP client...");
            // Tạo MCP client
            var client = await McpClient.CreateAsync(transport);

            _clients["filesystem"] = client;
            _logger.LogInformation("✅ ADD FILESYSTEM SERVER: Filesystem server added successfully with {Count} drive(s)", drives.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 ADD FILESYSTEM SERVER ERROR: Failed to add Filesystem server");
            // Không throw - cho phép app chạy mà không có MCP
        }
    }

    /// <summary>
    /// Lấy tất cả tools từ tất cả MCP servers
    /// </summary>
    public async Task<List<Tool>> GetAllToolsAsync(CancellationToken cancellationToken = default)
    {
        if (!_isInitialized)
        {
            _logger.LogWarning("OfficialMcpService chưa được khởi tạo");
            return new List<Tool>();
        }

        var allTools = new List<Tool>();

        foreach (var (serverName, client) in _clients)
        {
            try
            {
                _logger.LogDebug("Đang lấy tools từ server: {ServerName}", serverName);
                var tools = await client.ListToolsAsync();

                // Prefix tool names với server name để tránh conflict
                foreach (var tool in tools)
                {
                    var prefixedTool = new Tool
                    {
                        Name = $"{serverName}_{tool.Name}",
                        Description = tool.Description
                        // InputSchema không có trong McpClientTool - skip
                    };
                    allTools.Add(prefixedTool);
                }

                _logger.LogInformation("Đã lấy {Count} tool(s) từ {ServerName}", tools.Count, serverName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy tools từ server: {ServerName}", serverName);
            }
        }

        return allTools;
    }

    /// <summary>
    /// Execute một tool
    /// </summary>
    public async Task<CallToolResult> ExecuteToolAsync(
        string toolName,
        Dictionary<string, object?> arguments,
        CancellationToken cancellationToken = default)
    {
        if (!_isInitialized)
        {
            throw new InvalidOperationException("OfficialMcpService chưa được khởi tạo");
        }

        _logger.LogInformation("🔧 EXECUTE TOOL: Called with toolName: '{ToolName}'", toolName);
        _logger.LogInformation("🔧 EXECUTE TOOL: Arguments: {Args}", System.Text.Json.JsonSerializer.Serialize(arguments));

        // Parse server name từ tool name (e.g., "filesystem_read_file")
        var parts = toolName.Split('_', 2);
        if (parts.Length != 2)
        {
            throw new ArgumentException($"Invalid tool name format: {toolName}. Expected format: 'servername_toolname'");
        }

        var serverName = parts[0];
        var actualToolName = parts[1];

        _logger.LogInformation("🔧 EXECUTE TOOL: Parsed - ServerName: '{Server}', ActualToolName: '{Tool}'", serverName, actualToolName);

        if (!_clients.TryGetValue(serverName, out var client))
        {
            _logger.LogError("❌ EXECUTE TOOL: Server '{Server}' not found in _clients. Available servers: {Servers}",
                serverName, string.Join(", ", _clients.Keys));
            throw new InvalidOperationException($"Server không tồn tại: {serverName}");
        }

        try
        {
            _logger.LogInformation("🚀 EXECUTE TOOL: Calling client.CallToolAsync('{Tool}', args)", actualToolName);
            var result = await client.CallToolAsync(actualToolName, arguments);
            _logger.LogInformation("✅ EXECUTE TOOL: Tool '{ToolName}' executed successfully", toolName);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 EXECUTE TOOL ERROR: Failed to execute tool: '{ToolName}'", toolName);
            throw;
        }
    }

    /// <summary>
    /// Lấy danh sách resources từ tất cả servers
    /// </summary>
    public async Task<List<Resource>> GetAllResourcesAsync(CancellationToken cancellationToken = default)
    {
        if (!_isInitialized)
        {
            _logger.LogWarning("OfficialMcpService chưa được khởi tạo");
            return new List<Resource>();
        }

        var allResources = new List<Resource>();

        foreach (var (serverName, client) in _clients)
        {
            try
            {
                _logger.LogDebug("Đang lấy resources từ server: {ServerName}", serverName);
                var resources = await client.ListResourcesAsync();

                // Convert McpClientResource to Resource
                foreach (var res in resources)
                {
                    allResources.Add(new Resource
                    {
                        Uri = res.Uri,
                        Name = res.Name,
                        Description = res.Description,
                        MimeType = res.MimeType
                    });
                }

                _logger.LogInformation("Đã lấy {Count} resource(s) từ {ServerName}", resources.Count, serverName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy resources từ server: {ServerName}", serverName);
            }
        }

        return allResources;
    }

    /// <summary>
    /// Đọc nội dung của một resource
    /// </summary>
    public async Task<ReadResourceResult> ReadResourceAsync(
        string uri,
        CancellationToken cancellationToken = default)
    {
        if (!_isInitialized)
        {
            throw new InvalidOperationException("OfficialMcpService chưa được khởi tạo");
        }

        _logger.LogInformation("Đang đọc resource: {Uri}", uri);

        // Thử tất cả clients cho đến khi tìm thấy resource
        foreach (var (serverName, client) in _clients)
        {
            try
            {
                var result = await client.ReadResourceAsync(uri);
                _logger.LogInformation("Đã đọc resource {Uri} từ {ServerName}", uri, serverName);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Server {ServerName} không có resource {Uri}", serverName, uri);
            }
        }

        throw new InvalidOperationException($"Resource không tồn tại: {uri}");
    }

    /// <summary>
    /// Lấy danh sách prompts từ tất cả servers
    /// </summary>
    public async Task<List<Prompt>> GetAllPromptsAsync(CancellationToken cancellationToken = default)
    {
        if (!_isInitialized)
        {
            _logger.LogWarning("OfficialMcpService chưa được khởi tạo");
            return new List<Prompt>();
        }

        var allPrompts = new List<Prompt>();

        foreach (var (serverName, client) in _clients)
        {
            try
            {
                _logger.LogDebug("Đang lấy prompts từ server: {ServerName}", serverName);
                var prompts = await client.ListPromptsAsync();

                // Convert McpClientPrompt to Prompt
                foreach (var p in prompts)
                {
                    allPrompts.Add(new Prompt
                    {
                        Name = p.Name,
                        Description = p.Description
                        // Arguments không có trong McpClientPrompt - skip
                    });
                }

                _logger.LogInformation("Đã lấy {Count} prompt(s) từ {ServerName}", prompts.Count, serverName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy prompts từ server: {ServerName}", serverName);
            }
        }

        return allPrompts;
    }

    /// <summary>
    /// Kiểm tra xem service đã được khởi tạo chưa
    /// </summary>
    public bool IsInitialized => _isInitialized;

    /// <summary>
    /// Lấy số lượng servers đang kết nối
    /// </summary>
    public int ServerCount => _clients.Count;

    public void Dispose()
    {
        _logger.LogInformation("🧹 DISPOSE: Disposing OfficialMcpService");

        foreach (var (serverName, client) in _clients)
        {
            try
            {
                (client as IDisposable)?.Dispose();
                _logger.LogDebug("🧹 DISPOSE: Disposed client: {ServerName}", serverName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 DISPOSE ERROR: Failed to dispose client: {ServerName}", serverName);
            }
        }

        _clients.Clear();
        _isInitialized = false;
        _currentWorkspace = string.Empty;
        _logger.LogInformation("✅ DISPOSE: OfficialMcpService disposed successfully");
    }
}

