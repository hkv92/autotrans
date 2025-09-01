using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Extensions.Logging;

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

    // Double-press timing detection (học từ 2old)
    private readonly Dictionary<Key, DateTime> _lastKeyPressTime = new();
    private readonly Dictionary<Key, DateTime> _lastKeyReleaseTime = new(); // Track KeyUp
    private readonly TimeSpan _doublePressTimeout = TimeSpan.FromMilliseconds(500);

    // Logger để debug - tạo đơn giản
    private readonly ILogger _logger;

    // Windows API for rounded corners
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;
    
    public string? Result { get; private set; }
    public string CurrentShortcut { get; private set; } = "Nhấn phím tắt...";
    
    public ShortcutInputDialog(string currentShortcut = "", ILogger<ShortcutInputDialog>? logger = null)
    {
        InitializeComponent();

        // Sử dụng logger từ DI hoặc tạo fallback
        _logger = logger ?? LoggerFactory.Create(builder =>
            builder.AddConsole().SetMinimumLevel(LogLevel.Information)).CreateLogger<ShortcutInputDialog>();

        _logger.LogInformation("🎯 SHORTCUT DIALOG: Khởi tạo với shortcut hiện tại: '{CurrentShortcut}'", currentShortcut);

        if (!string.IsNullOrEmpty(currentShortcut))
        {
            CurrentShortcut = currentShortcut;
            ShortcutTextBox.Text = currentShortcut;

            // Parse shortcut hiện tại vào _orderedKeys để có thể edit
            var keys = currentShortcut.Split('+');
            _orderedKeys.AddRange(keys);
            _logger.LogInformation("🎯 SHORTCUT DIALOG: Parse shortcut hiện tại: [{Keys}]", string.Join(", ", keys));
        }
        
        // Start capturing immediately
        Loaded += (s, e) =>
        {
            ShortcutTextBox.Focus();
            StartCapture();
            ApplyRoundedCorners();

            // Chỉ update display nếu chưa có shortcut từ constructor
            if (_orderedKeys.Count == 0)
            {
                UpdateDisplay();
            }
            else
            {
                _logger.LogInformation("🎯 LOADED: Giữ nguyên shortcut từ constructor: '{Shortcut}'", CurrentShortcut);
            }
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
        _sessionCount.Clear();
        _lastKeyPressTime.Clear(); // Reset timing

        // KHÔNG clear _orderedKeys và CurrentShortcut nếu đã có từ constructor
        if (_orderedKeys.Count == 0)
        {
            CurrentShortcut = "";
            UpdateDisplay();
            _logger.LogInformation("🎯 START CAPTURE: Bắt đầu capture mới");
        }
        else
        {
            _logger.LogInformation("🎯 START CAPTURE: Giữ nguyên shortcut hiện tại: '{Shortcut}'", CurrentShortcut);
        }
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
        if (!_isCapturing)
        {
            _logger.LogDebug("🔍 KEY DOWN: Không capture, bỏ qua key {Key}", e.Key);
            return;
        }

        e.Handled = true;
        _logger.LogInformation("🔍 KEY DOWN: Nhận key {Key} (SystemKey: {SystemKey})", e.Key, e.SystemKey);

        // Handle special keys
        if (e.Key == Key.Enter || e.Key == Key.Return)
        {
            _logger.LogInformation("🔍 KEY DOWN: Enter pressed - trigger OK dialog");
            OkButton_Click(this, new RoutedEventArgs());
            return;
        }

        if (e.Key == Key.Escape)
        {
            _logger.LogWarning("🔍 KEY DOWN: Escape - đóng dialog");
            DialogResult = false;
            Close();
            return;
        }

        if (e.Key == Key.Delete || e.Key == Key.Back)
        {
            _logger.LogWarning("🔍 KEY DOWN: Delete/Back - clear shortcut");
            ClearShortcut();
            return;
        }

        // Process key combination
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        _logger.LogWarning("🔍 KEY DOWN: Xử lý key {Key}", key);

        // Skip UI keys that shouldn't be part of shortcuts
        if (IsUIKey(key))
        {
            _logger.LogWarning("🔍 KEY DOWN: Bỏ qua UI key {Key}", key);
            return;
        }

        // NEW ENGINE: Real-time capture với double-press support
        ProcessKeyPress(key);
    }
    
    private void OnKeyUp(object sender, KeyEventArgs e)
    {
        if (!_isCapturing)
        {
            _logger.LogDebug("🔍 KEY UP: Không capture, bỏ qua key {Key}", e.Key);
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        _logger.LogInformation("🔍 KEY UP: Thả key {Key}, trước đó có {Count} keys đang ấn", key, _currentlyPressed.Count);

        // Track KeyUp time cho double-press detection
        if (IsModifierKey(key))
        {
            _lastKeyReleaseTime[key] = DateTime.Now;
            _logger.LogDebug("🔍 KEY UP: Track release time cho modifier {Key}", key);
        }

        _currentlyPressed.Remove(key);
        _logger.LogInformation("🔍 KEY UP: Sau khi remove, còn {Count} keys đang ấn: [{Keys}]",
            _currentlyPressed.Count, string.Join(", ", _currentlyPressed));

        // LOGIC MỚI: Chỉ update real-time khi chưa có tổ hợp hoàn chỉnh
        if (_currentlyPressed.Count > 0)
        {
            // Còn keys đang giữ - chỉ update nếu chưa có tổ hợp hoàn chỉnh
            if (_orderedKeys.Count <= 1)
            {
                _logger.LogInformation("🔍 KEY UP: Còn keys đang ấn, chưa có tổ hợp hoàn chỉnh - update display");
                UpdateRealTimeDisplay();
            }
            else
            {
                _logger.LogInformation("🔍 KEY UP: Còn keys đang ấn, nhưng đã có tổ hợp hoàn chỉnh '{Display}' - giữ nguyên", CurrentShortcut);
            }
        }
        else
        {
            _logger.LogInformation("🔍 KEY UP: Không còn keys nào, giữ nguyên display: '{Display}'", CurrentShortcut);
        }

        // BỎ AUTO-COMPLETE: Chỉ user nhấn OK mới lưu phím tắt
        if (_currentlyPressed.Count == 0 && _orderedKeys.Count > 0)
        {
            var shortcutType = GetShortcutType();
            _logger.LogInformation("🔍 KEY UP: Phát hiện loại shortcut: {Type} với '{Shortcut}' - TIẾP TỤC capture", shortcutType, string.Join("+", _orderedKeys));
            // KHÔNG StopCapture() - luôn tiếp tục capture cho đến khi user nhấn OK
        }
    }
    
    private void ClearShortcut()
    {
        _currentlyPressed.Clear();
        _orderedKeys.Clear();
        _sessionCount.Clear();
        _lastKeyPressTime.Clear(); // Reset timing
        _lastKeyReleaseTime.Clear(); // Reset KeyUp timing
        CurrentShortcut = "";
        UpdateDisplay();
    }
    
    private void UpdateDisplay()
    {
        var oldDisplay = CurrentShortcut;

        if (_orderedKeys.Count > 0)
        {
            CurrentShortcut = string.Join("+", _orderedKeys);
        }
        else
        {
            CurrentShortcut = ""; // Bỏ text "Nhấn phím tắt..." - để trống
        }

        ShortcutTextBox.Text = CurrentShortcut;

        _logger.LogInformation("🔍 UPDATE DISPLAY: '{OldDisplay}' -> '{NewDisplay}'", oldDisplay, CurrentShortcut);
    }

    /// <summary>
    /// Core engine: Xử lý key press với logic single/combination thông minh
    /// </summary>
    private void ProcessKeyPress(Key key)
    {
        var keyName = GetKeyDisplayName(key);
        if (string.IsNullOrEmpty(keyName))
        {
            _logger.LogWarning("🔍 PROCESS: Key {Key} không có display name", key);
            return;
        }

        _logger.LogInformation("🔍 PROCESS: Xử lý key {Key} -> '{KeyName}'", key, keyName);

        // Double-press timing detection cho modifier keys (học từ 2old)
        var isDoublePressDetected = false;
        if (IsModifierKey(key))
        {
            var now = DateTime.Now;

            if (_lastKeyPressTime.TryGetValue(key, out var lastPressTime) &&
                _lastKeyReleaseTime.TryGetValue(key, out var lastReleaseTime))
            {
                var timeDiff = now - lastPressTime;

                // CHỈ detect double-press khi:
                // 1. Time diff trong khoảng cho phép
                // 2. Có KeyUp giữa 2 lần KeyDown (lastReleaseTime > lastPressTime)
                if (timeDiff <= _doublePressTimeout && lastReleaseTime > lastPressTime)
                {
                    // Double-press thật sự detected
                    isDoublePressDetected = true;
                    _logger.LogInformation("🔍 PROCESS: REAL Double-press detected cho {Key} (time: {TimeDiff}ms, có KeyUp)", key, timeDiff.TotalMilliseconds);
                }
                else if (timeDiff <= _doublePressTimeout)
                {
                    _logger.LogInformation("🔍 PROCESS: Key repeat bỏ qua cho {Key} (time: {TimeDiff}ms, KHÔNG có KeyUp)", key, timeDiff.TotalMilliseconds);
                }
                else
                {
                    _logger.LogInformation("🔍 PROCESS: Key {Key} ấn quá chậm (time: {TimeDiff}ms > {Timeout}ms)",
                        key, timeDiff.TotalMilliseconds, _doublePressTimeout.TotalMilliseconds);
                }
            }

            _lastKeyPressTime[key] = now;

            if (isDoublePressDetected)
            {
                // Double-press detected: Clear và set double-press
                _currentlyPressed.Clear();
                _orderedKeys.Clear();
                _currentlyPressed.Add(key);
                _orderedKeys.Add(keyName);
                _orderedKeys.Add(keyName); // Add twice for Ctrl+Ctrl
                _logger.LogInformation("🔍 PROCESS: Set double-press display: '{Display}' - TIẾP TỤC capture", string.Join("+", _orderedKeys));
                UpdateDisplay();
                // BỎ return - tiếp tục capture để có thể nhập phím khác
            }
        }

        // Nếu có double-press, không cần xử lý thêm - đã xong
        if (isDoublePressDetected)
        {
            _logger.LogInformation("🔍 PROCESS: Double-press đã xử lý xong, tiếp tục capture cho phím tiếp theo");
            return; // Thoát để tiếp tục capture
        }

        // Track key đang được ấn
        _currentlyPressed.Add(key);
        _logger.LogInformation("🔍 PROCESS: Thêm key {Key}, tổng {Count} keys đang ấn", key, _currentlyPressed.Count);

        // NEW LOGIC: Single vs Combination detection
        if (_currentlyPressed.Count == 1)
        {
            // SINGLE KEY MODE: Thay thế key cũ, không cộng dồn
            _orderedKeys.Clear();
            _orderedKeys.Add(keyName);
            _logger.LogInformation("🔍 PROCESS: SINGLE KEY mode - thay thế bằng '{KeyName}'", keyName);
        }
        else
        {
            // COMBINATION MODE: Chỉ add nếu chưa có (cộng dồn khi giữ nhiều phím)
            if (!_orderedKeys.Contains(keyName))
            {
                _orderedKeys.Add(keyName);
                _logger.LogInformation("🔍 PROCESS: COMBINATION mode - thêm '{KeyName}' vào tổ hợp. Total: {Count}", keyName, _orderedKeys.Count);
            }
            else
            {
                _logger.LogInformation("🔍 PROCESS: '{KeyName}' đã có trong tổ hợp, bỏ qua", keyName);
            }
        }

        // Update display
        UpdateDisplay();
    }

    /// <summary>
    /// Update display dựa trên keys đang được giữ cùng lúc (2old logic)
    /// </summary>
    private void UpdateRealTimeDisplay()
    {
        _logger.LogInformation("🔍 UPDATE REAL-TIME: Bắt đầu update với {Count} keys đang ấn", _currentlyPressed.Count);

        _orderedKeys.Clear();

        // Chỉ hiển thị keys đang được giữ cùng lúc
        foreach (var key in _currentlyPressed)
        {
            var keyName = GetKeyDisplayName(key);
            if (!string.IsNullOrEmpty(keyName))
            {
                _orderedKeys.Add(keyName);
                _logger.LogDebug("🔍 UPDATE REAL-TIME: Thêm '{KeyName}' vào display", keyName);
            }
        }

        _logger.LogInformation("🔍 UPDATE REAL-TIME: Display sẽ là: '{Display}'", string.Join("+", _orderedKeys));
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
        // Học từ 2old: Hỗ trợ nhiều loại shortcut
        if (_orderedKeys.Count == 0) return false;

        // 1. Single key - HỖ TRỢ NHIỀU LOẠI
        if (_orderedKeys.Count == 1)
        {
            var key = _orderedKeys[0];
            // Hỗ trợ: modifier keys, function keys, letters, numbers, special keys

            // Modifier keys
            if (key is "Ctrl" or "Shift" or "Alt" or "Win") return true;

            // Function keys (F1-F12)
            if (key.StartsWith("F") && key.Length <= 3) return true;

            // Single letters/numbers (A, 1, etc.)
            if (key.Length == 1) return true;

            // Numpad keys
            if (key.StartsWith("Num")) return true;

            return false;
        }

        // 2. Double-press (Ctrl+Ctrl, Shift+Shift) - HỖ TRỢ
        if (_orderedKeys.Count == 2 && _orderedKeys[0] == _orderedKeys[1])
        {
            var key = _orderedKeys[0];
            return key is "Ctrl" or "Shift" or "Alt" or "Win";
        }

        // 3. Combination (2+ keys) - HỖ TRỢ TẤT CẢ
        if (_orderedKeys.Count >= 2)
        {
            // Học từ 2old: Tất cả combination đều hợp lệ
            // Ví dụ: Ctrl+A, Shift+F1, Ctrl+Shift+T, A+B, F1+F2
            return true;
        }

        return false;
    }

    /// <summary>
    /// Phân loại loại shortcut (học từ 2old)
    /// </summary>
    private string GetShortcutType()
    {
        if (_orderedKeys.Count == 0) return "Invalid";

        // 1. Single modifier key
        if (_orderedKeys.Count == 1)
        {
            var key = _orderedKeys[0];
            if (key is "Ctrl" or "Shift" or "Alt" or "Win")
                return "Single Modifier";
            else
                return "Single Key"; // F1, A, etc.
        }

        // 2. Double-press
        if (_orderedKeys.Count == 2 && _orderedKeys[0] == _orderedKeys[1])
        {
            var key = _orderedKeys[0];
            if (key is "Ctrl" or "Shift" or "Alt" or "Win")
                return "Double-Press";
        }

        // 3. Combination
        if (_orderedKeys.Count >= 2)
        {
            var modifierCount = _orderedKeys.Count(k => k is "Ctrl" or "Shift" or "Alt" or "Win");
            var keyCount = _orderedKeys.Count - modifierCount;

            if (modifierCount >= 1)
                return $"{_orderedKeys.Count}-Key Combination";
        }

        return "Invalid";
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
        if (_orderedKeys.Count == 0)
        {
            // Không có phím tắt → trả về empty string để xóa phím tắt
            Result = "";
            DialogResult = true;
        }
        else if (ValidateShortcut())
        {
            // Có phím tắt hợp lệ → trả về phím tắt
            Result = string.Join("+", _orderedKeys);
            DialogResult = true;
        }
        else
        {
            // Phím tắt không hợp lệ → hiển thị lỗi
            MessageBox.Show("Phím tắt không hợp lệ! Hỗ trợ: Single key (F1, A), Double-press (Ctrl+Ctrl), Combination (Ctrl+A, Ctrl+Shift+T)",
                "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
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
