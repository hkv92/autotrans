using Microsoft.Extensions.Logging;
using AutoTrans.Infrastructure;

namespace AutoTrans.Services;

/// <summary>
/// Hybrid Hotkey Service - WinUI 3 version migrated from WPF
/// Combines RegisterHotKey API and GlobalKeyboardHook for optimal performance
/// Uses RegisterHotKey for combinations (high performance)
/// Uses GlobalKeyboardHook for single modifiers (full functionality)
/// </summary>
public class HybridHotkeyService : IDisposable
{
    private readonly ILogger<HybridHotkeyService> _logger;
    private readonly GlobalHotkeyService _registerHotkeyService;
    private readonly GlobalKeyboardHook _keyboardHook;

    // Tracking registered shortcuts
    private readonly Dictionary<string, HotkeyInfo> _registeredShortcuts = new();
    private readonly HashSet<string> _singleModifierShortcuts = new();

    // State
    private bool _isInitialized = false;
    private bool _isDisposed = false;

    // Events
    public event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;

    public HybridHotkeyService(
        ILogger<HybridHotkeyService> logger,
        GlobalHotkeyService registerHotkeyService,
        GlobalKeyboardHook keyboardHook)
    {
        _logger = logger;
        _registerHotkeyService = registerHotkeyService;
        _keyboardHook = keyboardHook;
    }

    /// <summary>
    /// Initialize hybrid hotkey service
    /// </summary>
    public Task<bool> InitializeAsync()
    {
        try
        {
            if (_isInitialized)
            {
                _logger.LogWarning("HYBRID: Service already initialized");
                return Task.FromResult(true);
            }

            _logger.LogInformation("HYBRID: Initializing Hybrid Hotkey Service...");

            // Subscribe to events from both services
            _registerHotkeyService.HotkeyPressed += OnRegisterHotkeyPressed;
            _keyboardHook.KeyEvent += OnKeyboardHookEvent;

            // Start keyboard hook for single modifier detection
            var hookStarted = _keyboardHook.StartHook();
            if (!hookStarted)
            {
                _logger.LogWarning("HYBRID: Keyboard hook failed to start - single modifiers may not work");
            }

            _isInitialized = true;
            _logger.LogInformation("HYBRID: Hybrid Hotkey Service initialized successfully");

            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "HYBRID: Error initializing service");
            return Task.FromResult(false);
        }
    }

    /// <summary>
    /// Register hotkey using hybrid approach
    /// </summary>
    public bool RegisterHotkey(string name, string shortcutText)
    {
        try
        {
            if (!_isInitialized)
            {
                _logger.LogWarning("HYBRID: Service not initialized");
                return false;
            }

            _logger.LogInformation("HYBRID: Registering hotkey '{Name}' = '{Shortcut}'", name, shortcutText);

            // Determine registration strategy
            if (IsSingleModifier(shortcutText))
            {
                return RegisterSingleModifier(name, shortcutText);
            }
            else
            {
                return RegisterCombination(name, shortcutText);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "HYBRID: Error registering hotkey '{Name}'", name);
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
            if (!_registeredShortcuts.ContainsKey(name))
            {
                _logger.LogWarning("HYBRID: Hotkey '{Name}' not found", name);
                return false;
            }

            var hotkeyInfo = _registeredShortcuts[name];

            if (_singleModifierShortcuts.Contains(name))
            {
                // Single modifier - just remove from tracking
                _singleModifierShortcuts.Remove(name);
                _logger.LogInformation("HYBRID: Unregistered single modifier '{Name}'", name);
            }
            else
            {
                // Combination - unregister from RegisterHotKey service
                _registerHotkeyService.UnregisterHotkey(name);
                _logger.LogInformation("HYBRID: Unregistered combination '{Name}'", name);
            }

            _registeredShortcuts.Remove(name);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "HYBRID: Error unregistering hotkey '{Name}'", name);
            return false;
        }
    }

    /// <summary>
    /// Check if shortcut is a single modifier
    /// </summary>
    private bool IsSingleModifier(string shortcutText)
    {
        var normalized = shortcutText.Trim().ToLowerInvariant();
        return normalized is "ctrl" or "control" or "shift" or "alt" or "win" or "windows";
    }

    /// <summary>
    /// Register single modifier using keyboard hook
    /// </summary>
    private bool RegisterSingleModifier(string name, string shortcutText)
    {
        try
        {
            _singleModifierShortcuts.Add(name);
            _registeredShortcuts[name] = new HotkeyInfo(name, shortcutText, 0, 0);

            _logger.LogInformation("HYBRID: Registered single modifier '{Name}' = '{Shortcut}' via KeyboardHook",
                name, shortcutText);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "HYBRID: Error registering single modifier '{Name}'", name);
            return false;
        }
    }

    /// <summary>
    /// Register combination using RegisterHotKey API
    /// </summary>
    private bool RegisterCombination(string name, string shortcutText)
    {
        try
        {
            var success = _registerHotkeyService.RegisterHotkey(name, shortcutText);
            if (success)
            {
                _registeredShortcuts[name] = new HotkeyInfo(name, shortcutText, 0, 0);
                _logger.LogInformation("HYBRID: Registered combination '{Name}' = '{Shortcut}' via RegisterHotKey",
                    name, shortcutText);
            }
            return success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "HYBRID: Error registering combination '{Name}'", name);
            return false;
        }
    }

    /// <summary>
    /// Handle RegisterHotKey events
    /// </summary>
    private void OnRegisterHotkeyPressed(object? sender, HotkeyPressedEventArgs e)
    {
        _logger.LogDebug("HYBRID: RegisterHotKey event - '{Name}' = '{Shortcut}'", e.Action, e.Shortcut);
        HotkeyPressed?.Invoke(this, e);
    }

    /// <summary>
    /// Handle GlobalKeyboardHook events
    /// </summary>
    private void OnKeyboardHookEvent(int vkCode, bool isKeyDown)
    {
        if (isKeyDown)
        {
            _logger.LogDebug("HYBRID: KeyboardHook event - VK_{VkCode:X2} down", vkCode);

            // Enhanced single modifier detection
            if (IsSingleModifierVK(vkCode))
            {
                var modifierName = GetModifierNameFromVK(vkCode);

                // Delay to avoid immediate trigger
                Task.Delay(50).ContinueWith(_ =>
                {
                    CheckSingleModifierPress(modifierName);
                });
            }
        }
    }

    /// <summary>
    /// Check if VK code is a single modifier
    /// </summary>
    private bool IsSingleModifierVK(int vkCode)
    {
        return vkCode switch
        {
            0x11 => true, // VK_CONTROL
            0x10 => true, // VK_SHIFT
            0x12 => true, // VK_MENU (Alt)
            0x5B => true, // VK_LWIN
            0x5C => true, // VK_RWIN
            _ => false
        };
    }

    /// <summary>
    /// Get modifier name from VK code
    /// </summary>
    private string GetModifierNameFromVK(int vkCode)
    {
        return vkCode switch
        {
            0x11 => "ctrl",
            0x10 => "shift",
            0x12 => "alt",
            0x5B or 0x5C => "win",
            _ => "unknown"
        };
    }

    /// <summary>
    /// Check single modifier press
    /// </summary>
    private void CheckSingleModifierPress(string modifierName)
    {
        try
        {
            // Find registered single modifier hotkeys
            var matchingHotkeys = _singleModifierShortcuts
                .Where(name => _registeredShortcuts.ContainsKey(name))
                .Where(name => _registeredShortcuts[name].ShortcutText.ToLowerInvariant().Contains(modifierName))
                .ToList();

            foreach (var hotkeyName in matchingHotkeys)
            {
                var hotkeyInfo = _registeredShortcuts[hotkeyName];
                _logger.LogInformation("HYBRID: Single modifier match - '{Name}' = '{Shortcut}'",
                    hotkeyName, hotkeyInfo.ShortcutText);

                var args = new HotkeyPressedEventArgs
                {
                    Action = hotkeyName,
                    Shortcut = hotkeyInfo.ShortcutText,
                    Timestamp = DateTime.Now
                };
                HotkeyPressed?.Invoke(this, args);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "HYBRID: Error checking single modifier press");
        }
    }

    /// <summary>
    /// Get registered hotkeys
    /// </summary>
    public Dictionary<string, string> GetRegisteredHotkeys()
    {
        return _registeredShortcuts.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.ShortcutText);
    }

    /// <summary>
    /// Get service statistics
    /// </summary>
    public (int TotalHotkeys, int Combinations, int SingleModifiers) GetStatistics()
    {
        var total = _registeredShortcuts.Count;
        var singleModifiers = _singleModifierShortcuts.Count;
        var combinations = total - singleModifiers;

        return (total, combinations, singleModifiers);
    }

    /// <summary>
    /// Check if service is initialized
    /// </summary>
    public bool IsInitialized => _isInitialized;

    public void Dispose()
    {
        if (!_isDisposed)
        {
            // Unsubscribe from events
            _registerHotkeyService.HotkeyPressed -= OnRegisterHotkeyPressed;
            _keyboardHook.KeyEvent -= OnKeyboardHookEvent;

            // Clear tracking
            _registeredShortcuts.Clear();
            _singleModifierShortcuts.Clear();

            _isDisposed = true;
            _logger.LogInformation("HYBRID: HybridHotkeyService disposed");
        }
    }
}
