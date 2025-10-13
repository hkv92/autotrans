using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using AutoTrans.Views;
using AutoTrans.Services;
using AutoTrans.Services.Hotkeys;
using AutoTrans.Services.License;
using AutoTrans.Models;

namespace AutoTrans.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly TranslationService _translationService;
    private readonly SettingsService _settingsService;
    private readonly SmartPureHotkeyService _hotkeyService;
    private readonly ClipboardService _clipboardService;
    private readonly TranslationPopupWindow _popupWindow;
    private readonly ILogger<MainViewModel> _logger;
    private readonly LicenseService _licenseService;
    private readonly TrialManager _trialManager;
    
    // AUTO-SAVE PATTERN: Flag để tránh auto-save khi load settings
    private bool _isInitializing = true;
    
    // HOTKEY INITIALIZATION: Flag để tránh duplicate initialization
    private bool _hotkeysInitialized = false;

    // CLEANED UP: Chỉ giữ Primary/Secondary, xóa Source/Target dư thừa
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
        ILogger<MainViewModel> logger,
        LicenseService licenseService,
        TrialManager trialManager)
    {
        _translationService = translationService;
        _settingsService = settingsService;
        _hotkeyService = hotkeyService;
        _licenseService = licenseService;
        _trialManager = trialManager;
        _clipboardService = clipboardService;
        _popupWindow = popupWindow;
        _logger = logger;
        
        SaveSettingsCommand = new AsyncRelayCommand(SaveSettingsAsync);
        ResetSettingsCommand = new RelayCommand(ResetSettings);

        // Initialize supported languages
        SupportedLanguages = new ObservableCollection<LanguageItem>();
        InitializeSupportedLanguages();

        // FAST STARTUP: Load settings synchronously để UI hiển thị ngay
        LoadSettingsSync();

        // Subscribe to hotkey events
        _hotkeyService.HotkeyPressed += OnHotkeyPressed;
    }

    public async Task InitializeHotkeysAsync()
    {
        try
        {
            // Prevent duplicate initialization
            if (_hotkeysInitialized)
            {
                _logger.LogInformation("⚠️ HOTKEY INIT: Already initialized, skipping duplicate initialization");
                return;
            }

            _logger.LogInformation("🧠 SMART PURE: Initializing SmartPureHotkeyService...");

            var initResult = await _hotkeyService.InitializeAsync();
            if (!initResult)
            {
                _logger.LogError("❌ SMART PURE: Failed to initialize SmartPureHotkeyService");
                return;
            }

            RegisterHotkeys();
            
            _hotkeysInitialized = true;
            _logger.LogInformation("✅ HOTKEY INIT: Hotkeys initialized successfully");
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
            // ✅ CHECK LICENSE TRƯỚC KHI EXECUTE
            if (!CheckLicenseBeforeAction("translate"))
                return;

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

                // Set remember position before showing popup
                _popupWindow.SetRememberPosition(RememberPosition);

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
            // ✅ CHECK LICENSE TRƯỚC KHI EXECUTE
            if (!CheckLicenseBeforeAction("replace"))
                return;

            _logger.LogInformation("🚀 REPLACE: Starting automatic text replacement workflow");

            // BƯỚC 1: TỰ ĐỘNG COPY SELECTED TEXT
            _logger.LogDebug("🔄 REPLACE: Step 1 - Auto copy selected text");
            await _clipboardService.SendCopyCommandAsync();

            // Đợi copy hoàn tất (quan trọng!)
            await Task.Delay(200);

            // BƯỚC 2: LẤY TEXT VỪA COPY
            _logger.LogDebug("🔄 REPLACE: Step 2 - Get copied text from clipboard");
            var clipboardText = await _clipboardService.GetTextAsync();

            if (string.IsNullOrWhiteSpace(clipboardText))
            {
                _logger.LogWarning("⚠️ REPLACE: No selected text found to replace (clipboard empty after copy)");
                return;
            }

            _logger.LogInformation("📝 REPLACE: Got selected text ({Length} chars): '{Preview}'",
                clipboardText.Length,
                clipboardText.Length > 50 ? clipboardText.Substring(0, 50) + "..." : clipboardText);

            // BƯỚC 3: SMART TRANSLATION với auto-detection và intelligent routing
            _logger.LogDebug("🔄 REPLACE: Step 3 - Smart translation with auto-detection");
            var smartResult = await _translationService.TranslateSmartAsync(
                clipboardText,
                PrimaryLanguage,    // Ngôn ngữ 1 (vi)
                SecondaryLanguage   // Ngôn ngữ 2 (en)
            );

            if (smartResult.IsSuccess && !string.IsNullOrEmpty(smartResult.TranslatedText))
            {
                _logger.LogInformation("✅ REPLACE: Smart translation successful - {Route}: '{Result}'",
                    smartResult.SmartRouting,
                    smartResult.TranslatedText.Length > 50 ? smartResult.TranslatedText.Substring(0, 50) + "..." : smartResult.TranslatedText);

                // BƯỚC 4: TỰ ĐỘNG PASTE KẾT QUẢ
                _logger.LogDebug("🔄 REPLACE: Step 4 - Auto paste smart translation");
                await _clipboardService.SetTextAsync(smartResult.TranslatedText);
                await Task.Delay(100); // Đợi clipboard update

                await _clipboardService.SendPasteCommandAsync();

                _logger.LogInformation("🎉 REPLACE: Smart text replacement completed successfully! Route: {Route}", smartResult.SmartRouting);
            }
            else
            {
                _logger.LogWarning("❌ REPLACE: Smart translation failed - {Error}", smartResult.ErrorMessage ?? "Unknown error");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 REPLACE: Automatic text replacement failed");
        }
    }
    
    // CLEANED UP: Removed SourceLanguage and TargetLanguage (duplicates of Primary/Secondary)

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
        set
        {
            // VALIDATION: Chỉ nhận 0-999, silent reject nếu không hợp lệ
            if (value >= 0 && value <= 999)
            {
                SetProperty(ref _autoCloseSeconds, value);
            }
            // Nhập sai → không làm gì, giữ nguyên giá trị cũ
        }
    }

    public bool RememberPosition
    {
        get => _rememberPosition;
        set => SetProperty(ref _rememberPosition, value); // AUTO-SAVE PATTERN: Tự động save qua override
    }

    public ObservableCollection<LanguageItem> SupportedLanguages { get; }

    public LanguageItem? SelectedLanguage1
    {
        get => _selectedLanguage1;
        set
        {
            if (SetProperty(ref _selectedLanguage1, value))
            {
                // CLEANED UP: Chỉ sync với PrimaryLanguage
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
                // CLEANED UP: Chỉ sync với SecondaryLanguage
                SecondaryLanguage = value?.Code ?? "en";  // Language2 = Secondary
            }
        }
    }
    
    public ICommand SaveSettingsCommand { get; }
    public ICommand ResetSettingsCommand { get; }
    
    private async Task SaveSettingsAsync()
    {
        try
        {
            // CLEANED UP: Chỉ save settings cần thiết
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
        // CLEANED UP: Reset Primary/Secondary instead of Source/Target
        PrimaryLanguage = "vi";
        SecondaryLanguage = "en";
        TranslateShortcut = "Ctrl+Shift+T";
        ReplaceShortcut = "Ctrl+Shift+R";
        AutoCloseSeconds = 10;
        RememberPosition = false;

        // Update hotkeys với phím tắt reset
        UpdateHotkeys();

        _logger.LogInformation("Settings reset to default with updated hotkeys");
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

    /// <summary>
    /// FAST STARTUP: Load settings synchronously để UI hiển thị ngay
    /// </summary>
    private void LoadSettingsSync()
    {
        try
        {
            // Load synchronously để tránh UI delay - sử dụng Task.Run để tránh deadlock
            Task.Run(async () => await _settingsService.LoadAsync()).GetAwaiter().GetResult();

            // CLEANED UP: Chỉ load settings cần thiết
            PrimaryLanguage = _settingsService.Current.PrimaryLanguage;
            SecondaryLanguage = _settingsService.Current.SecondaryLanguage;

            // Initialize TranslationService với settings đã load
            _translationService.Initialize();

            // Auto-save để thêm các field mới vào JSON nếu chưa có - với proper error handling
            _ = Task.Run(async () =>
            {
                try
                {
                    await _settingsService.SaveAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ SETTINGS: Failed to auto-save settings after load");
                }
            });

            TranslateShortcut = FormatShortcutForDisplay(_settingsService.Current.TranslateShortcut);
            ReplaceShortcut = FormatShortcutForDisplay(_settingsService.Current.ReplaceShortcut);
            AutoCloseSeconds = _settingsService.Current.AutoCloseSeconds;
            RememberPosition = _settingsService.Current.RememberPosition;

            // Set selected languages (sử dụng Primary/Secondary cho UI)
            SelectedLanguage1 = SupportedLanguages.FirstOrDefault(l => l.Code == PrimaryLanguage);
            SelectedLanguage2 = SupportedLanguages.FirstOrDefault(l => l.Code == SecondaryLanguage);

            // AUTO-SAVE PATTERN: Bật auto-save sau khi load settings xong
            _isInitializing = false;
            _logger.LogInformation("🔄 AUTO-SAVE: Enabled after loading settings");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load settings");
            // Vẫn bật auto-save ngay cả khi load thất bại
            _isInitializing = false;
        }
    }

    /// <summary>
    /// LEGACY: Async version - giữ lại để tương thích
    /// </summary>
    private async void LoadSettings()
    {
        try
        {
            await _settingsService.LoadAsync();

            // CLEANED UP: Chỉ load settings cần thiết
            PrimaryLanguage = _settingsService.Current.PrimaryLanguage;
            SecondaryLanguage = _settingsService.Current.SecondaryLanguage;

            TranslateShortcut = FormatShortcutForDisplay(_settingsService.Current.TranslateShortcut);
            ReplaceShortcut = FormatShortcutForDisplay(_settingsService.Current.ReplaceShortcut);
            AutoCloseSeconds = _settingsService.Current.AutoCloseSeconds;
            RememberPosition = _settingsService.Current.RememberPosition;

            // Set selected languages (sử dụng Primary/Secondary cho UI)
            SelectedLanguage1 = SupportedLanguages.FirstOrDefault(l => l.Code == PrimaryLanguage);
            SelectedLanguage2 = SupportedLanguages.FirstOrDefault(l => l.Code == SecondaryLanguage);

            // AUTO-SAVE PATTERN: Bật auto-save sau khi load settings xong
            _isInitializing = false;
            _logger.LogInformation("🔄 AUTO-SAVE: Enabled after loading settings");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load settings");
            // Vẫn bật auto-save ngay cả khi load thất bại
            _isInitializing = false;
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

    /// <summary>
    /// Check license trước khi thực hiện action (translate/replace)
    /// </summary>
    private bool CheckLicenseBeforeAction(string actionName)
    {
        try
        {
            var isActivated = _licenseService?.IsActivated() ?? false;
            var isTrialActive = _trialManager?.IsTrialActive() ?? false;

            if (isActivated || isTrialActive)
            {
                _logger.LogInformation("✅ LICENSE CHECK: Action '{Action}' allowed", actionName);
                return true; // Allow action
            }

            // ❌ Trial hết hạn → Block action
            _logger.LogWarning("⚠️ LICENSE CHECK: Action '{Action}' blocked - Trial expired", actionName);

            // Show notification (non-blocking)
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                var result = System.Windows.MessageBox.Show(
                    "Thời gian dùng thử đã hết hạn!\n\n" +
                    "Bạn cần kích hoạt autoTrans PRO để sử dụng chức năng này.\n\n" +
                    "💎 Giá: 30,000đ - VĨNH VIỄN\n\n" +
                    "Bạn có muốn kích hoạt ngay không?",
                    "Yêu cầu kích hoạt",
                    System.Windows.MessageBoxButton.YesNo,
                    System.Windows.MessageBoxImage.Warning);

                if (result == System.Windows.MessageBoxResult.Yes)
                {
                    // Open activation flow - trigger MainWindow's StatusButton_Click
                    _logger.LogInformation("📞 USER: Opening activation from hotkey block");
                    
                    // TODO: Có thể emit event hoặc gọi trực tiếp MainWindow.StatusButton_Click
                    // Tạm thời user phải click badge thủ công
                    System.Windows.MessageBox.Show(
                        "Vui lòng click vào badge \"TRIAL\" trên thanh tiêu đề để kích hoạt.",
                        "Hướng dẫn",
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Information);
                }
            });

            return false; // Block action
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to check license for action '{Action}'", actionName);
            return false; // Safe fallback: block nếu có lỗi
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        // AUTO-SAVE PATTERN: Tự động save settings khi property thay đổi (trừ khi đang initialize)
        if (!_isInitializing)
        {
            _ = SaveSettingsAsync();
            _logger.LogInformation("🔄 AUTO-SAVE: Property {PropertyName} changed, auto-saving settings", propertyName);
        }

        return true;
    }
}
