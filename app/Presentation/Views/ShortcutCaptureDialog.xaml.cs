using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;

namespace AutoTrans.Presentation.Views
{
    /// <summary>
    /// Professional shortcut capture dialog - Industry standard UX pattern
    /// </summary>
    public partial class ShortcutCaptureDialog : Window
    {
        #region P/Invoke for Enhanced VK Scanning
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
        #endregion

        private readonly ILogger<ShortcutCaptureDialog> _logger;
        private readonly HashSet<Key> _pressedKeys = new();

        private string _capturedShortcut = string.Empty;
        private readonly string _originalShortcut;
        private readonly IShortcutService? _shortcutService;

        // Universal double-press detection for dialog (enhanced with 1kn.md logic)
        private readonly Dictionary<Key, DateTime> _lastKeyPressTime = new();
        private readonly Dictionary<Key, DateTime> _lastKeyReleaseTime = new(); // Track KeyUp for proper double-press detection
        private readonly Dictionary<Key, int> _keyPressCount = new();
        private readonly TimeSpan _doublePressTimeout = TimeSpan.FromMilliseconds(500); // Chuẩn 1kn.md timing
        private readonly object _doublePressLock = new();

        // Smart Clear Logic (1kn.md chuẩn)
        private readonly HashSet<Key> _currentlyPressed = new(); // Session tracking cho true combinations

        /// <summary>
        /// The captured shortcut result
        /// </summary>
        public string CapturedShortcut => _capturedShortcut;

        /// <summary>
        /// Whether user clicked OK (true) or Cancel (false)
        /// </summary>
        public bool IsConfirmed { get; private set; } = false;

        public ShortcutCaptureDialog(string title, string currentShortcut = "", ILogger<ShortcutCaptureDialog>? logger = null, IShortcutService? shortcutService = null)
        {
            InitializeComponent();

            _logger = logger ?? Microsoft.Extensions.Logging.LoggerFactory.Create(builder =>
                builder.AddConsole().SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Debug)).CreateLogger<ShortcutCaptureDialog>();

            _shortcutService = shortcutService;

            _logger.LogInformation("🎯 DIALOG CONSTRUCTOR: Starting ShortcutCaptureDialog initialization");
            _logger.LogInformation("🎯 DIALOG CONSTRUCTOR: Title='{Title}', CurrentShortcut='{CurrentShortcut}'", title, currentShortcut);

            _originalShortcut = currentShortcut;
            
            // Set dialog title in window title
            this.Title = title;
            
            // Show current shortcut or placeholder
            if (!string.IsNullOrEmpty(currentShortcut))
            {
                ShortcutDisplayTextBlock.Text = currentShortcut;
                OkButton.IsEnabled = true;
                _capturedShortcut = currentShortcut;
            }
            else
            {
                ShortcutDisplayTextBlock.Text = "";
                OkButton.IsEnabled = false;
                _capturedShortcut = string.Empty;
            }

            // Focus the window for immediate key capture + Pause shortcut service
            this.Loaded += async (s, e) =>
            {
                _logger.LogInformation("🎯 DIALOG LOADED: Window loaded event triggered");
                this.Focus();
                _logger.LogInformation("🎯 DIALOG LOADED: Focus set, IsFocused={IsFocused}", this.IsFocused);

                // Pause only shortcut matching (not key detection) to allow Enhanced VK Scanning
                if (_shortcutService != null)
                {
                    await _shortcutService.PauseShortcutMatchingAsync("ShortcutCaptureDialog opened");
                    _logger.LogInformation("🔒 DIALOG: Shortcut matching paused, but key detection still active for Enhanced VK Scanning");

                    // Subscribe to Enhanced VK Scanning events (kept for compatibility)
                    _shortcutService.KeyboardDebugMessage += OnEnhancedVKDetected;
                    _logger.LogInformation("🔍 DIALOG: Subscribed to Enhanced VK Scanning events");
                }

                _logger.LogInformation("🔍 DIALOG LOADED: Ready for WPF + Enhanced VK Scanning key events");
            };

            // Resume shortcut matching when dialog closes
            this.Closing += async (s, e) =>
            {
                if (_shortcutService != null)
                {
                    // Unsubscribe from Enhanced VK events
                    _shortcutService.KeyboardDebugMessage -= OnEnhancedVKDetected;
                    _logger.LogInformation("🔍 DIALOG: Unsubscribed from Enhanced VK Scanning events");

                    await _shortcutService.ResumeShortcutMatchingAsync("ShortcutCaptureDialog closed");
                    _logger.LogInformation("🔓 DIALOG: Shortcut matching resumed after capture");
                }
            };

            // Add KeyUp event handler for proper double-press detection (3old logic)
            // KeyUp works better for modifier keys than PreviewKeyUp
            this.KeyUp += OnKeyUp;
            _logger.LogInformation("🎯 DIALOG: KeyUp event handler added for proper double-press detection");

            _logger.LogInformation("🎯 DIALOG: Shortcut capture dialog initialized - ready for immediate capture");
        }

        /// <summary>
        /// Handle KeyUp events for proper double-press detection (3old logic)
        /// KeyUp works better for modifier keys than PreviewKeyUp
        /// </summary>
        private void OnKeyUp(object sender, System.Windows.Input.KeyEventArgs e)
        {
            try
            {
                var key = e.Key == Key.System ? e.SystemKey : e.Key;

                // Session Tracking (3old chuẩn) - Remove key khi nhả
                _currentlyPressed.Remove(key);
                _logger.LogDebug("🔍 DIALOG KEY UP: Removed {Key} from currently pressed, remaining: {Count}",
                    key, _currentlyPressed.Count);

                // Track KeyUp time for double-press detection (3old logic)
                if (IsModifierKey(key))
                {
                    lock (_doublePressLock)
                    {
                        _lastKeyReleaseTime[key] = DateTime.UtcNow;
                        _logger.LogDebug("🔍 DIALOG KEY UP: Track release time for modifier {Key}", key);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔍 DIALOG KEY UP: Error handling KeyUp event");
            }
        }

        protected override void OnPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            try
            {
                // LOG: Track WPF key events to compare with low-level hook
                var keyCode = (int)e.Key;
                if (keyCode >= 230 && keyCode <= 255)
                {
                    _logger.LogInformation("🔍 WPF SPECIAL: Key={Key}, KeyCode={KeyCode}, Source=WPF_PREVIEW", e.Key, keyCode);
                }

                // Enhanced VK Scanning - check for special keys first
                if (ScanForSpecialKeys())
                {
                    _logger.LogInformation("🔍 SPECIAL KEY: Detected via VK scanning");
                    // Don't call UpdateDisplaySimple() if double-press was captured
                    // Double-press already updated the display in ScanForSpecialKeys()
                    if (string.IsNullOrEmpty(_capturedShortcut) || !_capturedShortcut.StartsWith("Double "))
                    {
                        UpdateDisplaySimple();
                    }
                    e.Handled = true;
                    return;
                }

                // Handle special keys
                if (e.Key == Key.Escape)
                {
                    _logger.LogInformation("🔄 DIALOG: Escape pressed - cancelling");
                    CancelButton_Click(this, new RoutedEventArgs());
                    return;
                }

                // Handle Enter key for confirmation (nhưng không cho nhập làm shortcut)
                if (e.Key == Key.Enter)
                {
                    if (OkButton.IsEnabled)
                    {
                        _logger.LogInformation("✅ DIALOG: Enter pressed - confirming");
                        OkButton_Click(this, new RoutedEventArgs());
                    }
                    else
                    {
                        _logger.LogInformation("🚫 DIALOG: Enter pressed but OK disabled - ignoring");
                    }
                    return; // Không cho Enter nhập làm shortcut
                }

                // Clear keys for Delete/Backspace - không cho phép nhập
                if (e.Key == Key.Delete || e.Key == Key.Back)
                {
                    _logger.LogInformation("🗑️ DIALOG: Delete/Backspace pressed - clearing");
                    ClearShortcut();
                    return;
                }

                // Check for double-press first
                _logger.LogInformation("🔍 WPF WORKFLOW: About to check double-press for Key={Key} (VK={(int)e.Key})", e.Key, (int)e.Key);

                if (CheckForDoublePress(e.Key))
                {
                    _logger.LogInformation("🎯 WPF WORKFLOW: Double-press confirmed for Key={Key} - Adding 2 keys to list", e.Key);

                    // Clear existing keys and add the same key twice (3old logic)
                    _pressedKeys.Clear();
                    _currentlyPressed.Clear();
                    _pressedKeys.Add(e.Key);
                    _pressedKeys.Add(e.Key); // Add same key twice for double-press

                    _logger.LogInformation("🎯 WPF DOUBLE-PRESS: Added {Key} twice to pressed keys, total: {Count}", e.Key, _pressedKeys.Count);

                    // Update display using FormatKeysForDisplay which will detect double pattern
                    UpdateDisplaySimple();

                    _logger.LogInformation("🎯 WPF DOUBLE-PRESS CAPTURED: Double {Key} - Dialog updated", e.Key);
                    e.Handled = true;
                    return;
                }

                _logger.LogInformation("🔍 WPF WORKFLOW: No double-press for Key={Key} - Continue to normal processing", e.Key);

                // Protection Logic (1kn.md chuẩn) - Non-modifier protect khỏi modifier invasion
                if (ShouldProtectFromModifierInvasion(e.Key))
                {
                    _logger.LogInformation("🛡️ PROTECTION: Blocked modifier invasion for {Key}", e.Key);
                    return; // Không thêm key này
                }

                // Smart Clear Logic (1kn.md chuẩn)
                if (ShouldClearExistingKeys(e.Key))
                {
                    _pressedKeys.Clear();
                    _currentlyPressed.Clear(); // Clear session tracking cũng
                    _logger.LogInformation("🧠 SMART CLEAR: Cleared existing keys for {Key}", e.Key);
                }

                // Session Tracking (1kn.md chuẩn) - Track key đang được giữ
                _currentlyPressed.Add(e.Key);

                // Add current key (both modifier and non-modifier)
                _pressedKeys.Add(e.Key);
                _logger.LogInformation("🔍 WPF ADDED: {Key} (VK={KeyCode}), Source=WPF_PREVIEW, CurrentlyPressed={Count}",
                    e.Key, (int)e.Key, _currentlyPressed.Count);

                // Validation Rules (1kn.md chuẩn)
                if (!IsValidCombination(_pressedKeys.ToList()))
                {
                    _logger.LogWarning("⚠️ VALIDATION: Invalid combination detected, but allowing for now");
                }

                // Update display immediately - ĐƠN GIẢN
                UpdateDisplaySimple();

                e.Handled = true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling key down in shortcut dialog");
            }
        }

        protected override void OnPreviewKeyUp(System.Windows.Input.KeyEventArgs e)
        {
            try
            {
                // Clear pressed keys on key up to prepare for next combination
                if (!IsModifierKey(e.Key))
                {
                    _pressedKeys.Clear();
                }
                else
                {
                    _pressedKeys.Remove(e.Key);
                }
                
                e.Handled = true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling key up in shortcut dialog");
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                IsConfirmed = true;
                _logger.LogInformation("💾 DIALOG: User clicked OK - confirming shortcut '{Shortcut}'", _capturedShortcut);
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling OK button click");
            }
        }



        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                IsConfirmed = false;
                _capturedShortcut = _originalShortcut; // Restore original
                _logger.LogInformation("💾 DIALOG: User clicked Cancel - discarding changes");
                this.DialogResult = false;
                this.Close();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling Cancel button click");
            }
        }

        private void ClearShortcut()
        {
            try
            {
                _pressedKeys.Clear();
                _capturedShortcut = string.Empty;
                ShortcutDisplayTextBlock.Text = "";
                OkButton.IsEnabled = false;

                // Clear double-press state
                lock (_doublePressLock)
                {
                    _lastKeyPressTime.Clear();
                    _keyPressCount.Clear();
                }

                _logger.LogInformation("🗑️ DIALOG: Clear clicked - Ready for new input");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing shortcut");
            }
        }

        private static bool IsModifierKey(Key key)
        {
            return key == Key.LeftCtrl || key == Key.RightCtrl ||
                   key == Key.LeftAlt || key == Key.RightAlt ||
                   key == Key.LeftShift || key == Key.RightShift ||
                   key == Key.LWin || key == Key.RWin;
        }

        // XÓA LOGIC DƯ THỪA - ScanAllVKCodes() không cần thiết
        // WPF OnPreviewKeyDown đã xử lý đủ tốt

        // XÓA LOGIC DƯ THỪA - IsSpecialVKCode() và IsWPFHandledKey() không cần thiết

        private void UpdateDisplaySimple()
        {
            _logger.LogInformation("🔍 UPDATE DISPLAY SIMPLE: Called with {PressedCount} pressed keys",
                _pressedKeys.Count);

            // Check if we have a special key captured via VK scanning
            if (!string.IsNullOrEmpty(_capturedShortcut) && _pressedKeys.Contains(Key.None))
            {
                ShortcutDisplayTextBlock.Text = _capturedShortcut;
                OkButton.IsEnabled = true;
                _logger.LogInformation("🔍 DISPLAY: Special key - '{Shortcut}'", _capturedShortcut);
                return;
            }

            // CHỈ WPF KEYS - đơn giản và rõ ràng
            var allKeys = new List<string>();

            // Process WPF keys for display
            foreach (var key in _pressedKeys.Where(k => k != Key.None))
            {
                var displayName = GetKeyDisplayNameSimple(key);
                allKeys.Add(displayName);
                _logger.LogInformation("🔍 DISPLAY: {Key} (VK={KeyCode}) → '{DisplayName}', Source=WPF_PROCESSED",
                    key, (int)key, displayName);
            }

            if (allKeys.Count == 0)
            {
                ShortcutDisplayTextBlock.Text = "";
                OkButton.IsEnabled = false;
                return;
            }

            // Enhanced Display Format (1kn.md chuẩn) - Detect double-press pattern
            var displayText = FormatKeysForDisplay(_pressedKeys.Where(k => k != Key.None).ToList());
            ShortcutDisplayTextBlock.Text = displayText;
            _logger.LogInformation("🔍 FINAL: '{DisplayText}' from {Count} keys", displayText, allKeys.Count);

            // Enable OK nếu có ít nhất 1 phím (bao gồm cả modifier keys)
            // Enable/disable OK button
            if (allKeys.Count > 0)
            {
                _capturedShortcut = displayText;
                OkButton.IsEnabled = true;
            }
            else
            {
                OkButton.IsEnabled = false;
            }
        }

        private string GetKeyDisplayNameSimple(Key key)
        {
            var keyCode = (int)key;

            // LOG: Track ALL VK processing in display logic for debugging
            _logger.LogInformation("🔍 DISPLAY DEBUG: Key={Key}, VK={KeyCode}, Source=DISPLAY_LOGIC", key, keyCode);

            // LOG: Track special VK processing in display logic
            if (keyCode >= 230 && keyCode <= 255)
            {
                _logger.LogInformation("🔍 DISPLAY SPECIAL: Key={Key}, VK={KeyCode}, Source=DISPLAY_LOGIC", key, keyCode);
            }

            return key switch
            {
                // Modifier keys
                Key.LeftCtrl or Key.RightCtrl => "Ctrl",
                Key.LeftAlt or Key.RightAlt => "Alt",
                Key.LeftShift or Key.RightShift => "Shift",
                Key.LWin or Key.RWin => "Win",

                // Letters A-Z
                Key.A => "A", Key.B => "B", Key.C => "C", Key.D => "D", Key.E => "E",
                Key.F => "F", Key.G => "G", Key.H => "H", Key.I => "I", Key.J => "J",
                Key.K => "K", Key.L => "L", Key.M => "M", Key.N => "N", Key.O => "O",
                Key.P => "P", Key.Q => "Q", Key.R => "R", Key.S => "S", Key.T => "T",
                Key.U => "U", Key.V => "V", Key.W => "W", Key.X => "X", Key.Y => "Y", Key.Z => "Z",

                // Numbers 0-9
                Key.D0 => "0", Key.D1 => "1", Key.D2 => "2", Key.D3 => "3", Key.D4 => "4",
                Key.D5 => "5", Key.D6 => "6", Key.D7 => "7", Key.D8 => "8", Key.D9 => "9",

                // Punctuation and Symbol keys (thông dụng)
                Key.OemTilde => "`",           // ` ~ (backtick/tilde)
                Key.OemMinus => "-",           // - _ (minus/underscore)
                Key.OemPlus => "=",            // = + (equals/plus)
                Key.OemOpenBrackets => "[",    // [ { (open bracket/brace)
                Key.OemCloseBrackets => "]",   // ] } (close bracket/brace)
                Key.OemPipe => "\\",           // \ | (backslash/pipe)
                Key.OemSemicolon => ";",       // ; : (semicolon/colon)
                Key.OemQuotes => "'",          // ' " (apostrophe/quote)
                Key.OemComma => ",",           // , < (comma/less than)
                Key.OemPeriod => ".",          // . > (period/greater than)
                Key.OemQuestion => "/",        // / ? (slash/question mark)

                // Function keys
                Key.F1 => "F1", Key.F2 => "F2", Key.F3 => "F3", Key.F4 => "F4",
                Key.F5 => "F5", Key.F6 => "F6", Key.F7 => "F7", Key.F8 => "F8",
                Key.F9 => "F9", Key.F10 => "F10", Key.F11 => "F11", Key.F12 => "F12",

                // Navigation keys
                Key.Up => "Up", Key.Down => "Down", Key.Left => "Left", Key.Right => "Right",
                Key.Home => "Home", Key.End => "End", Key.PageUp => "PageUp", Key.PageDown => "PageDown",
                Key.Insert => "Insert", Key.Delete => "Delete",

                // Special keys
                Key.Space => "Space", Key.Enter => "Enter", Key.Escape => "Esc", Key.Tab => "Tab",
                Key.Back => "Backspace", Key.CapsLock => "CapsLock", Key.NumLock => "NumLock",
                Key.Scroll => "ScrollLock", Key.PrintScreen => "PrintScreen", Key.Pause => "Pause",
                Key.Apps => "Menu", Key.Sleep => "Sleep",

                // NumPad
                Key.NumPad0 => "NumPad0", Key.NumPad1 => "NumPad1", Key.NumPad2 => "NumPad2",
                Key.NumPad3 => "NumPad3", Key.NumPad4 => "NumPad4", Key.NumPad5 => "NumPad5",
                Key.NumPad6 => "NumPad6", Key.NumPad7 => "NumPad7", Key.NumPad8 => "NumPad8", Key.NumPad9 => "NumPad9",
                Key.Add => "NumPad+", Key.Subtract => "NumPad-", Key.Multiply => "NumPad*", Key.Divide => "NumPad/",
                Key.Decimal => "NumPad.", Key.Separator => "NumPadSeparator",



                // Numpad keys (VK_96-VK_105)
                _ when keyCode >= 96 && keyCode <= 105 => $"Num{keyCode - 96}",

                // Numpad special keys
                _ when keyCode == 106 => "NumMultiply",
                _ when keyCode == 107 => "NumAdd",
                _ when keyCode == 108 => "NumSeparator",
                _ when keyCode == 109 => "NumSubtract",
                _ when keyCode == 110 => "NumDecimal",
                _ when keyCode == 111 => "NumDivide",
                _ when keyCode == 144 => "NumLock",

                // Additional common VK codes (từ log test)
                _ when keyCode == 156 => "Alt",        // VK_156 từ log - Alt key
                _ when keyCode == 192 => "`",          // VK_192 - backtick key
                _ when keyCode == 189 => "-",          // VK_189 - minus key

                // Punctuation keys VK codes (từ log test - low-level hook) - WITH DEBUG LOGGING
                _ when keyCode == 187 => LogAndReturn("=", keyCode, "VK_187 Equals"),
                _ when keyCode == 219 => LogAndReturn("[", keyCode, "VK_219 Left Bracket"),
                _ when keyCode == 221 => LogAndReturn("]", keyCode, "VK_221 Right Bracket"),
                _ when keyCode == 186 => LogAndReturn(";", keyCode, "VK_186 Semicolon"),
                _ when keyCode == 222 => LogAndReturn("'", keyCode, "VK_222 Apostrophe"),
                _ when keyCode == 191 => LogAndReturn("/", keyCode, "VK_191 Slash"),
                _ when keyCode == 188 => LogAndReturn(",", keyCode, "VK_188 Comma"),
                _ when keyCode == 190 => LogAndReturn(".", keyCode, "VK_190 Period"),
                _ when keyCode == 220 => LogAndReturn("\\", keyCode, "VK_220 Backslash"),

                // Arrow keys VK codes (từ log test) - WITH DEBUG LOGGING
                _ when keyCode == 37 => LogAndReturn("Left", keyCode, "VK_37 Arrow Left"),
                _ when keyCode == 38 => LogAndReturn("Up", keyCode, "VK_38 Arrow Up"),
                _ when keyCode == 39 => LogAndReturn("Right", keyCode, "VK_39 Arrow Right"),
                _ when keyCode == 40 => LogAndReturn("Down", keyCode, "VK_40 Arrow Down"),

                // Common system keys VK codes
                _ when keyCode == 8 => "Backspace",       // VK_BACK
                _ when keyCode == 9 => "Tab",             // VK_TAB
                _ when keyCode == 13 => "Enter",          // VK_RETURN
                _ when keyCode == 16 => "Shift",          // VK_SHIFT
                _ when keyCode == 17 => "Ctrl",           // VK_CONTROL
                _ when keyCode == 18 => "Alt",            // VK_MENU (Alt)
                _ when keyCode == 20 => "CapsLock",       // VK_CAPITAL
                _ when keyCode == 27 => "Esc",            // VK_ESCAPE
                _ when keyCode == 32 => "Space",          // VK_SPACE
                _ when keyCode == 33 => "PageUp",         // VK_PRIOR
                _ when keyCode == 34 => "PageDown",       // VK_NEXT
                _ when keyCode == 35 => "End",            // VK_END
                _ when keyCode == 36 => "Home",           // VK_HOME
                _ when keyCode == 45 => "Insert",         // VK_INSERT
                _ when keyCode == 46 => "Delete",         // VK_DELETE

                // Media and browser keys (thông dụng)
                _ when keyCode == 173 => "VolumeMute",     // VK_VOLUME_MUTE
                _ when keyCode == 174 => "VolumeDown",     // VK_VOLUME_DOWN
                _ when keyCode == 175 => "VolumeUp",       // VK_VOLUME_UP
                _ when keyCode == 176 => "MediaNext",      // VK_MEDIA_NEXT_TRACK
                _ when keyCode == 177 => "MediaPrev",      // VK_MEDIA_PREV_TRACK
                _ when keyCode == 178 => "MediaStop",      // VK_MEDIA_STOP
                _ when keyCode == 179 => "MediaPlay",      // VK_MEDIA_PLAY_PAUSE

                // Numbers VK codes (VK_48-VK_57)
                _ when keyCode >= 48 && keyCode <= 57 => $"{keyCode - 48}",    // VK_0 to VK_9

                // Letters VK codes (VK_65-VK_90)
                _ when keyCode >= 65 && keyCode <= 90 => $"{(char)keyCode}",   // VK_A to VK_Z

                // Function keys VK codes (VK_112-VK_135)
                _ when keyCode >= 112 && keyCode <= 123 => $"F{keyCode - 111}", // VK_F1 to VK_F12
                _ when keyCode >= 124 && keyCode <= 135 => $"F{keyCode - 111}", // VK_F13 to VK_F24

                // Extended keys
                _ when keyCode == 91 => "Win",            // VK_LWIN
                _ when keyCode == 92 => "Win",            // VK_RWIN
                _ when keyCode == 93 => "Menu",           // VK_APPS
                _ when keyCode == 44 => "PrintScreen",    // VK_SNAPSHOT
                _ when keyCode == 145 => "ScrollLock",    // VK_SCROLL
                _ when keyCode == 19 => "Pause",          // VK_PAUSE

                // Special VK codes bridged from LOW_LEVEL_HOOK
                _ when keyCode == 255 => "VK_255",

                // Fallback for unknown keys
                _ => LogAndReturn($"VK_{keyCode}", keyCode, "FALLBACK - Unknown key")
            };
        }

        /// <summary>
        /// Helper method to log mapping results and return display name
        /// </summary>
        private string LogAndReturn(string displayName, int keyCode, string mappingInfo)
        {
            _logger.LogInformation("🎯 MAPPING SUCCESS: VK_{KeyCode} → '{DisplayName}' ({Info})", keyCode, displayName, mappingInfo);
            return displayName;
        }

        /// <summary>
        /// Universal double-press detection for dialog (Enhanced with 3old logic)
        /// CHỈ detect double-press khi:
        /// 1. Time diff trong khoảng cho phép
        /// 2. Có KeyUp giữa 2 lần KeyDown (lastReleaseTime > lastPressTime)
        /// </summary>
        private bool CheckForDoublePress(Key key)
        {
            lock (_doublePressLock)
            {
                var now = DateTime.UtcNow;
                var keyCode = (int)key;

                if (_lastKeyPressTime.TryGetValue(key, out var lastPressTime) &&
                    _lastKeyReleaseTime.TryGetValue(key, out var lastReleaseTime))
                {
                    var timeDiff = now - lastPressTime;

                    // CHỈ detect double-press khi:
                    // 1. Time diff trong khoảng cho phép
                    // 2. Có KeyUp giữa 2 lần KeyDown (lastReleaseTime > lastPressTime)
                    if (timeDiff <= _doublePressTimeout && lastReleaseTime > lastPressTime)
                    {
                        // Double-press thật sự detected (3old logic)
                        _logger.LogInformation("🔄 DIALOG DOUBLE-PRESS: REAL Double {Key} detected (time: {TimeDiff}ms, có KeyUp)",
                            key, timeDiff.TotalMilliseconds);

                        // Clear state for next detection
                        _keyPressCount.Clear();
                        _lastKeyPressTime.Clear();
                        _lastKeyReleaseTime.Clear();

                        return true;
                    }
                    else if (timeDiff <= _doublePressTimeout)
                    {
                        // Key repeat bỏ qua (KHÔNG có KeyUp)
                        _logger.LogDebug("🔄 DIALOG KEY REPEAT: {Key} key repeat ignored (time: {TimeDiff}ms, KHÔNG có KeyUp)",
                            key, timeDiff.TotalMilliseconds);
                    }
                    else
                    {
                        // Too much time passed, reset
                        _logger.LogDebug("🔄 DIALOG TIMEOUT: {Key} timeout ({TimeDiff}ms > {Timeout}ms), reset",
                            key, timeDiff.TotalMilliseconds, _doublePressTimeout.TotalMilliseconds);
                    }
                }

                // Update last press time
                _lastKeyPressTime[key] = now;
                return false;
            }
        }

        /// <summary>
        /// Check for VK double-press within time window (VK Codes, enhanced with 3old logic)
        /// Note: VK codes từ low-level hook không có KeyUp tracking trực tiếp trong WPF,
        /// nhưng GlobalKeyboardHook đã track KeyUp events và pass qua ShortcutService
        /// </summary>
        private bool CheckForVKDoublePress(int vkCode)
        {
            _logger.LogInformation("🔍 VK DOUBLE-PRESS CHECK: Starting check for VK_{VK}", vkCode);

            lock (_doublePressLock)
            {
                var now = DateTime.UtcNow;

                // Use VK code as key for tracking
                var vkKey = (Key)(-vkCode); // Negative to avoid conflict with WPF Key enum
                _logger.LogInformation("🔍 VK DOUBLE-PRESS CHECK: Using tracking key {VkKey} for VK_{VK}", (int)vkKey, vkCode);

                if (_lastKeyPressTime.TryGetValue(vkKey, out var lastPressTime) &&
                    _lastKeyReleaseTime.TryGetValue(vkKey, out var lastReleaseTime))
                {
                    var timeDiff = now - lastPressTime;

                    // CHỈ detect double-press khi:
                    // 1. Time diff trong khoảng cho phép
                    // 2. Có KeyUp giữa 2 lần KeyDown (lastReleaseTime > lastPressTime)
                    if (timeDiff <= _doublePressTimeout && lastReleaseTime > lastPressTime)
                    {
                        // VK Double-press thật sự detected
                        _logger.LogInformation("🎯 VK DOUBLE-PRESS DETECTED: REAL VK_{VK} detected (time: {TimeDiff}ms, có KeyUp)",
                            vkCode, timeDiff.TotalMilliseconds);

                        // Clear counters to prevent triple-press
                        _keyPressCount.Remove(vkKey);
                        _lastKeyPressTime.Remove(vkKey);
                        _lastKeyReleaseTime.Remove(vkKey);
                        return true;
                    }
                    else if (timeDiff <= _doublePressTimeout)
                    {
                        // Key repeat bỏ qua (KHÔNG có KeyUp)
                        _logger.LogDebug("🔄 VK KEY REPEAT: VK_{VK} key repeat ignored (time: {TimeDiff}ms, KHÔNG có KeyUp)",
                            vkCode, timeDiff.TotalMilliseconds);
                    }
                    else
                    {
                        // Too much time passed, reset
                        _logger.LogDebug("🔄 VK TIMEOUT: VK_{VK} timeout ({TimeDiff}ms > {Timeout}ms), reset",
                            vkCode, timeDiff.TotalMilliseconds, _doublePressTimeout.TotalMilliseconds);
                    }
                }

                // Update last press time
                _lastKeyPressTime[vkKey] = now;
                _logger.LogInformation("🔍 VK DOUBLE-PRESS CHECK: VK_{VK} - No double-press detected", vkCode);
                return false;
            }
        }

        /// <summary>
        /// Get display name for double-press format
        /// </summary>
        private string GetKeyDisplayNameForDoublePress(Key key)
        {
            var keyCode = (int)key;
            _logger.LogInformation("🔍 DISPLAY NAME DEBUG: Key={Key}, VK={VK}", key, keyCode);

            // ALWAYS use WPF mapping for WPF keys (not Enhanced VK mapping)
            // This fixes the issue where Key.LeftCtrl=118 was mapped to F7 instead of Ctrl
            _logger.LogInformation("🔍 DISPLAY NAME DEBUG: Using WPF mapping for Key={Key}", key);
            var displayName = GetKeyDisplayNameSimple(key);
            var finalResult = displayName.Replace(" ", "").Replace("+", "");
            _logger.LogInformation("🔍 DISPLAY NAME DEBUG: Key={Key} -> '{DisplayName}' -> '{FinalResult}'", key, displayName, finalResult);

            // Remove spaces and special characters for clean double-press format
            return finalResult;
        }

        /// <summary>
        /// Enhanced VK Scanning - scan for special keys that WPF can't detect
        /// </summary>
        private bool ScanForSpecialKeys()
        {
            // Scan range of VK codes for special keys only (skip common keys)
            for (int vk = 0; vk <= 255; vk++)
            {
                if (IsKeyPressed(vk))
                {
                    // Skip if it's a common key that WPF already handles
                    if (IsCommonVKCode(vk))
                    {
                        _logger.LogInformation("🔍 VK SCAN DEBUG: VK_{VK} is common key - SKIPPED by VK SCAN", vk);
                        continue;
                    }

                    _logger.LogInformation("🔍 VK SCAN DEBUG: VK_{VK} is special key - PROCESSING by VK SCAN", vk);

                    string keyName = GetEnhancedVKDisplayName(vk);

                    // Check for VK double-press first (VK SCAN workflow)
                    _logger.LogInformation("🔍 VK SCAN WORKFLOW: About to check double-press for VK_{VK}", vk);

                    if (CheckForVKDoublePress(vk))
                    {
                        _logger.LogInformation("🎯 VK SCAN WORKFLOW: Double-press confirmed for VK_{VK} - Getting display name", vk);

                        var doublePressResult = $"Double {keyName}";

                        _logger.LogInformation("🎯 VK SCAN WORKFLOW: Display name '{DisplayName}' -> Result '{Result}'", keyName, doublePressResult);

                        // Set double-press as captured shortcut
                        _capturedShortcut = doublePressResult;
                        ShortcutDisplayTextBlock.Text = doublePressResult;
                        OkButton.IsEnabled = true;

                        _logger.LogInformation("🎯 VK SCAN DOUBLE-PRESS CAPTURED: {DoublePressResult} (VK_{VK}) - Dialog updated", doublePressResult, vk);
                        return true; // Double-press captured, exit scanning immediately
                    }

                    _logger.LogInformation("🔍 VK SCAN WORKFLOW: No double-press for VK_{VK} - Continue to single key processing", vk);

                    // Add special key to pressed keys using a unique approach
                    var specialKeyName = $"VK_{vk:X2}";
                    if (!_pressedKeys.Any(k => k.ToString().Contains(specialKeyName)))
                    {
                        // Use Key.None as marker for special keys
                        _pressedKeys.Add(Key.None);
                        _logger.LogInformation("🔍 VK SCAN: Found special key VK_{VK:X2} = {KeyName}", vk, keyName);

                        // Clear existing keys and add the special key
                        _pressedKeys.Clear();
                        _pressedKeys.Add(Key.None); // Marker for special key

                        // Store the special key name for display
                        _capturedShortcut = keyName;
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Check if VK code is pressed
        /// </summary>
        private bool IsKeyPressed(int vkCode)
        {
            return (GetAsyncKeyState(vkCode) & 0x8000) != 0;
        }

        /// <summary>
        /// Enhanced VK display name with comprehensive mapping
        /// </summary>
        private string GetEnhancedVKDisplayName(int vk)
        {
            // LOG: Track VK mapping for debugging
            _logger.LogInformation("🔍 VK MAPPING: Processing VK_{VK} (0x{VK:X2})", vk, vk);

            var result = vk switch
            {
                // Punctuation keys VK codes (từ log test - CHÍNH XÁC)
                187 => "=",          // VK_187 (0xBB) - equals key
                219 => "[",          // VK_219 (0xDB) - left bracket
                221 => "]",          // VK_221 (0xDD) - right bracket
                186 => ";",          // VK_186 (0xBA) - semicolon
                222 => "'",          // VK_222 (0xDE) - apostrophe
                191 => "/",          // VK_191 (0xBF) - slash
                188 => ",",          // VK_188 (0xBC) - comma
                190 => ".",          // VK_190 (0xBE) - period
                220 => "\\",         // VK_220 (0xDC) - backslash
                192 => "`",          // VK_192 (0xC0) - backtick
                189 => "-",          // VK_189 (0xBD) - minus

                // Arrow keys VK codes (từ log test - CHÍNH XÁC)
                37 => "Left",        // VK_37 (0x25) - left arrow
                38 => "Up",          // VK_38 (0x26) - up arrow
                39 => "Right",       // VK_39 (0x27) - right arrow
                40 => "Down",        // VK_40 (0x28) - down arrow

                // Navigation keys
                33 => "PageUp",      // VK_33 (0x21) - page up
                34 => "PageDown",    // VK_34 (0x22) - page down
                35 => "End",         // VK_35 (0x23) - end
                36 => "Home",        // VK_36 (0x24) - home
                45 => "Insert",      // VK_45 (0x2D) - insert
                46 => "Delete",      // VK_46 (0x2E) - delete

                // Numpad keys (VK_NUMPAD0-VK_NUMPAD9: 0x60-0x69)
                >= 0x60 and <= 0x69 => $"Num{vk - 0x60}",     // Num0-Num9

                // Numpad special keys
                0x6A => "NumMultiply",   // VK_MULTIPLY
                0x6B => "NumAdd",        // VK_ADD
                0x6C => "NumSeparator",  // VK_SEPARATOR
                0x6D => "NumSubtract",   // VK_SUBTRACT
                0x6E => "NumDecimal",    // VK_DECIMAL
                0x6F => "NumDivide",     // VK_DIVIDE
                0x90 => "NumLock",       // VK_NUMLOCK



                // Common keys (A-Z, 0-9, F1-F12) - WPF handles these
                >= 0x41 and <= 0x5A => ((char)vk).ToString(), // A-Z
                >= 0x30 and <= 0x39 => ((char)vk).ToString(), // 0-9
                >= 0x70 and <= 0x87 => $"F{vk - 0x6F}",       // F1-F24

                // Multimedia keys (NEW - not in 1old)
                0xAD => "Volume Mute",
                0xAE => "Volume Down",
                0xAF => "Volume Up",
                0xB0 => "Next Track",
                0xB1 => "Previous Track",
                0xB2 => "Stop Media",
                0xB3 => "Play/Pause",

                // Browser keys (NEW - not in 1old)
                0xA6 => "Browser Back",
                0xA7 => "Browser Forward",
                0xA8 => "Browser Refresh",
                0xA9 => "Browser Stop",
                0xAA => "Browser Search",
                0xAB => "Browser Favorites",
                0xAC => "Browser Home",

                // Launch keys (NEW - not in 1old)
                0xB4 => "Launch Mail",
                0xB5 => "Launch Media",
                0xB6 => "Launch App1",
                0xB7 => "Launch App2",

                // System keys
                8 => "Backspace",    // VK_BACK
                9 => "Tab",          // VK_TAB
                13 => "Enter",       // VK_RETURN
                16 => "Shift",       // VK_SHIFT
                17 => "Ctrl",        // VK_CONTROL
                18 => "Alt",         // VK_MENU (Alt)
                20 => "CapsLock",    // VK_CAPITAL
                27 => "Esc",         // VK_ESCAPE
                32 => "Space",       // VK_SPACE
                44 => "PrintScreen", // VK_SNAPSHOT
                19 => "Pause",       // VK_PAUSE
                145 => "ScrollLock", // VK_SCROLL

                // Left/Right variants of modifier keys (VK codes)
                160 => "Shift",      // VK_LSHIFT (0xA0)
                161 => "Shift",      // VK_RSHIFT (0xA1)
                162 => "Ctrl",       // VK_LCONTROL (0xA2)
                163 => "Ctrl",       // VK_RCONTROL (0xA3)
                164 => "Alt",        // VK_LMENU (0xA4) - Left Alt
                165 => "Alt",        // VK_RMENU (0xA5) - Right Alt

                // Special keys
                0x5B => "Win", // VK_LWIN
                0x5C => "Win", // VK_RWIN
                0x5D => "Menu", // VK_APPS

                // Fallback - hiển thị mã VK cho các phím đặc biệt khác
                _ => $"VK_{vk}"
            };

            // LOG: Track mapping result
            _logger.LogInformation("🎯 VK MAPPING RESULT: VK_{VK} → '{Result}'", vk, result);
            return result;
        }

        /// <summary>
        /// Check if VK code is a common key that WPF already handles
        /// </summary>
        private bool IsCommonVKCode(int vk)
        {
            return vk switch
            {
                >= 0x41 and <= 0x5A => true, // A-Z
                >= 0x30 and <= 0x39 => true, // 0-9
                >= 0x70 and <= 0x7B => true, // F1-F12
                0x20 => true, // Space
                0x0D => true, // Enter
                0x1B => true, // Esc
                0x09 => true, // Tab
                0x08 => true, // Backspace
                0x2E => true, // Delete
                0x10 => true, // Shift (VK_SHIFT)
                0x11 => true, // Ctrl (VK_CONTROL)
                0x12 => true, // Alt (VK_MENU)
                0xA0 => true, // Left Shift (VK_LSHIFT)
                0xA1 => true, // Right Shift (VK_RSHIFT)
                0xA2 => true, // Left Ctrl (VK_LCONTROL) - QUAN TRỌNG
                0xA3 => true, // Right Ctrl (VK_RCONTROL)
                0xA4 => true, // Left Alt (VK_LMENU)
                0xA5 => true, // Right Alt (VK_RMENU)
                0x5B => true, // Left Win (VK_LWIN)
                0x5C => true, // Right Win (VK_RWIN)
                // Special VK codes that interfere with WPF keys
                0xE7 => true, // VK_231 - interferes with A, E keys (IME/keyboard driver issue)
                _ => false
            };
        }

        protected override void OnClosed(EventArgs e)
        {
            // XÓA LOGIC DƯ THỪA - Timer cleanup không cần thiết
            base.OnClosed(e);
        }

        /// <summary>
        /// Handle Enhanced VK Scanning events for special keys bridged from LOW_LEVEL_HOOK
        /// </summary>
        private void OnEnhancedVKDetected(object? sender, EventArgs e)
        {
            try
            {
                if (e is KeyboardDebugEventArgs debugArgs)
                {
                    _logger.LogInformation("🔍 BRIDGE RECEIVED: {Message}", debugArgs.Message);

                    // Check if this is VK_255 or other special VK codes
                    if (debugArgs.Data.TryGetValue("VirtualKeyCode", out var vkCodeObj) &&
                        vkCodeObj is int vkCode &&
                        debugArgs.Data.TryGetValue("KeyName", out var keyNameObj) &&
                        keyNameObj is string keyName)
                    {
                        _logger.LogInformation("🔍 BRIDGE PROCESSING: VK_{VK} -> '{KeyName}' - Starting VK double-press check", vkCode, keyName);

                        // Check for VK double-press first (using VK code directly)
                        _logger.LogInformation("🔍 VK WORKFLOW: About to check double-press for VK_{VK}", vkCode);

                        if (CheckForVKDoublePress(vkCode))
                        {
                            _logger.LogInformation("🎯 VK WORKFLOW: Double-press confirmed for VK_{VK} - Getting display name", vkCode);

                            var keyDisplayName = GetEnhancedVKDisplayName(vkCode);
                            var doublePressResult = $"Double {keyDisplayName}";

                            _logger.LogInformation("🎯 VK WORKFLOW: Display name '{DisplayName}' -> Result '{Result}'", keyDisplayName, doublePressResult);

                            // Set double-press as captured shortcut
                            _capturedShortcut = doublePressResult;
                            ShortcutDisplayTextBlock.Text = doublePressResult;
                            OkButton.IsEnabled = true;

                            _logger.LogInformation("🎯 VK DOUBLE-PRESS CAPTURED: {DoublePressResult} (VK_{VK}) - Dialog updated", doublePressResult, vkCode);
                            return;
                        }

                        _logger.LogInformation("🔍 VK WORKFLOW: No double-press for VK_{VK} - Continue to single key processing", vkCode);

                        // Convert VK code to Key for pressed keys tracking
                        var specialKey = (Key)vkCode;

                        // Add to pressed keys using WPF Key enum approach
                        if (!_pressedKeys.Contains(specialKey))
                        {
                            _pressedKeys.Add(specialKey);
                            _logger.LogInformation("🔍 BRIDGE ADDED: VK_{VK} added to pressed keys, total: {Count}", vkCode, _pressedKeys.Count);

                            // Update display immediately
                            UpdateDisplaySimple();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in OnEnhancedVKDetected");
            }
        }

        #region Smart Clear Logic (1kn.md chuẩn)

        /// <summary>
        /// Kiểm tra xem có nên clear keys hiện tại không (Smart Clear Logic từ 1kn.md)
        /// True single key → Clear và thay thế
        /// Sequential press luôn thay thế
        /// </summary>
        private bool ShouldClearExistingKeys(Key newKey)
        {
            // Nếu chưa có key nào → không cần clear
            if (_pressedKeys.Count == 0)
                return false;

            // Nếu key mới là modifier → không clear (có thể là combination)
            if (IsModifierKey(newKey))
                return false;

            // Nếu đã có non-modifier key → clear và thay thế (True single key logic)
            if (_pressedKeys.Any(k => !IsModifierKey(k) && k != Key.None))
            {
                _logger.LogInformation("🧠 SMART CLEAR: True single key detected - clear and replace");
                return true;
            }

            // Sequential press logic: Nếu không có key nào đang được giữ → clear
            if (_currentlyPressed.Count == 0)
            {
                _logger.LogInformation("🧠 SMART CLEAR: Sequential press detected - clear and replace");
                return true;
            }

            return false;
        }



        /// <summary>
        /// Protection Logic (1kn.md chuẩn): Non-modifier protect khỏi modifier invasion
        /// Validation rules cho combinations
        /// </summary>
        private bool IsValidCombination(List<Key> keys)
        {
            var nonModifiers = keys.Where(k => !IsModifierKey(k) && k != Key.None).ToList();
            var modifiers = keys.Where(k => IsModifierKey(k)).ToList();

            // 1 key OK (single key hoặc single modifier)
            if (keys.Count == 1)
                return true;

            // 2 key cần 1+ modifier (trừ double-press)
            if (keys.Count == 2)
            {
                // Double-press của cùng key → OK
                if (keys[0] == keys[1])
                    return true;

                // Combination cần ít nhất 1 modifier
                return modifiers.Count >= 1;
            }

            // 3+ key cần 2+ modifier
            if (keys.Count >= 3)
            {
                return modifiers.Count >= 2;
            }

            return true;
        }

        /// <summary>
        /// Kiểm tra Non-modifier protection: Nếu đã có non-modifier, không cho modifier xâm nhập
        /// </summary>
        private bool ShouldProtectFromModifierInvasion(Key newKey)
        {
            // Nếu key mới không phải modifier → không cần protect
            if (!IsModifierKey(newKey))
                return false;

            // Nếu đã có non-modifier key → protect (không cho modifier xâm nhập)
            var hasNonModifier = _pressedKeys.Any(k => !IsModifierKey(k) && k != Key.None);
            if (hasNonModifier)
            {
                _logger.LogInformation("🛡️ PROTECTION: Non-modifier protect - blocking modifier {Key} invasion", newKey);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Format keys cho display theo chuẩn 1kn.md
        /// "Double Ctrl" cho UI, ["Ctrl", "Ctrl"] cho logic
        /// </summary>
        private string FormatKeysForDisplay(List<Key> keys)
        {
            if (keys.Count == 0)
                return "";

            // Detect double-press pattern (cùng key xuất hiện 2 lần liên tiếp)
            if (keys.Count == 2 && keys[0] == keys[1])
            {
                var keyName = GetKeyDisplayNameSimple(keys[0]);
                _logger.LogInformation("🎨 DISPLAY FORMAT: Double-press detected - '{KeyName}' → 'Double {KeyName}'", keyName);
                return $"Double {keyName}";
            }

            // Normal combination - join với +
            var allKeys = new List<string>();
            foreach (var key in keys)
            {
                var displayName = GetKeyDisplayNameSimple(key);
                allKeys.Add(displayName);
            }

            var result = allKeys.Count == 1 ? allKeys[0] : string.Join("+", allKeys);
            _logger.LogInformation("🎨 DISPLAY FORMAT: Normal combination - {Count} keys → '{Result}'", keys.Count, result);
            return result;
        }

        #endregion

    }
}
