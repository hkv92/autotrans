using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using cutV.Commands;
using cutV.Models;
using cutV.Services;
using cutV.Utils;
using static cutV.Services.AdvancedAiParameters;
using cutV.Views;
using Serilog;

namespace cutV.ViewModels
{


    /// <summary>
    /// ViewModel cho tab AI Naming
    /// </summary>
    public class NamingTabViewModel : BaseViewModel, IDisposable
    {
        private readonly SrtParser _srtParser;
        private readonly SettingsService _settingsService;
        private readonly IOpenRouterService _openRouterService;
        private readonly IAiRouter _aiRouter;
        
        private AiNamingTestConfig _aiConfig;
        private string _outputDirectory = string.Empty;
        private bool _canGenerateNaming;
        private bool _isInitializing = true; // Pattern 1old: Flag để tránh auto-save khi load
        private bool _isRefreshingModels = false; // Flag để tránh vòng lặp khi làm mới models
        private CancellationTokenSource? _cancellationTokenSource;


        // NEW: Model Profile Management
        private Dictionary<string, ModelProfile> _modelProfiles = new Dictionary<string, ModelProfile>();
        private bool _isLoadingProfile = false; // Flag để tránh infinite loop khi load profile

        public NamingTabViewModel(SrtParser srtParser, SettingsService settingsService, IOpenRouterService openRouterService, IAiRouter aiRouter)
        {
            _srtParser = srtParser ?? throw new ArgumentNullException(nameof(srtParser));
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _openRouterService = openRouterService ?? throw new ArgumentNullException(nameof(openRouterService));
            _aiRouter = aiRouter ?? throw new ArgumentNullException(nameof(aiRouter));

            // Initialize properties
            _aiConfig = new AiNamingTestConfig();
            _canGenerateNaming = false;
            
            // Set default output directory
            _outputDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "cutV_AI_Naming");

            // Initialize commands
            SelectSrtCommand = new RelayCommand(SelectSrtFile);
            SelectOutputDirectoryCommand = new RelayCommand(SelectOutputDirectory);
            SelectSystemPromptFileCommand = new RelayCommand(SelectSystemPromptFile); // NEW: Command for .md file selection
            GenerateNamingCommand = new AsyncCommand(GenerateNamingAsync, () => CanGenerateNaming);
            RefreshModelsCommand = new AsyncCommand(RefreshModelsAsync);
            OpenRouterSettingsCommand = new RelayCommand(OpenRouterSettings);

            // Template Management Commands
            AddTemplateCommand = new RelayCommand(AddTemplate);
            DeleteTemplateCommand = new RelayCommand(DeleteTemplate, CanDeleteTemplate);
            EditTemplateCommand = new RelayCommand(EditTemplate, CanEditTemplate);

            // Model Profile Commands
            ResetCurrentModelToDefaultCommand = new RelayCommand(ResetCurrentModelToDefault, () => !string.IsNullOrEmpty(AiConfig.SelectedModel));
            SaveCurrentModelProfileCommand = new RelayCommand(SaveCurrentModelProfileManual, () => !string.IsNullOrEmpty(AiConfig.SelectedModel));
            ResetTemperatureCommand = new RelayCommand(ResetTemperatureToDefault, () => !string.IsNullOrEmpty(AiConfig.SelectedModel));

            // Initialize available templates
            InitializeTemplates();

            // Load settings sync để UI hiển thị ngay - Pattern 1old
            LoadSettingsSync();

            // Subscribe to property changes for auto-save
            _aiConfig.PropertyChanged += OnAiConfigPropertyChanged;

            // Load model profiles from settings
            LoadModelProfiles();

            Logger.Info("🏷️ NAMING TAB: ViewModel initialized");

            // Auto-connect behavior after initialization (configurable)
            var autoRefreshModels = _settingsService.Current.AiRefreshModelsOnStartup;
            if (autoRefreshModels)
            {
                _ = Task.Run(async () =>
                {
                    await Task.Delay(500); // Delay để UI load xong
                    await AutoConnectAsync();
                });
            }
            else
            {
                Logger.Info("🔄 NAMING TAB: Skipping network refresh on startup (AiRefreshModelsOnStartup = false). Showing cached/static OpenRouter model list if configured.");
                var selected = NormalizeModelName(AiConfig.SelectedModel);
                _ = Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    _isRefreshingModels = true;
                    try
                    {
                        AiConfig.AvailableModels.Clear();

                        // Populate from OpenRouter static list (no network) if configured
                        if (_openRouterService.IsConfigured())
                        {
                            var openRouterModels = _openRouterService.GetAvailableModels();
                            foreach (var m in openRouterModels)
                            {
                                AiConfig.AvailableModels.Add(m);
                            }
                        }

                        // Ensure previously selected model is present and selected
                        if (!string.IsNullOrEmpty(selected))
                        {
                            if (!AiConfig.AvailableModels.Contains(selected))
                            {
                                AiConfig.AvailableModels.Add(selected);
                            }
                            AiConfig.SelectedModel = selected;
                        }

                        // Set status based on configuration only (no probing providers)
                        AiConfig.ConnectionStatus = _openRouterService.IsConfigured()
                            ? OllamaConnectionStatus.Online
                            : OllamaConnectionStatus.Unknown;
                    }
                    finally
                    {
                        _isRefreshingModels = false;
                    }
                });
            }
        }

        #region Properties

        /// <summary>
        /// Cấu hình AI
        /// </summary>
        public AiNamingTestConfig AiConfig
        {
            get => _aiConfig;
            set => SetProperty(ref _aiConfig, value);
        }

        /// <summary>
        /// Đường dẫn thư mục output
        /// </summary>
        public string OutputDirectory
        {
            get => _outputDirectory;
            set
            {
                // 🔍 DEBUG: Log khi OutputDirectory thay đổi
                var oldValue = _outputDirectory;
                Logger.Info("📁 OUTPUT DIR SETTER: Changing from '{OldValue}' to '{NewValue}' | IsInitializing: {IsInit}",
                    oldValue, value, _isInitializing);

                if (SetPropertyWithAutoSave(ref _outputDirectory, value))
                {
                    Logger.Info("✅ OUTPUT DIR SETTER: Successfully changed to '{NewValue}' | Will trigger auto-save: {WillSave}",
                        value, !_isInitializing);
                    UpdateCanGenerateNaming();
                }
                else
                {
                    Logger.Info("⚠️ OUTPUT DIR SETTER: No change (same value)");
                }
            }
        }

        /// <summary>
        /// Có thể tạo naming không
        /// </summary>
        public bool CanGenerateNaming
        {
            get => _canGenerateNaming;
            set
            {
                if (SetProperty(ref _canGenerateNaming, value))
                {
                    GenerateNamingCommand.RaiseCanExecuteChanged();
                }
            }
        }

        /// <summary>
        /// Danh sách templates có sẵn
        /// </summary>
        public ObservableCollection<PromptTemplate> AvailableTemplates { get; private set; } = new();



        #endregion

        #region Commands

        public RelayCommand SelectSrtCommand { get; }
        public RelayCommand SelectOutputDirectoryCommand { get; }
        public RelayCommand SelectSystemPromptFileCommand { get; } // NEW: Command to select .md file
        public AsyncCommand GenerateNamingCommand { get; }
        public AsyncCommand RefreshModelsCommand { get; }
        public RelayCommand OpenRouterSettingsCommand { get; }

        // Template Management Commands
        public RelayCommand AddTemplateCommand { get; }
        public RelayCommand DeleteTemplateCommand { get; }
        public RelayCommand EditTemplateCommand { get; }

        // Model Profile Commands
        public RelayCommand ResetCurrentModelToDefaultCommand { get; }
        public RelayCommand SaveCurrentModelProfileCommand { get; }
        public RelayCommand ResetTemperatureCommand { get; }

        #endregion

        #region Processing Log Methods



        #endregion

        #region Methods

        /// <summary>
        /// Chọn model tốt nhất từ danh sách available - PRIORITIZE OpenRouter
        /// IMPROVED: Better logging và model selection logic
        /// </summary>
        private string SelectBestAvailableModel(List<string> availableModels)
        {
            if (!availableModels.Any())
            {
                Logger.Warning("⚠️ NAMING TAB: No available models to select from");
                return "";
            }

            Logger.Info("🎯 NAMING TAB: Selecting best model from {Count} available: [{Models}]",
                availableModels.Count, string.Join(", ", availableModels.Take(3)) + (availableModels.Count > 3 ? "..." : ""));

            // PRIORITY 1: OpenRouter models (cloud, reliable)
            var openRouterModels = availableModels.Where(m => m.StartsWith("openrouter(")).ToList();
            if (openRouterModels.Any())
            {
                Logger.Info("🌐 NAMING TAB: Found {Count} OpenRouter models (PRIORITY)", openRouterModels.Count);

                // 🎯 IMPROVED: Prefer Claude Sonnet 4 as DEFAULT, then other high-quality models
                var preferredOpenRouter = openRouterModels.FirstOrDefault(m => m.Contains("claude-sonnet-4")) ??
                                        openRouterModels.FirstOrDefault(m => m.Contains("claude")) ??
                                        openRouterModels.FirstOrDefault(m => m.Contains("gpt-4o")) ??
                                        openRouterModels.FirstOrDefault(m => m.Contains("gemini")) ??
                                        openRouterModels.First();

                Logger.Info("🌐 NAMING TAB: Selected BEST OpenRouter model: '{Model}' from {Count} options (Claude Sonnet 4 preferred)",
                    preferredOpenRouter, openRouterModels.Count);
                return preferredOpenRouter;
            }

            // PRIORITY 2: Ollama models (local, fallback)
            var ollamaModels = availableModels.Where(m => !m.StartsWith("openrouter(")).ToList();
            if (ollamaModels.Any())
            {
                Logger.Info("🖥️ NAMING TAB: Found {Count} Ollama models (FALLBACK)", ollamaModels.Count);

                // Prefer qwen2.5 or llama3 models for good Vietnamese support
                var preferredOllama = ollamaModels.FirstOrDefault(m =>
                    m.Contains("qwen2.5") || m.Contains("llama3") || m.Contains("gemma2"))
                    ?? ollamaModels.First();

                Logger.Info("🖥️ NAMING TAB: Selected BEST Ollama model: '{Model}' from {Count} options",
                    preferredOllama, ollamaModels.Count);
                return preferredOllama;
            }

            // Fallback: first available model
            var fallback = availableModels.First();
            Logger.Warning("⚠️ NAMING TAB: Using fallback model: '{Model}' (no OpenRouter or Ollama models found)", fallback);
            return fallback;
        }

        /// <summary>
        /// Tự động kết nối đến tất cả AI providers - PRIORITIZE OpenRouter first, Ollama second
        /// IMPROVED: Fixed race condition và null SelectedModel issue
        /// </summary>
        private async Task AutoConnectAsync()
        {
            try
            {
                // 🛡️ PROTECTION: Lưu current selected model trước khi thao tác
                var currentSelectedModel = AiConfig.SelectedModel;
                Logger.Info("🔍 NAMING TAB: Auto-connecting to all AI providers (OpenRouter priority), current selected model: '{SelectedModel}'", currentSelectedModel);

                AiConfig.ConnectionStatus = OllamaConnectionStatus.Connecting;

                // Get all available models from AI Router (both Ollama and OpenRouter)
                var allModels = _aiRouter.GetAllAvailableModels();
                Logger.Info("📋 NAMING TAB: Found {Count} available models from all providers: [{Models}]",
                    allModels.Count, string.Join(", ", allModels));

                // Check if any provider is available
                var hasAnyProvider = _aiRouter.IsAnyProviderAvailable();
                Logger.Info("🔗 NAMING TAB: Any provider available: {HasProvider}", hasAnyProvider);

                if (!hasAnyProvider || !allModels.Any())
                {
                    // Clear available models when no providers available (on UI thread)
                    await Application.Current.Dispatcher.InvokeAsync(() =>
                    {
                        // 🛡️ PROTECTION: Set flag để tránh property change conflicts
                        _isRefreshingModels = true;
                        try
                        {
                            AiConfig.AvailableModels.Clear();
                            AiConfig.ConnectionStatus = OllamaConnectionStatus.Offline;
                        }
                        finally
                        {
                            _isRefreshingModels = false;
                        }
                    });
                    Logger.Warning("❌ NAMING TAB: No AI providers available - AvailableModels cleared");
                    return;
                }

                // 🔄 IMPROVED: Update UI on UI thread với proper protection và race condition fix
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    // 🛡️ PROTECTION: Set flag để tránh property change conflicts
                    _isRefreshingModels = true;
                    try
                    {
                        // Always clear and update available models list
                        AiConfig.AvailableModels.Clear();
                        Logger.Info("🧹 NAMING TAB: Cleared AvailableModels list");

                        // Populate available models from all providers
                        foreach (var model in allModels)
                        {
                            AiConfig.AvailableModels.Add(model);
                        }
                        Logger.Info("📋 NAMING TAB: Populated {Count} models to AvailableModels from all providers", allModels.Count);

                        // 🔧 IMPROVED: Check if current selected model is available (sử dụng saved value)
                        var isSelectedModelAvailable = !string.IsNullOrEmpty(currentSelectedModel) &&
                                                     AiConfig.AvailableModels.Contains(currentSelectedModel);
                        Logger.Info("🎯 NAMING TAB: Selected model '{SelectedModel}' available: {IsAvailable}",
                            currentSelectedModel, isSelectedModelAvailable);

                        if (isSelectedModelAvailable)
                        {
                            // 🛡️ PROTECTION: Restore selected model nếu nó vẫn available
                            // KHÔNG set lại nếu model đã đúng để tránh trigger property change
                            if (AiConfig.SelectedModel != currentSelectedModel)
                            {
                                AiConfig.SelectedModel = currentSelectedModel;
                                Logger.Info("🔄 NAMING TAB: Restored selected model to '{Model}'", currentSelectedModel);
                            }
                            else
                            {
                                Logger.Info("✅ NAMING TAB: Selected model '{Model}' already correct, no change needed", currentSelectedModel);
                            }
                            AiConfig.ConnectionStatus = OllamaConnectionStatus.Online;
                            Logger.Info("✅ NAMING TAB: Auto-connection successful - model '{SelectedModel}' restored and available", currentSelectedModel);
                        }
                        else if (allModels.Any())
                        {
                            // Selected model not available, switch to BEST available model (prioritize OpenRouter)
                            var bestAvailableModel = SelectBestAvailableModel(AiConfig.AvailableModels.ToList());
                            Logger.Warning("⚠️ NAMING TAB: Selected model '{SelectedModel}' not available, switching to BEST model '{BestModel}'",
                                currentSelectedModel, bestAvailableModel);

                            AiConfig.SelectedModel = bestAvailableModel;
                            AiConfig.ConnectionStatus = OllamaConnectionStatus.Online;
                            Logger.Info("🎯 NAMING TAB: Successfully switched to BEST available model '{Model}'", bestAvailableModel);
                        }
                        else
                        {
                            // No models available - AvailableModels is already cleared
                            AiConfig.ConnectionStatus = OllamaConnectionStatus.Error;
                            Logger.Warning("❌ NAMING TAB: No models available from any provider - AvailableModels cleared");
                        }
                    }
                    finally
                    {
                        // 🛡️ PROTECTION: Always reset flag
                        _isRefreshingModels = false;
                    }
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 NAMING TAB: Error during auto-connection");
                // Clear available models on error (on UI thread)
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    // 🛡️ PROTECTION: Set flag để tránh property change conflicts
                    _isRefreshingModels = true;
                    try
                    {
                        AiConfig.AvailableModels.Clear();
                        AiConfig.ConnectionStatus = OllamaConnectionStatus.Error;
                    }
                    finally
                    {
                        _isRefreshingModels = false;
                    }
                });
                Logger.Warning("❌ NAMING TAB: Error occurred - AvailableModels cleared");
            }
        }

        /// <summary>
        /// Làm mới danh sách models từ tất cả AI providers (Ollama + OpenRouter)
        /// IMPROVED: Fixed race condition và null SelectedModel issue
        /// </summary>
        private async Task RefreshModelsAsync()
        {
            try
            {
                Logger.Info("🔄 NAMING TAB: Manual refresh models requested - using AI Router");

                // 🛡️ PROTECTION: Lưu model hiện tại trước khi làm mới
                var currentModel = AiConfig.SelectedModel;
                Logger.Info("💾 NAMING TAB: Saving current model '{Model}' before refresh", currentModel);

                // 🔄 IMPROVED: Clear current models với protection
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    // 🛡️ PROTECTION: Set flag để tránh property change conflicts
                    _isRefreshingModels = true;
                    AiConfig.AvailableModels.Clear();
                    AiConfig.ConnectionStatus = OllamaConnectionStatus.Connecting;
                });

                // Get all models from AI Router (both Ollama and OpenRouter)
                var allModels = _aiRouter.GetAllAvailableModels();
                Logger.Info("📋 NAMING TAB: Retrieved {Count} models from AI Router: [{Models}]",
                    allModels.Count, string.Join(", ", allModels.Take(3)) + (allModels.Count > 3 ? "..." : ""));

                // 🔄 IMPROVED: Update UI with all models với proper protection
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    try
                    {
                        // Populate models
                        foreach (var model in allModels)
                        {
                            AiConfig.AvailableModels.Add(model);
                        }

                        // Set connection status based on available models
                        if (allModels.Count > 0)
                        {
                            AiConfig.ConnectionStatus = OllamaConnectionStatus.Online;
                            Logger.Info("✅ NAMING TAB: Loaded {Count} models from all providers", allModels.Count);
                        }
                        else
                        {
                            AiConfig.ConnectionStatus = OllamaConnectionStatus.Offline;
                            Logger.Warning("⚠️ NAMING TAB: No models available from any provider");
                        }

                        // 🔧 IMPROVED: Khôi phục model với better logic
                        if (!string.IsNullOrEmpty(currentModel) && AiConfig.AvailableModels.Contains(currentModel))
                        {
                            // Model cũ vẫn available - restore nó
                            AiConfig.SelectedModel = currentModel;
                            Logger.Info("✅ NAMING TAB: Restored selected model to '{Model}'", currentModel);
                        }
                        else if (AiConfig.AvailableModels.Any())
                        {
                            // Model cũ không available - chọn model tốt nhất
                            var bestModel = SelectBestAvailableModel(AiConfig.AvailableModels.ToList());
                            AiConfig.SelectedModel = bestModel;
                            Logger.Info("🎯 NAMING TAB: Selected BEST available model '{Model}' after refresh (previous: '{PreviousModel}')",
                                bestModel, currentModel);
                        }
                        else
                        {
                            // Không có model nào available
                            Logger.Warning("⚠️ NAMING TAB: No models to select after refresh");
                        }
                    }
                    finally
                    {
                        // 🛡️ PROTECTION: Always reset flag trong UI thread
                        _isRefreshingModels = false;
                    }
                });

                Logger.Info("✅ NAMING TAB: Manual refresh completed with AI Router");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 NAMING TAB: Error during manual refresh");

                // 🛡️ PROTECTION: Reset flag on error
                _isRefreshingModels = false;

                MessageBox.Show($"Lỗi khi làm mới danh sách models: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Chọn file SRT
        /// </summary>
        private void SelectSrtFile()
        {
            try
            {
                Logger.Info("📁 NAMING TAB: Select SRT file requested");

                var openFileDialog = new Microsoft.Win32.OpenFileDialog
                {
                    Title = "Chọn file SRT",
                    Filter = "SRT Files (*.srt)|*.srt|All Files (*.*)|*.*",
                    FilterIndex = 1,
                    CheckFileExists = true,
                    CheckPathExists = true
                };

                // Set initial directory từ file SRT trước đó nếu có
                if (!string.IsNullOrEmpty(AiConfig.TestSrtPath))
                {
                    var directory = System.IO.Path.GetDirectoryName(AiConfig.TestSrtPath);
                    if (System.IO.Directory.Exists(directory))
                    {
                        openFileDialog.InitialDirectory = directory;
                    }
                }

                if (openFileDialog.ShowDialog() == true)
                {
                    AiConfig.TestSrtPath = openFileDialog.FileName;
                    OnSrtFileSelected(openFileDialog.FileName);
                    UpdateCanGenerateNaming();
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 NAMING TAB: Error selecting SRT file");
                MessageBox.Show($"Lỗi khi chọn file SRT: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Chọn thư mục output
        /// </summary>
        private void SelectOutputDirectory()
        {
            try
            {
                Logger.Info("📁 SELECT OUTPUT DIR: User clicked 'Chọn' button | Current OutputDirectory: '{Current}'", OutputDirectory);

                var folderDialog = new OpenFolderDialog
                {
                    Title = "Chọn thư mục lưu file kết quả"
                };

                // Set initial directory nếu có
                if (!string.IsNullOrEmpty(OutputDirectory) && Directory.Exists(OutputDirectory))
                {
                    folderDialog.InitialDirectory = OutputDirectory;
                    Logger.Info("📁 SELECT OUTPUT DIR: Set initial directory to: '{InitDir}'", OutputDirectory);
                }

                Logger.Info("📁 SELECT OUTPUT DIR: Opening folder dialog...");
                if (folderDialog.ShowDialog() == true)
                {
                    var selectedFolder = folderDialog.FolderName;
                    Logger.Info("📁 SELECT OUTPUT DIR: User selected folder: '{Selected}'", selectedFolder);

                    OutputDirectory = selectedFolder;

                    Logger.Info("✅ SELECT OUTPUT DIR: OutputDirectory property set to: '{Directory}' | This should trigger auto-save", OutputDirectory);
                }
                else
                {
                    Logger.Info("⚠️ SELECT OUTPUT DIR: User cancelled folder selection");
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 SELECT OUTPUT DIR: Error selecting output directory");
                MessageBox.Show($"Lỗi khi chọn thư mục: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Chọn file System Prompt (.md)
        /// </summary>
        private void SelectSystemPromptFile()
        {
            try
            {
                Logger.Info("📁 NAMING TAB: Select System Prompt file requested");

                var openFileDialog = new Microsoft.Win32.OpenFileDialog
                {
                    Title = "Chọn file System Prompt",
                    Filter = "Markdown Files (*.md)|*.md|All Files (*.*)|*.*",
                    FilterIndex = 1,
                    CheckFileExists = true,
                    CheckPathExists = true
                };

                // Set initial directory từ file System Prompt trước đó nếu có
                if (!string.IsNullOrEmpty(AiConfig.SystemPromptFilePath))
                {
                    var directory = System.IO.Path.GetDirectoryName(AiConfig.SystemPromptFilePath);
                    if (System.IO.Directory.Exists(directory))
                    {
                        openFileDialog.InitialDirectory = directory;
                    }
                }

                if (openFileDialog.ShowDialog() == true)
                {
                    AiConfig.SystemPromptFilePath = openFileDialog.FileName;
                    OnSystemPromptFileSelected(openFileDialog.FileName);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 NAMING TAB: Error selecting System Prompt file");
                MessageBox.Show($"Lỗi khi chọn file System Prompt: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Cập nhật trạng thái có thể tạo naming
        /// IMPROVED: Better validation và detailed logging
        /// </summary>
        private void UpdateCanGenerateNaming()
        {
            // Check if any AI provider is available (not just Ollama)
            var hasAnyProvider = _aiRouter.IsAnyProviderAvailable();
            var hasValidModel = !string.IsNullOrEmpty(AiConfig.SelectedModel) &&
                               AiConfig.AvailableModels.Contains(AiConfig.SelectedModel);

            // 🔧 IMPROVED: More detailed validation checks
            var hasSrtFile = !string.IsNullOrEmpty(AiConfig.TestSrtPath) && File.Exists(AiConfig.TestSrtPath);
            var hasOutputDir = !string.IsNullOrEmpty(OutputDirectory);
            var hasTemplate = !string.IsNullOrEmpty(AiConfig.SelectedTemplate);

            var canGenerate = hasSrtFile && hasOutputDir && hasTemplate && hasAnyProvider && hasValidModel;

            CanGenerateNaming = canGenerate;

            // 🔧 IMPROVED: More detailed logging for debugging
            if (canGenerate)
            {
                Logger.Debug("✅ NAMING TAB: CanGenerateNaming = TRUE - All conditions met");
            }
            else
            {
                Logger.Debug("❌ NAMING TAB: CanGenerateNaming = FALSE - Missing conditions: SRT: {HasSrt}, Output: {HasOutput}, Template: {HasTemplate}, AnyProvider: {HasProvider}, ValidModel: {HasModel} (Model: '{Model}', Available: {AvailableCount})",
                    hasSrtFile, hasOutputDir, hasTemplate, hasAnyProvider, hasValidModel,
                    AiConfig.SelectedModel, AiConfig.AvailableModels.Count);
            }
        }

        /// <summary>
        /// Tạo file danh sách khoảng thời gian với AI phân tích toàn bộ SRT
        /// </summary>
        private async Task GenerateNamingAsync()
        {
            try
            {
                Logger.Info("🚀 GENERATE NAMING: Starting AI naming generation for time ranges");
                Logger.Info("🚀 GENERATE NAMING: Current OutputDirectory property value: '{OutputDir}'", OutputDirectory);

                // Kiểm tra điều kiện
                if (!File.Exists(AiConfig.TestSrtPath))
                {
                    MessageBox.Show("File SRT không tồn tại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Tạo thư mục output nếu chưa có
                Logger.Info("📁 GENERATE NAMING: Checking if output directory exists: '{Dir}'", OutputDirectory);
                if (!Directory.Exists(OutputDirectory))
                {
                    Logger.Info("📁 GENERATE NAMING: Directory does not exist, creating: '{Dir}'", OutputDirectory);
                    Directory.CreateDirectory(OutputDirectory);
                    Logger.Info("✅ GENERATE NAMING: Created output directory: {Directory}", OutputDirectory);
                }
                else
                {
                    Logger.Info("✅ GENERATE NAMING: Output directory already exists: '{Dir}'", OutputDirectory);
                }

                // Đọc file SRT
                var subtitles = await _srtParser.ParseSrtFileAsync(AiConfig.TestSrtPath);
                if (!subtitles.Any())
                {
                    MessageBox.Show("File SRT không có nội dung hoặc không đọc được!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Tạo tên file text tự động tăng số
                var baseFileName = "time_ranges";
                var counter = 1;
                string textFilePath;

                Logger.Info("📝 GENERATE NAMING: Generating output file path using OutputDirectory: '{Dir}'", OutputDirectory);
                do
                {
                    textFilePath = Path.Combine(OutputDirectory, $"{baseFileName}_{counter}.txt");
                    counter++;
                } while (File.Exists(textFilePath));

                Logger.Info("📝 GENERATE NAMING: Will create time ranges file at: '{FilePath}'", textFilePath);

                // Tạo nội dung danh sách khoảng thời gian
                var timeRangesContent = await GenerateTimeRangesContentAsync(subtitles);

                // Ghi file
                Logger.Info("💾 GENERATE NAMING: Writing content to file: '{FilePath}'", textFilePath);
                await File.WriteAllTextAsync(textFilePath, timeRangesContent, Encoding.UTF8);

                Logger.Info("✅ GENERATE NAMING: Successfully created time ranges file at: '{FilePath}'", textFilePath);
                Logger.Info("✅ GENERATE NAMING: File location - Directory: '{Dir}', FileName: '{FileName}'",
                    Path.GetDirectoryName(textFilePath), Path.GetFileName(textFilePath));

                MessageBox.Show($"Kết quả đã được lưu vào file:\n{textFilePath}", "Thành công",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 GENERATE NAMING: Error generating time ranges file");
                Logger.Error("💥 GENERATE NAMING: OutputDirectory was: '{OutputDir}'", OutputDirectory);
                MessageBox.Show($"Lỗi khi tạo file kết quả: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Tạo nội dung danh sách khoảng thời gian từ AI phân tích nguyên file SRT
        /// </summary>
        private async Task<string> GenerateTimeRangesContentAsync(List<SrtSubtitle> subtitles)
        {
            try
            {
                // Tạo nội dung SRT đầy đủ với timestamp để gửi cho AI
                var fullSrtContent = BuildFullSrtContent(subtitles);

                Logger.Info("🧠 NAMING TAB: Sending full SRT content to AI with {Count} subtitles, total length: {Length} chars",
                    subtitles.Count, fullSrtContent.Length);

                // Gọi AI Router để phân tích nguyên file SRT và nhóm theo chủ đề
                // NEW: Use advanced parameters
                var parameters = AdvancedAiParameters.FromConfig(AiConfig);
                var aiResult = await _aiRouter.GenerateAsync(
                    fullSrtContent,
                    AiConfig.SelectedModel,
                    AiConfig.SelectedTemplate,
                    parameters,
                    3, // maxRetries
                    CancellationToken.None);

                if (!aiResult.IsSuccess)
                {
                    Logger.Error("❌ NAMING TAB: AI analysis failed: {Error}", aiResult.ErrorMessage);
                    return $"Lỗi AI: {aiResult.ErrorMessage}";
                }

                // Xử lý kết quả AI để tạo danh sách khoảng thời gian
                var timeRanges = ParseAiResultToTimeRanges(aiResult.AiGeneratedName, subtitles);

                // Tạo nội dung file output
                var content = new StringBuilder();
                foreach (var range in timeRanges)
                {
                    content.AppendLine($"{range.Key}: \"{range.Value}\"");
                }

                Logger.Info("✅ NAMING TAB: Generated {Count} time ranges from AI analysis", timeRanges.Count);
                return content.ToString();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 NAMING TAB: Error generating time ranges content");
                return $"Lỗi khi tạo nội dung: {ex.Message}";
            }
        }

        /// <summary>
        /// Tạo nội dung SRT đầy đủ với timestamp để gửi cho AI
        /// </summary>
        private string BuildFullSrtContent(List<SrtSubtitle> subtitles)
        {
            var srtContent = new StringBuilder();

            for (int i = 0; i < subtitles.Count; i++)
            {
                var subtitle = subtitles[i];

                // Format giống file SRT gốc
                srtContent.AppendLine((i + 1).ToString());
                srtContent.AppendLine($"{subtitle.StartTime:hh\\:mm\\:ss\\,fff} --> {subtitle.EndTime:hh\\:mm\\:ss\\,fff}");
                srtContent.AppendLine(subtitle.CleanText);
                srtContent.AppendLine(); // Dòng trống giữa các subtitle
            }

            return srtContent.ToString();
        }

        /// <summary>
        /// Phân tích kết quả AI thành danh sách khoảng thời gian
        /// </summary>
        private Dictionary<string, string> ParseAiResultToTimeRanges(string aiResult, List<SrtSubtitle> subtitles)
        {
            var timeRanges = new Dictionary<string, string>();

            try
            {
                Logger.Info("🔍 NAMING TAB: Parsing AI result: {Result}", aiResult);

                // Thử phân tích kết quả AI theo format mong đợi
                var lines = aiResult.Split('\n', StringSplitOptions.RemoveEmptyEntries);

                foreach (var line in lines)
                {
                    // Tìm pattern: HH:MM:SS-HH:MM:SS: "tên"
                    var match = System.Text.RegularExpressions.Regex.Match(line,
                        @"(\d{2}:\d{2}:\d{2})-(\d{2}:\d{2}:\d{2}):\s*[""']?([^""']+)[""']?");

                    if (match.Success)
                    {
                        var timeKey = $"{match.Groups[1].Value}-{match.Groups[2].Value}";
                        var topicName = match.Groups[3].Value.Trim();
                        timeRanges[timeKey] = topicName;

                        Logger.Info("✅ NAMING TAB: Parsed time range: {TimeKey} = {TopicName}", timeKey, topicName);
                    }
                }

                // Nếu AI không trả về đúng format, dùng fallback thông minh
                if (timeRanges.Count == 0)
                {
                    Logger.Warning("⚠️ NAMING TAB: AI result not in expected format, using intelligent fallback");
                    timeRanges = CreateIntelligentFallback(aiResult, subtitles);
                }

                Logger.Info("📊 NAMING TAB: Final result: {Count} time ranges", timeRanges.Count);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 NAMING TAB: Error parsing AI result to time ranges");
                // Emergency fallback: tạo 1 khoảng duy nhất
                var startTime = subtitles.First().StartTime;
                var endTime = subtitles.Last().EndTime;
                timeRanges[$"{startTime:hh\\:mm\\:ss}-{endTime:hh\\:mm\\:ss}"] = "Toàn bộ video";
            }

            return timeRanges;
        }

        /// <summary>
        /// Tạo fallback thông minh khi AI không trả về đúng format
        /// </summary>
        private Dictionary<string, string> CreateIntelligentFallback(string aiResult, List<SrtSubtitle> subtitles)
        {
            var timeRanges = new Dictionary<string, string>();

            // Chia đều thành 3-6 khoảng và dùng AI result làm gợi ý tên
            var segmentCount = Math.Min(6, Math.Max(3, subtitles.Count / 15));
            var totalDuration = subtitles.Last().EndTime - subtitles.First().StartTime;
            var segmentDuration = totalDuration.TotalSeconds / segmentCount;

            // Tách AI result thành các từ khóa để làm tên
            var keywords = aiResult.Split(new char[] { ' ', ',', '.', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length > 3)
                .Take(segmentCount)
                .ToArray();

            for (int i = 0; i < segmentCount; i++)
            {
                var startTime = subtitles.First().StartTime.Add(TimeSpan.FromSeconds(i * segmentDuration));
                var endTime = i == segmentCount - 1
                    ? subtitles.Last().EndTime
                    : subtitles.First().StartTime.Add(TimeSpan.FromSeconds((i + 1) * segmentDuration));

                var timeKey = $"{startTime:hh\\:mm\\:ss}-{endTime:hh\\:mm\\:ss}";
                var topicName = i < keywords.Length ? keywords[i] : $"Phần {i + 1}";

                timeRanges[timeKey] = topicName;
            }

            return timeRanges;
        }




        /// <summary>
        /// Xử lý khi file SRT được chọn
        /// </summary>
        public async void OnSrtFileSelected(string filePath)
        {
            try
            {
                Logger.Info("📁 NAMING TAB: SRT file selected: {FilePath}", filePath);

                // Validate file
                if (!System.IO.File.Exists(filePath))
                {
                    MessageBox.Show("File không tồn tại.", "Lỗi file", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Try to parse SRT to validate
                var subtitles = await _srtParser.ParseSrtFileAsync(filePath);
                if (!subtitles.Any())
                {
                    MessageBox.Show("File SRT không có nội dung hoặc định dạng không đúng.", "Lỗi file", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                Logger.Info("✅ NAMING TAB: SRT file loaded successfully with {Count} subtitles", subtitles.Count);
                UpdateCanGenerateNaming();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 NAMING TAB: Error loading SRT file");
                MessageBox.Show($"Lỗi khi đọc file SRT: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                AiConfig.TestSrtPath = string.Empty;
                UpdateCanGenerateNaming();
            }
        }

        /// <summary>
        /// Xử lý khi file System Prompt được chọn
        /// </summary>
        public async void OnSystemPromptFileSelected(string filePath)
        {
            try
            {
                Logger.Info("📁 NAMING TAB: System Prompt file selected: {FilePath}", filePath);

                // Validate file
                if (!System.IO.File.Exists(filePath))
                {
                    MessageBox.Show("File không tồn tại.", "Lỗi file", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Validate file extension
                var extension = System.IO.Path.GetExtension(filePath).ToLowerInvariant();
                if (extension != ".md")
                {
                    MessageBox.Show("Chỉ chấp nhận file Markdown (.md)", "File không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Read file content
                var content = await System.IO.File.ReadAllTextAsync(filePath, System.Text.Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(content))
                {
                    MessageBox.Show("File System Prompt trống hoặc không đọc được.", "Lỗi file", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Load content into SystemPrompt
                AiConfig.SystemPrompt = content.Trim();
                Logger.Info("✅ NAMING TAB: System Prompt file loaded successfully, content length: {Length} chars", content.Length);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 NAMING TAB: Error loading System Prompt file");
                MessageBox.Show($"Lỗi khi đọc file System Prompt: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                AiConfig.SystemPromptFilePath = string.Empty;
            }
        }

        /// <summary>
        /// Khởi tạo danh sách templates
        /// </summary>
        private void InitializeTemplates()
        {
            // Load custom templates từ settings
            LoadCustomTemplates();

            // Nếu không có template nào (app chạy lần đầu), tạo template mặc định
            if (AvailableTemplates.Count == 0)
            {
                var defaultTemplate = new Services.CustomPromptTemplate
                {
                    Name = "Mặc định",
                    Template = "Tạo tên ngắn gọn cho đoạn video:\n\"{content}\"\n\nTên:",
                    Description = "Template mặc định của hệ thống",
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                // Lưu vào settings ngay
                SaveCustomTemplate(defaultTemplate);

                // Thêm vào danh sách hiển thị
                var promptTemplate = new PromptTemplate
                {
                    Name = defaultTemplate.Name,
                    Template = defaultTemplate.Template,
                    Description = defaultTemplate.Description,
                    IsEditable = true
                };
                AvailableTemplates.Add(promptTemplate);

                Logger.Info("🎯 TEMPLATE: Created default template for first run");
            }
        }

        /// <summary>
        /// Load custom templates từ settings
        /// </summary>
        private void LoadCustomTemplates()
        {
            try
            {
                var customTemplates = _settingsService.Current.CustomTemplates ?? new List<Services.CustomPromptTemplate>();

                // Load tất cả templates từ settings (bao gồm cả "Mặc định" nếu có)
                foreach (var customTemplate in customTemplates.OrderBy(t => t.Name))
                {
                    var promptTemplate = new PromptTemplate
                    {
                        Name = customTemplate.Name,
                        Template = customTemplate.Template,
                        Description = customTemplate.Description,
                        IsEditable = true // Tất cả templates đều có thể chỉnh sửa
                    };

                    AvailableTemplates.Add(promptTemplate);
                }

                Logger.Info("📋 TEMPLATE: Loaded {Count} custom templates", customTemplates.Count);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ TEMPLATE: Error loading custom templates");
            }
        }

        #endregion

        #region Auto-Save Pattern - Pattern 1old

        /// <summary>
        /// Override để thêm auto-save logic cho OutputDirectory - Pattern 1old
        /// </summary>
        protected override void OnPropertyChangedWithAutoSave(string? propertyName)
        {
            // AUTO-SAVE PATTERN: Tự động save settings khi property thay đổi (trừ khi đang initialize)
            if (!_isInitializing)
            {
                _ = SaveSettingsAsync();
                Logger.Info("🔄 AUTO-SAVE: Property {PropertyName} changed, auto-saving settings", propertyName);
            }
        }

        #endregion

        #region Settings Management - Pattern 1old

        /// <summary>
        /// Load settings sync để UI hiển thị ngay - Pattern 1old
        /// IMPROVED: Better validation, default model logic và logging
        /// </summary>
        private void LoadSettingsSync()
        {
            try
            {
                Logger.Info("🎯 NAMING TAB: Bắt đầu LoadSettingsSync");

                // Load synchronously để tránh UI delay
                Task.Run(async () => await _settingsService.LoadAsync()).GetAwaiter().GetResult();
                Logger.Info("🎯 NAMING TAB: SettingsService.LoadAsync hoàn thành");

                // Load AI settings từ AppSettings
                var current = _settingsService.Current;
                Logger.Info("🔍 NAMING TAB: Settings từ service - Model='{Model}', Template='{Template}', SrtPath='{SrtPath}'",
                    current.AiSelectedModel, current.AiSelectedTemplate, current.LastAiSrtPath);

                // 🔍 DEBUG: Log chi tiết về model loading
                Logger.Info("🔍 LOAD DEBUG: AiSelectedModel from settings: '{Model}' | IsNullOrEmpty: {IsEmpty}",
                    current.AiSelectedModel, string.IsNullOrEmpty(current.AiSelectedModel));

                // 🔧 IMPROVED: Apply settings to AiConfig với default model logic
                // Validate và set SelectedModel với default fallback
                if (!string.IsNullOrEmpty(current.AiSelectedModel))
                {
                    Logger.Info("📝 LOAD DEBUG: Setting AiConfig.SelectedModel to '{Model}' from settings", current.AiSelectedModel);
                    AiConfig.SelectedModel = NormalizeModelName(current.AiSelectedModel);
                    Logger.Info("📝 NAMING TAB: Loaded selected model: '{Model}'", current.AiSelectedModel);

                    // 🔍 VERIFY: Double check sau khi set
                    Logger.Info("📝 LOAD VERIFY: AiConfig.SelectedModel is now '{Model}'", AiConfig.SelectedModel);
                }
                else
                {
                    // 🎯 NEW: Set default model cho lần đầu chạy
                    var defaultModel = "openrouter(anthropic/claude-sonnet-4)";
                    Logger.Info("🎯 LOAD DEBUG: No model in settings, setting default '{Model}'", defaultModel);

                    // 🔧 IMPROVED: Set both AiConfig và settings synchronously
                    AiConfig.SelectedModel = defaultModel;
                    current.AiSelectedModel = defaultModel;
                    Logger.Info("🎯 NAMING TAB: No selected model in settings, using DEFAULT: '{Model}'", defaultModel);

                    // 🔍 VERIFY: Double check sau khi set default
                    Logger.Info("🎯 LOAD VERIFY: AiConfig.SelectedModel is now '{Model}', SettingsService.AiSelectedModel is '{SettingsModel}'",
                        AiConfig.SelectedModel, current.AiSelectedModel);

                    // 🛡️ PROTECTION: Save default model synchronously để đảm bảo persist
                    try
                    {
                        Task.Run(async () => await _settingsService.SaveAsync()).GetAwaiter().GetResult();
                        Logger.Info("💾 NAMING TAB: Saved default model to settings SYNCHRONOUSLY");

                        // 🔍 VERIFY: Check settings sau khi save
                        Logger.Info("💾 LOAD VERIFY: After save - SettingsService.AiSelectedModel is '{Model}'",
                            _settingsService.Current.AiSelectedModel);
                    }
                    catch (Exception ex)
                    {
                        Logger.Error(ex, "❌ NAMING TAB: Failed to save default model to settings");
                    }
                }

                AiConfig.Temperature = Math.Round(current.AiTemperature, 1); // Fix precision on load
                AiConfig.MaxTokens = current.AiMaxTokens;

                // Validate template exists, fallback to default if not
                var templateExists = AvailableTemplates.Any(t => t.Name == current.AiSelectedTemplate);
                AiConfig.SelectedTemplate = templateExists ? current.AiSelectedTemplate : "Mặc định";

                if (!templateExists && !string.IsNullOrEmpty(current.AiSelectedTemplate))
                {
                    Logger.Warning("⚠️ NAMING TAB: Template '{Template}' not found, using default", current.AiSelectedTemplate);
                }

                AiConfig.CustomPrompt = current.AiCustomPrompt;

                // Load System Prompt từ settings (mặc định trống)
                AiConfig.SystemPrompt = current.AiSystemPrompt ?? "";
                Logger.Info("📝 NAMING TAB: Loaded System Prompt from settings: '{SystemPrompt}'",
                    string.IsNullOrEmpty(AiConfig.SystemPrompt) ? "(empty)" : AiConfig.SystemPrompt.Substring(0, Math.Min(50, AiConfig.SystemPrompt.Length)) + "...");

                // Load System Prompt File Path từ settings
                AiConfig.SystemPromptFilePath = current.AiSystemPromptFilePath ?? "";
                Logger.Info("📁 NAMING TAB: Loaded System Prompt File Path from settings: '{FilePath}'", AiConfig.SystemPromptFilePath);

                // Nếu có file path và file tồn tại, load content từ file (sync để tránh async trong LoadSettingsSync)
                if (!string.IsNullOrEmpty(AiConfig.SystemPromptFilePath) && System.IO.File.Exists(AiConfig.SystemPromptFilePath))
                {
                    try
                    {
                        var fileContent = System.IO.File.ReadAllText(AiConfig.SystemPromptFilePath, System.Text.Encoding.UTF8);
                        if (!string.IsNullOrWhiteSpace(fileContent))
                        {
                            AiConfig.SystemPrompt = fileContent.Trim();
                            Logger.Info("📁 NAMING TAB: Loaded System Prompt content from file: {Length} chars", fileContent.Length);
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Warning("⚠️ NAMING TAB: Failed to load System Prompt from file, using settings value. Error: {Error}", ex.Message);
                    }
                }

                AiConfig.TestSrtPath = current.LastAiSrtPath;

                // Load OutputDirectory with fallback to default
                Logger.Info("📁 LOAD SETTINGS: Loading OutputDirectory from settings...");
                Logger.Info("📁 LOAD SETTINGS: AiOutputDirectory from settings: '{AiOutputDir}' | IsNullOrEmpty: {IsEmpty}",
                    current.AiOutputDirectory, string.IsNullOrEmpty(current.AiOutputDirectory));

                if (!string.IsNullOrEmpty(current.AiOutputDirectory))
                {
                    Logger.Info("📁 LOAD SETTINGS: Setting OutputDirectory to: '{Dir}'", current.AiOutputDirectory);
                    OutputDirectory = current.AiOutputDirectory;
                    Logger.Info("✅ LOAD SETTINGS: OutputDirectory set successfully to: '{Dir}'", OutputDirectory);
                }
                else
                {
                    var defaultDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "cutV_AI_Naming");
                    Logger.Info("📁 LOAD SETTINGS: AiOutputDirectory empty, using default: '{DefaultDir}'", defaultDir);
                    OutputDirectory = defaultDir;
                    Logger.Info("✅ LOAD SETTINGS: OutputDirectory set to default: '{Dir}'", OutputDirectory);
                }

                Logger.Info("✅ NAMING TAB: Settings loaded thành công - Model='{Model}', Template='{Template}', Temperature={Temperature}, Output='{Output}'",
                    AiConfig.SelectedModel, AiConfig.SelectedTemplate, AiConfig.Temperature, OutputDirectory);

                // AUTO-SAVE PATTERN: Bật auto-save sau khi load settings xong
                _isInitializing = false;
                Logger.Info("🔄 AUTO-SAVE: Enabled after loading AI settings");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ NAMING TAB: Lỗi khi load settings");
                _isInitializing = false; // Vẫn phải bật auto-save dù có lỗi
            }
        }

        /// <summary>
        /// Chuẩn hóa tên model hiển thị: loại bỏ hậu tố "(free)" cũ nếu có
        /// </summary>
        private static string NormalizeModelName(string modelName)
        {
            if (string.IsNullOrEmpty(modelName)) return modelName;
            return modelName.EndsWith("(free)") ? modelName.Substring(0, modelName.Length - 6) : modelName;
        }

        /// <summary>
        /// Lưu settings - Pattern 1old
        /// ENHANCED: Detailed logging để debug model save issue
        /// </summary>
        private async Task SaveSettingsAsync()
        {
            try
            {
                // 🔍 DEBUG: Log trước khi save
                var currentModel = AiConfig.SelectedModel;
                var stackTrace = new System.Diagnostics.StackTrace(1, true);
                var callerFrame = stackTrace.GetFrame(0);
                var callerMethod = callerFrame?.GetMethod()?.Name ?? "Unknown";
                var callerLine = callerFrame?.GetFileLineNumber() ?? 0;

                Logger.Info("💾 SAVE DEBUG: About to save model '{Model}' | Caller: {Method}:{Line} | Thread: {Thread}",
                    currentModel, callerMethod, callerLine, System.Threading.Thread.CurrentThread.ManagedThreadId);

                // Save AI settings to AppSettings với proper formatting
                _settingsService.Current.AiSelectedModel = AiConfig.SelectedModel;
                _settingsService.Current.AiTemperature = Math.Round(AiConfig.Temperature, 1); // Fix floating point precision
                _settingsService.Current.AiMaxTokens = AiConfig.MaxTokens;
                _settingsService.Current.AiSelectedTemplate = AiConfig.SelectedTemplate; // String value, not object
                _settingsService.Current.AiCustomPrompt = AiConfig.CustomPrompt ?? "";

                // Lưu System Prompt vào settings
                _settingsService.Current.AiSystemPrompt = AiConfig.SystemPrompt ?? "";
                Logger.Info("💾 NAMING TAB: Saved System Prompt: '{SystemPrompt}'",
                    string.IsNullOrEmpty(AiConfig.SystemPrompt) ? "(empty)" : AiConfig.SystemPrompt.Substring(0, Math.Min(50, AiConfig.SystemPrompt.Length)) + "...");

                // Lưu System Prompt File Path vào settings
                _settingsService.Current.AiSystemPromptFilePath = AiConfig.SystemPromptFilePath ?? "";
                Logger.Info("💾 NAMING TAB: Saved System Prompt File Path: '{FilePath}'", AiConfig.SystemPromptFilePath);

                _settingsService.Current.LastAiSrtPath = AiConfig.TestSrtPath ?? "";

                // 🔍 DEBUG: Log chi tiết khi save OutputDirectory
                Logger.Info("💾 SAVE SETTINGS: About to save OutputDirectory...");
                Logger.Info("💾 SAVE SETTINGS: Current OutputDirectory property value: '{OutputDir}'", OutputDirectory);
                Logger.Info("💾 SAVE SETTINGS: Setting SettingsService.Current.AiOutputDirectory to: '{OutputDir}'", OutputDirectory ?? "");

                _settingsService.Current.AiOutputDirectory = OutputDirectory ?? "";

                Logger.Info("💾 SAVE SETTINGS: SettingsService.Current.AiOutputDirectory is now: '{AiOutputDir}'",
                    _settingsService.Current.AiOutputDirectory);

                // 🔍 DEBUG: Log sau khi set vào settings service
                Logger.Info("💾 SAVE DEBUG: Set to SettingsService - AiSelectedModel='{Model}'",
                    _settingsService.Current.AiSelectedModel);

                Logger.Info("💾 SAVE SETTINGS: Calling SettingsService.SaveAsync()...");
                await _settingsService.SaveAsync();
                Logger.Info("✅ SAVE SETTINGS: SettingsService.SaveAsync() completed successfully");

                // 🔍 DEBUG: Log sau khi save thành công
                Logger.Info("💾 NAMING TAB: AI settings saved successfully - Model={Model}, Template={Template}, Temperature={Temperature}",
                    AiConfig.SelectedModel, AiConfig.SelectedTemplate, Math.Round(AiConfig.Temperature, 1));

                // 🔍 VERIFY: Double check settings sau khi save
                Logger.Info("💾 SAVE VERIFY: SettingsService.Current.AiSelectedModel='{Model}' after save",
                    _settingsService.Current.AiSelectedModel);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ NAMING TAB: Lỗi khi save settings");
            }
        }

        /// <summary>
        /// Auto-save khi AI config thay đổi - Pattern 1old
        /// IMPROVED: Better handling của SelectedModel changes và race condition prevention
        /// ENHANCED: Detailed logging để debug model null issue
        /// </summary>
        private void OnAiConfigPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // 🔍 DEBUG: Log mọi property change với stack trace để tìm nguồn gốc
            var stackTrace = new System.Diagnostics.StackTrace(1, true);
            var callerFrame = stackTrace.GetFrame(0);
            var callerMethod = callerFrame?.GetMethod()?.Name ?? "Unknown";
            var callerLine = callerFrame?.GetFileLineNumber() ?? 0;

            Logger.Info("🔍 PROPERTY CHANGE: {PropertyName} changed, called from {Method}:{Line}",
                e.PropertyName, callerMethod, callerLine);

            // 🔍 SPECIAL DEBUG: Log chi tiết khi SelectedModel thay đổi
            if (e.PropertyName == nameof(AiConfig.SelectedModel))
            {
                var currentModel = AiConfig.SelectedModel;
                Logger.Warning("🚨 MODEL CHANGE DEBUG: SelectedModel changed to '{Model}' | Caller: {Method}:{Line} | IsInitializing: {IsInit} | IsRefreshing: {IsRefresh} | Thread: {Thread}",
                    currentModel, callerMethod, callerLine, _isInitializing, _isRefreshingModels, System.Threading.Thread.CurrentThread.ManagedThreadId);

                // 🔍 Log stack trace khi model bị set thành null
                if (string.IsNullOrEmpty(currentModel))
                {
                    Logger.Error("💥 MODEL NULL DEBUG: SelectedModel set to null/empty! Full stack trace:\n{StackTrace}",
                        stackTrace.ToString());
                }
            }

            // 🛡️ PROTECTION: Tránh save khi đang refresh models để prevent race condition
            if (!_isInitializing && !_isRefreshingModels)
            {
                _ = SaveSettingsAsync();
                Logger.Info("🔄 AUTO-SAVE: AI Config property {PropertyName} changed, auto-saving settings", e.PropertyName);
            }
            else if (_isRefreshingModels)
            {
                Logger.Debug("🔄 AUTO-SAVE: Skipped save for {PropertyName} - refreshing models in progress", e.PropertyName);
            }
            else if (_isInitializing)
            {
                Logger.Debug("🔄 AUTO-SAVE: Skipped save for {PropertyName} - initializing in progress", e.PropertyName);
            }

            // Refresh command states when template selection changes
            if (e.PropertyName == nameof(AiConfig.SelectedTemplate))
            {
                DeleteTemplateCommand.RaiseCanExecuteChanged();
                EditTemplateCommand.RaiseCanExecuteChanged();
                UpdateCanGenerateNaming();
            }

            // 🔧 IMPROVED: Auto-connect when model selection changes với better validation
            if (e.PropertyName == nameof(AiConfig.SelectedModel) && !_isInitializing && !_isRefreshingModels)
            {
                var selectedModel = AiConfig.SelectedModel;
                Logger.Info("🔄 NAMING TAB: Model changed to '{Model}', checking availability in list: [{AvailableModels}]",
                    selectedModel, string.Join(", ", AiConfig.AvailableModels.Take(3)) + (AiConfig.AvailableModels.Count > 3 ? "..." : ""));

                // 🛡️ PROTECTION: Validate selected model không null/empty
                if (string.IsNullOrEmpty(selectedModel))
                {
                    Logger.Warning("⚠️ NAMING TAB: Selected model is null/empty, setting status to Offline");
                    AiConfig.ConnectionStatus = OllamaConnectionStatus.Offline;
                }
                // Check if selected model is in available models list
                else if (AiConfig.AvailableModels.Contains(selectedModel))
                {
                    Logger.Info("✅ NAMING TAB: Selected model '{Model}' is available, setting status to Online", selectedModel);
                    AiConfig.ConnectionStatus = OllamaConnectionStatus.Online;

                    // NEW: Load model profile when model changes
                    LoadModelProfile(selectedModel);
                }
                else
                {
                    Logger.Warning("❌ NAMING TAB: Selected model '{Model}' NOT in available list, setting status to Offline", selectedModel);
                    AiConfig.ConnectionStatus = OllamaConnectionStatus.Offline;

                    // 🔧 IMPROVED: Provide more helpful information
                    if (AiConfig.AvailableModels.Any())
                    {
                        Logger.Info("ℹ️ NAMING TAB: Available models: [{Models}]. User should manually refresh if needed",
                            string.Join(", ", AiConfig.AvailableModels.Take(3)) + (AiConfig.AvailableModels.Count > 3 ? "..." : ""));
                    }
                    else
                    {
                        Logger.Info("ℹ️ NAMING TAB: No models available. User should check AI provider configuration");
                    }
                }

                // Update CanGenerateNaming when connection status changes
                UpdateCanGenerateNaming();
            }

            // Auto-save settings when properties change
            if (!_isInitializing && !_isLoadingProfile && !string.IsNullOrEmpty(AiConfig.SelectedModel))
            {
                var profileProperties = new[]
                {
                    nameof(AiConfig.Temperature), nameof(AiConfig.MaxTokens),
                    nameof(AiConfig.TopP), nameof(AiConfig.TopK), nameof(AiConfig.FrequencyPenalty),
                    nameof(AiConfig.PresencePenalty), nameof(AiConfig.StopSequences),
                    nameof(AiConfig.Seed), nameof(AiConfig.UseJsonMode)
                };

                var settingsProperties = new[]
                {
                    nameof(AiConfig.SystemPrompt)
                };

                if (profileProperties.Contains(e.PropertyName))
                {
                    _ = Task.Run(async () => await SaveCurrentModelProfileAsync());
                }
                else if (settingsProperties.Contains(e.PropertyName))
                {
                    _ = Task.Run(async () => await SaveSettingsAsync());
                }
            }

            // Update CanGenerateNaming when connection status changes directly
            if (e.PropertyName == nameof(AiConfig.ConnectionStatus))
            {
                UpdateCanGenerateNaming();
            }

            // Update CanGenerateNaming when selected model changes
            if (e.PropertyName == nameof(AiConfig.SelectedModel))
            {
                UpdateCanGenerateNaming();
            }
        }

        #endregion

        #region OpenRouter Settings

        /// <summary>
        /// Mở dialog cài đặt OpenRouter API Key
        /// </summary>
        private void OpenRouterSettings()
        {
            try
            {
                Logger.Info("⚙️ NAMING TAB: Opening OpenRouter settings dialog");

                // Get current settings
                var currentSettings = _openRouterService.GetCurrentSettings();

                // Create dialog with proper dependency injection
                // Use Serilog's Log.Logger as ILogger instance
                var dialog = new cutV.Views.OpenRouterSettingsDialog(_openRouterService, Log.Logger, currentSettings)
                {
                    Owner = Application.Current.MainWindow
                };

                // Show dialog and handle result
                var result = dialog.ShowDialog();
                if (result == true && dialog.WasSaved)
                {
                    Logger.Info("✅ NAMING TAB: OpenRouter settings saved successfully");

                    // Refresh models to include OpenRouter models if configured
                    _ = Task.Run(async () => await RefreshModelsAsync());
                }
                else
                {
                    Logger.Info("❌ NAMING TAB: OpenRouter settings dialog cancelled");
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 NAMING TAB: Error opening OpenRouter settings dialog");
                MessageBox.Show($"Lỗi khi mở cài đặt OpenRouter: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region Model Profile Management

        /// <summary>
        /// Load model profiles từ settings
        /// </summary>
        private void LoadModelProfiles()
        {
            try
            {
                _modelProfiles = _settingsService.Current.ModelProfiles ?? new Dictionary<string, ModelProfile>();
                Logger.Info("📋 MODEL PROFILES: Loaded {Count} profiles", _modelProfiles.Count);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ MODEL PROFILES: Error loading profiles");
                _modelProfiles = new Dictionary<string, ModelProfile>();
            }
        }

        /// <summary>
        /// Lưu model profile cho model hiện tại
        /// </summary>
        private async Task SaveCurrentModelProfileAsync()
        {
            if (_isLoadingProfile || string.IsNullOrEmpty(AiConfig.SelectedModel))
                return;

            try
            {
                var profile = new ModelProfile
                {
                    ModelId = AiConfig.SelectedModel,
                    Temperature = AiConfig.Temperature,
                    MaxTokens = AiConfig.MaxTokens,
                    TopP = AiConfig.TopP,
                    TopK = AiConfig.TopK,
                    FrequencyPenalty = AiConfig.FrequencyPenalty,
                    PresencePenalty = AiConfig.PresencePenalty,
                    StopSequences = AiConfig.StopSequences,
                    Seed = AiConfig.Seed,
                    UseJsonMode = AiConfig.UseJsonMode,
                    LastModified = DateTime.Now
                };

                _modelProfiles[AiConfig.SelectedModel] = profile;
                _settingsService.Current.ModelProfiles = _modelProfiles;
                await _settingsService.SaveAsync();

                Logger.Info("💾 MODEL PROFILES: Saved profile for model '{Model}'", AiConfig.SelectedModel);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ MODEL PROFILES: Error saving profile for model '{Model}'", AiConfig.SelectedModel);
            }
        }

        /// <summary>
        /// Load model profile cho model được chọn
        /// </summary>
        private void LoadModelProfile(string modelId)
        {
            if (string.IsNullOrEmpty(modelId) || _isLoadingProfile)
                return;

            try
            {
                _isLoadingProfile = true;

                if (_modelProfiles.TryGetValue(modelId, out var profile))
                {
                    // Load existing profile
                    AiConfig.Temperature = profile.Temperature;
                    AiConfig.MaxTokens = profile.MaxTokens;
                    AiConfig.TopP = profile.TopP;
                    AiConfig.TopK = profile.TopK;
                    AiConfig.FrequencyPenalty = profile.FrequencyPenalty;
                    AiConfig.PresencePenalty = profile.PresencePenalty;
                    AiConfig.StopSequences = profile.StopSequences;
                    AiConfig.Seed = profile.Seed;
                    AiConfig.UseJsonMode = profile.UseJsonMode;

                    Logger.Info("📋 MODEL PROFILES: Loaded existing profile for model '{Model}' - Temperature: {Temperature}", modelId, profile.Temperature);
                }
                else
                {
                    // Create và load default profile
                    var defaultProfile = ModelProfile.CreateDefault(modelId);
                    AiConfig.Temperature = defaultProfile.Temperature;
                    AiConfig.MaxTokens = defaultProfile.MaxTokens;
                    AiConfig.TopP = defaultProfile.TopP;
                    AiConfig.TopK = defaultProfile.TopK;
                    AiConfig.FrequencyPenalty = defaultProfile.FrequencyPenalty;
                    AiConfig.PresencePenalty = defaultProfile.PresencePenalty;
                    AiConfig.StopSequences = defaultProfile.StopSequences;
                    AiConfig.Seed = defaultProfile.Seed;
                    AiConfig.UseJsonMode = defaultProfile.UseJsonMode;

                    // Save default profile
                    _modelProfiles[modelId] = defaultProfile;
                    _ = Task.Run(async () => await SaveCurrentModelProfileAsync());

                    Logger.Info("🆕 MODEL PROFILES: Created default profile for model '{Model}' - Temperature: {Temperature}", modelId, defaultProfile.Temperature);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ MODEL PROFILES: Error loading profile for model '{Model}'", modelId);
            }
            finally
            {
                _isLoadingProfile = false;
            }
        }

        /// <summary>
        /// Reset model profile về default
        /// </summary>
        public void ResetCurrentModelToDefault()
        {
            if (string.IsNullOrEmpty(AiConfig.SelectedModel))
                return;

            try
            {
                var defaultProfile = ModelProfile.CreateDefault(AiConfig.SelectedModel);
                LoadModelProfile(AiConfig.SelectedModel); // This will create and load default
                Logger.Info("🔄 MODEL PROFILES: Reset model '{Model}' to default settings", AiConfig.SelectedModel);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ MODEL PROFILES: Error resetting model '{Model}' to default", AiConfig.SelectedModel);
            }
        }

        /// <summary>
        /// Reset chỉ temperature về giá trị khuyến nghị của nhà cung cấp - ĐƠN GIẢN HÓA
        /// </summary>
        public void ResetTemperatureToDefault()
        {
            if (string.IsNullOrEmpty(AiConfig.SelectedModel))
                return;

            try
            {
                var defaultProfile = ModelProfile.CreateDefault(AiConfig.SelectedModel);
                AiConfig.Temperature = defaultProfile.Temperature;
                Logger.Info("🌡️ TEMPERATURE: Reset temperature for model '{Model}' to {Temperature}",
                           AiConfig.SelectedModel, defaultProfile.Temperature);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ TEMPERATURE: Error resetting temperature for model '{Model}'", AiConfig.SelectedModel);
            }
        }

        /// <summary>
        /// Lưu model profile thủ công (khi user click nút Lưu)
        /// </summary>
        public void SaveCurrentModelProfileManual()
        {
            if (string.IsNullOrEmpty(AiConfig.SelectedModel))
                return;

            try
            {
                _ = Task.Run(async () => await SaveCurrentModelProfileAsync());

                // Show feedback to user
                Logger.Info("💾 MODEL PROFILES: Manual save triggered for model '{Model}'", AiConfig.SelectedModel);

                // Optional: Show toast notification or status message
                // MessageBox.Show("Đã lưu cài đặt!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ MODEL PROFILES: Error in manual save for model '{Model}'", AiConfig.SelectedModel);
            }
        }

        #endregion

        #region Template Management

        /// <summary>
        /// Thêm template mới
        /// </summary>
        private void AddTemplate()
        {
            try
            {
                Logger.Info("➕ TEMPLATE: Opening add template dialog");

                var dialog = new cutV.Views.TemplateManagementDialog()
                {
                    Owner = Application.Current.MainWindow
                };

                if (dialog.ShowDialog() == true)
                {
                    var newTemplate = dialog.GetTemplate();

                    // Kiểm tra trùng tên
                    if (AvailableTemplates.Any(t => t.Name.Equals(newTemplate.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        MessageBox.Show($"Template với tên '{newTemplate.Name}' đã tồn tại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // Thêm vào danh sách
                    var promptTemplate = new PromptTemplate
                    {
                        Name = newTemplate.Name,
                        Template = newTemplate.Template,
                        Description = newTemplate.Description,
                        IsEditable = true
                    };

                    AvailableTemplates.Add(promptTemplate);

                    // Lưu vào settings
                    SaveCustomTemplate(newTemplate);

                    // Chọn template mới
                    AiConfig.SelectedTemplate = newTemplate.Name;

                    Logger.Info("✅ TEMPLATE: Added new template '{TemplateName}'", newTemplate.Name);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ TEMPLATE: Error adding template");
                MessageBox.Show("Có lỗi khi thêm template!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Xóa template hiện tại
        /// </summary>
        private void DeleteTemplate()
        {
            try
            {
                var selectedTemplate = AiConfig.SelectedTemplate;

                if (AvailableTemplates.Count <= 1)
                {
                    MessageBox.Show("Phải có ít nhất 1 template", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var result = MessageBox.Show($"Bạn có chắc muốn xóa template '{selectedTemplate}'?",
                    "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    // Xóa khỏi danh sách
                    var templateToRemove = AvailableTemplates.FirstOrDefault(t => t.Name == selectedTemplate);
                    if (templateToRemove != null)
                    {
                        AvailableTemplates.Remove(templateToRemove);
                    }

                    // Xóa khỏi settings
                    RemoveCustomTemplate(selectedTemplate);

                    // Chọn template đầu tiên còn lại
                    AiConfig.SelectedTemplate = AvailableTemplates.FirstOrDefault()?.Name ?? "";

                    Logger.Info("🗑️ TEMPLATE: Deleted template '{TemplateName}'", selectedTemplate);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ TEMPLATE: Error deleting template");
                MessageBox.Show("Có lỗi khi xóa template!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Chỉnh sửa template hiện tại
        /// </summary>
        private void EditTemplate()
        {
            try
            {
                var selectedTemplate = AiConfig.SelectedTemplate;
                var template = AvailableTemplates.FirstOrDefault(t => t.Name == selectedTemplate);

                if (template == null) return;

                Logger.Info("✏️ TEMPLATE: Opening edit template dialog for '{TemplateName}'", selectedTemplate);

                // Tạo CustomPromptTemplate từ PromptTemplate hiện tại
                var customTemplate = new Services.CustomPromptTemplate
                {
                    Name = template.Name,
                    Template = template.Template,
                    Description = template.Description
                };

                var dialog = new cutV.Views.TemplateManagementDialog(customTemplate)
                {
                    Owner = Application.Current.MainWindow
                };

                if (dialog.ShowDialog() == true)
                {
                    var updatedTemplate = dialog.GetTemplate();

                    // Kiểm tra trùng tên (nếu đổi tên)
                    if (updatedTemplate.Name != selectedTemplate &&
                        AvailableTemplates.Any(t => t.Name.Equals(updatedTemplate.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        MessageBox.Show($"Template với tên '{updatedTemplate.Name}' đã tồn tại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // Cập nhật template
                    template.Name = updatedTemplate.Name;
                    template.Template = updatedTemplate.Template;
                    template.Description = updatedTemplate.Description;

                    // Xóa template cũ và thêm template mới vào settings
                    RemoveCustomTemplate(selectedTemplate);
                    SaveCustomTemplate(updatedTemplate);

                    // Cập nhật selection nếu tên thay đổi
                    if (updatedTemplate.Name != selectedTemplate)
                    {
                        AiConfig.SelectedTemplate = updatedTemplate.Name;
                    }

                    // Refresh binding
                    OnPropertyChanged(nameof(AvailableTemplates));

                    Logger.Info("✅ TEMPLATE: Updated template '{OldName}' -> '{NewName}'", selectedTemplate, updatedTemplate.Name);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ TEMPLATE: Error editing template");
                MessageBox.Show("Có lỗi khi chỉnh sửa template!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Kiểm tra có thể xóa template không
        /// </summary>
        private bool CanDeleteTemplate()
        {
            // Có thể xóa bất kỳ template nào, miễn là còn ít nhất 1 template
            return !string.IsNullOrEmpty(AiConfig.SelectedTemplate) && AvailableTemplates.Count > 1;
        }

        /// <summary>
        /// Kiểm tra có thể chỉnh sửa template không
        /// </summary>
        private bool CanEditTemplate()
        {
            var selectedTemplate = AvailableTemplates.FirstOrDefault(t => t.Name == AiConfig.SelectedTemplate);
            return selectedTemplate != null && selectedTemplate.IsEditable;
        }

        /// <summary>
        /// Lưu custom template vào settings
        /// </summary>
        private void SaveCustomTemplate(Services.CustomPromptTemplate template)
        {
            var customTemplates = _settingsService.Current.CustomTemplates ?? new List<Services.CustomPromptTemplate>();

            // Xóa template cũ nếu có (để cập nhật)
            customTemplates.RemoveAll(t => t.Name.Equals(template.Name, StringComparison.OrdinalIgnoreCase));

            // Thêm template mới
            customTemplates.Add(template);

            _settingsService.Current.CustomTemplates = customTemplates;
            _ = SaveSettingsAsync();
        }

        /// <summary>
        /// Xóa custom template khỏi settings
        /// </summary>
        private void RemoveCustomTemplate(string templateName)
        {
            var customTemplates = _settingsService.Current.CustomTemplates ?? new List<Services.CustomPromptTemplate>();
            customTemplates.RemoveAll(t => t.Name.Equals(templateName, StringComparison.OrdinalIgnoreCase));
            _settingsService.Current.CustomTemplates = customTemplates;
            _ = SaveSettingsAsync();
        }

        #endregion

        #region Cleanup

        public void Dispose()
        {
            _cancellationTokenSource?.Dispose();
            Logger.Info("🗑️ NAMING TAB: ViewModel disposed");
        }

        #endregion
    }
}
