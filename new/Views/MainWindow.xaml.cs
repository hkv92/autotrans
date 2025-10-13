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
/// │ LAYER 1: Initial Check (MainWindow.Loaded)                  │
/// │ → Check trial expired immediately on load                   │
/// │ → Show TrialExpiredDialog for smooth UX                     │
/// │ → Disable UI if user declines activation                    │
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
/// TRADE-OFF:
/// - UX: User sees app UI before license check (smooth, professional)
/// - Security: 5 layers prevent bypass even without initial gate
/// </summary>

public partial class MainWindow : HandyControl.Controls.Window
{
    private readonly ILogger<MainWindow> _logger;
    private readonly SmartPureHotkeyService _hotkeyService;
    private readonly SystemTrayService _systemTrayService; // RE-ENABLED
    private readonly LicenseService _licenseService;
    private readonly TrialManager _trialManager;
    private readonly HardwareIdService _hardwareIdService;
    private DispatcherTimer? _signalMonitorTimer;
    private DispatcherTimer? _licenseCheckTimer; // [LAYER 3] Periodic license check
    private DispatcherTimer? _uiStateVerificationTimer; // [LAYER 5] UI state integrity check
    private bool _isLicenseValid = true; // Track license state

    public MainWindow(MainViewModel viewModel, ILogger<MainWindow> logger, SmartPureHotkeyService hotkeyService, SystemTrayService systemTrayService, LicenseService licenseService, TrialManager trialManager, HardwareIdService hardwareIdService)
    {
        _logger = logger;
        _hotkeyService = hotkeyService;
        _systemTrayService = systemTrayService; // RE-ENABLED
        _licenseService = licenseService;
        _trialManager = trialManager;
        _hardwareIdService = hardwareIdService;
        InitializeComponent();
        DataContext = viewModel;

        // Initialize hotkeys after window is loaded - RESTORED FROM 7OLD approach
        Loaded += async (s, e) =>
        {
            try
            {
                // [SECURITY LAYER 1] Check license status IMMEDIATELY on load
                await HandleInitialLicenseCheckAsync();

                // Initialize hotkeys - cần window loaded để message pump hoạt động
                if (DataContext is MainViewModel vm)
                {
                    await vm.InitializeHotkeysAsync();
                    _logger.LogInformation("✅ WINDOW LOAD: Hotkeys initialized successfully");
                }

                // Start monitoring for show window signals
                StartSignalMonitoring();

                // Update license status badge
                UpdateStatusButton();

                // [SECURITY LAYER 2] Check license và update UI state
                UpdateUIBasedOnLicense();

                // [SECURITY LAYER 3] Start periodic license check (mỗi 5 phút)
                InitializeLicenseMonitoring();

                // [SECURITY LAYER 5] Start UI state verification (check mỗi 30 giây)
                InitializeUIStateVerification();

                _logger.LogInformation("✅ WINDOW LOAD: MainWindow loaded, multi-layer security initialized");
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
    /// [SECURITY LAYER 1] Handle initial license check on MainWindow load
    /// Shows TrialExpiredDialog if trial expired, allows smooth UX
    /// </summary>
    private async Task HandleInitialLicenseCheckAsync()
    {
        try
        {
            // Check if already activated
            if (_licenseService.IsActivated())
            {
                _logger.LogInformation("✅ INITIAL CHECK: PRO license active");
                return;
            }

            // Check if trial is active
            if (_trialManager.IsTrialActive())
            {
                var remaining = _trialManager.GetRemainingTime();
                _logger.LogInformation("⏰ INITIAL CHECK: Trial active - Remaining: {Hours}h {Minutes}m", 
                    (int)remaining.TotalHours, remaining.Minutes);
                return;
            }

            // Trial expired - Show dialog AFTER MainWindow is visible for smooth UX
            if (_trialManager.IsTrialExpired())
            {
                _logger.LogWarning("❌ INITIAL CHECK: Trial expired - Showing TrialExpiredDialog");

                // Small delay để user thấy app UI trước
                await Task.Delay(300);

                var serviceProvider = (Application.Current as App)?._serviceProvider;
                var loggerFactory = serviceProvider?.GetService(typeof(ILoggerFactory)) as ILoggerFactory;
                var expiredLogger = loggerFactory?.CreateLogger<TrialExpiredDialog>();
                var googleSheetsService = serviceProvider?.GetRequiredService<GoogleSheetsService>();

                var expiredDialog = new TrialExpiredDialog(
                    expiredLogger!,
                    _hardwareIdService,
                    _licenseService,
                    googleSheetsService!,
                    _trialManager)
                {
                    Owner = this
                };

                var result = expiredDialog.ShowDialog();
                
                if (result == true && expiredDialog.ActivatedSuccessfully)
                {
                    // User activated successfully
                    _logger.LogInformation("✅ INITIAL CHECK: User activated successfully");
                    UpdateStatusButton();
                    UpdateUIBasedOnLicense();
                }
                else
                {
                    // User declined - Disable UI but keep window visible
                    _logger.LogWarning("⚠️ INITIAL CHECK: User declined activation - Disabling UI");
                    DisableUI();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ INITIAL CHECK: Error during initial license check");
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
                StatusBadge.Background = new SolidColorBrush(Color.FromRgb(76, 175, 80)); // #4CAF50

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
                StatusBadge.Background = new SolidColorBrush(Color.FromRgb(255, 152, 0)); // #FF9800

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
                    // User đã hủy PRO → Reset badge và restart app
                    _logger.LogInformation("🔄 LICENSE: User reset to trial - Restarting app");
                    UpdateStatusButton();
                    
                    // Restart app
                    System.Windows.Forms.Application.Restart();
                    System.Windows.Application.Current.Shutdown();
                }
            }
            else
            {
                // Show Trial status dialog
                _logger.LogInformation("⏰ LICENSE: Opening Trial Status dialog");

                var trialLogger = loggerFactory?.CreateLogger<TrialStatusDialog>();
                var googleSheetsService = serviceProvider?.GetRequiredService<GoogleSheetsService>();
                var hardwareService = serviceProvider?.GetRequiredService<HardwareIdService>();
                var trialDialog = new TrialStatusDialog(trialLogger!, _trialManager, googleSheetsService!, hardwareService!)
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
                        // Activated successfully - Update badge + UI
                        _logger.LogInformation("✅ LICENSE: Activation successful, updating badge + UI");
                        UpdateStatusButton();
                        UpdateUIBasedOnLicense(); // Re-enable UI if was disabled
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
                Interval = TimeSpan.FromMinutes(5) // Check mỗi 5 phút
            };
            _licenseCheckTimer.Tick += LicenseCheckTimer_Tick;
            _licenseCheckTimer.Start();

            _logger.LogInformation("⏰ LICENSE MONITOR: Periodic check started (interval: 5 minutes)");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ LICENSE MONITOR: Failed to start periodic check");
        }
    }

    /// <summary>
    /// [SECURITY LAYER 3] Periodic license check timer tick
    /// </summary>
    private void LicenseCheckTimer_Tick(object? sender, EventArgs e)
    {
        try
        {
            _logger.LogInformation("⏰ PERIODIC CHECK: Running license validation...");
            UpdateUIBasedOnLicense();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ PERIODIC CHECK: Error during license check");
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
            var isTrialActive = _trialManager?.IsTrialActive() ?? false;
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
            var isTrialActive = _trialManager?.IsTrialActive() ?? false;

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
                DisableUI();
                _logger.LogWarning("⚠️ UI STATE: License invalid - UI disabled with overlay");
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
    /// Disable toàn bộ UI controls và hiện expired window
    /// </summary>
    private void DisableUI()
    {
        try
        {
            MainContent.IsEnabled = false; // Disable tất cả controls trong MainContent

            _logger?.LogWarning("🔒 UI: Disabled due to expired trial");
            
            // Show trial expired window
            ShowTrialExpiredWindow();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "❌ Failed to disable UI");
        }
    }

    /// <summary>
    /// Hiện trial expired window (độc lập với MainWindow)
    /// </summary>
    private void ShowTrialExpiredWindow()
    {
        try
        {
            var app = (App)Application.Current;
            var expiredWindow = app._serviceProvider?.GetService(typeof(TrialExpiredWindow)) as TrialExpiredWindow;
            if (expiredWindow != null)
            {
                expiredWindow.Owner = this;
                var result = expiredWindow.ShowDialog();
                
                if (result == true)
                {
                    // User clicked activate, open activation dialog
                    StatusButton_Click(null!, null!);
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "❌ Failed to show trial expired window");
        }
    }

}
