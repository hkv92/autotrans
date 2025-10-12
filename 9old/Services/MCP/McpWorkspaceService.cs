using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using cutV.Services.Interfaces;
using cutV.Utils;

namespace cutV.Services.MCP
{
    /// <summary>
    /// Service for managing MCP workspace
    /// </summary>
    public class McpWorkspaceService : IMcpWorkspaceService
    {
        private readonly ILogger<McpWorkspaceService> _logger;
        private string _currentWorkspace = string.Empty;
        private readonly List<string> _excludePatterns = new()
        {
            "*.exe", "*.dll", "*.bin", "*.obj", "*.pdb",
            "node_modules", ".git", "bin", "obj", ".vs", 
            "packages", "*.log", "*.tmp"
        };

        public McpWorkspaceService(ILogger<McpWorkspaceService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Set current working directory
        /// </summary>
        public async Task<bool> SetWorkspaceAsync(string directory)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(directory))
                {
                    _logger.LogWarning("Attempted to set empty workspace directory");
                    return false;
                }

                if (!await ValidateWorkspaceAsync(directory))
                {
                    _logger.LogWarning("Invalid workspace directory: {Directory}", directory);
                    return false;
                }

                _currentWorkspace = Path.GetFullPath(directory);
                _logger.LogInformation("Workspace set to: {Workspace}", _currentWorkspace);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting workspace: {Directory}", directory);
                return false;
            }
        }

        /// <summary>
        /// Get current working directory
        /// </summary>
        public string GetCurrentWorkspace()
        {
            return _currentWorkspace;
        }

        /// <summary>
        /// Get files in current workspace
        /// </summary>
        public async Task<List<string>> GetWorkspaceFilesAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(_currentWorkspace))
                {
                    return new List<string>();
                }

                var files = new List<string>();
                await Task.Run(() =>
                {
                    try
                    {
                        var allFiles = Directory.GetFiles(_currentWorkspace, "*", SearchOption.AllDirectories);
                        files = allFiles.Where(file => !ShouldExcludeFile(file)).ToList();
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        _logger.LogWarning(ex, "Access denied while scanning workspace");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error scanning workspace files");
                    }
                });

                _logger.LogDebug("Found {Count} files in workspace", files.Count);
                return files;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting workspace files");
                return new List<string>();
            }
        }

        /// <summary>
        /// Get workspace context for AI
        /// </summary>
        public async Task<string> GetWorkspaceContextAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(_currentWorkspace))
                {
                    return "No workspace selected";
                }

                var stats = await GetWorkspaceStatsAsync();
                var files = await GetWorkspaceFilesAsync();
                
                var context = $@"Current Workspace: {_currentWorkspace}
Files: {stats.FileCount}
Directories: {stats.DirectoryCount}
Total Size: {FormatFileSize(stats.TotalSize)}
File Types: {string.Join(", ", stats.FileTypes.Take(10))}

Recent Files:
{string.Join("\n", files.Take(20).Select(f => Path.GetRelativePath(_currentWorkspace, f)))}";

                return context;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting workspace context");
                return $"Error getting workspace context: {ex.Message}";
            }
        }

        /// <summary>
        /// Validate workspace directory
        /// </summary>
        public async Task<bool> ValidateWorkspaceAsync(string directory)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(directory))
                    return false;

                return await Task.Run(() =>
                {
                    try
                    {
                        var fullPath = Path.GetFullPath(directory);
                        return Directory.Exists(fullPath) && 
                               HasReadAccess(fullPath);
                    }
                    catch
                    {
                        return false;
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating workspace: {Directory}", directory);
                return false;
            }
        }

        /// <summary>
        /// Get workspace statistics
        /// </summary>
        public async Task<WorkspaceStats> GetWorkspaceStatsAsync()
        {
            var stats = new WorkspaceStats();

            try
            {
                if (string.IsNullOrEmpty(_currentWorkspace))
                    return stats;

                await Task.Run(() =>
                {
                    try
                    {
                        var directories = Directory.GetDirectories(_currentWorkspace, "*", SearchOption.AllDirectories);
                        var files = Directory.GetFiles(_currentWorkspace, "*", SearchOption.AllDirectories)
                                           .Where(f => !ShouldExcludeFile(f))
                                           .ToList();

                        stats.DirectoryCount = directories.Length;
                        stats.FileCount = files.Count;
                        stats.TotalSize = files.Sum(f => new FileInfo(f).Length);
                        stats.FileTypes = files.Select(f => Path.GetExtension(f).ToLower())
                                              .Where(ext => !string.IsNullOrEmpty(ext))
                                              .GroupBy(ext => ext)
                                              .OrderByDescending(g => g.Count())
                                              .Select(g => $"{g.Key} ({g.Count()})")
                                              .ToList();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error calculating workspace stats");
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting workspace stats");
            }

            return stats;
        }

        private bool ShouldExcludeFile(string filePath)
        {
            var fileName = Path.GetFileName(filePath);
            var relativePath = Path.GetRelativePath(_currentWorkspace, filePath);

            return _excludePatterns.Any(pattern =>
            {
                if (pattern.Contains("*"))
                {
                    return fileName.EndsWith(pattern.Replace("*", ""));
                }
                return relativePath.Contains(pattern);
            });
        }

        private bool HasReadAccess(string directory)
        {
            try
            {
                Directory.GetFiles(directory, "*", SearchOption.TopDirectoryOnly);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private string FormatFileSize(long bytes)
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
    }
}
