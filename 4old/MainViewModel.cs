using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace AutoTrans;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly TranslationService _translationService;
    private readonly SettingsService _settingsService;
    private readonly SmartPureHotkeyService _hotkeyService;
    private readonly ClipboardService _clipboardService;
    private readonly TranslationPopupWindow _popupWindow;
    private readonly ILogger<MainViewModel> _logger;
    
    private string _sourceLanguage = "en";
    private string _targetLanguage = "vi";
    private string _primaryLanguage = "vi";    // Ngôn ngữ 1 (mặc định Tiếng Việt)
    private string _secondaryLanguage = "en";  // Ngôn ngữ 2 (mặc định Tiếng Anh)
    private string _translateShortcut = "Ctrl+Shift+T";
    private string _replaceShortcut = "Ctrl+Shift+R";
    private int _autoCloseSeconds = 10;
    private bool _rememberPosition = false;
    private LanguageItem? _selectedLanguage1;
    private LanguageItem? _selectedLanguage2;
    
    public MainViewModel(
        TranslationService translationService,
        SettingsService settingsService,
        SmartPureHotkeyService hotkeyService,
        ClipboardService clipboardService,
        TranslationPopupWindow popupWindow,
        ILogger<MainViewModel> logger)
    {
        _translationService = translationService;
        _settingsService = settingsService;
        _hotkeyService = hotkeyService;
        _clipboardService = clipboardService;
        _popupWindow = popupWindow;
        _logger = logger;
        
        SaveSettingsCommand = new AsyncRelayCommand(SaveSettingsAsync);
        ResetSettingsCommand = new RelayCommand(ResetSettings);
        TestPopupCommand = new RelayCommand(TestPopup);
        TestSmartRoutingCommand = new AsyncRelayCommand(TestSmartRoutingAsync);

        // Initialize supported languages
        SupportedLanguages = new ObservableCollection<LanguageItem>();
        InitializeSupportedLanguages();

        LoadSettings();

        // Subscribe to hotkey events
        _hotkeyService.HotkeyPressed += OnHotkeyPressed;
    }

    public async Task InitializeHotkeysAsync()
    {
        try
        {
            _logger.LogInformation("🧠 SMART PURE: Initializing SmartPureHotkeyService...");

            var initResult = await _hotkeyService.InitializeAsync();
            if (!initResult)
            {
                _logger.LogError("❌ SMART PURE: Failed to initialize SmartPureHotkeyService");
                return;
            }

            RegisterHotkeys();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SMART PURE: Failed to initialize hotkeys");
        }
    }

    public void UpdateHotkeys()
    {
        try
        {
            _logger.LogInformation("🔄 HOTKEY UPDATE: Starting hotkey update process");
            _logger.LogInformation("🔄 HOTKEY UPDATE: Current shortcuts - Translate: '{Translate}', Replace: '{Replace}'",
                TranslateShortcut, ReplaceShortcut);

            // Unregister old hotkeys
            _hotkeyService.UnregisterHotkey("Translate");
            _hotkeyService.UnregisterHotkey("Replace");
            _logger.LogInformation("🔄 HOTKEY UPDATE: Old hotkeys unregistered");

            // Register new hotkeys
            RegisterHotkeys();

            _logger.LogInformation("✅ HOTKEY UPDATE: Hotkeys updated successfully with new shortcuts");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ HOTKEY UPDATE: Failed to update hotkeys");
        }
    }

    private void RegisterHotkeys()
    {
        try
        {
            _logger.LogInformation("🔧 HOTKEY REGISTER: Starting hotkey registration");

            // Register translation hotkey
            var translateSuccess = _hotkeyService.RegisterHotkey("Translate", TranslateShortcut);
            _logger.LogInformation("🔧 HOTKEY REGISTER: Translate hotkey '{Shortcut}' → {Result}",
                TranslateShortcut, translateSuccess ? "SUCCESS" : "FAILED");

            // Register replace hotkey
            var replaceSuccess = _hotkeyService.RegisterHotkey("Replace", ReplaceShortcut);
            _logger.LogInformation("🔧 HOTKEY REGISTER: Replace hotkey '{Shortcut}' → {Result}",
                ReplaceShortcut, replaceSuccess ? "SUCCESS" : "FAILED");

            if (translateSuccess && replaceSuccess)
            {
                _logger.LogInformation("✅ HOTKEY REGISTER: All hotkeys registered successfully");
            }
            else
            {
                _logger.LogWarning("⚠️ HOTKEY REGISTER: Some hotkeys failed to register");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ HOTKEY REGISTER: Failed to register hotkeys");
        }
    }

    private async void OnHotkeyPressed(object? sender, HotkeyPressedEventArgs e)
    {
        try
        {
            _logger.LogDebug("Hotkey pressed: {Name}", e.Name);

            switch (e.Name)
            {
                case "Translate":
                    await HandleTranslateHotkeyAsync();
                    break;
                case "Replace":
                    await HandleReplaceHotkeyAsync();
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling hotkey: {Name}", e.Name);
        }
    }

    private async Task HandleTranslateHotkeyAsync()
    {
        try
        {
            _logger.LogInformation("🔥 Hotkey pressed: Starting smart translation workflow");

            // Get text from clipboard
            var clipboardText = await _clipboardService.GetTextAsync();

            if (string.IsNullOrWhiteSpace(clipboardText))
            {
                _logger.LogWarning("No text in clipboard");
                return;
            }

            _logger.LogInformation("📋 Got clipboard text: {Text}",
                clipboardText.Substring(0, Math.Min(50, clipboardText.Length)));

            // ✨ SMART TRANSLATION với auto-detection và intelligent routing
            var smartResult = await _translationService.TranslateSmartAsync(
                clipboardText,
                PrimaryLanguage,    // Ngôn ngữ 1 (vi)
                SecondaryLanguage   // Ngôn ngữ 2 (en)
            );

            if (smartResult.IsSuccess && !string.IsNullOrEmpty(smartResult.TranslatedText))
            {
                _logger.LogInformation("✅ Smart translation success: {Routing}", smartResult.SmartRouting);

                // Show popup với smart translation result
                _popupWindow.ShowWithTranslation(
                    sourceText: smartResult.OriginalText,
                    translatedText: smartResult.TranslatedText,
                    sourceLanguage: smartResult.DetectedLanguage,
                    targetLanguage: smartResult.TargetLanguage,
                    translationEngine: $"Google Translate ({smartResult.SmartRouting})"
                );
            }
            else
            {
                _logger.LogError("❌ Smart translation failed: {Error}", smartResult.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Smart translation workflow failed");
        }
    }

    private async Task HandleReplaceHotkeyAsync()
    {
        try
        {
            // Get text from clipboard
            var clipboardText = await _clipboardService.GetTextAsync();

            if (string.IsNullOrWhiteSpace(clipboardText))
            {
                _logger.LogWarning("No text in clipboard");
                return;
            }

            // Translate text
            var result = await _translationService.TranslateAsync(clipboardText, SourceLanguage, TargetLanguage);

            if (!string.IsNullOrEmpty(result))
            {
                // Replace clipboard with translation
                await _clipboardService.SetTextAsync(result);
                _logger.LogInformation("Text replaced in clipboard");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Replace failed");
        }
    }
    
    public string SourceLanguage
    {
        get => _sourceLanguage;
        set => SetProperty(ref _sourceLanguage, value);
    }

    public string TargetLanguage
    {
        get => _targetLanguage;
        set => SetProperty(ref _targetLanguage, value);
    }

    public string PrimaryLanguage
    {
        get => _primaryLanguage;
        set => SetProperty(ref _primaryLanguage, value);
    }

    public string SecondaryLanguage
    {
        get => _secondaryLanguage;
        set => SetProperty(ref _secondaryLanguage, value);
    }

    public string TranslateShortcut
    {
        get => _translateShortcut;
        set => SetProperty(ref _translateShortcut, value);
    }

    public string ReplaceShortcut
    {
        get => _replaceShortcut;
        set => SetProperty(ref _replaceShortcut, value);
    }

    public int AutoCloseSeconds
    {
        get => _autoCloseSeconds;
        set => SetProperty(ref _autoCloseSeconds, value);
    }

    public bool RememberPosition
    {
        get => _rememberPosition;
        set => SetProperty(ref _rememberPosition, value);
    }

    public ObservableCollection<LanguageItem> SupportedLanguages { get; }

    public LanguageItem? SelectedLanguage1
    {
        get => _selectedLanguage1;
        set
        {
            if (SetProperty(ref _selectedLanguage1, value))
            {
                // Sync với cả legacy và new settings
                SourceLanguage = value?.Code ?? "en";
                PrimaryLanguage = value?.Code ?? "vi";  // Language1 = Primary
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
                // Sync với cả legacy và new settings
                TargetLanguage = value?.Code ?? "vi";
                SecondaryLanguage = value?.Code ?? "en";  // Language2 = Secondary
            }
        }
    }
    
    public ICommand SaveSettingsCommand { get; }
    public ICommand ResetSettingsCommand { get; }
    public ICommand TestPopupCommand { get; }
    public ICommand TestSmartRoutingCommand { get; }
    
    private async Task SaveSettingsAsync()
    {
        try
        {
            // Save legacy settings
            _settingsService.Current.SourceLanguage = SourceLanguage;
            _settingsService.Current.TargetLanguage = TargetLanguage;

            // Save new smart translation settings
            _settingsService.Current.PrimaryLanguage = PrimaryLanguage;
            _settingsService.Current.SecondaryLanguage = SecondaryLanguage;

            _settingsService.Current.TranslateShortcut = TranslateShortcut;
            _settingsService.Current.ReplaceShortcut = ReplaceShortcut;
            _settingsService.Current.AutoCloseSeconds = AutoCloseSeconds;
            _settingsService.Current.RememberPosition = RememberPosition;

            await _settingsService.SaveAsync();

            // Update hotkeys với phím tắt mới (FIX: đây là vấn đề chính!)
            UpdateHotkeys();

            _logger.LogInformation("Settings saved successfully with updated hotkeys");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings");
        }
    }

    private void ResetSettings()
    {
        SourceLanguage = "en";
        TargetLanguage = "vi";
        TranslateShortcut = "Ctrl+Shift+T";
        ReplaceShortcut = "Ctrl+Shift+R";
        AutoCloseSeconds = 10;
        RememberPosition = false;

        // Update hotkeys với phím tắt reset
        UpdateHotkeys();

        _logger.LogInformation("Settings reset to default with updated hotkeys");
    }

    private void TestPopup()
    {
        try
        {
            _logger.LogInformation("🧪 TEST: Testing popup window");

            // Test with sample translation data
            _popupWindow.ShowWithTranslation(
                sourceText: "Hello, this is a test translation!",
                translatedText: "Xin chào, đây là bản dịch thử nghiệm!",
                sourceLanguage: "en",
                targetLanguage: "vi",
                translationEngine: "Google"
            );

            _logger.LogInformation("🧪 TEST: Popup shown successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🧪 TEST: Failed to show popup");
        }
    }

    /// <summary>
    /// Test smart routing logic: VI→EN, EN→VI, Other→VI
    /// </summary>
    private async Task TestSmartRoutingAsync()
    {
        try
        {
            _logger.LogInformation("🧪 SMART ROUTING TEST: Starting comprehensive routing tests");

            // Test case 1: VI→EN (Tiếng Việt → Tiếng Anh)
            _logger.LogInformation("🧪 TEST CASE 1: VI→EN");
            var viToEnResult = await _translationService.TranslateSmartAsync(
                "Xin chào bạn",
                PrimaryLanguage,    // vi
                SecondaryLanguage   // en
            );

            if (viToEnResult.IsSuccess)
            {
                _logger.LogInformation("✅ VI→EN SUCCESS: '{Source}' → '{Target}' | Route: {Route}",
                    viToEnResult.OriginalText, viToEnResult.TranslatedText, viToEnResult.SmartRouting);

                // Validate routing logic
                if (viToEnResult.DetectedLanguage == "vi" && viToEnResult.TargetLanguage == "en")
                {
                    _logger.LogInformation("✅ VI→EN ROUTING CORRECT: Detected=vi, Target=en");
                }
                else
                {
                    _logger.LogWarning("⚠️ VI→EN ROUTING ISSUE: Expected vi→en, Got {Detected}→{Target}",
                        viToEnResult.DetectedLanguage, viToEnResult.TargetLanguage);
                }
            }
            else
            {
                _logger.LogError("❌ VI→EN FAILED: {Error}", viToEnResult.ErrorMessage);
            }

            // Test case 2: EN→VI (Tiếng Anh → Tiếng Việt)
            _logger.LogInformation("🧪 TEST CASE 2: EN→VI");
            var enToViResult = await _translationService.TranslateSmartAsync(
                "Hello friend",
                PrimaryLanguage,    // vi
                SecondaryLanguage   // en
            );

            if (enToViResult.IsSuccess)
            {
                _logger.LogInformation("✅ EN→VI SUCCESS: '{Source}' → '{Target}' | Route: {Route}",
                    enToViResult.OriginalText, enToViResult.TranslatedText, enToViResult.SmartRouting);

                // Validate routing logic
                if (enToViResult.DetectedLanguage == "en" && enToViResult.TargetLanguage == "vi")
                {
                    _logger.LogInformation("✅ EN→VI ROUTING CORRECT: Detected=en, Target=vi");
                }
                else
                {
                    _logger.LogWarning("⚠️ EN→VI ROUTING ISSUE: Expected en→vi, Got {Detected}→{Target}",
                        enToViResult.DetectedLanguage, enToViResult.TargetLanguage);
                }
            }
            else
            {
                _logger.LogError("❌ EN→VI FAILED: {Error}", enToViResult.ErrorMessage);
            }

            // Test case 3: Other→VI (Ngôn ngữ khác → Tiếng Việt)
            _logger.LogInformation("🧪 TEST CASE 3: Other→VI (Japanese)");
            var otherToViResult = await _translationService.TranslateSmartAsync(
                "こんにちは",
                PrimaryLanguage,    // vi
                SecondaryLanguage   // en
            );

            if (otherToViResult.IsSuccess)
            {
                _logger.LogInformation("✅ OTHER→VI SUCCESS: '{Source}' → '{Target}' | Route: {Route}",
                    otherToViResult.OriginalText, otherToViResult.TranslatedText, otherToViResult.SmartRouting);

                // Validate routing logic (Other language should route to Primary=vi)
                if (otherToViResult.TargetLanguage == "vi")
                {
                    _logger.LogInformation("✅ OTHER→VI ROUTING CORRECT: Detected={Detected}, Target=vi (Primary)",
                        otherToViResult.DetectedLanguage);
                }
                else
                {
                    _logger.LogWarning("⚠️ OTHER→VI ROUTING ISSUE: Expected target=vi, Got target={Target}",
                        otherToViResult.TargetLanguage);
                }
            }
            else
            {
                _logger.LogError("❌ OTHER→VI FAILED: {Error}", otherToViResult.ErrorMessage);
            }

            // Performance summary
            var totalDuration = viToEnResult.Duration.TotalMilliseconds +
                               enToViResult.Duration.TotalMilliseconds +
                               otherToViResult.Duration.TotalMilliseconds;

            _logger.LogInformation("🧪 SMART ROUTING TEST COMPLETE: TotalDuration={Duration}ms Cases=3 " +
                                 "VI→EN={Success1} EN→VI={Success2} Other→VI={Success3}",
                totalDuration, viToEnResult.IsSuccess, enToViResult.IsSuccess, otherToViResult.IsSuccess);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🧪 SMART ROUTING TEST FAILED: Unexpected error during testing");
        }
    }

    private void InitializeSupportedLanguages()
    {
        var languages = new List<LanguageItem>
        {
            new() { Code = "vi", Name = "Tiếng Việt", NativeName = "Tiếng Việt", IsSupported = true },
            new() { Code = "en", Name = "Tiếng Anh", NativeName = "English", IsSupported = true },
            new() { Code = "zh-CN", Name = "Trung(Giản thể)", NativeName = "中文(简体)", IsSupported = true },
            new() { Code = "zh-TW", Name = "Trung(Phồn thể)", NativeName = "中文(繁體)", IsSupported = true },
            new() { Code = "ja", Name = "Nhật", NativeName = "日本語", IsSupported = true },
            new() { Code = "ko", Name = "Hàn Quốc", NativeName = "한국어", IsSupported = true },
            new() { Code = "de", Name = "Đức", NativeName = "Deutsch", IsSupported = true },
            new() { Code = "fr", Name = "Pháp", NativeName = "Français", IsSupported = true },
            new() { Code = "hi", Name = "Hindi", NativeName = "हिन्दी", IsSupported = true },
            new() { Code = "lo", Name = "Lào", NativeName = "ລາວ", IsSupported = true },
            new() { Code = "km", Name = "Campuchia", NativeName = "ខ្មែរ", IsSupported = true },
            new() { Code = "th", Name = "Thái Lan", NativeName = "ไทย", IsSupported = true },
            new() { Code = "ru", Name = "Nga", NativeName = "Русский", IsSupported = true },
            new() { Code = "ar", Name = "Ả Rập", NativeName = "العربية", IsSupported = true },
            new() { Code = "es", Name = "Tây Ban Nha", NativeName = "Español", IsSupported = true },
            new() { Code = "pt", Name = "Bồ Đào Nha", NativeName = "Português", IsSupported = true },
            new() { Code = "it", Name = "Ý", NativeName = "Italiano", IsSupported = true },
            new() { Code = "nl", Name = "Hà Lan", NativeName = "Nederlands", IsSupported = true },
            new() { Code = "sv", Name = "Thụy Điển", NativeName = "Svenska", IsSupported = true },
            new() { Code = "no", Name = "Na Uy", NativeName = "Norsk", IsSupported = true },
            new() { Code = "da", Name = "Đan Mạch", NativeName = "Dansk", IsSupported = true },
            new() { Code = "fi", Name = "Phần Lan", NativeName = "Suomi", IsSupported = true },
            new() { Code = "pl", Name = "Ba Lan", NativeName = "Polski", IsSupported = true },
            new() { Code = "cs", Name = "Séc", NativeName = "Čeština", IsSupported = true },
            new() { Code = "sk", Name = "Slovakia", NativeName = "Slovenčina", IsSupported = true },
            new() { Code = "hu", Name = "Hungary", NativeName = "Magyar", IsSupported = true },
            new() { Code = "ro", Name = "Romania", NativeName = "Română", IsSupported = true },
            new() { Code = "bg", Name = "Bulgaria", NativeName = "Български", IsSupported = true },
            new() { Code = "hr", Name = "Croatia", NativeName = "Hrvatski", IsSupported = true }
        };

        SupportedLanguages.Clear();
        foreach (var language in languages)
        {
            SupportedLanguages.Add(language);
        }
    }

    private async void LoadSettings()
    {
        try
        {
            await _settingsService.LoadAsync();

            // Load legacy settings
            SourceLanguage = _settingsService.Current.SourceLanguage;
            TargetLanguage = _settingsService.Current.TargetLanguage;

            // Load new smart translation settings
            PrimaryLanguage = _settingsService.Current.PrimaryLanguage;
            SecondaryLanguage = _settingsService.Current.SecondaryLanguage;

            TranslateShortcut = FormatShortcutForDisplay(_settingsService.Current.TranslateShortcut);
            ReplaceShortcut = FormatShortcutForDisplay(_settingsService.Current.ReplaceShortcut);
            AutoCloseSeconds = _settingsService.Current.AutoCloseSeconds;
            RememberPosition = _settingsService.Current.RememberPosition;

            // Set selected languages (sử dụng Primary/Secondary cho UI)
            SelectedLanguage1 = SupportedLanguages.FirstOrDefault(l => l.Code == PrimaryLanguage);
            SelectedLanguage2 = SupportedLanguages.FirstOrDefault(l => l.Code == SecondaryLanguage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load settings");
        }
    }

    /// <summary>
    /// Format shortcut đẹp cho hiển thị - chuyển "Ctrl+Ctrl" thành "Double Ctrl"
    /// </summary>
    private string FormatShortcutForDisplay(string shortcut)
    {
        if (string.IsNullOrEmpty(shortcut))
            return shortcut;

        var keys = shortcut.Split('+');

        // Double phím: "Ctrl+Ctrl" -> "Double Ctrl"
        if (keys.Length == 2 && keys[0] == keys[1])
        {
            var keyName = keys[0];
            if (IsModifierKey(keyName))
            {
                var formatted = $"Double {keyName}";
                _logger.LogInformation("🎨 VM FORMAT: '{Original}' -> '{Formatted}'", shortcut, formatted);
                return formatted;
            }
        }

        // Trường hợp bình thường: "Ctrl+A", "F1", etc.
        return shortcut;
    }

    /// <summary>
    /// Kiểm tra có phải modifier key không
    /// </summary>
    private bool IsModifierKey(string keyName)
    {
        return keyName switch
        {
            "Ctrl" or "Shift" or "Alt" or "Win" => true,
            _ => false
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
