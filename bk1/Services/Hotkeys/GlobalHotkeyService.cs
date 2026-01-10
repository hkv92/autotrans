using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Services.Hotkeys;

/// <summary>
/// Lightweight global hotkey service using Win32 RegisterHotKey API
/// RAM optimized alternative to GlobalKeyboardHook
/// </summary>
public class GlobalHotkeyService : IDisposable
{
    private readonly ILogger<GlobalHotkeyService> _logger;
    private readonly Dictionary<int, HotkeyInfo> _registeredHotkeys;
    private HwndSource? _hwndSource;
    private int _nextHotkeyId = 1;
    private bool _isDisposed = false;

    // Win32 API
    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    // Modifier keys
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;

    // Windows message
    private const int WM_HOTKEY = 0x0312;

    public event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;

    public GlobalHotkeyService(ILogger<GlobalHotkeyService> logger)
    {
        _logger = logger;
        _registeredHotkeys = new Dictionary<int, HotkeyInfo>();
    }

    public void Initialize(Window window)
    {
        try
        {
            var windowHelper = new WindowInteropHelper(window);
            _hwndSource = HwndSource.FromHwnd(windowHelper.Handle);
            _hwndSource?.AddHook(WndProc);
            
            _logger.LogInformation("GlobalHotkeyService initialized");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize GlobalHotkeyService");
        }
    }

    public bool RegisterHotkey(string name, string shortcutText)
    {
        try
        {
            if (_hwndSource == null)
            {
                _logger.LogWarning("Service not initialized");
                return false;
            }

            var (modifiers, key) = ParseShortcut(shortcutText);
            if (modifiers == 0 && key == 0)
            {
                _logger.LogWarning("🚫 INVALID SHORTCUT: '{Shortcut}' - Parse failed completely", shortcutText);
                return false;
            }

            // ALLOW single modifiers (như autoTrans) - Nhưng warn user
            if (key == 0)
            {
                _logger.LogWarning("⚠️ SINGLE MODIFIER: '{Shortcut}' - Được phép nhập như autoTrans nhưng có thể không hoạt động. " +
                    "Khuyên dùng combination như {Modifier}+T, {Modifier}+Space để đảm bảo hoạt động",
                    shortcutText, GetModifierName(modifiers), GetModifierName(modifiers));

                // Lưu thông tin nhưng không register với Windows API
                _registeredHotkeys[_nextHotkeyId] = new HotkeyInfo(name, shortcutText, modifiers, key);
                _nextHotkeyId++;
                return true; // Accept nhưng có warning
            }

            var hotkeyId = _nextHotkeyId++;
            var hwnd = _hwndSource.Handle;

            if (RegisterHotKey(hwnd, hotkeyId, modifiers, key))
            {
                _registeredHotkeys[hotkeyId] = new HotkeyInfo(name, shortcutText, modifiers, key);
                _logger.LogInformation("Registered hotkey: {Name} = {Shortcut}", name, shortcutText);
                return true;
            }
            else
            {
                _logger.LogError("Failed to register hotkey: {Name} = {Shortcut}", name, shortcutText);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering hotkey: {Name}", name);
            return false;
        }
    }

    public void UnregisterHotkey(string name)
    {
        try
        {
            if (_hwndSource == null) return;

            var hotkeyToRemove = _registeredHotkeys.FirstOrDefault(h => h.Value.Name == name);
            if (hotkeyToRemove.Key != 0)
            {
                UnregisterHotKey(_hwndSource.Handle, hotkeyToRemove.Key);
                _registeredHotkeys.Remove(hotkeyToRemove.Key);
                _logger.LogInformation("Unregistered hotkey: {Name}", name);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unregistering hotkey: {Name}", name);
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            var hotkeyId = wParam.ToInt32();
            if (_registeredHotkeys.TryGetValue(hotkeyId, out var hotkeyInfo))
            {
                _logger.LogDebug("Hotkey pressed: {Name}", hotkeyInfo.Name);
                HotkeyPressed?.Invoke(this, new HotkeyPressedEventArgs(hotkeyInfo.Name, hotkeyInfo.ShortcutText));
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    private (uint modifiers, uint key) ParseShortcut(string shortcutText)
    {
        try
        {
            var parts = shortcutText.Split('+');
            uint modifiers = 0;
            uint key = 0;

            foreach (var part in parts)
            {
                var trimmed = part.Trim();
                var normalizedKey = trimmed.ToLower();

                // Check for modifier keys first
                switch (normalizedKey)
                {
                    case "ctrl":
                    case "control":
                        modifiers |= MOD_CONTROL;
                        continue;
                    case "shift":
                        modifiers |= MOD_SHIFT;
                        continue;
                    case "alt":
                        modifiers |= MOD_ALT;
                        continue;
                    case "win":
                    case "windows":
                        modifiers |= MOD_WIN;
                        continue;
                }

                // Handle "Phím XXX" format (e.g., "Phím 255", "Phím 173")
                if (normalizedKey.StartsWith("phím "))
                {
                    var keyNumberStr = normalizedKey.Substring(5); // Remove "phím "
                    if (int.TryParse(keyNumberStr, out var keyNumber) && keyNumber >= 0 && keyNumber <= 255)
                    {
                        key = (uint)keyNumber;
                        _logger.LogInformation("✅ PHÍM FORMAT: '{Part}' → VK {KeyNumber} (0x{KeyNumber:X2})",
                            trimmed, keyNumber, keyNumber);
                        continue; // Skip to next part
                    }
                    else
                    {
                        _logger.LogWarning("⚠️ PHÍM FORMAT: Invalid format '{Part}' - number must be 0-255", trimmed);
                        key = 0;
                        continue;
                    }
                }

                // Parse main key (same logic as 2old)
                key = normalizedKey switch
                {
                    // Function keys F1-F12
                    "f1" => 0x70, "f2" => 0x71, "f3" => 0x72, "f4" => 0x73,
                    "f5" => 0x74, "f6" => 0x75, "f7" => 0x76, "f8" => 0x77,
                    "f9" => 0x78, "f10" => 0x79, "f11" => 0x7A, "f12" => 0x7B,

                    // Special keys
                    "space" => 0x20, "enter" => 0x0D, "esc" => 0x1B, "escape" => 0x1B,
                    "tab" => 0x09, "backspace" => 0x08, "delete" => 0x2E, "del" => 0x2E,
                    "home" => 0x24, "end" => 0x23, "pageup" => 0x21, "pagedown" => 0x22,
                    "left" => 0x25, "up" => 0x26, "right" => 0x27, "down" => 0x28,
                    "insert" => 0x2D,

                    // Number keys (0-9)
                    "0" => 0x30, "1" => 0x31, "2" => 0x32, "3" => 0x33, "4" => 0x34,
                    "5" => 0x35, "6" => 0x36, "7" => 0x37, "8" => 0x38, "9" => 0x39,

                    // Letter keys (A-Z)
                    "a" => 0x41, "b" => 0x42, "c" => 0x43, "d" => 0x44, "e" => 0x45,
                    "f" => 0x46, "g" => 0x47, "h" => 0x48, "i" => 0x49, "j" => 0x4A,
                    "k" => 0x4B, "l" => 0x4C, "m" => 0x4D, "n" => 0x4E, "o" => 0x4F,
                    "p" => 0x50, "q" => 0x51, "r" => 0x52, "s" => 0x53, "t" => 0x54,
                    "u" => 0x55, "v" => 0x56, "w" => 0x57, "x" => 0x58, "y" => 0x59,
                    "z" => 0x5A,

                    // Numpad keys (VK_96-VK_105)
                    "num0" => 0x60, "num1" => 0x61, "num2" => 0x62, "num3" => 0x63,
                    "num4" => 0x64, "num5" => 0x65, "num6" => 0x66, "num7" => 0x67,
                    "num8" => 0x68, "num9" => 0x69,

                    // Numpad operators
                    "num+" => 0x6B, "num-" => 0x6D, "num*" => 0x6A, "num/" => 0x6F,
                    "num." => 0x6E,

                    // Special characters (common VK codes)
                    ";" => 0xBA, "=" => 0xBB, "," => 0xBC, "-" => 0xBD,
                    "." => 0xBE, "/" => 0xBF, "`" => 0xC0, "[" => 0xDB,
                    "\\" => 0xDC, "]" => 0xDD, "'" => 0xDE,

                    _ => 0 // Unknown key
                };

                // If single character and not found in mapping, try ASCII
                if (key == 0 && trimmed.Length == 1)
                {
                    var ch = char.ToUpper(trimmed[0]);
                    if (ch >= 'A' && ch <= 'Z')
                        key = (uint)ch;
                    else if (ch >= '0' && ch <= '9')
                        key = (uint)ch;
                }
            }

            // ALLOW single modifier keys (như autoTrans) - User có thể muốn dùng
            if (modifiers != 0 && key == 0)
            {
                var modifierName = GetModifierName(modifiers);
                _logger.LogInformation("✅ SINGLE MODIFIER ALLOWED: '{Shortcut}' - Single modifier '{Modifier}' được phép như autoTrans",
                    shortcutText, modifierName);
                // Return modifier only - Windows sẽ handle việc này
                return (modifiers, 0);
            }

            // Validation: Phải có ít nhất modifier hoặc key
            if (modifiers == 0 && key == 0)
            {
                _logger.LogWarning("🚫 EMPTY SHORTCUT REJECTED: '{Shortcut}' - Không có modifier hoặc key hợp lệ", shortcutText);
                return (0, 0); // Invalid shortcut
            }

            _logger.LogInformation("✅ SHORTCUT PARSED: '{Shortcut}' → Modifiers={Modifiers:X}, Key={Key:X}",
                shortcutText, modifiers, key);
            return (modifiers, key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 PARSE ERROR: Failed to parse shortcut '{Shortcut}' - {Error}", shortcutText, ex.Message);
            return (0, 0);
        }
    }

    /// <summary>
    /// Get modifier name for logging (helper method)
    /// </summary>
    private string GetModifierName(uint modifiers)
    {
        var names = new List<string>();

        if ((modifiers & MOD_CONTROL) != 0) names.Add("Ctrl");
        if ((modifiers & MOD_SHIFT) != 0) names.Add("Shift");
        if ((modifiers & MOD_ALT) != 0) names.Add("Alt");
        if ((modifiers & MOD_WIN) != 0) names.Add("Win");

        return string.Join("+", names);
    }

    public void Dispose()
    {
        if (!_isDisposed)
        {
            try
            {
                if (_hwndSource != null)
                {
                    // Unregister all hotkeys
                    foreach (var hotkeyId in _registeredHotkeys.Keys)
                    {
                        UnregisterHotKey(_hwndSource.Handle, hotkeyId);
                    }
                    _registeredHotkeys.Clear();

                    _hwndSource.RemoveHook(WndProc);
                    _hwndSource = null;
                }

                _logger.LogInformation("GlobalHotkeyService disposed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing GlobalHotkeyService");
            }

            _isDisposed = true;
        }
    }
}

/// <summary>
/// Hotkey information
/// </summary>
public record HotkeyInfo(string Name, string ShortcutText, uint Modifiers, uint Key);

/// <summary>
/// Hotkey pressed event arguments
/// </summary>
public class HotkeyPressedEventArgs : EventArgs
{
    public string Name { get; }
    public string ShortcutText { get; }

    public HotkeyPressedEventArgs(string name, string shortcutText)
    {
        Name = name;
        ShortcutText = shortcutText;
    }
}
