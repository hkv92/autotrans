using Microsoft.Extensions.Logging;
using AutoTrans.Infrastructure;

namespace AutoTrans.Services;

/// <summary>
/// Smart Pure Hotkey Service - WinUI 3 version migrated from WPF
/// Intelligence without Windows API complexity using pure GlobalKeyboardHook
/// Combines intelligence with stability using low-level keyboard hook
/// </summary>
public class SmartPureHotkeyService : IDisposable
{
    private readonly GlobalKeyboardHook _keyboardHook;
    private readonly ILogger<SmartPureHotkeyService> _logger;
    private bool _isInitialized = false;
    private bool _isDisposed = false;

    // Smart session-based intelligence
    private readonly HashSet<int> _currentKeys = new();
    private readonly Dictionary<int, DateTime> _keyPressTimes = new();
    private readonly Dictionary<int, int> _keyPressCount = new();
    private bool _hasStartedNewSession = false;
    private DateTime _sessionStartTime;

    // Registered hotkeys
    private readonly Dictionary<string, SmartHotkeyInfo> _registeredHotkeys = new();

    // Events
    public event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;

    // Constants
    private const int SESSION_TIMEOUT_MS = 2000;
    private const int DOUBLE_PRESS_THRESHOLD_MS = 500;

    public SmartPureHotkeyService(GlobalKeyboardHook keyboardHook, ILogger<SmartPureHotkeyService> logger)
    {
        _keyboardHook = keyboardHook;
        _logger = logger;
    }

    /// <summary>
    /// Initialize smart pure hotkey service
    /// </summary>
    public Task<bool> InitializeAsync()
    {
        try
        {
            if (_isInitialized)
            {
                _logger.LogWarning("🧠 SMART PURE: Service already initialized");
                return Task.FromResult(true);
            }

            _logger.LogInformation("🧠 SMART PURE: Initializing Smart Pure Hotkey Service...");

            // Subscribe to keyboard hook events
            _keyboardHook.KeyEvent += OnKeyboardEvent;

            // Start the keyboard hook
            var hookStarted = _keyboardHook.StartHook();
            if (!hookStarted)
            {
                _logger.LogError("🧠 SMART PURE: Failed to start keyboard hook");
                return Task.FromResult(false);
            }

            _isInitialized = true;
            _logger.LogInformation("✅ SMART PURE: Smart Pure Hotkey Service initialized successfully");
            
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🧠 SMART PURE: Error initializing service");
            return Task.FromResult(false);
        }
    }

    /// <summary>
    /// Register hotkey with smart intelligence
    /// </summary>
    public bool RegisterHotkey(string name, string shortcutText)
    {
        try
        {
            if (!_isInitialized)
            {
                _logger.LogWarning("🧠 SMART PURE: Service not initialized");
                return false;
            }

            _logger.LogInformation("🧠 SMART PURE: Registering hotkey '{Name}' = '{Shortcut}'", name, shortcutText);

            // Create intelligent pattern
            var pattern = CreateSmartPattern(shortcutText);
            
            var smartInfo = new SmartHotkeyInfo
            {
                Name = name,
                ShortcutText = shortcutText,
                Pattern = pattern,
                RegisteredAt = DateTime.UtcNow,
                IsEnabled = true
            };

            _registeredHotkeys[name] = smartInfo;
            _logger.LogInformation("✅ SMART PURE: Registered smart hotkey '{Name}' with pattern '{Pattern}'", name, pattern);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🧠 SMART PURE: Error registering hotkey '{Name}'", name);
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
            if (_registeredHotkeys.Remove(name))
            {
                _logger.LogInformation("✅ SMART PURE: Unregistered hotkey '{Name}'", name);
                return true;
            }
            else
            {
                _logger.LogWarning("🧠 SMART PURE: Hotkey '{Name}' not found", name);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🧠 SMART PURE: Error unregistering hotkey '{Name}'", name);
            return false;
        }
    }

    /// <summary>
    /// Handle keyboard events with smart intelligence
    /// </summary>
    private void OnKeyboardEvent(int vkCode, bool isKeyDown)
    {
        try
        {
            if (!isKeyDown) // Only handle key down events
                return;

            var now = DateTime.UtcNow;

            // Smart double-press detection
            bool isDoublePress = false;
            if (_keyPressTimes.ContainsKey(vkCode))
            {
                var timeSinceLastPress = (now - _keyPressTimes[vkCode]).TotalMilliseconds;
                isDoublePress = timeSinceLastPress <= DOUBLE_PRESS_THRESHOLD_MS;
            }

            // Smart session management
            if (!_hasStartedNewSession)
            {
                StartSmartSession();
            }

            // Track key press
            _currentKeys.Add(vkCode);
            _keyPressTimes[vkCode] = now;
            _keyPressCount[vkCode] = _keyPressCount.GetValueOrDefault(vkCode, 0) + 1;

            _logger.LogDebug("🧠 SMART KEY: VK_{VkCode:X2} pressed, session has {Count} keys, doublePress={DoublePress}",
                vkCode, _currentKeys.Count, isDoublePress);

            // Real-time pattern analysis
            var currentPattern = AnalyzeCurrentPattern();
            if (!string.IsNullOrEmpty(currentPattern))
            {
                CheckSmartMatches(currentPattern);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🧠 SMART PURE: Error handling keyboard event VK_{VkCode:X2}", vkCode);
        }
    }

    /// <summary>
    /// Start smart session
    /// </summary>
    private void StartSmartSession()
    {
        _hasStartedNewSession = true;
        _sessionStartTime = DateTime.UtcNow;
        _currentKeys.Clear();
        _keyPressTimes.Clear();
        _keyPressCount.Clear();

        _logger.LogDebug("🧠 SMART SESSION: Started new session");

        // Auto-reset session after timeout
        Task.Delay(SESSION_TIMEOUT_MS).ContinueWith(_ =>
        {
            if (_hasStartedNewSession && (DateTime.UtcNow - _sessionStartTime).TotalMilliseconds >= SESSION_TIMEOUT_MS)
            {
                ResetSmartSession();
            }
        });
    }

    /// <summary>
    /// Reset smart session
    /// </summary>
    private void ResetSmartSession()
    {
        _hasStartedNewSession = false;
        _currentKeys.Clear();
        _keyPressTimes.Clear();
        _keyPressCount.Clear();

        _logger.LogDebug("🧠 SMART SESSION: Reset session");
    }

    /// <summary>
    /// Analyze current key pattern
    /// </summary>
    private string AnalyzeCurrentPattern()
    {
        try
        {
            if (_currentKeys.Count == 0)
                return string.Empty;

            // Convert VK codes to pattern string
            var sortedKeys = _currentKeys.OrderBy(k => k).ToList();
            var pattern = string.Join("+", sortedKeys.Select(k => $"VK_{k:X2}"));

            return pattern;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🧠 SMART PURE: Error analyzing pattern");
            return string.Empty;
        }
    }

    /// <summary>
    /// Check for smart pattern matches
    /// </summary>
    private void CheckSmartMatches(string currentPattern)
    {
        try
        {
            foreach (var hotkey in _registeredHotkeys.Values)
            {
                if (!hotkey.IsEnabled)
                    continue;

                if (IsPatternMatch(currentPattern, hotkey.Pattern))
                {
                    _logger.LogInformation("🎯 SMART MATCH: Pattern '{Pattern}' matched hotkey '{Name}'", 
                        currentPattern, hotkey.Name);

                    // Fire hotkey event (use Interfaces/IGlobalHotkeyService args)
                    var args = new HotkeyPressedEventArgs
                    {
                        Action = hotkey.Name,
                        Shortcut = hotkey.ShortcutText,
                        Timestamp = DateTime.Now
                    };
                    HotkeyPressed?.Invoke(this, args);

                    // Reset session after successful match
                    ResetSmartSession();
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🧠 SMART PURE: Error checking smart matches");
        }
    }

    /// <summary>
    /// Check if current pattern matches registered pattern
    /// </summary>
    private bool IsPatternMatch(string currentPattern, string registeredPattern)
    {
        // Simple exact match for now - can be enhanced with fuzzy matching
        return string.Equals(currentPattern, registeredPattern, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Create smart pattern from shortcut text
    /// </summary>
    private string CreateSmartPattern(string shortcutText)
    {
        try
        {
            var parts = shortcutText.Split('+', StringSplitOptions.RemoveEmptyEntries);
            var vkCodes = new List<int>();

            foreach (var part in parts)
            {
                var trimmedPart = part.Trim().ToLowerInvariant();
                var vkCode = GetVirtualKeyCode(trimmedPart);
                if (vkCode != 0)
                {
                    vkCodes.Add(vkCode);
                }
            }

            vkCodes.Sort();
            return string.Join("+", vkCodes.Select(k => $"VK_{k:X2}"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🧠 SMART PURE: Error creating pattern for '{Shortcut}'", shortcutText);
            return string.Empty;
        }
    }

    /// <summary>
    /// Get virtual key code from key name
    /// </summary>
    private int GetVirtualKeyCode(string keyName)
    {
        return keyName switch
        {
            "ctrl" or "control" => 0x11,
            "shift" => 0x10,
            "alt" => 0x12,
            "win" or "windows" => 0x5B,
            "a" => 0x41, "b" => 0x42, "c" => 0x43, "d" => 0x44, "e" => 0x45,
            "f" => 0x46, "g" => 0x47, "h" => 0x48, "i" => 0x49, "j" => 0x4A,
            "k" => 0x4B, "l" => 0x4C, "m" => 0x4D, "n" => 0x4E, "o" => 0x4F,
            "p" => 0x50, "q" => 0x51, "r" => 0x52, "s" => 0x53, "t" => 0x54,
            "u" => 0x55, "v" => 0x56, "w" => 0x57, "x" => 0x58, "y" => 0x59, "z" => 0x5A,
            "space" => 0x20, "enter" => 0x0D, "escape" => 0x1B,
            _ => 0
        };
    }

    /// <summary>
    /// Get registered hotkeys
    /// </summary>
    public Dictionary<string, string> GetRegisteredHotkeys()
    {
        return _registeredHotkeys.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.ShortcutText);
    }

    /// <summary>
    /// Check if service is initialized
    /// </summary>
    public bool IsInitialized => _isInitialized;

    public void Dispose()
    {
        if (!_isDisposed)
        {
            _keyboardHook.KeyEvent -= OnKeyboardEvent;
            _keyboardHook.StopHook();
            _registeredHotkeys.Clear();
            _isDisposed = true;
            _logger.LogInformation("🧠 SMART PURE: SmartPureHotkeyService disposed");
        }
    }
}

/// <summary>
/// Smart hotkey information
/// </summary>
public class SmartHotkeyInfo
{
    public string Name { get; set; } = string.Empty;
    public string ShortcutText { get; set; } = string.Empty;
    public string Pattern { get; set; } = string.Empty;
    public DateTime RegisteredAt { get; set; }
    public bool IsEnabled { get; set; } = true;
}
