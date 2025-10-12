using System.Threading.Tasks;
using System.Collections.Generic;
using cutV.Models.MCP;

namespace cutV.Services.Interfaces
{
    /// <summary>
    /// Interface for MCP (Model Context Protocol) service
    /// </summary>
    public interface IMcpService
    {
        /// <summary>
        /// Initialize MCP service
        /// </summary>
        Task InitializeAsync();

        /// <summary>
        /// Connect to MCP server
        /// </summary>
        Task<bool> ConnectToServerAsync(McpServer server);

        /// <summary>
        /// Disconnect from MCP server
        /// </summary>
        Task DisconnectAsync();

        /// <summary>
        /// Get available tools from MCP server
        /// </summary>
        Task<List<McpTool>> GetAvailableToolsAsync();

        /// <summary>
        /// Execute MCP tool
        /// </summary>
        Task<object> ExecuteToolAsync(string toolName, Dictionary<string, object> parameters);

        /// <summary>
        /// Send message to MCP server
        /// </summary>
        Task<string> SendMessageAsync(string message);

        /// <summary>
        /// Get current connection status
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// Get current MCP server info
        /// </summary>
        McpServer? CurrentServer { get; }
    }
}
