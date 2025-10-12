using System;
using System.Collections.Generic;

namespace cutV.Models.MCP
{
    /// <summary>
    /// MCP configuration settings
    /// </summary>
    public class McpConfiguration
    {
        /// <summary>
        /// Whether MCP is enabled
        /// </summary>
        public bool IsEnabled { get; set; } = false;

        /// <summary>
        /// Current workspace directory
        /// </summary>
        public string WorkspaceDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Configured MCP servers
        /// </summary>
        public List<McpServer> Servers { get; set; } = new();

        /// <summary>
        /// Default server to connect to
        /// </summary>
        public string DefaultServer { get; set; } = string.Empty;

        /// <summary>
        /// Connection timeout in seconds
        /// </summary>
        public int ConnectionTimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// Maximum file size to include in context (MB)
        /// </summary>
        public int MaxFileContextSizeMB { get; set; } = 10;

        /// <summary>
        /// File patterns to exclude from context
        /// </summary>
        public List<string> ExcludePatterns { get; set; } = new()
        {
            "*.exe", "*.dll", "*.bin", "*.obj", "*.pdb",
            "node_modules/*", ".git/*", "bin/*", "obj/*"
        };

        /// <summary>
        /// Safe mode - restrict dangerous operations
        /// </summary>
        public bool SafeMode { get; set; } = true;

        /// <summary>
        /// Debug mode - extra logging
        /// </summary>
        public bool DebugMode { get; set; } = false;

        /// <summary>
        /// Auto-connect on startup
        /// </summary>
        public bool AutoConnect { get; set; } = false;

        /// <summary>
        /// Last used workspace
        /// </summary>
        public string LastWorkspace { get; set; } = string.Empty;

        /// <summary>
        /// Recent workspaces
        /// </summary>
        public List<string> RecentWorkspaces { get; set; } = new();

        /// <summary>
        /// Tool execution settings
        /// </summary>
        public McpToolSettings ToolSettings { get; set; } = new();
    }

    /// <summary>
    /// Tool execution settings
    /// </summary>
    public class McpToolSettings
    {
        /// <summary>
        /// Maximum execution time per tool (seconds)
        /// </summary>
        public int MaxExecutionTimeSeconds { get; set; } = 60;

        /// <summary>
        /// Maximum concurrent tool executions
        /// </summary>
        public int MaxConcurrentExecutions { get; set; } = 3;

        /// <summary>
        /// Allowed tool categories
        /// </summary>
        public List<string> AllowedCategories { get; set; } = new()
        {
            "FileSystem", "Git", "Analysis", "Build"
        };

        /// <summary>
        /// Blocked tools
        /// </summary>
        public List<string> BlockedTools { get; set; } = new();

        /// <summary>
        /// Require confirmation for dangerous operations
        /// </summary>
        public bool RequireConfirmation { get; set; } = true;
    }
}
