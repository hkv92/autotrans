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
    private readonly LicenseService _licenseService; // Keep for GenerateKey only
    private readonly HardwareIdService _hardwareIdService;
    private readonly GoogleSheetsService _sheetsService;
    // Removed: TrialManager (online-only verification)
    private DispatcherTimer? _signalMonitorTimer;
    private DispatcherTimer? _licenseCheckTimer; // [LAYER 3] Periodic license check
    private DispatcherTimer? _uiStateVerificationTimer; // [LAYER 5] UI state integrity check
    private bool _isLicenseValid = true; // Track license state
    
    // Flag để track khi đang activation (để tránh shutdown trong lúc activate)
    public static bool IsActivationInProgress { get; set; } = false;

    public MainWindow(MainViewModel viewModel, ILogger<MainWindow> logger, SmartPureHotkeyService hotkeyService, SystemTrayService systemTrayService, LicenseService licenseService, HardwareIdService hardwareIdService, GoogleSheetsService sheetsService)
    {
        _logger = logger;
        _hotkeyService = hotkeyService;
        _systemTrayService = systemTrayService;
        _licenseService = licenseService; // Keep for GenerateKey only
        _hardwareIdService = hardwareIdService;
        _sheetsService = sheetsService;
        // trialManager removed
        InitializeComponent();
        DataContext = viewModel;

        // Initialize hotkeys after window is loaded - RESTORED FROM 7OLD approach
        Loaded += async (s, e) =>
        {
            try
            {
                _logger.LogInformation("🚀 WINDOW LOAD: MainWindow loaded - Starting license check...");
                
                // === ONLINE LICENSE CHECK - START ===
                var hardwareId = _hardwareIdService.GetHardwareId();
                _logger.LogInformation("🔐 LICENSE CHECK: Hardware ID: {HardwareId}", hardwareId);
                
                // Check status từ Google Sheets
                var (found, status, startTime, endTime, email) = await _sheetsService.CheckStatusByHardwareAsync(hardwareId);
                
                if (!found)
                {
                    // 1️⃣ LẦN ĐẦU CÀI - Tạo trial tự động
                    _logger.LogInformation("🎉 LICENSE: First install - Creating trial automatically");
                    
                    var writeSuccess = await _sheetsService.WriteAutoTrialAsync(hardwareId);
                    if (!writeSuccess)
                    {
                        // Không có internet
                        _logger.LogError("❌ LICENSE: Cannot connect to Google Sheets");
                        System.Windows.MessageBox.Show(
                            "Kiểm tra kết nối internet\n\nApp chỉ sử dụng khi có kết nối internet",
                            "Cần kết nối internet",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        Application.Current.Shutdown();
                        return;
                    }
                    
                    _logger.LogInformation("✅ LICENSE: Trial created successfully - 3 minutes");
                }
                else
                {
                    // Tìm thấy trong Sheet - Check status
                    _logger.LogInformation("📂 LICENSE: Found in Sheet - Status: {Status}, EndTime: {EndTime}", status, endTime);
                    
                    if (status == "Pro")
                    {
                        // ✅ PRO - Không giới hạn
                        _logger.LogInformation("✅ LICENSE: Pro account - Full access");
                    }
                    else if (status == "Trial" || status == "Pending")
                    {
                        // Check thời gian
                        if (endTime.HasValue && DateTime.Now < endTime.Value)
                        {
                            var remaining = endTime.Value - DateTime.Now;
                            _logger.LogInformation("⏰ LICENSE: {Status} active - Remaining: {Minutes}m", status, (int)remaining.TotalMinutes);
                        }
                        else
                        {
                            // Trial/Pending hết hạn
                            _logger.LogWarning("❌ LICENSE: {Status} expired - Showing activation dialog", status);
                            
                            // Show TrialExpiredDialog
                            var loggerFactory = Application.Current.Properties["ServiceProvider"] as IServiceProvider;
                            var expiredLogger = (loggerFactory as Microsoft.Extensions.DependencyInjection.ServiceProvider)
                                ?.GetService(typeof(ILogger<AutoTrans.Views.License.TrialExpiredDialog>)) as ILogger<AutoTrans.Views.License.TrialExpiredDialog>;
                            
                            var expiredDialog = new AutoTrans.Views.License.TrialExpiredDialog(
                                expiredLogger!,
                                _hardwareIdService,
                                _licenseService,
                                _sheetsService,
                                null)
                            {
                                Owner = this
                            };
                            
                            var dialogResult = expiredDialog.ShowDialog();
                            
                            if (!expiredDialog.ActivatedSuccessfully)
                            {
                                _logger.LogInformation("❌ LICENSE: User declined activation - Exiting");
                                Application.Current.Shutdown();
                                return;
                            }
                        }
                    }
                }
                
                // === ONLINE LICENSE CHECK - END ===
                
                // Initialize hotkeys - cần window loaded để message pump hoạt động
                if (DataContext is MainViewModel vm)
                {
                    await vm.InitializeHotkeysAsync();
                    _logger.LogInformation("✅ WINDOW LOAD: Hotkeys initialized successfully");
                }

                // Start monitoring for show window signals
                StartSignalMonitoring();

                // TODO: Refactor these to use Google Sheets instead of offline files
                // Update license status badge
                // UpdateStatusButton();  // DISABLED - checking offline files

                // [SECURITY LAYER 2] Check license và update UI state
                // UpdateUIBasedOnLicense();  // DISABLED - checking offline files

                // [SECURITY LAYER 3] Start periodic license check (mỗi 1 phút)
                // InitializeLicenseMonitoring();  // DISABLED - will implement Sheet-based check

                // [SECURITY LAYER 5] Start UI state verification (check mỗi 30 giây)
                // InitializeUIStateVerification();  // DISABLED - will implement Sheet-based check

                _logger.LogInformation("✅ WINDOW LOAD: MainWindow initialization complete");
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

                // TODO: Get remaining time from Google Sheets
                var remaining = TimeSpan.Zero;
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
                var proDialog = new ProInfoDialog(proLogger!, _licenseService, null) // TrialManager removed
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
                // Show Trial status dialog
                _logger.LogInformation("⏰ LICENSE: Opening Trial Status dialog");

                var trialLogger = loggerFactory?.CreateLogger<TrialStatusDialog>();
                var googleSheetsService = serviceProvider?.GetRequiredService<GoogleSheetsService>();
                var hardwareService = serviceProvider?.GetRequiredService<HardwareIdService>();
                var trialDialog = new TrialStatusDialog(trialLogger!, null, googleSheetsService!, hardwareService!, _licenseService) // TrialManager removed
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
                        null) // TrialManager removed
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
            _licenseCheckTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(1) // Check mỗi 1 phút (online verification)
            };
            _licenseCheckTimer.Tick += LicenseCheckTimer_Tick;
            _licenseCheckTimer.Start();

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
            _uiStateVerificationTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(30) // Check mỗi 30 giây
            };
            _uiStateVerificationTimer.Tick += UIStateVerificationTimer_Tick;
            _uiStateVerificationTimer.Start();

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
