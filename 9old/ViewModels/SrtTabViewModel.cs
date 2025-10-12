using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.Input;
using cutV.Models;
using cutV.Services;
using Serilog;
using YoutubeExplode;
using YoutubeExplode.Videos.Streams;
using System.Text.RegularExpressions;
using System.Net.Http;
using Python.Runtime;

namespace cutV.ViewModels
{
    /// <summary>
    /// ViewModel cho tab SRT Translation
    /// </summary>
    public partial class SrtTabViewModel : BaseViewModel
    {
        private readonly McpSettingsViewModel _mcpSettingsViewModel;
        private readonly SettingsService _settingsService;
        private readonly SrtSplitter _srtSplitter;
        private readonly IWebAutoService _geminiService; // Web automation service cho AI websites
        private readonly McpOrchestrator _mcpOrchestrator; // MCP Orchestrator for tool execution
        private readonly CapCutProjectService _capCutProjectService; // CapCut project creation service
        private readonly WhisperCppService _whisperService; // Whisper.cpp service cho audio → SRT
        private readonly ILogger _logger;
        private CancellationTokenSource? _cancellationTokenSource;
        private CancellationTokenSource? _createSrtCancellationTokenSource;
        private bool _isLoadingSettings = false;

        #region Properties

        // Web Auto Settings (di chuyển từ GeminiTabViewModel)
        private string _promptText = string.Empty;
        public string PromptText
        {
            get => _promptText;
            set => SetProperty(ref _promptText, value);
        }

        private bool _showBrowser = false;
        public bool ShowBrowser
        {
            get => _showBrowser;
            set
            {
                if (SetProperty(ref _showBrowser, value))
                {
                    if (!_isLoadingSettings)
                    {
                        _ = SaveSettingsAsync();
                    }
                }
            }
        }

        private bool _closeBrowserAfter = true;
        public bool CloseBrowserAfter
        {
            get => _closeBrowserAfter;
            set
            {
                if (SetProperty(ref _closeBrowserAfter, value))
                {
                    if (!_isLoadingSettings)
                    {
                        _ = SaveSettingsAsync();
                    }
                }
            }
        }

        private bool _isWebAutoProcessing = false;
        public bool IsWebAutoProcessing
        {
            get => _isWebAutoProcessing;
            set => SetProperty(ref _isWebAutoProcessing, value);
        }

        // SRT Workspace Directory (di chuyển từ McpSettingsViewModel)
        private string _srtDirectory = string.Empty;
        public string SrtDirectory
        {
            get => _srtDirectory;
            set
            {
                if (SetProperty(ref _srtDirectory, value))
                {
                    _logger.Information("📁 SRT TAB: SrtDirectory changed to '{Directory}'", value);
                    if (!_isLoadingSettings)
                    {
                        _ = SaveSettingsAsync();
                        _ = FindLatestSrtFileAsync(); // Tìm lại SRT khi đổi folder
                    }
                }
            }
        }

        private string _latestSrtFile = string.Empty;
        public string LatestSrtFile
        {
            get => _latestSrtFile;
            set
            {
                if (SetProperty(ref _latestSrtFile, value))
                {
                    StartCommand.NotifyCanExecuteChanged();
                }
            }
        }

        private string _selectedMode = "Dịch sang tiếng Việt";
        public string SelectedMode
        {
            get => _selectedMode;
            set
            {
                if (SetProperty(ref _selectedMode, value))
                {
                    _ = SaveSettingsAsync(); // Lưu settings
                }
            }
        }

        private bool _isProcessing;
        public bool IsProcessing
        {
            get => _isProcessing;
            set
            {
                if (SetProperty(ref _isProcessing, value))
                {
                    // Tự động đổi text nút khi IsProcessing thay đổi
                    StartButtonText = value ? "Dừng" : "Dịch SRT";
                    StartCommand.NotifyCanExecuteChanged();

                    // Nếu dừng xử lý, dừng pipeline
                    if (!value)
                    {
                        ShouldContinuePipeline = false;
                    }
                }
            }
        }

        private string _startButtonText = "Dịch SRT";
        public string StartButtonText
        {
            get => _startButtonText;
            set => SetProperty(ref _startButtonText, value);
        }

        private bool _isAutoEnabled = false;
        public bool IsAutoEnabled
        {
            get => _isAutoEnabled;
            set
            {
                if (SetProperty(ref _isAutoEnabled, value))
                {
                    _logger.Information("🔄 Auto Pipeline: {Status}", value ? "Enabled" : "Disabled");
                    // DON'T save to settings - this is a runtime state only
                }
            }
        }

        private bool _isAutoRunning = false;
        public bool IsAutoRunning
        {
            get => _isAutoRunning;
            set
            {
                if (SetProperty(ref _isAutoRunning, value))
                {
                    // Tự động đổi text nút khi IsAutoRunning thay đổi
                    AutoButtonText = value ? "DỪNG" : "AUTO";
                    // UI tự động disable/enable các nút thông qua binding IsAutoRunning
                }
            }
        }

        private string _autoButtonText = "AUTO";
        public string AutoButtonText
        {
            get => _autoButtonText;
            set => SetProperty(ref _autoButtonText, value);
        }

        private bool _shouldContinuePipeline = true;
        public bool ShouldContinuePipeline
        {
            get => _shouldContinuePipeline;
            set => SetProperty(ref _shouldContinuePipeline, value);
        }

        private double _progressPercentage;
        public double ProgressPercentage
        {
            get => _progressPercentage;
            set => SetProperty(ref _progressPercentage, value);
        }

        private string _progressText = "0%";
        public string ProgressText
        {
            get => _progressText;
            set => SetProperty(ref _progressText, value);
        }

        private string _resultText = string.Empty;
        public string ResultText
        {
            get => _resultText;
            set => SetProperty(ref _resultText, value);
        }

        private bool _isCreatingSrt;
        public bool IsCreatingSrt
        {
            get => _isCreatingSrt;
            set
            {
                if (SetProperty(ref _isCreatingSrt, value))
                {
                    // Tự động đổi text nút khi IsCreatingSrt thay đổi
                    CreateSrtButtonText = value ? "Dừng" : "Tạo SRT";
                    // QUAN TRỌNG: Phải notify để nút không bị disable
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        CreateSrtCommand.NotifyCanExecuteChanged();
                    });
                }
            }
        }

        private string _createSrtButtonText = "Tạo SRT";
        public string CreateSrtButtonText
        {
            get => _createSrtButtonText;
            set => SetProperty(ref _createSrtButtonText, value);
        }

        private string _downloadDirectory = string.Empty; // Mặc định trống
        public string DownloadDirectory
        {
            get => _downloadDirectory;
            set
            {
                if (SetProperty(ref _downloadDirectory, value))
                {
                    _ = SaveSettingsAsync();
                }
            }
        }

        private string _capCutProjectDirectory = string.Empty;
        public string CapCutProjectDirectory
        {
            get => _capCutProjectDirectory;
            set
            {
                if (SetProperty(ref _capCutProjectDirectory, value))
                {
                    _ = SaveSettingsAsync();
                }
            }
        }

        private int _projectFps = 24; // Mặc định 24 fps
        public int ProjectFps
        {
            get => _projectFps;
            set
            {
                if (SetProperty(ref _projectFps, value))
                {
                    _ = SaveSettingsAsync();
                }
            }
        }

        // Danh sách FPS cho dropdown
        public List<int> AvailableFps { get; } = new List<int> { 24, 25, 30, 50, 60 };

        private int _audioVolumeDb = 0; // Mặc định 0 dB (không thay đổi)
        public int AudioVolumeDb
        {
            get => _audioVolumeDb;
            set
            {
                if (SetProperty(ref _audioVolumeDb, value))
                {
                    _ = SaveSettingsAsync();
                }
            }
        }

        // CapCut Project Include Options
        private bool _includeVideo = true; // Mặc định bật video
        public bool IncludeVideo
        {
            get => _includeVideo;
            set
            {
                if (SetProperty(ref _includeVideo, value))
                {
                    _ = SaveSettingsAsync();
                    CreateCapCutProjectCommand.NotifyCanExecuteChanged();
                }
            }
        }

        private bool _includeAudio = true; // Mặc định bật audio
        public bool IncludeAudio
        {
            get => _includeAudio;
            set
            {
                if (SetProperty(ref _includeAudio, value))
                {
                    _ = SaveSettingsAsync();
                    CreateCapCutProjectCommand.NotifyCanExecuteChanged();
                }
            }
        }

        private bool _includeSrt = true; // Mặc định bật SRT
        public bool IncludeSrt
        {
            get => _includeSrt;
            set
            {
                if (SetProperty(ref _includeSrt, value))
                {
                    _ = SaveSettingsAsync();
                    CreateCapCutProjectCommand.NotifyCanExecuteChanged();
                }
            }
        }

        // Google Sheets Integration Properties
        private string _jsonFilePath = string.Empty; // Mặc định trống
        public string JsonFilePath
        {
            get => _jsonFilePath;
            set
            {
                if (SetProperty(ref _jsonFilePath, value))
                {
                    _ = SaveSettingsAsync();
                    SheetToggleCommand.NotifyCanExecuteChanged();
                }
            }
        }

        private string _sheetUrl = string.Empty; // Mặc định trống
        public string SheetUrl
        {
            get => _sheetUrl;
            set
            {
                if (SetProperty(ref _sheetUrl, value))
                {
                    _ = SaveSettingsAsync();
                    SheetToggleCommand.NotifyCanExecuteChanged();
                }
            }
        }

        private bool _isSheetProcessing;
        public bool IsSheetProcessing
        {
            get => _isSheetProcessing;
            set
            {
                if (SetProperty(ref _isSheetProcessing, value))
                {
                    SheetToggleCommand.NotifyCanExecuteChanged();
                }
            }
        }

        private string _sheetToggleButtonText = "Tải footage";
        public string SheetToggleButtonText
        {
            get => _sheetToggleButtonText;
            set => SetProperty(ref _sheetToggleButtonText, value);
        }

        private string _sheetToggleButtonTooltip = "Tìm 'Chờ Dựng' → Tải file → Cập nhật 'Đang Dựng'";
        public string SheetToggleButtonTooltip
        {
            get => _sheetToggleButtonTooltip;
            set => SetProperty(ref _sheetToggleButtonTooltip, value);
        }

        public ObservableCollection<string> AvailableModes { get; }

        // SRT Language selection
        public ObservableCollection<string> SrtLanguageOptions { get; }

        private string _selectedSrtLanguage = "Nguyên gốc";
        public string SelectedSrtLanguage
        {
            get => _selectedSrtLanguage;
            set
            {
                if (SetProperty(ref _selectedSrtLanguage, value))
                {
                    _logger.Information("🌐 SRT Language changed to: {Language}", value);
                    if (!_isLoadingSettings)
                    {
                        _ = SaveSettingsAsync();
                    }
                }
            }
        }

        // Website selection for translation
        private ObservableCollection<WebsiteOption> _availableWebsites = new();
        public ObservableCollection<WebsiteOption> AvailableWebsites
        {
            get => _availableWebsites;
            set => SetProperty(ref _availableWebsites, value);
        }

        private WebsiteOption? _selectedWebsite;
        public WebsiteOption? SelectedWebsite
        {
            get => _selectedWebsite;
            set
            {
                if (SetProperty(ref _selectedWebsite, value))
                {
                    _isLoadingSettings = true;
                    _logger.Information("🔒 Locked model selection state.");

                    // Cập nhật danh sách model trên UI
                    OnPropertyChanged(nameof(IsLMArenaSelected));
                    OnPropertyChanged(nameof(AvailableModelsForSelectedWebsite));

                    // Chạy phần còn lại trên UI thread sau khi ItemsSource đã được cập nhật
                    Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            // ✅ FIX: Đảm bảo model được khôi phục từ settings đã lưu
                            var currentModel = SelectedModel; // Lấy model đã lưu cho website hiện tại
                            _logger.Information("🔄 Website changed to {Website}, restoring saved model: {Model}",
                                                SelectedWebsite?.Name ?? "None", currentModel ?? "None");
                            
                            // ✅ CRITICAL FIX: Force set model value trước khi notify
                            // Điều này đảm bảo backing field được cập nhật
                            if (SelectedWebsite?.Name == "LMArena")
                            {
                                _selectedLMArenaModel = currentModel ?? "gemini-2.5-pro";
                                _logger.Information("🔧 Force set _selectedLMArenaModel to: {Model}", _selectedLMArenaModel);
                            }
                            else if (SelectedWebsite?.Name == "Gemini")
                            {
                                _selectedGeminiModel = currentModel ?? "gemini-2.5-pro";
                                _logger.Information("🔧 Force set _selectedGeminiModel to: {Model}", _selectedGeminiModel);
                            }
                            
                            // Notify để UI cập nhật ComboBox với model đã lưu
                            OnPropertyChanged(nameof(SelectedModel));
                            
                            // ✅ FIX: Đảm bảo UI ComboBox được set với model đúng
                            // Delay một chút để UI kịp cập nhật ItemsSource trước khi set SelectedItem
                            Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
                            {
                                // Double-check và force lại nếu cần
                                var finalModel = SelectedModel;
                                _logger.Information("🔍 Double-check model after UI update: {Model}", finalModel ?? "NULL");
                                
                                if (string.IsNullOrEmpty(finalModel) && !string.IsNullOrEmpty(currentModel))
                                {
                                    _logger.Warning("⚠️ Model was lost! Re-setting to: {Model}", currentModel);
                                    if (SelectedWebsite?.Name == "LMArena")
                                    {
                                        _selectedLMArenaModel = currentModel;
                                    }
                                    else if (SelectedWebsite?.Name == "Gemini")
                                    {
                                        _selectedGeminiModel = currentModel;
                                    }
                                    OnPropertyChanged(nameof(SelectedModel));
                                }
                                
                                _logger.Information("🎯 Final UI sync: Website = {Website}, Model = {Model}",
                                    SelectedWebsite?.Name ?? "None", SelectedModel ?? "None");
                            }), System.Windows.Threading.DispatcherPriority.Loaded);

                            // Lưu trạng thái mới SAU KHI UI đã ổn định
                            _ = SaveSettingsAsync();
                        }
                        finally
                        {
                            // Reset flag sau khi mọi thứ hoàn tất
                            _isLoadingSettings = false;
                            _logger.Information("🔓 Unlocked model selection state.");
                        }
                    }), System.Windows.Threading.DispatcherPriority.DataBind);
                }
            }
        }

        // Property để kiểm tra xem có đang chọn LMArena không
        public bool IsLMArenaSelected => SelectedWebsite?.Name == "LMArena";

        // LMArena model selection
        private ObservableCollection<string> _availableLMArenaModels = new();
        public ObservableCollection<string> AvailableLMArenaModels
        {
            get => _availableLMArenaModels;
            set => SetProperty(ref _availableLMArenaModels, value);
        }

        private string _selectedLMArenaModel = "gemini-2.5-pro"; // Default model
        public string SelectedLMArenaModel
        {
            get => _selectedLMArenaModel;
            set
            {
                if (SetProperty(ref _selectedLMArenaModel, value))
                {
                    _logger.Information("🎯 SelectedLMArenaModel changed to: {Model}", value);
                    
                    // Lưu settings nếu không phải đang load (tức là user thay đổi thủ công)
                    if (!_isLoadingSettings)
                    {
                        _ = SaveSettingsAsync();
                        _logger.Information("💾 SelectedLMArenaModel: Triggered settings save");
                    }
                }
            }
        }

        // Gemini model selection (TODO: Tìm nơi chọn model cho Gemini)
        private ObservableCollection<string> _availableGeminiModels = new();
        public ObservableCollection<string> AvailableGeminiModels
        {
            get => _availableGeminiModels;
            set => SetProperty(ref _availableGeminiModels, value);
        }

        private string _selectedGeminiModel = "gemini-2.5-pro"; // Default: Pro model
        public string SelectedGeminiModel
        {
            get => _selectedGeminiModel;
            set
            {
                if (SetProperty(ref _selectedGeminiModel, value))
                {
                    _logger.Information("🎯 SelectedGeminiModel changed to: {Model}", value);
                    
                    // Lưu settings nếu không phải đang load (tức là user thay đổi thủ công)
                    if (!_isLoadingSettings)
                    {
                        _ = SaveSettingsAsync();
                        _logger.Information("💾 SelectedGeminiModel: Triggered settings save");
                    }
                }
            }
        }

        // Property động: Danh sách model theo website đã chọn
        public ObservableCollection<string> AvailableModelsForSelectedWebsite
        {
            get
            {
                ObservableCollection<string> result;
                if (SelectedWebsite?.Name == "LMArena")
                    result = AvailableLMArenaModels;
                else if (SelectedWebsite?.Name == "Gemini")
                    result = AvailableGeminiModels;
                else
                    result = new ObservableCollection<string>();

                _logger.Information("🔍 AvailableModelsForSelectedWebsite.GET: Website={Website}, Count={Count}, Models=[{Models}]",
                    SelectedWebsite?.Name ?? "None",
                    result.Count,
                    string.Join(", ", result));
                return result;
            }
        }

        // Property động: Model đã chọn theo website
        public string SelectedModel
        {
            get
            {
                var result = "";
                if (SelectedWebsite?.Name == "LMArena")
                    result = SelectedLMArenaModel;
                else if (SelectedWebsite?.Name == "Gemini")
                    result = SelectedGeminiModel;

                _logger.Information("🔍 SelectedModel.GET: Website={Website}, Result={Result}",
                    SelectedWebsite?.Name ?? "None", result ?? "NULL");
                return result;
            }
            set
            {
                _logger.Information("🔍 SelectedModel.SET: Website={Website}, Value={Value}, IsLoadingSettings={IsLoading}",
                    SelectedWebsite?.Name ?? "None", value ?? "NULL", _isLoadingSettings);

                // ✅ FIX: Bỏ qua null/empty CHỈ KHI đang load settings (tránh overwrite saved values)
                if (string.IsNullOrEmpty(value) && _isLoadingSettings)
                {
                    _logger.Information("⚠️ SelectedModel.SET: Ignored null/empty during settings load");
                    return;
                }

                // ✅ FIX: Lưu model vào đúng website và lưu settings
                if (SelectedWebsite?.Name == "LMArena")
                {
                    SelectedLMArenaModel = value;
                    _logger.Information("💾 SelectedModel.SET: Saved LMArena model: {Model}", value);
                }
                else if (SelectedWebsite?.Name == "Gemini")
                {
                    SelectedGeminiModel = value;
                    _logger.Information("💾 SelectedModel.SET: Saved Gemini model: {Model}", value);
                }
                
                // Lưu settings nếu không phải đang load (tức là user thay đổi thủ công)
                if (!_isLoadingSettings)
                {
                    _ = SaveSettingsAsync();
                    _logger.Information("💾 SelectedModel.SET: Triggered settings save");
                }
            }
        }

        #endregion

        #region Constructor

        public SrtTabViewModel(
            McpSettingsViewModel mcpSettingsViewModel,
            SettingsService settingsService,
            SrtSplitter srtSplitter,
            IWebAutoService geminiService,
            McpOrchestrator mcpOrchestrator, // MCP Orchestrator
            CapCutProjectService capCutProjectService) // CapCut project service
        {
            _mcpSettingsViewModel = mcpSettingsViewModel ?? throw new ArgumentNullException(nameof(mcpSettingsViewModel));
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _srtSplitter = srtSplitter ?? throw new ArgumentNullException(nameof(srtSplitter));
            _geminiService = geminiService ?? throw new ArgumentNullException(nameof(geminiService));
            _mcpOrchestrator = mcpOrchestrator ?? throw new ArgumentNullException(nameof(mcpOrchestrator));
            _capCutProjectService = capCutProjectService ?? throw new ArgumentNullException(nameof(capCutProjectService));
            _logger = Log.ForContext<SrtTabViewModel>();

            // Initialize Whisper.cpp service (thay thế Python.NET)
            _whisperService = new WhisperCppService(_logger);

            // Set orchestrator reference để ChromeWebAutoService có thể check MCP status
            if (_geminiService is ChromeWebAutoService chromeService)
            {
                chromeService.Orchestrator = _mcpOrchestrator;
            }

            // Initialize available modes
            AvailableModes = new ObservableCollection<string>
            {
                "Dịch sang tiếng Việt",
                "Khớp tiếng Việt (Coming soon)"
            };

            // Initialize SRT language options
            SrtLanguageOptions = new ObservableCollection<string>
            {
                "Nguyên gốc",
                "Tiếng Việt"
            };

            // Initialize available websites
            LoadAvailableWebsites();

            // Initialize LMArena models (77 models from log)
            LoadLMArenaModels();

            // Initialize Gemini models (TODO: Tìm nơi chọn model)
            LoadGeminiModels();

            // Load settings
            LoadSettings();

            // Theo dõi thay đổi srtDirectory từ MCP Settings
            _mcpSettingsViewModel.PropertyChanged += OnMcpSettingsChanged;

            // Tìm file SRT trong srtDirectory hiện tại
            _ = FindLatestSrtFileAsync();

            // Tự động làm mới trạng thái nút Sheet khi khởi động
            _ = UpdateButtonTextFromSheetAsync();

            ResultText = "✅ Sẵn sàng\n";
            _logger.Information("✅ SRT TAB: Initialized");
        }



        private void OnMcpSettingsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            _logger.Information("🔔 SRT TAB: MCP Settings PropertyChanged - PropertyName: '{PropertyName}'", e.PropertyName);
            
            // Không cần theo dõi WorkspaceDirectory nữa vì đã chuyển sang SrtDirectory
        }

        #endregion

        #region Commands

        // Không cần BrowseDirectoryCommand và BrowsePromptFileCommand nữa

        [RelayCommand]
        private async Task RefreshAsync()
        {
            _logger.Information("🔄 SRT TAB: User clicked Refresh button");
            ResultText += "🔄 Làm mới...\n";

            try
            {
                // BƯỚC 1: Đọc Google Sheet để cập nhật text nút TRƯỚC
                _logger.Information("🔄 SRT TAB: Step 1 - Reading Google Sheet to update button text");
                await UpdateButtonTextFromSheetAsync();

                // BƯỚC 2: Lấy thư mục SRT
                string srtDirectory = SrtDirectory ?? string.Empty;

                if (string.IsNullOrWhiteSpace(srtDirectory) || !Directory.Exists(srtDirectory))
                {
                    ResultText += "❌ Thư mục SRT không tồn tại\n";
                    _logger.Warning("⚠️ SRT TAB: Thư mục SRT not set or doesn't exist");
                    return;
                }

                // BƯỚC 3: Tìm video, audio, SRT mới nhất
                _logger.Information("🔄 SRT TAB: Step 2 - Finding latest files");
                ResultText += "📁 Đang tìm files mới nhất...\n";
                
                // Check từng loại file riêng biệt để báo cáo rõ ràng
                var videoExtensions = new[] { "*.mp4", "*.mkv", "*.avi", "*.mov", "*.ts", "*.flv", "*.wmv", "*.webm" };
                var videoFiles = videoExtensions
                    .SelectMany(ext => Directory.GetFiles(DownloadDirectory, ext, SearchOption.TopDirectoryOnly))
                    .OrderByDescending(f => File.GetLastWriteTime(f))
                    .ToList();

                var audioExtensions = new[] { "*.mp3", "*.wav", "*.m4a", "*.aac", "*.flac", "*.ogg", "*.wma" };
                var audioFiles = audioExtensions
                    .SelectMany(ext => Directory.GetFiles(DownloadDirectory, ext, SearchOption.TopDirectoryOnly))
                    .OrderByDescending(f => File.GetLastWriteTime(f))
                    .ToList();

                // Báo cáo chi tiết từng loại file
                if (videoFiles.Count == 0)
                {
                    ResultText += $"   ❌ Không tìm thấy VIDEO trong: {DownloadDirectory}\n";
                    _logger.Warning("⚠️ No video files found in {Dir}", DownloadDirectory);
                }
                else
                {
                    var latestVideo = videoFiles[0];
                    ResultText += $"   ✅ Video: {Path.GetFileName(latestVideo)} ({File.GetLastWriteTime(latestVideo):HH:mm:ss - dd/MM/yyyy})\n";
                }

                if (audioFiles.Count == 0)
                {
                    ResultText += $"   ❌ Không tìm thấy AUDIO trong: {DownloadDirectory}\n";
                    _logger.Warning("⚠️ No audio files found in {Dir}", DownloadDirectory);
                }
                else
                {
                    var latestAudio = audioFiles[0];
                    var audioBaseName = Path.GetFileNameWithoutExtension(latestAudio);
                    ResultText += $"   ✅ Audio: {Path.GetFileName(latestAudio)} ({File.GetLastWriteTime(latestAudio):HH:mm:ss - dd/MM/yyyy})\n";

                    // Tìm 2 file SRT tương ứng với audio: gốc và đã dịch
                    var srtOriginal = Path.Combine(srtDirectory, $"{audioBaseName}.srt");
                    var srtTranslated = Path.Combine(srtDirectory, $"vi-{audioBaseName}.srt");

                    bool hasSrtOriginal = File.Exists(srtOriginal);
                    bool hasSrtTranslated = File.Exists(srtTranslated);

                    if (hasSrtOriginal)
                    {
                        ResultText += $"   ✅ SRT gốc: {Path.GetFileName(srtOriginal)} ({File.GetLastWriteTime(srtOriginal):HH:mm:ss - dd/MM/yyyy})\n";
                        _logger.Information("✅ Found original SRT: {File}", Path.GetFileName(srtOriginal));
                    }
                    else
                    {
                        ResultText += $"   ❌ SRT gốc chưa có: {audioBaseName}.srt\n";
                        _logger.Warning("⚠️ Original SRT not found: {File}", $"{audioBaseName}.srt");
                    }

                    if (hasSrtTranslated)
                    {
                        ResultText += $"   ✅ SRT đã dịch: {Path.GetFileName(srtTranslated)} ({File.GetLastWriteTime(srtTranslated):HH:mm:ss - dd/MM/yyyy})\n";
                        _logger.Information("✅ Found translated SRT: {File}", Path.GetFileName(srtTranslated));
                    }
                    else
                    {
                        ResultText += $"   ❌ SRT đã dịch chưa có: vi-{audioBaseName}.srt\n";
                        _logger.Warning("⚠️ Translated SRT not found: {File}", $"vi-{audioBaseName}.srt");
                    }

                    // Kiểm tra đủ files chưa (cần Video + Audio + SRT đã dịch)
                    if (videoFiles.Count == 0 || audioFiles.Count == 0 || !hasSrtTranslated)
                    {
                        _logger.Warning("⚠️ SRT TAB: Not enough files for CapCut project");
                        return;
                    }
                }

                // Kiểm tra có audio không
                if (audioFiles.Count == 0)
                {
                    ResultText += "\n⚠️ Không có audio để kiểm tra SRT!\n";
                    _logger.Warning("⚠️ SRT TAB: No audio found");
                    return;
                }

                // BƯỚC 4: Cập nhật LatestSrtFile
                await FindLatestSrtFileAsync();

                ResultText += "\n✅ Đã làm mới! Tất cả files sẵn sàng\n";
                _logger.Information("✅ SRT TAB: Refresh completed successfully");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ SRT TAB: Error during refresh");
                ResultText += $"❌ Lỗi: {ex.Message}\n";
            }
        }

        /// <summary>
        /// Truncate long filenames (DEPRECATED - not used in new refresh logic)
        /// </summary>
        private string TruncateFileName(string path, int maxLength = 60)
        {
            var fileName = Path.GetFileName(path);
            if (fileName.Length <= maxLength)
                return fileName;

            var ext = Path.GetExtension(fileName);
            var nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
            var truncatedName = nameWithoutExt.Substring(0, maxLength - ext.Length - 3) + "...";
            return truncatedName + ext;
        }

        /// <summary>
        /// Read Google Sheet and update button text based on status
        /// </summary>
        private async Task UpdateButtonTextFromSheetAsync()
        {
            try
            {
                _logger.Information("📊 Reading Google Sheet to update button text...");
                ResultText += "📊 Đang đọc Google Sheet...\n";

                if (string.IsNullOrWhiteSpace(JsonFilePath) || string.IsNullOrWhiteSpace(SheetUrl))
                {
                    _logger.Warning("⚠️ Google Sheet not configured");
                    ResultText += "   ⚠️ Chưa cấu hình Google Sheet (JSON/URL)\n";
                    return;
                }

                // Initialize Google Sheets Service
                var sheetsService = new GoogleSheetsService();
                var initialized = await sheetsService.InitializeAsync(JsonFilePath, SheetUrl);

                if (!initialized)
                {
                    _logger.Warning("⚠️ Cannot connect to Google Sheets");
                    ResultText += "   ⚠️ Không thể kết nối Google Sheets\n";
                    return;
                }

                // Get sheet name (first sheet)
                var sheetName = await sheetsService.GetFirstSheetNameAsync();
                if (string.IsNullOrEmpty(sheetName))
                {
                    _logger.Warning("⚠️ No sheet found in spreadsheet");
                    ResultText += "   ⚠️ Không tìm thấy sheet nào\n";
                    return;
                }

                // Try to find "Chờ Dựng" first
                var choDungResult = await sheetsService.FindRowByColumnValueAsync(sheetName, "Trạng thái\nVideo", "Chờ Dựng");
                if (choDungResult != null)
                {
                    SheetToggleButtonText = "Tải footage";
                    SheetToggleButtonTooltip = "Tìm 'Chờ Dựng' → Tải file → Cập nhật 'Đang Dựng'";
                    _logger.Information("✅ Found 'Chờ Dựng' → Button = 'Tải footage'");
                    ResultText += "   ✅ Tìm thấy 'Chờ Dựng' → Nút = 'Tải footage'\n";
                    return;
                }

                // If not found, try to find "Đang Dựng"
                var dangDungResult = await sheetsService.FindRowByColumnValueAsync(sheetName, "Trạng thái\nVideo", "Đang Dựng");
                if (dangDungResult != null)
                {
                    SheetToggleButtonText = "Chờ Đăng";
                    SheetToggleButtonTooltip = "Tìm 'Đang Dựng' → Cập nhật 'Chờ Đăng'";
                    _logger.Information("✅ Found 'Đang Dựng' → Button = 'Chờ Đăng'");
                    ResultText += "   ✅ Tìm thấy 'Đang Dựng' → Nút = 'Chờ Đăng'\n";
                    return;
                }

                _logger.Information("ℹ️ No 'Chờ Dựng' or 'Đang Dựng' found in sheet");
                ResultText += "   ℹ️ Không tìm thấy 'Chờ Dựng' hoặc 'Đang Dựng'\n";
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Error reading sheet to update button text");
                ResultText += $"   ❌ Lỗi đọc Sheet: {ex.Message}\n";
            }
        }

        [RelayCommand]
        private void ClearLog()
        {
            _logger.Information("🗑️ SRT TAB: User clicked Clear Log button");
            ResultText = string.Empty;
        }

        [RelayCommand]
        private async Task AutoAsync()
        {
            if (IsAutoRunning)
            {
                // Đang chạy → Dừng
                _logger.Information("🛑 AUTO: User clicked DỪNG button");
                IsAutoRunning = false;
                IsAutoEnabled = false;
                ShouldContinuePipeline = false;

                // Dừng các process đang chạy
                if (IsCreatingSrt)
                {
                    _logger.Information("🛑 AUTO: Stopping CreateSrt process");
                    _createSrtCancellationTokenSource?.Cancel();
                }

                if (IsProcessing)
                {
                    _logger.Information("🛑 AUTO: Stopping translation process");
                    _cancellationTokenSource?.Cancel();
                }

                if (IsSheetProcessing)
                {
                    _logger.Information("🛑 AUTO: Stopping sheet download process");
                    // Sheet process sẽ tự dừng khi ShouldContinuePipeline = false
                }

                ResultText += "\n🛑 AUTO: Đã dừng quy trình tự động\n";
            }
            else
            {
                // Chưa chạy → Bắt đầu
                _logger.Information("🚀 AUTO: User clicked AUTO button");
                IsAutoRunning = true;
                IsAutoEnabled = true;
                ShouldContinuePipeline = true;

                ResultText = "🚀 AUTO: Bắt đầu quy trình tự động\n\n";

                // Kiểm tra trạng thái nút để quyết định bắt đầu từ bước nào
                if (SheetToggleButtonText == "Chờ Đăng")
                {
                    // Nút = "Chờ Đăng" → Đã có footage → Bỏ qua BƯỚC 1, chạy từ BƯỚC 2 (Tạo SRT)
                    _logger.Information("🔄 AUTO: Detected 'Chờ Đăng' button → Skipping download, starting from 'Tạo SRT'");
                    ResultText += "ℹ️ Phát hiện quy trình đang dở (Đang Dựng)\n";
                    ResultText += "📋 Bỏ qua tải footage, bắt đầu từ bước 'Tạo SRT'...\n\n";

                    // Trigger CreateSrt command
                    if (CreateSrtCommand.CanExecute(null))
                    {
                        await CreateSrtAsync();
                    }
                    else
                    {
                        _logger.Warning("⚠️ AUTO: Cannot execute CreateSrt command");
                        ResultText += "⚠️ Không thể tạo SRT. Kiểm tra cấu hình.\n";
                        IsAutoRunning = false;
                        IsAutoEnabled = false;
                    }
                }
                else
                {
                    // Nút = "Tải footage" → Chưa có footage → Bắt đầu từ BƯỚC 1
                    _logger.Information("🔄 AUTO: Starting from first step (Sheet Toggle)");
                    ResultText += "📋 Bước 1: Tìm và tải file từ Google Sheets...\n";

                    if (SheetToggleCommand.CanExecute(null))
                    {
                        await SheetToggleAsync();
                    }
                    else
                    {
                        _logger.Warning("⚠️ AUTO: Cannot execute SheetToggle command");
                        ResultText += "⚠️ Không thể thực hiện bước 1. Kiểm tra cấu hình.\n";
                        IsAutoRunning = false;
                        IsAutoEnabled = false;
                    }
                }
            }
        }

        [RelayCommand(CanExecute = nameof(CanCreateSrt), AllowConcurrentExecutions = true)]
        private async Task CreateSrtAsync()
        {
            // Nếu đang xử lý → Dừng
            if (IsCreatingSrt)
            {
                _logger.Information("🛑 SRT TAB: User clicked STOP on Create SRT");
                
                // Cancel cả 2 token (vì CreateSrt có thể gọi StartAsync bên trong)
                _createSrtCancellationTokenSource?.Cancel();
                _cancellationTokenSource?.Cancel();

                // Stop web AI nếu đang chạy
                try
                {
                    await _geminiService.TryAbortGenerationAsync();
                    _logger.Warning("✅ SRT TAB: Web AI stopped");
                }
                catch (Exception ex)
                {
                    _logger.Warning(ex, "⚠️ SRT TAB: Error stopping web AI (may not be running)");
                }

                // Stop pipeline when user stops
                ShouldContinuePipeline = false;
                _logger.Information("🛑 Auto Pipeline: Stopped by user");

                ResultText += "⚠️ Đang hủy...\n";
                return;
            }

            // Nếu chưa xử lý → Bắt đầu
            try
            {
                _logger.Information("🚀 SRT TAB: User clicked 'Tạo SRT' button");

                // Chỉ set flag khi KHÔNG phải Auto mode
                if (!IsAutoRunning)
                {
                    IsCreatingSrt = true;
                    ResultText = "🚀 Đang tạo SRT từ MP3...\n";
                }

                // ONLY set pipeline flag if Auto is enabled
                // Don't auto-continue if user manually clicked the button
                if (IsAutoEnabled)
                {
                    ShouldContinuePipeline = true;
                    _logger.Information("🔄 Auto Pipeline: ShouldContinuePipeline = true (Auto mode)");
                }
                else
                {
                    ShouldContinuePipeline = false;
                    _logger.Information("🔄 Manual mode: ShouldContinuePipeline = false");
                }

                _createSrtCancellationTokenSource = new CancellationTokenSource();

                // Validate thư mục SRT
                var srtDirectory = SrtDirectory;
                _logger.Information("🔍 CREATE SRT: Getting SRT directory: '{SrtDirectory}'", srtDirectory);

                if (string.IsNullOrWhiteSpace(srtDirectory) || !Directory.Exists(srtDirectory))
                {
                    ResultText = "❌ Thư mục SRT không hợp lệ!\n";
                    _logger.Error("SRT directory invalid: {SrtDirectory}", srtDirectory);
                    return;
                }

                // Validate download directory
                if (string.IsNullOrWhiteSpace(DownloadDirectory) || !Directory.Exists(DownloadDirectory))
                {
                    ResultText = $"❌ Thư mục tải không tồn tại: {DownloadDirectory}\n";
                    _logger.Error("Download directory invalid: {Dir}", DownloadDirectory);
                    return;
                }

                ResultText += "📁 Thư mục SRT: " + srtDirectory + "\n";
                ResultText += "📁 Thư mục tải: " + DownloadDirectory + "\n\n";

                // BƯỚC 1: Tìm file MP3 mới nhất
                ResultText += "📁 BƯỚC 1: Tìm file MP3 mới nhất\n";
                var mp3File = await FindLatestMp3Async(DownloadDirectory);

                if (string.IsNullOrEmpty(mp3File))
                {
                    ResultText += "❌ Không tìm thấy file MP3 trong thư mục tải!\n";
                    return;
                }

                ResultText += $"✅ MP3: {Path.GetFileName(mp3File)}\n";

                // BƯỚC 2: Kiểm tra file SRT đã tồn tại chưa
                ResultText += "\n🔍 BƯỚC 2: Kiểm tra file SRT\n";
                var mp3FileName = Path.GetFileNameWithoutExtension(mp3File);
                var srtFilePath = Path.Combine(srtDirectory, mp3FileName + ".srt");

                if (File.Exists(srtFilePath))
                {
                    ResultText += $"✅ File SRT đã tồn tại: {Path.GetFileName(srtFilePath)}\n";
                    ResultText += "⏭️ Bỏ qua việc tạo SRT mới\n";
                    _logger.Information("SRT file already exists: {Path}", srtFilePath);
                }
                else
                {
                    ResultText += "📝 File SRT chưa tồn tại, tiếp tục tạo mới...\n";

                    // BƯỚC 3: Dọn dẹp thư mục SRT
                    ResultText += "\n🧹 BƯỚC 3: Dọn dẹp thư mục SRT\n";
                    await CleanupSrtDirectoryAsync(srtDirectory);

                    // BƯỚC 4: Chuyển MP3 thành SRT
                    ResultText += "\n🎵 BƯỚC 4: Chuyển MP3 thành SRT\n";
                    await ConvertMp3ToSrtAsync(mp3File, srtDirectory);

                    ResultText += "\n✅ Hoàn thành! 🎉\n";
                    _logger.Information("✅ SRT TAB: Create SRT completed successfully");
                }

                // Refresh lại danh sách file
                await FindLatestSrtFileAsync();

                // BƯỚC 5: Dịch SRT nếu chọn "Tiếng Việt"
                if (SelectedSrtLanguage == "Tiếng Việt")
                {
                    _logger.Information("🌐 SRT Language: Tiếng Việt selected - Auto translating...");
                    ResultText += "\n🌐 BƯỚC 5: Dịch SRT sang Tiếng Việt\n";
                    await Task.Delay(500); // Small delay for UI update

                    // Trigger translate (gọi StartAsync - logic dịch SRT)
                    if (StartCommand.CanExecute(null))
                    {
                        try
                        {
                            await StartAsync();
                        }
                        catch (Exception ex)
                        {
                            _logger.Error(ex, "❌ Error during auto-translation");
                            ResultText += $"❌ Lỗi dịch SRT: {ex.Message}\n";
                        }
                    }
                    else
                    {
                        _logger.Warning("⚠️ Cannot translate SRT - StartCommand not available");
                        ResultText += "⚠️ Không thể dịch SRT. Kiểm tra cấu hình.\n";
                    }
                }
                else
                {
                    _logger.Information("🌐 SRT Language: Nguyên gốc - Skip translation");
                }

                // Auto Pipeline: Trigger next button (Dịch SRT) if Auto is enabled (old logic - keep for backward compat)
                if (IsAutoEnabled && ShouldContinuePipeline && SelectedSrtLanguage != "Tiếng Việt")
                {
                    _logger.Information("🔄 Auto Pipeline: Triggering 'Dịch SRT' after Create SRT completed");
                    ResultText += "\n🔄 Auto: Chuyển sang bước tiếp theo (Dịch SRT)...\n";
                    await Task.Delay(500); // Small delay for UI update

                    // Trigger Start command (Dịch SRT)
                    if (StartCommand.CanExecute(null))
                    {
                        try
                        {
                            await StartAsync();
                        }
                        catch (Exception ex)
                        {
                            _logger.Error(ex, "❌ Auto Pipeline: Error during translation");
                            ResultText += $"❌ Auto: Lỗi dịch SRT: {ex.Message}\n";
                            ShouldContinuePipeline = false;
                        }
                    }
                    else
                    {
                        _logger.Warning("⚠️ Auto Pipeline: Cannot execute Start command");
                        ResultText += "⚠️ Auto: Không thể dịch SRT. Kiểm tra cấu hình.\n";
                        ShouldContinuePipeline = false;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                _logger.Information("ℹ️ SRT TAB: Create SRT canceled by user");
                ResultText += "\n⚠️ Đã dừng bởi người dùng\n";

                // DỪNG pipeline nếu đang chạy Auto
                if (IsAutoEnabled)
                {
                    _logger.Error("❌ Auto Pipeline: CreateSrt canceled - STOPPING");
                    ResultText += "❌ Auto: DỪNG do người dùng hủy\n";
                    ShouldContinuePipeline = false;
                }
            }
            catch (Exception ex)
            {
                ResultText += $"\n❌ Lỗi: {ex.Message}\n";
                _logger.Error(ex, "Error in CreateSrtAsync");

                // DỪNG pipeline nếu đang chạy Auto
                if (IsAutoEnabled)
                {
                    _logger.Error("❌ Auto Pipeline: CreateSrt failed - STOPPING");
                    ResultText += "❌ Auto: DỪNG do lỗi tạo SRT\n";
                    ShouldContinuePipeline = false;
                }
            }
            finally
            {
                // Chỉ reset flag khi KHÔNG phải Auto mode
                if (!IsAutoRunning)
                {
                    IsCreatingSrt = false;
                }

                _createSrtCancellationTokenSource?.Dispose();
                _createSrtCancellationTokenSource = null;

                // Reset auto button nếu đang chạy auto và bị dừng
                if (IsAutoRunning && !ShouldContinuePipeline)
                {
                    _logger.Information("🔄 AUTO: CreateSrt stopped, resetting auto button");
                    IsAutoRunning = false;
                    IsAutoEnabled = false;
                }
            }
        }

        private bool CanCreateSrt()
        {
            return true; // Luôn cho phép (để có thể dừng khi đang chạy)
        }

        [RelayCommand(CanExecute = nameof(CanStart), AllowConcurrentExecutions = true)]
        private async Task StartAsync()
        {
            // Nếu đang xử lý → Dừng lại
            if (IsProcessing)
            {
                _logger.Warning("🛑🛑🛑 [SRT TAB - STOP] User clicked STOP button - Bắt đầu dừng quy trình");

                // BƯỚC 1: Dừng Chrome AI TRƯỚC (click nút Stop trên web)
                _logger.Warning("🛑 [SRT TAB - STOP] Step 1: Stop web AI generation FIRST");
                try
                {
                    await _geminiService.TryAbortGenerationAsync();
                    _logger.Warning("✅ [SRT TAB - STOP] Web AI stopped successfully");
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "❌ [SRT TAB - STOP] Error stopping web AI");
                }
                ResultText += "\n🛑 ĐANG DỪNG QUY TRÌNH...\n";
                ResultText += "⚠️ Đã dừng Chrome AI\n";

                // BƯỚC 2: Cancel CancellationToken (dừng polling GetResponse + MCP)
                _logger.Warning("🛑 [SRT TAB - STOP] Step 2: Cancelling CancellationTokenSource");
                _cancellationTokenSource?.Cancel();
                ResultText += "⚠️ Đã hủy các task đang chờ\n";

                // BƯỚC 3: Set IsProcessing = false
                _logger.Warning("🛑 [SRT TAB - STOP] Step 3: Setting IsProcessing = false");
                IsProcessing = false;

                // BƯỚC 4: Stop pipeline
                ShouldContinuePipeline = false;
                _logger.Warning("🛑 [SRT TAB - STOP] Step 4: Set ShouldContinuePipeline = false");
                
                // Lưu ý: KHÔNG đóng browser - giữ lại để dùng cho lần dịch tiếp theo
                _logger.Information("ℹ️ [SRT TAB - STOP] Browser kept open for next translation");

                ResultText += "✅ Đã dừng quy trình dịch SRT\n";
                _logger.Warning("✅ [SRT TAB - STOP] Tất cả bước dừng hoàn tất");

                return;
            }

            // Nếu chưa xử lý → Bắt đầu
            // Flag để track xem có thực sự dịch SRT không (để biết có cần đóng browser)
            bool actuallyTranslated = false;

            try
            {
                _logger.Information("🚀 SRT TAB: Starting automation process");

                // Chỉ set flag khi KHÔNG phải Auto mode
                if (!IsAutoRunning)
                {
                    IsProcessing = true;
                    ProgressPercentage = 0;
                    ProgressText = "0%";
                    ResultText = "🔍 Đang tìm file SRT...\n";
                }
                else
                {
                    ProgressPercentage = 0;
                    ProgressText = "0%";
                }

                // ONLY set pipeline flag if Auto is enabled
                // Don't auto-continue if user manually clicked the button
                if (IsAutoEnabled)
                {
                    ShouldContinuePipeline = true;
                    _logger.Information("🔄 Auto Pipeline: ShouldContinuePipeline = true (Auto mode)");
                }
                else
                {
                    ShouldContinuePipeline = false;
                    _logger.Information("🔄 Manual mode: ShouldContinuePipeline = false");
                }

                _cancellationTokenSource = new CancellationTokenSource();

                // ========================================
                // PRODUCTION: DỊCH SRT THẬT
                // ========================================

                // BƯỚC 0: Tự động tìm file SRT mới nhất
                await FindLatestSrtFileAsync();

                // BƯỚC 1: Validate inputs
                if (string.IsNullOrWhiteSpace(LatestSrtFile) || !File.Exists(LatestSrtFile))
                {
                    ResultText += "❌ Không tìm thấy file SRT\n";
                    MessageBox.Show("Không tìm thấy file SRT trong srtDirectory", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Check selected mode
                if (SelectedMode == "Khớp tiếng Việt (Coming soon)")
                {
                    ResultText += "ℹ️ Tính năng đang phát triển\n";
                    MessageBox.Show("Tính năng 'Khớp tiếng Việt' đang được phát triển", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // BƯỚC 2: Kiểm tra thư mục SRT
                ResultText += "⚙️ Đang xử lý...\n";
                string srtDirectory = SrtDirectory ?? string.Empty;
                
                // Validate srtDirectory
                if (string.IsNullOrWhiteSpace(srtDirectory) || !Directory.Exists(srtDirectory))
                {
                    ResultText += "❌ Thư mục SRT không hợp lệ!\n";
                    ResultText += "💡 Vui lòng cấu hình 'Thư mục SRT' trong Cài đặt → GroupBox 'Khác'\n";
                    _logger.Error("❌ SRT srtDirectory invalid or not set: '{Workspace}'", srtDirectory);
                    MessageBox.Show("Thư mục SRT không hợp lệ! Vui lòng cấu hình trong Cài đặt.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                
                _logger.Information("✅ TRANSLATE: Using SRT srtDirectory directory: '{Workspace}'", srtDirectory);

                // ✅ BƯỚC 2.1: ƯU TIÊN KIỂM TRA FILE FINAL vi-xxx.srt TRƯỚC TIÊN
                // Nếu file này đã tồn tại → Không cần làm gì cả!
                string latestSrtFileName = Path.GetFileName(LatestSrtFile);

                // ✅ QUAN TRỌNG: Nếu file đã có prefix "vi-", bỏ prefix trước khi thêm lại
                // Tránh trường hợp vi-vi-xxx.srt
                if (latestSrtFileName.StartsWith("vi-"))
                {
                    latestSrtFileName = latestSrtFileName.Substring(3); // Bỏ "vi-"
                    _logger.Warning("⚠️ SRT TAB: LatestSrtFile has 'vi-' prefix, removing it: {File}", latestSrtFileName);
                }

                string finalFileName = $"vi-{latestSrtFileName}";
                string finalFilePath = Path.Combine(srtDirectory, finalFileName);

                ResultText += $"🔍 Kiểm tra file đã dịch: {finalFileName}...\n";
                if (File.Exists(finalFilePath))
                {
                    ResultText += "✅ File đã được dịch hoàn chỉnh!\n";
                    ResultText += $"📄 File: {finalFilePath}\n";
                    ResultText += "💡 Không cần dịch lại.\n";
                    _logger.Information("✅ SRT TAB: {FileName} already exists, skip translation", finalFileName);

                    // ✅ KHÔNG RETURN - Tiếp tục quy trình AUTO nếu đang chạy
                    // Nhảy đến phần trigger CapCut ở cuối method
                    goto TriggerNextStep;
                }
                ResultText += "ℹ️ File chưa tồn tại, tiếp tục kiểm tra Part...\n\n";

                // BƯỚC 3: Ưu tiên tìm file Part có sẵn
                ResultText += "🔍 Đang tìm file Part có sẵn...\n";
                var (existingParts, alreadyTranslated) = FindExistingPartsAndTranslations(srtDirectory);

                List<string> partFiles;
                List<string> partsToTranslate;

                if (existingParts.Count > 0)
                {
                    // Tìm thấy Part có sẵn → Dùng luôn
                    partFiles = existingParts;
                    ResultText += $"✅ Tìm thấy {partFiles.Count} file Part có sẵn, bỏ qua bước chia\n";

                    // ✅ SỬ DỤNG KẾT QUẢ TỪ FindExistingPartsAndTranslations
                    // alreadyTranslated đã chứa danh sách Part{i}-vi.srt

                    if (alreadyTranslated.Count == partFiles.Count)
                    {
                        // Tất cả đã dịch nhưng chưa ghép
                        ResultText += "✅ Tất cả Part đã dịch, chưa ghép file\n";
                        ResultText += $"💡 Đang ghép thành {finalFileName}...\n";
                        _logger.Information("✅ SRT TAB: All parts translated, merging to {FileName}", finalFileName);

                        // Ghép luôn thành vi-xxx.srt
                        _srtSplitter.MergeTranslatedParts(alreadyTranslated, finalFilePath);

                        ResultText += $"✅ Đã ghép thành file: {finalFileName}\n";
                        ResultText += $"🎉 Hoàn thành! File đã lưu tại: {finalFilePath}\n";
                        _logger.Information("✅ SRT TAB: Merged to {FileName} successfully", finalFileName);

                        // ✅ KHÔNG RETURN - Tiếp tục quy trình AUTO nếu đang chạy
                        goto TriggerNextStep;
                    }
                    else if (alreadyTranslated.Count > 0)
                    {
                        // Dịch một phần
                        ResultText += $"ℹ️ Đã dịch {alreadyTranslated.Count}/{partFiles.Count} Part\n";
                        ResultText += $"📋 Sẽ dịch {partFiles.Count - alreadyTranslated.Count} Part còn lại:\n";

                        // Tìm các Part chưa dịch
                        partsToTranslate = new List<string>();
                        for (int i = 0; i < partFiles.Count; i++)
                        {
                            string translatedFile = Path.Combine(srtDirectory, $"vi-Part{i + 1}.srt");
                            if (!File.Exists(translatedFile))
                            {
                                partsToTranslate.Add(partFiles[i]);
                                ResultText += $"   - {Path.GetFileName(partFiles[i])}\n";
                            }
                        }
                        ResultText += "\n";
                        _logger.Information("✅ SRT TAB: {Translated}/{Total} parts already done, will translate {Remaining} parts",
                            alreadyTranslated.Count, partFiles.Count, partsToTranslate.Count);
                    }
                    else
                    {
                        // Chưa dịch Part nào
                        partsToTranslate = partFiles;
                        ResultText += $"📋 Danh sách Part:\n";
                        foreach (var part in partFiles)
                        {
                            ResultText += $"   - {Path.GetFileName(part)}\n";
                        }
                        ResultText += "\n";
                        _logger.Information("✅ SRT TAB: Using {Count} existing Part files", partFiles.Count);
                    }
                }
                else
                {
                    // Không có Part → Kiểm tra file gốc
                    ResultText += "ℹ️ Không tìm thấy file Part, kiểm tra file gốc...\n";

                    int subtitleCount = _srtSplitter.CountSubtitles(LatestSrtFile);
                    ResultText += $"📊 File có {subtitleCount} subtitle entries\n";
                    _logger.Information("📊 SRT TAB: File has {Count} subtitles", subtitleCount);

                    bool needsSplit = _srtSplitter.NeedsSplitting(LatestSrtFile);

                    if (needsSplit)
                    {
                        ResultText += $"⚠️ File có > 110 subtitles, cần chia thành các Part\n";
                        ResultText += "✂️ Đang chia file SRT thông minh...\n";
                        _logger.Information("✂️ SRT TAB: Splitting file into parts");

                        // Chia file
                        partFiles = _srtSplitter.SplitSrtFile(LatestSrtFile, srtDirectory);
                        partsToTranslate = partFiles;
                        ResultText += $"✅ Đã chia thành {partFiles.Count} Part\n\n";
                    }
                    else
                    {
                        // File nhỏ, dịch trực tiếp (không chia)
                        partFiles = new List<string>();
                        partsToTranslate = new List<string>();
                    }
                }

                // BƯỚC 3.5: ❌ XÓA - KHÔNG load basePrompt nữa, để Orchestrator tự load
                // SrtTabViewModel CHỈ tạo requirement thuần túy, không ghép basePrompt
                // Orchestrator sẽ tự đọc file prompt và ghép với requirement
                _logger.Information("📄 SRT TAB: Will let Orchestrator load system prompt from file");
                ResultText += "📄 Orchestrator sẽ tự load prompt từ file\n";

                // BƯỚC 3.6: KHỞI TẠO BROWSER + CHỌN MODEL TRƯỚC KHI BẮT ĐẦU DỊCH
                _logger.Information("🎯 SRT TAB: Initializing browser and selecting model BEFORE translation...");

                // Validate và khởi tạo browser
                if (!await ValidateAndPrepareWebsiteAsync())
                {
                    throw new InvalidOperationException("Validation failed - Chưa chọn website hoặc model");
                }

                var targetUrl = SelectedWebsite?.Url ?? "https://gemini.google.com/app";

                // Khởi tạo browser nếu chưa có
                if (!_geminiService.IsInitialized)
                {
                    ResultText += "🌐 Đang khởi tạo browser...\n";
                    _logger.Information("🚀 SRT TAB: Initializing browser for {Website}...", SelectedWebsite?.Name ?? "Gemini");

                    bool initSuccess = await _geminiService.InitializeAsync(
                        browser: "chrome",
                        showBrowser: ShowBrowser,
                        initialUrl: targetUrl,
                        cancellationToken: _cancellationTokenSource?.Token ?? default
                    );

                    if (!initSuccess)
                    {
                        throw new InvalidOperationException("Failed to initialize browser");
                    }

                    ResultText += $"✅ Browser đã sẵn sàng ({SelectedWebsite?.Name})\n";
                    _logger.Information("✅ SRT TAB: Browser initialized successfully");

                    // Chọn model sau khi browser khởi tạo
                    _logger.Information("🎯 SRT TAB: Selecting model after browser initialization...");
                    if (!await SelectModelOnceAsync())
                    {
                        _logger.Warning("⚠️ SRT TAB: Failed to select model, but continuing...");
                    }
                }
                else
                {
                    ResultText += $"✅ Sử dụng browser đã khởi tạo ({SelectedWebsite?.Name})\n";
                    _logger.Information("✅ SRT TAB: Browser already initialized, reusing (skip model selection)");
                    // Tối ưu: KHÔNG chọn lại model nếu browser đã sẵn sàng
                    // Model đã được chọn khi khởi tạo browser lần đầu
                }

                // BƯỚC 4: Xử lý dịch
                if (partsToTranslate.Count > 0)
                {
                    // Có Part cần dịch → Dịch từng Part tuần tự
                    ResultText += $"\n🚀 Bắt đầu dịch {partsToTranslate.Count} Part...\n\n";
                    string baseFileName = Path.GetFileNameWithoutExtension(LatestSrtFile);
                    var newlyTranslatedParts = new List<string>();

                    for (int i = 0; i < partsToTranslate.Count; i++)
                    {
                        string partFile = partsToTranslate[i];
                        string partName = Path.GetFileName(partFile);

                        // Tìm số thứ tự của Part này trong danh sách partFiles
                        int partIndex = partFiles.IndexOf(partFile) + 1;

                        ResultText += $"📤 Đang dịch {partName} ({i + 1}/{partsToTranslate.Count})...\n";
                        _logger.Information("📤 SRT TAB: Translating {Part} ({Current}/{Total})", partName, i + 1, partsToTranslate.Count);

                        // 🔍 LOG CHI TIẾT: Thông tin Part đang dịch
                        _logger.Information("🔍 PART INFO: PartFile = {PartFile}", partFile);
                        _logger.Information("🔍 PART INFO: PartIndex in partFiles = {Index}/{Total}", partIndex, partFiles.Count);
                        _logger.Information("🔍 PART INFO: Expected output = vi-{PartName}", partName);

                        // ✅ OPTION 1: CHỈ tạo requirement thuần túy (KHÔNG ghép basePrompt)
                        // Orchestrator sẽ tự đọc file prompt và ghép
                        string requirement = GetRequirementByMode(SelectedMode, partFile);

                        // 🔍 LOG CHI TIẾT: Kiểm tra requirement có đúng file không
                        _logger.Information("🔍 REQUIREMENT: {Requirement}", requirement);
                        var reqFileMatch = System.Text.RegularExpressions.Regex.Match(requirement, @"Part\d+\.srt");
                        if (reqFileMatch.Success)
                        {
                            _logger.Information("🔍 REQUIREMENT FILE: {File}", reqFileMatch.Value);
                            if (reqFileMatch.Value != partName)
                            {
                                _logger.Error("❌ BUG: Requirement chứa {Wrong} nhưng đang dịch {Correct}!",
                                    reqFileMatch.Value, partName);
                            }
                        }

                        // ✅ FIX DUPLICATE: CHỈ gửi requirement (KHÔNG ghép basePrompt)
                        string finalPrompt = requirement;

                        // 🔍 LOG DEBUG
                        _logger.Information("🔍 FIX DUPLICATE: Sending ONLY requirement (not appending basePrompt)");
                        _logger.Information("🔍 FIX DUPLICATE: requirement length = {Length}", requirement?.Length ?? 0);
                        _logger.Information("🔍 FIX DUPLICATE: finalPrompt = requirement = {Length} chars", finalPrompt.Length);
                        _logger.Information("🔍 FIX DUPLICATE: finalPrompt preview: {Preview}", finalPrompt.Substring(0, Math.Min(150, finalPrompt.Length)));

                        // Dịch Part này với retry logic (2 lần thử)
                        int translateRetry = 0;
                        int maxTranslateRetries = 1; // ← SỬA: 1 lần retry = 2 lần thử tổng cộng
                        bool translateSuccess = false;

                        while (!translateSuccess && translateRetry <= maxTranslateRetries)
                        {
                            // ✅ KIỂM TRA CANCELLATION NGAY ĐẦU VÒNG WHILE (BƯỚC 4)
                            _cancellationTokenSource?.Token.ThrowIfCancellationRequested();

                            try
                            {
                                if (translateRetry > 0)
                                {
                                    ResultText += $"🔄 Retry lần {translateRetry} cho {partName}...\n";
                                    _logger.Warning("🔄 SRT TAB: Retry #{Retry} for part {Part}", translateRetry, partName);
                                }

                                await ProcessWithGeminiTabLogicAsync(finalPrompt);
                                translateSuccess = true; // Thành công
                                actuallyTranslated = true; // Đã thực sự dịch SRT
                            }
                            catch (OperationCanceledException)
                            {
                                _logger.Warning("🛑 SRT TAB: Cancelled during retry for {Part}", partName);
                                throw; // Re-throw để thoát ngay
                            }
                            catch (InvalidOperationException ex)
                            {
                                translateRetry++;
                                if (translateRetry > maxTranslateRetries)
                                {
                                    // ❌ Hết 2 lần thử → Báo lỗi rõ ràng thay vì kiểm tra file
                                    ResultText += $"❌ Dịch {partName} có lỗi: {ex.Message}\n";
                                    _logger.Error("❌ SRT TAB: Part {Part} failed after {Retries} tries: {Error}", 
                                        partName, maxTranslateRetries + 1, ex.Message);
                                    
                                    // ✅ ĐÁNH DẤU PART NÀY FAILED, KHÔNG KIỂM TRA FILE
                                    translateSuccess = false;
                                    break; // Bỏ qua Part này, tiếp tục Part tiếp theo
                                }

                                ResultText += $"⚠️ Lỗi xử lý {partName}: {ex.Message}, thử lại...\n";
                                _logger.Warning("⚠️ SRT TAB: Error processing part (retry {Retry}/{Max}): {Error}", 
                                    translateRetry, maxTranslateRetries, ex.Message);
                                await Task.Delay(2000, _cancellationTokenSource?.Token ?? default); // Đợi 2s trước khi retry

                                // ✅ KIỂM TRA SAU DELAY
                                _cancellationTokenSource?.Token.ThrowIfCancellationRequested();
                            }
                            catch (TimeoutException)
                            {
                                translateRetry++;
                                if (translateRetry > maxTranslateRetries)
                                {
                                    // ❌ Hết 2 lần thử → Bỏ qua, sẽ xử lý ở BƯỚC 5
                                    ResultText += $"⚠️ {partName} timeout sau 2 lần thử, sẽ xử lý lại sau\n";
                                    _logger.Warning("⚠️ SRT TAB: Part timeout after 2 tries, will retry in STEP 5");
                                    break; // ← KHÔNG THROW, chỉ break
                                }

                                ResultText += $"⚠️ Timeout, đợi 2s rồi thử lại...\n";
                                await Task.Delay(2000, _cancellationTokenSource?.Token ?? default);

                                // ✅ KIỂM TRA SAU DELAY
                                _cancellationTokenSource?.Token.ThrowIfCancellationRequested();
                            }
                        }

                        // ✅ CHỈ KIỂM TRA FILE KHI translateSuccess = true
                        if (translateSuccess)
                        {
                            // AI tạo file vi-Part{i}.srt
                            string translatedFile = Path.Combine(srtDirectory, $"vi-{partName}");

                            // Đợi một chút để AI ghi file
                            await Task.Delay(1000, _cancellationTokenSource?.Token ?? default);

                            if (File.Exists(translatedFile))
                            {
                                newlyTranslatedParts.Add(translatedFile);
                                ResultText += $"✅ {partName} hoàn thành - File đã được tạo: {Path.GetFileName(translatedFile)}\n";
                                _logger.Information("✅ SRT TAB: Translated file created: {File}", Path.GetFileName(translatedFile));
                            }
                            else
                            {
                                ResultText += $"⚠️ {partName} hoàn thành nhưng không tìm thấy file {Path.GetFileName(translatedFile)}\n";
                                _logger.Warning("⚠️ SRT TAB: Translated file not found: {File}", translatedFile);
                            }
                        }
                        // ❌ Nếu translateSuccess = false → Đã báo lỗi ở trên rồi, không cần kiểm tra file

                        int progress = (int)((i + 1) * 100.0 / partsToTranslate.Count);
                        ProgressPercentage = progress;
                        ProgressText = $"{progress}%";
                        // ✅ BỎ HIỂN THỊ LOG TIẾN ĐỘ TRONG Ô LOG (chỉ hiển thị trên progress bar)
                        // ResultText += $"📊 Tiến độ: {progress}%\n\n";

                        _cancellationTokenSource?.Token.ThrowIfCancellationRequested();
                    }

                    // BƯỚC 5: Kiểm tra Part đầy đủ TRƯỚC KHI vào vòng lặp
                    _logger.Information("🔍 SRT TAB: STEP 5 - Checking translated parts before loop...");
                    ResultText += "\n🔍 Kiểm tra các Part đã dịch...\n";

                    var allTranslatedParts = new List<string>();
                    var missingParts = new List<string>();

                    for (int i = 1; i <= partFiles.Count; i++)
                    {
                        string translatedFile = Path.Combine(srtDirectory, $"vi-Part{i}.srt");
                        if (File.Exists(translatedFile))
                        {
                            allTranslatedParts.Add(translatedFile);
                            _logger.Information("✅ SRT TAB: Part {Index} exists: {File}", i, Path.GetFileName(translatedFile));
                        }
                        else
                        {
                            // Part này chưa dịch
                            string partFile = partFiles[i - 1];
                            missingParts.Add(partFile);
                            _logger.Warning("⚠️ SRT TAB: Part {Index} MISSING: {File}", i, Path.GetFileName(translatedFile));
                        }
                    }

                    _logger.Information("📊 SRT TAB: Summary: {Translated}/{Total} translated, {Missing} missing",
                        allTranslatedParts.Count, partFiles.Count, missingParts.Count);
                    ResultText += $"📊 Kết quả: {allTranslatedParts.Count}/{partFiles.Count} đã dịch, {missingParts.Count} còn thiếu\n";

                    if (missingParts.Count == 0)
                    {
                        // ✅ Tất cả Part đã dịch xong → HOÀN THÀNH
                        ResultText += "✅ Tất cả Part đã dịch hoàn thành!\n";
                        ResultText += "🔗 Đang ghép các Part đã dịch...\n";
                        _logger.Information("✅ SRT TAB: All {Count} parts translated successfully", partFiles.Count);

                        _srtSplitter.MergeTranslatedParts(allTranslatedParts, finalFilePath);

                        ResultText += $"✅ Đã ghép thành file: {finalFileName}\n";
                        ResultText += $"🎉 Hoàn thành! File đã lưu tại: {finalFilePath}\n";
                        _logger.Information("✅ SRT TAB: Merged to {FileName} successfully", finalFileName);
                    }
                    else
                    {
                        // ⚠️ CÒN PART CHƯA DỊCH → VÀO VÒNG LẶP
                        ResultText += $"\n⚠️ Phát hiện {missingParts.Count} Part chưa dịch, bắt đầu vòng lặp...\n";
                        _logger.Warning("⚠️ SRT TAB: Found {Count} missing parts, starting loop...", missingParts.Count);

                        int loopIteration = 0; // ← Đếm số lần lặp để debug
                        _logger.Information("🔄 SRT TAB: STEP 5 - Starting infinite loop");

                        while (true) // ← VÔ HẠN: Chỉ dừng khi hoàn thành
                        {
                            // ✅ KIỂM TRA #1: Đầu vòng lặp
                            _cancellationTokenSource?.Token.ThrowIfCancellationRequested();

                            loopIteration++;
                            _logger.Information("🔄 SRT TAB: Loop iteration #{Iteration} started", loopIteration);
                            ResultText += $"\n━━━ Vòng lặp #{loopIteration} ━━━\n";

                        // 🔄 LÀM MỚI TRANG (chỉ khi còn Part chưa dịch)
                        ResultText += "🔄 Bắt đầu cuộc trò chuyện mới (xóa lịch sử chat cũ)...\n";
                        _logger.Warning("🔄 SRT TAB: Loop #{Iteration} - Starting new chat to clear old context", loopIteration);

                        try
                        {
                            // ✅ KIỂM TRA #2: Trước khi start new chat
                            _cancellationTokenSource?.Token.ThrowIfCancellationRequested();

                            // Start new chat (navigate to target URL để tạo chat mới)
                            string newChatUrl = SelectedWebsite?.Url ?? "https://gemini.google.com/app";
                            await _geminiService.OpenGeminiAsync(newChatUrl);
                            await Task.Delay(3000, _cancellationTokenSource?.Token ?? default); // Đợi trang load

                            // ✅ KIỂM TRA #3: Sau Task.Delay
                            _cancellationTokenSource?.Token.ThrowIfCancellationRequested();

                            ResultText += "✅ Đã bắt đầu chat mới thành công!\n";
                            _logger.Information("✅ SRT TAB: Loop #{Iteration} - New chat started successfully", loopIteration);
                        }
                        catch (OperationCanceledException)
                        {
                            _logger.Warning("🛑 SRT TAB: Loop #{Iteration} - Cancelled while starting new chat", loopIteration);
                            throw; // Re-throw để thoát
                        }
                        catch (Exception ex)
                        {
                            ResultText += $"⚠️ Lỗi khi bắt đầu chat mới: {ex.Message}\n";
                            _logger.Error(ex, "❌ SRT TAB: Loop #{Iteration} - Error starting new chat", loopIteration);
                        }

                        // 🎯 CHỌN MODEL sẽ được thực hiện BÊN TRONG ProcessWithGeminiTabLogicAsync
                        // (sau khi browser đã khởi tạo hoặc reuse)
                        _logger.Information("ℹ️ SRT TAB: Loop #{Iteration} - Model selection will be done inside ProcessWithGeminiTabLogicAsync", loopIteration);

                        // ⚠️ BƯỚC 3: DỊCH CÁC PART CÒN THIẾU
                        {
                            // Dịch tiếp các Part còn thiếu (2 lần thử mỗi Part)
                            ResultText += $"🔄 Đang dịch tiếp {missingParts.Count} Part còn thiếu...\n\n";
                            _logger.Information("🔄 SRT TAB: Loop #{Iteration} - Translating {Count} missing parts...", loopIteration, missingParts.Count);

                            for (int i = 0; i < missingParts.Count; i++)
                            {
                                // ✅ KIỂM TRA #4: Đầu vòng for (dịch missing parts)
                                _cancellationTokenSource?.Token.ThrowIfCancellationRequested();

                                string partFile = missingParts[i];
                                string partName = Path.GetFileName(partFile);
                                int partIndex = partFiles.IndexOf(partFile) + 1;

                                ResultText += $"📤 Đang dịch {partName} ({i + 1}/{missingParts.Count})...\n";
                                _logger.Information("📤 SRT TAB: Translating missing part {Part} ({Current}/{Total})",
                                    partName, i + 1, missingParts.Count);

                                // ✅ FIX DUPLICATE: CHỈ tạo requirement thuần túy
                                string requirement = GetRequirementByMode(SelectedMode, partFile);

                                // ✅ FIX DUPLICATE: CHỈ gửi requirement (KHÔNG ghép basePrompt)
                                string finalPrompt = requirement;

                                // Dịch Part này với retry logic (2 lần thử → Làm mới trang → Lặp lại)
                                int translateRetry = 0;
                                int maxTranslateRetries = 1; // ← 1 retry = 2 lần thử
                                bool translateSuccess = false;

                                while (!translateSuccess && translateRetry <= maxTranslateRetries)
                                {
                                    // ✅ KIỂM TRA #5: Đầu vòng while retry
                                    _cancellationTokenSource?.Token.ThrowIfCancellationRequested();

                                    try
                                    {
                                        if (translateRetry > 0)
                                        {
                                            ResultText += $"🔄 Retry lần {translateRetry} cho {partName}...\n";
                                            _logger.Warning("🔄 SRT TAB: Retry #{Retry} for missing part {Part}", translateRetry, partName);
                                        }

                                        await ProcessWithGeminiTabLogicAsync(finalPrompt);
                                        translateSuccess = true;
                                    }
                                    catch (OperationCanceledException)
                                    {
                                        _logger.Warning("🛑 SRT TAB: Cancelled while translating {Part}", partName);
                                        throw; // Re-throw để thoát
                                    }
                                    catch (InvalidOperationException ex)
                                    {
                                        translateRetry++;
                                        if (translateRetry > maxTranslateRetries)
                                        {
                                            // ❌ Hết 2 lần thử → Bỏ qua Part này, tiếp tục Part tiếp theo
                                            ResultText += $"⚠️ {partName} lỗi sau 2 lần thử, bỏ qua\n";
                                            _logger.Warning("⚠️ SRT TAB: Part {Part} failed after 2 tries, skipping", partName);
                                            break; // Thoát vòng while, tiếp tục Part tiếp theo
                                        }

                                        ResultText += $"❌ Lỗi xử lý {partName}: {ex.Message}\n";
                                        _logger.Warning("⚠️ SRT TAB: Error processing part: {Error}", ex.Message);
                                        await Task.Delay(2000, _cancellationTokenSource?.Token ?? default);

                                        // ✅ KIỂM TRA #6: Sau Task.Delay
                                        _cancellationTokenSource?.Token.ThrowIfCancellationRequested();
                                    }
                                    catch (TimeoutException)
                                    {
                                        translateRetry++;
                                        if (translateRetry > maxTranslateRetries)
                                        {
                                            // ❌ Hết 2 lần thử → Bỏ qua Part này, tiếp tục Part tiếp theo
                                            ResultText += $"⚠️ {partName} timeout sau 2 lần thử, bỏ qua\n";
                                            _logger.Warning("⚠️ SRT TAB: Part {Part} timeout after 2 tries, skipping", partName);
                                            break; // Thoát vòng while, tiếp tục Part tiếp theo
                                        }

                                        ResultText += $"⚠️ Timeout, đợi 2s rồi thử lại...\n";
                                        await Task.Delay(2000, _cancellationTokenSource?.Token ?? default);

                                        // ✅ KIỂM TRA #7: Sau Task.Delay
                                        _cancellationTokenSource?.Token.ThrowIfCancellationRequested();
                                    }
                                }

                                // ✅ CHỈ KIỂM TRA FILE KHI translateSuccess = true
                                if (translateSuccess)
                                {
                                    // AI tạo file vi-Part{i}.srt
                                    string translatedFile = Path.Combine(srtDirectory, $"vi-{partName}");

                                    await Task.Delay(1000, _cancellationTokenSource?.Token ?? default);

                                    // ✅ KIỂM TRA #8: Sau Task.Delay
                                    _cancellationTokenSource?.Token.ThrowIfCancellationRequested();

                                    if (File.Exists(translatedFile))
                                    {
                                        ResultText += $"✅ {partName} hoàn thành - File đã được tạo: {Path.GetFileName(translatedFile)}\n";
                                        _logger.Information("✅ SRT TAB: Missing part translated: {File}", Path.GetFileName(translatedFile));
                                    }
                                    else
                                    {
                                        ResultText += $"⚠️ {partName} hoàn thành nhưng không tìm thấy file {Path.GetFileName(translatedFile)}\n";
                                        _logger.Warning("⚠️ SRT TAB: Missing part translation failed: {File}", translatedFile);
                                    }
                                }
                                // ❌ Nếu translateSuccess = false → Đã báo lỗi ở trên rồi, không cần kiểm tra file
                            }

                            ResultText += $"\n🔄 Kiểm tra lại sau khi dịch thêm {missingParts.Count} Part...\n";
                        }

                        // ✅ BƯỚC 4: KIỂM TRA LẠI SAU KHI DỊCH (Ở CUỐI VÒNG LẶP)
                        _logger.Information("🔍 SRT TAB: Loop #{Iteration} - Checking translated parts after translation...", loopIteration);
                        ResultText += "🔍 Kiểm tra các Part đã dịch...\n";

                        allTranslatedParts.Clear();
                        missingParts.Clear();

                        for (int i = 1; i <= partFiles.Count; i++)
                        {
                            string translatedFile = Path.Combine(srtDirectory, $"vi-Part{i}.srt");
                            if (File.Exists(translatedFile))
                            {
                                allTranslatedParts.Add(translatedFile);
                                _logger.Information("✅ SRT TAB: Loop #{Iteration} - Part {Index} exists: {File}", loopIteration, i, Path.GetFileName(translatedFile));
                            }
                            else
                            {
                                // Part này chưa dịch
                                string partFile = partFiles[i - 1];
                                missingParts.Add(partFile);
                                _logger.Warning("⚠️ SRT TAB: Loop #{Iteration} - Part {Index} MISSING: {File}", loopIteration, i, Path.GetFileName(translatedFile));
                            }
                        }

                        _logger.Information("📊 SRT TAB: Loop #{Iteration} - Summary: {Translated}/{Total} translated, {Missing} missing",
                            loopIteration, allTranslatedParts.Count, partFiles.Count, missingParts.Count);
                        ResultText += $"📊 Kết quả: {allTranslatedParts.Count}/{partFiles.Count} đã dịch, {missingParts.Count} còn thiếu\n";

                        if (missingParts.Count == 0)
                        {
                            // ✅ Tất cả Part đã dịch xong → HOÀN THÀNH
                            ResultText += "✅ Tất cả Part đã dịch hoàn thành!\n";
                            ResultText += "🔗 Đang ghép các Part đã dịch...\n";
                            _logger.Information("✅ SRT TAB: All {Count} parts translated successfully", partFiles.Count);

                            _srtSplitter.MergeTranslatedParts(allTranslatedParts, finalFilePath);

                            ResultText += $"✅ Đã ghép thành file: {finalFileName}\n";
                            ResultText += $"🎉 Hoàn thành! File đã lưu tại: {finalFilePath}\n";
                            _logger.Information("✅ SRT TAB: Merged to {FileName} successfully", finalFileName);
                            break; // ← THOÁT VÒNG LẶP
                        }
                        else
                        {
                            // ⚠️ Còn Part chưa dịch → Tiếp tục vòng lặp
                            ResultText += $"⚠️ Còn {missingParts.Count} Part chưa dịch, tiếp tục vòng lặp...\n";
                            _logger.Warning("⚠️ SRT TAB: Loop #{Iteration} - Still {Count} missing parts, continue loop...", loopIteration, missingParts.Count);
                        }
                    }
                    }
                }
                else
                {
                    // File nhỏ, dịch trực tiếp
                    ResultText += "ℹ️ File ≤ 110 subtitles, dịch trực tiếp\n\n";

                    // ✅ FIX DUPLICATE: CHỈ tạo requirement thuần túy
                    string requirement = GetRequirementByMode(SelectedMode, LatestSrtFile);

                    ResultText += $"✅ Chế độ: {SelectedMode}\n";
                    ResultText += $"📁 File SRT: {Path.GetFileName(LatestSrtFile)}\n\n";

                    // ✅ FIX DUPLICATE: CHỈ gửi requirement (KHÔNG ghép basePrompt)
                    string finalPrompt = requirement;

                    ResultText += "🤖 Đang gửi prompt cho Gemini với MCP...\n";
                    _logger.Information("🤖 SRT TAB: Final prompt length: {Length}", finalPrompt.Length);

                    // Gọi logic tab Gemini với retry logic
                    ResultText += "⏳ Đang xử lý...\n";

                    int translateRetry = 0;
                    int maxTranslateRetries = 2;
                    bool translateSuccess = false;

                    while (!translateSuccess && translateRetry <= maxTranslateRetries)
                    {
                        try
                        {
                            if (translateRetry > 0)
                            {
                                ResultText += $"🔄 Retry lần {translateRetry}...\n";
                                _logger.Warning("🔄 SRT TAB: Retry #{Retry} for single file translation", translateRetry);
                            }

                            await ProcessWithGeminiTabLogicAsync(finalPrompt);
                            translateSuccess = true;
                        }
                        catch (InvalidOperationException ex)
                        {
                            translateRetry++;
                            if (translateRetry > maxTranslateRetries)
                            {
                                ResultText += $"❌ Lỗi xử lý: {ex.Message}\n";
                                _logger.Error("❌ SRT TAB: Failed after {Retries} retries: {Error}", maxTranslateRetries + 1, ex.Message);
                                throw;
                            }

                            ResultText += $"❌ Lỗi xử lý: {ex.Message}\n";
                            _logger.Warning("⚠️ SRT TAB: Error processing: {Error}", ex.Message);
                            await Task.Delay(2000, _cancellationTokenSource?.Token ?? default);
                        }
                        catch (TimeoutException)
                        {
                            translateRetry++;
                            if (translateRetry > maxTranslateRetries)
                            {
                                ResultText += $"❌ Thất bại sau {maxTranslateRetries + 1} lần thử (timeout)\n";
                                _logger.Error("❌ SRT TAB: Failed after {Retries} retries - timeout", maxTranslateRetries + 1);
                                throw;
                            }

                            ResultText += $"⚠️ Timeout, đợi 2s rồi thử lại...\n";
                            await Task.Delay(2000, _cancellationTokenSource?.Token ?? default);
                        }
                    }
                }

                ResultText += "✅ Hoàn thành dịch SRT!\n";
                _logger.Information("✅ SRT TAB: Translation completed");

            TriggerNextStep:
                // Auto Pipeline: Trigger CapCut project creation if Auto is enabled
                if (IsAutoEnabled && ShouldContinuePipeline)
                {
                    _logger.Information("🔄 Auto Pipeline: Triggering 'CapCut' after translation completed");
                    ResultText += "\n🔄 Auto: Chuyển sang bước tiếp theo (Tạo dự án CapCut)...\n";
                    await Task.Delay(500); // Small delay for UI update

                    // Trigger CapCut command - Gọi trực tiếp (UI đã disable nút khi AUTO chạy)
                    // CanExecute chỉ check checkbox, không check IsAutoRunning
                    if (CreateCapCutProjectCommand.CanExecute(null))
                    {
                        await CreateCapCutProjectAsync();

                        // Check if CapCut creation was successful
                        // If failed, stop the pipeline
                        if (!ResultText.Contains("✅ CAPCUT: Tạo dự án thành công"))
                        {
                            _logger.Error("❌ Auto Pipeline: CapCut creation failed - STOPPING");
                            ResultText += "❌ Auto: DỪNG do lỗi tạo dự án CapCut\n";
                            ShouldContinuePipeline = false;
                        }
                        else
                        {
                            _logger.Information("✅ Auto Pipeline: CapCut creation completed successfully");
                            ResultText += "\n✅ Auto: Hoàn thành toàn bộ quy trình!\n";

                            // Reset AUTO button sau khi hoàn thành toàn bộ quy trình
                            _logger.Information("🔄 AUTO: Pipeline completed successfully, resetting auto button");
                            IsAutoRunning = false;
                            IsAutoEnabled = false;
                            ShouldContinuePipeline = false;
                        }
                    }
                    else
                    {
                        _logger.Warning("⚠️ Auto Pipeline: Cannot execute CapCut command (no checkbox enabled)");
                        ResultText += "⚠️ Auto: Không thể tạo dự án CapCut. Vui lòng bật ít nhất 1 checkbox (Video/Audio/SRT).\n";
                        ShouldContinuePipeline = false;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                _logger.Information("ℹ️ SRT TAB: Operation canceled by user");
                ResultText += "\n⚠️ Đã dừng bởi người dùng\n";

                // DỪNG pipeline nếu đang chạy Auto
                if (IsAutoEnabled)
                {
                    _logger.Error("❌ Auto Pipeline: Translation canceled - STOPPING");
                    ResultText += "❌ Auto: DỪNG do người dùng hủy\n";
                    ShouldContinuePipeline = false;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ SRT TAB: Error during automation");
                ResultText += $"\n❌ LỖI: {ex.Message}\n";

                // DỪNG pipeline nếu đang chạy Auto
                if (IsAutoEnabled)
                {
                    _logger.Error("❌ Auto Pipeline: Translation failed - STOPPING");
                    ResultText += "❌ Auto: DỪNG do lỗi dịch SRT\n";
                    ShouldContinuePipeline = false;
                }

                // Chỉ hiển thị MessageBox khi KHÔNG phải Auto mode
                if (!IsAutoEnabled)
                {
                    MessageBox.Show($"Có lỗi xảy ra:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            finally
            {
                // ✅ ĐÓNG BROWSER NẾU CẦN (chỉ đóng khi thực sự đã dịch SRT)
                if (CloseBrowserAfter && _geminiService != null && actuallyTranslated)
                {
                    try
                    {
                        ResultText += "🔒 Đang đóng browser...\n";
                        await _geminiService.CloseAsync();
                        ResultText += "✅ Đã đóng browser\n";
                        _logger.Information("✅ SRT TAB: Browser closed after completion");
                    }
                    catch (Exception ex)
                    {
                        _logger.Warning(ex, "⚠️ SRT TAB: Error closing browser");
                    }
                }

                // Chỉ reset flag khi KHÔNG phải Auto mode
                if (!IsAutoRunning)
                {
                    IsProcessing = false;
                }

                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;

                // Reset auto button nếu đang chạy auto
                if (IsAutoRunning && !ShouldContinuePipeline)
                {
                    _logger.Information("🔄 AUTO: Pipeline stopped, resetting auto button");
                    IsAutoRunning = false;
                    IsAutoEnabled = false;
                }
            }
        }

        private bool CanStart()
        {
            // Luôn cho phép (để có thể dừng khi đang chạy)
            return true;
        }

        // Google Sheets Integration Commands
        [RelayCommand]
        private void BrowseJsonFile()
        {
            try
            {
                var dialog = new Microsoft.Win32.OpenFileDialog
                {
                    Title = "Chọn file JSON credentials",
                    Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                    InitialDirectory = string.IsNullOrEmpty(JsonFilePath) ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : Path.GetDirectoryName(JsonFilePath)
                };

                if (dialog.ShowDialog() == true)
                {
                    JsonFilePath = dialog.FileName;
                    _logger.Information("📄 Selected JSON file: {Path}", JsonFilePath);
                    ResultText += $"📄 JSON File: {Path.GetFileName(JsonFilePath)}\n";
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error browsing JSON file");
                ResultText += $"❌ Lỗi chọn file JSON: {ex.Message}\n";
            }
        }

        [RelayCommand]
        private void BrowseDownloadDirectory()
        {
            try
            {
                var dialog = new Microsoft.Win32.OpenFolderDialog
                {
                    Title = "Chọn thư mục tải",
                    InitialDirectory = !string.IsNullOrEmpty(DownloadDirectory) ? DownloadDirectory : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                };

                if (dialog.ShowDialog() == true)
                {
                    DownloadDirectory = dialog.FolderName;
                    _logger.Information("📁 Selected download directory: {Path}", DownloadDirectory);
                    ResultText += $"📁 Thư mục tải: {DownloadDirectory}\n";
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error browsing download directory");
                ResultText += $"❌ Lỗi chọn thư mục: {ex.Message}\n";
            }
        }

        [RelayCommand]
        private void BrowseSrtDirectory()
        {
            try
            {
                var dialog = new Microsoft.Win32.OpenFolderDialog
                {
                    Title = "Chọn thư mục SRT",
                    InitialDirectory = !string.IsNullOrEmpty(SrtDirectory) ? SrtDirectory : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                };

                if (dialog.ShowDialog() == true)
                {
                    SrtDirectory = dialog.FolderName;
                    _logger.Information("📁 SRT TAB: Selected SRT directory: {Path}", SrtDirectory);
                    ResultText += $"📁 Thư mục SRT: {SrtDirectory}\n";
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ SRT TAB: Error browsing SRT directory");
                ResultText += $"❌ Lỗi chọn thư mục SRT: {ex.Message}\n";
            }
        }

        [RelayCommand]
        private void BrowseCapCutProjectDirectory()
        {
            try
            {
                var dialog = new Microsoft.Win32.OpenFolderDialog
                {
                    Title = "Chọn thư mục dự án CapCut",
                    InitialDirectory = !string.IsNullOrEmpty(CapCutProjectDirectory) ? CapCutProjectDirectory : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                };

                if (dialog.ShowDialog() == true)
                {
                    CapCutProjectDirectory = dialog.FolderName;
                    _logger.Information("📁 Selected CapCut project directory: {Path}", CapCutProjectDirectory);
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error browsing CapCut project directory");
            }
        }

        [RelayCommand(CanExecute = nameof(CanCreateCapCutProject))]
        private async Task CreateCapCutProjectAsync()
        {
            try
            {
                _logger.Information("🎬 CAPCUT: Bắt đầu tạo dự án...");
                ResultText += "🎬 CAPCUT: Bắt đầu tạo dự án...\n";

                // Validate CapCut project directory
                if (string.IsNullOrEmpty(CapCutProjectDirectory))
                {
                    var errorMsg = "❌ CAPCUT: Vui lòng chọn thư mục dự án CapCut trong Cấu hình (⚙️)\n";
                    ResultText += errorMsg;
                    _logger.Warning(errorMsg);
                    return;
                }

                // Validate download directory (for video)
                if (string.IsNullOrEmpty(DownloadDirectory) || !Directory.Exists(DownloadDirectory))
                {
                    var errorMsg = "❌ CAPCUT: Thư mục tải không tồn tại. Vui lòng kiểm tra lại.\n";
                    ResultText += errorMsg;
                    _logger.Error(errorMsg);
                    return;
                }

                ResultText += "🔍 CAPCUT: Đang tìm files mới nhất...\n";

                // Lấy thư mục SRT
                string srtDirectory = SrtDirectory ?? string.Empty;

                // Tìm files mới nhất - chỉ tìm file cần thiết
                string videoPath = "";
                string audioPath = "";
                string srtPath = "";

                // Tìm video nếu cần
                if (IncludeVideo)
                {
                    var videoExtensions = new[] { "*.mp4", "*.mkv", "*.avi", "*.mov", "*.ts", "*.flv", "*.wmv", "*.webm" };
                    var videoFiles = videoExtensions
                        .SelectMany(ext => Directory.GetFiles(DownloadDirectory, ext, SearchOption.TopDirectoryOnly))
                        .OrderByDescending(f => File.GetLastWriteTime(f))
                        .ToList();

                    if (!videoFiles.Any())
                    {
                        var errorMsg = "❌ CAPCUT: Không tìm thấy file video\n";
                        ResultText += errorMsg;
                        _logger.Error(errorMsg);
                        return;
                    }

                    videoPath = videoFiles.First();
                    var videoTimestamp = File.GetLastWriteTime(videoPath).ToString("HH:mm:ss - dd/MM/yyyy");
                    ResultText += $"   ✅ Video: {Path.GetFileName(videoPath)} ({videoTimestamp})\n";
                    _logger.Information("✅ CAPCUT: Found video file: {VideoFile}", Path.GetFileName(videoPath));
                }
                else
                {
                    ResultText += $"   ⏭️ Video: Bỏ qua (checkbox không bật)\n";
                    _logger.Information("⏭️ CAPCUT: Video disabled by checkbox");
                }

                // Tìm audio nếu cần
                if (IncludeAudio)
                {
                    var audioExtensions = new[] { "*.mp3", "*.wav", "*.m4a", "*.aac", "*.flac", "*.ogg", "*.wma" };
                    var audioFiles = audioExtensions
                        .SelectMany(ext => Directory.GetFiles(DownloadDirectory, ext, SearchOption.TopDirectoryOnly))
                        .OrderByDescending(f => File.GetLastWriteTime(f))
                        .ToList();

                    if (audioFiles.Any())
                    {
                        audioPath = audioFiles.First();
                        var audioTimestamp = File.GetLastWriteTime(audioPath).ToString("HH:mm:ss - dd/MM/yyyy");
                        ResultText += $"   ✅ Audio: {Path.GetFileName(audioPath)} ({audioTimestamp})\n";
                        _logger.Information("✅ CAPCUT: Found audio file: {AudioFile}", Path.GetFileName(audioPath));
                    }
                    else
                    {
                        var errorMsg = "❌ CAPCUT: Không tìm thấy file audio\n";
                        ResultText += errorMsg;
                        _logger.Error(errorMsg);
                        return;
                    }
                }
                else
                {
                    ResultText += $"   ⏭️ Audio: Bỏ qua (checkbox không bật)\n";
                    _logger.Information("⏭️ CAPCUT: Audio disabled by checkbox");
                }

                // Tìm SRT nếu cần
                if (IncludeSrt)
                {
                    var srtFiles = Directory.GetFiles(srtDirectory, "*.srt", SearchOption.TopDirectoryOnly)
                        .OrderByDescending(f => File.GetLastWriteTime(f))
                        .ToList();

                    if (srtFiles.Any())
                    {
                        srtPath = srtFiles.First();
                        var srtTimestamp = File.GetLastWriteTime(srtPath).ToString("HH:mm:ss - dd/MM/yyyy");
                        ResultText += $"   ✅ SRT: {Path.GetFileName(srtPath)} ({srtTimestamp})\n";
                        _logger.Information("✅ CAPCUT: Found SRT file: {SrtFile}", Path.GetFileName(srtPath));
                    }
                    else
                    {
                        var errorMsg = "❌ CAPCUT: Không tìm thấy file SRT\n";
                        ResultText += errorMsg;
                        _logger.Error(errorMsg);
                        return;
                    }
                }
                else
                {
                    ResultText += $"   ⏭️ SRT: Bỏ qua (checkbox không bật)\n";
                    _logger.Information("⏭️ CAPCUT: SRT disabled by checkbox");
                }

                ResultText += "🎬 CAPCUT: Đang tạo dự án...\n";

                // Create CapCut project
                var (success, projectName, projectPath) = await Task.Run(() => _capCutProjectService.CreateProject(
                    videoPath, audioPath, srtPath, CapCutProjectDirectory, ProjectFps, AudioVolumeDb, IncludeVideo, IncludeAudio, IncludeSrt));

                if (success)
                {
                    // Hiển thị tên dự án và thư mục với icon
                    ResultText += $"✅ CAPCUT: Tạo dự án thành công dự án {projectName}\n";
                    ResultText += $"📁 Thư mục: {projectPath}\n";
                    _logger.Information("✅ CAPCUT: Project created - {ProjectName} at {ProjectPath}", projectName, projectPath);

                    // Mở CapCut (học từ 1old)
                    ResultText += "🚀 CAPCUT: Đang mở CapCut...\n";
                    _logger.Information("🚀 CAPCUT: Launching CapCut application");

                    var launched = await Task.Run(() => _capCutProjectService.LaunchCapCut());

                    if (launched)
                    {
                        ResultText += "✅ CAPCUT: Đã mở CapCut thành công!\n";
                        _logger.Information("✅ CAPCUT: CapCut launched successfully");
                    }
                    else
                    {
                        ResultText += "⚠️ CAPCUT: Không tìm thấy CapCut.exe. Vui lòng mở thủ công.\n";
                        _logger.Warning("⚠️ CAPCUT: CapCut.exe not found");
                    }
                }
                else
                {
                    // Check if project already exists
                    if (!string.IsNullOrEmpty(projectName) && !string.IsNullOrEmpty(projectPath))
                    {
                        var infoMsg = $"ℹ️ CAPCUT: Dự án đã tồn tại: {projectName}\n";
                        infoMsg += $"📁 Thư mục: {projectPath}\n";
                        ResultText += infoMsg;
                        _logger.Information("ℹ️ CAPCUT: Project already exists - {ProjectName} at {ProjectPath}", projectName, projectPath);
                    }
                    else
                    {
                        var errorMsg = "❌ CAPCUT: Tạo dự án thất bại. Vui lòng kiểm tra log để biết chi tiết.\n";
                        ResultText += errorMsg;
                        _logger.Error(errorMsg);
                    }
                }
            }
            catch (Exception ex)
            {
                var errorMsg = $"❌ CAPCUT: Lỗi tạo dự án - {ex.Message}\n";
                ResultText += errorMsg;
                _logger.Error(ex, "❌ CAPCUT: Lỗi tạo dự án");
            }
        }

        [RelayCommand(CanExecute = nameof(CanExecuteSheetToggle))]
        private async Task SheetToggleAsync()
        {
            if (IsSheetProcessing)
            {
                _logger.Information("🛑 Sheet processing already in progress");
                return;
            }

            try
            {
                // Chỉ set flag khi KHÔNG phải Auto mode
                if (!IsAutoRunning)
                {
                    IsSheetProcessing = true;
                }

                // ONLY set pipeline flag if Auto is enabled
                // Don't auto-continue if user manually clicked the button
                if (IsAutoEnabled)
                {
                    ShouldContinuePipeline = true;
                    _logger.Information("🔄 Auto Pipeline: ShouldContinuePipeline = true (Auto mode)");
                }
                else
                {
                    ShouldContinuePipeline = false;
                    _logger.Information("🔄 Manual mode: ShouldContinuePipeline = false");
                }

                if (SheetToggleButtonText == "Tải footage")
                {
                    // Tìm "Chờ Dựng" → Cập nhật "Đang Dựng" → Tải file (background)
                    // Fire and forget - download in background
                    _ = ProcessChoDungAsync();
                }
                else
                {
                    // Tìm "Đang Dựng" → Cập nhật "Dựng Xong"
                    bool success = await ProcessDangDungAsync();
                    if (success && !IsAutoRunning)
                    {
                        SheetToggleButtonText = "Tải footage";
                        SheetToggleButtonTooltip = "Tìm 'Chờ Dựng' → Tải file → Cập nhật 'Đang Dựng'";
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error in sheet toggle operation");
                ResultText += $"❌ Lỗi xử lý Google Sheets: {ex.Message}\n";
            }
            finally
            {
                // Chỉ reset flag khi KHÔNG phải Auto mode
                if (!IsAutoRunning)
                {
                    IsSheetProcessing = false;
                }

                // Reset auto button nếu đang chạy auto và bị dừng
                if (IsAutoRunning && !ShouldContinuePipeline)
                {
                    _logger.Information("🔄 AUTO: SheetToggle stopped, resetting auto button");
                    IsAutoRunning = false;
                    IsAutoEnabled = false;
                }
            }
        }

        private bool CanExecuteSheetToggle()
        {
            return !IsSheetProcessing &&
                   !string.IsNullOrWhiteSpace(JsonFilePath) &&
                   !string.IsNullOrWhiteSpace(SheetUrl) &&
                   File.Exists(JsonFilePath);
        }

        private bool CanCreateCapCutProject()
        {
            // Chỉ cho phép khi có ít nhất 1 checkbox được bật
            // (UI tự động disable nút khi IsAutoRunning = true)
            return IncludeVideo || IncludeAudio || IncludeSrt;
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Tìm các file Part có sẵn trong srtDirectory và kiểm tra Part nào đã dịch
        /// Returns: (partFiles, translatedParts)
        /// </summary>
        private (List<string> partFiles, List<string> translatedParts) FindExistingPartsAndTranslations(string srtDirectory)
        {
            try
            {
                var partFiles = new List<string>();
                var translatedParts = new List<string>();

                // Tìm các file Part1.srt, Part2.srt, Part3.srt...
                for (int i = 1; i <= 20; i++) // Tối đa 20 Part
                {
                    string partFile = Path.Combine(srtDirectory, $"Part{i}.srt");
                    string translatedFile = Path.Combine(srtDirectory, $"vi-Part{i}.srt"); // ✅ vi-Part{i}.srt

                    if (File.Exists(partFile))
                    {
                        partFiles.Add(partFile);
                        _logger.Information("📁 Found existing Part: Part{Number}.srt", i);

                        // Kiểm tra Part này đã dịch chưa
                        if (File.Exists(translatedFile))
                        {
                            translatedParts.Add(translatedFile);
                            _logger.Information("✅ Part{Number} already translated", i);
                        }
                    }
                    else
                    {
                        // Nếu không tìm thấy Part i, dừng lại (giả định Part liên tục)
                        break;
                    }
                }

                if (partFiles.Count > 0)
                {
                    _logger.Information("✅ Found {Count} Part files, {Translated} already translated",
                        partFiles.Count, translatedParts.Count);
                }

                return (partFiles, translatedParts);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Error finding existing Part files");
                return (new List<string>(), new List<string>());
            }
        }

        /// <summary>
        /// Tìm file SRT mới nhất trong thư mục (ưu tiên Part)
        /// </summary>
        private async Task FindLatestSrtFileAsync()
        {
            try
            {
                // Lấy thư mục SRT
                string srtDirectory = SrtDirectory ?? string.Empty;

                if (string.IsNullOrWhiteSpace(srtDirectory) || !Directory.Exists(srtDirectory))
                {
                    LatestSrtFile = string.Empty;
                    _logger.Warning("⚠️ SRT TAB: Workspace not set or doesn't exist");
                    return;
                }

                // BƯỚC 0: Tìm file SRT gốc mới nhất trước
                var srtFiles = Directory.GetFiles(srtDirectory, "*.srt")
                    .Where(f => !Path.GetFileName(f).StartsWith("vi-") &&
                                !Path.GetFileName(f).StartsWith("Part"))
                    .OrderByDescending(f => File.GetLastWriteTime(f))
                    .ToList();

                if (srtFiles.Count == 0)
                {
                    LatestSrtFile = string.Empty;
                    _logger.Warning("⚠️ SRT TAB: No SRT files found");
                    return;
                }

                string latestSrtFile = srtFiles[0];
                string baseFileName = Path.GetFileNameWithoutExtension(latestSrtFile);

                // ✅ QUAN TRỌNG: LUÔN LƯU FILE GỐC, KHÔNG BAO GIỜ LƯU FILE ĐÃ DỊCH (vi-xxx.srt)
                // Lý do: Nếu lưu vi-xxx.srt, khi dịch lại sẽ tạo vi-vi-xxx.srt (sai!)
                LatestSrtFile = latestSrtFile;
                _logger.Information("✅ SRT TAB: Latest SRT file (gốc): {File}", Path.GetFileName(latestSrtFile));

                // BƯỚC 1: Kiểm tra có file Part không
                var (partFiles, translatedParts) = FindExistingPartsAndTranslations(srtDirectory);

                if (partFiles.Count > 0)
                {
                    // ✅ SỬ DỤNG KẾT QUẢ TỪ FindExistingPartsAndTranslations
                    // translatedParts đã chứa danh sách Part{i}-vi.srt

                    if (translatedParts.Count == partFiles.Count)
                    {
                        // Tất cả Part đã dịch nhưng chưa ghép
                        _logger.Information("✅ SRT TAB: All {Count} parts translated but not merged yet", partFiles.Count);
                    }
                    else
                    {
                        // Chưa dịch hoặc dịch một phần
                        _logger.Information("✅ SRT TAB: Found {Total} parts, {Translated} translated",
                            partFiles.Count, translatedParts.Count);
                    }
                    return;
                }

                // BƯỚC 2: Không có Part → Hiển thị file gốc
                _logger.Information("✅ SRT TAB: Latest SRT file: {File}", Path.GetFileName(latestSrtFile));
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ SRT TAB: Error finding latest SRT file");
                LatestSrtFile = string.Empty;
            }
        }

        /// <summary>
        /// Load prompt từ file (nếu có cấu hình trong McpSettings)
        /// </summary>
        private async Task<string> LoadPromptFromFileAsync()
        {
            try
            {
                var mcpPromptFilePath = _mcpSettingsViewModel.McpPromptFilePath;
                if (!string.IsNullOrEmpty(mcpPromptFilePath) && File.Exists(mcpPromptFilePath))
                {
                    string content = await File.ReadAllTextAsync(mcpPromptFilePath, _cancellationTokenSource?.Token ?? default);
                    _logger.Information("📄 SRT TAB: Loaded prompt from file: {Path} ({Length} chars)", mcpPromptFilePath, content.Length);
                    return content;
                }
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "⚠️ SRT TAB: Failed to load prompt file");
            }

            return string.Empty;
        }

        /// <summary>
        /// Tạo yêu cầu dựa trên chế độ đã chọn
        /// </summary>
        private string GetRequirementByMode(string mode, string srtFilePath)
        {
            // 🔍 LOG CHI TIẾT: Trace input parameters
            _logger.Information("🔍 GetRequirementByMode CALLED: mode={Mode}, srtFilePath={Path}", mode, srtFilePath);

            // ✅ QUAN TRỌNG: Sử dụng đường dẫn tuyệt đối để MCP multi-drive hoạt động chính xác
            string absolutePath = Path.GetFullPath(srtFilePath);
            string normalizedInputPath = absolutePath.Replace("\\", "/");
            
            string fileName = Path.GetFileNameWithoutExtension(srtFilePath);
            string outputDir = Path.GetDirectoryName(absolutePath)?.Replace("\\", "/") ?? "";
            
            _logger.Information("🔍 GetRequirementByMode: fileName={FileName}, inputPath={InputPath}, outputDir={OutputDir}", 
                fileName, normalizedInputPath, outputDir);

            // ✅ FIX: Xóa "giữ nguyên timestamp" (vì AI không cần biết chi tiết technical)
            // ✅ FIX: Default case fallback to translate
            string result;
            if (mode == "Dịch sang tiếng Việt")
            {
                result = $"Dịch File srt {normalizedInputPath} sang tiếng Việt và in kết quả vào file {outputDir}/vi-{fileName}.srt";
            }
            else if (mode == "Khớp tiếng Việt")
            {
                result = $"Khớp File srt {normalizedInputPath} với audio tiếng Việt và in kết quả vào file {outputDir}/vi-matched-{fileName}.srt";
            }
            else
            {
                _logger.Error("❌ UNKNOWN MODE: {Mode} - Falling back to translate mode", mode);
                result = $"Dịch File srt {normalizedInputPath} sang tiếng Việt và in kết quả vào file {outputDir}/vi-{fileName}.srt";
            }

            _logger.Information("🔍 GetRequirementByMode RESULT: {Result}", result);
            return result;
        }

        /// <summary>
        /// Chọn model 1 lần (gọi ở đầu vòng lặp hoặc khi ấn nút Dịch)
        /// </summary>
        private async Task<bool> SelectModelOnceAsync()
        {
            var selectedModel = SelectedModel;
            if (string.IsNullOrEmpty(selectedModel))
            {
                _logger.Information("ℹ️ SRT TAB: No model selected, using default");
                ResultText += "ℹ️ Sử dụng model mặc định\n";
                return true; // OK, sẽ dùng default
            }

            _logger.Information("🎯 SRT TAB: Selecting model: {Model}", selectedModel);
            ResultText += $"🎯 Đang chọn model: {selectedModel}...\n";

            try
            {
                bool modelSelected = await _geminiService.SelectModelAsync(
                    selectedModel,
                    _cancellationTokenSource?.Token ?? default
                );

                if (modelSelected)
                {
                    _logger.Information("✅ SRT TAB: Model selected successfully: {Model}", selectedModel);
                    ResultText += $"✅ Đã chọn model: {selectedModel}\n";
                    return true;
                }
                else
                {
                    _logger.Warning("⚠️ SRT TAB: Failed to select model: {Model}", selectedModel);
                    ResultText += $"⚠️ Không thể chọn model: {selectedModel}\n";
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ SRT TAB: Error selecting model: {Model}", selectedModel);
                ResultText += $"❌ Lỗi khi chọn model: {ex.Message}\n";
                return false;
            }
        }

        /// <summary>
        /// Validate và chuẩn bị website trước khi xử lý
        /// </summary>
        private async Task<bool> ValidateAndPrepareWebsiteAsync()
        {
            // 1. Kiểm tra đã chọn website chưa
            if (SelectedWebsite == null)
            {
                _logger.Error("❌ Chưa chọn website!");
                ResultText += "❌ Vui lòng chọn website (Gemini/LMArena)\n";
                return false;
            }

            // 2. Kiểm tra đã chọn model chưa
            var model = SelectedModel;
            if (string.IsNullOrEmpty(model))
            {
                _logger.Error("❌ Chưa chọn model cho {Website}!", SelectedWebsite.Name);
                ResultText += $"❌ Vui lòng chọn model cho {SelectedWebsite.Name}\n";
                return false;
            }

            _logger.Information("✅ VALIDATE: Website = {Website}, Model = {Model}", SelectedWebsite.Name, model);

            // 3. Kiểm tra browser đã khởi tạo chưa
            if (!_geminiService.IsInitialized)
            {
                // Chưa khởi tạo → OK, sẽ khởi tạo ở bước sau
                _logger.Information("✅ VALIDATE: Browser chưa khởi tạo, sẽ khởi tạo với {Website}", SelectedWebsite.Name);
                return true;
            }

            // 4. Browser đã khởi tạo → Kiểm tra URL có khớp không
            var currentUrl = await _geminiService.GetCurrentUrlAsync();
            var expectedUrl = SelectedWebsite.Url;

            _logger.Information("🔍 VALIDATE: Kiểm tra URL - Current: '{Current}', Expected: '{Expected}'", currentUrl ?? "NULL", expectedUrl);

            // Kiểm tra domain có khớp không
            bool urlMatches = false;
            if (!string.IsNullOrEmpty(currentUrl))
            {
                if (SelectedWebsite.Name == "Gemini" && currentUrl.Contains("gemini.google.com"))
                {
                    urlMatches = true;
                    _logger.Information("✅ VALIDATE: URL khớp với Gemini");
                }
                else if (SelectedWebsite.Name == "LMArena" && currentUrl.Contains("lmarena.ai"))
                {
                    urlMatches = true;
                    _logger.Information("✅ VALIDATE: URL khớp với LMArena");
                }
                else
                {
                    _logger.Warning("⚠️ VALIDATE: URL không khớp! Current domain không phải {Website}", SelectedWebsite.Name);
                }
            }
            else
            {
                _logger.Warning("⚠️ VALIDATE: Current URL is NULL hoặc empty");
            }

            if (!urlMatches)
            {
                // URL không khớp → Cần đóng browser cũ và mở lại
                _logger.Warning("⚠️ VALIDATE: URL không khớp! Đóng browser cũ và mở lại với {Website}", SelectedWebsite.Name);
                ResultText += $"🔄 Đang chuyển sang {SelectedWebsite.Name}...\n";

                // Đóng browser cũ
                await _geminiService.CloseAsync();
                _logger.Information("✅ VALIDATE: Đã đóng browser cũ");

                // Browser sẽ được khởi tạo lại ở bước sau
                return true;
            }

            // URL khớp → OK
            _logger.Information("✅ VALIDATE: URL khớp với website đã chọn, sẽ reuse browser");
            return true;
        }

        /// <summary>
        /// Xử lý prompt với Web Auto Service
        /// </summary>
        private async Task ProcessWithGeminiTabLogicAsync(string prompt)
        {
            _logger.Warning("🟢 [SRT TAB - ProcessWithMCP] ==== BẮT ĐẦU ==== | CancellationToken: {Status}", _cancellationTokenSource?.Token.IsCancellationRequested ?? false);

            try
            {
                // ✅ BƯỚC 0: VALIDATE WEBSITE & MODEL
                _logger.Information("🔍 BƯỚC 0: Validate website & model...");
                if (!await ValidateAndPrepareWebsiteAsync())
                {
                    throw new InvalidOperationException("Validation failed - Chưa chọn website hoặc model");
                }
                _logger.Information("✅ BƯỚC 0: Validation thành công");

                // Get target URL from selected website
                var targetUrl = SelectedWebsite?.Url ?? "https://gemini.google.com/app";
                _logger.Information("🌐 SRT TAB: Will use website: {Name} ({Url})", SelectedWebsite?.Name ?? "Gemini", targetUrl);

                // ✅ BƯỚC 1: BROWSER ĐÃ ĐƯỢC KHỞI TẠO VÀ MODEL ĐÃ ĐƯỢC CHỌN Ở NGOÀI
                // Không cần khởi tạo lại browser hoặc chọn model ở đây
                _logger.Information("ℹ️ SRT TAB: Browser and model already initialized outside, skipping initialization");

                // Kiểm tra browser có sẵn không
                if (!_geminiService.IsInitialized)
                {
                    throw new InvalidOperationException("Browser should be initialized before calling ProcessWithGeminiTabLogicAsync");
                }


                _logger.Information("🔧 SRT TAB: Processing with prompt length: {Length}", prompt.Length);

                // 🔍 LOG CHI TIẾT: Hiển thị prompt đang gửi
                var promptPreview = prompt.Length > 300 ? prompt.Substring(0, 300) + "..." : prompt;
                _logger.Information("🔍 PROMPT PREVIEW: {Preview}", promptPreview);

                // Tìm tên file trong prompt
                var fileMatch = System.Text.RegularExpressions.Regex.Match(prompt, @"Part\d+\.srt");
                if (fileMatch.Success)
                {
                    _logger.Information("🔍 DETECTED FILE IN PROMPT: {File}", fileMatch.Value);
                }

                // ✅ LUÔN SỬ DỤNG MCP MODE
                ResultText += "🔧 Đang xử lý với MCP...\n";
                ProgressPercentage = 30;
                ProgressText = "30%";

                string? receivedResponse = null;
                var srtDirectory = SrtDirectory;

                if (string.IsNullOrEmpty(srtDirectory) || !Directory.Exists(srtDirectory))
                {
                    throw new InvalidOperationException("Workspace không hợp lệ! Vui lòng cấu hình srtDirectory trong tab Cấu hình.");
                }

                _logger.Information("🔧 SRT TAB: Using MCP mode with srtDirectory: {Workspace}", srtDirectory);

                // Get custom prompt file path from MCP Settings (KHÔNG đọc nội dung ở đây, để Orchestrator đọc)
                var mcpPromptFilePath = _mcpSettingsViewModel.McpPromptFilePath;
                if (!string.IsNullOrEmpty(mcpPromptFilePath) && File.Exists(mcpPromptFilePath))
                {
                    _logger.Information("📄 SRT TAB: Will use custom prompt file: {Path}", mcpPromptFilePath);
                }
                else
                {
                    _logger.Warning("⚠️ SRT TAB: No custom prompt file configured or file not found");
                }

                _cancellationTokenSource?.Token.ThrowIfCancellationRequested();

                // 🔍 LOG DEBUG DUPLICATE - TRƯỚC KHI GỌI ORCHESTRATOR
                _logger.Information("🔍 DEBUG DUPLICATE: ========== CALLING ORCHESTRATOR ==========");
                _logger.Information("🔍 DEBUG DUPLICATE: prompt parameter length = {Length}", prompt.Length);
                _logger.Information("🔍 DEBUG DUPLICATE: prompt parameter preview: {Preview}", prompt.Substring(0, Math.Min(150, prompt.Length)));
                _logger.Information("🔍 DEBUG DUPLICATE: mcpPromptFilePath = {Path}", mcpPromptFilePath ?? "NULL");
                _logger.Information("🔍 DEBUG DUPLICATE: srtDirectory = {Dir}", srtDirectory);
                _logger.Information("🔍 DEBUG DUPLICATE: ⚠️ POTENTIAL DUPLICATE: Nếu prompt đã chứa basePrompt, Orchestrator sẽ đọc file và append lại!");

                // ✅ SỬ DỤNG MCP ORCHESTRATOR - Truyền prompt thuần (user message) và path đến file prompt
                // Orchestrator sẽ tự đọc file prompt và build full prompt
                receivedResponse = await _mcpOrchestrator.ProcessWithMcpAsync(
                    prompt,
                    srtDirectory,
                    mcpPromptFilePath,  // ⚠️ QUAN TRỌNG: Truyền PATH, không phải content!
                    _cancellationTokenSource?.Token ?? default
                );

                // ✅ CHECK CANCELLATION NGAY SAU KHI NHẬN RESPONSE (tránh hiển thị log khi đã dừng)
                _cancellationTokenSource?.Token.ThrowIfCancellationRequested();

                ResultText += "⏳ Đã nhận response từ MCP...\n";
                ProgressPercentage = 50;
                ProgressText = "50%";

                if (!string.IsNullOrWhiteSpace(receivedResponse))
                {
                    // ✅ KIỂM TRA SAI FORMAT - Nếu AI trả về sai format thì throw exception để bỏ qua kiểm tra file
                    if (receivedResponse.Contains("❌ AI trả về không đúng format!"))
                    {
                        ResultText += $"\n{receivedResponse}\n";
                        _logger.Warning("⚠️ SRT TAB: AI returned invalid format, skipping file check");
                        throw new InvalidOperationException("AI returned invalid format");
                    }

                    // Chỉ hiển thị response nếu không phải là "✅ Hoàn thành" (response ngắn gọn)
                    if (receivedResponse.Trim() != "✅ Hoàn thành")
                    {
                        ResultText += $"\n📝 KẾT QUẢ:\n{receivedResponse}\n";
                    }
                    ProgressPercentage = 100;
                    ProgressText = "100%";
                    _logger.Information("✅ SRT TAB: Received response (length: {Length})", receivedResponse.Length);
                }
                else
                {
                    ResultText += "⚠️ Không nhận được response\n";
                    _logger.Warning("⚠️ SRT TAB: No response received");
                    throw new TimeoutException("No response received from AI");
                }

                // ✅ BỎ LOGIC ĐÓNG BROWSER Ở ĐÂY (sẽ đóng ở cuối StartAsync)
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ SRT TAB: Error processing with MCP");
                throw;
            }
        }

        /// <summary>
        /// Khởi tạo danh sách trang web
        /// </summary>
        private void LoadAvailableWebsites()
        {
            AvailableWebsites.Clear();
            AvailableWebsites.Add(new WebsiteOption("Gemini", "https://gemini.google.com/app"));
            AvailableWebsites.Add(new WebsiteOption("LMArena", "https://lmarena.ai/?mode=direct"));

            _logger.Information("✅ SRT TAB: Loaded {Count} available websites", AvailableWebsites.Count);
        }

        /// <summary>
        /// Khởi tạo danh sách models cho LMArena (Updated 2025-10-09)
        /// </summary>
        private void LoadLMArenaModels()
        {
            AvailableLMArenaModels.Clear();

            // Updated model list (2025-10-09)
            AvailableLMArenaModels.Add("gemini-2.5-pro"); // Model mặc định
            AvailableLMArenaModels.Add("claude-opus-4-1-20250805-thinking-16k");
            AvailableLMArenaModels.Add("claude-sonnet-4-5-20250929-thinking-32k");
            AvailableLMArenaModels.Add("gpt-5-high");
            AvailableLMArenaModels.Add("o3-2025-04-16");
            AvailableLMArenaModels.Add("claude-sonnet-4-5-20250929");
            AvailableLMArenaModels.Add("claude-opus-4-1-20250805");
            AvailableLMArenaModels.Add("chatgpt-4o-latest-20250326");
            AvailableLMArenaModels.Add("qwen3-max-preview");
            AvailableLMArenaModels.Add("qwen3-max-2025-09-23");
            AvailableLMArenaModels.Add("gpt-5-chat");
            AvailableLMArenaModels.Add("deepseek-v3.2-exp-thinking");
            AvailableLMArenaModels.Add("grok-4-fast");
            AvailableLMArenaModels.Add("glm-4.6");
            AvailableLMArenaModels.Add("claude-opus-4-20250514-thinking-16k");
            AvailableLMArenaModels.Add("qwen3-235b-a22b-instruct-2507");
            AvailableLMArenaModels.Add("deepseek-v3.2-exp");
            AvailableLMArenaModels.Add("qwen3-vl-235b-a22b-instruct");
            AvailableLMArenaModels.Add("grok-4-0709");
            AvailableLMArenaModels.Add("claude-opus-4-20250514");
            AvailableLMArenaModels.Add("gpt-4.1-2025-04-14");
            AvailableLMArenaModels.Add("gemini-2.5-flash-preview-09-2025");
            AvailableLMArenaModels.Add("gemini-2.5-flash");
            AvailableLMArenaModels.Add("mistral-medium-2508");
            AvailableLMArenaModels.Add("glm-4.5");
            AvailableLMArenaModels.Add("qwen3-next-80b-a3b-instruct");
            AvailableLMArenaModels.Add("longcat-flash-chat");
            AvailableLMArenaModels.Add("claude-sonnet-4-20250514-thinking-32k");
            AvailableLMArenaModels.Add("qwen3-235b-a22b-no-thinking");
            AvailableLMArenaModels.Add("gpt-5-mini-high");
            AvailableLMArenaModels.Add("04-mini-2025-04-16");
            AvailableLMArenaModels.Add("deepseek-v3-0324");
            AvailableLMArenaModels.Add("mai-l-preview");
            AvailableLMArenaModels.Add("qwen3-vl-235b-a22b-thinking");
            AvailableLMArenaModels.Add("claude-sonnet-4-20250514");
            AvailableLMArenaModels.Add("qwen3-30b-a3b-instruct-2507");
            AvailableLMArenaModels.Add("claude-3-7 sonnet-20250219-thinking-32k");
            AvailableLMArenaModels.Add("qwen3-coder-480b-a35b-instruct");
            AvailableLMArenaModels.Add("mistral-medium-2505");
            AvailableLMArenaModels.Add("gpt-4.1-mini-2025-04-14");
            AvailableLMArenaModels.Add("qwen3-235b-a22b");
            AvailableLMArenaModels.Add("qwen3-next-80b-a3b-thinking");
            AvailableLMArenaModels.Add("glm-4.5-air");
            AvailableLMArenaModels.Add("claude-3-7-sonnet-20250219");
            AvailableLMArenaModels.Add("claude-3-5-sonnet-20241022");
            AvailableLMArenaModels.Add("minimax-m1");
            AvailableLMArenaModels.Add("grok-3-mini-high");
            AvailableLMArenaModels.Add("gemma-3-27b-it");
            AvailableLMArenaModels.Add("grok-3-mini-beta");
            AvailableLMArenaModels.Add("glm-4.5v");
            AvailableLMArenaModels.Add("ling-flash-2.0");
            AvailableLMArenaModels.Add("mistral-small-2506");
            AvailableLMArenaModels.Add("command-a-03-2025");
            AvailableLMArenaModels.Add("gpt-oss-120b");
            AvailableLMArenaModels.Add("o3-mini");
            AvailableLMArenaModels.Add("step-3");
            AvailableLMArenaModels.Add("gpt-5-nano-high");
            AvailableLMArenaModels.Add("qwq-32b");
            AvailableLMArenaModels.Add("llama-4-maverick-17b-128e-instruct");
            AvailableLMArenaModels.Add("qwen3-30b-a3b");
            AvailableLMArenaModels.Add("ring-flash-2.0");
            AvailableLMArenaModels.Add("claude-3-5-haiku-20241022");
            AvailableLMArenaModels.Add("gpt-oss-20b");
            AvailableLMArenaModels.Add("llama-4-scout-17b-16e-instruct");
            AvailableLMArenaModels.Add("llama-3.3-70b-instruct");
            AvailableLMArenaModels.Add("magistral-medium-2506");
            AvailableLMArenaModels.Add("mistral-small-3.1-24b-instruct-2503");
            AvailableLMArenaModels.Add("llama-4-maverick-03-26-experimental");
            AvailableLMArenaModels.Add("ibm-granite-h-small");
            AvailableLMArenaModels.Add("hunyuan-vision-1.5-thinking");
            AvailableLMArenaModels.Add("gemini-2.5-flash-lite-preview-06-17-thinking");
            AvailableLMArenaModels.Add("gpt-5-high-new-system-prompt");
            AvailableLMArenaModels.Add("qwen3-max-2025-09-26");
            AvailableLMArenaModels.Add("grok-4-fast-reasoning");
            AvailableLMArenaModels.Add("MiMo-7B");
            AvailableLMArenaModels.Add("MiMo-VL-7B-RL-2508");
            AvailableLMArenaModels.Add("gemini-2.5-flash-lite-preview-09-2025-no-...");
            AvailableLMArenaModels.Add("qwen-vl-max-2025-08-13");

            _logger.Information("✅ SRT TAB: Loaded {Count} LMArena models", AvailableLMArenaModels.Count);
        }

        /// <summary>
        /// Khởi tạo danh sách models cho Gemini (TODO: Tìm nơi chọn model)
        /// </summary>
        private void LoadGeminiModels()
        {
            AvailableGeminiModels.Clear();

            // Gemini có 2 models
            AvailableGeminiModels.Add("gemini-2.5-flash");
            AvailableGeminiModels.Add("gemini-2.5-pro");

            _logger.Information("✅ SRT TAB: Loaded {Count} Gemini models", AvailableGeminiModels.Count);
        }

        /// <summary>
        /// Load settings từ SettingsService
        /// </summary>
        private void LoadSettings()
        {
            try
            {
                _isLoadingSettings = true;
                var settings = _settingsService.Current;

                _logger.Information("🔄 SRT TAB: Loading settings...");
                _logger.Information("   - SrtSelectedMode: '{Mode}'", settings.SrtSelectedMode);
                _logger.Information("   - SrtDownloadDirectory: '{Dir}'", settings.SrtDownloadDirectory);
                _logger.Information("   - SrtDirectory: '{Dir}'", settings.SrtDirectory);
                _logger.Information("   - SrtJsonFilePath: '{Path}'", settings.SrtJsonFilePath);
                _logger.Information("   - SrtSheetUrl: '{Url}'", settings.SrtSheetUrl);
                _logger.Information("   - SrtSelectedWebsite: '{Website}'", settings.SrtSelectedWebsite);
                _logger.Information("   - GeminiShowBrowser: {Show}", settings.GeminiShowBrowser);
                _logger.Information("   - GeminiCloseBrowserAfter: {Close}", settings.GeminiCloseBrowserAfter);

                // Load Web Auto settings
                _showBrowser = settings.GeminiShowBrowser;
                OnPropertyChanged(nameof(ShowBrowser));
                _closeBrowserAfter = settings.GeminiCloseBrowserAfter;
                OnPropertyChanged(nameof(CloseBrowserAfter));
                _logger.Information("🎯 SRT TAB: Loaded Web Auto settings");

                // Load saved values - Set trực tiếp field để tránh trigger SaveSettings
                if (!string.IsNullOrEmpty(settings.SrtSelectedMode))
                {
                    _selectedMode = settings.SrtSelectedMode;
                    OnPropertyChanged(nameof(SelectedMode));
                    _logger.Information("🎯 SRT TAB: Loaded SelectedMode: {Mode}", _selectedMode);
                }

                // Load SRT Language
                if (!string.IsNullOrEmpty(settings.SrtSelectedLanguage))
                {
                    _selectedSrtLanguage = settings.SrtSelectedLanguage;
                    OnPropertyChanged(nameof(SelectedSrtLanguage));
                    _logger.Information("🎯 SRT TAB: Loaded SelectedSrtLanguage: {Lang}", _selectedSrtLanguage);
                }

                if (!string.IsNullOrEmpty(settings.SrtDownloadDirectory))
                {
                    _downloadDirectory = settings.SrtDownloadDirectory;
                    OnPropertyChanged(nameof(DownloadDirectory));
                    _logger.Information("🎯 SRT TAB: Loaded DownloadDirectory: {Dir}", _downloadDirectory);
                }

                if (!string.IsNullOrEmpty(settings.SrtDirectory))
                {
                    _srtDirectory = settings.SrtDirectory;
                    OnPropertyChanged(nameof(SrtDirectory));
                    _logger.Information("🎯 SRT TAB: Loaded SrtDirectory: {Dir}", _srtDirectory);
                }

                if (!string.IsNullOrEmpty(settings.CapCutProjectDirectory))
                {
                    _capCutProjectDirectory = settings.CapCutProjectDirectory;
                    OnPropertyChanged(nameof(CapCutProjectDirectory));
                    _logger.Information("🎯 SRT TAB: Loaded CapCutProjectDirectory: {Dir}", _capCutProjectDirectory);
                }

                if (settings.ProjectFps > 0)
                {
                    _projectFps = settings.ProjectFps;
                    OnPropertyChanged(nameof(ProjectFps));
                    _logger.Information("🎯 SRT TAB: Loaded ProjectFps: {Fps}", _projectFps);
                }

                // Load AudioVolumeDb (default 0 if not set)
                _audioVolumeDb = settings.AudioVolumeDb;
                OnPropertyChanged(nameof(AudioVolumeDb));
                _logger.Information("🎯 SRT TAB: Loaded AudioVolumeDb: {Volume} dB", _audioVolumeDb);

                // Load CapCut Include Options
                _includeVideo = settings.IncludeVideo;
                OnPropertyChanged(nameof(IncludeVideo));
                _includeAudio = settings.IncludeAudio;
                OnPropertyChanged(nameof(IncludeAudio));
                _includeSrt = settings.IncludeSrt;
                OnPropertyChanged(nameof(IncludeSrt));
                _logger.Information("🎯 SRT TAB: Loaded Include Options - Video: {Video}, Audio: {Audio}, SRT: {Srt}", _includeVideo, _includeAudio, _includeSrt);

                if (!string.IsNullOrEmpty(settings.SrtJsonFilePath))
                {
                    _jsonFilePath = settings.SrtJsonFilePath;
                    OnPropertyChanged(nameof(JsonFilePath));
                    _logger.Information("🎯 SRT TAB: Loaded JsonFilePath: {Path}", _jsonFilePath);
                }

                if (!string.IsNullOrEmpty(settings.SrtSheetUrl))
                {
                    _sheetUrl = settings.SrtSheetUrl;
                    OnPropertyChanged(nameof(SheetUrl));
                    _logger.Information("🎯 SRT TAB: Loaded SheetUrl: {Url}", _sheetUrl);
                }

                // DON'T load IsAutoEnabled from settings
                // IsAutoEnabled is a runtime state, should always start as false
                // User must explicitly click AUTO button to enable it
                _isAutoEnabled = false;
                OnPropertyChanged(nameof(IsAutoEnabled));
                _logger.Information("🎯 SRT TAB: IsAutoEnabled reset to false (runtime state, not persisted)");

                // Load SelectedWebsite
                if (!string.IsNullOrEmpty(settings.SrtSelectedWebsite))
                {
                    var website = AvailableWebsites.FirstOrDefault(w => w.Name == settings.SrtSelectedWebsite);
                    if (website != null)
                    {
                        _selectedWebsite = website;
                        OnPropertyChanged(nameof(SelectedWebsite));
                        _logger.Information("🎯 SRT TAB: Loaded SelectedWebsite: {Website}", _selectedWebsite.Name);
                    }
                    else
                    {
                        // Default to LMArena
                        _selectedWebsite = AvailableWebsites.FirstOrDefault(w => w.Name == "LMArena") ?? AvailableWebsites.FirstOrDefault();
                        OnPropertyChanged(nameof(SelectedWebsite));
                        _logger.Warning("⚠️ SRT TAB: Saved website '{Saved}' not found, defaulting to {Default}",
                            settings.SrtSelectedWebsite, _selectedWebsite?.Name ?? "None");
                    }
                }
                else
                {
                    // Default to LMArena
                    _selectedWebsite = AvailableWebsites.FirstOrDefault(w => w.Name == "LMArena") ?? AvailableWebsites.FirstOrDefault();
                    OnPropertyChanged(nameof(SelectedWebsite));
                    _logger.Information("🎯 SRT TAB: No saved website, defaulting to {Default}", _selectedWebsite?.Name ?? "None");
                }

                // Load SelectedLMArenaModel
                if (!string.IsNullOrEmpty(settings.SrtSelectedLMArenaModel))
                {
                    _selectedLMArenaModel = settings.SrtSelectedLMArenaModel;
                    OnPropertyChanged(nameof(SelectedLMArenaModel));
                    _logger.Information("🎯 SRT TAB: Loaded SelectedLMArenaModel: {Model}", _selectedLMArenaModel);
                }
                else
                {
                    // Default to grok-4-fast
                    _selectedLMArenaModel = "grok-4-fast";
                    OnPropertyChanged(nameof(SelectedLMArenaModel));
                    _logger.Information("🎯 SRT TAB: No saved model, defaulting to grok-4-fast");
                }

                // Load SelectedGeminiModel
                _logger.Information("🔍 DEBUG: settings.SrtSelectedGeminiModel = '{Value}' | IsNullOrEmpty: {IsEmpty}",
                    settings.SrtSelectedGeminiModel ?? "NULL",
                    string.IsNullOrEmpty(settings.SrtSelectedGeminiModel));

                if (!string.IsNullOrEmpty(settings.SrtSelectedGeminiModel))
                {
                    _selectedGeminiModel = settings.SrtSelectedGeminiModel;
                    OnPropertyChanged(nameof(SelectedGeminiModel));
                    _logger.Information("🎯 SRT TAB: Loaded SelectedGeminiModel: {Model}", _selectedGeminiModel);
                }
                else
                {
                    _logger.Information("🎯 SRT TAB: No saved Gemini model, using default: {Default}", _selectedGeminiModel);
                }

                // ✅ FIX: Notify SelectedModel để UI update ComboBox theo website đã chọn
                OnPropertyChanged(nameof(SelectedModel));
                _logger.Information("🎯 SRT TAB: Notified SelectedModel for UI update");

                // Update CanExecute sau khi load xong
                StartCommand.NotifyCanExecuteChanged();
                SheetToggleCommand.NotifyCanExecuteChanged();

                _logger.Information("✅ SRT TAB: Settings loaded successfully");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ SRT TAB: Error loading settings");
            }
            finally
            {
                _isLoadingSettings = false;
            }
        }

        /// <summary>
        /// Save settings vào SettingsService
        /// </summary>
        private async Task SaveSettingsAsync()
        {
            try
            {
                var settings = _settingsService.Current;

                // Save current values
                settings.SrtSelectedMode = SelectedMode;
                settings.SrtSelectedLanguage = SelectedSrtLanguage; // Save SRT language
                settings.SrtDownloadDirectory = DownloadDirectory;
                settings.SrtDirectory = SrtDirectory;
                settings.CapCutProjectDirectory = CapCutProjectDirectory;
                settings.ProjectFps = ProjectFps;
                settings.AudioVolumeDb = AudioVolumeDb;
                settings.IncludeVideo = IncludeVideo;
                settings.IncludeAudio = IncludeAudio;
                settings.IncludeSrt = IncludeSrt;
                settings.SrtJsonFilePath = JsonFilePath;
                settings.SrtSheetUrl = SheetUrl;
                // DON'T save IsAutoEnabled - it's a runtime state only
                settings.SrtSelectedWebsite = SelectedWebsite?.Name ?? "Gemini";
                settings.SrtSelectedLMArenaModel = SelectedLMArenaModel;
                settings.SrtSelectedGeminiModel = SelectedGeminiModel;

                // Save Web Auto settings
                settings.GeminiShowBrowser = ShowBrowser;
                settings.GeminiCloseBrowserAfter = CloseBrowserAfter;

                // ✅ LOG CHI TIẾT TRƯỚC KHI LƯU
                _logger.Information("💾 SRT TAB: Saving settings...");
                _logger.Information("   - Website: {Website}", settings.SrtSelectedWebsite);
                _logger.Information("   - GeminiModel: {GeminiModel}", settings.SrtSelectedGeminiModel);
                _logger.Information("   - LMArenaModel: {LMArenaModel}", settings.SrtSelectedLMArenaModel);
                _logger.Information("   - ShowBrowser: {Show}, CloseBrowserAfter: {Close}", settings.GeminiShowBrowser, settings.GeminiCloseBrowserAfter);

                await _settingsService.SaveAsync();

                _logger.Information("✅ SRT TAB: Settings saved successfully");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ SRT TAB: Error saving settings");
            }
        }

        /// <summary>
        /// Dọn dẹp thư mục SRT: xóa tất cả file .srt và .txt
        /// </summary>
        private async Task CleanupSrtDirectoryAsync(string srtDirectory)
        {
            await Task.Run(() =>
            {
                try
                {
                    // Xóa file .srt
                    var srtFiles = Directory.GetFiles(srtDirectory, "*.srt");
                    if (srtFiles.Length > 0)
                    {
                        ResultText += $"🗑️ Đang xóa {srtFiles.Length} file .srt...\n";
                        foreach (var file in srtFiles)
                        {
                            File.Delete(file);
                            _logger.Information("   Deleted: {File}", Path.GetFileName(file));
                        }
                        ResultText += "✅ Đã xóa file .srt cũ\n";
                    }
                    else
                    {
                        ResultText += "ℹ️ Không có file .srt cũ\n";
                    }

                    // Xóa file .txt
                    var txtFiles = Directory.GetFiles(srtDirectory, "*.txt");
                    if (txtFiles.Length > 0)
                    {
                        ResultText += $"🗑️ Đang xóa {txtFiles.Length} file .txt...\n";
                        foreach (var file in txtFiles)
                        {
                            File.Delete(file);
                            _logger.Information("   Deleted: {File}", Path.GetFileName(file));
                        }
                        ResultText += "✅ Đã xóa file .txt cũ\n";
                    }
                    else
                    {
                        ResultText += "ℹ️ Không có file .txt cũ\n";
                    }
                }
                catch (Exception ex)
                {
                    ResultText += $"⚠️ Lỗi dọn dẹp: {ex.Message}\n";
                    _logger.Error(ex, "Error cleaning SRT directory");
                }
            });
        }

        /// <summary>
        /// Tìm file MP3 mới nhất trong thư mục
        /// </summary>
        private async Task<string?> FindLatestMp3Async(string directory)
        {
            return await Task.Run(() =>
            {
                try
                {
                    ResultText += "🔍 Tìm file MP3 mới nhất...\n";
                    var mp3Files = Directory.GetFiles(directory, "*.mp3")
                        .OrderByDescending(f => new FileInfo(f).LastWriteTime)
                        .ToList();

                    var latestMp3 = mp3Files.FirstOrDefault();
                    if (latestMp3 == null)
                    {
                        _logger.Warning("No MP3 file found in {Dir}", directory);
                        return null;
                    }

                    _logger.Information("Found latest MP3: {File}", latestMp3);
                    return latestMp3;
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Error finding latest MP3");
                    return null;
                }
            });
        }

        /// <summary>
        /// Chuyển MP3 thành SRT bằng Python.NET (nhúng Python code trực tiếp)
        /// </summary>
        private async Task ConvertMp3ToSrtAsync(string mp3File, string srtDirectory)
        {
            try
            {
                // Kiểm tra cancellation
                _createSrtCancellationTokenSource?.Token.ThrowIfCancellationRequested();

                ResultText += "🚀 Đang chạy Whisper.cpp (Native AI)...\n";
                ResultText += $"🎵 File: {Path.GetFileName(mp3File)}\n";
                ResultText += $"📁 Working dir: {srtDirectory}\n";

                _logger.Information("🚀 WHISPER.CPP: Starting transcription");
                _logger.Information("🎵 Audio file: {File}", mp3File);
                _logger.Information("📁 SRT Directory: {SrtDirectory}", srtDirectory);

                // 🔧 GET GLOBAL GPU/CPU CONFIGURATION
                var gpuConfig = GpuConfigurationService.Instance;
                var preferredDevice = gpuConfig.GetPreferredDevice();
                bool preferGpu = preferredDevice == "GPU";

                ResultText += $"⚙️ Cấu hình: {preferredDevice}\n";
                _logger.Information("🔧 WHISPER.CPP: Preferred device: {Device}", preferredDevice);

                // Initialize Whisper model (with auto download)
                ResultText += "📦 Đang khởi tạo Whisper model...\n";
                var (initSuccess, initMessage) = await _whisperService.InitializeAsync(
                    Whisper.net.Ggml.GgmlType.Small,
                    preferGpu,
                    _createSrtCancellationTokenSource?.Token ?? default);

                if (!initSuccess)
                {
                    throw new Exception($"Failed to initialize Whisper: {initMessage}");
                }

                ResultText += $"✅ {initMessage}\n";

                // Progress callback để update UI
                void ProgressCallback(string message)
                {
                    Application.Current.Dispatcher.Invoke(() => ResultText += $"{message}\n");
                }

                // Transcribe audio to SRT
                var (success, srtContent, detectedLanguage, transcribeTime) = await _whisperService.TranscribeToSrtAsync(
                    mp3File,
                    _createSrtCancellationTokenSource?.Token ?? default,
                    ProgressCallback);

                if (!success)
                {
                    // Check if cancellation was the reason for failure
                    if (_createSrtCancellationTokenSource?.Token.IsCancellationRequested == true)
                    {
                        throw new OperationCanceledException("Transcription cancelled by user");
                    }
                    throw new Exception("Transcription failed");
                }

                // Write SRT file
                var srtFileName = Path.GetFileNameWithoutExtension(mp3File) + ".srt";
                var srtFilePath = Path.Combine(srtDirectory, srtFileName);

                await File.WriteAllTextAsync(srtFilePath, srtContent, System.Text.Encoding.UTF8);

                ResultText += $"✅ Đã tạo file SRT: {srtFileName}\n";
                _logger.Information("✅ SRT file created: {File}", srtFilePath);

                _logger.Information("✅ ConvertMp3ToSrtAsync completed successfully");
            }
            catch (OperationCanceledException)
            {
                _logger.Information("⚠️ Whisper.cpp transcription canceled");
                ResultText += "⚠️ Đã hủy transcription\n";
                throw;
            }
            catch (Exception ex)
            {
                ResultText += $"❌ Lỗi chuyển đổi MP3: {ex.Message}\n";
                _logger.Error(ex, "❌ Error converting MP3 to SRT with Whisper.cpp");
                throw;
            }
        }

        /// <summary>
        /// Format TimeSpan to SRT timestamp format (for helper methods if needed)
        /// </summary>
        private string FormatSrtTime(double seconds)
        {
            var time = TimeSpan.FromSeconds(seconds);
            return $"{time.Hours:D2}:{time.Minutes:D2}:{time.Seconds:D2},{time.Milliseconds:D3}";
        }

        /// <summary>
        /// Split text into lines (keep for potential future use)
        /// </summary>
        private List<string> SplitTextIntoLines(string text, int maxLen)
        {
            if (text.Length <= maxLen) return new List<string> { text };

            var words = text.Split(' ');
            var result = new List<string>();
            var current = "";

            foreach (var word in words)
            {
                if ((current + " " + word).Length <= maxLen)
                {
                    current = (current + " " + word).Trim();
                }
                else
                {
                    if (!string.IsNullOrEmpty(current)) result.Add(current);
                    current = word;
                }
            }

            if (!string.IsNullOrEmpty(current)) result.Add(current);
            return result;
        }

        /// <summary>
        /// Distribute timestamps proportionally (keep for potential future use)
        /// </summary>
        private List<(double start, double end, string text)> ProportionSplits(double start, double end, List<string> splits)
        {
            if (splits.Count == 1)
                return new List<(double, double, string)> { (start, end, splits[0]) };

            var totalChars = splits.Sum(s => s.Length);
            var duration = end - start;
            var result = new List<(double, double, string)>();
            var currentTime = start;

            foreach (var split in splits)
            {
                var ratio = (double)split.Length / totalChars;
                var splitDuration = duration * ratio;
                var splitEnd = currentTime + splitDuration;

                result.Add((currentTime, splitEnd, split));
                currentTime = splitEnd;
            }

            return result;
        }

        #endregion

        #region SheetProcessing

        // Google Sheets Helper Methods
        private async Task<bool> ProcessChoDungAsync()
        {
            ResultText += "\n🔄 Tìm 'Chờ Dựng' trong Google Sheets...\n";
            _logger.Information("🔄 Processing 'Chờ Dựng' status");

            try
            {
                // 1. Initialize Google Sheets Service
                var sheetsService = new GoogleSheetsService();
                var initialized = await sheetsService.InitializeAsync(JsonFilePath, SheetUrl);

                if (!initialized)
                {
                    ResultText += "❌ Không thể kết nối Google Sheets. Kiểm tra JSON file và Sheet URL.\n";
                    return false;
                }

                ResultText += "✅ Đã kết nối Google Sheets\n";

                // 2. Get sheet name (first sheet)
                var sheetName = await sheetsService.GetFirstSheetNameAsync();
                if (string.IsNullOrEmpty(sheetName))
                {
                    ResultText += "❌ Không tìm thấy sheet nào trong spreadsheet\n";
                    return false;
                }

                ResultText += $"📊 Sheet: {sheetName}\n";

                // 3. Find row with "Trạng thái Video" = "Chờ Dựng" (column has newline)
                var result = await sheetsService.FindRowByColumnValueAsync(sheetName, "Trạng thái\nVideo", "Chờ Dựng");

                if (result == null)
                {
                    ResultText += "⚠️ Không tìm thấy hàng nào có 'Trạng thái Video' = 'Chờ Dựng'\n";
                    
                    // Nếu đang chạy Auto, reset nút về trạng thái ban đầu
                    if (IsAutoRunning)
                    {
                        _logger.Information("🔄 AUTO: Không tìm thấy 'Chờ Dựng' - Đặt lại nút AUTO");
                        ResultText += "🔄 Auto: Đặt lại nút về trạng thái ban đầu\n";
                        IsAutoRunning = false;
                        ShouldContinuePipeline = false;
                    }
                    
                    return false;
                }

                var (rowNumber, rowData) = result.Value;
                ResultText += $"✅ Tìm thấy hàng {rowNumber}\n";

                // 4. Get YouTube link from "Nguồn" column (Column 1)
                string youtubeLink = "";
                if (rowData.Count > 1 && rowData[1] != null)
                {
                    youtubeLink = rowData[1].ToString() ?? "";
                    ResultText += $"🎥 YouTube: {youtubeLink}\n";
                }
                else
                {
                    ResultText += "⚠️ Không tìm thấy link YouTube trong cột 'Nguồn'\n";
                }

                // 5. Get MP3 link from "Link Thu Âm" column (Column 5)
                string mp3Link = "";
                if (rowData.Count > 5 && rowData[5] != null)
                {
                    mp3Link = rowData[5].ToString() ?? "";
                    ResultText += $"🎵 MP3: {mp3Link}\n";
                }
                else
                {
                    ResultText += "⚠️ Không tìm thấy link MP3 trong cột 'Link Thu Âm'\n";
                }

                // 6. Download files to DownloadDirectory
                ResultText += "\n🔄 Bắt đầu tải files...\n";
                bool downloadSuccess = await DownloadFilesAsync(youtubeLink, mp3Link);

                if (!downloadSuccess)
                {
                    ResultText += "❌ Lỗi khi tải file\n";
                    ResultText += "⚠️ Chưa cập nhật trạng thái Sheet (vẫn là 'Chờ Dựng')\n";
                    _logger.Error("❌ Download failed - NOT updating sheet status");

                    // DỪNG pipeline nếu đang chạy Auto và download thất bại
                    if (IsAutoEnabled && ShouldContinuePipeline)
                    {
                        _logger.Error("❌ Auto Pipeline: Download failed - STOPPING");
                        ResultText += "❌ Auto: DỪNG do lỗi tải file\n";
                        ShouldContinuePipeline = false;
                    }
                    return false;
                }

                // 7. Download thành công → Cập nhật Sheet "Chờ Dựng" → "Đang Dựng"
                ResultText += "✅ Tải file thành công!\n";
                ResultText += "📝 Đang cập nhật Sheet: 'Chờ Dựng' → 'Đang Dựng'...\n";
                _logger.Information("📝 Updating sheet status: 'Chờ Dựng' → 'Đang Dựng'");

                // "Trạng thái Video" is in column G
                var updated = await sheetsService.UpdateCellAsync(sheetName, rowNumber, "G", "Đang Dựng");

                if (!updated)
                {
                    ResultText += "❌ Không thể cập nhật trạng thái Sheet\n";
                    _logger.Error("❌ Failed to update sheet status");
                    return false;
                }

                ResultText += "✅ Đã cập nhật trạng thái thành 'Đang Dựng'\n";
                _logger.Information("✅ Sheet status updated successfully");

                // CHANGE BUTTON after successful sheet update
                SheetToggleButtonText = "Chờ Đăng";
                SheetToggleButtonTooltip = "Tìm 'Đang Dựng' → Cập nhật 'Chờ Đăng'";
                _logger.Information("✅ Button changed to 'Chờ Đăng' after sheet update");

                // Auto Pipeline: Trigger next button (Tạo SRT) if Auto is enabled
                if (IsAutoEnabled && ShouldContinuePipeline)
                {
                    _logger.Information("🔄 Auto Pipeline: Triggering 'Tạo SRT' after download completed");
                    ResultText += "\n🔄 Auto: Chuyển sang bước tiếp theo (Tạo SRT)...\n";
                    await Task.Delay(500); // Small delay for UI update

                    // Trigger CreateSrt command
                    if (CreateSrtCommand.CanExecute(null))
                    {
                        await CreateSrtAsync();
                    }
                    else
                    {
                        _logger.Warning("⚠️ Auto Pipeline: Cannot execute CreateSrt command");
                        ResultText += "⚠️ Auto: Không thể tạo SRT. Kiểm tra cấu hình.\n";
                        ShouldContinuePipeline = false;
                    }
                }

                return true; // Always return true if sheet update succeeded
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error in ProcessChoDungAsync");
                ResultText += $"❌ Lỗi: {ex.Message}\n";
                return false;
            }
        }

        private async Task<bool> ProcessDangDungAsync()
        {
            ResultText += "\n🔄 Tìm 'Đang Dựng' trong Google Sheets...\n";
            _logger.Information("🔄 Processing 'Đang Dựng' status");

            try
            {
                // 1. Initialize Google Sheets Service
                var sheetsService = new GoogleSheetsService();
                var initialized = await sheetsService.InitializeAsync(JsonFilePath, SheetUrl);

                if (!initialized)
                {
                    ResultText += "❌ Không thể kết nối Google Sheets. Kiểm tra JSON file và Sheet URL.\n";
                    return false;
                }

                ResultText += "✅ Đã kết nối Google Sheets\n";

                // 2. Get sheet name (first sheet)
                var sheetName = await sheetsService.GetFirstSheetNameAsync();
                if (string.IsNullOrEmpty(sheetName))
                {
                    ResultText += "❌ Không tìm thấy sheet nào trong spreadsheet\n";
                    return false;
                }

                ResultText += $"📊 Sheet: {sheetName}\n";

                // 3. Find row with "Trạng thái Video" = "Đang Dựng" (column has newline)
                var result = await sheetsService.FindRowByColumnValueAsync(sheetName, "Trạng thái\nVideo", "Đang Dựng");

                if (result == null)
                {
                    ResultText += "⚠️ Không tìm thấy hàng nào có 'Trạng thái Video' = 'Đang Dựng'\n";
                    return false;
                }

                var (rowNumber, rowData) = result.Value;
                ResultText += $"✅ Tìm thấy hàng {rowNumber}\n";

                // 4. Update status to "Chờ Đăng"
                // "Trạng thái Video" is in column G
                var updated = await sheetsService.UpdateCellAsync(sheetName, rowNumber, "G", "Chờ Đăng");

                if (updated)
                {
                    ResultText += "✅ Đã cập nhật trạng thái thành 'Chờ Đăng'\n";
                    return true;
                }
                else
                {
                    ResultText += "❌ Không thể cập nhật trạng thái\n";
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error in ProcessDangDungAsync");
                ResultText += $"❌ Lỗi: {ex.Message}\n";
                return false;
            }
        }

        /// <summary>
        /// Download YouTube video and Google Drive MP3 files
        /// </summary>
        private async Task<bool> DownloadFilesAsync(string youtubeLink, string mp3Link)
        {
            bool success = true;

            try
            {
                // Download YouTube video - QUAN TRỌNG: Phải thành công trước khi tải Drive
                if (!string.IsNullOrEmpty(youtubeLink) && youtubeLink.Contains("youtube.com"))
                {
                    _logger.Information("🎯 DOWNLOAD WORKFLOW: Starting YouTube download (REQUIRED)");
                    var youtubeSuccess = await DownloadYouTubeVideoAsync(youtubeLink);
                    if (!youtubeSuccess)
                    {
                        _logger.Error("❌ DOWNLOAD WORKFLOW: YouTube download FAILED - STOPPING entire workflow");
                        ResultText += "❌ Tải YouTube thất bại - DỪNG hoàn toàn, không tải Drive\n";
                        return false; // DỪNG HOÀN TOÀN - không tải Drive
                    }
                    _logger.Information("✅ DOWNLOAD WORKFLOW: YouTube download SUCCESS - Proceeding to Drive");
                }
                else if (!string.IsNullOrEmpty(youtubeLink))
                {
                    _logger.Warning("⚠️ DOWNLOAD WORKFLOW: Invalid YouTube link - STOPPING");
                    ResultText += "⚠️ Link YouTube không hợp lệ - DỪNG hoàn toàn\n";
                    return false; // DỪNG HOÀN TOÀN
                }

                // Download MP3 from Google Drive - CHỈ chạy nếu YouTube thành công
                if (!string.IsNullOrEmpty(mp3Link) && mp3Link.Contains("drive.google.com"))
                {
                    _logger.Information("🎯 DOWNLOAD WORKFLOW: Starting Google Drive download");
                    var mp3Success = await DownloadGoogleDriveFileAsync(mp3Link);
                    if (!mp3Success)
                    {
                        _logger.Warning("⚠️ DOWNLOAD WORKFLOW: Google Drive download failed");
                        success = false;
                    }
                    else
                    {
                        _logger.Information("✅ DOWNLOAD WORKFLOW: Google Drive download SUCCESS");
                    }
                }
                else if (!string.IsNullOrEmpty(mp3Link))
                {
                    _logger.Warning("⚠️ DOWNLOAD WORKFLOW: Invalid Google Drive link");
                    ResultText += "⚠️ Link Google Drive không hợp lệ\n";
                    success = false;
                }

                _logger.Information("✅ DOWNLOAD WORKFLOW: Completed - Success: {Success}", success);
                return success;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ DOWNLOAD WORKFLOW: Fatal error");
                ResultText += $"❌ Lỗi tải files: {ex.Message}\n";
                return false;
            }
        }

        /// <summary>
        /// Download YouTube video using multiple fallback methods
        /// Priority: yt-dlp → YoutubeExplode → Chrome Automation
        /// </summary>
        private async Task<bool> DownloadYouTubeVideoAsync(string youtubeUrl)
        {
            // Method 1: Try yt-dlp first (most stable, updated frequently)
            try
            {
                ResultText += "🎥 Đang tải YouTube video...\n";
                _logger.Information("🎥 METHOD 1: Starting YouTube download with yt-dlp: {Url}", youtubeUrl);

                return await DownloadYouTubeWithYtDlpAsync(youtubeUrl);
            }
            catch (Exception ex1)
            {
                // Method 1 failed - Try Method 2: YoutubeExplode
                _logger.Warning(ex1, "⚠️ METHOD 1 FAILED: yt-dlp error - {Message}", ex1.Message);
                ResultText += $"   ⚠️ yt-dlp thất bại: {ex1.Message}\n";
                ResultText += "   🔄 Đang thử phương pháp 2: YoutubeExplode...\n";

                try
                {
                    return await DownloadYouTubeWithYoutubeExplodeAsync(youtubeUrl);
                }
                catch (Exception ex2)
                {
                    // Method 2 failed - Try Method 3: Chrome Automation
                    _logger.Warning(ex2, "⚠️ METHOD 2 FAILED: YoutubeExplode error - {Message}", ex2.Message);
                    ResultText += $"   ⚠️ YoutubeExplode thất bại: {ex2.Message}\n";
                    ResultText += "   🔄 Đang thử phương pháp 3: Chrome Automation...\n";

                    try
                    {
                        return await DownloadYouTubeWithChromeAsync(youtubeUrl);
                    }
                    catch (Exception ex3)
                    {
                        // All methods failed
                        _logger.Error(ex3, "❌ METHOD 3 FAILED: Chrome Automation error - {Message}", ex3.Message);
                        _logger.Error("❌ ALL 3 METHODS FAILED - yt-dlp: {Ex1}, YoutubeExplode: {Ex2}, Chrome: {Ex3}",
                            ex1.Message, ex2.Message, ex3.Message);

                        ResultText += $"   ❌ Chrome Automation cũng thất bại: {ex3.Message}\n";
                        ResultText += "   ❌ TẤT CẢ 3 PHƯƠNG PHÁP ĐỀU THẤT BẠI\n";
                        ResultText += $"      - yt-dlp: {ex1.Message}\n";
                        ResultText += $"      - YoutubeExplode: {ex2.Message}\n";
                        ResultText += $"      - Chrome Automation: {ex3.Message}\n";

                        return false;
                    }
                }
            }
        }

        /// <summary>
        /// Download YouTube video using YoutubeExplode (Method 2)
        /// </summary>
        private async Task<bool> DownloadYouTubeWithYoutubeExplodeAsync(string youtubeUrl)
        {
            ResultText += "   🎥 Đang tải với YoutubeExplode...\n";
            _logger.Information("🎥 METHOD 2: Starting YouTube download with YoutubeExplode: {Url}", youtubeUrl);

                var youtube = new YoutubeClient();

                // Get video metadata
                var video = await youtube.Videos.GetAsync(youtubeUrl);
                ResultText += $"      📹 Video: {video.Title}\n";
                _logger.Information("📹 METHOD 2: Video title: {Title}", video.Title);

                // Get stream manifest
                var streamManifest = await youtube.Videos.Streams.GetManifestAsync(video.Id);

                // Try to get muxed stream first (video + audio in one file)
                var muxedStream = streamManifest.GetMuxedStreams()
                    .OrderByDescending(s => s.VideoQuality.MaxHeight)
                    .FirstOrDefault();

                if (muxedStream != null)
                {
                    // Use muxed stream
                    ResultText += $"      📊 Quality: {muxedStream.VideoQuality.Label} ({muxedStream.Size})\n";
                    _logger.Information($"📊 METHOD 2: Selected muxed stream: {muxedStream.VideoQuality.Label}, Size: {muxedStream.Size}");

                    var fileName = SanitizeFileName(video.Title);
                    var filePath = Path.Combine(DownloadDirectory, $"{fileName}.{muxedStream.Container}");

                    Directory.CreateDirectory(DownloadDirectory);

                    // Check if file already exists
                    if (File.Exists(filePath))
                    {
                        ResultText += $"      ℹ️ File đã tồn tại, bỏ qua: {Path.GetFileName(filePath)}\n";
                        _logger.Information($"ℹ️ METHOD 2: File already exists, skipping: {filePath}");
                        return true;
                    }

                    ResultText += "      ⏬ Đang tải...\n";
                    await youtube.Videos.Streams.DownloadAsync(muxedStream, filePath);

                    ResultText += $"      ✅ Đã tải YouTube (YoutubeExplode): {Path.GetFileName(filePath)}\n";
                    _logger.Information("✅ METHOD 2: YouTube download completed: {Path}", filePath);
                    return true;
                }

                // If no muxed stream, get separate video and audio streams
                ResultText += "      ⚠️ Không có muxed stream, tải video và audio riêng...\n";
                _logger.Information("⚠️ METHOD 2: No muxed stream, downloading separate streams");

                var videoStream = streamManifest.GetVideoOnlyStreams()
                    .OrderByDescending(s => s.VideoQuality.MaxHeight)
                    .FirstOrDefault();

                var audioStream = streamManifest.GetAudioOnlyStreams()
                    .OrderByDescending(s => s.Bitrate)
                    .FirstOrDefault();

                if (videoStream == null || audioStream == null)
                {
                    ResultText += "      ❌ Không tìm thấy stream phù hợp\n";
                    _logger.Warning("⚠️ METHOD 2: No suitable streams found");
                    throw new Exception("No suitable streams found"); // Throw để trigger fallback
                }

                ResultText += $"      📊 Video: {videoStream.VideoQuality.Label} ({videoStream.Size})\n";
                ResultText += $"      📊 Audio: {audioStream.Bitrate} ({audioStream.Size})\n";
                _logger.Information("📊 METHOD 2: Selected streams - Video: {Video}, Audio: {Audio}",
                    videoStream.VideoQuality.Label, audioStream.Bitrate);

                // Sanitize filename
                var fileName2 = SanitizeFileName(video.Title);
                var videoPath = Path.Combine(DownloadDirectory, $"{fileName2}_video.{videoStream.Container}");
                var audioPath = Path.Combine(DownloadDirectory, $"{fileName2}_audio.{audioStream.Container}");

                // Ensure directory exists
                Directory.CreateDirectory(DownloadDirectory);

                // Check if both files already exist
                bool videoExists = File.Exists(videoPath);
                bool audioExists = File.Exists(audioPath);

                if (videoExists && audioExists)
                {
                    ResultText += $"      ℹ️ Video và audio đã tồn tại, bỏ qua\n";
                    _logger.Information("ℹ️ METHOD 1: Both files already exist, skipping");
                    return true;
                }

                // Download video if not exists
                if (!videoExists)
                {
                    ResultText += "      ⏬ Đang tải video...\n";
                    await youtube.Videos.Streams.DownloadAsync(videoStream, videoPath);
                    ResultText += $"      ✅ Đã tải video: {Path.GetFileName(videoPath)}\n";
                    _logger.Information("✅ METHOD 2: Video downloaded: {Path}", videoPath);
                }
                else
                {
                    ResultText += $"      ℹ️ Video đã tồn tại, bỏ qua\n";
                }

                // Download audio if not exists
                if (!audioExists)
                {
                    ResultText += "      ⏬ Đang tải audio...\n";
                    await youtube.Videos.Streams.DownloadAsync(audioStream, audioPath);
                    ResultText += $"      ✅ Đã tải audio: {Path.GetFileName(audioPath)}\n";
                    _logger.Information("✅ METHOD 2: Audio downloaded: {Path}", audioPath);
                }
                else
                {
                    ResultText += $"      ℹ️ Audio đã tồn tại, bỏ qua\n";
                }

                ResultText += "      ℹ️ Video và audio được lưu riêng (không merge)\n";
                _logger.Information("✅ METHOD 2: YouTube download completed successfully");
                return true;
        }

        /// <summary>
        /// Download YouTube video using yt-dlp (Method 1 - Most stable)
        /// </summary>
        private async Task<bool> DownloadYouTubeWithYtDlpAsync(string youtubeUrl)
        {
            try
            {
                _logger.Information("🚀 METHOD 1: Starting yt-dlp download for: {Url}", youtubeUrl);

                // Check if yt-dlp is available
                var ytDlpPath = FindYtDlpExecutable();
                if (string.IsNullOrEmpty(ytDlpPath))
                {
                    _logger.Warning("⚠️ METHOD 1: yt-dlp not found, attempting auto-install...");
                    ResultText += "   ⚠️ yt-dlp không tìm thấy, đang tự động cài đặt...\n";

                    // Try to auto-install
                    ytDlpPath = await AutoInstallYtDlpAsync();

                    if (string.IsNullOrEmpty(ytDlpPath))
                    {
                        _logger.Error("❌ METHOD 1: Failed to auto-install yt-dlp");
                        ResultText += "   ❌ Không thể tự động cài yt-dlp. Vui lòng cài thủ công.\n";
                        ResultText += "      Download: https://github.com/yt-dlp/yt-dlp/releases\n";
                        throw new FileNotFoundException("yt-dlp executable not found and auto-install failed");
                    }
                }

                _logger.Information("✅ METHOD 1: Found yt-dlp at: {Path}", ytDlpPath);

                // Sanitize output filename
                var outputTemplate = Path.Combine(DownloadDirectory, "%(title)s.%(ext)s");
                Directory.CreateDirectory(DownloadDirectory);

                // Build yt-dlp arguments
                var arguments = $"-f \"best[ext=mp4]/best\" -o \"{outputTemplate}\" --no-playlist --no-warnings \"{youtubeUrl}\"";
                _logger.Information("📋 METHOD 1: yt-dlp arguments: {Args}", arguments);

                ResultText += "   ⏬ Đang tải với yt-dlp...\n";

                // Start yt-dlp process
                var processStartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = ytDlpPath,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    WorkingDirectory = DownloadDirectory
                };

                using var process = new System.Diagnostics.Process { StartInfo = processStartInfo };

                var outputBuilder = new System.Text.StringBuilder();
                var errorBuilder = new System.Text.StringBuilder();

                process.OutputDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        outputBuilder.AppendLine(e.Data);
                        _logger.Debug("yt-dlp output: {Data}", e.Data);
                    }
                };

                process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        errorBuilder.AppendLine(e.Data);
                        _logger.Debug("yt-dlp error: {Data}", e.Data);
                    }
                };

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                // Đợi process exit (bao gồm cả retry mechanism của yt-dlp)
                await process.WaitForExitAsync();

                var exitCode = process.ExitCode;
                _logger.Information("📊 METHOD 1: yt-dlp exit code: {Code}", exitCode);

                // QUAN TRỌNG: Kill process để đảm bảo dừng hoàn toàn
                // (dù success hay fail, đều phải kill để tránh process chạy background)
                try
                {
                    if (!process.HasExited)
                    {
                        _logger.Information("🔪 METHOD 1: Killing yt-dlp process to ensure complete stop");
                        process.Kill();
                        await Task.Delay(500); // Đợi 500ms để process kill hoàn tất
                    }
                    _logger.Information("✅ METHOD 1: yt-dlp process stopped completely");
                }
                catch (Exception killEx)
                {
                    _logger.Warning(killEx, "⚠️ METHOD 1: Error killing yt-dlp process (may already exited)");
                }

                if (exitCode == 0)
                {
                    ResultText += "   ✅ Đã tải YouTube thành công với yt-dlp\n";
                    _logger.Information("✅ METHOD 1: yt-dlp download completed successfully");
                    return true;
                }
                else
                {
                    var errorOutput = errorBuilder.ToString();
                    _logger.Error("❌ METHOD 1: yt-dlp failed with exit code {Code}. Error: {Error}",
                        exitCode, errorOutput);
                    ResultText += $"   ❌ yt-dlp thất bại (exit code: {exitCode})\n";
                    throw new Exception($"yt-dlp failed with exit code {exitCode}: {errorOutput}");
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ METHOD 1: Error in yt-dlp download");
                throw; // Re-throw để caller xử lý
            }
        }

        /// <summary>
        /// Find yt-dlp executable in PATH or app directory
        /// </summary>
        private string? FindYtDlpExecutable()
        {
            try
            {
                // Check in app directory first
                var appDir = AppDomain.CurrentDomain.BaseDirectory;
                var ytDlpInAppDir = Path.Combine(appDir, "yt-dlp.exe");
                if (File.Exists(ytDlpInAppDir))
                {
                    _logger.Information("✅ Found yt-dlp in app directory: {Path}", ytDlpInAppDir);
                    return ytDlpInAppDir;
                }

                // Check in PATH
                var pathEnv = Environment.GetEnvironmentVariable("PATH");
                if (!string.IsNullOrEmpty(pathEnv))
                {
                    var paths = pathEnv.Split(';');
                    foreach (var path in paths)
                    {
                        var ytDlpPath = Path.Combine(path.Trim(), "yt-dlp.exe");
                        if (File.Exists(ytDlpPath))
                        {
                            _logger.Information("✅ Found yt-dlp in PATH: {Path}", ytDlpPath);
                            return ytDlpPath;
                        }
                    }
                }

                _logger.Warning("⚠️ yt-dlp not found in app directory or PATH");
                return null;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Error finding yt-dlp executable");
                return null;
            }
        }

        /// <summary>
        /// Automatically download yt-dlp.exe from GitHub releases
        /// </summary>
        private async Task<string?> AutoInstallYtDlpAsync()
        {
            try
            {
                ResultText += "      🔧 Đang tự động cài đặt yt-dlp...\n";
                _logger.Information("🔧 Auto-installing yt-dlp from GitHub...");

                var appDir = AppDomain.CurrentDomain.BaseDirectory;
                var ytDlpPath = Path.Combine(appDir, "yt-dlp.exe");

                // Download from GitHub releases (latest)
                var downloadUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";

                using var httpClient = new HttpClient();
                httpClient.Timeout = TimeSpan.FromMinutes(5); // 5 minutes timeout

                ResultText += "      ⏬ Đang tải yt-dlp.exe từ GitHub...\n";
                var response = await httpClient.GetAsync(downloadUrl);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.Error("❌ Failed to download yt-dlp: HTTP {StatusCode}", response.StatusCode);
                    throw new Exception($"Failed to download yt-dlp: HTTP {response.StatusCode}");
                }

                // Save to app directory
                var fileBytes = await response.Content.ReadAsByteArrayAsync();
                await File.WriteAllBytesAsync(ytDlpPath, fileBytes);

                ResultText += $"      ✅ Đã cài đặt yt-dlp: {ytDlpPath}\n";
                _logger.Information("✅ yt-dlp installed successfully: {Path}", ytDlpPath);

                return ytDlpPath;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Error auto-installing yt-dlp");
                ResultText += $"      ❌ Không thể tự động cài yt-dlp: {ex.Message}\n";
                return null;
            }
        }

        /// <summary>
        /// Download YouTube video using Chrome Automation (Method 3 - Browser-based, bypass bot detection)
        /// Tận dụng ChromeWebAutoService có sẵn để mở YouTube, lấy stream URL, và tải video
        /// </summary>
        private async Task<bool> DownloadYouTubeWithChromeAsync(string youtubeUrl)
        {
            try
            {
                ResultText += "   🎥 Đang tải với Chrome Automation...\n";
                _logger.Information("🎥 METHOD 3: Starting Chrome Automation download: {Url}", youtubeUrl);

                // Get ChromeWebAutoService instance
                var chromeService = _geminiService as ChromeWebAutoService;
                if (chromeService == null)
                {
                    _logger.Error("❌ METHOD 3: ChromeWebAutoService not available");
                    throw new InvalidOperationException("ChromeWebAutoService not available");
                }

                // Initialize browser if not already initialized
                if (!chromeService.IsInitialized)
                {
                    ResultText += "      🌐 Đang khởi tạo Chrome...\n";
                    _logger.Information("🚀 METHOD 3: Initializing Chrome browser...");

                    bool initSuccess = await chromeService.InitializeAsync(
                        browser: "chrome",
                        showBrowser: false, // Headless mode
                        initialUrl: youtubeUrl
                    );

                    if (!initSuccess)
                    {
                        _logger.Error("❌ METHOD 3: Failed to initialize Chrome");
                        throw new InvalidOperationException("Failed to initialize Chrome");
                    }

                    _logger.Information("✅ METHOD 3: Chrome initialized successfully");
                }
                else
                {
                    // Browser already initialized, just navigate
                    ResultText += "      🌐 Đang mở YouTube trong Chrome...\n";
                    _logger.Information("🌐 METHOD 3: Navigating to YouTube URL...");
                    await chromeService.OpenGeminiAsync(youtubeUrl);
                }

                // Wait for video player to load
                ResultText += "      ⏳ Đang chờ video player load...\n";
                _logger.Information("⏳ METHOD 3: Waiting for video player to load...");
                await Task.Delay(5000); // Wait 5 seconds for player

                // TODO: Inject JavaScript to get stream URL from ytInitialPlayerResponse
                // TODO: Download stream using FFmpeg or HttpClient
                // TODO: Save to DownloadDirectory

                ResultText += "      ⚠️ Chrome Automation chưa hoàn thiện (đang phát triển)\n";
                _logger.Warning("⚠️ METHOD 3: Chrome Automation not fully implemented yet");
                throw new NotImplementedException("Chrome Automation download not fully implemented yet");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ METHOD 3: Error in Chrome Automation download");
                throw; // Re-throw để caller xử lý
            }
        }

        /// <summary>
        /// Download file from Google Drive using multiple fallback methods
        /// Priority: Direct Link → gdown → Google Drive API
        /// </summary>
        private async Task<bool> DownloadGoogleDriveFileAsync(string driveUrl)
        {
            // Method 1: Try Direct Link first (fastest, no dependencies)
            try
            {
                ResultText += "🎵 Đang tải Google Drive...\n";
                _logger.Information("🎵 METHOD 1: Starting Direct Link download: {Url}", driveUrl);

                return await DownloadGoogleDriveWithDirectLinkAsync(driveUrl);
            }
            catch (Exception ex1)
            {
                // Method 1 failed - Try Method 2: gdown
                _logger.Warning(ex1, "⚠️ METHOD 1 FAILED: Direct Link error - {Message}", ex1.Message);
                ResultText += $"   ⚠️ Direct Link thất bại: {ex1.Message}\n";
                ResultText += "   🔄 Đang thử phương pháp 2: gdown...\n";

                try
                {
                    return await DownloadGoogleDriveWithGdownAsync(driveUrl);
                }
                catch (Exception ex2)
                {
                    // Method 2 failed - Try Method 3: Google Drive API
                    _logger.Warning(ex2, "⚠️ METHOD 2 FAILED: gdown error - {Message}", ex2.Message);
                    ResultText += $"   ⚠️ gdown thất bại: {ex2.Message}\n";
                    ResultText += "   🔄 Đang thử phương pháp 3: Drive API...\n";

                    try
                    {
                        return await DownloadGoogleDriveWithApiAsync(driveUrl);
                    }
                    catch (Exception ex3)
                    {
                        // All methods failed
                        _logger.Error(ex3, "❌ METHOD 3 FAILED: Drive API error - {Message}", ex3.Message);
                        _logger.Error("❌ ALL 3 METHODS FAILED - Direct Link: {Ex1}, gdown: {Ex2}, Drive API: {Ex3}",
                            ex1.Message, ex2.Message, ex3.Message);

                        ResultText += $"   ❌ Drive API cũng thất bại: {ex3.Message}\n";
                        ResultText += "   ❌ TẤT CẢ 3 PHƯƠNG PHÁP ĐỀU THẤT BẠI\n";
                        ResultText += $"      - Direct Link: {ex1.Message}\n";
                        ResultText += $"      - gdown: {ex2.Message}\n";
                        ResultText += $"      - Drive API: {ex3.Message}\n";

                        return false;
                    }
                }
            }
        }

        /// <summary>
        /// Download file from Google Drive using Google Drive API (Method 3 - Official, most stable)
        /// </summary>
        private async Task<bool> DownloadGoogleDriveWithApiAsync(string driveUrl)
        {
            // TODO: Implement Google Drive API
            // Requires OAuth2 setup and Google.Apis.Drive.v3 NuGet package
            ResultText += "   ⚠️ Drive API chưa được implement (cần OAuth2 setup)\n";
            _logger.Warning("⚠️ METHOD 3: Drive API not implemented yet");
            throw new NotImplementedException("Google Drive API not implemented yet. Need OAuth2 setup.");
        }

        /// <summary>
        /// Download file from Google Drive using gdown (Method 2 - Handles large files)
        /// </summary>
        private async Task<bool> DownloadGoogleDriveWithGdownAsync(string driveUrl)
        {
            try
            {
                ResultText += "   🎵 Đang tải với gdown...\n";
                _logger.Information("🎵 METHOD 2: Starting gdown download: {Url}", driveUrl);

                // Extract file ID from URL
                var fileId = ExtractGoogleDriveFileId(driveUrl);
                if (string.IsNullOrEmpty(fileId))
                {
                    ResultText += "      ❌ Không thể trích xuất File ID từ URL\n";
                    _logger.Warning("⚠️ METHOD 2: Failed to extract file ID from URL");
                    throw new Exception("Failed to extract file ID from URL");
                }

                _logger.Information("📋 METHOD 2: File ID: {FileId}", fileId);

                // Check if gdown is available
                var gdownPath = FindGdownExecutable();
                if (string.IsNullOrEmpty(gdownPath))
                {
                    _logger.Warning("⚠️ METHOD 2: gdown not found, attempting auto-install...");
                    ResultText += "      ⚠️ gdown không tìm thấy, đang tự động cài đặt...\n";

                    // Try to auto-install
                    gdownPath = await AutoInstallGdownAsync();

                    if (string.IsNullOrEmpty(gdownPath))
                    {
                        _logger.Error("❌ METHOD 2: Failed to auto-install gdown");
                        ResultText += "      ❌ Không thể tự động cài gdown. Vui lòng cài thủ công: pip install gdown\n";
                        throw new FileNotFoundException("gdown executable not found and auto-install failed");
                    }
                }

                _logger.Information("✅ METHOD 2: Found gdown at: {Path}", gdownPath);

                // Build output path
                var outputPath = Path.Combine(DownloadDirectory, "downloaded_file.mp3");
                Directory.CreateDirectory(DownloadDirectory);

                // Build gdown arguments
                string fileName;
                string arguments;

                if (gdownPath.StartsWith("python"))
                {
                    // Using: python -m gdown
                    fileName = "python";
                    arguments = $"-m gdown {fileId} -O \"{outputPath}\"";
                }
                else
                {
                    // Using: gdown.exe
                    fileName = gdownPath;
                    arguments = $"{fileId} -O \"{outputPath}\"";
                }

                _logger.Information("📋 METHOD 2: gdown command: {FileName} {Args}", fileName, arguments);

                ResultText += "      ⏬ Đang tải với gdown...\n";

                // Start gdown process
                var processStartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    WorkingDirectory = DownloadDirectory
                };

                using var process = new System.Diagnostics.Process { StartInfo = processStartInfo };

                var outputBuilder = new System.Text.StringBuilder();
                var errorBuilder = new System.Text.StringBuilder();

                process.OutputDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        outputBuilder.AppendLine(e.Data);
                        _logger.Debug("gdown output: {Data}", e.Data);
                    }
                };

                process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        errorBuilder.AppendLine(e.Data);
                        _logger.Debug("gdown error: {Data}", e.Data);
                    }
                };

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                await process.WaitForExitAsync();

                var exitCode = process.ExitCode;
                _logger.Information("📊 METHOD 2: gdown exit code: {Code}", exitCode);

                if (exitCode == 0 && File.Exists(outputPath))
                {
                    var fileInfo = new FileInfo(outputPath);
                    ResultText += $"      ✅ Đã tải Google Drive (gdown): {Path.GetFileName(outputPath)} ({fileInfo.Length / 1024 / 1024:F2} MB)\n";
                    _logger.Information("✅ METHOD 2: gdown download completed: {Path}", outputPath);
                    return true;
                }
                else
                {
                    var errorOutput = errorBuilder.ToString();
                    _logger.Error("❌ METHOD 2: gdown failed with exit code {Code}. Error: {Error}",
                        exitCode, errorOutput);
                    ResultText += $"      ❌ gdown thất bại (exit code: {exitCode})\n";
                    throw new Exception($"gdown failed with exit code {exitCode}: {errorOutput}");
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ METHOD 2: Error in gdown download");
                throw; // Re-throw để caller xử lý
            }
        }

        /// <summary>
        /// Find gdown executable (Python script or standalone)
        /// </summary>
        private string? FindGdownExecutable()
        {
            try
            {
                // Check if gdown is available via Python
                var pythonPath = FindPythonExecutable();
                if (!string.IsNullOrEmpty(pythonPath))
                {
                    // Try: python -m gdown
                    _logger.Information("✅ Found Python, will use: python -m gdown");
                    return "python -m gdown"; // Special case: return command string
                }

                // Check for standalone gdown.exe
                var appDir = AppDomain.CurrentDomain.BaseDirectory;
                var gdownInAppDir = Path.Combine(appDir, "gdown.exe");
                if (File.Exists(gdownInAppDir))
                {
                    _logger.Information("✅ Found gdown.exe in app directory: {Path}", gdownInAppDir);
                    return gdownInAppDir;
                }

                // Check in PATH
                var pathEnv = Environment.GetEnvironmentVariable("PATH");
                if (!string.IsNullOrEmpty(pathEnv))
                {
                    var paths = pathEnv.Split(';');
                    foreach (var path in paths)
                    {
                        var gdownPath = Path.Combine(path.Trim(), "gdown.exe");
                        if (File.Exists(gdownPath))
                        {
                            _logger.Information("✅ Found gdown in PATH: {Path}", gdownPath);
                            return gdownPath;
                        }
                    }
                }

                _logger.Warning("⚠️ gdown not found");
                return null;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Error finding gdown executable");
                return null;
            }
        }

        /// <summary>
        /// Find Python executable
        /// </summary>
        private string? FindPythonExecutable()
        {
            try
            {
                var pathEnv = Environment.GetEnvironmentVariable("PATH");
                if (!string.IsNullOrEmpty(pathEnv))
                {
                    var paths = pathEnv.Split(';');
                    foreach (var path in paths)
                    {
                        var pythonPath = Path.Combine(path.Trim(), "python.exe");
                        if (File.Exists(pythonPath))
                        {
                            return pythonPath;
                        }
                    }
                }
                return null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Automatically install gdown via pip
        /// </summary>
        private async Task<string?> AutoInstallGdownAsync()
        {
            try
            {
                ResultText += "      🔧 Đang tự động cài đặt gdown...\n";
                _logger.Information("🔧 Auto-installing gdown via pip...");

                var pythonPath = FindPythonExecutable();
                if (string.IsNullOrEmpty(pythonPath))
                {
                    _logger.Error("❌ Python not found, cannot install gdown");
                    ResultText += "      ❌ Không tìm thấy Python. Cần cài Python để dùng gdown.\n";
                    return null;
                }

                _logger.Information("✅ Found Python: {Path}", pythonPath);
                ResultText += "      ⏬ Đang chạy: pip install gdown...\n";

                // Run: python -m pip install gdown
                var processStartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = pythonPath,
                    Arguments = "-m pip install gdown",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var process = new System.Diagnostics.Process { StartInfo = processStartInfo };
                process.Start();

                var output = await process.StandardOutput.ReadToEndAsync();
                var error = await process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();

                if (process.ExitCode == 0)
                {
                    ResultText += "      ✅ Đã cài đặt gdown thành công!\n";
                    _logger.Information("✅ gdown installed successfully");
                    return "python -m gdown"; // Return command string
                }
                else
                {
                    _logger.Error("❌ Failed to install gdown: {Error}", error);
                    ResultText += $"      ❌ Không thể cài gdown: {error}\n";
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Error auto-installing gdown");
                ResultText += $"      ❌ Lỗi khi cài gdown: {ex.Message}\n";
                return null;
            }
        }

        /// <summary>
        /// Download file from Google Drive using direct download link (Method 1 - Fast but limited)
        /// </summary>
        private async Task<bool> DownloadGoogleDriveWithDirectLinkAsync(string driveUrl)
        {
            try
            {
                ResultText += "   🎵 Đang tải với Direct Link...\n";
                _logger.Information("🎵 METHOD 1: Starting Direct Link download: {Url}", driveUrl);

                // Extract file ID from URL
                var fileId = ExtractGoogleDriveFileId(driveUrl);
                if (string.IsNullOrEmpty(fileId))
                {
                    ResultText += "      ❌ Không thể trích xuất File ID từ URL\n";
                    _logger.Warning("⚠️ METHOD 1: Failed to extract file ID from URL");
                    throw new Exception("Failed to extract file ID from URL");
                }

                _logger.Information("📋 METHOD 1: File ID: {FileId}", fileId);

                // Use direct download link (no API needed)
                var downloadUrl = $"https://drive.google.com/uc?export=download&id={fileId}";

                using (var httpClient = new HttpClient())
                {
                    // Set timeout
                    httpClient.Timeout = TimeSpan.FromMinutes(10);

                    ResultText += "⏬ Đang tải...\n";

                    // Download file
                    var response = await httpClient.GetAsync(downloadUrl);

                    if (!response.IsSuccessStatusCode)
                    {
                        ResultText += $"      ❌ Lỗi HTTP: {response.StatusCode}\n";
                        _logger.Warning("⚠️ METHOD 1: HTTP error: {StatusCode}", response.StatusCode);
                        throw new Exception($"HTTP error: {response.StatusCode}");
                    }

                    // Get filename from Content-Disposition header or use default
                    var fileName = "downloaded_file.mp3";
                    if (response.Content.Headers.ContentDisposition?.FileName != null)
                    {
                        fileName = response.Content.Headers.ContentDisposition.FileName.Trim('"');
                    }

                    fileName = SanitizeFileName(fileName);
                    var filePath = Path.Combine(DownloadDirectory, fileName);

                    // Ensure directory exists
                    Directory.CreateDirectory(DownloadDirectory);

                    // Check if file already exists
                    if (File.Exists(filePath))
                    {
                        var existingFileInfo = new FileInfo(filePath);
                        ResultText += $"      ℹ️ File đã tồn tại, bỏ qua: {Path.GetFileName(filePath)} ({existingFileInfo.Length / 1024 / 1024:F2} MB)\n";
                        _logger.Information("ℹ️ METHOD 1: File already exists, skipping: {Path}", filePath);
                        return true;
                    }

                    // Save file
                    ResultText += "      ⏬ Đang tải...\n";
                    using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await response.Content.CopyToAsync(fileStream);
                    }

                    var fileInfo = new FileInfo(filePath);
                    ResultText += $"      ✅ Đã tải Google Drive (Direct Link): {Path.GetFileName(filePath)} ({fileInfo.Length / 1024 / 1024:F2} MB)\n";
                    _logger.Information("✅ METHOD 1: Direct Link download completed: {Path}, Size: {Size} bytes", filePath, fileInfo.Length);
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ METHOD 1: Error in Direct Link download");
                throw; // Re-throw để caller xử lý
            }
        }

        /// <summary>
        /// Extract file ID from Google Drive URL
        /// </summary>
        private string ExtractGoogleDriveFileId(string url)
        {
            // Pattern 1: https://drive.google.com/file/d/FILE_ID/view
            var match = Regex.Match(url, @"drive\.google\.com/file/d/([a-zA-Z0-9_-]+)");
            if (match.Success)
            {
                return match.Groups[1].Value;
            }

            // Pattern 2: https://drive.google.com/open?id=FILE_ID
            match = Regex.Match(url, @"[?&]id=([a-zA-Z0-9_-]+)");
            if (match.Success)
            {
                return match.Groups[1].Value;
            }

            return string.Empty;
        }

        /// <summary>
        /// Sanitize filename to remove invalid characters
        /// </summary>
        private string SanitizeFileName(string fileName)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            var sanitized = string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
            return sanitized.Trim();
        }

        #endregion

        #region Cleanup

        /// <summary>
        /// Cleanup when app closes - Tắt Chrome
        /// </summary>
        public async Task DisposeAsync()
        {
            try
            {
                _logger.Information("🧹 SRT TAB: Disposing resources...");

                // Tắt Chrome nếu đang chạy
                if (_geminiService != null)
                {
                    _logger.Information("🌐 SRT TAB: Closing Chrome browser...");
                    await _geminiService.CloseAsync();
                    _logger.Information("✅ SRT TAB: Chrome closed successfully");
                }

                _logger.Information("✅ SRT TAB: Dispose completed");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ SRT TAB: Error during dispose");
            }
        }

        #endregion
    }
}

