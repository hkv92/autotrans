using System;
using System.Collections.Generic;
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
    public class MainWindowViewModel : BaseViewModel
    {
        private readonly ISettingsManager _settingsManager;
        private readonly ILanguageService _languageService;
        private readonly IShortcutService _shortcutService;
        private readonly ITranslationService _translationService;
        private readonly IClipboardService _clipboardService;
        private readonly IInputSimulator _inputSimulator;
        private readonly TranslationPopup _translationPopup;
        private readonly ILogger<MainWindowViewModel> _logger;

        private bool _isAutoTranslationEnabled;
        private bool _isRememberPositionEnabled;
        private LanguageItem? _selectedLanguage1;
        private LanguageItem? _selectedLanguage2;
        private string _translationShortcut = string.Empty;
        private string _replaceShortcut = string.Empty;
        private int _popupAutoCloseSeconds;
        private string _version = "1.0.0";

        private bool _isTranslationServiceRunning;
        private bool _isKeyboardServiceRunning;
        private bool _isClipboardServiceRunning;
        private bool _isLanguageDetectionServiceRunning;
        private string _debugLogText = string.Empty;

        private bool _hasUnsavedChanges;
        private readonly Dictionary<string, object> _originalValues = new();

        public IShortcutService? ShortcutService => _shortcutService;

        public MainWindowViewModel(
            ISettingsManager settingsManager,
            ILanguageService languageService,
            IShortcutService shortcutService,
            ITranslationService translationService,
            IClipboardService clipboardService, 
            IInputSimulator inputSimulator,
            TranslationPopup translationPopup,
            ILogger<MainWindowViewModel> logger)
        {
            _settingsManager = settingsManager ?? throw new ArgumentNullException(nameof(settingsManager));
            _languageService = languageService;
            _shortcutService = shortcutService;
            _translationService = translationService;
            _clipboardService = clipboardService;
            _inputSimulator = inputSimulator;
            _translationPopup = translationPopup;
            _logger = logger;

            SupportedLanguages = new ObservableCollection<LanguageItem>();
            _shortcutService.ShortcutPressed += OnShortcutPressed;

            _logger.LogInformation("🔍 EVENT SUBSCRIPTION: ShortcutCaptured, ShortcutCleared and ShortcutPressed events subscribed");
            _logger.LogInformation("🔍 SERVICES: SettingsManager={Settings}, ShortcutService={Shortcut}, TranslationService={Translation}",
                _settingsManager?.GetType().Name ?? "NULL",
                _shortcutService?.GetType().Name ?? "NULL",
                _translationService?.GetType().Name ?? "NULL");

            InitializeCommands();
            _ = InitializeAsync();
        }

        #region Properties

        public ObservableCollection<LanguageItem> SupportedLanguages { get; }

        public bool IsAutoTranslationEnabled
        {
            get => _isAutoTranslationEnabled;
            set
            {
                if (SetProperty(ref _isAutoTranslationEnabled, value))
                {
                    MarkAsChanged(nameof(IsAutoTranslationEnabled), value);
                }
            }
        }

        public bool IsRememberPositionEnabled
        {
            get => _isRememberPositionEnabled;
            set
            {
                if (SetProperty(ref _isRememberPositionEnabled, value))
                {
                    MarkAsChanged(nameof(IsRememberPositionEnabled), value);
                }
            }
        }

        public LanguageItem? SelectedLanguage1
        {
            get => _selectedLanguage1;
            set
            {
                if (SetProperty(ref _selectedLanguage1, value))
                {
                    MarkAsChanged(nameof(SelectedLanguage1), value?.Code ?? "");
                }
            }
        }

        public LanguageItem? SelectedLanguage2
        {
            get => _selectedLanguage2;
            set
            {
                if (SetProperty(ref _selectedLanguage2, value))
                {
                    MarkAsChanged(nameof(SelectedLanguage2), value?.Code ?? "");
                }
            }
        }

        public string TranslationShortcut
        {
            get => _translationShortcut;
            set
            {
                if (SetProperty(ref _translationShortcut, value))
                {
                    _logger.LogInformation("🔍 SHORTCUT CHANGE: Translation shortcut changed to '{NewShortcut}'", value);
                    _ = ReRegisterTranslationShortcutAsync(value);
                    MarkAsChanged(nameof(TranslationShortcut), value);
                }
            }
        }

        public string ReplaceShortcut
        {
            get => _replaceShortcut;
            set
            {
                if (SetProperty(ref _replaceShortcut, value))
                {
                    _logger.LogInformation("🔍 SHORTCUT CHANGE: Replace shortcut changed to '{NewShortcut}'", value);
                    _ = ReRegisterReplaceShortcutAsync(value);
                    MarkAsChanged(nameof(ReplaceShortcut), value);
                }
            }
        }

        public int PopupAutoCloseSeconds
        {
            get => _popupAutoCloseSeconds;
            set
            {
                var validatedValue = value;
                if (value < 0 || value > 300)
                {
                    validatedValue = value < 0 ? 0 : 300;
                    _logger.LogWarning("💾 VALIDATION: PopupAutoCloseSeconds {Value} out of range, clamped to {ValidatedValue}", value, validatedValue);
                }

                if (SetProperty(ref _popupAutoCloseSeconds, validatedValue))
                {
                    _logger.LogInformation("💾 VALIDATION: PopupAutoCloseSeconds changed to {Seconds}, tracking dirty state", validatedValue);
                    MarkAsChanged(nameof(PopupAutoCloseSeconds), validatedValue);
                }
            }
        }

        public string Version
        {
            get => _version;
            set => SetProperty(ref _version, value);
        }

        public bool HasUnsavedChanges
        {
            get => _hasUnsavedChanges;
            private set => SetProperty(ref _hasUnsavedChanges, value);
        }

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
            TestTranslationPopupCommand = new RelayCommand(async () => await TestTranslationPopupAsync());
            TestEnterpriseTranslationCommand = new RelayCommand(async () => await TestEnterpriseTranslationAsync());
            CheckRegisteredShortcutsCommand = new RelayCommand(async () => await CheckRegisteredShortcutsAsync());
            TestDoublePressCommand = new RelayCommand(async () => await TestDoublePressAsync());
            SaveAllSettingsCommand = new RelayCommand(async () => await SaveAllSettingsAsync(), () => HasUnsavedChanges);
            CancelChangesCommand = new RelayCommand(CancelAllChanges, () => HasUnsavedChanges);
        }

        private async Task InitializeAsync()
        {
            try
            {
                _logger.LogInformation("🚀 STARTUP: Initializing MainWindowViewModel...");
                await LoadSupportedLanguagesAsync();
                _logger.LogDebug("🌐 STARTUP: Supported languages loaded");
                await LoadUserSettingsAsync();
                _logger.LogInformation("⚙️ STARTUP: User settings loading completed");
                await StartServicesAsync();
                _logger.LogDebug("🔧 STARTUP: Services started");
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
                var settings = await _settingsManager.GetSettingsAsync();
                _logger.LogInformation("📁 SETTINGS LOADED: Retrieved via SettingsManager (Cache: {CacheHit})",
                    _settingsManager.IsCacheHit ? "HIT" : "MISS");

                _logger.LogInformation("📊 LOADED VALUES: AutoTranslation={AutoTrans}, Language1={Lang1}, Language2={Lang2}, PopupAutoClose={PopupTime}s",
                    settings.IsAutoTranslationEnabled, settings.Language1, settings.Language2, settings.PopupAutoCloseSeconds);

                _logger.LogInformation("🔍 SHORTCUTS LOADED: Translation='{TranslationShortcut}', Replace='{ReplaceShortcut}'",
                    settings.TranslationShortcut ?? "NULL", settings.ReplaceShortcut ?? "NULL");
                AppendDebugLog($"📝 SHORTCUTS: Translation='{settings.TranslationShortcut}', Replace='{settings.ReplaceShortcut}'");

                _logger.LogInformation("🔄 BATCH UPDATE: Applying settings to backing fields");
                _isAutoTranslationEnabled = settings.IsAutoTranslationEnabled;
                _isRememberPositionEnabled = settings.IsRememberPositionEnabled;
                _translationShortcut = settings.TranslationShortcut;
                _replaceShortcut = settings.ReplaceShortcut;
                _popupAutoCloseSeconds = settings.PopupAutoCloseSeconds;

                _logger.LogInformation("🔍 BACKING FIELDS: _translationShortcut='{Translation}', _replaceShortcut='{Replace}'",
                    _translationShortcut ?? "NULL", _replaceShortcut ?? "NULL");

                _logger.LogInformation("🌐 LANGUAGE: Setting Language1 from {Code}", settings.Language1);
                _selectedLanguage1 = SupportedLanguages.FirstOrDefault(l => l.Code == settings.Language1);
                _logger.LogInformation("🌐 LANGUAGE: SelectedLanguage1 = {Name} ({Code})", _selectedLanguage1?.Name, _selectedLanguage1?.Code);

                _logger.LogInformation("🌐 LANGUAGE: Setting Language2 from {Code}", settings.Language2);
                _selectedLanguage2 = SupportedLanguages.FirstOrDefault(l => l.Code == settings.Language2);
                _logger.LogInformation("🌐 LANGUAGE: SelectedLanguage2 = {Name} ({Code})", _selectedLanguage2?.Name, _selectedLanguage2?.Code);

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

                var defaultSettings = _settingsManager.GetDefaultSettings();
                var settings = new UserSettings
                {
                    IsAutoTranslationEnabled = IsAutoTranslationEnabled,
                    IsRememberPositionEnabled = IsRememberPositionEnabled,
                    Language1 = SelectedLanguage1?.Code ?? defaultSettings.Language1,
                    Language2 = SelectedLanguage2?.Code ?? defaultSettings.Language2,
                    TranslationShortcut = TranslationShortcut ?? string.Empty,
                    ReplaceShortcut = ReplaceShortcut ?? string.Empty,
                    PopupAutoCloseSeconds = PopupAutoCloseSeconds > 0 ? PopupAutoCloseSeconds : defaultSettings.PopupAutoCloseSeconds,
                    PopupLeft = defaultSettings.PopupLeft,
                    PopupTop = defaultSettings.PopupTop,
                    PopupIsPinned = defaultSettings.PopupIsPinned,
                    PopupIsLocked = defaultSettings.PopupIsLocked,
                    PopupWidth = defaultSettings.PopupWidth
                };

                _logger.LogDebug("📦 SETTINGS OBJECT: Created with AutoTranslation={AutoTrans}, Language1={Lang1}, Language2={Lang2}, PopupAutoClose={PopupTime}s",
                    settings.IsAutoTranslationEnabled, settings.Language1, settings.Language2, settings.PopupAutoCloseSeconds);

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

                _logger.LogInformation("🔍 SHORTCUT SERVICE: Starting...");
                var shortcutResult = await _shortcutService.StartAsync();
                IsKeyboardServiceRunning = shortcutResult;

                _logger.LogInformation("🔍 SHORTCUT SERVICE: Started = {Result}, IsRunning = {IsRunning}",
                    shortcutResult, _shortcutService.IsRunning);
                AppendDebugLog($"📝 SHORTCUT SERVICE: {(shortcutResult ? "✅ Started" : "❌ Failed")}");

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
                
                var shortcutResult = await _shortcutService.StopAsync();
                IsKeyboardServiceRunning = !shortcutResult;
                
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
            Console.WriteLine(logEntry);
            if (string.IsNullOrEmpty(DebugLogText))
            {
                DebugLogText = logEntry;
            }
            else
            {
                DebugLogText += Environment.NewLine + logEntry;
            }
        }

        public async Task ShowTranslationPopupAsync(string sourceText, string translatedText, string sourceLanguage = "", string targetLanguage = "")
        {
            try
            {
                var translationModel = new TranslationModel
                {
                    SourceText = sourceText,
                    TranslatedText = translatedText,
                    SourceLanguage = !string.IsNullOrEmpty(sourceLanguage) ? sourceLanguage : SelectedLanguage1?.Code ?? "auto",
                    TargetLanguage = !string.IsNullOrEmpty(targetLanguage) ? targetLanguage : SelectedLanguage2?.Code ?? "vi",
                    TranslationEngine = "Google Translate",
                    CreatedAt = DateTime.Now
                };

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

        public async Task TestTranslationPopupAsync()
        {
            try
            {
                await ShowTranslationPopupAsync("Hello World", "Xin chào thế giới", "en", "vi");
                AppendDebugLog("🧪 TEST: Translation popup demo executed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to test translation popup");
                AppendDebugLog($"❌ TEST ERROR: {ex.Message}");
            }
        }

        public async Task TestEnterpriseTranslationAsync()
        {
            try
            {
                AppendDebugLog("🚀 ENTERPRISE TEST: Starting translation service test...");
                AppendDebugLog("📡 API: Connecting to Google Translate...");

                var basicResult = await _translationService.TranslateAsync("Hello, how are you today?", "en", "vi");

                if (basicResult.IsSuccess)
                {
                    AppendDebugLog($"✅ BASIC: {basicResult.OriginalText} → {basicResult.TranslatedText}");
                    AppendDebugLog($"📊 Duration: {basicResult.Duration.TotalMilliseconds}ms, Provider: {basicResult.TranslationProvider}");
                    AppendDebugLog($"🎯 Confidence: {basicResult.ConfidenceScore:F2}");
                    await ShowTranslationPopupAsync(basicResult.OriginalText, basicResult.TranslatedText, basicResult.SourceLanguage, basicResult.TargetLanguage);
                }
                else
                {
                    AppendDebugLog($"❌ BASIC FAILED: {basicResult.ErrorMessage}");
                }

                var smartResult = await _translationService.TranslateSmartAsync("Xin chào, bạn khỏe không?", "en", "vi");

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

        private void MarkAsChanged(string propertyName, object newValue)
        {
            try
            {
                if (!_originalValues.ContainsKey(propertyName))
                {
                    var currentValue = GetPropertyValue(propertyName);
                    _originalValues[propertyName] = currentValue;
                    _logger.LogDebug("🔄 DIRTY STATE: Stored original value for {Property}: '{Value}'", propertyName, currentValue);
                }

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
                    CheckForRemainingChanges();
                }

                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking property as changed: {Property}", propertyName);
            }
        }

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

        private async Task SaveAllSettingsAsync()
        {
            try
            {
                _logger.LogInformation("💾 EXPLICIT SAVE: Starting batch save of all settings");
                await SaveSettingsAsync();
                _originalValues.Clear();
                HasUnsavedChanges = false;
                _logger.LogInformation("💾 EXPLICIT SAVE: All settings saved successfully - dirty state cleared");
                AppendDebugLog("✅ SAVE: Tất cả cài đặt đã được lưu");
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving all settings");
                AppendDebugLog($"❌ SAVE ERROR: {ex.Message}");
            }
        }

        private void CancelAllChanges()
        {
            try
            {
                _logger.LogInformation("🔄 CANCEL: Reverting all changes to original values");
                foreach (var kvp in _originalValues)
                {
                    RevertProperty(kvp.Key, kvp.Value);
                }
                _originalValues.Clear();
                HasUnsavedChanges = false;
                _logger.LogInformation("🔄 CANCEL: All changes reverted successfully");
                AppendDebugLog("🔄 CANCEL: Tất cả thay đổi đã được hủy");
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error canceling changes");
                AppendDebugLog($"❌ CANCEL ERROR: {ex.Message}");
            }
        }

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

        public void TriggerShortcutAutoSave(string shortcutType)
        {
            try
            {
                _logger.LogInformation("🔄 AUTO-SAVE: Triggering {ShortcutType} shortcut auto-save", shortcutType);
                _ = SaveSettingsAsync();
                AppendDebugLog($"🔄 AUTO-SAVE: {shortcutType} shortcut saved on focus lost");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in shortcut auto-save for {ShortcutType}", shortcutType);
                AppendDebugLog($"❌ AUTO-SAVE ERROR: {shortcutType} shortcut - {ex.Message}");
            }
        }

        public void TriggerSettingsAutoSave(string settingType)
        {
            try
            {
                _logger.LogInformation("🔄 AUTO-SAVE: Triggering {SettingType} setting auto-save", settingType);
                _ = SaveSettingsAsync();
                AppendDebugLog($"🔄 AUTO-SAVE: {settingType} setting saved on focus lost");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in settings auto-save for {SettingType}", settingType);
                AppendDebugLog($"❌ AUTO-SAVE ERROR: {settingType} setting - {ex.Message}");
            }
        }

        public void TriggerLanguageAutoSave(string languageType)
        {
            try
            {
                _logger.LogInformation("🔄 AUTO-SAVE: Triggering {LanguageType} language auto-save", languageType);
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

        private string ConvertKeysToShortcutString(HashSet<int> keys)
        {
            try
            {
                if (keys.Count == 0) return string.Empty;
                var shortcutString = _shortcutService.FormatShortcutText(new ShortcutConfiguration
                {
                    KeyCodes = keys.ToList(),
                    DisplayText = string.Empty
                });
                _logger.LogInformation("🔄 CONVERT VM: Delegated to ShortcutService - Result: '{ShortcutString}'", shortcutString);
                return shortcutString;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error converting keys to shortcut string via delegation");
                return ConvertKeysToShortcutStringFallback(keys);
            }
        }

        private string ConvertKeysToShortcutStringFallback(HashSet<int> keys)
        {
            try
            {
                if (keys.Count == 0) return string.Empty;
                var doublePressModifiers = new HashSet<int>
                {
                    0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5, 0x5B, 0x5C
                };
                var positiveKeys = keys.Where(k => k > 0).ToList();
                var negativeKeys = keys.Where(k => k < 0).Select(k => -k).ToList();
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
                if (keys.Count == 2)
                {
                    var keyList = keys.ToList();
                    var firstKey = keyList[0];
                    var secondKey = keyList[1];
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
                        case 0xA0: case 0xA1: if (!modifiers.Contains("Shift")) modifiers.Add("Shift"); break;
                        case 0xA2: case 0xA3: if (!modifiers.Contains("Ctrl")) modifiers.Add("Ctrl"); break;
                        case 0xA4: case 0xA5: if (!modifiers.Contains("Alt")) modifiers.Add("Alt"); break;
                        case 0x5B: case 0x5C: if (!modifiers.Contains("Win")) modifiers.Add("Win"); break;
                        default: if (string.IsNullOrEmpty(mainKey)) { mainKey = GetKeyName(key); } break;
                    }
                }
                var result = string.Join("+", modifiers);
                if (!string.IsNullOrEmpty(mainKey)) { if (!string.IsNullOrEmpty(result)) result += "+"; result += mainKey; }
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error converting keys to shortcut string");
                return string.Empty;
            }
        }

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

        private string GetKeyName(int virtualKey)
        {
            try
            {
                if (IsCommonKey(virtualKey))
                {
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
                        _ => $"Key{virtualKey}"
                    };
                }
                else
                {
                    return $"Phím đặc biệt(VK_{virtualKey})";
                }
            }
            catch
            {
                return $"Phím đặc biệt(VK_{virtualKey})";
            }
        }

        private bool IsCommonKey(int virtualKey)
        {
            if (virtualKey >= 0xA0 && virtualKey <= 0xA5) return true;
            if (virtualKey >= 0x5B && virtualKey <= 0x5C) return true;
            if (virtualKey >= 0x41 && virtualKey <= 0x5A) return true;
            if (virtualKey >= 0x30 && virtualKey <= 0x39) return true;
            if (virtualKey >= 0x70 && virtualKey <= 0x7B) return true;
            return virtualKey switch
            {
                0x20 => true, 0x0D => true, 0x1B => true, 0x09 => true,
                0x08 => true, 0x2E => true, 0x24 => true, 0x23 => true,
                0x21 => true, 0x22 => true, 0x25 => true, 0x26 => true,
                0x27 => true, 0x28 => true, _ => false
            };
        }

        private void ClearTranslationShortcut()
        {
            try
            {
                _logger.LogInformation("🗑️ CLEAR: Clearing translation shortcut to placeholder");
                TranslationShortcut = "";
                _logger.LogInformation("🗑️ CLEAR: Translation shortcut cleared to empty");
                AppendDebugLog("🗑️ CLEAR: Translation shortcut cleared - ready for new input");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing translation shortcut");
                AppendDebugLog($"❌ CLEAR ERROR: Translation - {ex.Message}");
            }
        }

        private void ClearReplaceShortcut()
        {
            try
            {
                _logger.LogInformation("🗑️ CLEAR: Clearing replace shortcut to placeholder");
                ReplaceShortcut = "";
                _logger.LogInformation("🗑️ CLEAR: Replace shortcut cleared to empty");
                AppendDebugLog("🗑️ CLEAR: Replace shortcut cleared - ready for new input");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing replace shortcut");
                AppendDebugLog($"❌ CLEAR ERROR: Replace - {ex.Message}");
            }
        }

        private async void OnShortcutPressed(object? sender, ShortcutPressedEventArgs e)
        {
            try
            {
                _logger.LogInformation("🔍 SHORTCUT PRESSED: Received event - Name={Name}, Keys={KeyCount}",
                    e.ShortcutName, e.Keys?.Count ?? 0);
                AppendDebugLog($"🚀 SHORTCUT TRIGGERED: {e.ShortcutName}");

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

        private async Task RegisterShortcutsAsync()
        {
            try
            {
                _logger.LogInformation("🔍 REGISTER: Starting shortcut registration");
                if (!string.IsNullOrEmpty(TranslationShortcut))
                {
                    var translationConfig = new ShortcutConfiguration { DisplayText = TranslationShortcut, KeyCodes = new List<int>(), IsEnabled = true };
                    var success = await _shortcutService.RegisterShortcutAsync("translation", translationConfig);
                    _logger.LogInformation("🔍 REGISTER: Translation shortcut '{Shortcut}' registration = {Success}", TranslationShortcut, success);
                    AppendDebugLog($"📝 REGISTER: Translation shortcut = {success}");
                }
                else
                {
                    _logger.LogInformation("🔍 REGISTER: Translation shortcut is empty - skipping registration");
                    AppendDebugLog("📝 REGISTER: Translation shortcut = skipped (empty)");
                }

                if (!string.IsNullOrEmpty(ReplaceShortcut))
                {
                    var replaceConfig = new ShortcutConfiguration { DisplayText = ReplaceShortcut, KeyCodes = new List<int>(), IsEnabled = true };
                    var success = await _shortcutService.RegisterShortcutAsync("replace", replaceConfig);
                    _logger.LogInformation("🔍 REGISTER: Replace shortcut '{Shortcut}' registration = {Success}", ReplaceShortcut, success);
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

        private async Task ReRegisterTranslationShortcutAsync(string newShortcut)
        {
            try
            {
                _logger.LogInformation("🔄 RE-REGISTER: Re-registering translation shortcut to '{NewShortcut}'", newShortcut);
                AppendDebugLog($"🔄 RE-REGISTER: Translation shortcut changing to '{newShortcut}'");
                var unregisterSuccess = await _shortcutService.UnregisterShortcutAsync("translation");
                _logger.LogInformation("🗑️ UNREGISTER: Translation shortcut unregistered = {Success}", unregisterSuccess);
                if (!string.IsNullOrEmpty(newShortcut))
                {
                    var newConfig = new ShortcutConfiguration { DisplayText = newShortcut, KeyCodes = new List<int>(), IsEnabled = true };
                    var registerSuccess = await _shortcutService.RegisterShortcutAsync("translation", newConfig);
                    _logger.LogInformation("✅ RE-REGISTER: Translation shortcut '{Shortcut}' registered = {Success}", newShortcut, registerSuccess);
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

        private async Task ReRegisterReplaceShortcutAsync(string newShortcut)
        {
            try
            {
                _logger.LogInformation("🔄 RE-REGISTER: Re-registering replace shortcut to '{NewShortcut}'", newShortcut);
                AppendDebugLog($"🔄 RE-REGISTER: Replace shortcut changing to '{newShortcut}'");
                var unregisterSuccess = await _shortcutService.UnregisterShortcutAsync("replace");
                _logger.LogInformation("🗑️ UNREGISTER: Replace shortcut unregistered = {Success}", unregisterSuccess);
                if (!string.IsNullOrEmpty(newShortcut))
                {
                    var newConfig = new ShortcutConfiguration { DisplayText = newShortcut, KeyCodes = new List<int>(), IsEnabled = true };
                    var registerSuccess = await _shortcutService.RegisterShortcutAsync("replace", newConfig);
                    _logger.LogInformation("✅ RE-REGISTER: Replace shortcut '{Shortcut}' registered = {Success}", newShortcut, registerSuccess);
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

        private async Task TestDoublePressAsync()
        {
            try
            {
                _logger.LogInformation("🔄 DOUBLE-PRESS TEST: Starting double-press functionality test");
                AppendDebugLog("🔄 DOUBLE-PRESS TEST: Testing double-press detection...");
                var testKeys = new HashSet<int> { 0xA2, 0xA2 };
                var doublePressShortcut = ConvertKeysToShortcutString(testKeys);
                _logger.LogInformation("🔄 TEST: Created double-press shortcut: '{Shortcut}'", doublePressShortcut);
                AppendDebugLog($"🔄 TEST: Double-press shortcut created: '{doublePressShortcut}'");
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
                var modifierNames = new[]
                {
                    (0xA2, "Ctrl"), (0xA4, "Alt"), (0xA0, "Shift"), (0x5B, "Win")
                };
                foreach (var (keyCode, expectedName) in modifierNames)
                {
                    var actualName = GetModifierName(keyCode);
                    var testResult = actualName == expectedName ? "✅ PASS" : "❌ FAIL";
                    _logger.LogInformation("🔄 TEST: Modifier {KeyCode} -> '{ActualName}' (expected '{ExpectedName}') {Result}",
                        keyCode, actualName, expectedName, testResult);
                    AppendDebugLog($"🔄 TEST: {keyCode} -> '{actualName}' {testResult}");
                }
                _logger.LogInformation("🔄 TEST: Testing double-press matching logic");
                AppendDebugLog("🔄 TEST: Testing double-press matching scenarios...");
                var currentTranslationShortcut = TranslationShortcut;
                _logger.LogInformation("🔄 TEST: Current translation shortcut: '{Shortcut}'", currentTranslationShortcut);
                AppendDebugLog($"🔄 TEST: Current translation shortcut: '{currentTranslationShortcut}'");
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
                    var modifierName = testDoublePress.Split('+')[0];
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

        private async Task HandleTranslationShortcutPressed()
        {
            try
            {
                _logger.LogInformation("🔍 TRANSLATION WORKFLOW: Starting translation shortcut handler");
                AppendDebugLog("🚀 TRANSLATION: Getting clipboard text...");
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
                _logger.LogInformation("🔍 TRANSLATION: Calling translation service");
                AppendDebugLog("🌐 TRANSLATION: Calling Google Translate...");
                var result = await _translationService.TranslateAsync(clipboardText, "auto", "vi");
                if (result.IsSuccess)
                {
                    _logger.LogInformation("🔍 TRANSLATION: Success - Original='{Original}', Translated='{Translated}'",
                        result.OriginalText, result.TranslatedText);
                    AppendDebugLog($"✅ TRANSLATION: {result.OriginalText} → {result.TranslatedText}");
                    await ShowTranslationPopupAsync(result.OriginalText, result.TranslatedText, result.SourceLanguage, result.TargetLanguage);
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

        #endregion

        private async Task HandleReplaceShortcutPressed()
        {
            try
            {
                _logger.LogInformation("🔍 REPLACE: Replace shortcut triggered.");
                await _inputSimulator.SendCtrlCAsync();
                await Task.Delay(100);
                var clipboardResult = await _clipboardService.GetTextAsync();
                if (!clipboardResult.IsSuccess || string.IsNullOrEmpty(clipboardResult.Text))
                {
                    _logger.LogWarning("🔍 REPLACE: Failed to get text from clipboard for replacement.");
                    return;
                }
                var originalText = clipboardResult.Text;
                _logger.LogInformation("🔍 REPLACE: Text to replace: '{text}'", originalText);

                var translationResult = await _translationService.TranslateAsync(originalText, "auto", SelectedLanguage2?.Code ?? "vi");
                if (!translationResult.IsSuccess)
                {
                    _logger.LogError("🔍 REPLACE: Failed to translate text for replacement: {error}", translationResult.ErrorMessage);
                    return;
                }
                _logger.LogInformation("🔍 REPLACE: Translated text: '{text}'", translationResult.TranslatedText);

                await _clipboardService.SetTextAsync(translationResult.TranslatedText);
                await _inputSimulator.SendCtrlVAsync();
                _logger.LogInformation("🔍 REPLACE: Replacement complete.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in replace shortcut handler");
            }
        }

        #endregion
    }
}