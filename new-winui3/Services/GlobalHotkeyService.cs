using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace autoTrans.Services;

/// <summary>
/// Global Hotkey Service - WinUI 3 version migrated from WPF
/// Uses Win32 RegisterHotKey API for efficient hotkey registration
/// </summary>
public class GlobalHotkeyService : IDisposable
{
    private readonly ILogger<GlobalHotkeyService> _logger;
    private readonly Dictionary<int, HotkeyInfo> _registeredHotkeys;
    private IntPtr _hwnd = IntPtr.Zero;
    private int _nextHotkeyId = 1;
    private bool _isDisposed = false;
    private bool _isInitialized = false;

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

    /// <summary>
    /// Initialize service with WinUI 3 window
    /// </summary>
    public void Initialize(Window window)
    {
        try
        {
            // Get WinUI 3 window handle
            _hwnd = WindowNative.GetWindowHandle(window);
            if (_hwnd == IntPtr.Zero)
            {
                _logger.LogError("🔧 HOTKEY: Failed to get window handle");
                return;
            }

            _isInitialized = true;
            _logger.LogInformation("🔧 HOTKEY: GlobalHotkeyService initialized with handle {Handle:X8}", _hwnd.ToInt64());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🔧 HOTKEY: Failed to initialize GlobalHotkeyService");
        }
    }

    /// <summary>
    /// Register hotkey using Win32 RegisterHotKey API
    /// </summary>
    public bool RegisterHotkey(string name, string shortcutText)
    {
        try
        {
            if (!_isInitialized || _hwnd == IntPtr.Zero)
            {
                _logger.LogWarning("🔧 HOTKEY: Service not initialized");
                return false;
            }

            var (modifiers, key) = ParseShortcut(shortcutText);
            if (modifiers == 0 && key == 0)
            {
                _logger.LogWarning("🚫 INVALID SHORTCUT: '{Shortcut}' - Parse failed completely", shortcutText);
                return false;
            }

            // Handle single modifiers (AutoTrans pattern)
            if (key == 0)
            {
                _logger.LogWarning("⚠️ SINGLE MODIFIER: '{Shortcut}' - Accepted but may not work with RegisterHotKey API. " +
                    "Consider using combination like {Modifier}+T for better reliability",
                    shortcutText, GetModifierName(modifiers));

                // Store info but don't register with Windows API
                _registeredHotkeys[_nextHotkeyId] = new HotkeyInfo(name, shortcutText, modifiers, key);
                _nextHotkeyId++;
                return true; // Accept with warning
            }

            var hotkeyId = _nextHotkeyId++;

            if (RegisterHotKey(_hwnd, hotkeyId, modifiers, key))
            {
                _registeredHotkeys[hotkeyId] = new HotkeyInfo(name, shortcutText, modifiers, key);
                _logger.LogInformation("✅ HOTKEY: Registered '{Name}' = '{Shortcut}' (ID: {Id})", name, shortcutText, hotkeyId);
                return true;
            }
            else
            {
                var error = Marshal.GetLastWin32Error();
                _logger.LogError("❌ HOTKEY: Failed to register '{Name}' = '{Shortcut}' (Error: {Error})", name, shortcutText, error);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🔧 HOTKEY: Error registering hotkey '{Name}'", name);
            return false;
        }
    }

    /// <summary>
    /// Unregister hotkey
    /// </summary>
    public bool UnregisterHotkey(string name)
    {
        try
        {
            var hotkeyToRemove = _registeredHotkeys.FirstOrDefault(kvp => kvp.Value.Name == name);
            if (hotkeyToRemove.Key == 0)
            {
                _logger.LogWarning("🔧 HOTKEY: Hotkey '{Name}' not found", name);
                return false;
            }

            var hotkeyId = hotkeyToRemove.Key;
            var hotkeyInfo = hotkeyToRemove.Value;

            // Only unregister if it was actually registered with Windows API
            if (hotkeyInfo.Key != 0)
            {
                if (UnregisterHotKey(_hwnd, hotkeyId))
                {
                    _logger.LogInformation("✅ HOTKEY: Unregistered '{Name}' = '{Shortcut}'", name, hotkeyInfo.ShortcutText);
                }
                else
                {
                    var error = Marshal.GetLastWin32Error();
                    _logger.LogWarning("⚠️ HOTKEY: Failed to unregister '{Name}' (Error: {Error})", name, error);
                }
            }

            _registeredHotkeys.Remove(hotkeyId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🔧 HOTKEY: Error unregistering hotkey '{Name}'", name);
            return false;
        }
    }

    /// <summary>
    /// Parse shortcut text into modifiers and key
    /// </summary>
    private (uint modifiers, uint key) ParseShortcut(string shortcutText)
    {
        try
        {
            uint modifiers = 0;
            uint key = 0;

            var parts = shortcutText.Split('+', StringSplitOptions.RemoveEmptyEntries);
            
            foreach (var part in parts)
            {
                var trimmedPart = part.Trim().ToLowerInvariant();
                
                switch (trimmedPart)
                {
                    case "ctrl":
                    case "control":
                        modifiers |= MOD_CONTROL;
                        break;
                    case "shift":
                        modifiers |= MOD_SHIFT;
                        break;
                    case "alt":
                        modifiers |= MOD_ALT;
                        break;
                    case "win":
                    case "windows":
                        modifiers |= MOD_WIN;
                        break;
                    default:
                        // Try to parse as key
                        key = ParseKey(trimmedPart);
                        break;
                }
            }

            return (modifiers, key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🔧 HOTKEY: Error parsing shortcut '{Shortcut}'", shortcutText);
            return (0, 0);
        }
    }

    /// <summary>
    /// Parse key name to virtual key code
    /// </summary>
    private uint ParseKey(string keyName)
    {
        return keyName.ToLowerInvariant() switch
        {
            "a" => 0x41, "b" => 0x42, "c" => 0x43, "d" => 0x44, "e" => 0x45,
            "f" => 0x46, "g" => 0x47, "h" => 0x48, "i" => 0x49, "j" => 0x4A,
            "k" => 0x4B, "l" => 0x4C, "m" => 0x4D, "n" => 0x4E, "o" => 0x4F,
            "p" => 0x50, "q" => 0x51, "r" => 0x52, "s" => 0x53, "t" => 0x54,
            "u" => 0x55, "v" => 0x56, "w" => 0x57, "x" => 0x58, "y" => 0x59, "z" => 0x5A,
            "0" => 0x30, "1" => 0x31, "2" => 0x32, "3" => 0x33, "4" => 0x34,
            "5" => 0x35, "6" => 0x36, "7" => 0x37, "8" => 0x38, "9" => 0x39,
            "f1" => 0x70, "f2" => 0x71, "f3" => 0x72, "f4" => 0x73, "f5" => 0x74,
            "f6" => 0x75, "f7" => 0x76, "f8" => 0x77, "f9" => 0x78, "f10" => 0x79,
            "f11" => 0x7A, "f12" => 0x7B,
            "space" => 0x20, "enter" => 0x0D, "escape" => 0x1B, "tab" => 0x09,
            "backspace" => 0x08, "delete" => 0x2E, "insert" => 0x2D,
            "home" => 0x24, "end" => 0x23, "pageup" => 0x21, "pagedown" => 0x22,
            "up" => 0x26, "down" => 0x28, "left" => 0x25, "right" => 0x27,
            _ => 0
        };
    }

    /// <summary>
    /// Get modifier name for logging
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

    /// <summary>
    /// Get registered hotkeys info
    /// </summary>
    public Dictionary<string, string> GetRegisteredHotkeys()
    {
        return _registeredHotkeys.Values.ToDictionary(h => h.Name, h => h.ShortcutText);
    }

    /// <summary>
    /// Check if service is initialized
    /// </summary>
    public bool IsInitialized => _isInitialized;

    public void Dispose()
    {
        if (!_isDisposed)
        {
            // Unregister all hotkeys
            foreach (var kvp in _registeredHotkeys.ToList())
            {
                if (kvp.Value.Key != 0) // Only unregister if actually registered
                {
                    UnregisterHotKey(_hwnd, kvp.Key);
                }
            }
            
            _registeredHotkeys.Clear();
            _isDisposed = true;
            _logger.LogInformation("🔧 HOTKEY: GlobalHotkeyService disposed");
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
