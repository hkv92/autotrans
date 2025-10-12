using System;
using System.Collections.Generic;

namespace cutV.Models.MCP
{
    /// <summary>
    /// Represents an MCP server configuration
    /// </summary>
    public class McpServer
    {
        /// <summary>
        /// Server name/identifier
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Server description
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Command to start the server
        /// </summary>
        public string Command { get; set; } = string.Empty;

        /// <summary>
        /// Command arguments
        /// </summary>
        public List<string> Arguments { get; set; } = new();

        /// <summary>
        /// Working directory for the server
        /// </summary>
        public string WorkingDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Environment variables
        /// </summary>
        public Dictionary<string, string> Environment { get; set; } = new();

        /// <summary>
        /// Server capabilities
        /// </summary>
        public List<string> Capabilities { get; set; } = new();

        /// <summary>
        /// Connection timeout in seconds
        /// </summary>
        public int TimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// Whether the server is enabled
        /// </summary>
        public bool IsEnabled { get; set; } = true;

        /// <summary>
        /// Server status
        /// </summary>
        public McpServerStatus Status { get; set; } = McpServerStatus.Disconnected;

        /// <summary>
        /// Last connection attempt
        /// </summary>
        public DateTime? LastConnectionAttempt { get; set; }

        /// <summary>
        /// Last successful connection
        /// </summary>
        public DateTime? LastSuccessfulConnection { get; set; }

        /// <summary>
        /// Connection error message
        /// </summary>
        public string? LastError { get; set; }
    }

    /// <summary>
    /// MCP server status
    /// </summary>
    public enum McpServerStatus
    {
        Disconnected,
        Connecting,
        Connected,
        Error,
        Timeout
    }
}
