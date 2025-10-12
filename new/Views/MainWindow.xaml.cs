using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using AutoTrans.ViewModels;
using AutoTrans.Services.Hotkeys;
using AutoTrans.Services;

namespace AutoTrans.Views;

public partial class MainWindow : HandyControl.Controls.Window
{
    private readonly ILogger<MainWindow> _logger;
    private readonly SmartPureHotkeyService _hotkeyService;
    private readonly SystemTrayService _systemTrayService; // RE-ENABLED
    private DispatcherTimer? _signalMonitorTimer;

    public MainWindow(MainViewModel viewModel, ILogger<MainWindow> logger, SmartPureHotkeyService hotkeyService, SystemTrayService systemTrayService)
    {
        _logger = logger;
        _hotkeyService = hotkeyService;
        _systemTrayService = systemTrayService; // RE-ENABLED
        InitializeComponent();
        DataContext = viewModel;

        // Initialize hotkeys after window is loaded - RESTORED FROM 7OLD approach
        Loaded += async (s, e) =>
        {
            try
            {
                // Initialize hotkeys - cần window loaded để message pump hoạt động
                if (DataContext is MainViewModel vm)
                {
                    await vm.InitializeHotkeysAsync();
                    _logger.LogInformation("✅ WINDOW LOAD: Hotkeys initialized successfully");
                }

                // Start monitoring for show window signals
                StartSignalMonitoring();

                _logger.LogInformation("✅ WINDOW LOAD: MainWindow loaded, signal monitoring started");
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
    /// Handle Info button click - Show About dialog
    /// </summary>
    private void InfoButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _logger.LogInformation("ℹ️ INFO: Opening About dialog");

            // Get logger từ DI container cho AboutDialog
            var serviceProvider = (Application.Current as App)?._serviceProvider;
            var loggerFactory = serviceProvider?.GetService(typeof(ILoggerFactory)) as ILoggerFactory;
            var aboutLogger = loggerFactory?.CreateLogger<AboutDialog>();

            var dialog = aboutLogger != null 
                ? new AboutDialog(aboutLogger) { Owner = this }
                : new AboutDialog { Owner = this };

            dialog.ShowDialog();

            _logger.LogInformation("ℹ️ INFO: About dialog closed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ℹ️ INFO: Error opening About dialog");
            System.Windows.MessageBox.Show($"Không thể mở dialog thông tin: {ex.Message}", 
                "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
