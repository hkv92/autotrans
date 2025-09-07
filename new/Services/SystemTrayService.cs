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
    private System.Windows.Controls.Button? _hotkeyToggleButton;
    private System.Windows.Controls.Button? _startupToggleButton;
    private bool _disposed = false;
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
    /// Tạo context menu cho system tray - dùng Button thay vì MenuItem để hoàn toàn phẳng
    /// </summary>
    private void CreateContextMenu()
    {
        var contextMenu = new System.Windows.Controls.ContextMenu();

        // Set style cho ContextMenu để loại bỏ background/border mặc định
        contextMenu.Background = System.Windows.Media.Brushes.White;
        contextMenu.BorderBrush = System.Windows.Media.Brushes.Gray;
        contextMenu.BorderThickness = new System.Windows.Thickness(1);
        contextMenu.Padding = new System.Windows.Thickness(0);
        contextMenu.Margin = new System.Windows.Thickness(0);

        // Thử set custom template cho ContextMenu
        contextMenu.Template = CreateFlatContextMenuTemplate();

        // Tạo Button trực tiếp thay vì MenuItem (hoàn toàn phẳng)

        // Button: Kích hoạt phím tắt
        _hotkeyToggleButton = new System.Windows.Controls.Button
        {
            Content = _hotkeyService.AreHotkeysEnabled ? "✓ Kích hoạt phím tắt" : "Kích hoạt phím tắt",
            Style = CreateFlatButtonStyle(),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch,
            HorizontalContentAlignment = System.Windows.HorizontalAlignment.Left
        };
        _hotkeyToggleButton.Click += OnHotkeyToggleClick;

        // Button: Khởi động cùng Windows
        _startupToggleButton = new System.Windows.Controls.Button
        {
            Content = IsStartupEnabled() ? "✓ Khởi động cùng Windows" : "Khởi động cùng Windows",
            Style = CreateFlatButtonStyle(),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch,
            HorizontalContentAlignment = System.Windows.HorizontalAlignment.Left
        };
        _startupToggleButton.Click += OnStartupToggleClick;

        // Button: Thoát (vẫn dùng button)
        var exitButton = new System.Windows.Controls.Button
        {
            Content = "Thoát",
            Style = CreateFlatButtonStyle(),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch,
            HorizontalContentAlignment = System.Windows.HorizontalAlignment.Left
        };
        exitButton.Click += (s, e) => ExitApplication();

        // DEBUG: Thêm debug info để kiểm tra structure
        _logger.LogInformation($"🔍 DEBUG: ContextMenu Background = {contextMenu.Background}");
        _logger.LogInformation($"🔍 DEBUG: ContextMenu BorderBrush = {contextMenu.BorderBrush}");
        _logger.LogInformation($"🔍 DEBUG: ContextMenu Padding = {contextMenu.Padding}");

        // Đặt từng Button trực tiếp vào ContextMenu.Items (bypass MenuItem hoàn toàn)
        contextMenu.Items.Add(_hotkeyToggleButton);
        contextMenu.Items.Add(_startupToggleButton);
        contextMenu.Items.Add(exitButton);

        // DEBUG: Log số lượng items
        _logger.LogInformation($"🔍 DEBUG: ContextMenu có {contextMenu.Items.Count} items");

        _taskbarIcon!.ContextMenu = contextMenu;
    }

    /// <summary>
    /// Tạo flat style cho Button - hoàn toàn phẳng không có cột icon
    /// </summary>
    private System.Windows.Style CreateFlatButtonStyle()
    {
        var style = new System.Windows.Style(typeof(System.Windows.Controls.Button));

        // Thiết lập properties cơ bản
        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.Button.BackgroundProperty, System.Windows.Media.Brushes.Transparent));
        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.Button.BorderThicknessProperty, new System.Windows.Thickness(0)));
        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.Button.PaddingProperty, new System.Windows.Thickness(8, 6, 8, 6)));
        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.Button.MarginProperty, new System.Windows.Thickness(0)));
        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.Button.MinHeightProperty, 22.0));
        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.Button.CursorProperty, System.Windows.Input.Cursors.Hand));

        // Template đơn giản cho Button
        var template = new System.Windows.Controls.ControlTemplate(typeof(System.Windows.Controls.Button));

        var border = new System.Windows.FrameworkElementFactory(typeof(System.Windows.Controls.Border));
        border.Name = "border";
        border.SetValue(System.Windows.Controls.Border.BackgroundProperty,
            new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
        border.SetValue(System.Windows.Controls.Border.BorderBrushProperty,
            new System.Windows.Data.Binding("BorderBrush") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
        border.SetValue(System.Windows.Controls.Border.BorderThicknessProperty,
            new System.Windows.Data.Binding("BorderThickness") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
        border.SetValue(System.Windows.Controls.Border.PaddingProperty,
            new System.Windows.Data.Binding("Padding") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });

        var contentPresenter = new System.Windows.FrameworkElementFactory(typeof(System.Windows.Controls.ContentPresenter));
        contentPresenter.SetValue(System.Windows.Controls.ContentPresenter.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Left);
        contentPresenter.SetValue(System.Windows.Controls.ContentPresenter.VerticalAlignmentProperty, System.Windows.VerticalAlignment.Center);
        contentPresenter.SetValue(System.Windows.Controls.ContentPresenter.ContentProperty,
            new System.Windows.Data.Binding("Content") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });

        border.AppendChild(contentPresenter);
        template.VisualTree = border;

        // Trigger cho hover effect
        var mouseOverTrigger = new System.Windows.Trigger();
        mouseOverTrigger.Property = System.Windows.Controls.Button.IsMouseOverProperty;
        mouseOverTrigger.Value = true;
        mouseOverTrigger.Setters.Add(new System.Windows.Setter(System.Windows.Controls.Border.BackgroundProperty,
            new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(61, 38, 160, 218)), "border"));
        template.Triggers.Add(mouseOverTrigger);

        // Trigger cho pressed effect
        var pressedTrigger = new System.Windows.Trigger();
        pressedTrigger.Property = System.Windows.Controls.Button.IsPressedProperty;
        pressedTrigger.Value = true;
        pressedTrigger.Setters.Add(new System.Windows.Setter(System.Windows.Controls.Border.BackgroundProperty,
            new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(80, 38, 160, 218)), "border"));
        template.Triggers.Add(pressedTrigger);

        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.Button.TemplateProperty, template));

        return style;
    }

    /// <summary>
    /// Tạo custom template cho ContextMenu để loại bỏ hoàn toàn background mặc định
    /// </summary>
    private System.Windows.Controls.ControlTemplate CreateFlatContextMenuTemplate()
    {
        var template = new System.Windows.Controls.ControlTemplate(typeof(System.Windows.Controls.ContextMenu));

        // Border đơn giản không có background phức tạp
        var border = new System.Windows.FrameworkElementFactory(typeof(System.Windows.Controls.Border));
        border.SetValue(System.Windows.Controls.Border.BackgroundProperty, System.Windows.Media.Brushes.White);
        border.SetValue(System.Windows.Controls.Border.BorderBrushProperty, System.Windows.Media.Brushes.Gray);
        border.SetValue(System.Windows.Controls.Border.BorderThicknessProperty, new System.Windows.Thickness(1));
        border.SetValue(System.Windows.Controls.Border.PaddingProperty, new System.Windows.Thickness(0));

        // ItemsPresenter để hiển thị items
        var itemsPresenter = new System.Windows.FrameworkElementFactory(typeof(System.Windows.Controls.ItemsPresenter));
        itemsPresenter.SetValue(System.Windows.Controls.ItemsPresenter.MarginProperty, new System.Windows.Thickness(0));

        border.AppendChild(itemsPresenter);
        template.VisualTree = border;

        return template;
    }

    /// <summary>
    /// Tạo flat style cho CheckBox - checkbox thật với style phẳng
    /// </summary>
    private System.Windows.Style CreateFlatCheckBoxStyle()
    {
        var style = new System.Windows.Style(typeof(System.Windows.Controls.CheckBox));

        // Thiết lập properties cơ bản
        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.CheckBox.BackgroundProperty, System.Windows.Media.Brushes.Transparent));
        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.CheckBox.BorderThicknessProperty, new System.Windows.Thickness(0)));
        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.CheckBox.PaddingProperty, new System.Windows.Thickness(8, 6, 8, 6)));
        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.CheckBox.MarginProperty, new System.Windows.Thickness(0)));
        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.CheckBox.MinHeightProperty, 22.0));
        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.CheckBox.CursorProperty, System.Windows.Input.Cursors.Hand));

        // Template đơn giản cho CheckBox
        var template = new System.Windows.Controls.ControlTemplate(typeof(System.Windows.Controls.CheckBox));

        var border = new System.Windows.FrameworkElementFactory(typeof(System.Windows.Controls.Border));
        border.Name = "border";
        border.SetValue(System.Windows.Controls.Border.BackgroundProperty,
            new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
        border.SetValue(System.Windows.Controls.Border.BorderBrushProperty,
            new System.Windows.Data.Binding("BorderBrush") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
        border.SetValue(System.Windows.Controls.Border.BorderThicknessProperty,
            new System.Windows.Data.Binding("BorderThickness") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
        border.SetValue(System.Windows.Controls.Border.PaddingProperty,
            new System.Windows.Data.Binding("Padding") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });

        // StackPanel horizontal để chứa checkbox và text
        var stackPanel = new System.Windows.FrameworkElementFactory(typeof(System.Windows.Controls.StackPanel));
        stackPanel.SetValue(System.Windows.Controls.StackPanel.OrientationProperty, System.Windows.Controls.Orientation.Horizontal);

        // CheckBox visual (ô vuông)
        var checkBoxBorder = new System.Windows.FrameworkElementFactory(typeof(System.Windows.Controls.Border));
        checkBoxBorder.Name = "checkBoxBorder";
        checkBoxBorder.SetValue(System.Windows.Controls.Border.WidthProperty, 16.0);
        checkBoxBorder.SetValue(System.Windows.Controls.Border.HeightProperty, 16.0);
        checkBoxBorder.SetValue(System.Windows.Controls.Border.BorderBrushProperty, System.Windows.Media.Brushes.Gray);
        checkBoxBorder.SetValue(System.Windows.Controls.Border.BorderThicknessProperty, new System.Windows.Thickness(1));
        checkBoxBorder.SetValue(System.Windows.Controls.Border.BackgroundProperty, System.Windows.Media.Brushes.White);
        checkBoxBorder.SetValue(System.Windows.FrameworkElement.MarginProperty, new System.Windows.Thickness(0, 0, 8, 0));
        checkBoxBorder.SetValue(System.Windows.FrameworkElement.VerticalAlignmentProperty, System.Windows.VerticalAlignment.Center);

        // Checkmark (✓)
        var checkMark = new System.Windows.FrameworkElementFactory(typeof(System.Windows.Controls.TextBlock));
        checkMark.Name = "checkMark";
        checkMark.SetValue(System.Windows.Controls.TextBlock.TextProperty, "✓");
        checkMark.SetValue(System.Windows.Controls.TextBlock.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
        checkMark.SetValue(System.Windows.Controls.TextBlock.VerticalAlignmentProperty, System.Windows.VerticalAlignment.Center);
        checkMark.SetValue(System.Windows.Controls.TextBlock.ForegroundProperty, System.Windows.Media.Brushes.Green);
        checkMark.SetValue(System.Windows.Controls.TextBlock.FontSizeProperty, 12.0);
        checkMark.SetValue(System.Windows.UIElement.VisibilityProperty, System.Windows.Visibility.Collapsed);
        checkBoxBorder.AppendChild(checkMark);

        // Content text
        var contentPresenter = new System.Windows.FrameworkElementFactory(typeof(System.Windows.Controls.ContentPresenter));
        contentPresenter.SetValue(System.Windows.Controls.ContentPresenter.VerticalAlignmentProperty, System.Windows.VerticalAlignment.Center);
        contentPresenter.SetValue(System.Windows.Controls.ContentPresenter.ContentProperty,
            new System.Windows.Data.Binding("Content") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });

        stackPanel.AppendChild(checkBoxBorder);
        stackPanel.AppendChild(contentPresenter);
        border.AppendChild(stackPanel);
        template.VisualTree = border;

        // Trigger cho checked state
        var checkedTrigger = new System.Windows.Trigger();
        checkedTrigger.Property = System.Windows.Controls.CheckBox.IsCheckedProperty;
        checkedTrigger.Value = true;
        checkedTrigger.Setters.Add(new System.Windows.Setter(System.Windows.UIElement.VisibilityProperty,
            System.Windows.Visibility.Visible, "checkMark"));
        template.Triggers.Add(checkedTrigger);

        // Trigger cho hover effect
        var mouseOverTrigger = new System.Windows.Trigger();
        mouseOverTrigger.Property = System.Windows.Controls.CheckBox.IsMouseOverProperty;
        mouseOverTrigger.Value = true;
        mouseOverTrigger.Setters.Add(new System.Windows.Setter(System.Windows.Controls.Border.BackgroundProperty,
            new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(61, 38, 160, 218)), "border"));
        template.Triggers.Add(mouseOverTrigger);

        style.Setters.Add(new System.Windows.Setter(System.Windows.Controls.CheckBox.TemplateProperty, template));

        return style;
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
        if (_hotkeyToggleCheckBox == null) return;

        try
        {
            // Toggle state dựa trên checkbox state
            bool isChecked = _hotkeyToggleCheckBox.IsChecked == true;

            if (isChecked)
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
            // Revert checkbox nếu có lỗi
            _hotkeyToggleCheckBox.IsChecked = !_hotkeyToggleCheckBox.IsChecked;
        }
    }

    /// <summary>
    /// Handle toggle startup menu click
    /// </summary>
    private void OnStartupToggleClick(object sender, System.Windows.RoutedEventArgs e)
    {
        if (_startupToggleCheckBox == null) return;

        try
        {
            // Toggle state dựa trên checkbox state
            bool isChecked = _startupToggleCheckBox.IsChecked == true;

            if (isChecked)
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
            _startupToggleCheckBox.IsChecked = !_startupToggleCheckBox.IsChecked;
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
