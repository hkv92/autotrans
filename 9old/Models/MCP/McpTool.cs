using System;
using System.Collections.Generic;

namespace cutV.Models.MCP
{
    /// <summary>
    /// Represents an MCP tool
    /// </summary>
    public class McpTool
    {
        /// <summary>
        /// Tool name/identifier
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Tool description
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Tool parameters schema
        /// </summary>
        public Dictionary<string, McpParameter> Parameters { get; set; } = new();

        /// <summary>
        /// Tool category
        /// </summary>
        public string Category { get; set; } = "General";

        /// <summary>
        /// Whether the tool is safe to execute
        /// </summary>
        public bool IsSafe { get; set; } = true;

        /// <summary>
        /// Required permissions
        /// </summary>
        public List<string> RequiredPermissions { get; set; } = new();

        /// <summary>
        /// Tool version
        /// </summary>
        public string Version { get; set; } = "1.0.0";

        /// <summary>
        /// Last execution time
        /// </summary>
        public DateTime? LastExecuted { get; set; }

        /// <summary>
        /// Execution count
        /// </summary>
        public int ExecutionCount { get; set; } = 0;
    }

    /// <summary>
    /// Represents a tool parameter
    /// </summary>
    public class McpParameter
    {
        /// <summary>
        /// Parameter name
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Parameter type (string, number, boolean, array, object)
        /// </summary>
        public string Type { get; set; } = "string";

        /// <summary>
        /// Parameter description
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Whether the parameter is required
        /// </summary>
        public bool Required { get; set; } = false;

        /// <summary>
        /// Default value
        /// </summary>
        public object? DefaultValue { get; set; }

        /// <summary>
        /// Allowed values (for enum-like parameters)
        /// </summary>
        public List<object>? AllowedValues { get; set; }

        /// <summary>
        /// Minimum value (for numeric parameters)
        /// </summary>
        public double? MinValue { get; set; }

        /// <summary>
        /// Maximum value (for numeric parameters)
        /// </summary>
        public double? MaxValue { get; set; }
    }

    /// <summary>
    /// Tool execution result
    /// </summary>
    public class McpToolResult
    {
        /// <summary>
        /// Whether execution was successful
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Result data
        /// </summary>
        public object? Data { get; set; }

        /// <summary>
        /// Error message if failed
        /// </summary>
        public string? Error { get; set; }

        /// <summary>
        /// Execution time in milliseconds
        /// </summary>
        public long ExecutionTimeMs { get; set; }

        /// <summary>
        /// Additional metadata
        /// </summary>
        public Dictionary<string, object> Metadata { get; set; } = new();
    }
}
