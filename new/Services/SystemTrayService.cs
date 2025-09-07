using System.Windows;
using Microsoft.Extensions.Logging;
using Hardcodet.Wpf.TaskbarNotification;
using AutoTrans.Services.Hotkeys;

namespace AutoTrans.Services;

/// <summary>
/// Service quản lý System Tray functionality với Hardcodet.NotifyIcon.Wpf
/// </summary>
public class SystemTrayService : IDisposable
{
    private readonly ILogger<SystemTrayService> _logger;
    private readonly SmartPureHotkeyService _hotkeyService;
    private TaskbarIcon? _taskbarIcon;
    private Window? _mainWindow;
    private System.Windows.Controls.MenuItem? _hotkeyToggleMenuItem;
    private System.Windows.Controls.MenuItem? _startupToggleMenuItem;
    private bool _disposed = false;
    private bool _initialized = false; // Prevent duplicate initialization
    private static bool _firstTimeNotificationShown = false;

    public SystemTrayService(ILogger<SystemTrayService> logger, SmartPureHotkeyService hotkeyService)
    {
        _logger = logger;
        _hotkeyService = hotkeyService;
    }

    /// <summary>
    /// Initialize system tray với main window reference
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

            // Tạo TaskbarIcon
            _taskbarIcon = new TaskbarIcon();
            
            // Set icon từ resources - sử dụng pack URI
            try
            {
                var iconUri = new Uri("pack://application:,,,/icon/autotrans.ico");
                _taskbarIcon.IconSource = new System.Windows.Media.Imaging.BitmapImage(iconUri);
                _logger.LogInformation("✅ SYSTEM TRAY: Icon loaded from pack URI");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "⚠️ SYSTEM TRAY: Failed to load icon from pack URI, trying file path");

                // Fallback: thử load từ file path
                var iconPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icon", "autotrans.ico");
                if (System.IO.File.Exists(iconPath))
                {
                    _taskbarIcon.IconSource = new System.Windows.Media.Imaging.BitmapImage(new Uri(iconPath, UriKind.Absolute));
                    _logger.LogInformation("✅ SYSTEM TRAY: Icon loaded from file path");
                }
                else
                {
                    _logger.LogError("❌ SYSTEM TRAY: Icon file not found at {IconPath}", iconPath);
                }
            }

            _taskbarIcon.ToolTipText = "autoTrans - Ứng dụng dịch thuật tự động";

            // Tạo context menu
            CreateContextMenu();

            // Connect events
            _taskbarIcon.TrayLeftMouseUp += (s, e) => ShowMainWindow();
            _taskbarIcon.TrayRightMouseUp += (s, e) => { /* Context menu sẽ tự động hiển thị */ };

            _initialized = true; // Mark as initialized
            _logger.LogInformation("✅ SYSTEM TRAY: Initialized successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SYSTEM TRAY: Failed to initialize");
        }
    }

    /// <summary>
    /// Tạo context menu cho system tray
    /// </summary>
    private void CreateContextMenu()
    {
        var contextMenu = new System.Windows.Controls.ContextMenu();

        // Menu item: Kích hoạt phím tắt (với checkbox)
        _hotkeyToggleMenuItem = new System.Windows.Controls.MenuItem
        {
            Header = "Kích hoạt phím tắt",
            IsCheckable = true,
            IsChecked = _hotkeyService.AreHotkeysEnabled // Sync với trạng thái thực tế
        };
        _hotkeyToggleMenuItem.Click += OnHotkeyToggleClick;
        contextMenu.Items.Add(_hotkeyToggleMenuItem);

        // Menu item: Khởi động cùng Windows (với checkbox)
        _startupToggleMenuItem = new System.Windows.Controls.MenuItem
        {
            Header = "Khởi động cùng Windows",
            IsCheckable = true,
            IsChecked = IsStartupEnabled() // Check trạng thái hiện tại
        };
        _startupToggleMenuItem.Click += OnStartupToggleClick;
        contextMenu.Items.Add(_startupToggleMenuItem);

        // Separator
        contextMenu.Items.Add(new System.Windows.Controls.Separator());

        // Menu item: Thoát
        var exitItem = new System.Windows.Controls.MenuItem
        {
            Header = "Thoát"
        };
        exitItem.Click += (s, e) => ExitApplication();
        contextMenu.Items.Add(exitItem);

        _taskbarIcon!.ContextMenu = contextMenu;
    }



    /// <summary>
    /// Show main window từ system tray
    /// </summary>
    public void ShowMainWindow()
    {
        if (_mainWindow == null) return;

        Application.Current.Dispatcher.Invoke(() =>
        {
            _mainWindow.Show();
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
            _mainWindow.Topmost = true;
            _mainWindow.Topmost = false;

            _logger.LogInformation("👁️ SYSTEM TRAY: Main window shown from tray");
        });
    }

    /// <summary>
    /// Hide main window xuống system tray
    /// </summary>
    public void HideMainWindow()
    {
        if (_mainWindow == null) return;

        Application.Current.Dispatcher.Invoke(() =>
        {
            _mainWindow.Hide();

            // Show notification lần đầu
            ShowFirstTimeNotification();

            _logger.LogInformation("👁️‍🗨️ SYSTEM TRAY: Main window hidden to tray");
        });
    }

    /// <summary>
    /// Show notification lần đầu khi hide to tray
    /// </summary>
    private void ShowFirstTimeNotification()
    {
        if (!_firstTimeNotificationShown && _taskbarIcon != null)
        {
            _taskbarIcon.ShowBalloonTip("autoTrans", 
                "Ứng dụng đã được ẩn xuống khay hệ thống.\nClick vào icon để hiển thị lại.", 
                Hardcodet.Wpf.TaskbarNotification.BalloonIcon.Info);
            
            _firstTimeNotificationShown = true;
        }
    }

    /// <summary>
    /// Handle toggle hotkey menu click
    /// </summary>
    private async void OnHotkeyToggleClick(object sender, System.Windows.RoutedEventArgs e)
    {
        if (_hotkeyToggleMenuItem == null) return;

        bool isEnabled = _hotkeyToggleMenuItem.IsChecked;

        try
        {
            if (isEnabled)
            {
                // Bật phím tắt
                await _hotkeyService.EnableHotkeysAsync();
                _logger.LogInformation("✅ SYSTEM TRAY: Hotkeys enabled from tray menu");
            }
            else
            {
                // Tắt phím tắt
                await _hotkeyService.DisableHotkeysAsync();
                _logger.LogInformation("🚫 SYSTEM TRAY: Hotkeys disabled from tray menu");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SYSTEM TRAY: Failed to toggle hotkeys");
        }
    }

    /// <summary>
    /// Handle toggle startup menu click
    /// </summary>
    private void OnStartupToggleClick(object sender, System.Windows.RoutedEventArgs e)
    {
        if (_startupToggleMenuItem == null) return;

        bool isEnabled = _startupToggleMenuItem.IsChecked;

        try
        {
            if (isEnabled)
            {
                // Bật khởi động cùng Windows
                EnableStartup();
                _logger.LogInformation("✅ SYSTEM TRAY: Startup enabled from tray menu");
            }
            else
            {
                // Tắt khởi động cùng Windows
                DisableStartup();
                _logger.LogInformation("🚫 SYSTEM TRAY: Startup disabled from tray menu");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SYSTEM TRAY: Failed to toggle startup");
            // Revert checkbox nếu có lỗi
            _startupToggleMenuItem.IsChecked = !isEnabled;
        }
    }

    /// <summary>
    /// Kiểm tra xem startup có được bật không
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
            _logger.LogError(ex, "❌ SYSTEM TRAY: Failed to check startup status");
            return false;
        }
    }

    /// <summary>
    /// Bật khởi động cùng Windows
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
    /// Tắt khởi động cùng Windows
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
    /// Exit application hoàn toàn
    /// </summary>
    private void ExitApplication()
    {
        _logger.LogInformation("🚪 SYSTEM TRAY: Exit requested from tray menu");

        Application.Current.Dispatcher.Invoke(() =>
        {
            Application.Current.Shutdown();
        });
    }

    /// <summary>
    /// Check if system tray is available
    /// </summary>
    public bool IsAvailable => _taskbarIcon != null;

    /// <summary>
    /// Dispose resources
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _taskbarIcon?.Dispose();
            _disposed = true;
            
            _logger.LogInformation("🗑️ SYSTEM TRAY: Disposed");
        }
    }
}
