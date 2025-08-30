using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Forms; // For SendKeys
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using AutoTrans.Infrastructure.Services;
using AutoTrans.Infrastructure.Utils;
using AutoTrans.Presentation.Commands;
using AutoTrans.Presentation.Views;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Presentation.ViewModels
{
    /// <summary>
    /// ViewModel chính cho MainWindow - Enterprise Architecture
    /// Uses ISettingsManager for all settings operations
    /// </summary>
    public class MainWindowViewModel : BaseViewModel
    {
        // Enterprise Architecture Services
        private readonly ISettingsManager _settingsManager;

        // Other services
        private readonly ILanguageService _languageService;
        private readonly IShortcutService _shortcutService;
        private readonly ITranslationService _translationService;
        private readonly TranslationPopup _translationPopup;
        private readonly ILogger<MainWindowViewModel> _logger;
        private readonly TextSelectionManager _textSelectionManager;

        // Settings Properties - defaults will be loaded from SettingsManager
        private bool _isAutoTranslationEnabled;
        private bool _isRememberPositionEnabled;
        private LanguageItem? _selectedLanguage1;
        private LanguageItem? _selectedLanguage2;
        private string _translationShortcut = string.Empty;
        private string _replaceShortcut = string.Empty;
        private int _popupAutoCloseSeconds;
        private string _version = "1.0.0";

        // Service Status Properties (Enterprise)
        private bool _isTranslationServiceRunning;
        private bool _isKeyboardServiceRunning;
        private bool _isClipboardServiceRunning;
        private bool _isLanguageDetectionServiceRunning;
        private string _debugLogText = string.Empty;

        // NEW: Explicit Save/Cancel Pattern - Dirty State Management
        private bool _hasUnsavedChanges;
        private readonly Dictionary<string, object> _originalValues = new();

        // OLD CAPTURE SYSTEM REMOVED - Using new PreviewKeyDown approach

        // Public access to ShortcutService for focus-based pause/resume
        public IShortcutService? ShortcutService => _shortcutService;

        public MainWindowViewModel(
            ISettingsManager settingsManager,
            ILanguageService languageService,
            IShortcutService shortcutService,
            ITranslationService translationService,
            TranslationPopup translationPopup,
            ILogger<MainWindowViewModel> logger)
        {
            // Enterprise Architecture
            _settingsManager = settingsManager ?? throw new ArgumentNullException(nameof(settingsManager));

            _languageService = languageService;
            _shortcutService = shortcutService;
            _translationService = translationService;
            _translationPopup = translationPopup;
            _logger = logger;

            // Initialize TextSelectionManager with logger
            _textSelectionManager = new TextSelectionManager(logger as ILogger<TextSelectionManager>
                ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<TextSelectionManager>.Instance);

            // Initialize collections
            SupportedLanguages = new ObservableCollection<LanguageItem>();

            // OLD EVENT SUBSCRIPTIONS REMOVED - Using new PreviewKeyDown approach

            // DEBUG: Add missing ShortcutPressed event subscription
            _shortcutService.ShortcutPressed += OnShortcutPressed;

            _logger.LogInformation("🔍 EVENT SUBSCRIPTION: ShortcutCaptured, ShortcutCleared and ShortcutPressed events subscribed");
            _logger.LogInformation("🔍 SERVICES: SettingsManager={Settings}, ShortcutService={Shortcut}, TranslationService={Translation}",
                _settingsManager?.GetType().Name ?? "NULL",
                _shortcutService?.GetType().Name ?? "NULL",
                _translationService?.GetType().Name ?? "NULL");

            // Initialize commands
            InitializeCommands();

            // Load initial data
            _ = InitializeAsync();
        }

        #region Properties

        /// <summary>
        /// Danh sách ngôn ngữ được hỗ trợ
        /// </summary>
        public ObservableCollection<LanguageItem> SupportedLanguages { get; }

        /// <summary>
        /// Tự động dịch khi copy text
        /// </summary>
        public bool IsAutoTranslationEnabled
        {
            get => _isAutoTranslationEnabled;
            set
            {
                if (SetProperty(ref _isAutoTranslationEnabled, value))
                {
                    // NEW: Track dirty state instead of auto-save
                    MarkAsChanged(nameof(IsAutoTranslationEnabled), value);
                }
            }
        }

        /// <summary>
        /// Nhớ vị trí popup
        /// </summary>
        public bool IsRememberPositionEnabled
        {
            get => _isRememberPositionEnabled;
            set
            {
                if (SetProperty(ref _isRememberPositionEnabled, value))
                {
                    // FIX: Don't reset position when remember is disabled
                    // User should not lose their saved position when toggling this setting
                    // Position will simply be ignored when remember is disabled, but preserved for when it's re-enabled

                    // NEW: Track dirty state instead of auto-save
                    MarkAsChanged(nameof(IsRememberPositionEnabled), value);
                }
            }
        }

        /// <summary>
        /// Ngôn ngữ 1 được chọn
        /// </summary>
        public LanguageItem? SelectedLanguage1
        {
            get => _selectedLanguage1;
            set
            {
                if (SetProperty(ref _selectedLanguage1, value))
                {
                    // NEW: Track dirty state instead of auto-save
                    MarkAsChanged(nameof(SelectedLanguage1), value?.Code ?? "");
                }
            }
        }

        /// <summary>
        /// Ngôn ngữ 2 được chọn
        /// </summary>
        public LanguageItem? SelectedLanguage2
        {
            get => _selectedLanguage2;
            set
            {
                if (SetProperty(ref _selectedLanguage2, value))
                {
                    // NEW: Track dirty state instead of auto-save
                    MarkAsChanged(nameof(SelectedLanguage2), value?.Code ?? "");
                }
            }
        }

        /// <summary>
        /// Phím tắt dịch thuật
        /// </summary>
        public string TranslationShortcut
        {
            get => _translationShortcut;
            set
            {
                if (SetProperty(ref _translationShortcut, value))
                {
                    _logger.LogInformation("🔍 SHORTCUT CHANGE: Translation shortcut changed to '{NewShortcut}'", value);

                    // Re-register shortcut with new value
                    _ = ReRegisterTranslationShortcutAsync(value);

                    // NEW: Track dirty state instead of auto-save
                    MarkAsChanged(nameof(TranslationShortcut), value);
                }
            }
        }

        /// <summary>
        /// Phím tắt thay thế
        /// </summary>
        public string ReplaceShortcut
        {
            get => _replaceShortcut;
            set
            {
                if (SetProperty(ref _replaceShortcut, value))
                {
                    _logger.LogInformation("🔍 SHORTCUT CHANGE: Replace shortcut changed to '{NewShortcut}'", value);

                    // Re-register shortcut with new value
                    _ = ReRegisterReplaceShortcutAsync(value);

                    // NEW: Track dirty state instead of auto-save
                    MarkAsChanged(nameof(ReplaceShortcut), value);
                }
            }
        }

        /// <summary>
        /// Thời gian tự động đóng popup (giây)
        /// </summary>
        public int PopupAutoCloseSeconds
        {
            get => _popupAutoCloseSeconds;
            set
            {
                // PHASE 1: Add validation for immediate save behavior
                var validatedValue = value;
                if (value < 0 || value > 300)
                {
                    validatedValue = value < 0 ? 0 : 300;
                    _logger.LogWarning("💾 VALIDATION: PopupAutoCloseSeconds {Value} out of range, clamped to {ValidatedValue}", value, validatedValue);
                }

                if (SetProperty(ref _popupAutoCloseSeconds, validatedValue))
                {
                    // NEW: Track dirty state instead of auto-save
                    _logger.LogInformation("💾 VALIDATION: PopupAutoCloseSeconds changed to {Seconds}, tracking dirty state", validatedValue);
                    MarkAsChanged(nameof(PopupAutoCloseSeconds), validatedValue);
                }
            }
        }

        /// <summary>
        /// Phiên bản ứng dụng
        /// </summary>
        public string Version
        {
            get => _version;
            set => SetProperty(ref _version, value);
        }

        /// <summary>
        /// Có thay đổi chưa được lưu - Enable/Disable Save/Cancel buttons
        /// </summary>
        public bool HasUnsavedChanges
        {
            get => _hasUnsavedChanges;
            private set => SetProperty(ref _hasUnsavedChanges, value);
        }

        // Service Status Properties (Enterprise - Hidden in UI)
        public bool IsTranslationServiceRunning
        {
            get => _isTranslationServiceRunning;
            set => SetProperty(ref _isTranslationServiceRunning, value);
        }

        public bool IsKeyboardServiceRunning
        {
            get => _isKeyboardServiceRunning;
            set => SetProperty(ref _isKeyboardServiceRunning, value);
        }

        public bool IsClipboardServiceRunning
        {
            get => _isClipboardServiceRunning;
            set => SetProperty(ref _isClipboardServiceRunning, value);
        }

        public bool IsLanguageDetectionServiceRunning
        {
            get => _isLanguageDetectionServiceRunning;
            set => SetProperty(ref _isLanguageDetectionServiceRunning, value);
        }

        public string DebugLogText
        {
            get => _debugLogText;
            set => SetProperty(ref _debugLogText, value);
        }

        // UI State Properties



        // OLD CAPTURE STATE PROPERTIES REMOVED - Using new PreviewKeyDown approach

        #endregion

        #region Commands


        public ICommand StartServicesCommand { get; private set; } = null!;
        public ICommand StopServicesCommand { get; private set; } = null!;
        public ICommand SaveSettingsCommand { get; private set; } = null!;
        public ICommand ResetSettingsCommand { get; private set; } = null!;
        public ICommand CaptureTranslationShortcutCommand { get; private set; } = null!;
        public ICommand CaptureReplaceShortcutCommand { get; private set; } = null!;
        public ICommand TestTranslationPopupCommand { get; private set; } = null!;
        public ICommand TestEnterpriseTranslationCommand { get; private set; } = null!;
        public ICommand CheckRegisteredShortcutsCommand { get; private set; } = null!;
        public ICommand TestDoublePressCommand { get; private set; } = null!;

        // NEW: Explicit Save/Cancel Commands
        public ICommand SaveAllSettingsCommand { get; private set; } = null!;
        public ICommand CancelChangesCommand { get; private set; } = null!;

        #endregion

        #region Private Methods

        private void InitializeCommands()
        {

            StartServicesCommand = new RelayCommand(async () => await StartServicesAsync());
            StopServicesCommand = new RelayCommand(async () => await StopServicesAsync());
            SaveSettingsCommand = new RelayCommand(async () => await SaveSettingsAsync());
            ResetSettingsCommand = new RelayCommand(async () => await ResetSettingsAsync());
            // OLD CAPTURE COMMANDS REMOVED - Using new PreviewKeyDown approach
            TestTranslationPopupCommand = new RelayCommand(async () => await TestTranslationPopupAsync());
            TestEnterpriseTranslationCommand = new RelayCommand(async () => await TestEnterpriseTranslationAsync());
            CheckRegisteredShortcutsCommand = new RelayCommand(async () => await CheckRegisteredShortcutsAsync());
            TestDoublePressCommand = new RelayCommand(async () => await TestDoublePressAsync());

            // NEW: Explicit Save/Cancel Commands
            SaveAllSettingsCommand = new RelayCommand(async () => await SaveAllSettingsAsync(), () => HasUnsavedChanges);
            CancelChangesCommand = new RelayCommand(CancelAllChanges, () => HasUnsavedChanges);
        }

        private async Task InitializeAsync()
        {
            try
            {
                _logger.LogInformation("🚀 STARTUP: Initializing MainWindowViewModel...");

                // Load supported languages
                _logger.LogDebug("🌐 STARTUP: Loading supported languages...");
                await LoadSupportedLanguagesAsync();
                _logger.LogDebug("🌐 STARTUP: Supported languages loaded");

                // Load user settings
                _logger.LogInformation("⚙️ STARTUP: Loading user settings...");
                await LoadUserSettingsAsync();
                _logger.LogInformation("⚙️ STARTUP: User settings loading completed");

                // Auto-start services (required for shortcut monitoring)
                _logger.LogDebug("🔧 STARTUP: Starting services...");
                await StartServicesAsync();
                _logger.LogDebug("🔧 STARTUP: Services started");

                // Register shortcuts after services are started
                _logger.LogInformation("🔍 STARTUP: Registering shortcuts...");
                await RegisterShortcutsAsync();
                _logger.LogInformation("🔍 STARTUP: Shortcuts registered");

                _logger.LogInformation("✅ STARTUP: MainWindowViewModel initialized successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ STARTUP: Failed to initialize MainWindowViewModel");
                AppendDebugLog($"❌ STARTUP ERROR: {ex.Message}");
            }
        }

        private async Task LoadSupportedLanguagesAsync()
        {
            try
            {
                var languages = await _languageService.GetSupportedLanguagesAsync();
                SupportedLanguages.Clear();
                foreach (var language in languages)
                {
                    SupportedLanguages.Add(language);
                }
                _logger.LogDebug($"Loaded {languages.Count} supported languages");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load supported languages");
                AppendDebugLog($"❌ LANGUAGE LOAD ERROR: {ex.Message}");
            }
        }

        private async Task LoadUserSettingsAsync()
        {
            try
            {
                _logger.LogInformation("🔄 LOAD START: Beginning settings load sequence (Enterprise Architecture)");

                // Use ISettingsManager for settings operations
                var settings = await _settingsManager.GetSettingsAsync();
                _logger.LogInformation("📁 SETTINGS LOADED: Retrieved via SettingsManager (Cache: {CacheHit})",
                    _settingsManager.IsCacheHit ? "HIT" : "MISS");

                // Log loaded values for debugging (Task 11.53) - INFORMATION level để always show
                _logger.LogInformation("📊 LOADED VALUES: AutoTranslation={AutoTrans}, Language1={Lang1}, Language2={Lang2}, PopupAutoClose={PopupTime}s",
                    settings.IsAutoTranslationEnabled, settings.Language1, settings.Language2, settings.PopupAutoCloseSeconds);

                // DEBUG: Log shortcut values specifically
                _logger.LogInformation("🔍 SHORTCUTS LOADED: Translation='{TranslationShortcut}', Replace='{ReplaceShortcut}'",
                    settings.TranslationShortcut ?? "NULL", settings.ReplaceShortcut ?? "NULL");
                AppendDebugLog($"📝 SHORTCUTS: Translation='{settings.TranslationShortcut}', Replace='{settings.ReplaceShortcut}'");

                // Batch update approach: Update backing fields directly to avoid auto-save during load
                _logger.LogInformation("🔄 BATCH UPDATE: Applying settings to backing fields");
                _isAutoTranslationEnabled = settings.IsAutoTranslationEnabled;
                _isRememberPositionEnabled = settings.IsRememberPositionEnabled;
                _translationShortcut = settings.TranslationShortcut;
                _replaceShortcut = settings.ReplaceShortcut;
                _popupAutoCloseSeconds = settings.PopupAutoCloseSeconds;

                // DEBUG: Log backing field values after assignment
                _logger.LogInformation("🔍 BACKING FIELDS: _translationShortcut='{Translation}', _replaceShortcut='{Replace}'",
                    _translationShortcut ?? "NULL", _replaceShortcut ?? "NULL");



                // Set selected languages - update backing fields directly
                _logger.LogInformation("🌐 LANGUAGE: Setting Language1 from {Code}", settings.Language1);
                _selectedLanguage1 = SupportedLanguages.FirstOrDefault(l => l.Code == settings.Language1);
                _logger.LogInformation("🌐 LANGUAGE: SelectedLanguage1 = {Name} ({Code})", _selectedLanguage1?.Name, _selectedLanguage1?.Code);

                _logger.LogInformation("🌐 LANGUAGE: Setting Language2 from {Code}", settings.Language2);
                _selectedLanguage2 = SupportedLanguages.FirstOrDefault(l => l.Code == settings.Language2);
                _logger.LogInformation("🌐 LANGUAGE: SelectedLanguage2 = {Name} ({Code})", _selectedLanguage2?.Name, _selectedLanguage2?.Code);

                // Notify all property changes at once (batch notification)
                OnPropertyChanged(nameof(IsAutoTranslationEnabled));
                OnPropertyChanged(nameof(IsRememberPositionEnabled));
                OnPropertyChanged(nameof(TranslationShortcut));
                OnPropertyChanged(nameof(ReplaceShortcut));
                OnPropertyChanged(nameof(PopupAutoCloseSeconds));
                OnPropertyChanged(nameof(SelectedLanguage1));
                OnPropertyChanged(nameof(SelectedLanguage2));

                _logger.LogInformation("✅ LOAD SUCCESS: All settings applied to ViewModel properties");
                _logger.LogInformation("📊 FINAL STATE: AutoTranslation={AutoTrans}, Language1={Lang1}, Language2={Lang2}, PopupAutoClose={PopupTime}s",
                    IsAutoTranslationEnabled, SelectedLanguage1?.Code, SelectedLanguage2?.Code, PopupAutoCloseSeconds);
                AppendDebugLog("✅ SETTINGS: User settings loaded and applied successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ LOAD FAILED: Exception during settings load");
                AppendDebugLog($"❌ SETTINGS ERROR: {ex.Message}");
            }
            finally
            {
                _logger.LogInformation("🏁 LOAD COMPLETE: Settings loading sequence finished");
            }
        }

        public async Task SaveSettingsAsync()
        {
            try
            {
                _logger.LogInformation("💾 SAVE START: Beginning save sequence (Enterprise Architecture)");

                _logger.LogDebug("📊 CURRENT STATE: AutoTranslation={AutoTrans}, Language1={Lang1}, Language2={Lang2}, PopupAutoClose={PopupTime}s",
                    IsAutoTranslationEnabled, SelectedLanguage1?.Code, SelectedLanguage2?.Code, PopupAutoCloseSeconds);

                // NEW: Use SettingsManager default settings
                var defaultSettings = _settingsManager.GetDefaultSettings();
                var settings = new UserSettings
                {
                    // Core translation settings từ ViewModel với fallback
                    IsAutoTranslationEnabled = IsAutoTranslationEnabled,
                    IsRememberPositionEnabled = IsRememberPositionEnabled,
                    Language1 = SelectedLanguage1?.Code ?? defaultSettings.Language1,
                    Language2 = SelectedLanguage2?.Code ?? defaultSettings.Language2,
                    TranslationShortcut = TranslationShortcut ?? string.Empty, // Allow empty shortcuts
                    ReplaceShortcut = ReplaceShortcut ?? string.Empty, // Allow empty shortcuts
                    PopupAutoCloseSeconds = PopupAutoCloseSeconds > 0 ? PopupAutoCloseSeconds : defaultSettings.PopupAutoCloseSeconds,

                    // Popup position settings từ defaults (single source of truth)
                    PopupLeft = defaultSettings.PopupLeft,
                    PopupTop = defaultSettings.PopupTop,
                    PopupIsPinned = defaultSettings.PopupIsPinned,
                    PopupIsLocked = defaultSettings.PopupIsLocked,
                    PopupWidth = defaultSettings.PopupWidth
                };

                _logger.LogDebug("📦 SETTINGS OBJECT: Created with AutoTranslation={AutoTrans}, Language1={Lang1}, Language2={Lang2}, PopupAutoClose={PopupTime}s",
                    settings.IsAutoTranslationEnabled, settings.Language1, settings.Language2, settings.PopupAutoCloseSeconds);

                // NEW: Use SettingsManager for save (Write-Through pattern)
                _logger.LogInformation("💾 CALLING MANAGER: Saving settings via SettingsManager");
                await _settingsManager.SaveSettingsAsync(settings);
                _logger.LogInformation("💾 SAVE SUCCESS: Settings saved via SettingsManager (Duration: {Duration}ms)",
                    _settingsManager.LastOperationDuration.TotalMilliseconds);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💾 SAVE ERROR: Failed to save user settings");
                AppendDebugLog($"❌ SAVE ERROR: {ex.Message}");
            }
        }



        /// <summary>
        /// Reset popup position to center - available for future use if needed
        /// NOTE: No longer auto-called when remember position is disabled to preserve user's saved position
        /// </summary>
        private async Task ResetPopupPositionAsync()
        {
            try
            {
                var settings = await _settingsManager.GetSettingsAsync();
                settings.PopupLeft = -1;
                settings.PopupTop = -1;
                await _settingsManager.SaveSettingsAsync(settings);

                _logger.LogInformation("🔍 POSITION RESET: Reset popup position to center (-1, -1)");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to reset popup position");
            }
        }

        private async Task StartServicesAsync()
        {
            try
            {
                _logger.LogInformation("🔍 SERVICES: Starting all services...");
                AppendDebugLog("🚀 SERVICES: Starting services...");

                // Start shortcut service
                _logger.LogInformation("🔍 SHORTCUT SERVICE: Starting...");
                var shortcutResult = await _shortcutService.StartAsync();
                IsKeyboardServiceRunning = shortcutResult;

                _logger.LogInformation("🔍 SHORTCUT SERVICE: Started = {Result}, IsRunning = {IsRunning}",
                    shortcutResult, _shortcutService.IsRunning);
                AppendDebugLog($"📝 SHORTCUT SERVICE: {(shortcutResult ? "✅ Started" : "❌ Failed")}");

                // Update other service statuses (mock for now)
                IsTranslationServiceRunning = true;
                IsClipboardServiceRunning = true;
                IsLanguageDetectionServiceRunning = true;

                _logger.LogInformation("🔍 SERVICES: All services started - Shortcut={Shortcut}, Translation={Translation}, Clipboard={Clipboard}, Language={Language}",
                    IsKeyboardServiceRunning, IsTranslationServiceRunning, IsClipboardServiceRunning, IsLanguageDetectionServiceRunning);
                AppendDebugLog($"✅ SERVICES: All started successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start services");
                AppendDebugLog($"❌ SERVICES ERROR: {ex.Message}");
            }
        }

        private async Task StopServicesAsync()
        {
            try
            {
                AppendDebugLog("🛑 SERVICES: Stopping enterprise services...");
                
                // Stop shortcut service
                var shortcutResult = await _shortcutService.StopAsync();
                IsKeyboardServiceRunning = !shortcutResult;
                
                // Update other service statuses
                IsTranslationServiceRunning = false;
                IsClipboardServiceRunning = false;
                IsLanguageDetectionServiceRunning = false;

                AppendDebugLog("✅ SERVICES: All services stopped successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to stop services");
                AppendDebugLog($"❌ SERVICES ERROR: {ex.Message}");
            }
        }

        private async Task ResetSettingsAsync()
        {
            try
            {
                // NEW: Use Enterprise Architecture SettingsManager
                await _settingsManager.ResetToDefaultAsync();
                await LoadUserSettingsAsync();
                AppendDebugLog("✅ RESET: Settings reset to default via SettingsManager");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to reset settings");
                AppendDebugLog($"❌ RESET ERROR: {ex.Message}");
            }
        }



        private void AppendDebugLog(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            var logEntry = $"[{timestamp}] {message}";

            // Console output (ported from 3old)
            Console.WriteLine(logEntry);

            // UI output
            if (string.IsNullOrEmpty(DebugLogText))
            {
                DebugLogText = logEntry;
            }
            else
            {
                DebugLogText += Environment.NewLine + logEntry;
            }
        }

        /// <summary>
        /// Show translation popup với translation result
        /// </summary>
        public async Task ShowTranslationPopupAsync(string sourceText, string translatedText, string sourceLanguage = "", string targetLanguage = "")
        {
            try
            {
                // Create translation model
                var translationModel = new TranslationModel
                {
                    SourceText = sourceText,
                    TranslatedText = translatedText,
                    SourceLanguage = !string.IsNullOrEmpty(sourceLanguage) ? sourceLanguage : SelectedLanguage1?.Code ?? "auto",
                    TargetLanguage = !string.IsNullOrEmpty(targetLanguage) ? targetLanguage : SelectedLanguage2?.Code ?? "vi",
                    TranslationEngine = "Google Translate", // Default engine
                    CreatedAt = DateTime.Now
                };

                // Show popup với translation data
                _translationPopup.ShowWithTranslation(translationModel);

                AppendDebugLog($"✅ POPUP: Shown with text: {sourceText} → {translatedText}");
                _logger.LogInformation($"Translation popup shown: {sourceText} → {translatedText}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to show translation popup");
                AppendDebugLog($"❌ POPUP ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Test method để demo translation popup
        /// </summary>
        public async Task TestTranslationPopupAsync()
        {
            try
            {
                await ShowTranslationPopupAsync(
                    "Hello World",
                    "Xin chào thế giới",
                    "en",
                    "vi"
                );

                AppendDebugLog("🧪 TEST: Translation popup demo executed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to test translation popup");
                AppendDebugLog($"❌ TEST ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Test enterprise translation service với real API call
        /// </summary>
        public async Task TestEnterpriseTranslationAsync()
        {
            try
            {
                AppendDebugLog("🚀 ENTERPRISE TEST: Starting translation service test...");
                AppendDebugLog("📡 API: Connecting to Google Translate...");

                // Test basic translation
                var basicResult = await _translationService.TranslateAsync(
                    "Hello, how are you today?",
                    "en",
                    "vi");

                if (basicResult.IsSuccess)
                {
                    AppendDebugLog($"✅ BASIC: {basicResult.OriginalText} → {basicResult.TranslatedText}");
                    AppendDebugLog($"📊 Duration: {basicResult.Duration.TotalMilliseconds}ms, Provider: {basicResult.TranslationProvider}");
                    AppendDebugLog($"🎯 Confidence: {basicResult.ConfidenceScore:F2}");

                    // Show in popup
                    await ShowTranslationPopupAsync(
                        basicResult.OriginalText,
                        basicResult.TranslatedText,
                        basicResult.SourceLanguage,
                        basicResult.TargetLanguage
                    );
                }
                else
                {
                    AppendDebugLog($"❌ BASIC FAILED: {basicResult.ErrorMessage}");
                }

                // Test smart translation
                var smartResult = await _translationService.TranslateSmartAsync(
                    "Xin chào, bạn khỏe không?",
                    "en",
                    "vi");

                if (smartResult.IsSuccess)
                {
                    AppendDebugLog($"✅ SMART: {smartResult.OriginalText} → {smartResult.TranslatedText}");
                    AppendDebugLog($"🧠 Smart Routing: {smartResult.SmartRouting}");
                    AppendDebugLog($"🔍 Detected: {smartResult.DetectedLanguage} (confidence: {smartResult.DetectionConfidence:F2})");
                }
                else
                {
                    AppendDebugLog($"❌ SMART FAILED: {smartResult.ErrorMessage}");
                }

                // Test health check
                var healthResult = await _translationService.CheckHealthAsync();
                AppendDebugLog($"🏥 HEALTH: {healthResult.Status} - {healthResult.Description}");
                AppendDebugLog($"⏱️ Response Time: {healthResult.ResponseTime.TotalMilliseconds}ms");

                AppendDebugLog("🎉 ENTERPRISE TEST: All tests completed!");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Enterprise translation test failed");
                AppendDebugLog($"❌ ENTERPRISE TEST ERROR: {ex.Message}");
            }
        }

        #region NEW: Explicit Save/Cancel Methods

        /// <summary>
        /// Mark setting as changed and enable Save/Cancel buttons
        /// </summary>
        private void MarkAsChanged(string propertyName, object newValue)
        {
            try
            {
                // Store original value if not already stored
                if (!_originalValues.ContainsKey(propertyName))
                {
                    var currentValue = GetPropertyValue(propertyName);
                    _originalValues[propertyName] = currentValue;
                    _logger.LogDebug("🔄 DIRTY STATE: Stored original value for {Property}: '{Value}'", propertyName, currentValue);
                }

                // Check if value is different from original
                var originalValue = _originalValues[propertyName];
                var isDifferent = !Equals(newValue, originalValue);

                if (isDifferent)
                {
                    HasUnsavedChanges = true;
                    _logger.LogInformation("🔄 DIRTY STATE: {Property} changed from '{Original}' to '{New}' - Save/Cancel enabled",
                        propertyName, originalValue, newValue);
                }
                else
                {
                    // Value reverted to original - check if any other changes exist
                    CheckForRemainingChanges();
                }

                // Update command states
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking property as changed: {Property}", propertyName);
            }
        }

        /// <summary>
        /// Get current property value using reflection
        /// </summary>
        private object GetPropertyValue(string propertyName)
        {
            return propertyName switch
            {
                nameof(IsAutoTranslationEnabled) => _isAutoTranslationEnabled,
                nameof(IsRememberPositionEnabled) => _isRememberPositionEnabled,
                nameof(TranslationShortcut) => _translationShortcut,
                nameof(ReplaceShortcut) => _replaceShortcut,
                nameof(PopupAutoCloseSeconds) => _popupAutoCloseSeconds,
                nameof(SelectedLanguage1) => _selectedLanguage1?.Code ?? "",
                nameof(SelectedLanguage2) => _selectedLanguage2?.Code ?? "",
                _ => throw new ArgumentException($"Unknown property: {propertyName}")
            };
        }

        /// <summary>
        /// Check if any changes remain after a revert
        /// </summary>
        private void CheckForRemainingChanges()
        {
            var hasChanges = false;

            foreach (var kvp in _originalValues)
            {
                var currentValue = GetPropertyValue(kvp.Key);
                if (!Equals(currentValue, kvp.Value))
                {
                    hasChanges = true;
                    break;
                }
            }

            HasUnsavedChanges = hasChanges;
            _logger.LogDebug("🔄 DIRTY STATE: Remaining changes check - HasUnsavedChanges: {HasChanges}", hasChanges);
        }

        /// <summary>
        /// Save all settings - batch operation
        /// </summary>
        private async Task SaveAllSettingsAsync()
        {
            try
            {
                _logger.LogInformation("💾 EXPLICIT SAVE: Starting batch save of all settings");

                // Use existing SaveSettingsAsync method
                await SaveSettingsAsync();

                // Clear dirty state
                _originalValues.Clear();
                HasUnsavedChanges = false;

                _logger.LogInformation("💾 EXPLICIT SAVE: All settings saved successfully - dirty state cleared");
                AppendDebugLog("✅ SAVE: Tất cả cài đặt đã được lưu");

                // Update command states
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving all settings");
                AppendDebugLog($"❌ SAVE ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Cancel all changes - revert to original values
        /// </summary>
        private void CancelAllChanges()
        {
            try
            {
                _logger.LogInformation("🔄 CANCEL: Reverting all changes to original values");

                // Revert each changed property
                foreach (var kvp in _originalValues)
                {
                    RevertProperty(kvp.Key, kvp.Value);
                }

                // Clear dirty state
                _originalValues.Clear();
                HasUnsavedChanges = false;

                _logger.LogInformation("🔄 CANCEL: All changes reverted successfully");
                AppendDebugLog("🔄 CANCEL: Tất cả thay đổi đã được hủy");

                // Update command states
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error canceling changes");
                AppendDebugLog($"❌ CANCEL ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Revert specific property to original value
        /// </summary>
        private void RevertProperty(string propertyName, object originalValue)
        {
            _logger.LogDebug("🔄 REVERT: {Property} to '{Value}'", propertyName, originalValue);

            switch (propertyName)
            {
                case nameof(IsAutoTranslationEnabled):
                    _isAutoTranslationEnabled = (bool)originalValue;
                    OnPropertyChanged(nameof(IsAutoTranslationEnabled));
                    break;
                case nameof(IsRememberPositionEnabled):
                    _isRememberPositionEnabled = (bool)originalValue;
                    OnPropertyChanged(nameof(IsRememberPositionEnabled));
                    break;
                case nameof(TranslationShortcut):
                    _translationShortcut = (string)originalValue;
                    OnPropertyChanged(nameof(TranslationShortcut));
                    break;
                case nameof(ReplaceShortcut):
                    _replaceShortcut = (string)originalValue;
                    OnPropertyChanged(nameof(ReplaceShortcut));
                    break;
                case nameof(PopupAutoCloseSeconds):
                    _popupAutoCloseSeconds = (int)originalValue;
                    OnPropertyChanged(nameof(PopupAutoCloseSeconds));
                    break;
                case nameof(SelectedLanguage1):
                    var lang1Code = (string)originalValue;
                    _selectedLanguage1 = SupportedLanguages.FirstOrDefault(l => l.Code == lang1Code);
                    OnPropertyChanged(nameof(SelectedLanguage1));
                    break;
                case nameof(SelectedLanguage2):
                    var lang2Code = (string)originalValue;
                    _selectedLanguage2 = SupportedLanguages.FirstOrDefault(l => l.Code == lang2Code);
                    OnPropertyChanged(nameof(SelectedLanguage2));
                    break;
            }
        }

        #endregion

        #region Auto-Save Methods (3old focus management pattern)

        /// <summary>
        /// Trigger shortcut auto-save when focus lost (3old pattern)
        /// </summary>
        public void TriggerShortcutAutoSave(string shortcutType)
        {
            try
            {
                _logger.LogInformation("🔄 AUTO-SAVE: Triggering {ShortcutType} shortcut auto-save", shortcutType);

                // Auto-save current settings immediately (3old behavior)
                _ = SaveSettingsAsync();

                AppendDebugLog($"🔄 AUTO-SAVE: {shortcutType} shortcut saved on focus lost");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in shortcut auto-save for {ShortcutType}", shortcutType);
                AppendDebugLog($"❌ AUTO-SAVE ERROR: {shortcutType} shortcut - {ex.Message}");
            }
        }

        /// <summary>
        /// Trigger settings auto-save when focus lost (3old pattern)
        /// </summary>
        public void TriggerSettingsAutoSave(string settingType)
        {
            try
            {
                _logger.LogInformation("🔄 AUTO-SAVE: Triggering {SettingType} setting auto-save", settingType);

                // Auto-save current settings immediately (3old behavior)
                _ = SaveSettingsAsync();

                AppendDebugLog($"🔄 AUTO-SAVE: {settingType} setting saved on focus lost");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in settings auto-save for {SettingType}", settingType);
                AppendDebugLog($"❌ AUTO-SAVE ERROR: {settingType} setting - {ex.Message}");
            }
        }

        /// <summary>
        /// Trigger language auto-save when focus lost (3old pattern)
        /// </summary>
        public void TriggerLanguageAutoSave(string languageType)
        {
            try
            {
                _logger.LogInformation("🔄 AUTO-SAVE: Triggering {LanguageType} language auto-save", languageType);

                // Auto-save current settings immediately (3old behavior)
                _ = SaveSettingsAsync();

                AppendDebugLog($"🔄 AUTO-SAVE: {languageType} language saved on focus lost");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in language auto-save for {LanguageType}", languageType);
                AppendDebugLog($"❌ AUTO-SAVE ERROR: {languageType} language - {ex.Message}");
            }
        }

        #endregion

        #region OLD SHORTCUT CAPTURE METHODS REMOVED - Using new PreviewKeyDown approach

        // ALL OLD CAPTURE METHODS REMOVED - Using new PreviewKeyDown approach

        // ALL REMAINING OLD CAPTURE METHODS REMOVED










        /// <summary>
        /// Convert key codes to shortcut string - delegate to ShortcutService for consistency
        /// </summary>
        private string ConvertKeysToShortcutString(HashSet<int> keys)
        {
            try
            {
                if (keys.Count == 0) return string.Empty;

                // Delegate to ShortcutService for unified logic
                var shortcutString = _shortcutService.FormatShortcutText(new ShortcutConfiguration
                {
                    KeyCodes = keys.ToList(),
                    DisplayText = string.Empty // Will be generated
                });

                _logger.LogInformation("🔄 CONVERT VM: Delegated to ShortcutService - Result: '{ShortcutString}'", shortcutString);
                return shortcutString;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error converting keys to shortcut string via delegation");

                // Fallback to original logic if delegation fails
                return ConvertKeysToShortcutStringFallback(keys);
            }
        }

        /// <summary>
        /// Fallback conversion logic (original implementation)
        /// </summary>
        private string ConvertKeysToShortcutStringFallback(HashSet<int> keys)
        {
            try
            {
                if (keys.Count == 0) return string.Empty;

                // Double-press modifier keys support
                var doublePressModifiers = new HashSet<int>
                {
                    0xA0, 0xA1, // Left/Right Shift
                    0xA2, 0xA3, // Left/Right Ctrl
                    0xA4, 0xA5, // Left/Right Alt
                    0x5B, 0x5C  // Left/Right Win
                };

                // Check for duplicate marker (negative key code)
                var positiveKeys = keys.Where(k => k > 0).ToList();
                var negativeKeys = keys.Where(k => k < 0).Select(k => -k).ToList();

                // If we have both positive and negative of same key, it's a duplicate
                foreach (var positiveKey in positiveKeys)
                {
                    if (negativeKeys.Contains(positiveKey) && doublePressModifiers.Contains(positiveKey))
                    {
                        var modifierName = GetModifierName(positiveKey);
                        var doublePressResult = $"{modifierName}+{modifierName}";
                        _logger.LogInformation("🔄 CONVERT VM FALLBACK: Duplicate marker detected - {DoublePressResult}", doublePressResult);
                        return doublePressResult;
                    }
                }

                // Special handling for double-press detection (2 identical keys) - fallback
                if (keys.Count == 2)
                {
                    var keyList = keys.ToList();
                    var firstKey = keyList[0];
                    var secondKey = keyList[1];

                    // Check if both keys are the same modifier (conceptual double-press)
                    if (firstKey == secondKey && doublePressModifiers.Contains(firstKey))
                    {
                        var modifierName = GetModifierName(firstKey);
                        var doublePressResult = $"{modifierName}+{modifierName}";
                        _logger.LogInformation("🔄 CONVERT VM FALLBACK: Double-press detected - {DoublePressResult}", doublePressResult);
                        return doublePressResult;
                    }
                }

                var modifiers = new List<string>();
                var mainKey = string.Empty;

                foreach (var key in keys)
                {
                    switch (key)
                    {
                        // Modifier keys
                        case 0xA0: // Left Shift
                        case 0xA1: // Right Shift
                            if (!modifiers.Contains("Shift")) modifiers.Add("Shift");
                            break;
                        case 0xA2: // Left Ctrl
                        case 0xA3: // Right Ctrl
                            if (!modifiers.Contains("Ctrl")) modifiers.Add("Ctrl");
                            break;
                        case 0xA4: // Left Alt
                        case 0xA5: // Right Alt
                            if (!modifiers.Contains("Alt")) modifiers.Add("Alt");
                            break;
                        case 0x5B: // Left Win
                        case 0x5C: // Right Win
                            if (!modifiers.Contains("Win")) modifiers.Add("Win");
                            break;

                        default:
                            // Regular keys
                            if (string.IsNullOrEmpty(mainKey))
                            {
                                mainKey = GetKeyName(key);
                            }
                            break;
                    }
                }

                // Build shortcut string (3old pattern)
                var result = string.Join("+", modifiers);
                if (!string.IsNullOrEmpty(mainKey))
                {
                    if (!string.IsNullOrEmpty(result))
                        result += "+";
                    result += mainKey;
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error converting keys to shortcut string");
                return string.Empty;
            }
        }

        /// <summary>
        /// Get modifier key name for display (double-press support)
        /// </summary>
        private string GetModifierName(int keyCode)
        {
            return keyCode switch
            {
                0xA0 or 0xA1 => "Shift",
                0xA2 or 0xA3 => "Ctrl",
                0xA4 or 0xA5 => "Alt",
                0x5B or 0x5C => "Win",
                _ => $"Key{keyCode}"
            };
        }

        /// <summary>
        /// Get key name from virtual key code with special key display logic
        /// </summary>
        private string GetKeyName(int virtualKey)
        {
            try
            {
                // Check if this is a common key first
                if (IsCommonKey(virtualKey))
                {
                    // Common keys mapping - display normal names
                    return virtualKey switch
                    {
                        0x41 => "A", 0x42 => "B", 0x43 => "C", 0x44 => "D", 0x45 => "E",
                        0x46 => "F", 0x47 => "G", 0x48 => "H", 0x49 => "I", 0x4A => "J",
                        0x4B => "K", 0x4C => "L", 0x4D => "M", 0x4E => "N", 0x4F => "O",
                        0x50 => "P", 0x51 => "Q", 0x52 => "R", 0x53 => "S", 0x54 => "T",
                        0x55 => "U", 0x56 => "V", 0x57 => "W", 0x58 => "X", 0x59 => "Y",
                        0x5A => "Z",
                        0x30 => "0", 0x31 => "1", 0x32 => "2", 0x33 => "3", 0x34 => "4",
                        0x35 => "5", 0x36 => "6", 0x37 => "7", 0x38 => "8", 0x39 => "9",
                        0x70 => "F1", 0x71 => "F2", 0x72 => "F3", 0x73 => "F4",
                        0x74 => "F5", 0x75 => "F6", 0x76 => "F7", 0x77 => "F8",
                        0x78 => "F9", 0x79 => "F10", 0x7A => "F11", 0x7B => "F12",
                        0x20 => "Space", 0x0D => "Enter", 0x1B => "Esc", 0x09 => "Tab",
                        0x08 => "Backspace", 0x2E => "Delete", 0x24 => "Home", 0x23 => "End",
                        0x21 => "PageUp", 0x22 => "PageDown",
                        0x25 => "Left", 0x26 => "Up", 0x27 => "Right", 0x28 => "Down",
                        _ => $"Key{virtualKey}" // Fallback for unmapped common keys
                    };
                }
                else
                {
                    // Special key - display as "Phím đặc biệt(VK_XXX)"
                    return $"Phím đặc biệt(VK_{virtualKey})";
                }
            }
            catch
            {
                return $"Phím đặc biệt(VK_{virtualKey})";
            }
        }

        /// <summary>
        /// Check if virtual key code is a common key (not special)
        /// </summary>
        private bool IsCommonKey(int virtualKey)
        {
            // Modifier keys (Ctrl, Alt, Shift, Win)
            if (virtualKey == 0xA0 || virtualKey == 0xA1 || // Shift
                virtualKey == 0xA2 || virtualKey == 0xA3 || // Ctrl
                virtualKey == 0xA4 || virtualKey == 0xA5 || // Alt
                virtualKey == 0x5B || virtualKey == 0x5C)   // Win
                return true;

            // A-Z keys (0x41-0x5A)
            if (virtualKey >= 0x41 && virtualKey <= 0x5A)
                return true;

            // 0-9 keys (0x30-0x39)
            if (virtualKey >= 0x30 && virtualKey <= 0x39)
                return true;

            // F1-F12 keys (0x70-0x7B)
            if (virtualKey >= 0x70 && virtualKey <= 0x7B)
                return true;

            // Common special keys
            return virtualKey switch
            {
                0x20 => true, // Space
                0x0D => true, // Enter
                0x1B => true, // Esc
                0x09 => true, // Tab
                0x08 => true, // Backspace
                0x2E => true, // Delete
                0x24 => true, // Home
                0x23 => true, // End
                0x21 => true, // PageUp
                0x22 => true, // PageDown
                0x25 => true, // Left
                0x26 => true, // Up
                0x27 => true, // Right
                0x28 => true, // Down
                _ => false    // All other keys are special
            };
        }





        /// <summary>
        /// Clear translation shortcut and reset to placeholder
        /// </summary>
        private void ClearTranslationShortcut()
        {
            try
            {
                _logger.LogInformation("🗑️ CLEAR: Clearing translation shortcut to placeholder");

                // OLD CAPTURE KEYS REMOVED - Using new PreviewKeyDown approach

                // NEW: Clear to empty - no placeholder needed
                TranslationShortcut = "";

                // Don't save settings yet - wait for new shortcut or cancel
                _logger.LogInformation("🗑️ CLEAR: Translation shortcut cleared to empty");
                AppendDebugLog("🗑️ CLEAR: Translation shortcut cleared - ready for new input");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing translation shortcut");
                AppendDebugLog($"❌ CLEAR ERROR: Translation - {ex.Message}");
            }
        }

        /// <summary>
        /// Clear replace shortcut and reset to placeholder
        /// </summary>
        private void ClearReplaceShortcut()
        {
            try
            {
                _logger.LogInformation("🗑️ CLEAR: Clearing replace shortcut to placeholder");

                // OLD CAPTURE KEYS REMOVED - Using new PreviewKeyDown approach

                // NEW: Clear to empty - no placeholder needed
                ReplaceShortcut = "";

                // Don't save settings yet - wait for new shortcut or cancel
                _logger.LogInformation("🗑️ CLEAR: Replace shortcut cleared to empty");
                AppendDebugLog("🗑️ CLEAR: Replace shortcut cleared - ready for new input");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing replace shortcut");
                AppendDebugLog($"❌ CLEAR ERROR: Replace - {ex.Message}");
            }
        }

        /// <summary>
        /// Handle shortcut pressed event from ShortcutService - MISSING FUNCTIONALITY
        /// </summary>
        private async void OnShortcutPressed(object? sender, ShortcutPressedEventArgs e)
        {
            try
            {
                _logger.LogInformation("🔍 SHORTCUT PRESSED: Received event - Name={Name}, Keys={KeyCount}",
                    e.ShortcutName, e.Keys?.Count ?? 0);

                AppendDebugLog($"🚀 SHORTCUT TRIGGERED: {e.ShortcutName}");

                // Handle different shortcut types
                switch (e.ShortcutName?.ToLower())
                {
                    case "translation":
                    case "translate":
                        _logger.LogInformation("🔍 TRANSLATION SHORTCUT: Triggering translation workflow");
                        await HandleTranslationShortcutPressed();
                        break;

                    case "replace":
                        _logger.LogInformation("🔍 REPLACE SHORTCUT: Triggering replace workflow");
                        await HandleReplaceShortcutPressed();
                        break;

                    default:
                        _logger.LogWarning("🔍 UNKNOWN SHORTCUT: {Name} - no handler defined", e.ShortcutName);
                        AppendDebugLog($"❓ UNKNOWN SHORTCUT: {e.ShortcutName}");
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling shortcut pressed event: {ShortcutName}", e.ShortcutName);
                AppendDebugLog($"❌ SHORTCUT PRESSED ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Register shortcuts with ShortcutService
        /// </summary>
        private async Task RegisterShortcutsAsync()
        {
            try
            {
                _logger.LogInformation("🔍 REGISTER: Starting shortcut registration");

                // Register translation shortcut (only if not empty)
                if (!string.IsNullOrEmpty(TranslationShortcut))
                {
                    var translationConfig = new ShortcutConfiguration
                    {
                        DisplayText = TranslationShortcut,
                        KeyCodes = new List<int>(), // Will be parsed from display text
                        IsEnabled = true
                    };

                    var success = await _shortcutService.RegisterShortcutAsync("translation", translationConfig);
                    _logger.LogInformation("🔍 REGISTER: Translation shortcut '{Shortcut}' registration = {Success}",
                        TranslationShortcut, success);
                    AppendDebugLog($"📝 REGISTER: Translation shortcut = {success}");
                }
                else
                {
                    _logger.LogInformation("🔍 REGISTER: Translation shortcut is empty - skipping registration");
                    AppendDebugLog("📝 REGISTER: Translation shortcut = skipped (empty)");
                }

                // Register replace shortcut (only if not empty)
                if (!string.IsNullOrEmpty(ReplaceShortcut))
                {
                    var replaceConfig = new ShortcutConfiguration
                    {
                        DisplayText = ReplaceShortcut,
                        KeyCodes = new List<int>(), // Will be parsed from display text
                        IsEnabled = true
                    };

                    var success = await _shortcutService.RegisterShortcutAsync("replace", replaceConfig);
                    _logger.LogInformation("🔍 REGISTER: Replace shortcut '{Shortcut}' registration = {Success}",
                        ReplaceShortcut, success);
                    AppendDebugLog($"📝 REGISTER: Replace shortcut = {success}");
                }
                else
                {
                    _logger.LogInformation("🔍 REGISTER: Replace shortcut is empty - skipping registration");
                    AppendDebugLog("📝 REGISTER: Replace shortcut = skipped (empty)");
                }

                _logger.LogInformation("🔍 REGISTER: Shortcut registration completed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering shortcuts");
                AppendDebugLog($"❌ REGISTER ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Re-register translation shortcut when it changes
        /// </summary>
        private async Task ReRegisterTranslationShortcutAsync(string newShortcut)
        {
            try
            {
                _logger.LogInformation("🔄 RE-REGISTER: Re-registering translation shortcut to '{NewShortcut}'", newShortcut);
                AppendDebugLog($"🔄 RE-REGISTER: Translation shortcut changing to '{newShortcut}'");

                // First, unregister the old shortcut
                var unregisterSuccess = await _shortcutService.UnregisterShortcutAsync("translation");
                _logger.LogInformation("🗑️ UNREGISTER: Translation shortcut unregistered = {Success}", unregisterSuccess);

                // Then register the new shortcut (if not empty)
                if (!string.IsNullOrEmpty(newShortcut))
                {
                    var newConfig = new ShortcutConfiguration
                    {
                        DisplayText = newShortcut,
                        KeyCodes = new List<int>(), // Will be parsed from display text
                        IsEnabled = true
                    };

                    var registerSuccess = await _shortcutService.RegisterShortcutAsync("translation", newConfig);
                    _logger.LogInformation("✅ RE-REGISTER: Translation shortcut '{Shortcut}' registered = {Success}",
                        newShortcut, registerSuccess);
                    AppendDebugLog($"✅ RE-REGISTER: Translation shortcut = {registerSuccess}");
                }
                else
                {
                    _logger.LogInformation("🔄 RE-REGISTER: New translation shortcut is empty, only unregistered old one");
                    AppendDebugLog("🔄 RE-REGISTER: Translation shortcut cleared");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error re-registering translation shortcut");
                AppendDebugLog($"❌ RE-REGISTER ERROR: Translation - {ex.Message}");
            }
        }

        /// <summary>
        /// Re-register replace shortcut when it changes
        /// </summary>
        private async Task ReRegisterReplaceShortcutAsync(string newShortcut)
        {
            try
            {
                _logger.LogInformation("🔄 RE-REGISTER: Re-registering replace shortcut to '{NewShortcut}'", newShortcut);
                AppendDebugLog($"🔄 RE-REGISTER: Replace shortcut changing to '{newShortcut}'");

                // First, unregister the old shortcut
                var unregisterSuccess = await _shortcutService.UnregisterShortcutAsync("replace");
                _logger.LogInformation("🗑️ UNREGISTER: Replace shortcut unregistered = {Success}", unregisterSuccess);

                // Then register the new shortcut (if not empty)
                if (!string.IsNullOrEmpty(newShortcut))
                {
                    var newConfig = new ShortcutConfiguration
                    {
                        DisplayText = newShortcut,
                        KeyCodes = new List<int>(), // Will be parsed from display text
                        IsEnabled = true
                    };

                    var registerSuccess = await _shortcutService.RegisterShortcutAsync("replace", newConfig);
                    _logger.LogInformation("✅ RE-REGISTER: Replace shortcut '{Shortcut}' registered = {Success}",
                        newShortcut, registerSuccess);
                    AppendDebugLog($"✅ RE-REGISTER: Replace shortcut = {registerSuccess}");
                }
                else
                {
                    _logger.LogInformation("🔄 RE-REGISTER: New replace shortcut is empty, only unregistered old one");
                    AppendDebugLog("🔄 RE-REGISTER: Replace shortcut cleared");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error re-registering replace shortcut");
                AppendDebugLog($"❌ RE-REGISTER ERROR: Replace - {ex.Message}");
            }
        }

        /// <summary>
        /// Check currently registered shortcuts for debugging
        /// </summary>
        private async Task CheckRegisteredShortcutsAsync()
        {
            try
            {
                _logger.LogInformation("🔍 CHECK SHORTCUTS: Checking currently registered shortcuts...");
                AppendDebugLog("🔍 CHECK: Getting registered shortcuts...");

                var registeredShortcuts = await _shortcutService.GetRegisteredShortcutsAsync();

                _logger.LogInformation("🔍 REGISTERED SHORTCUTS: Total={Count}", registeredShortcuts.Count);
                AppendDebugLog($"📋 REGISTERED SHORTCUTS ({registeredShortcuts.Count}):");

                foreach (var shortcut in registeredShortcuts)
                {
                    _logger.LogInformation("🔍 SHORTCUT: {Name} -> '{DisplayText}'", shortcut.Key, shortcut.Value.DisplayText);
                    AppendDebugLog($"  • {shortcut.Key}: '{shortcut.Value.DisplayText}'");
                }

                if (registeredShortcuts.Count == 0)
                {
                    _logger.LogWarning("🔍 NO SHORTCUTS: No shortcuts are currently registered!");
                    AppendDebugLog("⚠️ NO SHORTCUTS REGISTERED!");
                }

                // Also log current property values
                _logger.LogInformation("🔍 PROPERTY VALUES: TranslationShortcut='{Translation}', ReplaceShortcut='{Replace}'",
                    TranslationShortcut ?? "NULL", ReplaceShortcut ?? "NULL");
                AppendDebugLog($"📝 PROPERTIES: Translation='{TranslationShortcut}', Replace='{ReplaceShortcut}'");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking registered shortcuts");
                AppendDebugLog($"❌ CHECK ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Test double-press functionality
        /// </summary>
        private async Task TestDoublePressAsync()
        {
            try
            {
                _logger.LogInformation("🔄 DOUBLE-PRESS TEST: Starting double-press functionality test");
                AppendDebugLog("🔄 DOUBLE-PRESS TEST: Testing double-press detection...");

                // Test double-press shortcut creation
                var testKeys = new HashSet<int> { 0xA2, 0xA2 }; // Ctrl+Ctrl
                var doublePressShortcut = ConvertKeysToShortcutString(testKeys);

                _logger.LogInformation("🔄 TEST: Created double-press shortcut: '{Shortcut}'", doublePressShortcut);
                AppendDebugLog($"🔄 TEST: Double-press shortcut created: '{doublePressShortcut}'");

                // Check if this matches any registered shortcuts
                var registeredShortcuts = await _shortcutService.GetRegisteredShortcutsAsync();
                var matchFound = false;

                foreach (var registered in registeredShortcuts)
                {
                    if (string.Equals(doublePressShortcut, registered.Value.DisplayText, StringComparison.OrdinalIgnoreCase))
                    {
                        matchFound = true;
                        _logger.LogInformation("🎯 TEST: Found matching registered shortcut: {Name} -> '{Shortcut}'",
                            registered.Key, registered.Value.DisplayText);
                        AppendDebugLog($"🎯 TEST: Match found - {registered.Key}");
                        break;
                    }
                }

                if (!matchFound)
                {
                    _logger.LogInformation("🔍 TEST: No matching registered shortcut found for '{Shortcut}'", doublePressShortcut);
                    AppendDebugLog($"🔍 TEST: No match found for '{doublePressShortcut}'");
                }

                // Test modifier name conversion
                var modifierNames = new[]
                {
                    (0xA2, "Ctrl"),
                    (0xA4, "Alt"),
                    (0xA0, "Shift"),
                    (0x5B, "Win")
                };

                foreach (var (keyCode, expectedName) in modifierNames)
                {
                    var actualName = GetModifierName(keyCode);
                    var testResult = actualName == expectedName ? "✅ PASS" : "❌ FAIL";
                    _logger.LogInformation("🔄 TEST: Modifier {KeyCode} -> '{ActualName}' (expected '{ExpectedName}') {Result}",
                        keyCode, actualName, expectedName, testResult);
                    AppendDebugLog($"🔄 TEST: {keyCode} -> '{actualName}' {testResult}");
                }

                // Test double-press matching logic
                _logger.LogInformation("🔄 TEST: Testing double-press matching logic");
                AppendDebugLog("🔄 TEST: Testing double-press matching scenarios...");

                var currentTranslationShortcut = TranslationShortcut;
                _logger.LogInformation("🔄 TEST: Current translation shortcut: '{Shortcut}'", currentTranslationShortcut);
                AppendDebugLog($"🔄 TEST: Current translation shortcut: '{currentTranslationShortcut}'");

                // Test scenarios
                var testScenarios = new[]
                {
                    ("Ctrl+Ctrl", "Ctrl", "Should match single Ctrl"),
                    ("Ctrl+Ctrl", "Ctrl+Ctrl", "Should match exact double"),
                    ("Alt+Alt", "Alt", "Should match single Alt"),
                    ("Shift+Shift", "Shift", "Should match single Shift"),
                    ("Ctrl+Ctrl", "Alt", "Should NOT match different modifier")
                };

                foreach (var (testDoublePress, testRegistered, description) in testScenarios)
                {
                    var modifierName = testDoublePress.Split('+')[0]; // Get first part
                    bool exactMatch = string.Equals(testDoublePress, testRegistered, StringComparison.OrdinalIgnoreCase);
                    bool smartMatch = string.Equals(modifierName, testRegistered, StringComparison.OrdinalIgnoreCase);
                    bool shouldMatch = exactMatch || smartMatch;

                    var result = shouldMatch ? "✅ MATCH" : "❌ NO MATCH";
                    _logger.LogInformation("🔄 TEST: '{TestDoublePress}' vs '{TestRegistered}' -> {Result} ({Description})",
                        testDoublePress, testRegistered, result, description);
                    AppendDebugLog($"🔄 TEST: '{testDoublePress}' vs '{testRegistered}' -> {result}");
                }

                _logger.LogInformation("🔄 DOUBLE-PRESS TEST: Test completed");
                AppendDebugLog("🔄 DOUBLE-PRESS TEST: Test completed - check logs for details");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in double-press test");
                AppendDebugLog($"❌ DOUBLE-PRESS TEST ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Confirm captured shortcut (called from View when focus lost)
        /// </summary>
        public void ConfirmCapturedShortcut()
        {
            try
            {
                _logger.LogInformation("🎯 VM CONFIRM: Confirming captured shortcut via ShortcutService");
                _shortcutService.ConfirmCapturedShortcut();
                AppendDebugLog("🎯 CONFIRM: Shortcut confirmation requested");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming captured shortcut");
                AppendDebugLog($"❌ CONFIRM ERROR: {ex.Message}");
            }
        }



        /// <summary>
        /// Handle translation shortcut pressed - get clipboard text and translate
        /// </summary>
        private async Task HandleTranslationShortcutPressed()
        {
            try
            {
                _logger.LogInformation("🔍 TRANSLATION WORKFLOW: Starting translation shortcut handler");
                AppendDebugLog("🚀 TRANSLATION: Getting clipboard text...");

                // Get clipboard text
                string clipboardText = "";
                try
                {
                    if (System.Windows.Clipboard.ContainsText())
                    {
                        clipboardText = System.Windows.Clipboard.GetText();
                        _logger.LogInformation("🔍 CLIPBOARD: Retrieved text - Length={Length}, Preview='{Preview}'",
                            clipboardText.Length, clipboardText.Length > 50 ? clipboardText.Substring(0, 50) + "..." : clipboardText);
                    }
                    else
                    {
                        _logger.LogWarning("🔍 CLIPBOARD: No text content available");
                        AppendDebugLog("❌ CLIPBOARD: No text to translate");
                        return;
                    }
                }
                catch (Exception clipEx)
                {
                    _logger.LogError(clipEx, "Error accessing clipboard");
                    AppendDebugLog($"❌ CLIPBOARD ERROR: {clipEx.Message}");
                    return;
                }

                if (string.IsNullOrWhiteSpace(clipboardText))
                {
                    _logger.LogWarning("🔍 CLIPBOARD: Text is empty or whitespace");
                    AppendDebugLog("❌ CLIPBOARD: Empty text");
                    return;
                }

                AppendDebugLog($"📝 CLIPBOARD: Got text ({clipboardText.Length} chars)");

                // Call translation service
                _logger.LogInformation("🔍 TRANSLATION: Calling translation service");
                AppendDebugLog("🌐 TRANSLATION: Calling Google Translate...");

                var result = await _translationService.TranslateAsync(
                    clipboardText,
                    "auto", // Auto-detect source language
                    "vi"    // Target Vietnamese
                );

                if (result.IsSuccess)
                {
                    _logger.LogInformation("🔍 TRANSLATION: Success - Original='{Original}', Translated='{Translated}'",
                        result.OriginalText, result.TranslatedText);

                    AppendDebugLog($"✅ TRANSLATION: {result.OriginalText} → {result.TranslatedText}");

                    // Show popup
                    await ShowTranslationPopupAsync(
                        result.OriginalText,
                        result.TranslatedText,
                        result.SourceLanguage,
                        result.TargetLanguage
                    );
                }
                else
                {
                    _logger.LogError("🔍 TRANSLATION: Failed - {Error}", result.ErrorMessage);
                    AppendDebugLog($"❌ TRANSLATION FAILED: {result.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in translation shortcut handler");
                AppendDebugLog($"❌ TRANSLATION ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Handle replace shortcut pressed - auto-copy + translate + paste workflow
        /// </summary>
        private async Task HandleReplaceShortcutPressed()
        {
            try
            {
                _logger.LogInformation("🔍 REPLACE WORKFLOW: Starting auto-copy + translate + paste workflow");
                AppendDebugLog("🚀 REPLACE: Starting auto-copy + translate + paste workflow...");

                // Step 1: Auto-copy selected text first
                AppendDebugLog("📋 AUTO-COPY: Automatically copying selected text...");
                string originalClipboard = "";

                try
                {
                    // Backup original clipboard
                    if (System.Windows.Clipboard.ContainsText())
                    {
                        originalClipboard = System.Windows.Clipboard.GetText();
                        _logger.LogInformation("🔍 BACKUP: Saved original clipboard - Length={Length}", originalClipboard?.Length ?? 0);
                    }
                }
                catch (Exception backupEx)
                {
                    _logger.LogWarning(backupEx, "Could not backup clipboard");
                    AppendDebugLog("⚠️ BACKUP: Could not backup clipboard");
                }

                // Auto-send Ctrl+C to copy selected text
                try
                {
                    _logger.LogInformation("🔍 AUTO-COPY: Sending Ctrl+C to copy selected text");
                    AppendDebugLog("⌨️ AUTO-COPY: Sending Ctrl+C...");

                    await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                    {
                        SendKeys.SendWait("^c");
                    });

                    // Wait for copy to complete
                    await Task.Delay(200);

                    _logger.LogInformation("🔍 AUTO-COPY: Ctrl+C sent successfully");
                    AppendDebugLog("✅ AUTO-COPY: Copy command sent");
                }
                catch (Exception copyEx)
                {
                    _logger.LogError(copyEx, "Error sending auto-copy command");
                    AppendDebugLog($"❌ AUTO-COPY ERROR: {copyEx.Message}");
                    AppendDebugLog("💡 TIP: Please select text first, then press Ctrl+Shift+R");
                    return;
                }

                // Step 2: Get text from clipboard after auto-copy
                AppendDebugLog("📋 CLIPBOARD: Getting text from clipboard after auto-copy...");
                string clipboardText = "";

                try
                {
                    if (System.Windows.Clipboard.ContainsText())
                    {
                        clipboardText = System.Windows.Clipboard.GetText();
                        _logger.LogInformation("🔍 CLIPBOARD: Retrieved clipboard text - Length={Length}", clipboardText?.Length ?? 0);
                    }
                    else
                    {
                        _logger.LogWarning("🔍 CLIPBOARD: No text in clipboard after auto-copy");
                        AppendDebugLog("❌ CLIPBOARD: No text found in clipboard after auto-copy");
                        AppendDebugLog("💡 TIP: Please select text first, then press Ctrl+Shift+R");
                        return;
                    }
                }
                catch (Exception clipEx)
                {
                    _logger.LogError(clipEx, "Error accessing clipboard after auto-copy");
                    AppendDebugLog($"❌ CLIPBOARD ERROR: {clipEx.Message}");
                    AppendDebugLog("💡 TIP: Try selecting text again and ensure no other application is blocking clipboard access");
                    return;
                }

                // Allow translation even if clipboard unchanged (for continuous translation)
                // This enables "Friend" → "Bạn" → "Friend" → "Bạn" workflow
                if (clipboardText == originalClipboard)
                {
                    _logger.LogInformation("🔍 CLIPBOARD: Same text as backup - allowing continuous translation");
                    AppendDebugLog("🔄 CLIPBOARD: Continuous translation mode - translating same text again");
                }

                if (string.IsNullOrWhiteSpace(clipboardText))
                {
                    _logger.LogWarning("🔍 CLIPBOARD: Clipboard text is empty or whitespace after auto-copy");
                    AppendDebugLog("❌ CLIPBOARD: Empty or whitespace text after auto-copy");
                    AppendDebugLog("💡 TIP: Please select meaningful text first, then press Ctrl+Shift+R");
                    return;
                }

                // Trim and validate text
                clipboardText = clipboardText.Trim();
                if (clipboardText.Length > 5000)
                {
                    _logger.LogWarning("🔍 CLIPBOARD: Text too long - Length={Length}", clipboardText.Length);
                    AppendDebugLog($"❌ CLIPBOARD: Text too long ({clipboardText.Length} chars) - maximum 5000 characters");
                    return;
                }

                _logger.LogInformation("🔍 CLIPBOARD: Successfully retrieved clipboard text after auto-copy - Length={Length}", clipboardText.Length);
                AppendDebugLog($"✅ CLIPBOARD: Got text after auto-copy ({clipboardText.Length} chars)");
                AppendDebugLog($"📝 CLIPBOARD TEXT: '{clipboardText.Substring(0, Math.Min(50, clipboardText.Length))}{(clipboardText.Length > 50 ? "..." : "")}'");

                // DETAILED DEBUG: Log exact clipboard text with hex representation
                _logger.LogInformation("🔍 DEBUG CLIPBOARD: Raw text='{Text}', Length={Length}",
                    clipboardText, clipboardText.Length);
                _logger.LogInformation("🔍 DEBUG CLIPBOARD: Hex bytes=[{HexBytes}]",
                    string.Join(" ", System.Text.Encoding.UTF8.GetBytes(clipboardText).Select(b => $"0x{b:X2}")));
                _logger.LogInformation("🔍 DEBUG CLIPBOARD: First 5 chars=[{FirstChars}]",
                    string.Join(", ", clipboardText.Take(5).Select(c => $"'{c}'(U+{(int)c:X4})")));

                // Step 3: Smart translation using proper logic (same as translation shortcut)
                AppendDebugLog("🌐 TRANSLATE: Starting smart translation with proper language detection...");

                _logger.LogInformation("🔍 TRANSLATE: Using smart translation logic - detecting language first");

                // DETAILED DEBUG: Log input to translation service
                _logger.LogInformation("🔍 DEBUG TRANSLATE INPUT: Text='{Text}', Length={Length}",
                    clipboardText, clipboardText.Length);
                _logger.LogInformation("🔍 DEBUG TRANSLATE INPUT: Hex bytes=[{HexBytes}]",
                    string.Join(" ", System.Text.Encoding.UTF8.GetBytes(clipboardText).Select(b => $"0x{b:X2}")));
                _logger.LogInformation("🔍 DEBUG TRANSLATE INPUT: First char='{FirstChar}'(U+{FirstCharCode}), Last char='{LastChar}'(U+{LastCharCode})",
                    clipboardText[0], (int)clipboardText[0], clipboardText[clipboardText.Length-1], (int)clipboardText[clipboardText.Length-1]);

                // Use smart translation with proper language detection and routing logic
                // This uses the same logic as the translation shortcut:
                // - If detected = vi → translate to en
                // - If detected = en → translate to vi
                // - If detected = other → translate to vi (primary language)
                var translationResult = await _translationService.TranslateSmartAsync(
                    clipboardText,
                    "vi", // Primary language (Vietnamese)
                    "en"  // Secondary language (English)
                );

                _logger.LogInformation("🔍 TRANSLATE: Smart translation completed - Success={Success}",
                    translationResult.IsSuccess);

                if (!translationResult.IsSuccess)
                {
                    _logger.LogError("🔍 TRANSLATE: Translation failed - {Error}", translationResult.ErrorMessage);
                    AppendDebugLog($"❌ TRANSLATE FAILED: {translationResult.ErrorMessage}");
                    return;
                }

                string translatedText = translationResult.TranslatedText ?? "";
                if (string.IsNullOrWhiteSpace(translatedText))
                {
                    _logger.LogWarning("🔍 TRANSLATE: Translation result is empty");
                    AppendDebugLog("❌ TRANSLATE: Empty translation result");
                    return;
                }

                _logger.LogInformation("🔍 TRANSLATE: Translation successful - Length={Length}", translatedText.Length);

                // DETAILED DEBUG: Log translation output with hex representation
                _logger.LogInformation("🔍 DEBUG TRANSLATE OUTPUT: Text='{Text}', Length={Length}",
                    translatedText, translatedText.Length);
                _logger.LogInformation("🔍 DEBUG TRANSLATE OUTPUT: Hex bytes=[{HexBytes}]",
                    string.Join(" ", System.Text.Encoding.UTF8.GetBytes(translatedText).Select(b => $"0x{b:X2}")));
                _logger.LogInformation("🔍 DEBUG TRANSLATE OUTPUT: First char='{FirstChar}'(U+{FirstCharCode}), Last char='{LastChar}'(U+{LastCharCode})",
                    translatedText[0], (int)translatedText[0], translatedText[translatedText.Length-1], (int)translatedText[translatedText.Length-1]);

                // COMPARISON DEBUG: Input vs Output
                _logger.LogInformation("🔍 DEBUG COMPARISON: INPUT='{Input}'({InputLength}) → OUTPUT='{Output}'({OutputLength})",
                    clipboardText, clipboardText.Length, translatedText, translatedText.Length);

                AppendDebugLog($"✅ TRANSLATE: Success - '{clipboardText.Substring(0, Math.Min(30, clipboardText.Length))}{(clipboardText.Length > 30 ? "..." : "")}' → '{translatedText.Substring(0, Math.Min(30, translatedText.Length))}{(translatedText.Length > 30 ? "..." : "")}'");

                // Step 3: Replace clipboard content and paste
                AppendDebugLog("🔄 REPLACEMENT: Setting translation to clipboard and pasting...");

                try
                {
                    // Set translated text to clipboard
                    System.Windows.Clipboard.SetText(translatedText);
                    _logger.LogInformation("🔍 REPLACEMENT: Translation set to clipboard successfully");
                    AppendDebugLog("📋 CLIPBOARD: Translation ready for paste");

                    // Small delay to ensure clipboard is set
                    await Task.Delay(100);

                    // Send Ctrl+V to paste the translation
                    AppendDebugLog("⌨️ PASTE: Sending Ctrl+V to paste translation...");

                    await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                    {
                        SendKeys.SendWait("^v");
                    });

                    // Wait for paste to complete
                    await Task.Delay(200);

                    // Auto-select the pasted translation for continuous translation
                    AppendDebugLog("🔍 AUTO-SELECT: Selecting pasted translation for continuous workflow...");

                    try
                    {
                        // Strategy 1: Use Shift+Left Arrow to select the exact length of translated text
                        int translatedLength = translatedText.Length;
                        _logger.LogInformation("🔍 AUTO-SELECT: Selecting {Length} characters of pasted translation", translatedLength);

                        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                        {
                            // Move cursor to end of pasted text, then select backwards
                            for (int i = 0; i < translatedLength; i++)
                            {
                                SendKeys.SendWait("+{LEFT}"); // Shift+Left Arrow to select backwards
                            }
                        });

                        // Small delay to ensure selection completes
                        await Task.Delay(150);

                        _logger.LogInformation("🔍 AUTO-SELECT: Translation auto-selected ({Length} chars) for continuous workflow", translatedLength);
                        AppendDebugLog($"✅ AUTO-SELECT: {translatedLength} chars selected - ready for next translation!");
                    }
                    catch (Exception selectEx)
                    {
                        _logger.LogWarning(selectEx, "Could not auto-select pasted translation");
                        AppendDebugLog("⚠️ AUTO-SELECT: Could not select translation, but paste was successful");

                        // Fallback: Try simple Ctrl+A as backup
                        try
                        {
                            AppendDebugLog("🔄 AUTO-SELECT: Trying fallback Ctrl+A selection...");
                            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                            {
                                SendKeys.SendWait("^a");
                            });
                            await Task.Delay(100);
                            AppendDebugLog("✅ AUTO-SELECT: Fallback selection completed");
                        }
                        catch (Exception fallbackEx)
                        {
                            _logger.LogWarning(fallbackEx, "Fallback auto-select also failed");
                            AppendDebugLog("⚠️ AUTO-SELECT: Both selection methods failed - manual selection needed");
                        }
                    }

                    _logger.LogInformation("🔍 REPLACEMENT: Successfully pasted and selected translation");
                    AppendDebugLog("✅ REPLACEMENT: Translation pasted and selected successfully!");
                    AppendDebugLog("🎯 REPLACE: Universal clipboard-based replacement with auto-select completed!");

                    // Log final summary
                    _logger.LogInformation("🎯 REPLACE WORKFLOW: Complete success - Method=Clipboard-Universal, TextLength={Length}",
                        clipboardText.Length);
                }
                catch (Exception pasteEx)
                {
                    _logger.LogError(pasteEx, "Error during clipboard replacement and paste");
                    AppendDebugLog($"❌ REPLACEMENT FAILED: {pasteEx.Message}");
                    AppendDebugLog("💡 TIP: Ensure the target application accepts paste operations (Ctrl+V)");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in clipboard-based replace shortcut handler");
                AppendDebugLog($"❌ REPLACE ERROR: {ex.Message}");
                AppendDebugLog("💡 TIP: Try copying text first (Ctrl+C), then press Ctrl+Shift+R to translate and replace");
            }
        }


        #endregion

        #endregion
    }
}
