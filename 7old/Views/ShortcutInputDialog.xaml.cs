using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Extensions.Logging;
using AutoTrans.Infrastructure;

namespace AutoTrans.Views;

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
    private bool _hasStartedNewInput = false; // Flag để detect session mới

    // Double-press timing detection (học từ 2old)
    private readonly Dictionary<Key, DateTime> _lastKeyPressTime = new();
    private readonly Dictionary<Key, DateTime> _lastKeyReleaseTime = new(); // Track KeyUp
    private readonly Dictionary<int, DateTime> _lastSpecialKeyPressTime = new(); // For VK codes
    private readonly Dictionary<int, DateTime> _lastSpecialKeyReleaseTime = new(); // For VK codes
    private readonly Dictionary<string, DateTime> _specialKeyPressTimes = new(); // For special key names
    private readonly TimeSpan _doublePressTimeout = TimeSpan.FromMilliseconds(500);

    // Logger để debug - tạo đơn giản
    private readonly ILogger _logger;

    // Low-Level Keyboard Hook cho phím đặc biệt
    private readonly LowLevelKeyboardHook _keyboardHook;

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

        // Khởi tạo Low-Level Keyboard Hook (không start ngay)
        var hookLogger = LoggerFactory.Create(builder =>
            builder.AddConsole().SetMinimumLevel(LogLevel.Information)).CreateLogger<LowLevelKeyboardHook>();
        _keyboardHook = new LowLevelKeyboardHook(hookLogger);
        _keyboardHook.KeyDown += OnLowLevelKeyDown;

        if (!string.IsNullOrEmpty(currentShortcut))
        {
            CurrentShortcut = currentShortcut;
            // ShortcutLabel.Content sẽ được set trong UpdateDisplay()

            // Parse shortcut hiện tại vào _orderedKeys để có thể edit
            ParseCurrentShortcut(currentShortcut);
            _logger.LogInformation("🎯 SHORTCUT DIALOG: Parse shortcut hiện tại: [{Keys}]", string.Join(", ", _orderedKeys));
        }
        
        // Start capturing immediately
        Loaded += (s, e) =>
        {
            StartCapture();
            ApplyRoundedCorners();

            // LUÔN LUÔN update display để hiển thị shortcut hiện có (nếu có)
            UpdateDisplay();

            if (_orderedKeys.Count > 0)
            {
                _logger.LogInformation("🎯 LOADED: Hiển thị shortcut từ constructor: '{Shortcut}'", CurrentShortcut);
            }

            // Focus vào window để bắt đầu capture (không cần focus TextBox nữa)
            Focus();
        };

        // Handle key events
        KeyDown += OnKeyDown;
        KeyUp += OnKeyUp;

        // Handle focus lost
        Deactivated += (s, e) => StopCapture();

        // Handle focus gained - RESTART capture khi dialog được focus lại
        Activated += (s, e) => StartCapture();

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
        _hasStartedNewInput = false; // Reset session flag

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

        // START hook ngay khi StartCapture (không cần TextBox focus nữa)
        _keyboardHook.StartHook();
        _logger.LogInformation("🎯 START CAPTURE: Hook started");
    }
    
    private void StopCapture()
    {
        _isCapturing = false;

        // Dừng Low-Level Hook
        _keyboardHook.StopHook();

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

    /// <summary>
    /// Kiểm tra xem phím có phải là modifier key không
    /// </summary>
    private static bool IsModifierKey(Key key)
    {
        return key switch
        {
            Key.LeftCtrl or Key.RightCtrl => true,
            Key.LeftShift or Key.RightShift => true,
            Key.LeftAlt or Key.RightAlt => true,
            Key.LWin or Key.RWin => true,
            _ => false
        };
    }

    /// <summary>
    /// Kiểm tra tổ hợp phím có hợp lệ theo quy tắc THÔNG MINH HOÀN CHỈNH
    /// </summary>
    private bool IsValidCombination(List<string> keys)
    {
        if (keys.Count == 0) return false;
        if (keys.Count == 1) return true; // Single key luôn OK
        if (keys.Count > 3) return false; // Giới hạn tối đa 3 phím

        // Đếm số modifier keys và non-modifier keys
        int modifierCount = 0;
        int nonModifierCount = 0;

        foreach (var keyName in keys)
        {
            if (IsModifierKeyName(keyName))
            {
                modifierCount++;
            }
            else
            {
                nonModifierCount++;
            }
        }

        return keys.Count switch
        {
            // 2 phím: Ctrl+A, Ctrl+Ctrl (double), Shift+F1
            2 => modifierCount >= 1, // Ít nhất 1 modifier

            // 3 phím: Ctrl+Shift+T (2 modifier + 1 key) - LUÔN có ít nhất 2 modifier
            3 => modifierCount >= 2 && nonModifierCount >= 1,

            _ => false
        };
    }

    /// <summary>
    /// Kiểm tra tên phím có phải modifier không
    /// </summary>
    private static bool IsModifierKeyName(string keyName)
    {
        return keyName switch
        {
            "Ctrl" or "Shift" or "Alt" or "Win" => true,
            _ => false
        };
    }

    /// <summary>
    /// Xử lý phím đặc biệt từ Low-Level Hook
    /// </summary>
    private void OnLowLevelKeyDown(object? sender, LowLevelKeyEventArgs e)
    {
        if (!_isCapturing) return;

        // Xử lý phím đặc biệt HOẶC phím bị Windows intercept
        if (IsCommonKey(e.VirtualKeyCode) && !IsWindowsInterceptedKey(e.VirtualKeyCode))
        {
            _logger.LogDebug("🔗 HOOK: Bỏ qua common key VK_{VkCode:X2}, để WPF xử lý", e.VirtualKeyCode);
            return;
        }

        _logger.LogInformation("🔗 HOOK: Nhận phím VK_{VkCode:X2} -> '{KeyName}' (bypass Windows)", e.VirtualKeyCode, e.KeyName);

        // Xử lý như WPF KeyDown để tương thích với logic hiện tại
        var wpfKey = VirtualKeyToWpfKey(e.VirtualKeyCode);
        if (wpfKey != null)
        {
            // Dispatch to UI thread và xử lý như WPF KeyDown
            Dispatcher.Invoke(() =>
            {
                ProcessKeyPress(wpfKey.Value);
            });
        }
        else
        {
            // Xử lý phím đặc biệt với double press detection
            Dispatcher.Invoke(() =>
            {
                ProcessSpecialKeyPress(e.VirtualKeyCode, e.KeyName);
            });
        }
    }



    /// <summary>
    /// Kiểm tra phím có bị Windows intercept không
    /// Các phím này bị Windows xử lý trước khi gửi đến app
    /// </summary>
    private static bool IsWindowsInterceptedKey(int vkCode)
    {
        return vkCode switch
        {
            // === CLIPBOARD OPERATIONS (Bị intercept mạnh nhất) ===
            0x5A => true, // Z - Ctrl+Z (Undo)
            0x59 => true, // Y - Ctrl+Y (Redo)
            0x58 => true, // X - Ctrl+X (Cut)
            0x43 => true, // C - Ctrl+C (Copy)
            0x56 => true, // V - Ctrl+V (Paste)

            // === FILE OPERATIONS ===
            0x41 => true, // A - Ctrl+A (Select All)
            0x53 => true, // S - Ctrl+S (Save)
            0x4F => true, // O - Ctrl+O (Open)
            0x4E => true, // N - Ctrl+N (New)
            0x50 => true, // P - Ctrl+P (Print)

            // === NAVIGATION & SEARCH ===
            0x46 => true, // F - Ctrl+F (Find)
            0x48 => true, // H - Ctrl+H (Replace)
            0x47 => true, // G - Ctrl+G (Go to)

            // === FORMATTING ===
            0x42 => true, // B - Ctrl+B (Bold)
            0x49 => true, // I - Ctrl+I (Italic)
            0x55 => true, // U - Ctrl+U (Underline)

            // === WINDOW MANAGEMENT ===
            0x57 => true, // W - Ctrl+W (Close Window/Tab)
            0x54 => true, // T - Ctrl+T (New Tab)
            0x52 => true, // R - Ctrl+R (Refresh)

            // === ZOOM ===
            0xBB => true, // OEM_PLUS (=) - Ctrl+= (Zoom In)
            0xBD => true, // OEM_MINUS (-) - Ctrl+- (Zoom Out)
            0x30 => true, // 0 - Ctrl+0 (Reset Zoom)

            // === BROWSER SPECIFIC ===
            0x4C => true, // L - Ctrl+L (Address Bar)
            0x44 => true, // D - Ctrl+D (Bookmark)
            0x4A => true, // J - Ctrl+J (Downloads)
            0x4B => true, // K - Ctrl+K (Search)

            // === SYSTEM SHORTCUTS ===
            0x45 => true, // E - Ctrl+E (Explorer Search)
            0x51 => true, // Q - Ctrl+Q (Quit - some apps)

            _ => false
        };
    }

    /// <summary>
    /// Chuyển đổi VK code sang WPF Key cho các phím bị Windows intercept
    /// </summary>
    private static Key? VirtualKeyToWpfKey(int vkCode)
    {
        return vkCode switch
        {
            // === LETTERS A-Z ===
            0x41 => Key.A, 0x42 => Key.B, 0x43 => Key.C, 0x44 => Key.D, 0x45 => Key.E,
            0x46 => Key.F, 0x47 => Key.G, 0x48 => Key.H, 0x49 => Key.I, 0x4A => Key.J,
            0x4B => Key.K, 0x4C => Key.L, 0x4D => Key.M, 0x4E => Key.N, 0x4F => Key.O,
            0x50 => Key.P, 0x51 => Key.Q, 0x52 => Key.R, 0x53 => Key.S, 0x54 => Key.T,
            0x55 => Key.U, 0x56 => Key.V, 0x57 => Key.W, 0x58 => Key.X, 0x59 => Key.Y,
            0x5A => Key.Z,

            // === NUMBERS ===
            0x30 => Key.D0, // 0 key

            // === OEM KEYS ===
            0xBB => Key.OemPlus,   // = key (Ctrl+= Zoom In)
            0xBD => Key.OemMinus,  // - key (Ctrl+- Zoom Out)

            _ => null
        };
    }

    /// <summary>
    /// Kiểm tra xem có phải common key (đã được WPF xử lý) không
    /// </summary>
    private static bool IsCommonKey(int vkCode)
    {
        return vkCode switch
        {
            >= 0x41 and <= 0x5A => true, // A-Z
            >= 0x30 and <= 0x39 => true, // 0-9
            >= 0x70 and <= 0x7B => true, // F1-F12
            >= 0x60 and <= 0x6F => true, // NumPad 0-9, operators
            0x20 => true, // Space
            0x0D => true, // Enter
            0x1B => true, // Escape
            0x08 => true, // Backspace
            0x2E => true, // Delete
            0x2D => true, // Insert
            0x24 => true, // Home
            0x23 => true, // End
            0x21 => true, // PageUp
            0x22 => true, // PageDown
            0x25 => true, // Left
            0x26 => true, // Up
            0x27 => true, // Right
            0x28 => true, // Down
            0x09 => true, // Tab

            // Modifier keys - TẤT CẢ variants
            0x10 => true, // VK_SHIFT (generic)
            0x11 => true, // VK_CONTROL (generic)
            0x12 => true, // VK_MENU (Alt generic)
            0xA0 => true, // VK_LSHIFT (Left Shift)
            0xA1 => true, // VK_RSHIFT (Right Shift)
            0xA2 => true, // VK_LCONTROL (Left Ctrl)
            0xA3 => true, // VK_RCONTROL (Right Ctrl)
            0xA4 => true, // VK_LMENU (Left Alt)
            0xA5 => true, // VK_RMENU (Right Alt)
            0x5B => true, // VK_LWIN (Left Win)
            0x5C => true, // VK_RWIN (Right Win)

            // OEM keys (punctuation)
            0xBA => true, // OEM_1 (;)
            0xBB => true, // OEM_PLUS (=)
            0xBC => true, // OEM_COMMA (,)
            0xBD => true, // OEM_MINUS (-)
            0xBE => true, // OEM_PERIOD (.)
            0xBF => true, // OEM_2 (/)
            0xC0 => true, // OEM_3 (`)
            0xDB => true, // OEM_4 ([)
            0xDC => true, // OEM_5 (\)
            0xDD => true, // OEM_6 (])
            0xDE => true, // OEM_7 (')
            _ => false // Phím đặc biệt
        };
    }

    private void OnKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        // LUÔN LUÔN set e.Handled = true NGAY ĐẦU để ngăn chặn mọi default behavior
        e.Handled = true;

        if (!_isCapturing)
        {
            _logger.LogDebug("🔍 KEY DOWN: Không capture, bỏ qua key {Key}", e.Key);
            return;
        }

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
    
    private void OnKeyUp(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (!_isCapturing)
        {
            _logger.LogDebug("🔍 KEY UP: Không capture, bỏ qua key {Key}", e.Key);
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        _logger.LogInformation("🔍 KEY UP: Thả key {Key}, trước đó có {Count} keys đang ấn", key, _currentlyPressed.Count);

        // Track KeyUp time cho double-press detection
        var keyName = GetKeyDisplayName(key);
        if (IsSpecialKeyForDoublePress(keyName))
        {
            _lastKeyReleaseTime[key] = DateTime.Now;
            _logger.LogDebug("🔍 KEY UP: Track release time cho special key {Key}", key);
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
        _hasStartedNewInput = false; // Reset session flag
        CurrentShortcut = "";
        UpdateDisplay();
    }
    
    private void UpdateDisplay()
    {
        var oldDisplay = CurrentShortcut;

        if (_orderedKeys.Count > 0)
        {
            // Sử dụng format đẹp cho double phím
            CurrentShortcut = FormatShortcutDisplay(_orderedKeys);
        }
        else
        {
            CurrentShortcut = ""; // Bỏ text "Nhấn phím tắt..." - để trống
        }

        ShortcutLabel.Content = CurrentShortcut;

        _logger.LogInformation("🔍 UPDATE DISPLAY: '{OldDisplay}' -> '{NewDisplay}'", oldDisplay, CurrentShortcut);
    }

    /// <summary>
    /// Parse shortcut hiện tại từ string vào _orderedKeys
    /// </summary>
    private void ParseCurrentShortcut(string shortcut)
    {
        _orderedKeys.Clear();

        // Xử lý format đẹp: "Double Ctrl" -> ["Ctrl", "Ctrl"]
        if (shortcut.StartsWith("Double "))
        {
            var keyName = shortcut.Substring(7); // Remove "Double "
            if (IsModifierKeyName(keyName))
            {
                _orderedKeys.Add(keyName);
                _orderedKeys.Add(keyName);
                _logger.LogInformation("🎨 PARSE: '{Original}' -> [{Keys}]", shortcut, string.Join(", ", _orderedKeys));
                return;
            }
        }

        // Trường hợp bình thường: "Ctrl+A" -> ["Ctrl", "A"]
        var keys = shortcut.Split('+');
        _orderedKeys.AddRange(keys);
    }

    /// <summary>
    /// Format shortcut display đẹp - chuyển "Ctrl+Ctrl" thành "Double Ctrl"
    /// </summary>
    private string FormatShortcutDisplay(List<string> keys)
    {
        if (keys.Count == 2 && keys[0] == keys[1])
        {
            // Double phím: "Ctrl+Ctrl" -> "Double Ctrl"
            var keyName = keys[0];

            // Kiểm tra xem phím có được phép double press không
            if (IsSpecialKeyForDoublePress(keyName))
            {
                var formatted = $"Double {keyName}";
                _logger.LogInformation("🎨 FORMAT: '{Original}' -> '{Formatted}'", string.Join("+", keys), formatted);
                return formatted;
            }
        }

        // Trường hợp bình thường: "Ctrl+A", "F1", etc.
        return string.Join("+", keys);
    }

    /// <summary>
    /// Xử lý phím đặc biệt với double press detection
    /// </summary>
    private void ProcessSpecialKeyPress(int vkCode, string keyName)
    {
        // Double-press timing detection cho phím đặc biệt
        var isDoublePressDetected = false;
        if (IsSpecialKeyForDoublePress(keyName))
        {
            var now = DateTime.Now;

            if (_specialKeyPressTimes.TryGetValue(keyName, out var lastPressTime))
            {
                var timeDiff = now - lastPressTime;

                // Detect double-press dựa trên timing
                if (timeDiff <= _doublePressTimeout)
                {
                    // Double-press detected
                    isDoublePressDetected = true;
                    _logger.LogInformation("🔍 PROCESS: REAL Double-press detected cho VK_{VkCode} '{KeyName}' (time: {TimeDiff}ms)", vkCode, keyName, timeDiff.TotalMilliseconds);
                }
                else
                {
                    _logger.LogInformation("🔍 PROCESS: Key VK_{VkCode} '{KeyName}' ấn quá chậm (time: {TimeDiff}ms > {Timeout}ms)",
                        vkCode, keyName, timeDiff.TotalMilliseconds, _doublePressTimeout.TotalMilliseconds);
                }
            }

            _specialKeyPressTimes[keyName] = now;

            if (isDoublePressDetected)
            {
                // Double-press detected: Clear và set double-press
                _orderedKeys.Clear();
                _orderedKeys.Add(keyName);
                _orderedKeys.Add(keyName); // Add twice for Double pattern
                _hasStartedNewInput = false; // RESET session để cho phép nhập phím mới
                _logger.LogInformation("🔍 PROCESS: Set double-press display: '{Display}' - RESET session", string.Join("+", _orderedKeys));
                UpdateDisplay();
                _logger.LogInformation("🔍 PROCESS: Double-press đã xử lý xong - session reset, sẵn sàng nhận phím mới");
                return; // Thoát - double-press đã hoàn thành, session reset
            }
        }

        // Single key mode cho phím đặc biệt
        _orderedKeys.Clear();
        _orderedKeys.Add(keyName);
        CurrentShortcut = keyName;
        UpdateDisplay();
    }

    /// <summary>
    /// Kiểm tra xem phím có phải là phím đặc biệt được phép double press không
    /// </summary>
    private bool IsSpecialKeyForDoublePress(string key)
    {
        // Modifier keys - ĐƯỢC PHÉP
        if (key is "Ctrl" or "Shift" or "Alt" or "Win")
            return true;

        // Function keys F1-F24 - ĐƯỢC PHÉP
        if (key.StartsWith("F") && key.Length >= 2)
        {
            var fNumber = key.Substring(1);
            if (int.TryParse(fNumber, out var num) && num >= 1 && num <= 24)
                return true;
        }

        // Special keys - ĐƯỢC PHÉP
        if (key is "Space" or "Enter" or "Escape" or "Backspace" or "Delete" or
                 "Insert" or "Home" or "End" or "PageUp" or "PageDown" or
                 "Left" or "Up" or "Right" or "Down" or "Tab" or "CapsLock" or
                 "NumLock" or "ScrollLock" or "PrintScreen" or "Pause")
            return true;

        // Media/Volume keys - ĐƯỢC PHÉP
        if (key.StartsWith("Media") || key.StartsWith("Volume"))
            return true;

        // Browser keys - ĐƯỢC PHÉP
        if (key.StartsWith("Browser"))
            return true;

        // Application keys - ĐƯỢC PHÉP
        if (key is "Apps" or "Sleep" or "Wake")
            return true;

        // Phím không xác định (Phím XXX) - ĐƯỢC PHÉP (vì có thể là phím đặc biệt)
        if (key.StartsWith("Phím "))
            return true;

        return false;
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

        // Double-press timing detection cho tất cả phím đặc biệt
        var isDoublePressDetected = false;
        if (IsSpecialKeyForDoublePress(keyName))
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
                _hasStartedNewInput = false; // RESET session để cho phép nhập phím mới
                _logger.LogInformation("🔍 PROCESS: Set double-press display: '{Display}' - RESET session", string.Join("+", _orderedKeys));
                UpdateDisplay();
                // Double-press hoàn thành, session reset, sẵn sàng nhận phím mới
            }
        }

        // Nếu có double-press, không cần xử lý thêm - đã xong và session reset
        if (isDoublePressDetected)
        {
            _logger.LogInformation("🔍 PROCESS: Double-press đã xử lý xong - session reset, sẵn sàng nhận phím mới");
            return; // Thoát - double-press đã hoàn thành, session reset
        }

        // Track key đang được ấn
        _currentlyPressed.Add(key);
        _logger.LogInformation("🔍 PROCESS: Thêm key {Key}, tổng {Count} keys đang ấn", key, _currentlyPressed.Count);

        // 🧠 LOGIC THÔNG MINH HOÀN CHỈNH
        if (!_hasStartedNewInput)
        {
            // TRƯỜNG HỢP: Lần đầu nhập phím → CLEAR và bắt đầu session mới
            _orderedKeys.Clear();
            _hasStartedNewInput = true;
            _logger.LogInformation("🧠 SMART: Lần đầu nhập phím → Clear và bắt đầu session mới");
        }

        // Phân loại loại phím
        bool isModifier = IsModifierKeyName(keyName);

        if (!isModifier)
        {
            if (_currentlyPressed.Count == 1)
            {
                // TRƯỜNG HỢP 1: THẬT SỰ LÀ SINGLE KEY (chỉ có 1 phím) → CLEAR + THAY THẾ
                _orderedKeys.Clear();
                _orderedKeys.Add(keyName);
                _logger.LogInformation("🧠 SMART: True single key '{KeyName}' → Clear và thay thế", keyName);
            }
            else
            {
                // TRƯỜNG HỢP 3: NON-MODIFIER trong COMBINATION
                var hasModifierInCombination = _orderedKeys.Any(IsModifierKeyName);
                var hasNonModifierInCombination = _orderedKeys.Any(key => !IsModifierKeyName(key));
                var hasModifierCurrentlyPressed = _currentlyPressed.Any(IsModifierKey);

                if (hasModifierCurrentlyPressed)
                {
                    // CÓ MODIFIER ĐANG ĐƯỢC GIỮ → Cho phép thay thế non-modifier (Ctrl+A → Ctrl+B)
                    if (hasNonModifierInCombination)
                    {
                        // Remove non-modifier cũ và add non-modifier mới
                        _orderedKeys.RemoveAll(key => !IsModifierKeyName(key));
                        _logger.LogInformation("🧠 SMART: Modifier đang giữ - remove non-modifier cũ");
                    }

                    if (!_orderedKeys.Contains(keyName))
                    {
                        var tempKeys = new List<string>(_orderedKeys) { keyName };

                        if (IsValidCombination(tempKeys))
                        {
                            _orderedKeys.Add(keyName);
                            _logger.LogInformation("🧠 SMART: Modifier đang giữ - thay thế/add '{KeyName}'. Total: {Count} keys", keyName, _orderedKeys.Count);
                        }
                        else
                        {
                            _logger.LogWarning("🧠 SMART: Combination '{Combination}' không hợp lệ - bỏ qua '{KeyName}'",
                                string.Join("+", tempKeys), keyName);
                        }
                    }
                    else
                    {
                        _logger.LogInformation("🧠 SMART: '{KeyName}' đã có trong combination, bỏ qua", keyName);
                    }
                }
                else if (hasNonModifierInCombination)
                {
                    // KHÔNG có modifier đang giữ + đã có non-modifier → KHÔNG cho phép add thêm
                    _logger.LogWarning("🧠 SMART: Đã có non-modifier, không có modifier đang giữ - bỏ qua '{KeyName}'", keyName);
                }
                else if (!hasModifierInCombination)
                {
                    // Không có modifier nào → Không cho phép non-modifier (Z+Ctrl không được phép)
                    _logger.LogWarning("🧠 SMART: Non-modifier '{KeyName}' không được phép khi chưa có modifier. Bỏ qua.", keyName);
                }
                else if (!_orderedKeys.Contains(keyName))
                {
                    // Có modifier rồi, chưa có non-modifier → Cho phép add non-modifier (Ctrl+Z được phép)
                    var tempKeys = new List<string>(_orderedKeys) { keyName };

                    if (IsValidCombination(tempKeys))
                    {
                        _orderedKeys.Add(keyName);
                        _logger.LogInformation("🧠 SMART: Non-modifier trong combination '{KeyName}' → Add vào. Total: {Count} keys", keyName, _orderedKeys.Count);
                    }
                    else
                    {
                        _logger.LogWarning("🧠 SMART: Combination '{Combination}' không hợp lệ - bỏ qua '{KeyName}'",
                            string.Join("+", tempKeys), keyName);
                    }
                }
                else
                {
                    _logger.LogInformation("🧠 SMART: '{KeyName}' đã có trong combination, bỏ qua", keyName);
                }
            }
        }
        else
        {
            // TRƯỜNG HỢP 2,4: MODIFIER KEYS → Logic đơn giản hóa
            if (_currentlyPressed.Count == 1)
            {
                // Single modifier → LUÔN LUÔN thay thế (A → Ctrl = "Ctrl", Ctrl → Shift = "Shift")
                _orderedKeys.Clear();
                _orderedKeys.Add(keyName);
                _logger.LogInformation("🧠 SMART: Single modifier '{KeyName}' → Clear và thay thế", keyName);
            }
            else
            {
                // Combination: Ctrl+Shift, Ctrl+Alt (ấn giữ cùng lúc)
                var hasNonModifierInCombination = _orderedKeys.Any(key => !IsModifierKeyName(key));
                var hasModifierCurrentlyPressed = _currentlyPressed.Any(IsModifierKey);

                if (hasModifierCurrentlyPressed && hasNonModifierInCombination)
                {
                    // CÓ MODIFIER ĐANG GIỮ + có non-modifier → Remove non-modifier, add modifier (Ctrl+A → Ctrl+Shift)
                    _orderedKeys.RemoveAll(key => !IsModifierKeyName(key));
                    _logger.LogInformation("🧠 SMART: Modifier đang giữ - remove non-modifier, add modifier '{KeyName}'", keyName);

                    if (!_orderedKeys.Contains(keyName))
                    {
                        var tempKeys = new List<string>(_orderedKeys) { keyName };

                        if (IsValidCombination(tempKeys))
                        {
                            _orderedKeys.Add(keyName);
                            _logger.LogInformation("🧠 SMART: Modifier combination '{KeyName}' → Add vào. Total: {Count} keys", keyName, _orderedKeys.Count);
                        }
                        else
                        {
                            _logger.LogWarning("🧠 SMART: Modifier combination '{Combination}' không hợp lệ - bỏ qua '{KeyName}'",
                                string.Join("+", tempKeys), keyName);
                        }
                    }
                }
                else if (hasNonModifierInCombination && !hasModifierCurrentlyPressed)
                {
                    // Đã có non-modifier + KHÔNG có modifier đang giữ → KHÔNG cho phép add modifier
                    _logger.LogWarning("🧠 SMART: Đã có non-modifier, không có modifier đang giữ - bỏ qua modifier '{KeyName}'", keyName);
                }
                else if (!_orderedKeys.Contains(keyName))
                {
                    // Chỉ có modifier hoặc chưa có gì → Cho phép add modifier khác (Ctrl+Shift được phép)
                    var tempKeys = new List<string>(_orderedKeys) { keyName };

                    if (IsValidCombination(tempKeys))
                    {
                        _orderedKeys.Add(keyName);
                        _logger.LogInformation("🧠 SMART: Modifier combination '{KeyName}' → Add vào. Total: {Count} keys", keyName, _orderedKeys.Count);
                    }
                    else
                    {
                        _logger.LogWarning("🧠 SMART: Modifier combination '{Combination}' không hợp lệ - bỏ qua '{KeyName}'",
                            string.Join("+", tempKeys), keyName);
                    }
                }
                else
                {
                    _logger.LogInformation("🧠 SMART: '{KeyName}' đã có trong combination, bỏ qua", keyName);
                }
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

        // 1. Single key - HỖ TRỢ TẤT CẢ LOẠI (như app - không giới hạn)
        if (_orderedKeys.Count == 1)
        {
            var key = _orderedKeys[0];

            // ALLOW single modifier keys (như autoTrans) - User có thể muốn dùng
            if (key is "Ctrl" or "Shift" or "Alt" or "Win")
            {
                _logger.LogInformation("✅ SINGLE MODIFIER ALLOWED: '{Key}' - Cho phép như autoTrans", key);
                return true;
            }

            // Function keys (F1-F24) - EXPANDED range
            if (key.StartsWith("F") && key.Length <= 3) return true;

            // Single letters/numbers (A, 1, etc.) - OK
            if (key.Length == 1) return true;

            // Numpad keys (Num0-Num9, NumLock, NumAdd, etc.) - EXPANDED
            if (key.StartsWith("Num")) return true;

            // Arrow keys - NEW
            if (key is "Up" or "Down" or "Left" or "Right") return true;

            // Special keys - NEW (như app)
            if (key is "Space" or "Tab" or "Enter" or "Escape" or "Backspace" or "Delete") return true;

            // Page navigation - NEW
            if (key is "Home" or "End" or "PageUp" or "PageDown") return true;

            // Insert/Print keys - NEW
            if (key is "Insert" or "PrintScreen" or "ScrollLock" or "Pause") return true;

            // Media keys - NEW
            if (key.StartsWith("Media") || key.StartsWith("Volume")) return true;

            // Browser keys - NEW
            if (key.StartsWith("Browser")) return true;

            // Application keys - NEW
            if (key is "Apps" or "Sleep" or "Wake") return true;

            _logger.LogInformation("✅ SINGLE KEY ALLOWED: '{Key}' - Cho phép tất cả như app", key);
            return true; // ALLOW TẤT CẢ single keys như app
        }

        // 2. Double-press - CHỈ CHO PHÉP PHÍM ĐẶC BIỆT
        if (_orderedKeys.Count == 2 && _orderedKeys[0] == _orderedKeys[1])
        {
            var key = _orderedKeys[0];

            if (IsSpecialKeyForDoublePress(key))
            {
                return true;
            }
            else
            {
                // Phím thường (chữ cái, số) - KHÔNG ĐƯỢC PHÉP double press
                _logger.LogWarning("❌ DOUBLE PRESS DENIED: '{Key}' - Chỉ phím đặc biệt mới được double press", key);
                return false;
            }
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

            // Function keys F1-F24 (EXPANDED như app)
            Key.F1 => "F1", Key.F2 => "F2", Key.F3 => "F3", Key.F4 => "F4",
            Key.F5 => "F5", Key.F6 => "F6", Key.F7 => "F7", Key.F8 => "F8",
            Key.F9 => "F9", Key.F10 => "F10", Key.F11 => "F11", Key.F12 => "F12",
            Key.F13 => "F13", Key.F14 => "F14", Key.F15 => "F15", Key.F16 => "F16",
            Key.F17 => "F17", Key.F18 => "F18", Key.F19 => "F19", Key.F20 => "F20",
            Key.F21 => "F21", Key.F22 => "F22", Key.F23 => "F23", Key.F24 => "F24",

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

            // Additional special keys (chỉ dùng keys có sẵn trong WPF)
            Key.PrintScreen => "PrintScreen",
            Key.Pause => "Pause",
            Key.NumLock => "NumLock",
            Key.CapsLock => "CapsLock",

            // Media keys (có sẵn trong WPF)
            Key.VolumeUp => "VolumeUp",
            Key.VolumeDown => "VolumeDown",
            Key.VolumeMute => "VolumeMute",
            Key.MediaNextTrack => "MediaNext",
            Key.MediaPreviousTrack => "MediaPrev",
            Key.MediaPlayPause => "MediaPlay",
            Key.MediaStop => "MediaStop",

            // Browser keys (có sẵn trong WPF)
            Key.BrowserBack => "BrowserBack",
            Key.BrowserForward => "BrowserForward",
            Key.BrowserRefresh => "BrowserRefresh",
            Key.BrowserStop => "BrowserStop",
            Key.BrowserSearch => "BrowserSearch",
            Key.BrowserFavorites => "BrowserFavorites",
            Key.BrowserHome => "BrowserHome",

            // Application keys (có sẵn trong WPF)
            Key.Apps => "Apps",
            Key.Sleep => "Sleep",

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
            // Có phím tắt hợp lệ → trả về format gốc (main window sẽ format lại)
            Result = string.Join("+", _orderedKeys);
            DialogResult = true;
            _logger.LogInformation("🎯 OK: Trả về shortcut '{Result}' (gốc: '{Display}')", Result, CurrentShortcut);
        }
        else
        {
            // Phím tắt không hợp lệ → hiển thị lỗi với format đẹp và suggestions
            var currentShortcut = string.Join("+", _orderedKeys);
            var errorMessage = "Phím tắt không hợp lệ!\n\n";

            // Check if it's single modifier
            if (_orderedKeys.Count == 1 && _orderedKeys[0] is "Ctrl" or "Shift" or "Alt" or "Win")
            {
                var modifier = _orderedKeys[0];
                errorMessage += $"❌ Single modifier '{modifier}' không được support.\n\n" +
                              $"✅ Hãy thử:\n" +
                              $"• {modifier}+T\n" +
                              $"• {modifier}+Space\n" +
                              $"• {modifier}+F1\n" +
                              $"• {modifier}+Shift+T";
            }
            else
            {
                errorMessage += "✅ Hỗ trợ:\n" +
                              "• Single key: F1, A, Space\n" +
                              "• Double-press: Double Ctrl, Double Alt\n" +
                              "• Combination: Ctrl+T, Ctrl+Shift+T";
            }

            MessageBox.Show(errorMessage, "Phím tắt không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Information);
            return; // Don't close dialog
        }
        Close();
    }
    
    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }



    protected override void OnClosed(EventArgs e)
    {
        // Cleanup Low-Level Hook khi đóng dialog
        _keyboardHook?.StopHook();
        _keyboardHook?.Dispose();

        base.OnClosed(e);
    }
}
