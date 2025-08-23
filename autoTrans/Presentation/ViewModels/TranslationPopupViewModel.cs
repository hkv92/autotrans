using System;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using AutoTrans.Presentation.Commands;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Presentation.ViewModels
{
    /// <summary>
    /// ViewModel cho Translation Popup - Enterprise Architecture
    /// MIGRATED: Now uses ISettingsManager for better performance
    /// </summary>
    public class TranslationPopupViewModel : BaseViewModel
    {
        // Enterprise Architecture Services
        private readonly ISettingsManager _settingsManager;

        private readonly ILogger<TranslationPopupViewModel> _logger;

        // Translation content properties
        private string _sourceText = string.Empty;
        private string _translatedText = string.Empty;
        private string _sourceLanguage = string.Empty;
        private string _targetLanguage = string.Empty;
        private string _translationEngine = string.Empty;

        // UI state properties
        private bool _isVisible = false;
        private bool _isPinned = false;
        private bool _isLocked = true; // Default locked như 2old
        private double _windowLeft = -1;
        private double _windowTop = -1;
        private double _windowWidth = 400;

        // Auto-close timer properties (user preference: 10 seconds)
        private int _autoCloseSeconds = 10;
        private int _remainingSeconds = 10;
        private bool _isAutoCloseEnabled = true;
        private DispatcherTimer? _autoCloseTimer;
        private bool _isUserInteracting = false;

        // 1OLD PATTERN: Debounced position save timer
        private DispatcherTimer? _positionSaveTimer;

        public TranslationPopupViewModel(
            ISettingsManager settingsManager,
            ILogger<TranslationPopupViewModel> logger)
        {
            // Enterprise Architecture
            _settingsManager = settingsManager ?? throw new ArgumentNullException(nameof(settingsManager));

            _logger = logger;

            // Initialize commands
            InitializeCommands();

            // Fix timing: Load saved states synchronously để tránh race condition
            try
            {
                LoadSavedStatesAsync().Wait();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load saved states, using defaults");
            }

            _logger.LogInformation("TranslationPopupViewModel initialized with settings loaded");
        }

        #region Properties

        /// <summary>
        /// Văn bản nguồn cần dịch
        /// </summary>
        public string SourceText
        {
            get => _sourceText;
            set => SetProperty(ref _sourceText, value);
        }

        /// <summary>
        /// Văn bản đã dịch
        /// </summary>
        public string TranslatedText
        {
            get => _translatedText;
            set => SetProperty(ref _translatedText, value);
        }

        /// <summary>
        /// Ngôn ngữ nguồn
        /// </summary>
        public string SourceLanguage
        {
            get => _sourceLanguage;
            set
            {
                if (SetProperty(ref _sourceLanguage, value))
                {
                    OnPropertyChanged(nameof(LanguageInfo));
                }
            }
        }

        /// <summary>
        /// Ngôn ngữ đích
        /// </summary>
        public string TargetLanguage
        {
            get => _targetLanguage;
            set
            {
                if (SetProperty(ref _targetLanguage, value))
                {
                    OnPropertyChanged(nameof(LanguageInfo));
                }
            }
        }

        /// <summary>
        /// Engine dịch thuật được sử dụng
        /// </summary>
        public string TranslationEngine
        {
            get => _translationEngine;
            set => SetProperty(ref _translationEngine, value);
        }

        /// <summary>
        /// Popup có đang hiển thị không
        /// </summary>
        public bool IsVisible
        {
            get => _isVisible;
            set
            {
                if (SetProperty(ref _isVisible, value))
                {
                    if (value)
                    {
                        // CRITICAL: Enhanced timer decision logging
                        _logger.LogInformation("🔍 TIMER CHECK: IsVisible=true, AutoCloseSeconds={Seconds}, IsAutoCloseEnabled={Enabled}",
                            AutoCloseSeconds, IsAutoCloseEnabled);

                        // CRITICAL: Check timer=0 condition exactly like StartAutoCloseTimer
                        if (IsAutoCloseEnabled && AutoCloseSeconds > 0)
                        {
                            _logger.LogInformation("🔍 TIMER CHECK: Starting timer - conditions met");
                            StartAutoCloseTimer();
                        }
                        else
                        {
                            _logger.LogInformation("🔍 TIMER CHECK: Skipped - AutoCloseSeconds={Seconds} (0=no auto-close), Enabled={Enabled}",
                                AutoCloseSeconds, IsAutoCloseEnabled);
                        }
                    }
                    else
                    {
                        StopAutoCloseTimer();
                    }
                }
            }
        }

        /// <summary>
        /// Popup có được pin (always on top) không
        /// </summary>
        public bool IsPinned
        {
            get => _isPinned;
            set
            {
                if (SetProperty(ref _isPinned, value))
                {
                    _ = SavePinStateAsync();
                    _logger.LogDebug($"Pin state changed to: {value}");
                }
            }
        }

        /// <summary>
        /// Text selection có bị lock không (true = drag mode, false = select mode)
        /// </summary>
        public bool IsLocked
        {
            get => _isLocked;
            set
            {
                if (SetProperty(ref _isLocked, value))
                {
                    _ = SaveLockStateAsync();
                    _logger.LogDebug($"Lock state changed to: {value}");
                }
            }
        }

        /// <summary>
        /// Vị trí X của popup
        /// </summary>
        public double WindowLeft
        {
            get => _windowLeft;
            set
            {
                if (SetProperty(ref _windowLeft, value))
                {
                    // 1OLD PATTERN: Debounced save, không save immediately
                    StartPositionSaveTimer();
                }
            }
        }

        /// <summary>
        /// Vị trí Y của popup
        /// </summary>
        public double WindowTop
        {
            get => _windowTop;
            set
            {
                if (SetProperty(ref _windowTop, value))
                {
                    // 1OLD PATTERN: Debounced save, không save immediately
                    StartPositionSaveTimer();
                }
            }
        }

        /// <summary>
        /// Chiều rộng của popup
        /// </summary>
        public double WindowWidth
        {
            get => _windowWidth;
            set
            {
                if (SetProperty(ref _windowWidth, value))
                {
                    _ = SaveWidthAsync();
                }
            }
        }

        /// <summary>
        /// Thời gian auto-close (giây)
        /// </summary>
        public int AutoCloseSeconds
        {
            get => _autoCloseSeconds;
            set
            {
                if (SetProperty(ref _autoCloseSeconds, value))
                {
                    // Save to settings when changed (Bug 1 fix)
                    _ = SaveAutoCloseSecondsAsync();
                }
            }
        }

        /// <summary>
        /// Auto-close có được enable không
        /// </summary>
        public bool IsAutoCloseEnabled
        {
            get => _isAutoCloseEnabled;
            set => SetProperty(ref _isAutoCloseEnabled, value);
        }

        /// <summary>
        /// Số giây còn lại trước khi auto-close (visual countdown)
        /// </summary>
        public int RemainingSeconds
        {
            get => _remainingSeconds;
            set => SetProperty(ref _remainingSeconds, value);
        }

        /// <summary>
        /// User có đang tương tác với popup không (để pause auto-close)
        /// </summary>
        public bool IsUserInteracting
        {
            get => _isUserInteracting;
            set
            {
                if (SetProperty(ref _isUserInteracting, value))
                {
                    if (value)
                    {
                        PauseAutoCloseTimer();
                    }
                    else
                    {
                        ResumeAutoCloseTimer();
                    }
                }
            }
        }

        /// <summary>
        /// Lock button icon (🔒 khi locked, 🔓 khi unlocked)
        /// </summary>
        public string LockIcon => IsLocked ? "🔒" : "🔓";

        /// <summary>
        /// Lock button tooltip
        /// </summary>
        public string LockTooltip => IsLocked ? "Mở khóa để chọn text" : "Khóa để tránh chọn nhầm text";

        /// <summary>
        /// Pin button icon (📍 khi pinned, 📌 khi unpinned)
        /// </summary>
        public string PinIcon => IsPinned ? "📍" : "📌";

        /// <summary>
        /// Pin button tooltip
        /// </summary>
        public string PinTooltip => IsPinned ? "Bỏ ghim popup" : "Ghim popup luôn hiển thị trên cùng";

        /// <summary>
        /// Language info hiển thị trong title bar
        /// </summary>
        public string LanguageInfo
        {
            get
            {
                var source = string.IsNullOrEmpty(SourceLanguage) ? "Auto" : SourceLanguage;
                var target = string.IsNullOrEmpty(TargetLanguage) ? "Vietnamese" : TargetLanguage;
                return $"{source} → {target}";
            }
        }

        #endregion

        #region Focus Events

        /// <summary>
        /// Event fired khi popup được focus
        /// </summary>
        public event EventHandler<PopupFocusEventArgs>? PopupFocused;

        /// <summary>
        /// Event fired khi popup mất focus
        /// </summary>
        public event EventHandler<PopupFocusEventArgs>? PopupUnfocused;

        /// <summary>
        /// Event fired khi copy button được click
        /// </summary>
        public event EventHandler? CopyButtonClicked;

        /// <summary>
        /// Event fired khi text area focus thay đổi
        /// </summary>
        public event EventHandler<TextAreaFocusEventArgs>? TextAreaFocusChanged;

        /// <summary>
        /// Event fired khi lock state thay đổi
        /// </summary>
        public event EventHandler<LockStateEventArgs>? LockStateChanged;

        /// <summary>
        /// Event fired khi popup đóng để reset clipboard filtering state
        /// </summary>
        public event EventHandler? PopupClosed;

        /// <summary>
        /// Called khi popup được focus
        /// </summary>
        public void OnPopupFocused()
        {
            try
            {
                PopupFocused?.Invoke(this, new PopupFocusEventArgs
                {
                    IsFocused = true,
                    CurrentText = TranslatedText
                });
                _logger.LogDebug("Popup focused event fired");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error firing popup focused event");
            }
        }

        /// <summary>
        /// Called khi popup mất focus
        /// </summary>
        public void OnPopupUnfocused()
        {
            try
            {
                PopupUnfocused?.Invoke(this, new PopupFocusEventArgs
                {
                    IsFocused = false,
                    CurrentText = TranslatedText
                });
                _logger.LogDebug("Popup unfocused event fired");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error firing popup unfocused event");
            }
        }

        /// <summary>
        /// Called khi text area được focus
        /// </summary>
        public void OnTextAreaFocused()
        {
            try
            {
                TextAreaFocusChanged?.Invoke(this, new TextAreaFocusEventArgs { IsFocused = true });
                _logger.LogDebug("Text area focused event fired");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error firing text area focused event");
            }
        }

        /// <summary>
        /// Called khi text area mất focus
        /// </summary>
        public void OnTextAreaUnfocused()
        {
            try
            {
                TextAreaFocusChanged?.Invoke(this, new TextAreaFocusEventArgs { IsFocused = false });
                _logger.LogDebug("Text area unfocused event fired");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error firing text area unfocused event");
            }
        }

        #endregion

        #region Commands

        public ICommand CopyCommand { get; private set; } = null!;
        public ICommand PinCommand { get; private set; } = null!;
        public ICommand LockCommand { get; private set; } = null!;
        public ICommand CloseCommand { get; private set; } = null!;
        public ICommand ShowCommand { get; private set; } = null!;

        #endregion

        #region Public Methods

        /// <summary>
        /// Set translation data và show popup
        /// </summary>
        public async Task SetTranslationDataAsync(TranslationModel translation)
        {
            try
            {
                SourceText = translation.SourceText;
                TranslatedText = translation.TranslatedText;
                SourceLanguage = translation.SourceLanguage;
                TargetLanguage = translation.TargetLanguage;
                TranslationEngine = translation.TranslationEngine;

                _logger.LogInformation($"Translation data set: {translation.SourceText} -> {translation.TranslatedText}");
                _logger.LogDebug($"Language info: '{SourceLanguage}' → '{TargetLanguage}' (Display: '{LanguageInfo}')");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set translation data");
            }
        }

        /// <summary>
        /// Show popup với auto-close timer
        /// </summary>
        public async void ShowPopup()
        {
            try
            {
                _logger.LogInformation("🔍 SHOW POPUP: Called - Current AutoCloseSeconds={Seconds}", _autoCloseSeconds);

                // CRITICAL FIX: Await settings refresh để ensure latest values before timer check
                _logger.LogInformation("🔍 SHOW POPUP: Refreshing settings before show...");
                await RefreshSettingsAsync();
                _logger.LogInformation("🔍 SHOW POPUP: Settings refreshed - AutoCloseSeconds={Seconds}", _autoCloseSeconds);

                IsVisible = true;
                _logger.LogInformation("Popup shown");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to show popup");
            }
        }

        /// <summary>
        /// Refresh settings from file (fix for timer value issue)
        /// </summary>
        public async Task RefreshSettingsAsync()
        {
            try
            {
                _logger.LogInformation("🔍 REFRESH: Reloading settings before timer start");
                await LoadSavedStatesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to refresh settings");
            }
        }

        /// <summary>
        /// Restart auto-close timer cho content mới (không thay đổi visibility)
        /// </summary>
        public void RestartAutoCloseTimer()
        {
            try
            {
                _logger.LogInformation("🔍 TIMER RESTART: Called for content update");
                StartAutoCloseTimer(); // StartAutoCloseTimer đã có logic stop timer cũ
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to restart auto-close timer");
            }
        }

        /// <summary>
        /// Hide popup
        /// </summary>
        public void HidePopup()
        {
            try
            {
                _logger.LogInformation("🔴 HidePopup() called - Current IsVisible: {IsVisible}", _isVisible);

                // Stop auto-close timer
                StopAutoCloseTimer();

                // Fire popup closed event để reset clipboard filtering state
                PopupClosed?.Invoke(this, EventArgs.Empty);

                IsVisible = false;
                _logger.LogInformation("🔴 HidePopup() completed - New IsVisible: {IsVisible}, clipboard state reset", _isVisible);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to hide popup");
            }
        }

        #endregion

        #region Private Methods

        private void InitializeCommands()
        {
            CopyCommand = new RelayCommand(async () => await CopyToClipboardAsync());
            PinCommand = new RelayCommand(() => TogglePin());
            LockCommand = new RelayCommand(() => ToggleLock());
            CloseCommand = new RelayCommand(() => {
                _logger.LogInformation("🔴 CloseCommand executed");
                HidePopup();
            });
            ShowCommand = new RelayCommand(() => ShowPopup());
        }

        private async Task CopyToClipboardAsync()
        {
            try
            {
                if (!string.IsNullOrEmpty(TranslatedText))
                {
                    // Notify clipboard service trước khi copy
                    CopyButtonClicked?.Invoke(this, EventArgs.Empty);

                    System.Windows.Clipboard.SetText(TranslatedText);
                    _logger.LogInformation($"Text copied to clipboard: {TranslatedText.Length} characters");

                    // TODO: Trigger copy feedback animation in view
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to copy text to clipboard");
            }
        }

        private void TogglePin()
        {
            IsPinned = !IsPinned;
            OnPropertyChanged(nameof(PinIcon));
            OnPropertyChanged(nameof(PinTooltip));
        }

        private void ToggleLock()
        {
            IsLocked = !IsLocked;
            OnPropertyChanged(nameof(LockIcon));
            OnPropertyChanged(nameof(LockTooltip));

            // Notify clipboard service về lock state change
            LockStateChanged?.Invoke(this, new LockStateEventArgs { IsLocked = IsLocked });
        }

        private async Task LoadSavedStatesAsync()
        {
            try
            {
                _logger.LogInformation("🔍 POPUP LOAD: Starting LoadSavedStatesAsync - Current AutoCloseSeconds={Current}", _autoCloseSeconds);

                // NEW: Use Enterprise Architecture SettingsManager
                var settings = await _settingsManager.GetSettingsAsync();
                _logger.LogInformation("🔍 POPUP LOAD: Settings loaded via SettingsManager - PopupAutoCloseSeconds={FromFile}", settings.PopupAutoCloseSeconds);

                // Load popup-specific settings
                IsPinned = settings.PopupIsPinned;
                IsLocked = settings.PopupIsLocked;
                WindowLeft = settings.PopupLeft;
                WindowTop = settings.PopupTop;
                WindowWidth = settings.PopupWidth;

                _logger.LogInformation("🔍 POPUP LOAD: About to set AutoCloseSeconds from {Current} to {New}", _autoCloseSeconds, settings.PopupAutoCloseSeconds);
                AutoCloseSeconds = settings.PopupAutoCloseSeconds;
                _logger.LogInformation("🔍 POPUP LOAD: AutoCloseSeconds set to {Final}", _autoCloseSeconds);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load popup states");
            }
        }

        private async Task SavePinStateAsync()
        {
            try
            {
                // NEW: Use Enterprise Architecture SettingsManager
                var settings = await _settingsManager.GetSettingsAsync();
                settings.PopupIsPinned = IsPinned;
                await _settingsManager.SaveSettingsAsync(settings);

                _logger.LogDebug($"Pin state saved via SettingsManager: {IsPinned}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save pin state");
            }
        }

        private async Task SaveLockStateAsync()
        {
            try
            {
                // NEW: Use Enterprise Architecture SettingsManager
                var settings = await _settingsManager.GetSettingsAsync();
                settings.PopupIsLocked = IsLocked;
                await _settingsManager.SaveSettingsAsync(settings);

                _logger.LogDebug($"Lock state saved via SettingsManager: {IsLocked}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save lock state");
            }
        }

        /// <summary>
        /// Start debounced position save timer (1old pattern)
        /// </summary>
        private void StartPositionSaveTimer()
        {
            try
            {
                // Stop existing timer
                if (_positionSaveTimer != null)
                {
                    _positionSaveTimer.Stop();
                    _positionSaveTimer = null;
                }

                // 1OLD PATTERN: 300ms debounce - save after position stabilizes
                _positionSaveTimer = new DispatcherTimer();
                _positionSaveTimer.Interval = TimeSpan.FromMilliseconds(300);
                _positionSaveTimer.Tick += async (s, e) =>
                {
                    _positionSaveTimer?.Stop();
                    _positionSaveTimer = null;

                    _logger.LogInformation("🔍 POSITION SAVE: Position stabilized, saving to file");
                    await SavePositionAsync();
                };
                _positionSaveTimer.Start();

                _logger.LogDebug("🔍 POSITION SAVE: Timer started (300ms debounce)");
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
                // NEW: Use Enterprise Architecture SettingsManager
                var settings = await _settingsManager.GetSettingsAsync();
                settings.PopupLeft = WindowLeft;
                settings.PopupTop = WindowTop;
                await _settingsManager.SaveSettingsAsync(settings);

                _logger.LogInformation("🔍 POSITION SAVE: Saved via SettingsManager - Left={Left}, Top={Top}", WindowLeft, WindowTop);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save position");
            }
        }

        private async Task SaveWidthAsync()
        {
            try
            {
                // NEW: Use Enterprise Architecture SettingsManager
                var settings = await _settingsManager.GetSettingsAsync();
                settings.PopupWidth = WindowWidth;
                await _settingsManager.SaveSettingsAsync(settings);

                _logger.LogDebug($"Width saved via SettingsManager: {WindowWidth}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save width");
            }
        }

        private async Task SaveAutoCloseSecondsAsync()
        {
            try
            {
                // NEW: Use Enterprise Architecture SettingsManager
                var settings = await _settingsManager.GetSettingsAsync();
                settings.PopupAutoCloseSeconds = AutoCloseSeconds;
                await _settingsManager.SaveSettingsAsync(settings);

                _logger.LogDebug($"Auto-close seconds saved via SettingsManager: {AutoCloseSeconds}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save auto-close seconds");
            }
        }

        #endregion

        #region Auto-Close Timer Methods

        private async void StartAutoCloseTimer()
        {
            _logger.LogInformation("🔍 TIMER START: Called with AutoCloseSeconds={Seconds}, IsAutoCloseEnabled={Enabled}",
                AutoCloseSeconds, IsAutoCloseEnabled);

            // 1OLD PATTERN: Timer=0 means no auto-close
            if (!IsAutoCloseEnabled || AutoCloseSeconds <= 0)
            {
                _logger.LogInformation("🔍 TIMER START: Skipped - AutoCloseSeconds={Seconds} (0=no auto-close), Enabled={Enabled}",
                    AutoCloseSeconds, IsAutoCloseEnabled);
                return;
            }

            try
            {
                StopAutoCloseTimer();

                // Fix timing: Delay timer start để UI initialization hoàn tất
                await Task.Delay(200);

                // Initialize countdown (user preference: visual countdown)
                RemainingSeconds = AutoCloseSeconds;

                // Timer ticks every second for visual countdown
                _autoCloseTimer = new DispatcherTimer();
                _autoCloseTimer.Interval = TimeSpan.FromSeconds(1);
                _autoCloseTimer.Tick += OnAutoCloseTimerTick;
                _autoCloseTimer.Start();

                _logger.LogInformation("🔍 TIMER START: Successfully started with {Seconds} seconds countdown", AutoCloseSeconds);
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
                _autoCloseTimer.Tick -= OnAutoCloseTimerTick;
                _autoCloseTimer = null;
                _logger.LogDebug("Auto-close timer stopped");
            }
        }

        private void PauseAutoCloseTimer()
        {
            if (_autoCloseTimer != null)
            {
                _autoCloseTimer.Stop();
                _logger.LogDebug("Auto-close timer paused");
            }
        }

        private void ResumeAutoCloseTimer()
        {
            if (_autoCloseTimer != null && !IsUserInteracting)
            {
                _autoCloseTimer.Start();
                _logger.LogDebug("Auto-close timer resumed");
            }
        }

        private void OnAutoCloseTimerTick(object? sender, EventArgs e)
        {
            try
            {
                if (!IsUserInteracting)
                {
                    // Visual countdown (user preference)
                    RemainingSeconds--;

                    if (RemainingSeconds <= 0)
                    {
                        HidePopup();
                        _logger.LogInformation("Popup auto-closed after countdown");
                    }
                    else
                    {
                        _logger.LogTrace("Auto-close countdown: {Remaining} seconds remaining", RemainingSeconds);
                    }
                }
                else
                {
                    _logger.LogTrace("Auto-close paused - user is interacting");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during auto-close countdown");
            }
        }

        #endregion
    }

    /// <summary>
    /// Event args cho popup focus events
    /// </summary>
    public class PopupFocusEventArgs : EventArgs
    {
        public bool IsFocused { get; set; }
        public string? CurrentText { get; set; }
    }

    /// <summary>
    /// Event args cho text area focus events
    /// </summary>
    public class TextAreaFocusEventArgs : EventArgs
    {
        public bool IsFocused { get; set; }
    }

    /// <summary>
    /// Event args cho lock state events
    /// </summary>
    public class LockStateEventArgs : EventArgs
    {
        public bool IsLocked { get; set; }
    }
}
