using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using AutoTrans.Infrastructure.Services;
using AutoTrans.Presentation.Commands;
using AutoTrans.Presentation.Views;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Presentation.ViewModels
{
    /// <summary>
    /// ViewModel chính cho MainWindow - tương thích với 3old structure
    /// </summary>
    public class MainWindowViewModel : BaseViewModel
    {
        private readonly IUserSettingsService _userSettingsService;
        private readonly ILanguageService _languageService;
        private readonly IShortcutService _shortcutService;
        private readonly ITranslationService _translationService;
        private readonly TranslationPopup _translationPopup;
        private readonly ILogger<MainWindowViewModel> _logger;

        // Settings Properties
        private bool _isAutoTranslationEnabled;
        private bool _isRememberPositionEnabled;
        private LanguageItem? _selectedLanguage1;
        private LanguageItem? _selectedLanguage2;
        private string _translationShortcut = "Ctrl+Shift+T";
        private string _replaceShortcut = "Ctrl+Shift+R";
        private int _popupAutoCloseSeconds = 10;
        private string _version = "1.0.0";

        // Service Status Properties (Enterprise)
        private bool _isTranslationServiceRunning;
        private bool _isKeyboardServiceRunning;
        private bool _isClipboardServiceRunning;
        private bool _isLanguageDetectionServiceRunning;
        private string _debugLogText = string.Empty;

        // UI State Properties
        private bool _isCapturingTranslationShortcut;
        private bool _isCapturingReplaceShortcut;
        private bool _isFnKeyLearning;

        // Fn Key Learning State (3old patterns)
        private bool _fnKeyLearned;
        private int? _learnedFnKey;
        private string _learnFnKeyButtonText = "Học phím Fn";
        private System.Windows.Media.Brush _learnFnKeyButtonForeground = System.Windows.Media.Brushes.Black;

        // Shortcut capture collections (3old pattern)
        private readonly HashSet<int> _translationCaptureKeys = new();
        private readonly HashSet<int> _replaceCaptureKeys = new();

        // Original shortcut values for restore on cancel
        private string _originalTranslationShortcut = string.Empty;
        private string _originalReplaceShortcut = string.Empty;

        public MainWindowViewModel(
            IUserSettingsService userSettingsService,
            ILanguageService languageService,
            IShortcutService shortcutService,
            ITranslationService translationService,
            TranslationPopup translationPopup,
            ILogger<MainWindowViewModel> logger)
        {
            _userSettingsService = userSettingsService;
            _languageService = languageService;
            _shortcutService = shortcutService;
            _translationService = translationService;
            _translationPopup = translationPopup;
            _logger = logger;

            // Initialize collections
            SupportedLanguages = new ObservableCollection<LanguageItem>();

            // Wire up shortcut service events (3old pattern)
            _shortcutService.ShortcutCaptured += OnShortcutCaptured;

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
                    _ = SaveSettingsAsync();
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
                    _ = SaveSettingsAsync();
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
                    _ = SaveSettingsAsync();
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
                    _ = SaveSettingsAsync();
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
                    _ = SaveSettingsAsync();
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
                    _ = SaveSettingsAsync();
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
                    _logger.LogInformation("💾 IMMEDIATE SAVE: PopupAutoCloseSeconds changed to {Seconds}, calling SaveSettingsAsync", validatedValue);
                    _ = SaveSettingsAsync();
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

        public bool IsFnKeyLearning
        {
            get => _isFnKeyLearning;
            set
            {
                SetProperty(ref _isFnKeyLearning, value);
                // Refresh command state (3old pattern)
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            }
        }

        /// <summary>
        /// Fn key learned state (3old pattern)
        /// </summary>
        public bool FnKeyLearned
        {
            get => _fnKeyLearned;
            set => SetProperty(ref _fnKeyLearned, value);
        }

        /// <summary>
        /// Learned Fn key code (3old pattern)
        /// </summary>
        public int? LearnedFnKey
        {
            get => _learnedFnKey;
            set => SetProperty(ref _learnedFnKey, value);
        }

        /// <summary>
        /// Learn Fn key button text (3old pattern)
        /// </summary>
        public string LearnFnKeyButtonText
        {
            get => _learnFnKeyButtonText;
            set => SetProperty(ref _learnFnKeyButtonText, value);
        }

        /// <summary>
        /// Learn Fn key button foreground (3old pattern)
        /// </summary>
        public System.Windows.Media.Brush LearnFnKeyButtonForeground
        {
            get => _learnFnKeyButtonForeground;
            set => SetProperty(ref _learnFnKeyButtonForeground, value);
        }

        /// <summary>
        /// Is capturing translation shortcut (3old pattern)
        /// </summary>
        public bool IsCapturingTranslationShortcut
        {
            get => _isCapturingTranslationShortcut;
            set => SetProperty(ref _isCapturingTranslationShortcut, value);
        }

        /// <summary>
        /// Is capturing replace shortcut (3old pattern)
        /// </summary>
        public bool IsCapturingReplaceShortcut
        {
            get => _isCapturingReplaceShortcut;
            set => SetProperty(ref _isCapturingReplaceShortcut, value);
        }

        #endregion

        #region Commands

        public ICommand LearnFnKeyCommand { get; private set; } = null!;
        public ICommand StartServicesCommand { get; private set; } = null!;
        public ICommand StopServicesCommand { get; private set; } = null!;
        public ICommand SaveSettingsCommand { get; private set; } = null!;
        public ICommand ResetSettingsCommand { get; private set; } = null!;
        public ICommand CaptureTranslationShortcutCommand { get; private set; } = null!;
        public ICommand CaptureReplaceShortcutCommand { get; private set; } = null!;
        public ICommand TestTranslationPopupCommand { get; private set; } = null!;
        public ICommand TestEnterpriseTranslationCommand { get; private set; } = null!;

        #endregion

        #region Private Methods

        private void InitializeCommands()
        {
            LearnFnKeyCommand = new RelayCommand(async () => await LearnFnKeyAsync(), () => !IsFnKeyLearning);
            StartServicesCommand = new RelayCommand(async () => await StartServicesAsync());
            StopServicesCommand = new RelayCommand(async () => await StopServicesAsync());
            SaveSettingsCommand = new RelayCommand(async () => await SaveSettingsAsync());
            ResetSettingsCommand = new RelayCommand(async () => await ResetSettingsAsync());
            CaptureTranslationShortcutCommand = new RelayCommand(async () => await CaptureTranslationShortcutAsync());
            CaptureReplaceShortcutCommand = new RelayCommand(async () => await CaptureReplaceShortcutAsync());
            TestTranslationPopupCommand = new RelayCommand(async () => await TestTranslationPopupAsync());
            TestEnterpriseTranslationCommand = new RelayCommand(async () => await TestEnterpriseTranslationAsync());
        }

        private async Task InitializeAsync()
        {
            try
            {
                _logger.LogInformation("Initializing MainWindowViewModel...");

                // Load supported languages
                await LoadSupportedLanguagesAsync();

                // Load user settings
                await LoadUserSettingsAsync();

                // Auto-start services (required for Fn key learning)
                await StartServicesAsync();
                _logger.LogInformation("MainWindowViewModel initialized successfully");
            }
            catch (Exception ex)
            {
                AppendDebugLog($"❌ STARTUP ERROR: {ex.Message}");
                _logger.LogError(ex, "Failed to initialize MainWindowViewModel");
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
                var settings = await _userSettingsService.LoadSettingsAsync();
                
                // Apply settings to properties
                IsAutoTranslationEnabled = settings.IsAutoTranslationEnabled;
                IsRememberPositionEnabled = settings.IsRememberPositionEnabled;
                TranslationShortcut = settings.TranslationShortcut;
                ReplaceShortcut = settings.ReplaceShortcut;

                // Load Fn key settings (3old pattern)
                FnKeyLearned = settings.IsFnKeyLearned;
                LearnedFnKey = settings.LearnedFnKey;

                if (FnKeyLearned && LearnedFnKey.HasValue)
                {
                    LearnFnKeyButtonText = "Học phím Fn thành công";
                    AppendDebugLog($"📋 SETTINGS: Loaded Fn key: {LearnedFnKey.Value} (0x{LearnedFnKey.Value:X2})");
                }
                else
                {
                    LearnFnKeyButtonText = "Học phím Fn";
                }
                PopupAutoCloseSeconds = settings.PopupAutoCloseSeconds;
                Version = settings.Version;

                // Set selected languages
                SelectedLanguage1 = SupportedLanguages.FirstOrDefault(l => l.Code == settings.Language1);
                SelectedLanguage2 = SupportedLanguages.FirstOrDefault(l => l.Code == settings.Language2);

                _logger.LogDebug("User settings loaded successfully");
                AppendDebugLog("✅ SETTINGS: User settings loaded");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load user settings");
                AppendDebugLog($"❌ SETTINGS ERROR: {ex.Message}");
            }
        }

        private async Task SaveSettingsAsync()
        {
            try
            {
                _logger.LogInformation("💾 UNIFIED SAVE START: PopupAutoCloseSeconds={Seconds}, FnKeyLearned={FnLearned}",
                    PopupAutoCloseSeconds, FnKeyLearned);

                var settings = new UserSettings
                {
                    IsAutoTranslationEnabled = IsAutoTranslationEnabled,
                    IsRememberPositionEnabled = IsRememberPositionEnabled,
                    Language1 = SelectedLanguage1?.Code ?? "vi",
                    Language2 = SelectedLanguage2?.Code ?? "en",
                    TranslationShortcut = TranslationShortcut,
                    ReplaceShortcut = ReplaceShortcut,
                    PopupAutoCloseSeconds = PopupAutoCloseSeconds,
                    // Ensure Fn key settings are always included
                    LearnedFnKey = LearnedFnKey,
                    IsFnKeyLearned = FnKeyLearned,
                    Version = Version
                };

                _logger.LogInformation("💾 UNIFIED SAVE CALL: All settings including PopupAutoCloseSeconds={Seconds}", settings.PopupAutoCloseSeconds);
                await _userSettingsService.SaveSettingsAsync(settings);
                _logger.LogInformation("💾 UNIFIED SAVE SUCCESS: All settings saved with immediate strategy");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💾 UNIFIED SAVE ERROR: Failed to save user settings");
                AppendDebugLog($"❌ UNIFIED SAVE ERROR: {ex.Message}");
            }
        }

        private async Task LearnFnKeyAsync()
        {
            try
            {
                // Reset functionality (3old pattern) - if already learned, reset first
                if (FnKeyLearned)
                {
                    FnKeyLearned = false;
                    LearnedFnKey = null;

                    // Save reset to settings immediately (3old enterprise persistence)
                    await SaveFnKeySettingsAsync(false, 0);

                    LearnFnKeyButtonText = "Học phím Fn";
                    LearnFnKeyButtonForeground = System.Windows.Media.Brushes.Black;

                    AppendDebugLog("🔄 FN KEY: Reset previous learning, ready for new learning");
                    return;
                }

                // Start learning (3old pattern)
                IsFnKeyLearning = true;
                LearnFnKeyButtonText = "Hãy nhấn phím Fn...";
                LearnFnKeyButtonForeground = System.Windows.Media.Brushes.Gray;

                AppendDebugLog("🔍 FN KEY: Starting Fn key learning...");
                _logger.LogInformation("🔒 Entering Fn learning mode - blocking all shortcuts");

                var fnKeyResult = await _shortcutService.LearnFnKeyAsync();

                if (fnKeyResult.IsSuccess)
                {
                    // Success (3old pattern)
                    FnKeyLearned = true;
                    LearnedFnKey = fnKeyResult.LearnedKeyCode;
                    LearnFnKeyButtonText = "Học phím Fn thành công";
                    LearnFnKeyButtonForeground = System.Windows.Media.Brushes.Black;

                    // Save to settings immediately (3old enterprise persistence)
                    await SaveFnKeySettingsAsync(true, fnKeyResult.LearnedKeyCode);

                    AppendDebugLog($"✅ FN KEY: Learned Fn key code: {fnKeyResult.LearnedKeyCode} ({fnKeyResult.KeyName})");
                    AppendDebugLog($"📊 FN KEY: Learning duration: {fnKeyResult.LearningDuration.TotalMilliseconds}ms");
                    _logger.LogInformation("✅ Fn key learned and saved: KeyCode={KeyCode}", fnKeyResult.LearnedKeyCode);
                }
                else
                {
                    // Failure (3old pattern)
                    LearnFnKeyButtonText = "Học phím Fn";
                    LearnFnKeyButtonForeground = System.Windows.Media.Brushes.Black;

                    AppendDebugLog($"❌ FN KEY: Failed to detect Fn key - {fnKeyResult.ErrorMessage}");
                    _logger.LogWarning("Fn key learning failed: {Error}", fnKeyResult.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to learn Fn key");
                AppendDebugLog($"❌ FN KEY ERROR: {ex.Message}");

                // Reset UI on error (3old pattern)
                LearnFnKeyButtonText = "Học phím Fn";
                LearnFnKeyButtonForeground = System.Windows.Media.Brushes.Black;
            }
            finally
            {
                IsFnKeyLearning = false;
                _logger.LogInformation("🔓 Exiting Fn learning mode - shortcuts enabled");
            }
        }

        /// <summary>
        /// Save Fn key settings (3old enterprise persistence)
        /// </summary>
        private async Task SaveFnKeySettingsAsync(bool learned, int keyCode)
        {
            try
            {
                _logger.LogInformation("🔍 FN SAVE START: Learned={Learned}, KeyCode={KeyCode}", learned, keyCode);

                // Load current settings and log BEFORE values
                var currentSettings = await _userSettingsService.LoadSettingsAsync();
                _logger.LogInformation("📋 BEFORE FN SAVE - PopupAutoCloseSeconds={PopupAutoCloseSeconds}, Language1={Language1}, Language2={Language2}, TranslationShortcut={TranslationShortcut}, ReplaceShortcut={ReplaceShortcut}",
                    currentSettings.PopupAutoCloseSeconds, currentSettings.Language1, currentSettings.Language2, currentSettings.TranslationShortcut, currentSettings.ReplaceShortcut);
                _logger.LogInformation("📋 BEFORE FN SAVE - IsFnKeyLearned={IsFnKeyLearned}, LearnedFnKey={LearnedFnKey}",
                    currentSettings.IsFnKeyLearned, currentSettings.LearnedFnKey);

                // Update ONLY Fn-related fields
                currentSettings.IsFnKeyLearned = learned;
                currentSettings.LearnedFnKey = learned ? keyCode : null;

                // Log AFTER values to verify preservation
                _logger.LogInformation("📋 AFTER FN UPDATE - PopupAutoCloseSeconds={PopupAutoCloseSeconds}, Language1={Language1}, Language2={Language2}, TranslationShortcut={TranslationShortcut}, ReplaceShortcut={ReplaceShortcut}",
                    currentSettings.PopupAutoCloseSeconds, currentSettings.Language1, currentSettings.Language2, currentSettings.TranslationShortcut, currentSettings.ReplaceShortcut);
                _logger.LogInformation("📋 AFTER FN UPDATE - IsFnKeyLearned={IsFnKeyLearned}, LearnedFnKey={LearnedFnKey}",
                    currentSettings.IsFnKeyLearned, currentSettings.LearnedFnKey);

                // Save immediately
                await _userSettingsService.SaveSettingsAsync(currentSettings);

                _logger.LogInformation("✅ Fn key settings saved: Learned={Learned}, KeyCode={KeyCode}", learned, keyCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error saving Fn key settings");
            }
        }

        private async Task StartServicesAsync()
        {
            try
            {
                // Start shortcut service
                var shortcutResult = await _shortcutService.StartAsync();
                IsKeyboardServiceRunning = shortcutResult;

                // Update other service statuses (mock for now)
                IsTranslationServiceRunning = true;
                IsClipboardServiceRunning = true;
                IsLanguageDetectionServiceRunning = true;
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
                await _userSettingsService.ResetToDefaultAsync();
                await LoadUserSettingsAsync();
                AppendDebugLog("✅ RESET: Settings reset to default");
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

        #region Shortcut Capture Methods (3old pattern)

        /// <summary>
        /// Start translation shortcut capture (3old pattern)
        /// </summary>
        private async Task CaptureTranslationShortcutAsync()
        {
            try
            {
                _logger.LogInformation("🎯 CAPTURE START: Translation shortcut capture requested - Current state: IsCapturing={IsCapturing}, CurrentValue='{CurrentValue}'",
                    IsCapturingTranslationShortcut, TranslationShortcut);

                if (IsCapturingTranslationShortcut)
                {
                    // Stop capture if already capturing
                    _logger.LogInformation("🔄 CAPTURE: Already capturing - stopping current capture first");
                    StopTranslationShortcutCapture();
                    return;
                }

                // Explicit state reset để ensure clean start
                IsCapturingTranslationShortcut = false;
                _translationCaptureKeys.Clear();

                _logger.LogInformation("🔧 CAPTURE: State reset completed - starting fresh capture");

                // Start capture mode (3old pattern)
                IsCapturingTranslationShortcut = true;

                // Store original value for restore on cancel
                _originalTranslationShortcut = TranslationShortcut;
                _logger.LogInformation("🔄 CAPTURE: Stored original value: '{OriginalValue}'", _originalTranslationShortcut);

                // Pause shortcut processing during capture (3old pattern)
                await _shortcutService.PauseShortcutProcessingAsync("Translation shortcut capture");

                // Update UI to show capture mode (3old pattern)
                TranslationShortcut = "Nhấn phím tắt...";
                _logger.LogInformation("🎯 CAPTURE: Placeholder set - UI updated to capture mode");

                AppendDebugLog("🔒 CAPTURE: Started translation shortcut capture - press key combination");
                _logger.LogInformation("🔒 Started translation shortcut capture - blocking normal shortcuts");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting translation shortcut capture");
                AppendDebugLog($"❌ CAPTURE ERROR: {ex.Message}");
                IsCapturingTranslationShortcut = false;
            }
        }

        /// <summary>
        /// Start replace shortcut capture (3old pattern)
        /// </summary>
        private async Task CaptureReplaceShortcutAsync()
        {
            try
            {
                _logger.LogInformation("🎯 CAPTURE START: Replace shortcut capture requested - Current state: IsCapturing={IsCapturing}, CurrentValue='{CurrentValue}'",
                    IsCapturingReplaceShortcut, ReplaceShortcut);

                if (IsCapturingReplaceShortcut)
                {
                    // Stop capture if already capturing
                    _logger.LogInformation("🔄 CAPTURE: Already capturing - stopping current capture first");
                    StopReplaceShortcutCapture();
                    return;
                }

                // Explicit state reset để ensure clean start
                IsCapturingReplaceShortcut = false;
                _replaceCaptureKeys.Clear();

                _logger.LogInformation("🔧 CAPTURE: State reset completed - starting fresh capture");

                // Start capture mode (3old pattern)
                IsCapturingReplaceShortcut = true;

                // Store original value for restore on cancel
                _originalReplaceShortcut = ReplaceShortcut;
                _logger.LogInformation("🔄 CAPTURE: Stored original value: '{OriginalValue}'", _originalReplaceShortcut);

                // Pause shortcut processing during capture (3old pattern)
                await _shortcutService.PauseShortcutProcessingAsync("Replace shortcut capture");

                // Update UI to show capture mode (3old pattern)
                ReplaceShortcut = "Nhấn phím tắt...";
                _logger.LogInformation("🎯 CAPTURE: Placeholder set - UI updated to capture mode");

                AppendDebugLog("🔒 CAPTURE: Started replace shortcut capture - press key combination");
                _logger.LogInformation("🔒 Started replace shortcut capture - blocking normal shortcuts");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting replace shortcut capture");
                AppendDebugLog($"❌ CAPTURE ERROR: {ex.Message}");
                IsCapturingReplaceShortcut = false;
            }
        }

        /// <summary>
        /// Stop translation shortcut capture (3old pattern)
        /// </summary>
        private void StopTranslationShortcutCapture()
        {
            try
            {
                IsCapturingTranslationShortcut = false;
                _translationCaptureKeys.Clear();

                // Restore original value if current value is placeholder (user cancelled)
                if (TranslationShortcut == "Nhấn phím tắt...")
                {
                    TranslationShortcut = _originalTranslationShortcut;
                    AppendDebugLog("🔄 CAPTURE: Restored original translation shortcut (cancelled)");
                    _logger.LogInformation("🔄 Restored original translation shortcut: {Shortcut}", _originalTranslationShortcut);
                }

                // Resume shortcut processing (3old pattern)
                _ = _shortcutService.ResumeShortcutProcessingAsync("Translation shortcut capture stopped");

                AppendDebugLog("🔓 CAPTURE: Stopped translation shortcut capture");
                _logger.LogInformation("🔓 Stopped translation shortcut capture - shortcuts enabled");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping translation shortcut capture");
                AppendDebugLog($"❌ CAPTURE STOP ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Stop replace shortcut capture (3old pattern)
        /// </summary>
        private void StopReplaceShortcutCapture()
        {
            try
            {
                IsCapturingReplaceShortcut = false;
                _replaceCaptureKeys.Clear();

                // Restore original value if current value is placeholder (user cancelled)
                if (ReplaceShortcut == "Nhấn phím tắt...")
                {
                    ReplaceShortcut = _originalReplaceShortcut;
                    AppendDebugLog("🔄 CAPTURE: Restored original replace shortcut (cancelled)");
                    _logger.LogInformation("🔄 Restored original replace shortcut: {Shortcut}", _originalReplaceShortcut);
                }

                // Resume shortcut processing (3old pattern)
                _ = _shortcutService.ResumeShortcutProcessingAsync("Replace shortcut capture stopped");

                AppendDebugLog("🔓 CAPTURE: Stopped replace shortcut capture");
                _logger.LogInformation("🔓 Stopped replace shortcut capture - shortcuts enabled");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping replace shortcut capture");
                AppendDebugLog($"❌ CAPTURE STOP ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Handle key capture for translation shortcut (3old pattern)
        /// </summary>
        public void HandleTranslationShortcutCapture(HashSet<int> pressedKeys)
        {
            try
            {
                if (!IsCapturingTranslationShortcut) return;

                // FN ISOLATION LOGIC (3old exact pattern - lines 786-801)
                if (FnKeyLearned && LearnedFnKey.HasValue && pressedKeys.Contains(LearnedFnKey.Value))
                {
                    _logger.LogInformation("✅ FN KEY DETECTED in translation shortcut capture: VK={VK}", LearnedFnKey.Value);

                    // ISOLATION: Clear all keys, keep only Fn (3old exact behavior)
                    _translationCaptureKeys.Clear();
                    _translationCaptureKeys.Add(LearnedFnKey.Value);

                    // Set display immediately với Fn only (3old pattern)
                    TranslationShortcut = "Fn";

                    // Auto-save and stop capture
                    _ = SaveSettingsAsync();
                    StopTranslationShortcutCapture();

                    AppendDebugLog("✅ CAPTURE: Translation shortcut captured: Fn (isolated)");
                    _logger.LogInformation("✅ Translation shortcut captured: Fn (isolated - ignoring phantom keys)");
                    return; // Early return - prevent further processing (3old exact pattern)
                }

                // Update capture keys (3old pattern)
                _translationCaptureKeys.Clear();
                foreach (var key in pressedKeys)
                {
                    _translationCaptureKeys.Add(key);
                }

                // Convert to shortcut string (3old pattern)
                var shortcutString = ConvertKeysToShortcutString(_translationCaptureKeys);

                if (!string.IsNullOrEmpty(shortcutString))
                {
                    // Special Fn key display handling (3old pattern - line 796)
                    if (shortcutString.Contains("Fn"))
                    {
                        // Apply Fn isolation logic (3old behavior)
                        AppendDebugLog($"🎯 FN DISPLAY: Detected Fn in shortcut: {shortcutString}");
                        _logger.LogInformation("🎯 Applying Fn display isolation for: {Shortcut}", shortcutString);

                        // Set property for binding (maintain current architecture)
                        TranslationShortcut = shortcutString;

                        // Trigger special Fn display handling
                        TriggerFnDisplayHandling("Translation", shortcutString);
                    }
                    else
                    {
                        // Normal shortcut handling
                        TranslationShortcut = shortcutString;
                    }

                    // Auto-save settings (3old pattern)
                    _ = SaveSettingsAsync();

                    // Stop capture (3old pattern)
                    StopTranslationShortcutCapture();

                    AppendDebugLog($"✅ CAPTURE: Translation shortcut captured: {shortcutString}");
                    _logger.LogInformation("✅ Translation shortcut captured and saved: {Shortcut}", shortcutString);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling translation shortcut capture");
                AppendDebugLog($"❌ CAPTURE HANDLE ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Handle key capture for replace shortcut (3old pattern)
        /// </summary>
        public void HandleReplaceShortcutCapture(HashSet<int> pressedKeys)
        {
            try
            {
                if (!IsCapturingReplaceShortcut) return;

                // FN ISOLATION LOGIC (3old exact pattern - lines 786-801)
                if (FnKeyLearned && LearnedFnKey.HasValue && pressedKeys.Contains(LearnedFnKey.Value))
                {
                    _logger.LogInformation("✅ FN KEY DETECTED in replace shortcut capture: VK={VK}", LearnedFnKey.Value);

                    // ISOLATION: Clear all keys, keep only Fn (3old exact behavior)
                    _replaceCaptureKeys.Clear();
                    _replaceCaptureKeys.Add(LearnedFnKey.Value);

                    // Set display immediately với Fn only (3old pattern)
                    ReplaceShortcut = "Fn";

                    // Auto-save and stop capture
                    _ = SaveSettingsAsync();
                    StopReplaceShortcutCapture();

                    AppendDebugLog("✅ CAPTURE: Replace shortcut captured: Fn (isolated)");
                    _logger.LogInformation("✅ Replace shortcut captured: Fn (isolated - ignoring phantom keys)");
                    return; // Early return - prevent further processing (3old exact pattern)
                }

                // Update capture keys (3old pattern)
                _replaceCaptureKeys.Clear();
                foreach (var key in pressedKeys)
                {
                    _replaceCaptureKeys.Add(key);
                }

                // Convert to shortcut string (3old pattern)
                var shortcutString = ConvertKeysToShortcutString(_replaceCaptureKeys);

                if (!string.IsNullOrEmpty(shortcutString))
                {
                    // Special Fn key display handling (3old pattern - line 796)
                    if (shortcutString.Contains("Fn"))
                    {
                        // Apply Fn isolation logic (3old behavior)
                        AppendDebugLog($"🎯 FN DISPLAY: Detected Fn in shortcut: {shortcutString}");
                        _logger.LogInformation("🎯 Applying Fn display isolation for: {Shortcut}", shortcutString);

                        // Set property for binding (maintain current architecture)
                        ReplaceShortcut = shortcutString;

                        // Trigger special Fn display handling
                        TriggerFnDisplayHandling("Replace", shortcutString);
                    }
                    else
                    {
                        // Normal shortcut handling
                        ReplaceShortcut = shortcutString;
                    }

                    // Auto-save settings (3old pattern)
                    _ = SaveSettingsAsync();

                    // Stop capture (3old pattern)
                    StopReplaceShortcutCapture();

                    AppendDebugLog($"✅ CAPTURE: Replace shortcut captured: {shortcutString}");
                    _logger.LogInformation("✅ Replace shortcut captured and saved: {Shortcut}", shortcutString);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling replace shortcut capture");
                AppendDebugLog($"❌ CAPTURE HANDLE ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Convert key codes to shortcut string (3old pattern)
        /// </summary>
        private string ConvertKeysToShortcutString(HashSet<int> keys)
        {
            try
            {
                if (keys.Count == 0) return string.Empty;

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
                        case 255: // Fn key (3old pattern)
                            mainKey = "Fn";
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
        /// Get key name from virtual key code (3old pattern)
        /// </summary>
        private string GetKeyName(int virtualKey)
        {
            try
            {
                // Common keys mapping (3old pattern)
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
                    255 => "Fn", // Special Fn key (3old pattern)
                    _ => $"Key{virtualKey}"
                };
            }
            catch
            {
                return $"Key{virtualKey}";
            }
        }

        /// <summary>
        /// Handle shortcut captured event from ShortcutService (3old pattern)
        /// </summary>
        private void OnShortcutCaptured(object? sender, ShortcutCapturedEventArgs e)
        {
            try
            {
                // Determine which capture mode is active and handle accordingly
                if (IsCapturingTranslationShortcut)
                {
                    HandleTranslationShortcutCapture(e.CapturedKeys);
                }
                else if (IsCapturingReplaceShortcut)
                {
                    HandleReplaceShortcutCapture(e.CapturedKeys);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling shortcut captured event");
                AppendDebugLog($"❌ SHORTCUT CAPTURE ERROR: {ex.Message}");
            }
        }

        /// <summary>
        /// Trigger special Fn display handling (3old pattern)
        /// </summary>
        private void TriggerFnDisplayHandling(string shortcutType, string shortcutString)
        {
            try
            {
                // Fire event to MainWindow for direct textbox manipulation (3old pattern)
                FnDisplayRequested?.Invoke(this, new FnDisplayEventArgs
                {
                    ShortcutType = shortcutType,
                    ShortcutString = shortcutString
                });

                AppendDebugLog($"🎯 FN DISPLAY: Triggered Fn display handling for {shortcutType}: {shortcutString}");
                _logger.LogInformation("🎯 Triggered Fn display handling for {ShortcutType}: {Shortcut}", shortcutType, shortcutString);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error triggering Fn display handling");
                AppendDebugLog($"❌ FN DISPLAY ERROR: {ex.Message}");
            }
        }

        #endregion

        #region Events

        /// <summary>
        /// Event for Fn display handling (3old pattern)
        /// </summary>
        public event EventHandler<FnDisplayEventArgs>? FnDisplayRequested;

        #endregion

        #endregion
    }

    /// <summary>
    /// Event args for Fn display handling (3old pattern)
    /// </summary>
    public class FnDisplayEventArgs : EventArgs
    {
        public string ShortcutType { get; set; } = string.Empty;
        public string ShortcutString { get; set; } = string.Empty;
    }
}
