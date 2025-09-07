using System.Windows;
using Microsoft.Extensions.Logging;
using Hardcodet.Wpf.TaskbarNotification;

namespace AutoTrans.Services;

/// <summary>
/// Service quản lý System Tray functionality với Hardcodet.NotifyIcon.Wpf
/// </summary>
public class SystemTrayService : IDisposable
{
    private readonly ILogger<SystemTrayService> _logger;
    private TaskbarIcon? _taskbarIcon;
    private Window? _mainWindow;
    private bool _disposed = false;
    private static bool _firstTimeNotificationShown = false;

    public SystemTrayService(ILogger<SystemTrayService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Initialize system tray với main window reference
    /// </summary>
    public void Initialize(Window mainWindow)
    {
        try
        {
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

        // Menu item: Hiển thị
        var showItem = new System.Windows.Controls.MenuItem
        {
            Header = "Hiển thị"
        };
        showItem.Click += (s, e) => ShowMainWindow();
        contextMenu.Items.Add(showItem);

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
