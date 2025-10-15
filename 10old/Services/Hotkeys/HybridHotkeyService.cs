using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using AutoTrans.Infrastructure;

namespace AutoTrans.Services.Hotkeys
{
    /// <summary>
    /// Hybrid Hotkey Service - Kết hợp RegisterHotKey API và GlobalKeyboardHook
    /// Sử dụng RegisterHotKey cho combinations (hiệu suất cao)
    /// Sử dụng GlobalKeyboardHook cho single modifiers (tính năng đầy đủ)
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

            // Subscribe to events
            _registerHotkeyService.HotkeyPressed += OnRegisterHotkeyPressed;
            _keyboardHook.KeyEvent += OnKeyboardHookEvent;

            _logger.LogInformation("🔧 HYBRID: HybridHotkeyService created");
        }

        /// <summary>
        /// Initialize hybrid service
        /// </summary>
        public void Initialize(Window window)
        {
            try
            {
                _logger.LogInformation("🔧 HYBRID: Initializing HybridHotkeyService...");

                // Initialize RegisterHotKey service
                _registerHotkeyService.Initialize(window);

                // Start GlobalKeyboardHook
                var hookStarted = _keyboardHook.StartHook();
                if (!hookStarted)
                {
                    _logger.LogWarning("🔧 HYBRID: Failed to start GlobalKeyboardHook, single modifiers may not work");
                }

                _isInitialized = true;
                _logger.LogInformation("✅ HYBRID: HybridHotkeyService initialized successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔧 HYBRID: Failed to initialize HybridHotkeyService");
                throw;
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
                    _logger.LogWarning("🔧 HYBRID: Service not initialized");
                    return false;
                }

                _logger.LogInformation("🔧 HYBRID: Registering hotkey '{Name}' = '{Shortcut}'", name, shortcutText);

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
                _logger.LogError(ex, "🔧 HYBRID: Error registering hotkey '{Name}'", name);
                return false;
            }
        }

        /// <summary>
        /// Unregister hotkey
        /// </summary>
        public void UnregisterHotkey(string name)
        {
            try
            {
                if (_registeredShortcuts.TryGetValue(name, out var hotkeyInfo))
                {
                    if (_singleModifierShortcuts.Contains(name))
                    {
                        // Single modifier - remove from tracking
                        _singleModifierShortcuts.Remove(name);
                        _logger.LogInformation("🔧 HYBRID: Unregistered single modifier '{Name}'", name);
                    }
                    else
                    {
                        // Combination - unregister from Windows API
                        _registerHotkeyService.UnregisterHotkey(name);
                        _logger.LogInformation("🔧 HYBRID: Unregistered combination '{Name}'", name);
                    }

                    _registeredShortcuts.Remove(name);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔧 HYBRID: Error unregistering hotkey '{Name}'", name);
            }
        }

        /// <summary>
        /// Check if shortcut is single modifier
        /// </summary>
        private bool IsSingleModifier(string shortcutText)
        {
            var normalized = shortcutText.Trim().ToLower();
            return normalized is "ctrl" or "shift" or "alt" or "win";
        }

        /// <summary>
        /// Register single modifier using GlobalKeyboardHook
        /// </summary>
        private bool RegisterSingleModifier(string name, string shortcutText)
        {
            try
            {
                var hotkeyInfo = new HotkeyInfo(name, shortcutText, 0, 0);
                _registeredShortcuts[name] = hotkeyInfo;
                _singleModifierShortcuts.Add(name);

                _logger.LogInformation("✅ HYBRID: Single modifier '{Name}' = '{Shortcut}' registered with GlobalKeyboardHook", 
                    name, shortcutText);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔧 HYBRID: Failed to register single modifier '{Name}'", name);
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
                    var hotkeyInfo = new HotkeyInfo(name, shortcutText, 0, 0); // Simplified for now
                    _registeredShortcuts[name] = hotkeyInfo;
                    _logger.LogInformation("✅ HYBRID: Combination '{Name}' = '{Shortcut}' registered with RegisterHotKey API", 
                        name, shortcutText);
                }
                return success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔧 HYBRID: Failed to register combination '{Name}'", name);
                return false;
            }
        }

        /// <summary>
        /// Handle RegisterHotKey events
        /// </summary>
        private void OnRegisterHotkeyPressed(object? sender, HotkeyPressedEventArgs e)
        {
            _logger.LogDebug("🔧 HYBRID: RegisterHotKey event - '{Name}' = '{Shortcut}'", e.Name, e.ShortcutText);
            HotkeyPressed?.Invoke(this, e);
        }

        /// <summary>
        /// Handle GlobalKeyboardHook events
        /// </summary>
        private void OnKeyboardHookEvent(int vkCode, bool isKeyDown)
        {
            if (isKeyDown)
            {
                _logger.LogDebug("🔧 HYBRID: KeyboardHook event - VK_{VkCode:X2} down", vkCode);

                // Enhanced single modifier detection
                if (IsSingleModifierVK(vkCode))
                {
                    var modifierName = GetModifierNameFromVK(vkCode);

                    // Delay để tránh trigger ngay lập tức
                    Task.Delay(50).ContinueWith(_ =>
                    {
                        CheckSingleModifierPress(modifierName);
                    });
                }
            }
        }

        /// <summary>
        /// Check if VK code is single modifier
        /// </summary>
        private bool IsSingleModifierVK(int vkCode)
        {
            return vkCode switch
            {
                0xA2 or 0xA3 => true, // Left/Right Ctrl
                0xA0 or 0xA1 => true, // Left/Right Shift  
                0xA4 or 0xA5 => true, // Left/Right Alt
                0x5B or 0x5C => true, // Left/Right Win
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
                0xA2 or 0xA3 => "Ctrl",
                0xA0 or 0xA1 => "Shift",
                0xA4 or 0xA5 => "Alt", 
                0x5B or 0x5C => "Win",
                _ => "Unknown"
            };
        }

        /// <summary>
        /// Check and fire single modifier press - DISPATCH TO UI THREAD
        /// </summary>
        private void CheckSingleModifierPress(string modifierName)
        {
            // Find registered single modifier shortcuts
            var matchingShortcuts = _singleModifierShortcuts
                .Where(name => _registeredShortcuts.TryGetValue(name, out var info) &&
                              info.ShortcutText.Equals(modifierName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var shortcutName in matchingShortcuts)
            {
                if (_registeredShortcuts.TryGetValue(shortcutName, out var hotkeyInfo))
                {
                    _logger.LogInformation("🔥 HYBRID: Single modifier triggered - '{Name}' = '{Shortcut}'",
                        shortcutName, hotkeyInfo.ShortcutText);

                    var eventArgs = new HotkeyPressedEventArgs(shortcutName, hotkeyInfo.ShortcutText);

                    // DISPATCH TO UI THREAD để tránh cross-thread access error
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        HotkeyPressed?.Invoke(this, eventArgs);
                    });
                }
            }
        }

        /// <summary>
        /// Dispose resources
        /// </summary>
        public void Dispose()
        {
            if (!_isDisposed)
            {
                _keyboardHook?.Dispose();
                _registerHotkeyService?.Dispose();
                _isDisposed = true;
                _logger.LogInformation("🔧 HYBRID: HybridHotkeyService disposed");
            }
        }
    }
}
