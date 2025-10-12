using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Win32;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using cutV.Models.MCP;
using cutV.Models;
using cutV.Services.Interfaces;
using cutV.Services;
using cutV.ViewModels;

namespace cutV.ViewModels
{
    /// <summary>
    /// ViewModel for MCP Settings tab
    /// </summary>
    public partial class McpSettingsViewModel : BaseViewModel
    {
        private readonly ILogger<McpSettingsViewModel> _logger;
        private readonly IMcpService _mcpService;
        private readonly IMcpWorkspaceService _workspaceService;
        private readonly SettingsService _settingsService;
        private readonly OfficialMcpService _officialMcpService;
        private bool _isLoadingSettings = false;

        [ObservableProperty]
        private string _workspaceDirectory = string.Empty; // DEPRECATED: Chuyển sang SrtWorkspaceDirectory trong SrtTabViewModel

        [ObservableProperty]
        private string _mcpPromptFilePath = string.Empty;

        // Available drives for MCP multi-drive access
        [ObservableProperty]
        private ObservableCollection<DriveInfo> _availableDrives = new();

        [ObservableProperty]
        private string _drivesDisplayText = "Chưa quét ổ cứng";

        partial void OnMcpPromptFilePathChanged(string value)
        {
            if (_isLoadingSettings) return;
            _ = SaveSettingsAsync();
        }

        [ObservableProperty]
        private string _mcpStatus = "Disconnected";

        [ObservableProperty]
        private bool _isMcpEnabled = false;

        [ObservableProperty]
        private bool _isConnecting = false;

        [ObservableProperty]
        private string _connectionStatusColor = "#DC3545"; // Red for disconnected

        [ObservableProperty]
        private ConnectionStatus _connectionStatus = ConnectionStatus.Disconnected;

        [ObservableProperty]
        private ObservableCollection<McpTool> _availableTools = new();

        [ObservableProperty]
        private string _availableToolsText = "Chưa có tools";

        [ObservableProperty]
        private ObservableCollection<string> _recentWorkspaces = new();

        [ObservableProperty]
        private WorkspaceStats? _workspaceStats;

        [ObservableProperty]
        private string _workspaceStatsText = "No workspace selected";

        /// <summary>
        /// Handle IsMcpEnabled property changes
        /// </summary>
        partial void OnIsMcpEnabledChanged(bool value)
        {
            if (_isLoadingSettings) return; // Không save trong quá trình load

            _ = SaveSettingsAsync();
            if (value)
            {
                // Quét drives và connect MCP với tất cả drives
                _ = RefreshDrivesAsync();
            }
            else
            {
                _ = DisconnectMcpAsync();
            }
        }

        /// <summary>
        /// Handle WorkspaceDirectory property changes
        /// </summary>
        partial void OnWorkspaceDirectoryChanged(string value)
        {
            _logger.LogInformation("📁 MCP WORKSPACE CHANGED: New value = '{Value}' | IsLoadingSettings: {IsLoading} | IsMcpEnabled: {IsEnabled}",
                value, _isLoadingSettings, IsMcpEnabled);

            if (_isLoadingSettings)
            {
                _logger.LogInformation("⚠️ MCP WORKSPACE: Skipping save/update during settings load");
                return; // Không save trong quá trình load
            }

            _logger.LogInformation("💾 MCP WORKSPACE: Triggering SaveSettingsAsync...");
            _ = SaveSettingsAsync();

            if (IsMcpEnabled && !string.IsNullOrEmpty(value))
            {
                _logger.LogInformation("🔄 MCP WORKSPACE: MCP is enabled, calling SetWorkspaceAsync with '{Value}'", value);
                _ = SetWorkspaceAsync(value);
            }
            else
            {
                _logger.LogInformation("⚠️ MCP WORKSPACE: Not calling SetWorkspaceAsync - IsMcpEnabled: {IsEnabled}, ValueEmpty: {IsEmpty}",
                    IsMcpEnabled, string.IsNullOrEmpty(value));
            }
        }

        public McpSettingsViewModel(
            ILogger<McpSettingsViewModel> logger,
            IMcpService mcpService,
            IMcpWorkspaceService workspaceService,
            SettingsService settingsService,
            OfficialMcpService officialMcpService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mcpService = mcpService ?? throw new ArgumentNullException(nameof(mcpService));
            _workspaceService = workspaceService ?? throw new ArgumentNullException(nameof(workspaceService));
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _officialMcpService = officialMcpService ?? throw new ArgumentNullException(nameof(officialMcpService));

            // Load settings first
            LoadSettings();

            // Apply saved workspace (if any) to WorkspaceService so stats/status reflect it
            if (!string.IsNullOrEmpty(WorkspaceDirectory))
            {
                _ = SetWorkspaceAsync(WorkspaceDirectory);
            }
            else
            {
                // Initialize with current workspace if service already has one
                var current = _workspaceService.GetCurrentWorkspace();
                if (!string.IsNullOrEmpty(current))
                {
                    WorkspaceDirectory = current;
                }
            }

            UpdateMcpStatus();
        }

        /// <summary>
        /// Browse for MCP prompt file
        /// </summary>
        [RelayCommand]
        private void BrowsePromptFile()
        {
            try
            {
                var dialog = new OpenFileDialog
                {
                    Title = "Chọn file prompt cho MCP",
                    Filter = "Text files (*.txt)|*.txt|Markdown files (*.md)|*.md|All files (*.*)|*.*",
                    FilterIndex = 1
                };

                if (dialog.ShowDialog() == true)
                {
                    McpPromptFilePath = dialog.FileName;
                    _logger.LogInformation("📄 MCP SETTINGS: Selected prompt file: {Path}", dialog.FileName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ MCP SETTINGS: Error browsing for prompt file");
            }
        }

        /// <summary>
        /// Browse for workspace directory
        /// </summary>
        [RelayCommand]
        private async Task BrowseWorkspaceAsync()
        {
            try
            {
                var dialog = new OpenFolderDialog
                {
                    Title = "Select workspace directory",
                    InitialDirectory = !string.IsNullOrEmpty(WorkspaceDirectory) ? WorkspaceDirectory : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                };

                if (dialog.ShowDialog() == true)
                {
                    var selectedPath = dialog.FolderName;
                    if (await _workspaceService.ValidateWorkspaceAsync(selectedPath))
                    {
                        WorkspaceDirectory = selectedPath;
                        await SetWorkspaceAsync(selectedPath);
                        await SaveSettingsAsync();
                    }
                    else
                    {
                        _logger.LogWarning("Invalid workspace selected: {Path}", selectedPath);
                        // TODO: Show error message to user
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error browsing for workspace");
            }
        }

        /// <summary>
        /// Set workspace directory
        /// </summary>
        [RelayCommand]
        private async Task SetWorkspaceAsync(string? directory = null)
        {
            try
            {
                var targetDirectory = directory ?? WorkspaceDirectory;
                _logger.LogInformation("🔧 SET WORKSPACE: Called with directory = '{Directory}' | Current WorkspaceDirectory = '{Current}'",
                    directory, WorkspaceDirectory);

                if (string.IsNullOrWhiteSpace(targetDirectory))
                {
                    _logger.LogWarning("⚠️ SET WORKSPACE: Target directory is empty, returning");
                    return;
                }

                _logger.LogInformation("🔧 SET WORKSPACE: Calling _workspaceService.SetWorkspaceAsync('{Target}')", targetDirectory);
                var success = await _workspaceService.SetWorkspaceAsync(targetDirectory);

                if (success)
                {
                    WorkspaceDirectory = _workspaceService.GetCurrentWorkspace();
                    _logger.LogInformation("✅ SET WORKSPACE: Success! WorkspaceDirectory updated to '{Workspace}'", WorkspaceDirectory);

                    await UpdateWorkspaceStatsAsync();

                    // Add to recent workspaces
                    if (!RecentWorkspaces.Contains(WorkspaceDirectory))
                    {
                        RecentWorkspaces.Insert(0, WorkspaceDirectory);
                        if (RecentWorkspaces.Count > 10)
                        {
                            RecentWorkspaces.RemoveAt(RecentWorkspaces.Count - 1);
                        }
                    }

                    // Reconnect MCP if enabled
                    if (IsMcpEnabled)
                    {
                        _logger.LogInformation("🔄 SET WORKSPACE: MCP is enabled, calling ConnectMcpAsync to reinitialize with new workspace");
                        await ConnectMcpAsync();
                    }
                    else
                    {
                        _logger.LogInformation("⚠️ SET WORKSPACE: MCP is disabled, skipping ConnectMcpAsync");
                    }
                }
                else
                {
                    _logger.LogWarning("❌ SET WORKSPACE: Failed to set workspace: {Directory}", targetDirectory);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 SET WORKSPACE ERROR: {Directory}", directory);
            }
        }

        /// <summary>
        /// Test MCP connection
        /// </summary>
        [RelayCommand]
        private async Task TestConnectionAsync()
        {
            try
            {
                IsConnecting = true;
                McpStatus = "Testing connection...";
                ConnectionStatusColor = "#FFC107";
                ConnectionStatus = ConnectionStatus.Connecting;

                if (string.IsNullOrEmpty(WorkspaceDirectory))
                {
                    McpStatus = "No workspace selected";
                    ConnectionStatusColor = "#DC3545";
                    ConnectionStatus = ConnectionStatus.Disconnected;
                    return;
                }

                // Create test server
                var testServer = new McpServer
                {
                    Name = "test-filesystem",
                    Description = "Test filesystem server",
                    Command = "node",
                    WorkingDirectory = WorkspaceDirectory,
                    IsEnabled = true
                };

                var connected = await _mcpService.ConnectToServerAsync(testServer);

                if (connected)
                {
                    McpStatus = "Connected successfully";
                    ConnectionStatusColor = "#28A745";
                    ConnectionStatus = ConnectionStatus.Connected;

                    // Load available tools
                    var tools = await _mcpService.GetAvailableToolsAsync();
                    UpdateAvailableTools(tools);
                }
                else
                {
                    McpStatus = "Connection failed";
                    ConnectionStatusColor = "#DC3545";
                    ConnectionStatus = ConnectionStatus.Disconnected;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error testing MCP connection");
                McpStatus = $"Connection error: {ex.Message}";
                ConnectionStatusColor = "#DC3545";
                ConnectionStatus = ConnectionStatus.Error;
            }
            finally
            {
                IsConnecting = false;
            }
        }

        /// <summary>
        /// Connect MCP service - SỬ DỤNG OFFICIAL MCP SERVICE
        /// </summary>
        [RelayCommand]
        private async Task ConnectMcpAsync()
        {
            try
            {
                _logger.LogInformation("🔌 CONNECT MCP: Called | WorkspaceDirectory = '{Workspace}'", WorkspaceDirectory);

                // ✅ KHÔNG CẦN CHECK workspace vì OfficialMcpService tự động quét tất cả drives
                if (string.IsNullOrEmpty(WorkspaceDirectory))
                {
                    _logger.LogInformation("📁 CONNECT MCP: No workspace selected, auto-scanning all drives...");
                    WorkspaceDirectory = "AUTO"; // Đánh dấu auto-scan
                }

                IsConnecting = true;
                McpStatus = "Connecting to Official MCP...";
                ConnectionStatusColor = "#FFC107";
                ConnectionStatus = ConnectionStatus.Connecting;

                // ✅ CHỈ DÙNG OFFICIAL MCP SERVICE
                _logger.LogInformation("🚀 CONNECT MCP: Calling _officialMcpService.InitializeAsync with workspace: '{Workspace}'", WorkspaceDirectory);
                _logger.LogInformation("🔍 CONNECT MCP: Before init - IsInitialized: {IsInit}", _officialMcpService.IsInitialized);

                await _officialMcpService.InitializeAsync(WorkspaceDirectory);

                _logger.LogInformation("🔍 CONNECT MCP: After init - IsInitialized: {IsInit}", _officialMcpService.IsInitialized);

                if (_officialMcpService.IsInitialized)
                {
                    McpStatus = "Connected (Official MCP)";
                    ConnectionStatusColor = "#28A745";
                    ConnectionStatus = ConnectionStatus.Connected;

                    // Lấy tools từ Official MCP Service
                    var tools = await _officialMcpService.GetAllToolsAsync();
                    _logger.LogInformation("✅ Official MCP: {Count} tools available", tools.Count);

                    // Convert Tool -> McpTool để hiển thị trong UI
                    var mcpTools = tools.Select(t => new McpTool
                    {
                        Name = t.Name,
                        Description = t.Description ?? "No description"
                    }).ToList();

                    UpdateAvailableTools(mcpTools);

                    // Liệt kê tên tools, cách nhau dấu phẩy
                    var toolNames = string.Join(", ", tools.Select(t => t.Name.Replace("filesystem_", "")));
                    AvailableToolsText = $"{tools.Count} tools: {toolNames}";
                }
                else
                {
                    McpStatus = "Connection failed";
                    ConnectionStatusColor = "#DC3545";
                    ConnectionStatus = ConnectionStatus.Disconnected;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error connecting Official MCP");
                McpStatus = $"Error: {ex.Message}";
                ConnectionStatusColor = "#DC3545";
                ConnectionStatus = ConnectionStatus.Error;
            }
            finally
            {
                IsConnecting = false;
            }
        }

        /// <summary>
        /// Disconnect MCP service
        /// </summary>
        [RelayCommand]
        private async Task DisconnectMcpAsync()
        {
            try
            {
                // Dispose Official MCP Service
                _officialMcpService.Dispose();

                McpStatus = "Disconnected";
                ConnectionStatusColor = "#DC3545";
                ConnectionStatus = ConnectionStatus.Disconnected;
                UpdateAvailableTools(new List<McpTool>()); // Clear tools

                _logger.LogInformation("Official MCP Service đã ngắt kết nối");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disconnecting Official MCP");
            }

            // Suppress async warning
            await Task.CompletedTask;
        }

        /// <summary>
        /// Refresh workspace stats
        /// </summary>
        [RelayCommand]
        private async Task RefreshWorkspaceAsync()
        {
            await UpdateWorkspaceStatsAsync();
        }

        /// <summary>
        /// Refresh available drives (quét lại ổ cứng) VÀ reconnect MCP để lấy tools
        /// </summary>
        [RelayCommand]
        private async Task RefreshDrivesAsync()
        {
            try
            {
                _logger.LogInformation("🔄 MCP: Refreshing available drives...");
                var drives = GetAllAvailableDrives();
                
                AvailableDrives.Clear();
                foreach (var drive in drives)
                {
                    AvailableDrives.Add(drive);
                }

                // Update display text: "C, D, E"
                if (AvailableDrives.Any())
                {
                    DrivesDisplayText = string.Join(", ", AvailableDrives.Select(d => d.Name.TrimEnd('\\').TrimEnd(':')));
                    _logger.LogInformation("✅ MCP: Found {Count} drives: {Drives}", AvailableDrives.Count, DrivesDisplayText);
                }
                else
                {
                    DrivesDisplayText = "Không tìm thấy ổ cứng";
                    _logger.LogWarning("⚠️ MCP: No drives found");
                }

                // ✅ RECONNECT MCP nếu đang enabled để lấy tools
                if (IsMcpEnabled)
                {
                    _logger.LogInformation("🔄 MCP: Reconnecting to refresh tools...");
                    await ConnectMcpAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ MCP: Error refreshing drives");
                DrivesDisplayText = "Lỗi quét ổ cứng";
            }
        }

        /// <summary>
        /// Get all available fixed drives
        /// </summary>
        private List<DriveInfo> GetAllAvailableDrives()
        {
            return DriveInfo.GetDrives()
                .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
                .ToList();
        }

        /// <summary>
        /// Select recent workspace
        /// </summary>
        [RelayCommand]
        private async Task SelectRecentWorkspaceAsync(string workspace)
        {
            if (!string.IsNullOrEmpty(workspace) && Directory.Exists(workspace))
            {
                WorkspaceDirectory = workspace;
                await SetWorkspaceAsync(workspace);
            }
        }

        private async Task UpdateWorkspaceStatsAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(WorkspaceDirectory))
                {
                    WorkspaceStats = null;
                    WorkspaceStatsText = "No workspace selected";
                    return;
                }

                WorkspaceStats = await _workspaceService.GetWorkspaceStatsAsync();
                WorkspaceStatsText = $"Files: {WorkspaceStats.FileCount}, Directories: {WorkspaceStats.DirectoryCount}, Size: {FormatFileSize(WorkspaceStats.TotalSize)}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating workspace stats");
                WorkspaceStatsText = "Error loading workspace stats";
            }
        }

        private void UpdateMcpStatus()
        {
            if (_officialMcpService.IsInitialized)
            {
                McpStatus = "Connected (Official MCP)";
                ConnectionStatusColor = "#28A745";
                ConnectionStatus = ConnectionStatus.Connected;
            }
            else
            {
                McpStatus = "Disconnected";
                ConnectionStatusColor = "#DC3545";
                ConnectionStatus = ConnectionStatus.Disconnected;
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

        /// <summary>
        /// Update available tools list and text representation
        /// </summary>
        private void UpdateAvailableTools(IEnumerable<McpTool> tools)
        {
            AvailableTools.Clear();
            foreach (var tool in tools)
            {
                AvailableTools.Add(tool);
            }

            // Update text representation: tools separated by commas
            if (AvailableTools.Any())
            {
                AvailableToolsText = string.Join(", ", AvailableTools.Select(t => t.Name));
            }
            else
            {
                AvailableToolsText = "Chưa có tools";
            }
        }

        /// <summary>
        /// Load MCP settings from SettingsService
        /// </summary>
        private void LoadSettings()
        {
            try
            {
                _isLoadingSettings = true;

                var settings = _settingsService.Current;
                IsMcpEnabled = settings.McpIsEnabled;
                WorkspaceDirectory = settings.McpWorkspaceDirectory ?? "";
                McpPromptFilePath = settings.McpPromptFilePath ?? "";

                _logger.LogInformation("🔧 MCP SETTINGS: Loaded - Enabled: {Enabled}, Workspace: '{Workspace}' (Length: {Length}), PromptFile: '{PromptFile}'",
                    IsMcpEnabled, WorkspaceDirectory, WorkspaceDirectory.Length, McpPromptFilePath);

                // DEBUG: Log raw settings value
                _logger.LogInformation("🔍 MCP DEBUG: Raw McpWorkspaceDirectory from settings: '{Raw}' | IsNull: {IsNull} | IsEmpty: {IsEmpty}",
                    settings.McpWorkspaceDirectory,
                    settings.McpWorkspaceDirectory == null,
                    string.IsNullOrEmpty(settings.McpWorkspaceDirectory));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ MCP SETTINGS: Error loading settings");
            }
            finally
            {
                _isLoadingSettings = false;
            }
        }

        /// <summary>
        /// Save MCP settings to SettingsService
        /// </summary>
        private async Task SaveSettingsAsync()
        {
            try
            {
                var settings = _settingsService.Current;
                settings.McpIsEnabled = IsMcpEnabled;
                settings.McpWorkspaceDirectory = WorkspaceDirectory;
                settings.McpPromptFilePath = McpPromptFilePath;

                await _settingsService.SaveAsync();

                _logger.LogInformation("💾 MCP SETTINGS: Saved - Enabled: {Enabled}, Workspace: {Workspace}, PromptFile: {PromptFile}",
                    IsMcpEnabled, WorkspaceDirectory, McpPromptFilePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ MCP SETTINGS: Error saving settings");
            }
        }
    }
}
