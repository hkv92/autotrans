using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using H.NotifyIcon;
using Microsoft.UI.Xaml.Controls;

namespace AutoTrans.Services;

/// <summary>
/// System Tray Service - WinUI 3 version migrated from WPF
/// Uses H.NotifyIcon instead of Hardcodet.NotifyIcon.Wpf
/// </summary>
public class SystemTrayService : IDisposable
{
    private readonly ILogger<SystemTrayService> _logger;
    private readonly SmartPureHotkeyService _hotkeyService;
    private TaskbarIcon? _taskbarIcon;
    private Window? _mainWindow;
    private MenuFlyoutItem? _hotkeyToggleMenuItem;
    private MenuFlyoutItem? _startupToggleMenuItem;
    private bool _disposed = false;
    private bool _initialized = false;
    private static bool _firstTimeNotificationShown = false;

    public SystemTrayService(ILogger<SystemTrayService> logger, SmartPureHotkeyService hotkeyService)
    {
        _logger = logger;
        _hotkeyService = hotkeyService;
    }

    /// <summary>
    /// Initialize system tray with main window reference
    /// </summary>
    public void Initialize(Window mainWindow)
    {
        try
        {
            // Prevent duplicate initialization
            if (_initialized)
            {
                _logger.LogWarning("⚠️ SYSTEM TRAY: Already initialized, skipping duplicate initialization");
                return;
            }

            _mainWindow = mainWindow;

            // Create TaskbarIcon using H.NotifyIcon
            _taskbarIcon = new TaskbarIcon();
            
            // Set icon from assets
            try
            {
                // H.NotifyIcon uses IconSource property - try BitmapImage
                var bitmapImage = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage();
                bitmapImage.UriSource = new Uri("ms-appx:///Assets/Square44x44Logo.png");
                _taskbarIcon.IconSource = bitmapImage;
                _logger.LogInformation("✅ SYSTEM TRAY: Icon loaded from assets");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "⚠️ SYSTEM TRAY: Failed to load icon from assets");
            }

            _taskbarIcon.ToolTipText = "autoTrans - Ứng dụng dịch thuật tự động";

            // Create context menu
            CreateContextMenu();

            // Connect events
            _taskbarIcon.LeftClickCommand = new RelayCommand(ShowMainWindow);
            _taskbarIcon.RightClickCommand = new RelayCommand(() => { /* Context menu will show automatically */ });

            _initialized = true;
            _logger.LogInformation("✅ SYSTEM TRAY: Initialized successfully with H.NotifyIcon");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SYSTEM TRAY: Failed to initialize");
        }
    }

    /// <summary>
    /// Create context menu for system tray
    /// </summary>
    private void CreateContextMenu()
    {
        var contextMenu = new MenuFlyout();

        // Menu item: Toggle hotkeys (with checkbox)
        _hotkeyToggleMenuItem = new MenuFlyoutItem
        {
            Text = "Kích hoạt phím tắt",
            // Note: H.NotifyIcon doesn't support checkable items directly
            // We'll handle this in the click event
        };
        _hotkeyToggleMenuItem.Click += OnHotkeyToggleClick;
        contextMenu.Items.Add(_hotkeyToggleMenuItem);

        // Menu item: Startup with Windows (with checkbox)
        _startupToggleMenuItem = new MenuFlyoutItem
        {
            Text = "Khởi động cùng Windows"
        };
        _startupToggleMenuItem.Click += OnStartupToggleClick;
        contextMenu.Items.Add(_startupToggleMenuItem);

        // Separator
        contextMenu.Items.Add(new MenuFlyoutSeparator());

        // Menu item: Show main window
        var showMenuItem = new MenuFlyoutItem
        {
            Text = "Hiển thị cửa sổ chính"
        };
        showMenuItem.Click += (s, e) => ShowMainWindow();
        contextMenu.Items.Add(showMenuItem);

        // Menu item: Exit
        var exitMenuItem = new MenuFlyoutItem
        {
            Text = "Thoát"
        };
        exitMenuItem.Click += (s, e) => ExitApplication();
        contextMenu.Items.Add(exitMenuItem);

        // Set context menu
        if (_taskbarIcon != null)
        {
            _taskbarIcon.ContextFlyout = contextMenu;
        }

        UpdateMenuItemStates();
    }

    /// <summary>
    /// Update menu item states
    /// </summary>
    private void UpdateMenuItemStates()
    {
        if (_hotkeyToggleMenuItem != null)
        {
            var isEnabled = _hotkeyService.IsInitialized;
            _hotkeyToggleMenuItem.Text = isEnabled ? "✓ Kích hoạt phím tắt" : "Kích hoạt phím tắt";
        }

        if (_startupToggleMenuItem != null)
        {
            var isEnabled = IsStartupEnabled();
            _startupToggleMenuItem.Text = isEnabled ? "✓ Khởi động cùng Windows" : "Khởi động cùng Windows";
        }
    }

    /// <summary>
    /// Handle hotkey toggle click
    /// </summary>
    private async void OnHotkeyToggleClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_hotkeyService.IsInitialized)
            {
                // Disable hotkeys (dispose service)
                _hotkeyService.Dispose();
                _logger.LogInformation("🔧 SYSTEM TRAY: Hotkeys disabled");
            }
            else
            {
                // Enable hotkeys (reinitialize service)
                await _hotkeyService.InitializeAsync();
                _logger.LogInformation("🔧 SYSTEM TRAY: Hotkeys enabled");
            }

            UpdateMenuItemStates();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SYSTEM TRAY: Error toggling hotkeys");
        }
    }

    /// <summary>
    /// Handle startup toggle click
    /// </summary>
    private void OnStartupToggleClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (IsStartupEnabled())
            {
                DisableStartup();
                _logger.LogInformation("🔧 SYSTEM TRAY: Startup disabled");
            }
            else
            {
                EnableStartup();
                _logger.LogInformation("🔧 SYSTEM TRAY: Startup enabled");
            }

            UpdateMenuItemStates();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SYSTEM TRAY: Error toggling startup");
        }
    }

    /// <summary>
    /// Show main window from system tray
    /// </summary>
    public void ShowMainWindow()
    {
        if (_mainWindow == null) return;

        try
        {
            // WinUI 3 doesn't have Dispatcher.Invoke, use DispatcherQueue
            _mainWindow.DispatcherQueue.TryEnqueue(() =>
            {
                _mainWindow.Activate();
                
                // Bring window to front
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(_mainWindow);
                if (hwnd != IntPtr.Zero)
                {
                    // Use Win32 API to bring window to front
                    SetForegroundWindow(hwnd);
                    ShowWindow(hwnd, SW_RESTORE);
                }

                _logger.LogInformation("👁️ SYSTEM TRAY: Main window shown from tray");
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SYSTEM TRAY: Error showing main window");
        }
    }

    /// <summary>
    /// Hide main window to system tray
    /// </summary>
    public void HideMainWindow()
    {
        if (_mainWindow == null) return;

        try
        {
            _mainWindow.DispatcherQueue.TryEnqueue(() =>
            {
                // In WinUI 3, we can't really "hide" the window like WPF
                // Instead, we minimize it and show notification
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(_mainWindow);
                if (hwnd != IntPtr.Zero)
                {
                    ShowWindow(hwnd, SW_MINIMIZE);
                }

                // Show notification first time
                ShowFirstTimeNotification();

                _logger.LogInformation("👁️‍🗨️ SYSTEM TRAY: Main window minimized to tray");
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SYSTEM TRAY: Error hiding main window");
        }
    }

    /// <summary>
    /// Show notification first time when hide to tray
    /// </summary>
    private void ShowFirstTimeNotification()
    {
        if (!_firstTimeNotificationShown && _taskbarIcon != null)
        {
            try
            {
                _taskbarIcon.ShowNotification(
                    "autoTrans",
                    "Ứng dụng đã được ẩn xuống khay hệ thống.\nClick vào icon để hiển thị lại.");
                
                _firstTimeNotificationShown = true;
                _logger.LogInformation("📢 SYSTEM TRAY: First time notification shown");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ SYSTEM TRAY: Error showing notification");
            }
        }
    }

    /// <summary>
    /// Check if startup is enabled
    /// </summary>
    private bool IsStartupEnabled()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", false);
            return key?.GetValue("autoTrans") != null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SYSTEM TRAY: Error checking startup status");
            return false;
        }
    }

    /// <summary>
    /// Enable startup with Windows
    /// </summary>
    private void EnableStartup()
    {
        try
        {
            var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
            if (string.IsNullOrEmpty(exePath)) return;

            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
            key?.SetValue("autoTrans", exePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SYSTEM TRAY: Failed to enable startup");
            throw;
        }
    }

    /// <summary>
    /// Disable startup with Windows
    /// </summary>
    private void DisableStartup()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
            key?.DeleteValue("autoTrans", false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SYSTEM TRAY: Failed to disable startup");
            throw;
        }
    }

    /// <summary>
    /// Exit application completely
    /// </summary>
    private void ExitApplication()
    {
        _logger.LogInformation("🚪 SYSTEM TRAY: Exit requested from tray menu");

        try
        {
            Application.Current.Exit();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SYSTEM TRAY: Error exiting application");
        }
    }

    /// <summary>
    /// Check if system tray is available
    /// </summary>
    public bool IsAvailable => _taskbarIcon != null && _initialized;

    // Win32 API imports for window management
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    private const int SW_RESTORE = 9;
    private const int SW_MINIMIZE = 6;

    public void Dispose()
    {
        if (!_disposed)
        {
            _taskbarIcon?.Dispose();
            _disposed = true;
            _logger.LogInformation("🗑️ SYSTEM TRAY: SystemTrayService disposed");
        }
    }
}

/// <summary>
/// Simple relay command for H.NotifyIcon
/// </summary>
public class RelayCommand : System.Windows.Input.ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

    public void Execute(object? parameter) => _execute();

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
