using System.Threading.Tasks;
using System.Collections.Generic;

namespace cutV.Services.Interfaces
{
    /// <summary>
    /// Interface for MCP workspace management
    /// </summary>
    public interface IMcpWorkspaceService
    {
        /// <summary>
        /// Set current working directory
        /// </summary>
        Task<bool> SetWorkspaceAsync(string directory);

        /// <summary>
        /// Get current working directory
        /// </summary>
        string GetCurrentWorkspace();

        /// <summary>
        /// Get files in current workspace
        /// </summary>
        Task<List<string>> GetWorkspaceFilesAsync();

        /// <summary>
        /// Get workspace context for AI
        /// </summary>
        Task<string> GetWorkspaceContextAsync();

        /// <summary>
        /// Validate workspace directory
        /// </summary>
        Task<bool> ValidateWorkspaceAsync(string directory);

        /// <summary>
        /// Get workspace statistics
        /// </summary>
        Task<WorkspaceStats> GetWorkspaceStatsAsync();
    }

    /// <summary>
    /// Workspace statistics
    /// </summary>
    public class WorkspaceStats
    {
        public int FileCount { get; set; }
        public int DirectoryCount { get; set; }
        public long TotalSize { get; set; }
        public List<string> FileTypes { get; set; } = new();
    }
}
