using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.Logging;

namespace AutoTrans
{
    /// <summary>
    /// TranslationPopupWindow - Popup hiển thị kết quả dịch thuật với design từ 2old
    /// </summary>
    public partial class TranslationPopupWindow : Window
    {
        // Simple Win32 API for mouse position with DPI awareness
        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("gdi32.dll")]
        private static extern int GetDeviceCaps(IntPtr hdc, int nIndex);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        private const int LOGPIXELSX = 88;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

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

        // 4OLD PATTERN: Remember position state
        private bool _rememberPosition = false;

        // Translation data
        private string _sourceText = "";
        private string _translatedText = "";
        private string _sourceLanguage = "";
        private string _targetLanguage = "";
        private string _translationEngine = "";

        // UI state properties (code-behind pattern)
        private bool _isLocked = true;  // Default LOCKED
        private bool _isPinned = false;

        public TranslationPopupWindow(ILogger<TranslationPopupWindow> logger, SettingsService settingsService)
        {
            _logger = logger;
            _settingsService = settingsService;

            InitializeComponent();

            // Setup initial UI state (code-behind pattern)
            UpdateLockUI();
            UpdatePinUI();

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

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Position is now set in ShowPopup() method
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
                _logger.LogInformation("🔍 POSITION CHANGE: Window moved to ({Left}, {Top}) - isDragging={IsDragging} IsLoaded={IsLoaded}", Left, Top, _isDragging, IsLoaded);

                if (!_isDragging && IsLoaded)
                {
                    _logger.LogInformation("🔍 POSITION CHANGE: Starting debounced save for position ({Left}, {Top})", Left, Top);
                    StartPositionSaveTimer();
                }
                else if (_isDragging)
                {
                    _logger.LogInformation("🔍 POSITION CHANGE: Ignored during drag operation");
                }
                else if (!IsLoaded)
                {
                    _logger.LogInformation("🔍 POSITION CHANGE: Ignored - window not loaded yet");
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

                    // IMMEDIATE SAVE: Lưu vị trí ngay lập tức khi nhả chuột
                    if (_rememberPosition)
                    {
                        _logger.LogInformation("🔍 DRAG END: Saving position immediately ({Left}, {Top})", Left, Top);
                        _ = SavePositionAsync(); // Save ngay lập tức
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during drag");
            }
        }

        // Event handlers (code-behind pattern)
        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(TranslatedText))
                {
                    Clipboard.SetText(TranslatedText);
                    _logger.LogInformation($"Text copied to clipboard: {TranslatedText.Length} characters");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to copy text to clipboard");
            }
        }

        private void LockButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _isLocked = !_isLocked;
                UpdateLockUI();
                _logger.LogInformation($"Popup lock state changed: {_isLocked}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to toggle lock state");
            }
        }

        private void PinButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _isPinned = !_isPinned;
                UpdatePinUI();
                Topmost = _isPinned;
                _logger.LogInformation($"Popup pin state changed: {_isPinned}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to toggle pin state");
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                HidePopup();
                _logger.LogInformation("Close button clicked");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during close button click");
            }
        }

        private void OnTitleBarMouseDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (e.ChangedButton == MouseButton.Left && !_isLocked)
                {
                    DragMove();
                    _logger.LogDebug("Title bar drag initiated");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during title bar mouse down");
            }
        }

        #endregion



        #region Public Methods

        /// <summary>
        /// Set remember position (simple method)
        /// </summary>
        public void SetRememberPosition(bool rememberPosition)
        {
            _rememberPosition = rememberPosition;
            _logger.LogInformation("🔍 SET REMEMBER: _rememberPosition set to {Remember}", _rememberPosition);
        }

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

                // Update UI directly (code-behind pattern)
                TranslationTextBox.Text = translatedText;
                LanguageInfoTextBlock.Text = $"{sourceLanguage.ToUpper()} → {targetLanguage.ToUpper()} • {translationEngine}";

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
                // Set position BEFORE showing (every time)
                await LoadSavedPositionAsync();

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

                // 1OLD PATTERN: Use PopupLeft/PopupTop only
                var hasPopupPosition = settings.PopupLeft >= 0 && settings.PopupTop >= 0;

                _logger.LogInformation("🔍 LOAD POSITION: _rememberPosition={Remember}, HasPopupPosition={HasPopup}",
                    _rememberPosition, hasPopupPosition);

                if (_rememberPosition && hasPopupPosition)
                {
                    var left = settings.PopupLeft;
                    var top = settings.PopupTop;
                    var width = settings.PopupWidth;

                    _logger.LogInformation("🔍 POSITION RESTORE: Using PopupLeft/PopupTop ({Left}, {Top})", left, top);

                    // Validate position is on screen
                    if (IsPositionOnScreen(left, top, width, Height))
                    {
                        Left = left;
                        Top = top;
                        Width = width;
                        _logger.LogInformation("🔍 POSITION RESTORE: Loaded saved position ({Left}, {Top}) size {Width}x{Height}",
                            left, top, width, Height);
                    }
                    else
                    {
                        CenterOnScreen();
                        _logger.LogInformation("🔍 POSITION RESTORE: Saved position off-screen, centering instead");
                    }
                }
                else
                {
                    if (!_rememberPosition)
                    {
                        // Show popup at mouse cursor position
                        SetPositionAtMouseCursor();
                        _logger.LogInformation("🔍 POSITION RESTORE: Remember position disabled, showing at mouse cursor");
                    }
                    else
                    {
                        // No saved position, center on screen
                        CenterOnScreen();
                        _logger.LogInformation("🔍 POSITION RESTORE: No saved position, centering popup");
                    }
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

                // DEBOUNCED SAVE: 500ms delay như yêu cầu
                _positionSaveTimer = new System.Windows.Threading.DispatcherTimer();
                _positionSaveTimer.Interval = TimeSpan.FromMilliseconds(500);
                _positionSaveTimer.Tick += async (s, e) =>
                {
                    _positionSaveTimer?.Stop();
                    _logger.LogInformation("🔍 DEBOUNCED SAVE: Position save triggered after 500ms delay");
                    await SavePositionAsync();
                };
                _positionSaveTimer.Start();

                _logger.LogDebug("🔍 DEBOUNCED TIMER: Started 1-second position save timer");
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

                // 1OLD PATTERN: Use _rememberPosition field and save to PopupLeft/PopupTop
                if (_rememberPosition)
                {
                    settings.PopupLeft = Left;
                    settings.PopupTop = Top;
                    settings.PopupWidth = Width;

                    await _settingsService.SaveAsync();
                    _logger.LogInformation("🔍 POSITION SAVE: Saved to PopupLeft/PopupTop ({Left}, {Top}) size {Width}x{Height}", Left, Top, Width, Height);
                }
                else
                {
                    _logger.LogDebug("🔍 POSITION SAVE: Remember position disabled, skipping save");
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

        private void SetPositionAtMouseCursor()
        {
            try
            {
                // SIMPLE: Get mouse position with DPI compensation
                if (GetCursorPos(out POINT cursorPos))
                {
                    // Get DPI scale (125% = 1.25)
                    IntPtr hdc = GetDC(IntPtr.Zero);
                    int dpiX = GetDeviceCaps(hdc, LOGPIXELSX);
                    ReleaseDC(IntPtr.Zero, hdc);
                    double dpiScale = dpiX / 96.0;

                    // Convert to logical coordinates and add offset (20px right, 0px down)
                    Left = (cursorPos.X / dpiScale) + 20;
                    Top = (cursorPos.Y / dpiScale) + 0;

                    _logger.LogInformation("🔍 MOUSE POSITION: DPI={Scale}%, Mouse at ({MouseX}, {MouseY}) → Popup at ({PopupX}, {PopupY})",
                        (int)(dpiScale * 100), cursorPos.X, cursorPos.Y, Left, Top);
                }
                else
                {
                    CenterOnScreen();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set position at mouse cursor, falling back to center");
                CenterOnScreen();
            }
        }

        private bool IsPositionOnScreen(double left, double top, double width, double height)
        {
            try
            {
                var screenWidth = SystemParameters.PrimaryScreenWidth;
                var screenHeight = SystemParameters.PrimaryScreenHeight;

                // FIX NaN HEIGHT: Use default height if not measured yet
                if (double.IsNaN(height) || height <= 0)
                {
                    height = 100; // Default popup height estimate
                    _logger.LogInformation("🔍 SCREEN CHECK: Height was NaN, using default {DefaultHeight}", height);
                }

                // DEEP DEBUG: Log all values for analysis
                _logger.LogInformation("🔍 SCREEN CHECK: Position=({Left}, {Top}) Size=({Width}x{Height}) Screen=({ScreenW}x{ScreenH})",
                    left, top, width, height, screenWidth, screenHeight);

                // Check if window is at least partially visible
                var leftOk = left + width > 0 && left < screenWidth;
                var topOk = top + height > 0 && top < screenHeight;
                var result = leftOk && topOk;

                _logger.LogInformation("🔍 SCREEN CHECK: LeftOk={LeftOk} TopOk={TopOk} Result={Result}",
                    leftOk, topOk, result);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔍 SCREEN CHECK: Exception in IsPositionOnScreen");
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

        /// <summary>
        /// Update lock button UI state
        /// </summary>
        private void UpdateLockUI()
        {
            try
            {
                LockIcon.Text = _isLocked ? "🔒" : "🔓";
                LockButton.ToolTip = _isLocked ? "Unlock popup (allow dragging)" : "Lock popup (prevent dragging)";
                DragOverlay.Visibility = _isLocked ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update lock UI");
            }
        }

        /// <summary>
        /// Update pin button UI state
        /// </summary>
        private void UpdatePinUI()
        {
            try
            {
                PinIcon.Text = _isPinned ? "📌" : "📍";
                PinButton.ToolTip = _isPinned ? "Unpin popup (normal window)" : "Pin popup (always on top)";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update pin UI");
            }
        }

        #endregion
    }
}
