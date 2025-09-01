using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace AutoTrans;

/// <summary>
/// Lightweight shortcut input dialog với giao diện giống 100% 2old
/// Includes Windows API rounded corners và drag functionality
/// </summary>
public partial class ShortcutInputDialog : Window
{
    // ShortcutCaptureEngine - Tối ưu RAM và UX
    private readonly HashSet<Key> _currentlyPressed = new();  // Keys đang được ấn
    private readonly List<string> _orderedKeys = new();       // Thứ tự hiển thị
    private readonly Dictionary<Key, int> _sessionCount = new(); // Đếm trong session
    private bool _isCapturing = false;

    // Windows API for rounded corners
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;
    
    public string? Result { get; private set; }
    public string CurrentShortcut { get; private set; } = "Nhấn phím tắt...";
    
    public ShortcutInputDialog(string currentShortcut = "")
    {
        InitializeComponent();

        if (!string.IsNullOrEmpty(currentShortcut))
        {
            CurrentShortcut = currentShortcut;
            ShortcutTextBox.Text = currentShortcut;
        }
        
        // Start capturing immediately
        Loaded += (s, e) =>
        {
            ShortcutTextBox.Focus();
            StartCapture();
            ApplyRoundedCorners();
        };

        // Handle key events
        KeyDown += OnKeyDown;
        KeyUp += OnKeyUp;

        // Handle focus lost
        Deactivated += (s, e) => StopCapture();

        // Enable drag from anywhere
        MouseDown += (s, e) =>
        {
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        };
    }

    private void ApplyRoundedCorners()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                var preference = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
            }
        }
        catch
        {
            // Fallback to CSS rounded corners if Windows API fails
        }
    }

    private void StartCapture()
    {
        _isCapturing = true;
        _currentlyPressed.Clear();
        _orderedKeys.Clear();
        _sessionCount.Clear();
        CurrentShortcut = "";
        UpdateDisplay();
    }
    
    private void StopCapture()
    {
        _isCapturing = false;

        if (_orderedKeys.Count > 0)
        {
            Result = string.Join("+", _orderedKeys);
            CurrentShortcut = Result;
        }
        else
        {
            CurrentShortcut = "Nhấn phím tắt...";
        }

        UpdateDisplay();
    }
    
    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (!_isCapturing) return;

        e.Handled = true;

        // Handle special keys
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
            return;
        }

        if (e.Key == Key.Delete || e.Key == Key.Back)
        {
            ClearShortcut();
            return;
        }

        // Process key combination
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        // Skip UI keys that shouldn't be part of shortcuts
        if (IsUIKey(key))
        {
            return;
        }

        // NEW ENGINE: Real-time capture với double-press support
        ProcessKeyPress(key);
    }
    
    private void OnKeyUp(object sender, KeyEventArgs e)
    {
        if (!_isCapturing) return;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        _currentlyPressed.Remove(key);

        // Smart completion: Hoàn thành khi thả hết tay
        if (_currentlyPressed.Count == 0 && _orderedKeys.Count > 0)
        {
            StopCapture();
        }
    }
    
    private void ClearShortcut()
    {
        _currentlyPressed.Clear();
        _orderedKeys.Clear();
        _sessionCount.Clear();
        CurrentShortcut = "";
        UpdateDisplay();
    }
    
    private void UpdateDisplay()
    {
        if (_orderedKeys.Count > 0)
        {
            CurrentShortcut = string.Join("+", _orderedKeys);
        }
        else
        {
            CurrentShortcut = _isCapturing ? "Nhấn phím..." : "Nhấn phím tắt...";
        }

        ShortcutTextBox.Text = CurrentShortcut;
    }

    /// <summary>
    /// Core engine: Xử lý key press với real-time display và double-press detection
    /// </summary>
    private void ProcessKeyPress(Key key)
    {
        // Track key đang được ấn
        _currentlyPressed.Add(key);

        // Đếm số lần ấn trong session (cho double-press)
        _sessionCount[key] = _sessionCount.GetValueOrDefault(key, 0) + 1;
        int pressCount = _sessionCount[key];

        var keyName = GetKeyDisplayName(key);
        if (string.IsNullOrEmpty(keyName)) return;

        // Double-press detection cho modifier keys
        if (IsModifierKey(key) && pressCount >= 2)
        {
            // Thêm key lần 2 cho double-press (Ctrl+Ctrl)
            _orderedKeys.Add(keyName);
        }
        else
        {
            // Thêm key bình thường (luôn add để có real-time display)
            _orderedKeys.Add(keyName);
        }

        // Real-time update display
        UpdateDisplay();
    }

    /// <summary>
    /// Kiểm tra có phải modifier key không (hỗ trợ double-press)
    /// </summary>
    private bool IsModifierKey(Key key)
    {
        return key == Key.LeftCtrl || key == Key.RightCtrl ||
               key == Key.LeftShift || key == Key.RightShift ||
               key == Key.LeftAlt || key == Key.RightAlt ||
               key == Key.LWin || key == Key.RWin;
    }

    private bool IsUIKey(Key key)
    {
        // Keys that have UI functions and shouldn't be part of shortcuts
        return key switch
        {
            Key.Enter => true,      // OK button
            Key.Escape => true,     // Cancel
            Key.Delete => true,     // Clear shortcut
            Key.Back => true,       // Clear shortcut
            Key.Tab => true,        // Focus navigation
            _ => false
        };
    }

    private bool ValidateShortcut()
    {
        // Must have at least one modifier + one key
        var hasModifier = _orderedKeys.Any(k => k is "Ctrl" or "Shift" or "Alt" or "Win");
        var hasMainKey = _orderedKeys.Any(k => k is not ("Ctrl" or "Shift" or "Alt" or "Win"));

        return hasModifier && hasMainKey && _orderedKeys.Count >= 2;
    }

    private string GetKeyDisplayName(Key key)
    {
        return key switch
        {
            // Modifier keys
            Key.LeftCtrl or Key.RightCtrl => "Ctrl",
            Key.LeftShift or Key.RightShift => "Shift",
            Key.LeftAlt or Key.RightAlt => "Alt",
            Key.LWin or Key.RWin => "Win",

            // Function keys F1-F12
            Key.F1 => "F1", Key.F2 => "F2", Key.F3 => "F3", Key.F4 => "F4",
            Key.F5 => "F5", Key.F6 => "F6", Key.F7 => "F7", Key.F8 => "F8",
            Key.F9 => "F9", Key.F10 => "F10", Key.F11 => "F11", Key.F12 => "F12",

            // Special keys
            Key.Space => "Space",
            Key.Tab => "Tab",
            Key.Enter => "Enter",
            Key.Escape => "Esc",
            Key.Back => "Backspace",
            Key.Delete => "Delete",
            Key.Insert => "Insert",
            Key.Home => "Home",
            Key.End => "End",
            Key.PageUp => "PageUp",
            Key.PageDown => "PageDown",

            // Arrow keys
            Key.Up => "Up",
            Key.Down => "Down",
            Key.Left => "Left",
            Key.Right => "Right",

            // Numpad keys (VK_96-VK_105)
            Key.NumPad0 => "Num0", Key.NumPad1 => "Num1", Key.NumPad2 => "Num2",
            Key.NumPad3 => "Num3", Key.NumPad4 => "Num4", Key.NumPad5 => "Num5",
            Key.NumPad6 => "Num6", Key.NumPad7 => "Num7", Key.NumPad8 => "Num8",
            Key.NumPad9 => "Num9",

            // Numpad operators
            Key.Add => "Num+",
            Key.Subtract => "Num-",
            Key.Multiply => "Num*",
            Key.Divide => "Num/",
            Key.Decimal => "Num.",

            // Number keys (0-9)
            Key.D0 => "0", Key.D1 => "1", Key.D2 => "2", Key.D3 => "3", Key.D4 => "4",
            Key.D5 => "5", Key.D6 => "6", Key.D7 => "7", Key.D8 => "8", Key.D9 => "9",

            // Letter keys (A-Z)
            Key.A => "A", Key.B => "B", Key.C => "C", Key.D => "D", Key.E => "E",
            Key.F => "F", Key.G => "G", Key.H => "H", Key.I => "I", Key.J => "J",
            Key.K => "K", Key.L => "L", Key.M => "M", Key.N => "N", Key.O => "O",
            Key.P => "P", Key.Q => "Q", Key.R => "R", Key.S => "S", Key.T => "T",
            Key.U => "U", Key.V => "V", Key.W => "W", Key.X => "X", Key.Y => "Y",
            Key.Z => "Z",

            // Special characters (common VK codes)
            Key.OemSemicolon => ";",      // VK_186
            Key.OemPlus => "=",           // VK_187
            Key.OemComma => ",",          // VK_188
            Key.OemMinus => "-",          // VK_189
            Key.OemPeriod => ".",         // VK_190
            Key.OemQuestion => "/",       // VK_191
            Key.OemTilde => "`",          // VK_192
            Key.OemOpenBrackets => "[",   // VK_219
            Key.OemPipe => "\\",          // VK_220
            Key.OemCloseBrackets => "]",  // VK_221
            Key.OemQuotes => "'",         // VK_222

            // Fallback for unknown keys
            _ => key.ToString()
        };
    }
    
    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        if (_orderedKeys.Count > 0 && ValidateShortcut())
        {
            Result = string.Join("+", _orderedKeys);
            DialogResult = true;
        }
        else
        {
            // Show validation message
            if (_orderedKeys.Count == 0)
            {
                MessageBox.Show("Vui lòng nhấn phím tắt!", "Thông báo",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else if (!ValidateShortcut())
            {
                MessageBox.Show("Phím tắt phải có ít nhất 1 modifier (Ctrl/Shift/Alt/Win) + 1 phím khác!",
                    "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            return; // Don't close dialog
        }
        Close();
    }
    
    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
