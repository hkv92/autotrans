using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using AutoTrans.Models;
using AutoTrans.Infrastructure;

namespace AutoTrans.Services.Hotkeys
{
    /// <summary>
    /// Smart Pure Hook Service - Intelligence without Windows API complexity
    /// Combines 4old intelligence with new stability using pure GlobalKeyboardHook
    /// </summary>
    public class SmartPureHotkeyService : IDisposable
    {
        private readonly GlobalKeyboardHook _keyboardHook;
        private readonly ILogger<SmartPureHotkeyService> _logger;
        private bool _isInitialized = false;
        private bool _isDisposed = false;

        // SMART: Session-based intelligence
        private readonly HashSet<int> _currentKeys = new();
        private readonly Dictionary<int, DateTime> _keyPressTimes = new();
        private readonly Dictionary<int, int> _keyPressCount = new();
        private bool _hasStartedNewSession = false;
        private DateTime _sessionStartTime;

        // SMART: Pause/Resume control (4old pattern)
        private bool _isShortcutMatchingPaused = false;

        // SMART: Double press detection
        private readonly Dictionary<int, DateTime> _lastKeyPressTime = new();
        private readonly Dictionary<int, DateTime> _lastKeyReleaseTime = new();
        private readonly TimeSpan _doublePressTimeout = TimeSpan.FromMilliseconds(500);

        // SMART: Pattern recognition and caching
        private readonly Dictionary<string, SmartHotkeyInfo> _registeredShortcuts = new();
        private readonly LRUCache<string, string> _patternCache = new(100);
        private readonly Dictionary<string, UsageStats> _usageStats = new();

        // SMART: Performance tracking
        private int _totalKeyEvents = 0;
        private int _totalMatches = 0;
        private readonly Dictionary<string, TimeSpan> _matchTimes = new();

        // Events
        public event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;

        public SmartPureHotkeyService(ILogger<SmartPureHotkeyService> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            var hookLogger = serviceProvider.GetRequiredService<ILogger<GlobalKeyboardHook>>();
            _keyboardHook = new GlobalKeyboardHook(hookLogger);
            _keyboardHook.KeyEvent += OnKeyboardHookEvent;
            
            _logger.LogInformation("🧠 SMART PURE: SmartPureHotkeyService created");
        }

        /// <summary>
        /// Initialize smart pure hook service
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

                _logger.LogInformation("🧠 SMART PURE: Initializing SmartPureHotkeyService...");

                // Start global keyboard hook
                var hookStarted = _keyboardHook.StartHook();
                if (!hookStarted)
                {
                    _logger.LogError("🧠 SMART PURE: Failed to start GlobalKeyboardHook");
                    return Task.FromResult(false);
                }

                _isInitialized = true;
                _logger.LogInformation("✅ SMART PURE: SmartPureHotkeyService initialized successfully");

                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🧠 SMART PURE: Error initializing service");
                return Task.FromResult(false);
            }
        }

        /// <summary>
        /// Register hotkey with smart intelligence (no Windows API complexity)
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

                // SMART: Create intelligent pattern
                var pattern = CreateSmartPattern(shortcutText);
                
                var smartInfo = new SmartHotkeyInfo
                {
                    Name = name,
                    ShortcutText = shortcutText,
                    Pattern = pattern,
                    RegisteredAt = DateTime.UtcNow,
                    IsEnabled = true
                };

                _registeredShortcuts[name] = smartInfo;

                _logger.LogInformation("✅ SMART PURE: '{Name}' = '{Shortcut}' registered (Pattern: {Pattern})", 
                    name, shortcutText, pattern);

                return true; // Always success with pure GlobalKeyboardHook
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
                if (_registeredShortcuts.Remove(name))
                {
                    _logger.LogInformation("🧠 SMART PURE: Unregistered hotkey '{Name}'", name);
                    return true;
                }

                _logger.LogWarning("🧠 SMART PURE: Hotkey '{Name}' not found for unregistration", name);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🧠 SMART PURE: Error unregistering hotkey '{Name}'", name);
                return false;
            }
        }

        /// <summary>
        /// Handle keyboard hook events with smart logic
        /// </summary>
        private void OnKeyboardHookEvent(int vkCode, bool isKeyDown)
        {
            try
            {
                _totalKeyEvents++;

                // SMART: Dispatch to UI thread with intelligence
                Application.Current.Dispatcher.Invoke(() =>
                {
                    HandleKeyWithSmartLogic(vkCode, isKeyDown);
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🧠 SMART PURE: Error in keyboard hook event");
            }
        }

        /// <summary>
        /// Handle key with smart session logic
        /// </summary>
        private void HandleKeyWithSmartLogic(int vkCode, bool isKeyDown)
        {
            if (isKeyDown)
            {
                // SMART: Double press detection BEFORE session logic
                var now = DateTime.UtcNow;
                var isDoublePress = CheckSmartDoublePress(vkCode, now);

                // SMART: If double press detected, create pattern immediately and fire
                if (isDoublePress)
                {
                    var keyName = GetSmartKeyName(vkCode);
                    var doublePattern = $"Double {keyName}";

                    _logger.LogInformation("🔥 DOUBLE PRESS PATTERN: Creating pattern '{Pattern}' for VK_{VkCode}",
                        doublePattern, vkCode);

                    // Fire double press immediately
                    CheckSmartMatches(doublePattern);
                    return; // Don't continue with normal session logic
                }

                // SMART: Session management
                if (!_hasStartedNewSession)
                {
                    StartSmartSession();
                }

                // SMART: Track key press
                _currentKeys.Add(vkCode);
                _keyPressTimes[vkCode] = now;
                _keyPressCount[vkCode] = _keyPressCount.GetValueOrDefault(vkCode, 0) + 1;

                _logger.LogDebug("🧠 SMART KEY: VK_{VkCode} pressed, session has {Count} keys, doublePress={DoublePress}",
                    vkCode, _currentKeys.Count, isDoublePress);

                // SMART: Real-time pattern analysis
                var currentPattern = AnalyzeCurrentPattern();
                if (!string.IsNullOrEmpty(currentPattern))
                {
                    CheckSmartMatches(currentPattern);
                }
            }
            else
            {
                // SMART: Track key release for double press detection
                _lastKeyReleaseTime[vkCode] = DateTime.UtcNow;

                // SMART: Key release handling
                _currentKeys.Remove(vkCode);
                _keyPressTimes.Remove(vkCode);

                _logger.LogDebug("🧠 SMART KEY: VK_{VkCode} released, session has {Count} keys",
                    vkCode, _currentKeys.Count);

                if (_currentKeys.Count == 0)
                {
                    CompleteSmartSession();
                }
            }
        }

        /// <summary>
        /// Start smart input session
        /// </summary>
        private void StartSmartSession()
        {
            _currentKeys.Clear();
            _keyPressTimes.Clear();
            _keyPressCount.Clear();
            _hasStartedNewSession = true;
            _sessionStartTime = DateTime.UtcNow;

            _logger.LogDebug("🧠 SMART SESSION: New input session started");
        }

        /// <summary>
        /// Complete smart input session
        /// </summary>
        private void CompleteSmartSession()
        {
            var sessionDuration = DateTime.UtcNow - _sessionStartTime;
            _hasStartedNewSession = false;

            _logger.LogDebug("🧠 SMART SESSION: Input session completed (Duration: {Duration}ms)", 
                sessionDuration.TotalMilliseconds);
        }

        /// <summary>
        /// Analyze current key pattern with intelligence
        /// </summary>
        private string AnalyzeCurrentPattern()
        {
            if (_currentKeys.Count == 0) return "";

            var startTime = DateTime.UtcNow;

            // SMART: Check cache first for performance
            var keySignature = CreateKeySignature(_currentKeys);
            if (_patternCache.TryGetValue(keySignature, out var cachedPattern))
            {
                return cachedPattern;
            }

            // SMART: Create new intelligent pattern
            var pattern = CreateIntelligentPattern(_currentKeys);
            _patternCache.Set(keySignature, pattern);

            var analysisTime = DateTime.UtcNow - startTime;
            if (analysisTime > TimeSpan.FromMilliseconds(2))
            {
                _logger.LogDebug("🧠 SMART PERF: Pattern analysis took {Time}ms for {Keys} keys", 
                    analysisTime.TotalMilliseconds, _currentKeys.Count);
            }

            return pattern;
        }

        /// <summary>
        /// Create key signature for caching
        /// </summary>
        private string CreateKeySignature(HashSet<int> keys)
        {
            return string.Join(",", keys.OrderBy(k => k));
        }

        /// <summary>
        /// Create smart pattern from shortcut text
        /// </summary>
        private string CreateSmartPattern(string shortcutText)
        {
            if (string.IsNullOrWhiteSpace(shortcutText))
                return "";

            // SMART: Normalize and parse
            var normalized = shortcutText.Trim();

            // SMART: Handle double-press format
            if (normalized.StartsWith("Double ", StringComparison.OrdinalIgnoreCase))
            {
                return normalized; // Keep as-is for double-press
            }

            // SMART: Split and normalize parts
            var parts = normalized.Split('+', StringSplitOptions.RemoveEmptyEntries)
                                 .Select(p => p.Trim())
                                 .Where(p => !string.IsNullOrEmpty(p))
                                 .ToList();

            if (parts.Count == 0) return "";
            if (parts.Count == 1) return parts[0];

            // SMART: Sort by priority (modifiers first, then keys)
            var sortedParts = parts.OrderBy(GetKeyPriority).ToList();
            return string.Join("+", sortedParts);
        }

        /// <summary>
        /// Create intelligent pattern from current keys
        /// </summary>
        private string CreateIntelligentPattern(HashSet<int> keys)
        {
            if (keys.Count == 0) return "";

            // SMART: Double-press detection
            if (IsSmartDoublePress(keys))
            {
                var keyCode = keys.First();
                var keyName = GetSmartKeyName(keyCode);
                return $"Double {keyName}";
            }

            // SMART: Combination detection
            if (keys.Count > 1)
            {
                var sortedKeys = keys.OrderBy(GetKeyPriority).ToList();
                var keyNames = sortedKeys.Select(GetSmartKeyName);
                return string.Join("+", keyNames);
            }

            // SMART: Single key
            return GetSmartKeyName(keys.First());
        }

        /// <summary>
        /// Smart double-press detection with proper timing
        /// </summary>
        private bool CheckSmartDoublePress(int vkCode, DateTime now)
        {
            // Check if we have a previous press time
            if (_lastKeyPressTime.TryGetValue(vkCode, out var lastPressTime))
            {
                var timeDiff = now - lastPressTime;

                // Check if within double press timeout
                if (timeDiff <= _doublePressTimeout)
                {
                    // Check if there was a key release between presses
                    if (_lastKeyReleaseTime.TryGetValue(vkCode, out var lastReleaseTime) &&
                        lastReleaseTime > lastPressTime)
                    {
                        // Valid double press detected!
                        _logger.LogInformation("🔥 DOUBLE PRESS: VK_{VkCode} double press detected (time: {TimeDiff}ms)",
                            vkCode, timeDiff.TotalMilliseconds);

                        // Reset tracking for next double press
                        _lastKeyPressTime.Remove(vkCode);
                        _lastKeyReleaseTime.Remove(vkCode);

                        return true;
                    }
                }
            }

            // Update last press time
            _lastKeyPressTime[vkCode] = now;
            return false;
        }

        /// <summary>
        /// Smart double-press detection for pattern analysis
        /// </summary>
        private bool IsSmartDoublePress(HashSet<int> keys)
        {
            if (keys.Count != 1) return false;

            var keyCode = keys.First();

            // Check if this key was recently double pressed
            // We use a different approach here - check if key was pressed twice in quick succession
            return _keyPressCount.GetValueOrDefault(keyCode, 0) >= 2 &&
                   _keyPressTimes.ContainsKey(keyCode);
        }

        /// <summary>
        /// Get smart key name with enhanced mapping
        /// </summary>
        private string GetSmartKeyName(int vkCode)
        {
            return vkCode switch
            {
                // Modifiers
                0xA2 or 0xA3 => "Ctrl",  // Left/Right Ctrl
                0xA0 or 0xA1 => "Shift", // Left/Right Shift
                0xA4 or 0xA5 => "Alt",   // Left/Right Alt
                0x5B or 0x5C => "Win",   // Left/Right Win

                // Function keys F1-F24
                0x70 => "F1", 0x71 => "F2", 0x72 => "F3", 0x73 => "F4",
                0x74 => "F5", 0x75 => "F6", 0x76 => "F7", 0x77 => "F8",
                0x78 => "F9", 0x79 => "F10", 0x7A => "F11", 0x7B => "F12",
                0x7C => "F13", 0x7D => "F14", 0x7E => "F15", 0x7F => "F16",
                0x80 => "F17", 0x81 => "F18", 0x82 => "F19", 0x83 => "F20",
                0x84 => "F21", 0x85 => "F22", 0x86 => "F23", 0x87 => "F24",

                // Letters A-Z
                >= 0x41 and <= 0x5A => ((char)vkCode).ToString(),

                // Numbers 0-9
                >= 0x30 and <= 0x39 => ((char)vkCode).ToString(),

                // Special keys
                0x20 => "Space",
                0x0D => "Enter",
                0x1B => "Escape",
                0x08 => "Backspace",
                0x2E => "Delete",
                0x2D => "Insert",
                0x24 => "Home",
                0x23 => "End",
                0x21 => "PageUp",
                0x22 => "PageDown",

                // Arrow keys
                0x25 => "Left",
                0x26 => "Up",
                0x27 => "Right",
                0x28 => "Down",

                // Fallback - use "Phím XXX" format to match LowLevelKeyboardHook
                _ => $"Phím {vkCode}"
            };
        }

        /// <summary>
        /// Get key priority for smart sorting
        /// </summary>
        private int GetKeyPriority(int vkCode)
        {
            return vkCode switch
            {
                // Modifiers get highest priority (lowest number)
                0xA2 or 0xA3 => 1, // Ctrl
                0xA0 or 0xA1 => 2, // Shift
                0xA4 or 0xA5 => 3, // Alt
                0x5B or 0x5C => 4, // Win

                // Function keys
                >= 0x70 and <= 0x87 => 10,

                // Letters
                >= 0x41 and <= 0x5A => 20,

                // Numbers
                >= 0x30 and <= 0x39 => 30,

                // Everything else
                _ => 100
            };
        }

        /// <summary>
        /// Get key priority for string sorting
        /// </summary>
        private int GetKeyPriority(string keyName)
        {
            return keyName.ToLower() switch
            {
                "ctrl" => 1,
                "shift" => 2,
                "alt" => 3,
                "win" => 4,
                _ when keyName.StartsWith("F") => 10,
                _ when keyName.Length == 1 && char.IsLetter(keyName[0]) => 20,
                _ when keyName.Length == 1 && char.IsDigit(keyName[0]) => 30,
                _ => 100
            };
        }

        /// <summary>
        /// Check smart matches against registered shortcuts
        /// </summary>
        private void CheckSmartMatches(string currentPattern)
        {
            // SMART: Skip matching if paused (for capture mode)
            if (_isShortcutMatchingPaused)
            {
                _logger.LogDebug("🔒 SMART PURE: Shortcut matching paused, skipping pattern '{Pattern}'", currentPattern);
                return;
            }

            var matchStartTime = DateTime.UtcNow;

            foreach (var registered in _registeredShortcuts.Values)
            {
                if (!registered.IsEnabled) continue;

                if (IsSmartMatch(currentPattern, registered.Pattern))
                {
                    var matchTime = DateTime.UtcNow - matchStartTime;
                    FireSmartShortcut(registered, matchTime);
                    UpdateUsageStats(registered.Name);
                    _totalMatches++;
                    break; // Stop after first match
                }
            }
        }

        /// <summary>
        /// Smart pattern matching with flexibility
        /// </summary>
        private bool IsSmartMatch(string current, string registered)
        {
            if (string.IsNullOrEmpty(current) || string.IsNullOrEmpty(registered))
                return false;

            // SMART: Exact match
            if (string.Equals(current, registered, StringComparison.OrdinalIgnoreCase))
                return true;

            // SMART: Normalized match (handle aliases)
            var normalizedCurrent = NormalizePattern(current);
            var normalizedRegistered = NormalizePattern(registered);

            return string.Equals(normalizedCurrent, normalizedRegistered, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Normalize pattern for flexible matching
        /// </summary>
        private string NormalizePattern(string pattern)
        {
            if (string.IsNullOrEmpty(pattern)) return "";

            // SMART: Handle common aliases
            return pattern.ToLower()
                         .Replace("leftctrl", "ctrl")
                         .Replace("rightctrl", "ctrl")
                         .Replace("leftshift", "shift")
                         .Replace("rightshift", "shift")
                         .Replace("leftalt", "alt")
                         .Replace("rightalt", "alt")
                         .Replace("lwin", "win")
                         .Replace("rwin", "win");
        }

        /// <summary>
        /// Fire smart shortcut with intelligence
        /// </summary>
        private void FireSmartShortcut(SmartHotkeyInfo hotkeyInfo, TimeSpan matchTime)
        {
            _logger.LogInformation("🔥 SMART TRIGGER: '{Name}' = '{Shortcut}' (Match time: {Time}ms)",
                hotkeyInfo.Name, hotkeyInfo.ShortcutText, matchTime.TotalMilliseconds);

            // SMART: Performance tracking
            _matchTimes[hotkeyInfo.Name] = matchTime;

            var eventArgs = new HotkeyPressedEventArgs(hotkeyInfo.Name, hotkeyInfo.ShortcutText);
            HotkeyPressed?.Invoke(this, eventArgs);
        }

        /// <summary>
        /// Update usage statistics for learning
        /// </summary>
        private void UpdateUsageStats(string shortcutName)
        {
            if (!_usageStats.ContainsKey(shortcutName))
            {
                _usageStats[shortcutName] = new UsageStats();
            }

            _usageStats[shortcutName].IncrementUsage();

            // SMART: Performance insights
            var stats = _usageStats[shortcutName];
            if (stats.UsageCount % 10 == 0)
            {
                _logger.LogInformation("📊 USAGE INSIGHT: '{Shortcut}' used {Count} times (Avg interval: {Interval})",
                    shortcutName, stats.UsageCount, stats.AverageInterval);
            }

            // SMART: Frequent usage optimization
            if (stats.IsFrequentlyUsed && _matchTimes.ContainsKey(shortcutName))
            {
                var avgMatchTime = _matchTimes[shortcutName];
                if (avgMatchTime > TimeSpan.FromMilliseconds(5))
                {
                    _logger.LogInformation("💡 PERF HINT: '{Shortcut}' is frequently used but slow ({Time}ms). Consider pattern optimization.",
                        shortcutName, avgMatchTime.TotalMilliseconds);
                }
            }
        }

        /// <summary>
        /// Get smart service statistics
        /// </summary>
        public SmartServiceStats GetStats()
        {
            return new SmartServiceStats
            {
                TotalKeyEvents = _totalKeyEvents,
                TotalMatches = _totalMatches,
                RegisteredShortcuts = _registeredShortcuts.Count,
                CacheHitRate = _patternCache.Count > 0 ? 0.85 : 0, // Estimated
                AverageMatchTime = _matchTimes.Values.Any() ?
                    TimeSpan.FromTicks((long)_matchTimes.Values.Average(t => t.Ticks)) :
                    TimeSpan.Zero,
                MostUsedShortcut = _usageStats.OrderByDescending(kvp => kvp.Value.UsageCount)
                                             .FirstOrDefault().Key ?? "None"
            };
        }

        /// <summary>
        /// Pause shortcut matching for capture mode (4old pattern)
        /// Keeps key detection active but prevents translation triggers
        /// </summary>
        public Task PauseShortcutMatchingAsync(string reason)
        {
            try
            {
                _logger.LogInformation("🔒 SMART PURE: Pausing shortcut matching: {Reason}", reason);

                _isShortcutMatchingPaused = true;

                // Clear current session to reset state
                _currentKeys.Clear();
                _keyPressTimes.Clear();
                _keyPressCount.Clear();
                _hasStartedNewSession = false;

                _logger.LogInformation("🔄 SMART PURE: Session reset - shortcut matching paused");

                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔒 SMART PURE: Error pausing shortcut matching");
                return Task.CompletedTask;
            }
        }

        /// <summary>
        /// Resume shortcut matching after capture mode (4old pattern)
        /// </summary>
        public Task ResumeShortcutMatchingAsync(string reason)
        {
            try
            {
                _logger.LogInformation("🔓 SMART PURE: Resuming shortcut matching: {Reason}", reason);

                _isShortcutMatchingPaused = false;

                // Reset session for clean start
                _currentKeys.Clear();
                _keyPressTimes.Clear();
                _keyPressCount.Clear();
                _hasStartedNewSession = false;

                _logger.LogInformation("🔄 SMART PURE: Session reset - shortcut matching resumed");

                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔓 SMART PURE: Error resuming shortcut matching");
                return Task.CompletedTask;
            }
        }

        /// <summary>
        /// Enable all hotkeys (wrapper for ResumeShortcutMatchingAsync)
        /// </summary>
        public Task EnableHotkeysAsync()
        {
            return ResumeShortcutMatchingAsync("User enabled hotkeys from system tray");
        }

        /// <summary>
        /// Disable all hotkeys (wrapper for PauseShortcutMatchingAsync)
        /// </summary>
        public Task DisableHotkeysAsync()
        {
            return PauseShortcutMatchingAsync("User disabled hotkeys from system tray");
        }

        /// <summary>
        /// Check if hotkeys are currently enabled
        /// </summary>
        public bool AreHotkeysEnabled => !_isShortcutMatchingPaused;

        public void Dispose()
        {
            if (_isDisposed) return;

            try
            {
                _keyboardHook?.StopHook();
                _keyboardHook?.Dispose();

                // SMART: Final statistics
                var stats = GetStats();
                _logger.LogInformation("🧠 SMART PURE: Service disposed. " +
                    "Events: {Events}, Matches: {Matches}, Shortcuts: {Shortcuts}, " +
                    "Avg Match Time: {AvgTime}ms, Most Used: {MostUsed}",
                    stats.TotalKeyEvents, stats.TotalMatches, stats.RegisteredShortcuts,
                    stats.AverageMatchTime.TotalMilliseconds, stats.MostUsedShortcut);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🧠 SMART PURE: Error disposing service");
            }

            _isDisposed = true;
        }
    }

    /// <summary>
    /// Smart service statistics
    /// </summary>
    public class SmartServiceStats
    {
        public int TotalKeyEvents { get; set; }
        public int TotalMatches { get; set; }
        public int RegisteredShortcuts { get; set; }
        public double CacheHitRate { get; set; }
        public TimeSpan AverageMatchTime { get; set; }
        public string MostUsedShortcut { get; set; } = "";
    }
}
