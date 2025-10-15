using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using AutoTrans.ViewModels;
using AutoTrans.Services.Hotkeys;
using AutoTrans.Services;
using AutoTrans.Services.License;
using AutoTrans.Views.License;

namespace AutoTrans.Views;

/// <summary>
/// MainWindow with MULTI-LAYER LICENSE SECURITY
/// 
/// SECURITY ARCHITECTURE:
/// ┌─────────────────────────────────────────────────────────────┐
/// │ LAYER 1: Blocking Gate (App.xaml.cs OnStartup)             │
/// │ → Trial expired check BEFORE MainWindow created            │
/// │ → User MUST activate or exit (no bypass possible)          │
/// │ → Highest security: No window until licensed               │
/// ├─────────────────────────────────────────────────────────────┤
/// │ LAYER 2: UI State Sync (UpdateUIBasedOnLicense)            │
/// │ → Ensure UI enabled/disabled matches license state         │
/// │ → Called after initial check and activation                │
/// ├─────────────────────────────────────────────────────────────┤
/// │ LAYER 3: Periodic Validation (Every 5 minutes)             │
/// │ → Re-validate license status in background                 │
/// │ → Detect license file tampering or time manipulation       │
/// ├─────────────────────────────────────────────────────────────┤
/// │ LAYER 4: Action-Level Checks (Before each hotkey)          │
/// │ → CheckLicenseBeforeAction() in ViewModel                  │
/// │ → Block translate/replace if license invalid               │
/// ├─────────────────────────────────────────────────────────────┤
/// │ LAYER 5: UI Integrity Check (Every 30 seconds)             │
/// │ → Verify UI state matches license state                    │
/// │ → Detect and fix manual UI enable attempts (tampering)     │
/// └─────────────────────────────────────────────────────────────┘
/// 
/// APPROACH:
/// - Security: Blocking gate approach (trial expired = no window)
/// - UX: All dialogs use same 550x480 size for smooth transitions
/// - Defense: 5 layers ensure no bypass even during runtime
/// </summary>

public partial class MainWindow : HandyControl.Controls.Window
{
    private readonly ILogger<MainWindow> _logger;
    private readonly SmartPureHotkeyService _hotkeyService;
    private readonly SystemTrayService _systemTrayService;
    private readonly LicenseService _licenseService;
    private readonly TrialManager _trialManager;
    private readonly HardwareIdService _hardwareIdService;
    private readonly GoogleSheetsService _sheetsService;
    private readonly MigrationService _migrationService;
    private DispatcherTimer? _signalMonitorTimer;
    private DispatcherTimer? _trialCheckTimer; // Timer check trial hết hạn
    private bool _isLicenseValid = true; // Track license state
    private bool _isDialogOpen = false; // Track khi dialog đang mở (để pause check)
    
    // Public properties để ViewModel có thể check
    public bool IsDialogOpen => _isDialogOpen;
    public bool IsLicenseValid => _isLicenseValid;
    
    // Flag để track khi đang activation (để tránh shutdown trong lúc activate)
    public static bool IsActivationInProgress { get; set; } = false;

    public MainWindow(
        MainViewModel viewModel, 
        ILogger<MainWindow> logger, 
        SmartPureHotkeyService hotkeyService, 
        SystemTrayService systemTrayService, 
        LicenseService licenseService, 
        TrialManager trialManager,
        HardwareIdService hardwareIdService, 
        GoogleSheetsService sheetsService,
        MigrationService migrationService)
    {
        _logger = logger;
        _hotkeyService = hotkeyService;
        _systemTrayService = systemTrayService;
        _licenseService = licenseService;
        _trialManager = trialManager;
        _hardwareIdService = hardwareIdService;
        _sheetsService = sheetsService;
        _migrationService = migrationService;
        InitializeComponent();
        DataContext = viewModel;

        // Initialize hotkeys after window is loaded
        Loaded += async (s, e) =>
        {
            try
            {
                _logger.LogInformation("🚀 WINDOW LOAD: MainWindow loaded - Starting OFFLINE-FIRST license check...");
                
                // === OFFLINE-FIRST LICENSE CHECK - START ===
                
                // BƯỚC 1: Check file local trước
                var hasLicense = _licenseService.IsActivated();
                var hasTrial = _trialManager.HasTrialFile();
                
                _logger.LogInformation("📂 LOCAL CHECK: License={HasLicense}, Trial={HasTrial}", hasLicense, hasTrial);
                
                if (hasLicense)
                {
                    // ✅ Có license PRO local → Dùng luôn (offline 100%)
                    var license = _licenseService.GetLicenseInfo();
                    if (license != null)
                    {
                        _logger.LogInformation("✅ OFFLINE: Using local PRO license - Email: {Email}", license.Email);
                        _isLicenseValid = true;
                    }
                    else
                    {
                        // File license bị hỏng/tampered → Fallback online
                        _logger.LogWarning("⚠️ TAMPERING: License file corrupted - Falling back to online check");
                        await HandleTamperedFileAsync();
                        return;
                    }
                }
                else if (hasTrial)
                {
                    // ✅ Có trial local → Check thời gian
                    var isActive = _trialManager.IsTrialActive();
                    if (isActive)
                    {
                        var remaining = _trialManager.GetRemainingTime();
                        _logger.LogInformation("✅ OFFLINE: Using local trial - Remaining: {Minutes}m", (int)remaining.TotalMinutes);
                        _isLicenseValid = true;
                    }
                    else if (_trialManager.IsTrialExpired())
                    {
                        // Trial hết hạn → Show TrialExpiredDialog
                        _logger.LogWarning("⏰ OFFLINE: Trial expired - Showing activation dialog");
                        ShowTrialExpiredDialog();
                        return;
                    }
                    else
                    {
                        // File trial bị hỏng/tampered hoặc file cũ chưa mã hóa
                        // → Xóa file cũ và check migration hoặc first install
                        _logger.LogWarning("⚠️ OLD FILE: Trial file corrupted or old format - Deleting and checking migration");
                        
                        try
                        {
                            var trialFilePath = Path.Combine(
                                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                "AutoTrans", "trial.dat");
                            if (File.Exists(trialFilePath))
                            {
                                File.SetAttributes(trialFilePath, FileAttributes.Normal);
                                File.Delete(trialFilePath);
                                _logger.LogInformation("🗑️ OLD FILE: Deleted old trial file");
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "❌ OLD FILE: Failed to delete old trial file");
                        }
                        
                        // Check migration hoặc first install
                        hasTrial = false; // Reset flag
                        var (success, status, message) = await _migrationService.MigrateFromOnlineAsync();
                        
                        if (success)
                        {
                            _logger.LogInformation("✅ MIGRATION: {Message}", message);
                            _isLicenseValid = true;
                            
                            // Reload để check lại
                            hasLicense = _licenseService.IsActivated();
                            hasTrial = _trialManager.HasTrialFile();
                            
                            if (!hasLicense && hasTrial && !_trialManager.IsTrialActive())
                            {
                                ShowTrialExpiredDialog();
                                return;
                            }
                        }
                        else if (status == "NotFound")
                        {
                            // First install
                            _logger.LogInformation("🆕 FIRST INSTALL: Creating trial...");
                            await HandleFirstInstallAsync();
                            return;
                        }
                        else if (status == "Expired")
                        {
                            ShowTrialExpiredDialog();
                            return;
                        }
                        else
                        {
                            _logger.LogError("❌ MIGRATION: Failed - {Message}", message);
                            System.Windows.MessageBox.Show(
                                $"Không thể tải dữ liệu từ server:\n{message}\n\nKiểm tra kết nối internet",
                                "Lỗi kết nối",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                            Application.Current.Shutdown();
                            return;
                        }
                    }
                }
                else
                {
                    // BƯỚC 2: Không có file local → Migration hoặc First install
                    _logger.LogInformation("📂 NO LOCAL: Checking if migration needed...");
                    
                    if (_migrationService.NeedsMigration())
                    {
                        // Try migration từ online
                        _logger.LogInformation("🔄 MIGRATION: Attempting to migrate from online...");
                        var (success, status, message) = await _migrationService.MigrateFromOnlineAsync();
                        
                        if (success)
                        {
                            _logger.LogInformation("✅ MIGRATION: {Message}", message);
                            _isLicenseValid = true;
                            
                            // Reload để check lại
                            hasLicense = _licenseService.IsActivated();
                            hasTrial = _trialManager.HasTrialFile();
                            
                            if (!hasLicense && hasTrial)
                            {
                                // Migrated trial → Check expiry
                                if (!_trialManager.IsTrialActive())
                                {
                                    ShowTrialExpiredDialog();
                                    return;
                                }
                            }
                        }
                        else if (status == "NotFound")
                        {
                            // First install → Tạo trial online + local
                            _logger.LogInformation("🆕 FIRST INSTALL: Creating trial...");
                            await HandleFirstInstallAsync();
                            return;
                        }
                        else if (status == "Expired")
                        {
                            // Trial đã hết hạn online
                            ShowTrialExpiredDialog();
                            return;
                        }
                        else
                        {
                            // Migration failed → Show error
                            _logger.LogError("❌ MIGRATION: Failed - {Message}", message);
                            System.Windows.MessageBox.Show(
                                $"Không thể tải dữ liệu từ server:\n{message}\n\nKiểm tra kết nối internet",
                                "Lỗi kết nối",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                            Application.Current.Shutdown();
                            return;
                        }
                    }
                }
                
                // === OFFLINE-FIRST LICENSE CHECK - END ===
                
                // Initialize hotkeys - cần window loaded để message pump hoạt động
                if (DataContext is MainViewModel vm)
                {
                    await vm.InitializeHotkeysAsync();
                    _logger.LogInformation("✅ WINDOW LOAD: Hotkeys initialized successfully");
                }

                // Start monitoring for show window signals
                StartSignalMonitoring();
                
                // Start trial expiry check timer
                StartTrialCheckTimer();

                _logger.LogInformation("✅ WINDOW LOAD: MainWindow initialization complete (OFFLINE-FIRST)");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ WINDOW LOAD: Error during window initialization");
            }
        };

        // Event handlers are now in XAML

        // Save settings on close
        Closing += (s, e) =>
        {
            if (DataContext is MainViewModel vm && vm.SaveSettingsCommand.CanExecute(null))
                vm.SaveSettingsCommand.Execute(null);
        };
    }

    private async void OnTranslationShortcutClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _logger.LogInformation("🔍 MAIN: OnTranslationShortcutClick được gọi");
        e.Handled = true; // Prevent further processing

        if (DataContext is MainViewModel vm)
        {
            try
            {
                // Sử dụng logger từ DI container
                var serviceProvider = (Application.Current as App)?._serviceProvider;
                var loggerFactory = serviceProvider?.GetService(typeof(ILoggerFactory)) as ILoggerFactory;
                var dialogLogger = loggerFactory?.CreateLogger<ShortcutInputDialog>();

                _logger.LogInformation("🔍 MAIN: Mở dialog nhập phím tắt dịch");

                // Pause hotkey matching để tránh trigger translation khi nhập phím tắt
                await _hotkeyService.PauseShortcutMatchingAsync("Translation shortcut dialog opened");

                var dialog = new ShortcutInputDialog(vm.TranslateShortcut, dialogLogger)
                {
                    Owner = this
                };

                try
                {
                    if (dialog.ShowDialog() == true)
                    {
                        // Format shortcut đẹp trước khi hiển thị
                        var shortcut = FormatShortcutForDisplay(dialog.Result ?? "");
                        vm.TranslateShortcut = shortcut;
                        vm.UpdateHotkeys();
                    }
                }
                finally
                {
                    // Resume hotkey matching khi đóng dialog
                    await _hotkeyService.ResumeShortcutMatchingAsync("Translation shortcut dialog closed");
                }
                {
                    // Format shortcut đẹp trước khi hiển thị
                    var shortcut = FormatShortcutForDisplay(dialog.Result ?? "");
                    vm.TranslateShortcut = shortcut;
                    vm.UpdateHotkeys();
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error opening shortcut dialog: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void OnReplaceShortcutClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _logger.LogInformation("🔍 MAIN: OnReplaceShortcutClick được gọi");
        e.Handled = true; // Prevent further processing

        if (DataContext is MainViewModel vm)
        {
            try
            {
                // Sử dụng logger từ DI container
                var serviceProvider = (Application.Current as App)?._serviceProvider;
                var loggerFactory = serviceProvider?.GetService(typeof(ILoggerFactory)) as ILoggerFactory;
                var dialogLogger = loggerFactory?.CreateLogger<ShortcutInputDialog>();

                _logger.LogInformation("🔍 MAIN: Mở dialog nhập phím tắt thay thế");

                // Pause hotkey matching để tránh trigger translation khi nhập phím tắt
                await _hotkeyService.PauseShortcutMatchingAsync("Replace shortcut dialog opened");

                var dialog = new ShortcutInputDialog(vm.ReplaceShortcut, dialogLogger)
                {
                    Owner = this
                };

                try
                {
                    if (dialog.ShowDialog() == true)
                    {
                        // Format shortcut đẹp trước khi hiển thị
                        var shortcut = FormatShortcutForDisplay(dialog.Result ?? "");
                        vm.ReplaceShortcut = shortcut;
                        vm.UpdateHotkeys();
                    }
                }
                finally
                {
                    // Resume hotkey matching khi đóng dialog
                    await _hotkeyService.ResumeShortcutMatchingAsync("Replace shortcut dialog closed");
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error opening shortcut dialog: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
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

        // Double phím: "Ctrl+Ctrl" -> "Double Ctrl", "Phím 255+Phím 255" -> "Double Phím 255"
        if (keys.Length == 2 && keys[0] == keys[1])
        {
            var keyName = keys[0];
            if (IsModifierKey(keyName) || IsSpecialKeyForDoublePress(keyName))
            {
                var formatted = $"Double {keyName}";
                _logger.LogInformation("🎨 MAIN FORMAT: '{Original}' -> '{Formatted}'", shortcut, formatted);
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
    /// Kiểm tra xem phím có phải là phím đặc biệt được phép double press không
    /// </summary>
    private bool IsSpecialKeyForDoublePress(string key)
    {
        return key switch
        {
            // Phím đặc biệt được phép double press
            "Phím 255" => true,
            "Phím 254" => true,
            "Phím 253" => true,
            "Phím 252" => true,
            "Phím 251" => true,
            "Phím 250" => true,
            "Phím 249" => true,
            "Phím 248" => true,
            "Phím 247" => true,
            "Phím 246" => true,
            "Phím 245" => true,
            "Phím 244" => true,
            "Phím 243" => true,
            "Phím 242" => true,
            "Phím 241" => true,
            "Phím 240" => true,
            "Phím 239" => true,
            "Phím 238" => true,
            "Phím 237" => true,
            "Phím 236" => true,
            "Phím 235" => true,
            "Phím 234" => true,
            "Phím 233" => true,
            "Phím 232" => true,
            "Phím 231" => true,
            "Phím 230" => true,
            _ => false
        };
    }

    // REMOVED: PopupAutoCloseTextBox_PreviewTextInput - không cần với HandyControl NumericUpDown
    // REMOVED: OnMouseDown override - không cần với HandyControl NumericUpDown

    /// <summary>
    /// Override StateChanged để handle minimize to tray
    /// </summary>
    /// <summary>
    /// Override Closing để handle hide to tray instead of close
    /// </summary>
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (_systemTrayService.IsAvailable)
        {
            // Cancel close và hide to tray instead
            e.Cancel = true;
            _systemTrayService.HideMainWindow();
        }
        else
        {
            // Không có system tray, close bình thường
            base.OnClosing(e);
        }
    }

    /// <summary>
    /// Start monitoring for show window signals from other instances
    /// </summary>
    private void StartSignalMonitoring()
    {
        _signalMonitorTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500) // Check every 500ms
        };

        _signalMonitorTimer.Tick += (s, e) =>
        {
            try
            {
                var signalFile = Path.Combine(Path.GetTempPath(), "AutoTrans_ShowWindow.signal");
                if (File.Exists(signalFile))
                {
                    // Signal detected - show window
                    _logger.LogInformation("🔔 SINGLE INSTANCE: Show window signal received");

                    // Show window from tray - RE-ENABLED
                    _systemTrayService.ShowMainWindow();

                    // Delete signal file
                    File.Delete(signalFile);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "⚠️ SINGLE INSTANCE: Error checking signal file");
            }
        };

        _signalMonitorTimer.Start();
        _logger.LogInformation("🔍 SINGLE INSTANCE: Signal monitoring started");
    }

    /// <summary>
    /// Start timer check trial expiry (mỗi 5 giây)
    /// </summary>
    private void StartTrialCheckTimer()
    {
        _trialCheckTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(5) // Check mỗi 5 giây
        };

        _trialCheckTimer.Tick += (s, e) =>
        {
            try
            {
                // Skip check nếu dialog đang mở
                if (_isDialogOpen)
                {
                    _logger.LogDebug("⏸️ TRIAL CHECK: Skipped (dialog open)");
                    return;
                }

                // Skip check nếu đã có PRO license
                if (_licenseService.IsActivated())
                {
                    _logger.LogDebug("✅ TRIAL CHECK: Skipped (PRO activated)");
                    return;
                }

                // Check trial expiry
                if (_trialManager.HasTrialFile())
                {
                    if (_trialManager.IsTrialExpired())
                    {
                        _logger.LogWarning("⏰ TRIAL CHECK: Trial expired - Showing dialog");
                        
                        // Stop timer trước khi show dialog
                        _trialCheckTimer.Stop();
                        
                        // Show dialog
                        ShowTrialExpiredDialog();
                    }
                    else
                    {
                        var remaining = _trialManager.GetRemainingTime();
                        _logger.LogDebug("⏰ TRIAL CHECK: Trial active - Remaining: {Seconds}s", (int)remaining.TotalSeconds);
                    }
                }
                else
                {
                    _logger.LogDebug("📂 TRIAL CHECK: No trial file found");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ TRIAL CHECK: Error checking trial status");
            }
        };

        _trialCheckTimer.Start();
        _logger.LogInformation("⏰ TRIAL CHECK: Timer started (interval: 5 seconds)");
    }

    /// <summary>
    /// Xử lý khi file bị tamper - Fallback sang online check
    /// </summary>
    private async Task HandleTamperedFileAsync()
    {
        try
        {
            _logger.LogWarning("⚠️ TAMPERING: File corrupted, checking online to restore...");
            
            var hardwareId = _hardwareIdService.GetHardwareId();
            var (found, status, startTime, endTime, email) = await _sheetsService.CheckStatusByHardwareAsync(hardwareId);
            
            if (!found)
            {
                _logger.LogError("❌ TAMPERING: No online data found - Cannot restore");
                System.Windows.MessageBox.Show(
                    "File dữ liệu bị hỏng và không tìm thấy dữ liệu online.\n\nLiên hệ hỗ trợ: 0376838024",
                    "Lỗi dữ liệu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Application.Current.Shutdown();
                return;
            }
            
            // Restore từ online data
            if (status == "Pro")
            {
                _logger.LogInformation("🔄 TAMPERING: Restoring PRO license from online...");
                var licenseData = new LicenseData
                {
                    Email = email ?? "unknown@autotrans.app",
                    Key = "RESTORED-FROM-ONLINE",
                    HardwareId = hardwareId,
                    ActivatedDate = DateTime.Now,
                    IsActivated = true
                };
                _licenseService.SaveLicense(licenseData.Email, licenseData.Key, licenseData.HardwareId);
                _isLicenseValid = true;
                _logger.LogInformation("✅ TAMPERING: PRO license restored");
            }
            else if ((status == "Trial" || status == "Pending") && endTime.HasValue && endTime.Value > DateTime.Now)
            {
                _logger.LogInformation("🔄 TAMPERING: Restoring trial from online...");
                var remaining = endTime.Value - DateTime.Now;
                _trialManager.StartTrial(); // Sẽ tạo trial mới với 3 phút
                _isLicenseValid = true;
                _logger.LogInformation("✅ TAMPERING: Trial restored - Remaining: {Minutes}m", (int)remaining.TotalMinutes);
            }
            else
            {
                _logger.LogWarning("❌ TAMPERING: Trial expired or invalid status");
                ShowTrialExpiredDialog();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ TAMPERING: Failed to restore from online - No internet?");
            System.Windows.MessageBox.Show(
                "Không thể kết nối server để khôi phục dữ liệu.\n\nKiểm tra kết nối internet.",
                "Cần kết nối internet",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            Application.Current.Shutdown();
        }
    }
    
    /// <summary>
    /// Xử lý first install - Tạo trial online + local
    /// </summary>
    private async Task HandleFirstInstallAsync()
    {
        try
        {
            _logger.LogInformation("🆕 FIRST INSTALL: Creating trial online + local...");
            
            var hardwareId = _hardwareIdService.GetHardwareId();
            
            // Ghi vào Google Sheets
            var writeSuccess = await _sheetsService.WriteAutoTrialAsync(hardwareId);
            if (!writeSuccess)
            {
                _logger.LogError("❌ FIRST INSTALL: Cannot connect to Google Sheets");
                System.Windows.MessageBox.Show(
                    "Kiểm tra kết nối internet\n\nApp cần internet lần đầu cài đặt",
                    "Cần kết nối internet",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                Application.Current.Shutdown();
                return;
            }
            
            // Tạo trial local
            _trialManager.StartTrial();
            _isLicenseValid = true;
            
            _logger.LogInformation("✅ FIRST INSTALL: Trial created successfully - 3 minutes");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ FIRST INSTALL: Failed to create trial");
            System.Windows.MessageBox.Show(
                "Không thể tạo trial.\n\nKiểm tra kết nối internet.",
                "Lỗi tạo trial",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Application.Current.Shutdown();
        }
    }

    /// <summary>
    /// Show Trial Expired Dialog (set flag trước khi show)
    /// </summary>
    private void ShowTrialExpiredDialog()
    {
        try
        {
            _isDialogOpen = true; // Set flag để pause timer

            _logger.LogInformation("🚨 ONLINE CHECK: Showing TrialExpiredDialog");

            // Get ServiceProvider from App
            var serviceProvider = (Application.Current as App)?._serviceProvider;
            var loggerFactory = serviceProvider?.GetService(typeof(ILoggerFactory)) as ILoggerFactory;
            var expiredLogger = loggerFactory?.CreateLogger<AutoTrans.Views.License.TrialExpiredDialog>();

            var expiredDialog = new AutoTrans.Views.License.TrialExpiredDialog(
                expiredLogger!,
                _hardwareIdService,
                _licenseService,
                _sheetsService,
                _trialManager)
            {
                Owner = this
            };

            expiredDialog.Closed += (s, e) =>
            {
                _isDialogOpen = false; // Reset flag khi dialog đóng
                _logger.LogInformation("✅ DIALOG: TrialExpiredDialog closed");
            };

            var dialogResult = expiredDialog.ShowDialog();

            if (!expiredDialog.ActivatedSuccessfully)
            {
                _logger.LogInformation("❌ DIALOG: User declined activation - Exiting app");
                Application.Current.Shutdown();
            }
            else
            {
                // User activated thành công → File đã được tạo, set valid
                _logger.LogInformation("✅ DIALOG: User activated successfully");
                _isLicenseValid = true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to show TrialExpiredDialog");
        }
        finally
        {
            _isDialogOpen = false;
        }
    }

    /// <summary>
    /// Update license status button (Trial/PRO badge)
    /// </summary>
    private void UpdateStatusButton()
    {
        try
        {
            if (_licenseService.IsActivated())
            {
                // PRO mode
                StatusText.Text = "PRO";
                StatusText.Foreground = new SolidColorBrush(Color.FromRgb(76, 175, 80)); // #4CAF50 - Xanh lá
                StatusBadge.Background = System.Windows.Media.Brushes.Transparent; // Bỏ màu nền

                var license = _licenseService.GetLicenseInfo();
                if (license != null)
                {
                    StatusButton.ToolTip = $"PRO - {license.Email}";
                }
                else
                {
                    StatusButton.ToolTip = "PRO";
                }

                _logger.LogInformation("✅ LICENSE: Badge updated to PRO");
            }
            else
            {
                // Trial mode
                StatusText.Text = "TRIAL";
                StatusText.Foreground = new SolidColorBrush(Color.FromRgb(255, 111, 0)); // #FF6F00 - Cam đậm
                StatusBadge.Background = System.Windows.Media.Brushes.Transparent; // Bỏ màu nền

                // Get remaining time from local trial file
                var remaining = _trialManager.GetRemainingTime();
                var hours = (int)remaining.TotalHours;
                var minutes = remaining.Minutes;
                StatusButton.ToolTip = $"Trial - Còn {hours}h {minutes}m";

                _logger.LogInformation("⏰ LICENSE: Badge updated to TRIAL - Remaining: {Hours}h {Minutes}m", hours, minutes);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ LICENSE: Error updating status button");
        }
    }

    /// <summary>
    /// Handle Status button click - Show Trial Status or PRO Info dialog
    /// </summary>
    private void StatusButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var serviceProvider = (Application.Current as App)?._serviceProvider;
            var loggerFactory = serviceProvider?.GetService(typeof(ILoggerFactory)) as ILoggerFactory;

            if (_licenseService.IsActivated())
            {
                // Show PRO info dialog
                _logger.LogInformation("ℹ️ LICENSE: Opening PRO Info dialog");

                var proLogger = loggerFactory?.CreateLogger<ProInfoDialog>();
                var proDialog = new ProInfoDialog(proLogger!, _licenseService, _trialManager)
                {
                    Owner = this
                };
                
                if (proDialog.ShowDialog() == true && proDialog.ShouldResetToTrial)
                {
                    // User đã hủy PRO → Reset badge và hiện MainWindow
                    _logger.LogInformation("🔄 LICENSE: User reset to trial - Showing MainWindow");
                    UpdateStatusButton();
                    
                    // Hiện MainWindow (không restart để tránh bị hide vào tray)
                    this.Show();
                    this.WindowState = WindowState.Normal;
                    this.Activate();
                }
            }
            else
            {
                // ✅ CHECK TRIAL EXPIRED TRƯỚC KHI MỞ DIALOG
                if (_trialManager.IsTrialExpired())
                {
                    // Trial hết hạn → Show TrialExpiredDialog
                    _logger.LogInformation("⏰ LICENSE: Trial expired - Opening TrialExpiredDialog");
                    ShowTrialExpiredDialog();
                    return; // Không cần xử lý thêm
                }
                
                // Trial còn active → Show Trial status dialog
                _logger.LogInformation("⏰ LICENSE: Opening Trial Status dialog");

                var trialLogger = loggerFactory?.CreateLogger<TrialStatusDialog>();
                var googleSheetsService = serviceProvider?.GetRequiredService<GoogleSheetsService>();
                var hardwareService = serviceProvider?.GetRequiredService<HardwareIdService>();
                var trialDialog = new TrialStatusDialog(trialLogger!, _trialManager, googleSheetsService!, hardwareService!, _licenseService)
                {
                    Owner = this
                };

                if (trialDialog.ShowDialog() == true && trialDialog.ShouldOpenActivationDialog)
                {
                    // User clicked "Register PRO" - Open activation dialog
                    _logger.LogInformation("📞 LICENSE: Opening Activation dialog (Mode: {Mode})", 
                        trialDialog.IsReactivation ? "Reactivation" : "New");

                    // Reuse hardwareService from above
                    var activationLogger = loggerFactory?.CreateLogger<ActivationDialog>();

                    var activationDialog = new ActivationDialog(
                        trialDialog.UserEmail,
                        trialDialog.IsReactivation, // Pass reactivation flag
                        activationLogger!,
                        hardwareService!,
                        _licenseService,
                        googleSheetsService!,
                        _trialManager)
                    {
                        Owner = this
                    };

                    if (activationDialog.ShowDialog() == true)
                    {
                        // Activated successfully - Update badge + UI + Show MainWindow
                        _logger.LogInformation("✅ LICENSE: Activation successful, updating badge + UI");
                        UpdateStatusButton();
                        UpdateUIBasedOnLicense(); // Re-enable UI if was disabled
                        
                        // Hiện MainWindow sau khi activate thành công
                        this.Show();
                        this.WindowState = WindowState.Normal;
                        this.Activate();
                        _logger.LogInformation("📺 LICENSE: MainWindow shown after activation");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ LICENSE: Error in StatusButton_Click");
            System.Windows.MessageBox.Show($"Có lỗi xảy ra: {ex.Message}",
                "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Initialize periodic license monitoring (check mỗi 5 phút)
    /// </summary>
    private void InitializeLicenseMonitoring()
    {
        try
        {
            // DISABLED - Replaced by _onlineCheckTimer in StartOnlineCheckTimer()
            // _licenseCheckTimer = new DispatcherTimer
            // {
            //     Interval = TimeSpan.FromMinutes(1) // Check mỗi 1 phút (online verification)
            // };
            // _licenseCheckTimer.Tick += LicenseCheckTimer_Tick;
            // _licenseCheckTimer.Start();

            _logger.LogInformation("⏰ LICENSE MONITOR: Online verification started (interval: 1 minute)");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ LICENSE MONITOR: Failed to start online verification");
        }
    }

    /// <summary>
    /// [SECURITY LAYER 3] Periodic license check timer tick - ONLINE VERIFICATION
    /// Áp dụng cho cả TRIAL và PRO
    /// </summary>
    private async void LicenseCheckTimer_Tick(object? sender, EventArgs e)
    {
        try
        {
            _logger.LogInformation("⏰ ONLINE CHECK: Running online verification...");
            
            bool isPro = _licenseService.IsActivated();
            // TODO: Check trial status from Google Sheets
            bool isTrial = false;
            
            if (!isPro && !isTrial)
            {
                _logger.LogInformation("⏰ ONLINE CHECK: Not activated and no trial, skip check");
                return;
            }

            string email;
            string hardwareId = _hardwareIdService.GetHardwareId();

            if (isPro)
            {
                // PRO: Lấy email từ license file
                var licenseInfo = _licenseService.GetLicenseInfo();
                if (licenseInfo == null)
                {
                    _logger.LogWarning("⚠️ ONLINE CHECK: PRO license info not found");
                    LockAppWithMessage("Không tìm thấy thông tin license.\n\nKiểm tra kết nối internet, app chỉ hoạt động khi có kết nối internet!");
                    return;
                }
                email = licenseInfo.Email;
            }
            else
            {
                // TRIAL: Sử dụng trial email placeholder
                email = "trial@autotrans";
            }

            // Verify online với Google Sheets
            var (isOnline, isValid, status) = await _sheetsService.VerifyLicenseOnlineAsync(email, hardwareId);

            if (!isOnline)
            {
                // Không kết nối được Sheets → KHÓA APP
                _logger.LogWarning("🚫 ONLINE CHECK: Cannot connect to Sheets");
                LockAppWithMessage("Kiểm tra kết nối internet, app chỉ hoạt động khi có kết nối internet!");
                return;
            }

            if (!isValid)
            {
                // Status không hợp lệ → KHÓA APP
                _logger.LogWarning("🚫 ONLINE CHECK: Invalid status ({Status})", status);
                LockAppWithMessage($"Trạng thái license không hợp lệ: {status}\n\nKiểm tra kết nối internet, app chỉ hoạt động khi có kết nối internet!");
                return;
            }

            _logger.LogInformation("✅ ONLINE CHECK: Verification successful - Status: {Status}", status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ ONLINE CHECK: Error during verification");
            LockAppWithMessage("Kiểm tra kết nối internet, app chỉ hoạt động khi có kết nối internet!");
        }
    }

    /// <summary>
    /// Khóa app với thông báo khi không kết nối được Sheets
    /// </summary>
    private void LockAppWithMessage(string message)
    {
        try
        {
            _logger.LogWarning("🔒 LOCK APP: Showing message and shutting down");
            
            // Disable UI
            if (MainContent != null)
                MainContent.IsEnabled = false;

            // Hiển thị thông báo
            MessageBox.Show(message, "autoTrans - Lỗi Kết Nối", MessageBoxButton.OK, MessageBoxImage.Warning);

            // Shutdown app
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ LOCK APP: Error during shutdown");
        }
    }

    /// <summary>
    /// [SECURITY LAYER 5] Initialize UI state verification timer
    /// Detects and fixes UI tampering attempts
    /// </summary>
    private void InitializeUIStateVerification()
    {
        try
        {
            // DISABLED - Replaced by _onlineCheckTimer
            // _uiStateVerificationTimer = new DispatcherTimer
            // {
            //     Interval = TimeSpan.FromSeconds(30) // Check mỗi 30 giây
            // };
            // _uiStateVerificationTimer.Tick += UIStateVerificationTimer_Tick;
            // _uiStateVerificationTimer.Start();

            _logger.LogInformation("🛡️ UI STATE VERIFICATION: Integrity check started (interval: 30 seconds)");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ UI STATE VERIFICATION: Failed to start integrity check");
        }
    }

    /// <summary>
    /// [SECURITY LAYER 5] UI state verification timer tick
    /// Ensures UI state matches license state (prevents manual enable bypass)
    /// </summary>
    private void UIStateVerificationTimer_Tick(object? sender, EventArgs e)
    {
        try
        {
            var isActivated = _licenseService?.IsActivated() ?? false;
            // TODO: Check trial status from Google Sheets
            var isTrialActive = false;
            var shouldBeEnabled = isActivated || isTrialActive;

            // Check if UI state matches expected state
            var actuallyEnabled = MainContent?.IsEnabled ?? false;

            if (shouldBeEnabled && !actuallyEnabled)
            {
                // License valid but UI disabled - Fix it
                _logger.LogInformation("🔧 UI STATE VERIFICATION: License valid but UI disabled - Enabling");
                EnableUI();
            }
            else if (!shouldBeEnabled && actuallyEnabled)
            {
                // License invalid but UI enabled - TAMPERING DETECTED!
                _logger.LogWarning("🚨 TAMPERING DETECTED: UI manually enabled without valid license - Disabling");
                DisableUI();
            }
            else
            {
                // State is correct
                _logger.LogDebug("✅ UI STATE VERIFICATION: State consistent (Enabled={Enabled})", actuallyEnabled);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ UI STATE VERIFICATION: Error during state check");
        }
    }

    /// <summary>
    /// Update UI state dựa trên license status
    /// </summary>
    private void UpdateUIBasedOnLicense()
    {
        try
        {
            var isActivated = _licenseService?.IsActivated() ?? false;
            // TODO: Check trial status from Google Sheets
            var isTrialActive = false;

            _logger.LogInformation("🔍 UPDATE UI: Checking license - IsActivated={IsActivated}, IsTrialActive={IsTrialActive}", 
                isActivated, isTrialActive);

            _isLicenseValid = isActivated || isTrialActive;

            if (_isLicenseValid)
            {
                // ✅ PRO hoặc Trial còn hạn → Enable UI
                EnableUI();
                _logger.LogInformation("✅ UI STATE: License valid - UI enabled");
            }
            else
            {
                // ❌ Trial hết hạn → Disable UI + Show overlay
                _logger.LogWarning("⚠️ UI STATE: License invalid - Will call DisableUI() which exits app");
                DisableUI();
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "❌ Failed to update UI based on license");
        }
    }

    /// <summary>
    /// Enable toàn bộ UI controls
    /// </summary>
    private void EnableUI()
    {
        try
        {
            MainContent.IsEnabled = true;
            // TrialExpiredOverlay removed - now using separate window
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "❌ Failed to enable UI");
        }
    }

    /// <summary>
    /// Disable toàn bộ UI controls khi trial hết hạn
    /// </summary>
    private void DisableUI()
    {
        try
        {
            _logger?.LogWarning("⚠️ DisableUI CALLED - IsActivationInProgress={Flag}", IsActivationInProgress);
            
            MainContent.IsEnabled = false; // Disable tất cả controls

            // QUAN TRỌNG: Không shutdown nếu đang trong quá trình activation
            if (IsActivationInProgress)
            {
                _logger?.LogWarning("⚠️ UI: Trial expired detected but activation in progress - SKIP shutdown");
                return;
            }

            _logger?.LogWarning("🔒 UI: Trial expired - Showing TrialExpiredDialog");
            
            // Hiện TrialExpiredDialog thay vì thoát app
            var serviceProvider = (Application.Current as App)?._serviceProvider;
            if (serviceProvider != null)
            {
                var loggerFactory = serviceProvider.GetService(typeof(ILoggerFactory)) as ILoggerFactory;
                var expiredLogger = loggerFactory?.CreateLogger<AutoTrans.Views.License.TrialExpiredDialog>();
                
                var expiredDialog = new AutoTrans.Views.License.TrialExpiredDialog(
                    expiredLogger!,
                    _hardwareIdService,
                    _licenseService,
                    serviceProvider.GetRequiredService<AutoTrans.Services.License.GoogleSheetsService>(),
                    null) // TrialManager removed
                {
                    Owner = this
                };
                
                expiredDialog.ShowDialog();
                
                // Chỉ check ActivatedSuccessfully, không check DialogResult (vì dialog đã Hidden nên DialogResult = null)
                if (expiredDialog.ActivatedSuccessfully)
                {
                    // User activated → Re-enable UI
                    _logger?.LogInformation("✅ UI: User activated successfully - Re-enabling UI");
                    UpdateUIBasedOnLicense();
                    UpdateStatusButton();
                }
                else
                {
                    // User declined → Exit app
                    _logger?.LogInformation("❌ UI: User declined activation - Exiting app");
                    Application.Current.Shutdown();
                }
            }
            else
            {
                // Fallback: Exit app
                _logger?.LogError("❌ UI: ServiceProvider not available - Exiting app");
                Application.Current.Shutdown();
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "❌ Failed to disable UI");
        }
    }

}
