using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AutoTrans
{
    /// <summary>
    /// TranslationPopupWindow - Popup hiển thị kết quả dịch thuật với design từ 2old
    /// </summary>
    public partial class TranslationPopupWindow : Window
    {
        private readonly ILogger<TranslationPopupWindow> _logger;
        private readonly SettingsService _settingsService;

        // Drag and resize state
        private bool _isDragging = false;
        private Point _dragStartPoint;

        // Auto-close timer
        private System.Windows.Threading.DispatcherTimer? _autoCloseTimer;
        private int _autoCloseSeconds = 10;

        // Position save timer (debounced)
        private System.Windows.Threading.DispatcherTimer? _positionSaveTimer;

        // Translation data
        private string _sourceText = "";
        private string _translatedText = "";
        private string _sourceLanguage = "";
        private string _targetLanguage = "";
        private string _translationEngine = "";

        // ViewModel (2old pattern)
        private TranslationPopupViewModel _viewModel;

        public TranslationPopupWindow(ILogger<TranslationPopupWindow> logger, SettingsService settingsService)
        {
            _logger = logger;
            _settingsService = settingsService;

            // Setup ViewModel
            _viewModel = new TranslationPopupViewModel();
            DataContext = _viewModel;

            InitializeComponent();

            // Setup command handlers (2old pattern)
            _viewModel.PropertyChanged += (s, e) => {
                if (e.PropertyName == nameof(_viewModel.IsPinned))
                {
                    Topmost = _viewModel.IsPinned;
                }
            };

            // Setup close command
            _viewModel.SetCloseAction(HidePopup);

            // Window event handlers
            Loaded += OnWindowLoaded;
            Closing += OnWindowClosing;
            LocationChanged += OnWindowLocationChanged;
            SizeChanged += OnWindowSizeChanged;

            // Mouse events for dragging
            DragOverlay.MouseLeftButtonDown += OnDragOverlayMouseDown;

            // Mouse events for auto-close timer control
            MouseEnter += (s, e) => PauseAutoCloseTimer();
            MouseLeave += (s, e) => ResumeAutoCloseTimer();

            _logger.LogInformation("TranslationPopupWindow initialized");
        }

        #region Properties

        public string SourceText
        {
            get => _sourceText;
            set
            {
                _sourceText = value;
                UpdateLanguageInfo();
            }
        }

        public string TranslatedText
        {
            get => _translatedText;
            set
            {
                _translatedText = value;
                TranslationTextBox.Text = value;
            }
        }

        public string SourceLanguage
        {
            get => _sourceLanguage;
            set
            {
                _sourceLanguage = value;
                UpdateLanguageInfo();
            }
        }

        public string TargetLanguage
        {
            get => _targetLanguage;
            set
            {
                _targetLanguage = value;
                UpdateLanguageInfo();
            }
        }

        public string TranslationEngine
        {
            get => _translationEngine;
            set
            {
                _translationEngine = value;
                UpdateLanguageInfo();
            }
        }

        #endregion

        #region Event Handlers

        private async void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Load saved position if available
                await LoadSavedPositionAsync();
                _logger.LogInformation("TranslationPopupWindow loaded");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during window load");
            }
        }

        private void OnWindowClosing(object sender, CancelEventArgs e)
        {
            try
            {
                // Hide instead of close để có thể reuse
                e.Cancel = true;
                HidePopup();
                
                _logger.LogDebug("TranslationPopupWindow closing cancelled, hidden instead");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during window closing");
            }
        }

        private void OnWindowLocationChanged(object sender, EventArgs e)
        {
            try
            {
                if (!_isDragging && IsLoaded)
                {
                    StartPositionSaveTimer();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during location change");
            }
        }

        private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
        {
            try
            {
                if (IsLoaded)
                {
                    StartPositionSaveTimer();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during size change");
            }
        }

        private void OnDragOverlayMouseDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    _isDragging = true;
                    _dragStartPoint = e.GetPosition(this);
                    DragMove();
                    _isDragging = false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during drag");
            }
        }

        // Legacy event handlers - replaced by ViewModel commands (2old pattern)
        private async void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            // Copy functionality now handled by ViewModel
            try
            {
                if (!string.IsNullOrEmpty(_viewModel.TranslatedText))
                {
                    Clipboard.SetText(_viewModel.TranslatedText);
                    _logger.LogInformation($"Text copied to clipboard: {_viewModel.TranslatedText.Length} characters");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to copy text to clipboard");
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            // Close functionality now handled by ViewModel
            HidePopup();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Show popup với translation data
        /// </summary>
        public void ShowWithTranslation(string sourceText, string translatedText,
            string sourceLanguage = "", string targetLanguage = "", string translationEngine = "")
        {
            try
            {
                // Update internal data
                SourceText = sourceText;
                TranslatedText = translatedText;
                SourceLanguage = sourceLanguage;
                TargetLanguage = targetLanguage;
                TranslationEngine = translationEngine;

                // Update ViewModel (2old pattern)
                _viewModel.UpdateTranslation(translatedText, sourceLanguage, targetLanguage, translationEngine);

                ShowPopup();

                _logger.LogInformation($"Popup shown with translation: {sourceText} -> {translatedText}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to show popup with translation");
            }
        }

        /// <summary>
        /// Show popup với auto-close timer
        /// </summary>
        public async void ShowPopup()
        {
            try
            {
                Visibility = Visibility.Visible;
                Show();
                Activate();

                await StartAutoCloseTimerAsync();

                _logger.LogInformation("Popup shown");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to show popup");
            }
        }

        /// <summary>
        /// Hide popup
        /// </summary>
        public void HidePopup()
        {
            try
            {
                StopAutoCloseTimer();
                Hide();
                Visibility = Visibility.Hidden;
                
                _logger.LogInformation("Popup hidden");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to hide popup");
            }
        }

        #endregion

        #region Private Methods

        private void UpdateLanguageInfo()
        {
            try
            {
                // Find language info TextBlock in XAML
                var languageInfoTextBlock = FindName("LanguageInfoTextBlock") as TextBlock;
                if (languageInfoTextBlock != null)
                {
                    var sourceDisplay = string.IsNullOrEmpty(_sourceLanguage) ? "AUTO" : _sourceLanguage.ToUpper();
                    var targetDisplay = string.IsNullOrEmpty(_targetLanguage) ? "VI" : _targetLanguage.ToUpper();
                    var engineDisplay = string.IsNullOrEmpty(_translationEngine) ? "Google" : _translationEngine;

                    languageInfoTextBlock.Text = $"{sourceDisplay} → {targetDisplay} • {engineDisplay}";
                    _logger.LogDebug($"Updated language info: {languageInfoTextBlock.Text}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update language info");
            }
        }

        private async Task LoadSavedPositionAsync()
        {
            try
            {
                await _settingsService.LoadAsync();
                var settings = _settingsService.Current;

                if (settings.RememberPosition && settings.WindowLeft.HasValue && settings.WindowTop.HasValue)
                {
                    // Validate position is on screen
                    var left = settings.WindowLeft.Value;
                    var top = settings.WindowTop.Value;
                    var width = settings.WindowWidth ?? Width;

                    if (IsPositionOnScreen(left, top, width, Height))
                    {
                        Left = left;
                        Top = top;
                        Width = width;
                        _logger.LogInformation($"Loaded saved position: ({left}, {top}) size: {width}x{Height}");
                    }
                    else
                    {
                        CenterOnScreen();
                        _logger.LogInformation("Saved position is off-screen, centering instead");
                    }
                }
                else
                {
                    CenterOnScreen();
                    _logger.LogInformation("No saved position or remember position disabled, centering");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load saved position");
                CenterOnScreen();
            }
        }

        private void StartPositionSaveTimer()
        {
            try
            {
                // Stop existing timer
                _positionSaveTimer?.Stop();

                // Start debounced save timer (500ms delay)
                _positionSaveTimer = new System.Windows.Threading.DispatcherTimer();
                _positionSaveTimer.Interval = TimeSpan.FromMilliseconds(500);
                _positionSaveTimer.Tick += async (s, e) =>
                {
                    _positionSaveTimer?.Stop();
                    await SavePositionAsync();
                };
                _positionSaveTimer.Start();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start position save timer");
            }
        }

        private async Task SavePositionAsync()
        {
            try
            {
                await _settingsService.LoadAsync();
                var settings = _settingsService.Current;

                if (settings.RememberPosition)
                {
                    settings.WindowLeft = Left;
                    settings.WindowTop = Top;
                    settings.WindowWidth = Width;

                    await _settingsService.SaveAsync();
                    _logger.LogDebug($"Saved position: ({Left}, {Top}) size: {Width}x{Height}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save position");
            }
        }

        private void CenterOnScreen()
        {
            try
            {
                var screenWidth = SystemParameters.PrimaryScreenWidth;
                var screenHeight = SystemParameters.PrimaryScreenHeight;

                Left = (screenWidth - Width) / 2;
                Top = (screenHeight - Height) / 2;

                _logger.LogDebug($"Centered on screen: ({Left}, {Top})");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to center on screen");
            }
        }

        private bool IsPositionOnScreen(double left, double top, double width, double height)
        {
            try
            {
                var screenWidth = SystemParameters.PrimaryScreenWidth;
                var screenHeight = SystemParameters.PrimaryScreenHeight;

                // Check if window is at least partially visible
                return left + width > 0 && left < screenWidth &&
                       top + height > 0 && top < screenHeight;
            }
            catch
            {
                return false;
            }
        }

        private async Task StartAutoCloseTimerAsync()
        {
            try
            {
                StopAutoCloseTimer();

                // Load auto-close seconds from settings
                await _settingsService.LoadAsync();
                _autoCloseSeconds = _settingsService.Current.AutoCloseSeconds;

                if (_autoCloseSeconds > 0)
                {
                    _autoCloseTimer = new System.Windows.Threading.DispatcherTimer();
                    _autoCloseTimer.Interval = TimeSpan.FromSeconds(_autoCloseSeconds);
                    _autoCloseTimer.Tick += (s, e) => {
                        _autoCloseTimer?.Stop();
                        HidePopup();
                        _logger.LogInformation("Popup auto-closed after {Seconds} seconds", _autoCloseSeconds);
                    };
                    _autoCloseTimer.Start();

                    _logger.LogDebug($"Auto-close timer started: {_autoCloseSeconds} seconds");
                }
                else
                {
                    _logger.LogDebug("Auto-close disabled (AutoCloseSeconds = 0)");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start auto-close timer");
            }
        }

        private void StopAutoCloseTimer()
        {
            if (_autoCloseTimer != null)
            {
                _autoCloseTimer.Stop();
                _autoCloseTimer = null;
                _logger.LogDebug("Auto-close timer stopped");
            }
        }

        private void PauseAutoCloseTimer()
        {
            if (_autoCloseTimer != null && _autoCloseTimer.IsEnabled)
            {
                _autoCloseTimer.Stop();
                _logger.LogDebug("Auto-close timer paused (user interaction)");
            }
        }

        private void ResumeAutoCloseTimer()
        {
            if (_autoCloseTimer != null && !_autoCloseTimer.IsEnabled)
            {
                _autoCloseTimer.Start();
                _logger.LogDebug("Auto-close timer resumed");
            }
        }

        // ShowCopyFeedbackAsync removed - copy feedback now handled by ViewModel

        #endregion
    }

    /// <summary>
    /// ViewModel cho TranslationPopupWindow (2old pattern)
    /// </summary>
    public partial class TranslationPopupViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _translatedText = "";

        [ObservableProperty]
        private string _languageInfo = "";

        [ObservableProperty]
        private bool _isLocked = false;

        [ObservableProperty]
        private bool _isPinned = false;

        [ObservableProperty]
        private double _windowWidth = 400;

        [ObservableProperty]
        private double _windowLeft = 100;

        [ObservableProperty]
        private double _windowTop = 100;

        // Computed properties cho icons và tooltips
        public string LockIcon => IsLocked ? "🔒" : "🔓";
        public string LockTooltip => IsLocked ? "Unlock popup (allow dragging)" : "Lock popup (prevent dragging)";

        public string PinIcon => IsPinned ? "📌" : "📍";
        public string PinTooltip => IsPinned ? "Unpin popup (normal window)" : "Pin popup (always on top)";

        // Commands (2old pattern)
        public ICommand LockCommand { get; }
        public ICommand PinCommand { get; }
        public ICommand CopyCommand { get; }
        public ICommand CloseCommand { get; private set; }

        private Action? _closeAction;

        public TranslationPopupViewModel()
        {
            LockCommand = new RelayCommand(ToggleLock);
            PinCommand = new RelayCommand(TogglePin);
            CopyCommand = new RelayCommand(CopyText);
            CloseCommand = new RelayCommand(() => _closeAction?.Invoke());
        }

        public void SetCloseAction(Action closeAction)
        {
            _closeAction = closeAction;
        }

        private void ToggleLock()
        {
            IsLocked = !IsLocked;
            OnPropertyChanged(nameof(LockIcon));
            OnPropertyChanged(nameof(LockTooltip));
        }

        private void TogglePin()
        {
            IsPinned = !IsPinned;
            OnPropertyChanged(nameof(PinIcon));
            OnPropertyChanged(nameof(PinTooltip));
        }

        private void CopyText()
        {
            try
            {
                if (!string.IsNullOrEmpty(TranslatedText))
                {
                    System.Windows.Clipboard.SetText(TranslatedText);
                }
            }
            catch
            {
                // Silent fail for copy operation
            }
        }

        public void UpdateTranslation(string translatedText, string sourceLanguage, string targetLanguage, string engine)
        {
            TranslatedText = translatedText;
            LanguageInfo = $"{sourceLanguage.ToUpper()} → {targetLanguage.ToUpper()} • {engine}";
        }
    }
}
