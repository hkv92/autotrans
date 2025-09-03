using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using AutoTrans.Infrastructure.Utils;

namespace AutoTrans.Infrastructure.Services
{
    /// <summary>
    /// Enhanced ShortcutService với GlobalKeyboardHook và Fn learning capabilities
    /// Migrated from 3old enterprise implementation
    /// </summary>
    public class ShortcutService : IShortcutService, IDisposable
    {
        private readonly ILogger<ShortcutService> _logger;
        private readonly GlobalKeyboardHook _keyboardHook;
        private readonly Dictionary<string, ShortcutConfiguration> _registeredShortcuts;
        
        // Service state
        private bool _isRunning = false;
        private bool _isDisposed = false;
        private bool _isShortcutMatchingPaused = false;
        


        // Capture state (3old pattern)
        private bool _isCapturingShortcut = false;
        private readonly HashSet<int> _pressedKeys = new();
        private readonly object _captureStateLock = new();

        // Capture session key counter (session-based, no timeout)
        private readonly Dictionary<int, int> _captureSessionKeyCount = new();

        // Double-press detection state (enhanced with 1kn.md logic)
        private readonly Dictionary<int, DateTime> _lastKeyPressTime = new();
        private readonly Dictionary<int, DateTime> _lastKeyReleaseTime = new(); // Track KeyUp for proper double-press detection
        private readonly Dictionary<int, int> _keyPressCount = new();
        private readonly TimeSpan _doublePressTimeout = TimeSpan.FromMilliseconds(500); // Chuẩn 1kn.md timing
        private readonly object _doublePressLock = new();

        // Modifier keys that support double-press (legacy support)
        private readonly HashSet<int> _doublePressModifiers = new()
        {
            0xA0, 0xA1, // Left/Right Shift
            0xA2, 0xA3, // Left/Right Ctrl
            0xA4, 0xA5, // Left/Right Alt
            0x5B, 0x5C  // Left/Right Win
        };

        // Universal double-press support - ALL keys can be double-pressed
        private readonly bool _universalDoublePressEnabled = true;

        // Events
        public event EventHandler<ShortcutPressedEventArgs>? ShortcutPressed;
        public event EventHandler<ShortcutClearedEventArgs>? ShortcutCleared;
        public event EventHandler<ShortcutDisplayUpdateEventArgs>? ShortcutDisplayUpdate;
        public event EventHandler<string>? DebugMessage;

        public event EventHandler<KeyboardDebugEventArgs>? KeyboardDebugMessage;
        public event EventHandler<ShortcutCapturedEventArgs>? ShortcutCaptured;

        // Properties
        public bool IsRunning => _isRunning;

        public ShortcutService(ILogger<ShortcutService> logger)
        {
            _logger = logger;
            _registeredShortcuts = new Dictionary<string, ShortcutConfiguration>();
            
            // Initialize GlobalKeyboardHook
            _keyboardHook = new GlobalKeyboardHook(_logger);
            
            // Wire up events
            _keyboardHook.KeyEvent += OnKeyEvent;
            _keyboardHook.DebugMessage += OnKeyboardDebugMessage;
            
            _logger.LogInformation("✅ ShortcutService initialized with GlobalKeyboardHook");
        }

        /// <summary>
        /// Start shortcut monitoring service
        /// </summary>
        public async Task<bool> StartAsync()
        {
            try
            {
                if (_isRunning)
                {
                    _logger.LogWarning("ShortcutService already running");
                    return true;
                }

                _logger.LogInformation("Starting ShortcutService...");
                
                // Start keyboard hook
                var hookStarted = _keyboardHook.StartHook();
                if (!hookStarted)
                {
                    _logger.LogError("Failed to start GlobalKeyboardHook");
                    return false;
                }

                _isRunning = true;
                _logger.LogInformation("✅ ShortcutService started successfully");
                
                // Fire debug message
                DebugMessage?.Invoke(this, "🚀 ShortcutService started with global keyboard monitoring");
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting ShortcutService");
                return false;
            }
        }

        /// <summary>
        /// Stop shortcut monitoring service
        /// </summary>
        public async Task<bool> StopAsync()
        {
            try
            {
                if (!_isRunning)
                {
                    _logger.LogWarning("ShortcutService not running");
                    return true;
                }

                _logger.LogInformation("Stopping ShortcutService...");
                

                
                // Stop keyboard hook
                _keyboardHook.StopHook();
                
                _isRunning = false;
                _logger.LogInformation("✅ ShortcutService stopped");
                
                DebugMessage?.Invoke(this, "✅ ShortcutService stopped");
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping ShortcutService");
                return false;
            }
        }



        /// <summary>
        /// Handle keyboard events from GlobalKeyboardHook
        /// </summary>
        private void OnKeyEvent(int keyCode, bool isKeyDown)
        {
            try
            {
                // LOG: Track all key events, especially VK_255
                if (keyCode == 255 || keyCode >= 230)
                {
                    _logger.LogInformation("🔍 SHORTCUT SERVICE: Received key event - VK={KeyCode} (0x{KeyCode:X2}), Direction={Direction}",
                        keyCode, keyCode, isKeyDown ? "DOWN" : "UP");
                }
                else
                {
                    _logger.LogDebug("🔍 SHORTCUT SERVICE: Received key event - VK={KeyCode} (0x{KeyCode:X2}), Direction={Direction}",
                        keyCode, keyCode, isKeyDown ? "DOWN" : "UP");
                }

                // Bridge special VK codes to dialog (even when shortcut matching is paused)
                if (keyCode == 255 && isKeyDown)
                {
                    var debugArgs = new KeyboardDebugEventArgs
                    {
                        Message = $"Bridge VK_255 to dialog",
                        Data = new Dictionary<string, object>
                        {
                            ["VirtualKeyCode"] = keyCode,
                            ["KeyName"] = "VK_255",
                            ["IsKeyDown"] = isKeyDown
                        }
                    };
                    KeyboardDebugMessage?.Invoke(this, debugArgs);
                    _logger.LogInformation("🔍 BRIDGE: VK_255 bridged to dialog");
                }

                // Handle capture mode (3old pattern)
                if (_isCapturingShortcut)
                {
                    _logger.LogDebug("🔍 CAPTURE MODE: Handling capture mode for key {KeyCode}", keyCode);
                    HandleCaptureMode(keyCode, isKeyDown);
                    return;
                }

                // DEBUG: Log shortcut matching attempt
                _logger.LogDebug("🔍 SHORTCUT MATCHING: Checking for registered shortcuts. Total registered: {Count}",
                    _registeredShortcuts.Count);

                foreach (var shortcut in _registeredShortcuts)
                {
                    _logger.LogDebug("🔍 REGISTERED: {Name} -> {DisplayText}", shortcut.Key, shortcut.Value.DisplayText);
                }

                // Implement shortcut matching logic
                if (isKeyDown)
                {
                    // Universal double-press detection for ALL keys - SKIP if capturing shortcut
                    if (_universalDoublePressEnabled && !_isCapturingShortcut)
                    {
                        var doublePressDetected = CheckUniversalDoublePressInNormalMode(keyCode);
                        if (doublePressDetected)
                        {
                            var keyDisplayName = GetKeyDisplayName(keyCode);
                            _logger.LogInformation("🔄 UNIVERSAL DOUBLE-PRESS: Double {KeyName} detected (VK_{KeyCode})", keyDisplayName, keyCode);

                            // Create double-press shortcut string with space
                            var doublePressShortcut = $"Double {keyDisplayName}";

                            // Check if this double-press matches any registered shortcut OR trigger default translation
                            CheckUniversalDoublePressShortcutMatch(doublePressShortcut, keyCode);
                            return; // Don't process as normal key
                        }
                    }

                    // Legacy: Check for double-press on modifier keys in normal mode (backward compatibility)
                    else if (_doublePressModifiers.Contains(keyCode))
                    {
                        var doublePressDetected = CheckDoublePressInNormalMode(keyCode);
                        if (doublePressDetected)
                        {
                            _logger.LogInformation("🔄 DOUBLE-PRESS NORMAL: {KeyName}+{KeyName} detected", GetModifierName(keyCode), GetModifierName(keyCode));

                            // Check if this double-press matches any registered shortcut
                            var doublePressShortcut = $"{GetModifierName(keyCode)}+{GetModifierName(keyCode)}";
                            CheckDoublePressShortcutMatch(doublePressShortcut, keyCode);
                            return; // Don't process as normal key
                        }
                    }

                    // Add to pressed keys for combination tracking
                    _pressedKeys.Add(keyCode);
                    _logger.LogDebug("🔍 MATCHING: Key {KeyCode} pressed, total pressed: [{Keys}]",
                        keyCode, string.Join(", ", _pressedKeys));
                }
                else
                {
                    // KeyUp event - track release time for proper double-press detection (3old logic)
                    lock (_doublePressLock)
                    {
                        _lastKeyReleaseTime[keyCode] = DateTime.UtcNow;
                        _logger.LogDebug("🔍 KEY UP: Track release time for VK_{KeyCode}", keyCode);
                    }

                    // Key released - check if current combination matches any registered shortcut
                    if (_pressedKeys.Count > 0)
                    {
                        _logger.LogDebug("🔍 MATCHING: Key {KeyCode} released, checking combination: [{Keys}]",
                            keyCode, string.Join(", ", _pressedKeys));

                        // Check shortcut match synchronously
                        CheckShortcutMatch();
                    }

                    // Remove from pressed keys
                    _pressedKeys.Remove(keyCode);
                }

                _logger.LogDebug("🔍 KEY EVENT: Processed key {KeyCode} ({Direction})", keyCode, isKeyDown ? "Down" : "Up");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling key event");
            }
        }

        /// <summary>
        /// Handle key events during capture mode (3old pattern)
        /// </summary>
        private void HandleCaptureMode(int keyCode, bool isKeyDown)
        {
            try
            {
                lock (_captureStateLock)
                {
                    // Special handling for Delete and Backspace keys - treat as clear/reset actions
                    if (isKeyDown && (keyCode == 0x2E || keyCode == 0x08)) // Delete or Backspace
                    {
                        var keyName = keyCode == 0x2E ? "Delete" : "Backspace";
                        _logger.LogInformation("🗑️ CAPTURE CLEAR: {KeyName} pressed - clearing shortcut", keyName);

                        // Clear current pressed keys and session state
                        _pressedKeys.Clear();
                        _captureSessionKeyCount.Clear();

                        // Fire clear event to reset UI
                        ShortcutCleared?.Invoke(this, new ShortcutClearedEventArgs
                        {
                            ClearKey = keyCode,
                            KeyName = keyName,
                            Timestamp = DateTime.UtcNow
                        });

                        _logger.LogInformation("🗑️ CAPTURE: Shortcut cleared via {KeyName}, session state reset", keyName);
                        DebugMessage?.Invoke(this, $"🗑️ SHORTCUT CLEARED: {keyName}");
                        return; // Don't process as normal capture
                    }

                    if (isKeyDown)
                    {
                        // Universal double-press detection in capture mode (session-based, no timeout)
                        if (_universalDoublePressEnabled)
                        {
                            var currentCount = _captureSessionKeyCount.GetValueOrDefault(keyCode, 0) + 1;
                            _captureSessionKeyCount[keyCode] = Math.Min(currentCount, 2); // Cap at 2

                            var keyDisplayName = GetKeyDisplayName(keyCode);
                            _logger.LogInformation("🔄 UNIVERSAL SESSION COUNT: {KeyName} (VK_{KeyCode}) pressed {Count} times in capture session",
                                keyDisplayName, keyCode, currentCount);

                            if (currentCount == 2)
                            {
                                _logger.LogInformation("🔄 UNIVERSAL SESSION DOUBLE-PRESS: Double{KeyName} detected (session-based, VK_{KeyCode})",
                                    keyDisplayName, keyCode);

                                // ACCUMULATION MODE: Set double-press in pressed keys
                                _pressedKeys.Clear(); // Clear previous state
                                _pressedKeys.Add(keyCode); // Add first
                                _pressedKeys.Add(keyCode); // Add second (conceptual double)

                                // Fire real-time display update event with double-press marker
                                var doublePressSet = new HashSet<int>();
                                doublePressSet.Add(keyCode);
                                doublePressSet.Add(-keyCode); // Negative as duplicate marker

                                ShortcutDisplayUpdate?.Invoke(this, new ShortcutDisplayUpdateEventArgs(doublePressSet));

                                _logger.LogInformation("🎯 UNIVERSAL SESSION ACCUMULATION: Double{KeyName} accumulated with marker", keyDisplayName);
                                return; // Don't process as normal key
                            }
                            else if (currentCount > 2)
                            {
                                // Already in double-press state, don't change anything
                                _logger.LogDebug("🔄 UNIVERSAL SESSION CAP: {KeyName} already in double-press state, ignoring additional press", keyDisplayName);
                                return; // Don't process additional presses
                            }
                        }
                        // Legacy: Check for double-press on modifier keys (session-based, no timeout)
                        else if (_doublePressModifiers.Contains(keyCode))
                        {
                            var currentCount = _captureSessionKeyCount.GetValueOrDefault(keyCode, 0) + 1;
                            _captureSessionKeyCount[keyCode] = Math.Min(currentCount, 2); // Cap at 2

                            _logger.LogInformation("🔄 SESSION COUNT: {KeyName} pressed {Count} times in current capture session",
                                GetModifierName(keyCode), currentCount);

                            if (currentCount == 2)
                            {
                                _logger.LogInformation("🔄 SESSION DOUBLE-PRESS: {KeyName}+{KeyName} detected (session-based)", GetModifierName(keyCode), GetModifierName(keyCode));

                                // ACCUMULATION MODE: Set double-press in pressed keys
                                _pressedKeys.Clear(); // Clear previous state
                                _pressedKeys.Add(keyCode); // Add first
                                _pressedKeys.Add(keyCode); // Add second (conceptual double)

                                // Fire real-time display update event with 2 keys - use List to allow duplicates
                                var doublePressKeys = new List<int> { keyCode, keyCode };
                                var doublePressSet = new HashSet<int>();

                                // Add special marker for duplicate detection
                                doublePressSet.Add(keyCode);
                                doublePressSet.Add(-keyCode); // Negative as duplicate marker

                                ShortcutDisplayUpdate?.Invoke(this, new ShortcutDisplayUpdateEventArgs(doublePressSet));

                                _logger.LogInformation("🎯 SESSION ACCUMULATION: Double-press accumulated - {KeyName}+{KeyName} with {Count} keys",
                                    GetModifierName(keyCode), GetModifierName(keyCode), doublePressKeys.Count);
                                return; // Don't process as normal key
                            }
                            else if (currentCount > 2)
                            {
                                // Already in double-press state, don't change anything
                                _logger.LogDebug("🔄 SESSION CAP: {KeyName} already in double-press state, ignoring additional press", GetModifierName(keyCode));
                                return; // Don't process additional presses
                            }
                        }

                        // Add key to pressed set (accumulation mode) - only for non-double-press modifiers or first press
                        var isModifier = _doublePressModifiers.Contains(keyCode);
                        var sessionCount = _captureSessionKeyCount.GetValueOrDefault(keyCode, 0);

                        if (!isModifier || sessionCount == 0)
                        {
                            // First press of modifier or non-modifier key
                            _pressedKeys.Add(keyCode);

                            // Update session count for non-modifier keys or first press of modifier
                            if (!isModifier)
                            {
                                _captureSessionKeyCount[keyCode] = _captureSessionKeyCount.GetValueOrDefault(keyCode, 0) + 1;
                            }

                            _logger.LogDebug("🔍 SESSION ACCUMULATION: Key pressed - {KeyCode} (0x{KeyCode:X2}), total keys: {Count}, session count: {SessionCount}",
                                keyCode, keyCode, _pressedKeys.Count, _captureSessionKeyCount.GetValueOrDefault(keyCode, 0));

                            // Fire real-time display update event
                            var currentKeys = new HashSet<int>(_pressedKeys);
                            ShortcutDisplayUpdate?.Invoke(this, new ShortcutDisplayUpdateEventArgs(currentKeys));
                        }
                        else
                        {
                            _logger.LogDebug("🔍 SESSION SKIP: Modifier {KeyName} already processed in double-press logic", GetModifierName(keyCode));
                        }
                    }
                    else
                    {
                        // Key released - in accumulation mode, we DON'T fire capture event
                        // Just log the release, keep keys accumulated until focus lost or click outside
                        _logger.LogDebug("🔍 ACCUMULATION: Key released - {KeyCode} (0x{KeyCode:X2}), keeping in accumulation", keyCode, keyCode);

                        // Note: We don't remove from _pressedKeys in accumulation mode
                        // Keys stay accumulated until ConfirmCapturedShortcut() is called
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling capture mode");
            }
        }

        /// <summary>
        /// Handle debug messages from GlobalKeyboardHook
        /// </summary>
        private void OnKeyboardDebugMessage(string message)
        {
            DebugMessage?.Invoke(this, $"🔧 KEYBOARD: {message}");
        }

        /// <summary>
        /// Check if current pressed keys match any registered shortcut
        /// </summary>
        private void CheckShortcutMatch()
        {
            try
            {
                // Skip matching if paused (for capture mode)
                if (_isShortcutMatchingPaused)
                {
                    _logger.LogDebug("🔍 MATCH CHECK: Skipped - shortcut matching is paused");
                    return;
                }

                if (_pressedKeys.Count == 0)
                {
                    _logger.LogDebug("🔍 MATCH CHECK: No pressed keys to check");
                    return;
                }

                // Convert current pressed keys to shortcut string
                var currentShortcut = ConvertKeysToShortcutString(_pressedKeys);
                _logger.LogInformation("🔍 MATCH CHECK: Current combination = '{Shortcut}'", currentShortcut);

                if (string.IsNullOrEmpty(currentShortcut))
                {
                    _logger.LogDebug("🔍 MATCH CHECK: Could not convert keys to shortcut string");
                    return;
                }

                // Check against all registered shortcuts
                foreach (var registeredShortcut in _registeredShortcuts)
                {
                    var registeredText = registeredShortcut.Value.DisplayText;
                    _logger.LogInformation("🔍 MATCH CHECK: Comparing '{Current}' vs '{Registered}' ({Name})",
                        currentShortcut, registeredText, registeredShortcut.Key);

                    // Normalize both strings for comparison (handle special key format consistency)
                    var normalizedCurrent = NormalizeShortcutString(currentShortcut);
                    var normalizedRegistered = NormalizeShortcutString(registeredText);

                    // Log character-by-character comparison for debugging
                    if (currentShortcut != registeredText)
                    {
                        _logger.LogDebug("🔍 STRING DIFF: Current='{Current}' (len={CurrentLen}), Registered='{Registered}' (len={RegisteredLen})",
                            currentShortcut, currentShortcut.Length, registeredText, registeredText.Length);
                        _logger.LogDebug("🔍 NORMALIZED: Current='{NormalizedCurrent}', Registered='{NormalizedRegistered}'",
                            normalizedCurrent, normalizedRegistered);
                    }

                    // Try both exact match and normalized match
                    bool isMatch = string.Equals(currentShortcut, registeredText, StringComparison.OrdinalIgnoreCase) ||
                                   string.Equals(normalizedCurrent, normalizedRegistered, StringComparison.OrdinalIgnoreCase);

                    if (isMatch)
                    {
                        _logger.LogInformation("🎯 SHORTCUT MATCH: Found match for '{Shortcut}' -> {Name}",
                            currentShortcut, registeredShortcut.Key);

                        // Fire shortcut pressed event
                        var eventArgs = new ShortcutPressedEventArgs
                        {
                            ShortcutName = registeredShortcut.Key,
                            Shortcut = new ShortcutDefinition
                            {
                                Name = registeredShortcut.Key,
                                Description = $"Shortcut: {registeredText}"
                            },
                            Keys = new HashSet<int>(_pressedKeys),
                            Timestamp = DateTime.UtcNow
                        };

                        _logger.LogInformation("🔥 FIRING SHORTCUT: {Name} with {KeyCount} keys",
                            registeredShortcut.Key, _pressedKeys.Count);

                        ShortcutPressed?.Invoke(this, eventArgs);
                        DebugMessage?.Invoke(this, $"🎯 SHORTCUT TRIGGERED: {registeredShortcut.Key}");

                        return; // Stop checking after first match
                    }
                }

                _logger.LogDebug("🔍 MATCH CHECK: No match found for '{Shortcut}'", currentShortcut);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking shortcut match");
            }
        }



        /// <summary>
        /// Universal double-press detection for ALL keys (Enhanced with 3old logic)
        /// CHỈ detect double-press khi:
        /// 1. Time diff trong khoảng cho phép
        /// 2. Có KeyUp giữa 2 lần KeyDown (lastReleaseTime > lastPressTime)
        /// </summary>
        private bool CheckUniversalDoublePressInNormalMode(int keyCode)
        {
            lock (_doublePressLock)
            {
                var now = DateTime.UtcNow;

                if (_lastKeyPressTime.TryGetValue(keyCode, out var lastPressTime) &&
                    _lastKeyReleaseTime.TryGetValue(keyCode, out var lastReleaseTime))
                {
                    var timeDiff = now - lastPressTime;

                    // CHỈ detect double-press khi:
                    // 1. Time diff trong khoảng cho phép
                    // 2. Có KeyUp giữa 2 lần KeyDown (lastReleaseTime > lastPressTime)
                    if (timeDiff <= _doublePressTimeout && lastReleaseTime > lastPressTime)
                    {
                        // Double-press thật sự detected
                        _lastKeyPressTime.Remove(keyCode);
                        _lastKeyReleaseTime.Remove(keyCode);
                        _keyPressCount.Remove(keyCode);

                        var keyDisplayName = GetKeyDisplayName(keyCode);
                        _logger.LogInformation("🔄 UNIVERSAL DOUBLE-PRESS: REAL Double{KeyName} detected (VK_{KeyCode}, time: {TimeDiff}ms, có KeyUp)",
                            keyDisplayName, keyCode, timeDiff.TotalMilliseconds);

                        return true;
                    }
                    else if (timeDiff <= _doublePressTimeout)
                    {
                        // Key repeat bỏ qua (KHÔNG có KeyUp)
                        _logger.LogDebug("🔄 KEY REPEAT: VK_{KeyCode} key repeat ignored (time: {TimeDiff}ms, KHÔNG có KeyUp)",
                            keyCode, timeDiff.TotalMilliseconds);
                    }
                    else
                    {
                        // Too much time passed, reset
                        _logger.LogDebug("🔄 TIMEOUT: VK_{KeyCode} timeout ({TimeDiff}ms > {Timeout}ms), reset counter",
                            keyCode, timeDiff.TotalMilliseconds, _doublePressTimeout.TotalMilliseconds);
                    }
                }

                // Update last press time
                _lastKeyPressTime[keyCode] = now;
                return false;
            }
        }

        /// <summary>
        /// Check for double-press in normal mode (Legacy for modifiers, enhanced with 3old logic)
        /// CHỈ detect double-press khi:
        /// 1. Time diff trong khoảng cho phép
        /// 2. Có KeyUp giữa 2 lần KeyDown (lastReleaseTime > lastPressTime)
        /// </summary>
        private bool CheckDoublePressInNormalMode(int keyCode)
        {
            lock (_doublePressLock)
            {
                var now = DateTime.UtcNow;

                if (_lastKeyPressTime.TryGetValue(keyCode, out var lastPressTime) &&
                    _lastKeyReleaseTime.TryGetValue(keyCode, out var lastReleaseTime))
                {
                    var timeDiff = now - lastPressTime;

                    // CHỈ detect double-press khi:
                    // 1. Time diff trong khoảng cho phép
                    // 2. Có KeyUp giữa 2 lần KeyDown (lastReleaseTime > lastPressTime)
                    if (timeDiff <= _doublePressTimeout && lastReleaseTime > lastPressTime)
                    {
                        // Double-press thật sự detected
                        _lastKeyPressTime.Remove(keyCode);
                        _lastKeyReleaseTime.Remove(keyCode);
                        _keyPressCount.Remove(keyCode);

                        _logger.LogInformation("🔄 DOUBLE-PRESS: REAL {KeyName} double-press detected in normal mode (time: {TimeDiff}ms, có KeyUp)",
                            GetModifierName(keyCode), timeDiff.TotalMilliseconds);

                        return true;
                    }
                    else if (timeDiff <= _doublePressTimeout)
                    {
                        // Key repeat bỏ qua (KHÔNG có KeyUp)
                        _logger.LogDebug("🔄 KEY REPEAT: {KeyName} key repeat ignored (time: {TimeDiff}ms, KHÔNG có KeyUp)",
                            GetModifierName(keyCode), timeDiff.TotalMilliseconds);
                    }
                    else
                    {
                        // Too much time passed, reset
                        _logger.LogDebug("🔄 TIMEOUT: {KeyName} timeout ({TimeDiff}ms > {Timeout}ms), reset",
                            GetModifierName(keyCode), timeDiff.TotalMilliseconds, _doublePressTimeout.TotalMilliseconds);
                    }
                }

                // Update last press time
                _lastKeyPressTime[keyCode] = now;
                return false;
            }
        }

        /// <summary>
        /// Check if universal double-press shortcut matches any registered shortcut OR trigger default translation
        /// </summary>
        private void CheckUniversalDoublePressShortcutMatch(string doublePressShortcut, int keyCode)
        {
            try
            {
                // Skip if shortcut matching is paused (for capture mode)
                if (_isShortcutMatchingPaused)
                {
                    _logger.LogDebug("🔍 UNIVERSAL DOUBLE-PRESS MATCH: Skipped - shortcut matching is paused");
                    return;
                }
                _logger.LogInformation("🔍 UNIVERSAL DOUBLE-PRESS MATCH: Checking '{DoublePressShortcut}' (VK_{KeyCode})", doublePressShortcut, keyCode);

                // First, check against registered shortcuts
                foreach (var registeredShortcut in _registeredShortcuts)
                {
                    var registeredText = registeredShortcut.Value.DisplayText;

                    // Exact match: 'DoubleA' matches 'DoubleA'
                    if (string.Equals(doublePressShortcut, registeredText, StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogInformation("🎯 REGISTERED MATCH: '{DoublePressShortcut}' matches registered '{RegisteredText}' -> {Name}",
                            doublePressShortcut, registeredText, registeredShortcut.Key);

                        // Fire registered shortcut event
                        var eventArgs = new ShortcutPressedEventArgs
                        {
                            ShortcutName = registeredShortcut.Key,
                            Shortcut = new ShortcutDefinition
                            {
                                Name = registeredShortcut.Key,
                                Description = $"Universal double-press: {doublePressShortcut}"
                            },
                            Keys = new HashSet<int> { keyCode, -keyCode }, // Use negative as double marker
                            Timestamp = DateTime.UtcNow
                        };

                        ShortcutPressed?.Invoke(this, eventArgs);
                        DebugMessage?.Invoke(this, $"🎯 REGISTERED DOUBLE-PRESS: {registeredShortcut.Key}");
                        return; // Stop after registered match
                    }
                }

                // No registered shortcut found - trigger DEFAULT TRANSLATION for any double-press
                _logger.LogInformation("🚀 DEFAULT TRANSLATION: No registered shortcut for '{DoublePressShortcut}', triggering default translation", doublePressShortcut);

                // Fire default translation event
                var defaultEventArgs = new ShortcutPressedEventArgs
                {
                    ShortcutName = "translation", // Default to translation
                    Shortcut = new ShortcutDefinition
                    {
                        Name = "translation",
                        Description = $"Universal double-press translation: {doublePressShortcut}"
                    },
                    Keys = new HashSet<int> { keyCode, -keyCode }, // Use negative as double marker
                    Timestamp = DateTime.UtcNow
                };

                _logger.LogInformation("🔥 FIRING DEFAULT TRANSLATION: {DoublePressShortcut} -> translation workflow", doublePressShortcut);
                ShortcutPressed?.Invoke(this, defaultEventArgs);
                DebugMessage?.Invoke(this, $"🚀 UNIVERSAL DOUBLE-PRESS: {doublePressShortcut} -> Translation");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking universal double-press shortcut match");
            }
        }

        /// <summary>
        /// Get display name for any key (universal key name mapping)
        /// </summary>
        private string GetKeyDisplayName(int keyCode)
        {
            // Use existing VK mapping logic from ShortcutCaptureDialog
            return keyCode switch
            {
                // Letters (A-Z)
                >= 65 and <= 90 => $"{(char)keyCode}",

                // Numbers (0-9)
                >= 48 and <= 57 => $"{keyCode - 48}",

                // Function keys (F1-F12)
                >= 112 and <= 123 => $"F{keyCode - 111}",

                // Arrow keys
                37 => "Left",
                38 => "Up",
                39 => "Right",
                40 => "Down",

                // Common keys
                8 => "Backspace",
                9 => "Tab",
                13 => "Enter",
                16 => "Shift",
                17 => "Ctrl",
                18 => "Alt",
                20 => "CapsLock",
                27 => "Esc",
                32 => "Space",

                // Punctuation
                186 => "Semicolon",
                187 => "Equals",
                188 => "Comma",
                189 => "Minus",
                190 => "Period",
                191 => "Slash",
                192 => "Backtick",
                219 => "LeftBracket",
                220 => "Backslash",
                221 => "RightBracket",
                222 => "Apostrophe",

                // Fallback
                _ => $"VK_{keyCode}"
            };
        }

        /// <summary>
        /// Check if double-press shortcut matches any registered shortcut
        /// </summary>
        private void CheckDoublePressShortcutMatch(string doublePressShortcut, int keyCode)
        {
            try
            {
                _logger.LogInformation("🔍 DOUBLE-PRESS MATCH: Checking '{DoublePressShortcut}' against registered shortcuts", doublePressShortcut);

                var modifierName = GetModifierName(keyCode);

                // Check against all registered shortcuts
                foreach (var registeredShortcut in _registeredShortcuts)
                {
                    var registeredText = registeredShortcut.Value.DisplayText;
                    _logger.LogInformation("🔍 DOUBLE-PRESS CHECK: Comparing '{Current}' vs '{Registered}' ({Name})",
                        doublePressShortcut, registeredText, registeredShortcut.Key);

                    bool isMatch = false;

                    // Exact match: 'Ctrl+Ctrl' matches 'Ctrl+Ctrl'
                    if (string.Equals(doublePressShortcut, registeredText, StringComparison.OrdinalIgnoreCase))
                    {
                        isMatch = true;
                        _logger.LogInformation("🎯 EXACT MATCH: '{DoublePressShortcut}' == '{RegisteredText}'",
                            doublePressShortcut, registeredText);
                    }
                    // Smart match: 'Ctrl+Ctrl' also matches 'Ctrl' (single modifier)
                    else if (string.Equals(modifierName, registeredText, StringComparison.OrdinalIgnoreCase))
                    {
                        isMatch = true;
                        _logger.LogInformation("🎯 SMART MATCH: Double-press '{DoublePressShortcut}' matches single '{RegisteredText}'",
                            doublePressShortcut, registeredText);
                    }

                    if (isMatch)
                    {
                        _logger.LogInformation("🎯 DOUBLE-PRESS MATCH: Found match for '{Shortcut}' -> {Name}",
                            doublePressShortcut, registeredShortcut.Key);

                        // Fire shortcut pressed event
                        var eventArgs = new ShortcutPressedEventArgs
                        {
                            ShortcutName = registeredShortcut.Key,
                            Shortcut = new ShortcutDefinition
                            {
                                Name = registeredShortcut.Key,
                                Description = $"Double-press shortcut: {doublePressShortcut}"
                            },
                            Keys = new HashSet<int> { keyCode }, // Single key for double-press
                            Timestamp = DateTime.UtcNow
                        };

                        _logger.LogInformation("🔥 FIRING DOUBLE-PRESS: {Name} with double-press {KeyName}",
                            registeredShortcut.Key, GetModifierName(keyCode));

                        ShortcutPressed?.Invoke(this, eventArgs);
                        DebugMessage?.Invoke(this, $"🎯 DOUBLE-PRESS TRIGGERED: {registeredShortcut.Key}");

                        return; // Stop checking after first match
                    }
                }

                _logger.LogDebug("🔍 DOUBLE-PRESS: No match found for '{DoublePressShortcut}'", doublePressShortcut);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking double-press shortcut match");
            }
        }

        /// <summary>
        /// Get modifier key name for display
        /// </summary>
        private string GetModifierName(int keyCode)
        {
            return keyCode switch
            {
                0xA0 or 0xA1 => "Shift",
                0xA2 or 0xA3 => "Ctrl",
                0xA4 or 0xA5 => "Alt",
                0x5B or 0x5C => "Win",
                _ => $"Key{keyCode}"
            };
        }

        /// <summary>
        /// Convert key codes to shortcut string for matching
        /// </summary>
        private string ConvertKeysToShortcutString(HashSet<int> keys)
        {
            try
            {
                if (keys.Count == 0) return string.Empty;

                // Check for duplicate marker (negative key code)
                var positiveKeys = keys.Where(k => k > 0).ToList();
                var negativeKeys = keys.Where(k => k < 0).Select(k => -k).ToList();

                // Universal double-press detection: If we have both positive and negative of same key
                foreach (var positiveKey in positiveKeys)
                {
                    if (negativeKeys.Contains(positiveKey))
                    {
                        // Universal double-press format: "Double X"
                        if (_universalDoublePressEnabled)
                        {
                            var keyDisplayName = GetKeyDisplayName(positiveKey);
                            var doublePressResult = $"Double {keyDisplayName}";
                            _logger.LogInformation("🔄 UNIVERSAL CONVERT: Duplicate marker detected - {DoublePressResult} (VK_{KeyCode})",
                                doublePressResult, positiveKey);
                            return doublePressResult;
                        }
                        // Legacy modifier double-press format: "Modifier+Modifier"
                        else if (_doublePressModifiers.Contains(positiveKey))
                        {
                            var modifierName = GetModifierName(positiveKey);
                            var doublePressResult = $"{modifierName}+{modifierName}";
                            _logger.LogInformation("🔄 CONVERT: Duplicate marker detected - {DoublePressResult}", doublePressResult);
                            return doublePressResult;
                        }
                    }
                }

                // Special handling for double-press detection (2 identical keys) - fallback
                if (keys.Count == 2)
                {
                    var keyList = keys.ToList();
                    var firstKey = keyList[0];
                    var secondKey = keyList[1];

                    // Check if both keys are the same modifier (conceptual double-press)
                    if (firstKey == secondKey && _doublePressModifiers.Contains(firstKey))
                    {
                        var modifierName = GetModifierName(firstKey);
                        var doublePressResult = $"{modifierName}+{modifierName}";
                        _logger.LogInformation("🔄 CONVERT: Double-press detected - {DoublePressResult}", doublePressResult);
                        return doublePressResult;
                    }
                }

                var modifiers = new List<string>();
                var mainKey = string.Empty;

                foreach (var key in keys)
                {
                    switch (key)
                    {
                        // Modifier keys
                        case 0xA0: // Left Shift
                        case 0xA1: // Right Shift
                            if (!modifiers.Contains("Shift")) modifiers.Add("Shift");
                            break;
                        case 0xA2: // Left Ctrl
                        case 0xA3: // Right Ctrl
                            if (!modifiers.Contains("Ctrl")) modifiers.Add("Ctrl");
                            break;
                        case 0xA4: // Left Alt
                        case 0xA5: // Right Alt
                            if (!modifiers.Contains("Alt")) modifiers.Add("Alt");
                            break;
                        case 0x5B: // Left Win
                        case 0x5C: // Right Win
                            if (!modifiers.Contains("Win")) modifiers.Add("Win");
                            break;
                        default:
                            // Regular keys
                            if (string.IsNullOrEmpty(mainKey))
                            {
                                mainKey = GetKeyName(key);
                            }
                            break;
                    }
                }

                // Build shortcut string
                var result = string.Join("+", modifiers);
                if (!string.IsNullOrEmpty(mainKey))
                {
                    if (!string.IsNullOrEmpty(result))
                        result += "+";
                    result += mainKey;
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error converting keys to shortcut string");
                return string.Empty;
            }
        }

        /// <summary>
        /// Normalize shortcut string for consistent matching
        /// </summary>
        private string NormalizeShortcutString(string shortcutString)
        {
            if (string.IsNullOrEmpty(shortcutString))
                return string.Empty;

            try
            {
                // Handle special key format conversion
                // Convert "Phím đặc biệt(VK_XXX)" to "VK_XXX" for consistency
                var normalized = shortcutString;

                // Pattern: "Phím đặc biệt(VK_255)" -> "VK_255"
                if (normalized.Contains("Phím đặc biệt(VK_") && normalized.Contains(")"))
                {
                    var startIndex = normalized.IndexOf("VK_");
                    var endIndex = normalized.IndexOf(")", startIndex);
                    if (startIndex >= 0 && endIndex > startIndex)
                    {
                        normalized = normalized.Substring(startIndex, endIndex - startIndex);
                        _logger.LogDebug("🔍 NORMALIZE: Converted special key format to '{Normalized}'", normalized);
                    }
                }

                return normalized;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error normalizing shortcut string: {ShortcutString}", shortcutString);
                return shortcutString;
            }
        }

        /// <summary>
        /// Get key name from virtual key code - MUST MATCH MainWindowViewModel.GetKeyName()
        /// </summary>
        private string GetKeyName(int virtualKey)
        {
            try
            {
                // Check if this is a common key first (same logic as MainWindowViewModel)
                if (IsCommonKey(virtualKey))
                {
                    // Common keys mapping - display normal names
                    return virtualKey switch
                    {
                        0x41 => "A", 0x42 => "B", 0x43 => "C", 0x44 => "D", 0x45 => "E",
                        0x46 => "F", 0x47 => "G", 0x48 => "H", 0x49 => "I", 0x4A => "J",
                        0x4B => "K", 0x4C => "L", 0x4D => "M", 0x4E => "N", 0x4F => "O",
                        0x50 => "P", 0x51 => "Q", 0x52 => "R", 0x53 => "S", 0x54 => "T",
                        0x55 => "U", 0x56 => "V", 0x57 => "W", 0x58 => "X", 0x59 => "Y",
                        0x5A => "Z",
                        0x30 => "0", 0x31 => "1", 0x32 => "2", 0x33 => "3", 0x34 => "4",
                        0x35 => "5", 0x36 => "6", 0x37 => "7", 0x38 => "8", 0x39 => "9",
                        0x70 => "F1", 0x71 => "F2", 0x72 => "F3", 0x73 => "F4",
                        0x74 => "F5", 0x75 => "F6", 0x76 => "F7", 0x77 => "F8",
                        0x78 => "F9", 0x79 => "F10", 0x7A => "F11", 0x7B => "F12",
                        0x20 => "Space", 0x0D => "Enter", 0x1B => "Esc", 0x09 => "Tab",
                        0x08 => "Backspace", 0x2E => "Delete", 0x24 => "Home", 0x23 => "End",
                        0x21 => "PageUp", 0x22 => "PageDown",
                        0x25 => "Left", 0x26 => "Up", 0x27 => "Right", 0x28 => "Down",
                        // Numpad keys - return consistent format
                        0x60 => "Num0", 0x61 => "Num1", 0x62 => "Num2", 0x63 => "Num3", 0x64 => "Num4",
                        0x65 => "Num5", 0x66 => "Num6", 0x67 => "Num7", 0x68 => "Num8", 0x69 => "Num9",
                        0x6A => "NumMultiply", 0x6B => "NumAdd", 0x6D => "NumSubtract", 0x6E => "NumDecimal", 0x6F => "NumDivide",
                        0x90 => "NumLock",
                        // Punctuation keys (FIX: Match dialog display names exactly)
                        0xBA => ";", 0xBB => "=", 0xBC => ",", 0xBD => "-", 0xBE => ".",
                        0xBF => "/", 0xC0 => "`", 0xDB => "[", 0xDC => "\\", 0xDD => "]", 0xDE => "'",
                        _ => $"Key{virtualKey}" // Fallback for unmapped common keys
                    };
                }
                else
                {
                    // LOG: Track special VK processing in ShortcutService
                    _logger.LogInformation("🔍 SHORTCUT SPECIAL: VK={VK}, Source=SHORTCUT_SERVICE", virtualKey);

                    // Special key - return VK_XXX format for consistency with parsing
                    // This ensures "VK_255" matches "VK_255" instead of "Phím đặc biệt(VK_255)" vs "VK_255"
                    return $"VK_{virtualKey}";
                }
            }
            catch
            {
                return $"VK_{virtualKey}";
            }
        }

        /// <summary>
        /// Check if virtual key code is a common key (not special) - SAME AS MainWindowViewModel
        /// </summary>
        private bool IsCommonKey(int virtualKey)
        {
            // Modifier keys (Ctrl, Alt, Shift, Win)
            if (virtualKey == 0xA0 || virtualKey == 0xA1 || // Shift
                virtualKey == 0xA2 || virtualKey == 0xA3 || // Ctrl
                virtualKey == 0xA4 || virtualKey == 0xA5 || // Alt
                virtualKey == 0x5B || virtualKey == 0x5C)   // Win
                return true;

            // A-Z keys (0x41-0x5A)
            if (virtualKey >= 0x41 && virtualKey <= 0x5A)
                return true;

            // 0-9 keys (0x30-0x39)
            if (virtualKey >= 0x30 && virtualKey <= 0x39)
                return true;

            // F1-F12 keys (0x70-0x7B)
            if (virtualKey >= 0x70 && virtualKey <= 0x7B)
                return true;

            // Numpad keys (0x60-0x69, 0x6A-0x6F, 0x90)
            if (virtualKey >= 0x60 && virtualKey <= 0x69) // Numpad 0-9
                return true;
            if (virtualKey >= 0x6A && virtualKey <= 0x6F) // Numpad operators
                return true;
            if (virtualKey == 0x90) // Num Lock
                return true;

            // Common special keys
            return virtualKey switch
            {
                0x20 => true, // Space
                0x0D => true, // Enter
                0x1B => true, // Esc
                0x09 => true, // Tab
                0x08 => true, // Backspace
                0x2E => true, // Delete
                0x24 => true, // Home
                0x23 => true, // End
                0x21 => true, // PageUp
                0x22 => true, // PageDown
                0x25 => true, // Left
                0x26 => true, // Up
                0x27 => true, // Right
                0x28 => true, // Down

                // Punctuation keys (FIX: Make them common keys to match dialog display)
                0xBA => true, // Semicolon (;)
                0xBB => true, // Equals (=)
                0xBC => true, // Comma (,)
                0xBD => true, // Minus (-)
                0xBE => true, // Period (.)
                0xBF => true, // Slash (/)
                0xC0 => true, // Backtick (`)
                0xDB => true, // LeftBracket ([)
                0xDC => true, // Backslash (\)
                0xDD => true, // RightBracket (])
                0xDE => true, // Apostrophe (')

                _ => false    // All other keys are special
            };
        }



        /// <summary>
        /// Register a shortcut
        /// </summary>
        public async Task<bool> RegisterShortcutAsync(string shortcutName, ShortcutConfiguration configuration)
        {
            try
            {
                if (string.IsNullOrEmpty(shortcutName))
                {
                    _logger.LogWarning("Cannot register shortcut with empty name");
                    return false;
                }

                // Parse shortcut text to populate KeyCodes if empty
                if (configuration.KeyCodes.Count == 0 && !string.IsNullOrEmpty(configuration.DisplayText))
                {
                    _logger.LogInformation("🔍 REGISTER PARSE: Parsing shortcut text '{DisplayText}' for '{ShortcutName}'",
                        configuration.DisplayText, shortcutName);

                    var parsedConfig = ParseShortcutText(configuration.DisplayText);
                    configuration.KeyCodes = parsedConfig.KeyCodes;

                    _logger.LogInformation("🔍 REGISTER PARSE: Parsed {Count} key codes for '{ShortcutName}': [{KeyCodes}]",
                        configuration.KeyCodes.Count, shortcutName,
                        string.Join(", ", configuration.KeyCodes.Select(k => $"0x{k:X2}")));
                }

                // Check if shortcut already exists
                bool isOverride = _registeredShortcuts.ContainsKey(shortcutName);
                var oldShortcut = isOverride ? _registeredShortcuts[shortcutName].DisplayText : "N/A";

                _registeredShortcuts[shortcutName] = configuration;

                if (isOverride)
                {
                    _logger.LogInformation("🔄 SHORTCUT OVERRIDE: '{ShortcutName}' changed from '{OldShortcut}' to '{NewShortcut}'",
                        shortcutName, oldShortcut, configuration.DisplayText);
                    DebugMessage?.Invoke(this, $"🔄 SHORTCUT OVERRIDE: {shortcutName} -> {configuration.DisplayText}");
                }
                else
                {
                    _logger.LogInformation("📝 SHORTCUT REGISTERED: '{ShortcutName}' -> '{Shortcut}'",
                        shortcutName, configuration.DisplayText);
                    DebugMessage?.Invoke(this, $"📝 SHORTCUT REGISTERED: {shortcutName} -> {configuration.DisplayText}");
                }

                // Log current registered shortcuts for debugging
                _logger.LogDebug("🔍 CURRENT SHORTCUTS: Total={Count}, List=[{Shortcuts}]",
                    _registeredShortcuts.Count,
                    string.Join(", ", _registeredShortcuts.Select(s => $"{s.Key}:{s.Value.DisplayText}")));

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering shortcut: {ShortcutName}", shortcutName);
                return false;
            }
        }

        /// <summary>
        /// Unregister a shortcut
        /// </summary>
        public async Task<bool> UnregisterShortcutAsync(string shortcutName)
        {
            try
            {
                if (_registeredShortcuts.TryGetValue(shortcutName, out var existingShortcut))
                {
                    var removed = _registeredShortcuts.Remove(shortcutName);
                    if (removed)
                    {
                        _logger.LogInformation("🗑️ SHORTCUT UNREGISTERED: '{ShortcutName}' (was '{Shortcut}')",
                            shortcutName, existingShortcut.DisplayText);
                        DebugMessage?.Invoke(this, $"🗑️ SHORTCUT REMOVED: {shortcutName} (was {existingShortcut.DisplayText})");

                        // Log remaining shortcuts
                        _logger.LogDebug("🔍 REMAINING SHORTCUTS: Total={Count}, List=[{Shortcuts}]",
                            _registeredShortcuts.Count,
                            string.Join(", ", _registeredShortcuts.Select(s => $"{s.Key}:{s.Value.DisplayText}")));

                        return true;
                    }
                }

                _logger.LogWarning("🔍 SHORTCUT NOT FOUND: '{ShortcutName}' not found for removal", shortcutName);
                DebugMessage?.Invoke(this, $"⚠️ SHORTCUT NOT FOUND: {shortcutName}");
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unregistering shortcut: {ShortcutName}", shortcutName);
                return false;
            }
        }

        /// <summary>
        /// Get all registered shortcuts
        /// </summary>
        public async Task<Dictionary<string, ShortcutConfiguration>> GetRegisteredShortcutsAsync()
        {
            try
            {
                var shortcuts = new Dictionary<string, ShortcutConfiguration>(_registeredShortcuts);
                _logger.LogDebug("🔍 GET SHORTCUTS: Returning {Count} registered shortcuts: [{Shortcuts}]",
                    shortcuts.Count,
                    string.Join(", ", shortcuts.Select(s => $"{s.Key}:{s.Value.DisplayText}")));
                return shortcuts;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting registered shortcuts");
                return new Dictionary<string, ShortcutConfiguration>();
            }
        }

        /// <summary>
        /// Normalize friendly text to standard shortcut format
        /// </summary>
        private string NormalizeFriendlyText(string friendlyText)
        {
            if (string.IsNullOrWhiteSpace(friendlyText))
                return friendlyText;

            // Handle Vietnamese friendly text patterns
            var normalized = friendlyText.Trim();

            // Convert "Nhấn đúp X" to "X+X" format
            if (normalized.StartsWith("Nhấn đúp ", StringComparison.OrdinalIgnoreCase))
            {
                var keyName = normalized.Substring("Nhấn đúp ".Length).Trim();
                return $"{keyName}+{keyName}";
            }

            // Handle other friendly patterns if needed
            // "Press X twice" → "X+X"
            if (normalized.Contains(" twice", StringComparison.OrdinalIgnoreCase))
            {
                var keyName = normalized.Replace(" twice", "", StringComparison.OrdinalIgnoreCase).Trim();
                return $"{keyName}+{keyName}";
            }

            // Return original if no pattern matches
            return friendlyText;
        }

        /// <summary>
        /// Parse shortcut text to configuration với duplicate keys support
        /// </summary>
        public ShortcutConfiguration ParseShortcutText(string shortcutText)
        {
            try
            {
                _logger.LogInformation("🔍 PARSE: Parsing shortcut text '{ShortcutText}'", shortcutText);

                var config = new ShortcutConfiguration
                {
                    DisplayText = shortcutText,
                    KeyCodes = new List<int>(),
                    IsEnabled = true
                };

                if (string.IsNullOrWhiteSpace(shortcutText))
                {
                    _logger.LogWarning("🔍 PARSE: Empty shortcut text provided");
                    return config;
                }

                // Handle friendly text formats first
                var normalizedText = NormalizeFriendlyText(shortcutText);
                if (normalizedText != shortcutText)
                {
                    _logger.LogInformation("🔄 PARSE FRIENDLY: Converted '{Original}' → '{Normalized}'",
                        shortcutText, normalizedText);
                    shortcutText = normalizedText;
                }

                // Split by '+' to get individual key parts
                var keyParts = shortcutText.Split('+', StringSplitOptions.RemoveEmptyEntries)
                                          .Select(part => part.Trim())
                                          .ToList();

                _logger.LogDebug("🔍 PARSE: Split into {Count} parts: [{Parts}]",
                    keyParts.Count, string.Join(", ", keyParts));

                // Special handling for duplicate keys (Ctrl+Ctrl, Shift+Shift, etc.)
                if (keyParts.Count == 2 && keyParts[0].Equals(keyParts[1], StringComparison.OrdinalIgnoreCase))
                {
                    var keyCode = ParseKeyPart(keyParts[0]);
                    if (keyCode != 0 && _doublePressModifiers.Contains(keyCode))
                    {
                        // Add the same key twice for duplicate key representation
                        config.KeyCodes.Add(keyCode);
                        config.KeyCodes.Add(keyCode);
                        _logger.LogInformation("🔄 PARSE DUPLICATE: Detected duplicate key '{KeyPart}+{KeyPart}' → VK {KeyCode}+{KeyCode}",
                            keyParts[0], keyParts[0], keyCode, keyCode);
                        return config;
                    }
                }

                // Normal parsing for non-duplicate keys
                foreach (var keyPart in keyParts)
                {
                    var keyCode = ParseKeyPart(keyPart);
                    if (keyCode != 0)
                    {
                        config.KeyCodes.Add(keyCode);
                        _logger.LogDebug("🔍 PARSE: Added key '{KeyPart}' → VK {KeyCode} (0x{KeyCode:X2})",
                            keyPart, keyCode, keyCode);
                    }
                    else
                    {
                        _logger.LogWarning("🔍 PARSE: Unknown key part '{KeyPart}' - skipping", keyPart);
                    }
                }

                _logger.LogInformation("🔍 PARSE: Successfully parsed '{ShortcutText}' → {Count} key codes: [{KeyCodes}]",
                    shortcutText, config.KeyCodes.Count, string.Join(", ", config.KeyCodes.Select(k => $"0x{k:X2}")));

                return config;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing shortcut text: {ShortcutText}", shortcutText);
                return new ShortcutConfiguration { DisplayText = shortcutText, IsEnabled = false };
            }
        }

        /// <summary>
        /// Parse individual key part to virtual key code với duplicate keys support
        /// </summary>
        private int ParseKeyPart(string keyPart)
        {
            try
            {
                // Normalize key part (case insensitive)
                var normalizedKey = keyPart.ToLowerInvariant();

                // Handle VK_XXX format (e.g., VK_255, VK_61)
                if (normalizedKey.StartsWith("vk_"))
                {
                    var vkNumberStr = normalizedKey.Substring(3);
                    if (int.TryParse(vkNumberStr, out var vkNumber) && vkNumber >= 0 && vkNumber <= 255)
                    {
                        _logger.LogDebug("🔍 PARSE VK: '{KeyPart}' → VK {VkNumber} (0x{VkNumber:X2})",
                            keyPart, vkNumber, vkNumber);
                        return vkNumber;
                    }
                    else
                    {
                        _logger.LogWarning("🔍 PARSE VK: Invalid VK format '{KeyPart}' - VK number must be 0-255", keyPart);
                        return 0;
                    }
                }

                // Handle Num keys (Num0-Num9, NumPad keys)
                if (normalizedKey.StartsWith("num"))
                {
                    var numPart = normalizedKey.Substring(3);
                    var numKeyCode = numPart switch
                    {
                        "0" => 0x60,  // Numpad 0
                        "1" => 0x61,  // Numpad 1
                        "2" => 0x62,  // Numpad 2
                        "3" => 0x63,  // Numpad 3
                        "4" => 0x64,  // Numpad 4
                        "5" => 0x65,  // Numpad 5
                        "6" => 0x66,  // Numpad 6
                        "7" => 0x67,  // Numpad 7
                        "8" => 0x68,  // Numpad 8
                        "9" => 0x69,  // Numpad 9
                        "lock" => 0x90,  // Num Lock
                        "enter" => 0x0D, // Numpad Enter (same as regular Enter)
                        "add" => 0x6B,   // Numpad +
                        "subtract" => 0x6D, // Numpad -
                        "multiply" => 0x6A, // Numpad *
                        "divide" => 0x6F,   // Numpad /
                        "decimal" => 0x6E,  // Numpad .
                        _ => 0
                    };

                    if (numKeyCode != 0)
                    {
                        _logger.LogDebug("🔍 PARSE NUM: '{KeyPart}' → VK {NumKeyCode} (0x{NumKeyCode:X2})",
                            keyPart, numKeyCode, numKeyCode);
                        return numKeyCode;
                    }
                }

                // Standard key mapping
                var keyCode = normalizedKey switch
                {
                    // Modifier keys - support both left and right variants
                    "ctrl" => 0xA2,      // Left Ctrl (primary)
                    "control" => 0xA2,   // Alternative name
                    "shift" => 0xA0,     // Left Shift (primary)
                    "alt" => 0xA4,       // Left Alt (primary)
                    "win" => 0x5B,       // Left Win (primary)
                    "windows" => 0x5B,   // Alternative name

                    // Function keys
                    "f1" => 0x70, "f2" => 0x71, "f3" => 0x72, "f4" => 0x73,
                    "f5" => 0x74, "f6" => 0x75, "f7" => 0x76, "f8" => 0x77,
                    "f9" => 0x78, "f10" => 0x79, "f11" => 0x7A, "f12" => 0x7B,

                    // Special keys
                    "space" => 0x20, "enter" => 0x0D, "esc" => 0x1B, "escape" => 0x1B,
                    "tab" => 0x09, "backspace" => 0x08, "delete" => 0x2E, "del" => 0x2E,
                    "home" => 0x24, "end" => 0x23, "pageup" => 0x21, "pagedown" => 0x22,
                    "left" => 0x25, "up" => 0x26, "right" => 0x27, "down" => 0x28,

                    // Numbers
                    "0" => 0x30, "1" => 0x31, "2" => 0x32, "3" => 0x33, "4" => 0x34,
                    "5" => 0x35, "6" => 0x36, "7" => 0x37, "8" => 0x38, "9" => 0x39,

                    // Letters (A-Z)
                    "a" => 0x41, "b" => 0x42, "c" => 0x43, "d" => 0x44, "e" => 0x45,
                    "f" => 0x46, "g" => 0x47, "h" => 0x48, "i" => 0x49, "j" => 0x4A,
                    "k" => 0x4B, "l" => 0x4C, "m" => 0x4D, "n" => 0x4E, "o" => 0x4F,
                    "p" => 0x50, "q" => 0x51, "r" => 0x52, "s" => 0x53, "t" => 0x54,
                    "u" => 0x55, "v" => 0x56, "w" => 0x57, "x" => 0x58, "y" => 0x59,
                    "z" => 0x5A,

                    _ => 0 // Unknown key
                };

                if (keyCode == 0)
                {
                    _logger.LogDebug("🔍 PARSE KEY: Unknown key part '{KeyPart}' - returning 0", keyPart);
                }
                else
                {
                    _logger.LogDebug("🔍 PARSE KEY: '{KeyPart}' → VK {KeyCode} (0x{KeyCode:X2})",
                        keyPart, keyCode, keyCode);
                }

                return keyCode;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing key part: {KeyPart}", keyPart);
                return 0;
            }
        }

        /// <summary>
        /// Format shortcut configuration to display text
        /// </summary>
        public string FormatShortcutText(ShortcutConfiguration configuration)
        {
            try
            {
                if (configuration == null) return "Unknown";

                // If DisplayText is already set and KeyCodes is empty, return DisplayText
                if (!string.IsNullOrEmpty(configuration.DisplayText) && configuration.KeyCodes.Count == 0)
                {
                    return configuration.DisplayText;
                }

                // If KeyCodes is available, generate DisplayText from KeyCodes
                if (configuration.KeyCodes.Count > 0)
                {
                    var keySet = new HashSet<int>(configuration.KeyCodes);
                    var generatedText = ConvertKeysToShortcutString(keySet);

                    _logger.LogDebug("🔍 FORMAT: Generated display text '{GeneratedText}' from {Count} key codes",
                        generatedText, configuration.KeyCodes.Count);

                    return !string.IsNullOrEmpty(generatedText) ? generatedText : (configuration.DisplayText ?? "Unknown");
                }

                // Fallback to DisplayText or Unknown
                return configuration.DisplayText ?? "Unknown";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error formatting shortcut text");
                return configuration?.DisplayText ?? "Unknown";
            }
        }

        /// <summary>
        /// Validate shortcut configuration
        /// </summary>
        public bool ValidateShortcut(ShortcutConfiguration configuration)
        {
            return configuration != null && !string.IsNullOrEmpty(configuration.DisplayText);
        }

        /// <summary>
        /// Check for shortcut conflicts
        /// </summary>
        public async Task<bool> HasShortcutConflictAsync(ShortcutConfiguration configuration)
        {
            // Basic implementation - can be enhanced
            return false;
        }

        /// <summary>
        /// Health check for service
        /// </summary>
        public async Task<ServiceHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var startTime = DateTime.UtcNow;

                var isHealthy = _isRunning && !_isDisposed;

                return new ServiceHealthResult
                {
                    ServiceName = "ShortcutService",
                    Status = isHealthy ? HealthStatus.Healthy : HealthStatus.Unhealthy,
                    Description = isHealthy ? "Service running normally" : "Service not running or disposed",
                    ResponseTime = DateTime.UtcNow - startTime,
                    Details = new Dictionary<string, object>
                    {
                        ["IsRunning"] = _isRunning,
                        ["IsDisposed"] = _isDisposed,
                        ["RegisteredShortcuts"] = _registeredShortcuts.Count
                    }
                };
            }
            catch (Exception ex)
            {
                return new ServiceHealthResult
                {
                    ServiceName = "ShortcutService",
                    Status = HealthStatus.Unhealthy,
                    Description = ex.Message
                };
            }
        }

        /// <summary>
        /// Dispose resources
        /// </summary>
        public void Dispose()
        {
            if (!_isDisposed)
            {
                try
                {
                    StopAsync().Wait(1000);
                    _keyboardHook?.Dispose();


                    _isDisposed = true;
                    _logger.LogInformation("ShortcutService disposed");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error disposing ShortcutService");
                }
            }
        }

        #region Shortcut Processing Control (3old pattern)

        /// <summary>
        /// Pause only shortcut matching (not key detection) for capture mode
        /// This allows Enhanced VK Scanning to work while preventing translation triggers
        /// </summary>
        public async Task PauseShortcutMatchingAsync(string reason)
        {
            try
            {
                _logger.LogInformation("🔒 Pausing shortcut matching only: {Reason}", reason);

                // Only pause matching, keep GlobalKeyboardHook running for Enhanced VK Scanning
                _isShortcutMatchingPaused = true;

                // Clear current key combination to reset state
                _pressedKeys.Clear();
                _logger.LogInformation("🔄 SESSION RESET: Capture session key counter cleared");

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error pausing shortcut matching");
            }
        }

        /// <summary>
        /// Resume shortcut matching after capture mode
        /// </summary>
        public async Task ResumeShortcutMatchingAsync(string reason)
        {
            try
            {
                _logger.LogInformation("🔓 Resuming shortcut matching: {Reason}", reason);

                // Resume matching
                _isShortcutMatchingPaused = false;

                // Clear current key combination to reset state
                _pressedKeys.Clear();
                _logger.LogInformation("🔄 SESSION RESET: Capture session key counter cleared");

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error resuming shortcut matching");
            }
        }

        /// <summary>
        /// Pause shortcut processing for capture mode (3old pattern)
        /// </summary>
        public async Task PauseShortcutProcessingAsync(string reason)
        {
            try
            {
                _logger.LogInformation("🔒 Pausing shortcut processing: {Reason}", reason);

                lock (_captureStateLock)
                {
                    _isCapturingShortcut = true;
                    _pressedKeys.Clear();

                    // Reset capture session key counter
                    _captureSessionKeyCount.Clear();
                    _logger.LogInformation("🔄 SESSION RESET: Capture session key counter cleared");
                }

                DebugMessage?.Invoke(this, $"🔒 Shortcut processing paused: {reason}");

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error pausing shortcut processing");
            }
        }

        /// <summary>
        /// Resume shortcut processing after capture mode
        /// </summary>
        public async Task ResumeShortcutProcessingAsync(string reason)
        {
            try
            {
                _logger.LogInformation("🔓 Resuming shortcut processing: {Reason}", reason);

                lock (_captureStateLock)
                {
                    _isCapturingShortcut = false;
                    _pressedKeys.Clear();

                    // Reset capture session key counter
                    _captureSessionKeyCount.Clear();
                    _logger.LogInformation("🔄 SESSION RESET: Capture session key counter cleared");
                }

                DebugMessage?.Invoke(this, $"🔓 Shortcut processing resumed: {reason}");

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resuming shortcut processing");
            }
        }



        /// <summary>
        /// Confirm captured shortcut (called when focus lost or click outside)
        /// </summary>
        public void ConfirmCapturedShortcut()
        {
            try
            {
                lock (_captureStateLock)
                {
                    if (!_isCapturingShortcut)
                    {
                        _logger.LogDebug("🔍 CONFIRM: Not in capture mode, ignoring confirm request");
                        return;
                    }

                    // Use accumulated keys from session instead of _pressedKeys
                    var capturedKeys = new HashSet<int>();

                    // Check if we have double-press accumulated keys
                    if (_captureSessionKeyCount.Count > 0)
                    {
                        foreach (var kvp in _captureSessionKeyCount)
                        {
                            var keyCode = kvp.Key;
                            var count = kvp.Value;

                            // Universal double-press support
                            if (count >= 2 && _universalDoublePressEnabled)
                            {
                                // Double-press: add with duplicate marker
                                capturedKeys.Add(keyCode);
                                capturedKeys.Add(-keyCode); // Negative as duplicate marker
                                var keyDisplayName = GetKeyDisplayName(keyCode);
                                _logger.LogInformation("🎯 UNIVERSAL CONFIRM DOUBLE: Adding Double {KeyName} (VK_{KeyCode}) with marker",
                                    keyDisplayName, keyCode);
                            }
                            // Legacy modifier double-press support
                            else if (count >= 2 && _doublePressModifiers.Contains(keyCode))
                            {
                                // Double-press: add with duplicate marker
                                capturedKeys.Add(keyCode);
                                capturedKeys.Add(-keyCode); // Negative as duplicate marker
                                _logger.LogInformation("🎯 CONFIRM DOUBLE: Adding double-press {KeyCode} with marker", keyCode);
                            }
                            else if (count >= 1)
                            {
                                // Single press: add normally
                                capturedKeys.Add(keyCode);
                                _logger.LogInformation("🎯 CONFIRM SINGLE: Adding single-press {KeyCode}", keyCode);
                            }
                        }
                    }

                    // Fallback to _pressedKeys if no session data
                    if (capturedKeys.Count == 0 && _pressedKeys.Count > 0)
                    {
                        capturedKeys = new HashSet<int>(_pressedKeys);
                        _logger.LogInformation("🎯 CONFIRM FALLBACK: Using _pressedKeys with {Count} keys", capturedKeys.Count);
                    }

                    if (capturedKeys.Count > 0)
                    {
                        // Fire capture event with accumulated keys
                        ShortcutCaptured?.Invoke(this, new ShortcutCapturedEventArgs(capturedKeys));

                        _logger.LogInformation("🎯 CONFIRM: Shortcut confirmed with {Count} accumulated keys", capturedKeys.Count);
                        DebugMessage?.Invoke(this, $"🎯 SHORTCUT CONFIRMED: {capturedKeys.Count} keys");
                    }
                    else
                    {
                        _logger.LogDebug("🔍 CONFIRM: No keys accumulated, nothing to confirm");
                    }

                    // Clear accumulated keys and session state after confirmation
                    _pressedKeys.Clear();
                    _captureSessionKeyCount.Clear();
                    _logger.LogInformation("🔄 SESSION CONFIRM CLEANUP: Session state cleared after confirmation");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming captured shortcut");
            }
        }

        #endregion
    }
}
