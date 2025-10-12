using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using cutV.Commands;
using cutV.Models;
using cutV.Services;
using cutV.Services.Interfaces;
using cutV.Utils;
using Serilog;

namespace cutV.ViewModels
{
    /// <summary>
    /// ViewModel chính cho MainWindow
    /// </summary>
    public class MainViewModel : BaseViewModel
    {
        private readonly IVideoProcessor _videoProcessor;
        private readonly SrtParser _srtParser;
        private readonly SettingsService _settingsService;
        private readonly IOpenRouterService _openRouterService;
        private readonly IAiRouter _aiRouter;
        private CancellationTokenSource? _cancellationTokenSource;
        private bool _isCancelling = false;

        private string _videoFilePath = string.Empty;
        private string _srtFilePath = string.Empty;
        private string _outputDirectory = string.Empty;
        private bool _isInitializing = true;  // Pattern 1old: Flag để tránh auto-save khi load
        private double _progressPercentage;
        private string _currentTask = string.Empty;
        private ProcessingResult? _lastResult;

        // Elapsed time tracking
        private string _elapsedTime = "00:00";
        private bool _showProgress = false;
        private Stopwatch? _processingStopwatch;
        private DispatcherTimer? _elapsedTimer;

        // Progress completion tracking
        private bool _isProgressCompleted = false;
        private string _progressText = "0%";
        private string _currentModel = "No model";
        private string _creditBalance = "0";

        public MainViewModel(IVideoProcessor videoProcessor, SrtParser srtParser, SettingsService settingsService, IOpenRouterService openRouterService, IAiRouter aiRouter, McpSettingsViewModel mcpSettingsViewModel, SrtTabViewModel srtTabViewModel)
        {
            _videoProcessor = videoProcessor ?? throw new ArgumentNullException(nameof(videoProcessor));
            _srtParser = srtParser ?? throw new ArgumentNullException(nameof(srtParser));
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _openRouterService = openRouterService ?? throw new ArgumentNullException(nameof(openRouterService));
            _aiRouter = aiRouter ?? throw new ArgumentNullException(nameof(aiRouter));

            // Khởi tạo collections
            DetectedScenes = new ObservableCollection<SceneSegment>();
            ProcessingConfiguration = new ProcessingConfiguration();

            // Khởi tạo commands TRƯỚC khi load settings
            SelectVideoCommand = new RelayCommand(SelectVideoFile);
            SelectSrtCommand = new RelayCommand(SelectSrtFile);
            SelectOutputDirectoryCommand = new RelayCommand(SelectOutputDirectory);
            StartProcessingCommand = new AsyncCommand(StartProcessingAsync, CanStartProcessing);
            CancelProcessingCommand = new RelayCommand(CancelProcessing, CanCancelProcessing);

            // Thiết lập giá trị mặc định TRƯỚC khi load settings
            OutputDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "VideoScenes");

            // Load settings sync để UI hiển thị ngay - Pattern 1old (sẽ override defaults nếu có)
            LoadSettingsSync();

            SaveSettingsCommand = new AsyncCommand(SaveSettingsAsync);

            // Đăng ký events
            _videoProcessor.ProgressChanged += OnProgressChanged;
            _videoProcessor.StatusChanged += OnStatusChanged;
            // REMOVED: ProcessingConfiguration event - không cần thiết như 2old

            // Khởi tạo NamingTabViewModel với SettingsService
            NamingTabViewModel = new NamingTabViewModel(_srtParser, _settingsService, _openRouterService, _aiRouter);

            // Khởi tạo McpSettingsViewModel
            McpSettingsViewModel = mcpSettingsViewModel ?? throw new ArgumentNullException(nameof(mcpSettingsViewModel));

            // Khởi tạo ChatTabViewModel với dependency injection (including MCP)
            ChatTabViewModel = new ChatTabViewModel(_aiRouter, NamingTabViewModel, McpSettingsViewModel);

            // Khởi tạo SrtTabViewModel
            SrtTabViewModel = srtTabViewModel ?? throw new ArgumentNullException(nameof(srtTabViewModel));

            // Subscribe to model changes để update CurrentModel display
            NamingTabViewModel.AiConfig.PropertyChanged += OnAiConfigPropertyChanged;

            // Initialize current model display
            UpdateCurrentModelDisplay();

            // Load credit balance
            _ = LoadCreditBalanceAsync();
        }

        #region Properties

        /// <summary>
        /// Đường dẫn file video
        /// </summary>
        public string VideoFilePath
        {
            get => _videoFilePath;
            set
            {
                if (SetPropertyWithAutoSave(ref _videoFilePath, value))
                {
                    OnPropertyChanged(nameof(HasVideoFile));
                    OnPropertyChanged(nameof(HasVideo));
                    StartProcessingCommand.RaiseCanExecuteChanged();

                    // Reset progress khi chọn video mới
                    if (!_isInitializing)
                    {
                        ResetProgress();
                        ShowProgress = false; // Ẩn progress khi chưa bắt đầu xử lý
                    }

                    // Update FPS khi load video mới
                    _ = Task.Run(async () => await UpdateVideoFpsAsync(value));
                }
            }
        }

        /// <summary>
        /// Đường dẫn file SRT
        /// </summary>
        public string SrtFilePath
        {
            get => _srtFilePath;
            set
            {
                if (SetPropertyWithAutoSave(ref _srtFilePath, value))
                {
                    OnPropertyChanged(nameof(HasSrtFile));
                }
            }
        }

        /// <summary>
        /// Thư mục output
        /// </summary>
        public string OutputDirectory
        {
            get => _outputDirectory;
            set => SetPropertyWithAutoSave(ref _outputDirectory, value);
        }

        /// <summary>
        /// Phần trăm tiến độ (0-100)
        /// </summary>
        public double ProgressPercentage
        {
            get => _progressPercentage;
            set => SetProperty(ref _progressPercentage, value);
        }

        /// <summary>
        /// Tác vụ hiện tại
        /// </summary>
        public string CurrentTask
        {
            get => _currentTask;
            set => SetProperty(ref _currentTask, value);
        }

        /// <summary>
        /// Thời gian đã trôi qua từ khi bắt đầu xử lý
        /// </summary>
        public string ElapsedTime
        {
            get => _elapsedTime;
            set => SetProperty(ref _elapsedTime, value);
        }

        /// <summary>
        /// Hiển thị thanh tiến trình (thay thế IsBusy cho ProgressBar visibility)
        /// </summary>
        public bool ShowProgress
        {
            get => _showProgress;
            set => SetProperty(ref _showProgress, value);
        }

        /// <summary>
        /// Trạng thái hoàn thành xử lý (dừng animation khi true)
        /// </summary>
        public bool IsProgressCompleted
        {
            get => _isProgressCompleted;
            set => SetProperty(ref _isProgressCompleted, value);
        }

        /// <summary>
        /// Text hiển thị trong ProgressBar (ví dụ: "Hoàn thành - 100%")
        /// </summary>
        public string ProgressText
        {
            get => _progressText;
            set => SetProperty(ref _progressText, value);
        }

        /// <summary>
        /// Danh sách scenes đã phát hiện
        /// </summary>
        public ObservableCollection<SceneSegment> DetectedScenes { get; }

        /// <summary>
        /// Cấu hình xử lý
        /// </summary>
        public ProcessingConfiguration ProcessingConfiguration { get; }

        /// <summary>
        /// ViewModel cho tab AI Naming
        /// </summary>
        public NamingTabViewModel NamingTabViewModel { get; private set; }

        /// <summary>
        /// ViewModel cho tab Chat
        /// </summary>
        public ChatTabViewModel ChatTabViewModel { get; private set; }

        /// <summary>
        /// ViewModel cho tab MCP Settings
        /// </summary>
        public McpSettingsViewModel McpSettingsViewModel { get; private set; }



        /// <summary>
        /// ViewModel cho tab SRT
        /// </summary>
        public SrtTabViewModel SrtTabViewModel { get; private set; }

        /// <summary>
        /// Current video FPS for frame conversion
        /// </summary>
        public double CurrentVideoFps { get; private set; } = cutV.Utils.DurationConverter.DEFAULT_FPS;

        /// <summary>
        /// Có video hay không (để enable/disable slider)
        /// </summary>
        public bool HasVideo => !string.IsNullOrEmpty(VideoFilePath) && File.Exists(VideoFilePath);

        /// <summary>
        /// Current AI model name
        /// </summary>
        public string CurrentModel
        {
            get => _currentModel;
            set => SetProperty(ref _currentModel, value);
        }

        /// <summary>
        /// Credit balance
        /// </summary>
        public string CreditBalance
        {
            get => _creditBalance;
            set => SetProperty(ref _creditBalance, value);
        }

        // REMOVED: Smart display properties - không cần thiết như 2old

        /// <summary>
        /// Thông tin video để hiển thị trong UI
        /// </summary>
        public VideoInfoDisplay VideoInfoDisplay { get; } = new VideoInfoDisplay();

        /// <summary>
        /// Có file video không
        /// </summary>
        public bool HasVideoFile => !string.IsNullOrEmpty(VideoFilePath) && File.Exists(VideoFilePath);

        /// <summary>
        /// Có file SRT không
        /// </summary>
        public bool HasSrtFile => !string.IsNullOrEmpty(SrtFilePath) && File.Exists(SrtFilePath);

        /// <summary>
        /// Kết quả xử lý cuối cùng
        /// </summary>
        public ProcessingResult? LastResult
        {
            get => _lastResult;
            set => SetProperty(ref _lastResult, value);
        }

        #endregion

        #region Credit and Model Display

        /// <summary>
        /// Handle AI config property changes để update model display
        /// </summary>
        private void OnAiConfigPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(NamingTabViewModel.AiConfig.SelectedModel))
            {
                UpdateCurrentModelDisplay();
            }
        }

        /// <summary>
        /// Update current model display
        /// </summary>
        private void UpdateCurrentModelDisplay()
        {
            try
            {
                var selectedModel = NamingTabViewModel.AiConfig.SelectedModel;
                CurrentModel = !string.IsNullOrEmpty(selectedModel) ? selectedModel : "No model";
                Logger.Info("🏷️ MAIN: Updated current model display: {Model}", CurrentModel);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ MAIN: Error updating current model display");
                CurrentModel = "Error";
            }
        }

        /// <summary>
        /// Load credit balance from OpenRouter API
        /// </summary>
        private async Task LoadCreditBalanceAsync()
        {
            try
            {
                Logger.Info("💰 MAIN: Loading credit balance...");

                // Gọi OpenRouter API để lấy credit balance
                var creditsData = await _openRouterService.GetCreditsAsync();

                if (creditsData != null)
                {
                    // Format remaining credits giống như trong OpenRouter settings dialog
                    var remainingCredits = creditsData.RemainingCredits;
                    CreditBalance = remainingCredits.ToString("F4"); // Format: 7.5000 (4 decimal places)
                    Logger.Info("✅ MAIN: Credit balance loaded: ${Balance} (Total: ${Total}, Used: ${Used})",
                        CreditBalance, creditsData.TotalCredits.ToString("F4"), creditsData.TotalUsage.ToString("F4"));
                }
                else
                {
                    CreditBalance = "N/A";
                    Logger.Warning("⚠️ MAIN: Failed to load credit balance - API returned null");
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ MAIN: Error loading credit balance");
                CreditBalance = "Error";
            }
        }

        /// <summary>
        /// Refresh credit balance (có thể gọi sau khi sử dụng AI)
        /// </summary>
        public async Task RefreshCreditBalanceAsync()
        {
            await LoadCreditBalanceAsync();
        }

        #endregion

        #region Commands

        public RelayCommand SelectVideoCommand { get; }
        public RelayCommand SelectSrtCommand { get; }
        public RelayCommand SelectOutputDirectoryCommand { get; }
        public AsyncCommand StartProcessingCommand { get; }
        public RelayCommand CancelProcessingCommand { get; }

        public AsyncCommand SaveSettingsCommand { get; }

        #endregion

        #region Command Methods

        private void SelectVideoFile()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Chọn file video",
                Filter = "Video files (*.mp4;*.avi;*.mkv;*.mov)|*.mp4;*.avi;*.mkv;*.mov|All files (*.*)|*.*",
                CheckFileExists = true
            };

            if (dialog.ShowDialog() == true)
            {
                VideoFilePath = dialog.FileName;
                var fileName = Path.GetFileName(VideoFilePath);
                // Thu ngắn tên file nếu quá dài
                if (fileName.Length > 70)
                {
                    fileName = fileName.Substring(0, 67) + "...";
                }
                StatusMessage = $"Đã chọn video: {fileName}";
            }
        }

        private void SelectSrtFile()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Chọn file SRT",
                Filter = "SRT files (*.srt)|*.srt|All files (*.*)|*.*",
                CheckFileExists = true
            };

            if (dialog.ShowDialog() == true)
            {
                SrtFilePath = dialog.FileName;
                var fileName = Path.GetFileName(SrtFilePath);
                // Thu ngắn tên file nếu quá dài
                if (fileName.Length > 70)
                {
                    fileName = fileName.Substring(0, 67) + "...";
                }
                StatusMessage = $"Đã chọn SRT: {fileName}";
            }
        }

        private void SelectOutputDirectory()
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Chọn thư mục lưu kết quả",
                FileName = "Chọn thư mục này", // Filename will be ignored
                DefaultExt = "",
                Filter = "Folder|*.folder", // This will be ignored
                CheckFileExists = false,
                CheckPathExists = true
            };

            if (dialog.ShowDialog() == true)
            {
                OutputDirectory = System.IO.Path.GetDirectoryName(dialog.FileName) ?? string.Empty;
                StatusMessage = $"Thư mục output: {OutputDirectory}";
            }
        }

        private async Task StartProcessingAsync()
        {
            try
            {
                IsBusy = true;
                DetectedScenes.Clear();
                _cancellationTokenSource = new CancellationTokenSource();

                // Reset và bắt đầu elapsed timer
                ResetProgress();
                StartElapsedTimer();

                // Tạo thư mục output nếu chưa có
                if (!Directory.Exists(OutputDirectory))
                {
                    Directory.CreateDirectory(OutputDirectory);
                }

                // Bắt đầu xử lý
                var result = await _videoProcessor.ProcessVideoAsync(
                    VideoFilePath,
                    HasSrtFile ? SrtFilePath : null,
                    OutputDirectory,
                    ProcessingConfiguration,
                    _cancellationTokenSource.Token);

                // Cập nhật UI với kết quả
                LastResult = result;
                foreach (var scene in result.DetectedScenes)
                {
                    DetectedScenes.Add(scene);
                }

                StatusMessage = result.IsSuccessful
                    ? $"Hoàn thành! Đã tạo {result.GeneratedFiles.Count} file video."
                    : $"Có lỗi: {result.ErrorMessage}";

                // Bỏ dialog popup - chỉ hiển thị status message
                // if (result.IsSuccessful)
                // {
                //     MessageBox.Show(result.GenerateSummaryReport(), "Kết quả xử lý",
                //                   MessageBoxButton.OK, MessageBoxImage.Information);
                // }
            }
            catch (OperationCanceledException)
            {
                Log.Information("✅ PROCESSING: Đã hủy xử lý thành công");
                StatusMessage = "Đã hủy xử lý";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Lỗi: {ex.Message}";
                MessageBox.Show($"Có lỗi xảy ra:\n{ex.Message}", "Lỗi", 
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                try
                {
                    Log.Information("🧹 CLEANUP: Bắt đầu cleanup...");

                    IsBusy = false;
                    _isCancelling = false; // Reset cancel flag

                    // Stop timer nhưng giữ hiển thị progress
                    StopElapsedTimer();
                    // Không reset ProgressPercentage và CurrentTask để giữ hiển thị

                    if (_cancellationTokenSource != null)
                    {
                        Log.Information("🧹 CLEANUP: Disposing CancellationTokenSource...");
                        _cancellationTokenSource.Dispose();
                        _cancellationTokenSource = null;
                        Log.Information("🧹 CLEANUP: CancellationTokenSource disposed");
                    }

                    Log.Information("🧹 CLEANUP: Hoàn thành cleanup");
                }
                catch (ObjectDisposedException)
                {
                    // Normal case - objects đã bị dispose
                    Log.Information("✅ CLEANUP: Objects đã được dispose trước đó (bình thường)");
                }
                catch (Exception ex)
                {
                    Log.Warning(ex, "⚠️ CLEANUP: Exception trong cleanup (không ảnh hưởng chức năng)");
                }
            }
        }

        private bool CanStartProcessing()
        {
            return HasVideoFile && !IsBusy && !string.IsNullOrEmpty(OutputDirectory);
        }

        private void CancelProcessing()
        {
            try
            {
                Log.Information("🚫 CANCEL: Bắt đầu hủy xử lý...");

                // Set flag để prevent multiple cancels
                _isCancelling = true;

                if (_cancellationTokenSource != null && !_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    _cancellationTokenSource.Cancel();
                    Log.Information("✅ CANCEL: Đã gửi signal hủy thành công");
                }
                else
                {
                    Log.Information("✅ CANCEL: CancellationTokenSource đã được hủy trước đó");
                }

                // Cancel all FFmpeg processes
                _videoProcessor.CancelAllOperations();
                Log.Information("✅ CANCEL: Đã hủy tất cả FFmpeg processes");

                StatusMessage = "Đang hủy xử lý...";
                Log.Information("✅ CANCEL: Hoàn thành hủy xử lý thành công");
            }
            catch (ObjectDisposedException)
            {
                // Normal case - CancellationTokenSource đã bị dispose
                Log.Information("✅ CANCEL: CancellationTokenSource đã được dispose (bình thường)");
                StatusMessage = "Đã hủy xử lý";
            }
            catch (Exception ex)
            {
                // Chỉ log warning cho các exception không quan trọng
                Log.Warning(ex, "⚠️ CANCEL: Exception khi hủy xử lý (không ảnh hưởng chức năng)");
                StatusMessage = "Đã hủy xử lý";
            }
        }

        private bool CanCancelProcessing()
        {
            return IsBusy && _cancellationTokenSource != null && !_isCancelling;
        }



        #endregion

        #region Auto-Save Pattern - Pattern 1old

        /// <summary>
        /// Override để thêm auto-save logic - Pattern 1old
        /// </summary>
        protected override void OnPropertyChangedWithAutoSave(string? propertyName)
        {
            // AUTO-SAVE PATTERN: Tự động save settings khi property thay đổi (trừ khi đang initialize)
            if (!_isInitializing)
            {
                _ = SaveSettingsAsync();
                Log.Information("🔄 AUTO-SAVE: Property {PropertyName} changed, auto-saving settings", propertyName);
            }
        }

        #endregion

        #region Settings Management - Pattern 1old

        /// <summary>
        /// Load settings sync để UI hiển thị ngay - Pattern 1old với debug
        /// </summary>
        private void LoadSettingsSync()
        {
            try
            {
                Log.Information("🎯 VIEWMODEL: Bắt đầu LoadSettingsSync trong MainViewModel constructor");
                StatusMessage = "Đang load settings...";

                // Load synchronously để tránh UI delay
                Task.Run(async () => await _settingsService.LoadAsync()).GetAwaiter().GetResult();
                Log.Information("🎯 VIEWMODEL: SettingsService.LoadAsync hoàn thành");

                // Debug: Log giá trị đã load từ service
                var current = _settingsService.Current;
                Log.Information("🔍 VIEWMODEL: Settings từ service - Video='{Video}', Srt='{Srt}', Output='{Output}'",
                    current.LastVideoPath, current.LastSrtPath, current.LastOutputDirectory);
                StatusMessage = $"Service loaded: Threshold={current.SceneThreshold}, MinDuration={current.MinSceneDuration}, VideoPath='{current.LastVideoPath}'";

                // Load settings theo thứ tự mới: checkbox trước, slider sau
                ProcessingConfiguration.AutoNameFromSrt = current.AutoNameFromSrt;
                ProcessingConfiguration.SceneThreshold = current.SceneThreshold;
                ProcessingConfiguration.MinSceneDuration = current.MinSceneDuration;
                ProcessingConfiguration.OutputQuality = current.OutputQuality;
                ProcessingConfiguration.SelectedEncodingMethod = current.SelectedEncodingMethod;
                ProcessingConfiguration.SelectedCodec = current.SelectedCodec;

                // Load đường dẫn với debug chi tiết
                Log.Information("🔍 VIEWMODEL: Trước khi load paths - Video='{Video}', Srt='{Srt}', Output='{Output}'",
                    VideoFilePath, SrtFilePath, OutputDirectory);
                StatusMessage = $"🔍 DEBUG: Trước khi load paths - Video='{VideoFilePath}', Srt='{SrtFilePath}', Output='{OutputDirectory}'";

                Log.Information("🚀 VIEWMODEL: BẮT ĐẦU load paths từ settings...");
                Log.Information("🔍 VIEWMODEL: Checking LastVideoPath: '{Path}', IsNullOrEmpty: {IsEmpty}",
                    current.LastVideoPath, string.IsNullOrEmpty(current.LastVideoPath));

                if (!string.IsNullOrEmpty(current.LastVideoPath))
                {
                    try
                    {
                        Log.Information("🔄 VIEWMODEL: Đang set VideoFilePath...");
                        VideoFilePath = current.LastVideoPath;
                        Log.Information("✅ VIEWMODEL: Video path set to: {VideoPath}", VideoFilePath);
                        StatusMessage = $"✅ Video loaded: {VideoFilePath}";
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "❌ VIEWMODEL: Lỗi khi set VideoFilePath");
                        StatusMessage = $"❌ Lỗi set video path: {ex.Message}";
                    }
                }
                else
                {
                    Log.Warning("⚠️ VIEWMODEL: Video path empty in settings");
                    StatusMessage = "⚠️ Video path empty in settings";
                }

                if (!string.IsNullOrEmpty(current.LastSrtPath))
                {
                    SrtFilePath = current.LastSrtPath;
                    StatusMessage += $" | ✅ Srt loaded: {SrtFilePath}";
                }
                else
                {
                    StatusMessage += " | ⚠️ Srt path empty (OK)";
                }

                Log.Information("🔍 VIEWMODEL: Checking LastOutputDirectory: '{Path}', IsNullOrEmpty: {IsEmpty}",
                    current.LastOutputDirectory, string.IsNullOrEmpty(current.LastOutputDirectory));

                if (!string.IsNullOrEmpty(current.LastOutputDirectory))
                {
                    OutputDirectory = current.LastOutputDirectory;
                    Log.Information("✅ VIEWMODEL: Output directory set to: {OutputDir}", OutputDirectory);
                    StatusMessage += $" | ✅ Output loaded: {OutputDirectory}";
                }
                else
                {
                    Log.Warning("❌ VIEWMODEL: Output directory empty in settings!");
                    StatusMessage += " | ❌ Output directory empty!";
                }

                StatusMessage += $" | 🔍 Final - Video='{VideoFilePath}', Srt='{SrtFilePath}', Output='{OutputDirectory}'";

                // Force UI update
                OnPropertyChanged(nameof(ProcessingConfiguration));
                StatusMessage = "✅ Settings loaded thành công với debug info";

                // AUTO-SAVE PATTERN: Bật auto-save sau khi load settings xong - Pattern 1old
                _isInitializing = false;
                Log.Information("🔄 AUTO-SAVE: Enabled after loading settings");
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Lỗi khi load settings: {ex.Message}";
                _isInitializing = false;  // Vẫn phải bật auto-save dù có lỗi
            }
        }

        /// <summary>
        /// Lưu settings - Pattern 1old
        /// </summary>
        private async Task SaveSettingsAsync()
        {
            try
            {
                // Save theo thứ tự mới: checkbox trước, slider sau
                _settingsService.Current.AutoNameFromSrt = ProcessingConfiguration.AutoNameFromSrt;
                _settingsService.Current.SceneThreshold = ProcessingConfiguration.SceneThreshold;
                _settingsService.Current.MinSceneDuration = ProcessingConfiguration.MinSceneDuration;
                _settingsService.Current.OutputQuality = ProcessingConfiguration.OutputQuality;
                _settingsService.Current.SelectedEncodingMethod = ProcessingConfiguration.SelectedEncodingMethod;
                _settingsService.Current.SelectedCodec = ProcessingConfiguration.SelectedCodec;

                _settingsService.Current.LastVideoPath = VideoFilePath ?? "";
                _settingsService.Current.LastSrtPath = SrtFilePath ?? "";
                _settingsService.Current.LastOutputDirectory = OutputDirectory ?? "";

                await _settingsService.SaveAsync();
            }
            catch (Exception ex)
            {
                StatusMessage = $"Lỗi khi lưu settings: {ex.Message}";
            }
        }

        #endregion

        #region Event Handlers

        private void OnProgressChanged(object? sender, ProgressEventArgs e)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ProgressPercentage = e.Percentage;
                CurrentTask = e.CurrentTask;
                if (!string.IsNullOrEmpty(e.Message))
                {
                    StatusMessage = e.Message;
                }

                // Cập nhật progress text và completion status
                if (e.Percentage >= 100.0)
                {
                    IsProgressCompleted = true;
                    ProgressText = "Hoàn thành - 100%";
                }
                else if (e.Percentage > 0)
                {
                    ProgressText = $"{e.Percentage:F0}%";
                }
            });
        }

        private void OnStatusChanged(object? sender, StatusEventArgs e)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                StatusMessage = e.Message;
                if (e.IsError)
                {
                    MessageBox.Show(e.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            });
        }

        #endregion

        #region Drag & Drop Support

        /// <summary>
        /// Xử lý khi file được drop vào
        /// </summary>
        /// <param name="files">Danh sách file</param>
        public void HandleDroppedFiles(string[] files)
        {
            if (files == null || files.Length == 0)
                return;

            foreach (var file in files)
            {
                var extension = Path.GetExtension(file).ToLower();
                
                if (IsVideoFile(extension))
                {
                    VideoFilePath = file;
                    StatusMessage = $"Đã drop video: {Path.GetFileName(file)}";
                }
                else if (extension == ".srt")
                {
                    SrtFilePath = file;
                    StatusMessage = $"Đã drop SRT: {Path.GetFileName(file)}";
                }
            }
        }

        private bool IsVideoFile(string extension)
        {
            var videoExtensions = new[] { ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm" };
            return videoExtensions.Contains(extension);
        }

        #endregion

        #region Dual Mode Duration Methods

        /// <summary>
        /// Update video FPS khi load video mới
        /// </summary>
        /// <param name="fps">Frame rate từ video</param>
        public void UpdateVideoFps(double fps)
        {
            var oldFps = CurrentVideoFps;
            CurrentVideoFps = fps; // Đơn giản như 2old - không cần GetSafeFps
            Log.Information("🎬 Updated video FPS: {OldFps} → {NewFps}", oldFps, CurrentVideoFps);

            // REMOVED: Không auto-adjust như 2old - giữ nguyên MinSceneDuration
        }

        // REMOVED: Frame conversion logic - không cần thiết như 2old

        // REMOVED: Frame sync logic - không cần thiết như 2old

        /// <summary>
        /// Update FPS từ video file (async)
        /// </summary>
        private async Task UpdateVideoFpsAsync(string videoPath)
        {
            try
            {
                if (string.IsNullOrEmpty(videoPath) || !File.Exists(videoPath))
                {
                    // Reset video info display
                    VideoInfoDisplay.Reset();
                    return;
                }

                var videoInfo = await _videoProcessor.AnalyzeVideoAsync(videoPath);
                UpdateVideoFps(videoInfo.FrameRate);

                // Update video info display
                VideoInfoDisplay.UpdateFromVideoInfo(videoInfo, videoPath);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Không thể lấy FPS từ video: {VideoPath}", videoPath);
                // Fallback to default FPS
                UpdateVideoFps(cutV.Utils.DurationConverter.DEFAULT_FPS);

                // Show error in video info display - just reset to empty
                VideoInfoDisplay.Reset();
            }
        }

        // REMOVED: Auto-adjust FPS logic - không cần thiết như 2old

        // REMOVED: Frame validation logic - không cần thiết như 2old

        #endregion

        #region Elapsed Time Tracking

        /// <summary>
        /// Bắt đầu timer để track elapsed time
        /// </summary>
        private void StartElapsedTimer()
        {
            _processingStopwatch = Stopwatch.StartNew();
            _elapsedTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _elapsedTimer.Tick += UpdateElapsedTime;
            _elapsedTimer.Start();
            ShowProgress = true;
            Log.Information("⏱️ TIMER: Started elapsed time tracking");
        }

        /// <summary>
        /// Cập nhật elapsed time mỗi giây
        /// </summary>
        private void UpdateElapsedTime(object? sender, EventArgs e)
        {
            if (_processingStopwatch != null)
            {
                var elapsed = _processingStopwatch.Elapsed;
                ElapsedTime = elapsed.TotalHours >= 1
                    ? elapsed.ToString(@"hh\:mm\:ss")
                    : elapsed.ToString(@"mm\:ss");
            }
        }

        /// <summary>
        /// Dừng timer nhưng giữ hiển thị progress
        /// </summary>
        private void StopElapsedTimer()
        {
            _elapsedTimer?.Stop();
            _processingStopwatch?.Stop();
            // ShowProgress = true; // Giữ hiển thị thanh tiến trình
            Log.Information("⏱️ TIMER: Stopped elapsed time tracking at {ElapsedTime}", ElapsedTime);
        }

        /// <summary>
        /// Reset progress khi bắt đầu video mới
        /// </summary>
        private void ResetProgress()
        {
            _elapsedTimer?.Stop();
            _processingStopwatch?.Stop();
            ElapsedTime = "00:00";
            ProgressPercentage = 0;
            ShowProgress = true; // Hiển thị ngay khi bắt đầu

            // Reset completion status
            IsProgressCompleted = false;
            ProgressText = "0%";

            Log.Information("🔄 PROGRESS: Reset progress for new processing");
        }

        #endregion

    }
}
