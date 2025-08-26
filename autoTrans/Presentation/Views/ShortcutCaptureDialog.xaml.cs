using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Presentation.Views
{
    /// <summary>
    /// Professional shortcut capture dialog - Industry standard UX pattern
    /// </summary>
    public partial class ShortcutCaptureDialog : Window
    {
        #region P/Invoke for Special Keys
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        // Special VK codes - BASED ON LOG ANALYSIS
        private const int VK_231 = 231;  // Phím đặc biệt từ log
        private const int VK_255 = 255;  // Fn key (backup)
        private const int VK_190 = 190;  // Phím đặc biệt khác từ log
        private const int VK_LWIN = 0x5B;
        private const int VK_RWIN = 0x5C;
        #endregion

        private readonly ILogger<ShortcutCaptureDialog> _logger;
        private readonly HashSet<Key> _pressedKeys = new();
        private readonly HashSet<string> _specialKeys = new();
        private string _capturedShortcut = string.Empty;
        private readonly string _originalShortcut;
        private DispatcherTimer _keyCheckTimer;
        private int _timerTickCount = 0;

        /// <summary>
        /// The captured shortcut result
        /// </summary>
        public string CapturedShortcut => _capturedShortcut;

        /// <summary>
        /// Whether user clicked OK (true) or Cancel (false)
        /// </summary>
        public bool IsConfirmed { get; private set; } = false;

        public ShortcutCaptureDialog(string title, string currentShortcut = "", ILogger<ShortcutCaptureDialog>? logger = null)
        {
            InitializeComponent();
            
            _logger = logger ?? Microsoft.Extensions.Logging.LoggerFactory.Create(builder => 
                builder.AddConsole().SetMinimumLevel(LogLevel.Debug)).CreateLogger<ShortcutCaptureDialog>();
            
            _originalShortcut = currentShortcut;
            
            // Set dialog title in window title
            this.Title = title;
            
            // Always start in capture mode - show placeholder
            ShortcutDisplayTextBlock.Text = "Nhấn phím tắt...";
            OkButton.IsEnabled = !string.IsNullOrEmpty(currentShortcut); // Enable OK if has current shortcut
            _capturedShortcut = currentShortcut; // Keep current as fallback

            // Focus the window for immediate key capture - ĐƠN GIẢN
            this.Loaded += (s, e) =>
            {
                this.Focus();
                _logger.LogInformation("🎯 DIALOG: Focused and ready for key input");
            };

            _logger.LogInformation("🎯 DIALOG: Shortcut capture dialog initialized - ready for immediate capture");
        }

        protected override void OnPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            try
            {
                // LOG TẤT CẢ PHÍM - để debug
                _logger.LogInformation("🔍 KEY PRESSED: Key={Key}, KeyCode={KeyCode}, SystemKey={SystemKey}",
                    e.Key, (int)e.Key, e.SystemKey);

                // SCAN TẤT CẢ VK CODES để tìm phím đặc biệt đang được nhấn
                ScanAllVKCodes();

                // Handle special keys
                if (e.Key == Key.Escape)
                {
                    _logger.LogInformation("🔄 DIALOG: Escape pressed - cancelling");
                    CancelButton_Click(this, new RoutedEventArgs());
                    return;
                }

                if (e.Key == Key.Enter && OkButton.IsEnabled)
                {
                    _logger.LogInformation("✅ DIALOG: Enter pressed - confirming");
                    OkButton_Click(this, new RoutedEventArgs());
                    return;
                }

                // Clear keys for Delete/Backspace
                if (e.Key == Key.Delete || e.Key == Key.Back)
                {
                    _logger.LogInformation("🗑️ DIALOG: Delete/Backspace pressed - clearing");
                    ClearShortcut();
                    return;
                }

                // Add current key (both modifier and non-modifier)
                _pressedKeys.Add(e.Key);
                _logger.LogInformation("🔍 ADDED KEY: {Key} to pressed keys, total count: {Count}", e.Key, _pressedKeys.Count);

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
                ShortcutDisplayTextBlock.Text = "Nhấn phím tắt...";
                OkButton.IsEnabled = false;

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

        private void ScanAllVKCodes()
        {
            try
            {
                var currentSpecialKeys = new List<string>();

                // SCAN TẤT CẢ VK CODES từ 0-255
                for (int vkCode = 0; vkCode <= 255; vkCode++)
                {
                    if ((GetAsyncKeyState(vkCode) & 0x8000) != 0)
                    {
                        // Phím đang được nhấn - kiểm tra xem có phải phím đặc biệt không
                        if (IsSpecialVKCode(vkCode))
                        {
                            var keyName = $"VK_{vkCode}";
                            currentSpecialKeys.Add(keyName);
                            _logger.LogInformation("🔍 SPECIAL KEY DETECTED: VK_{VKCode} is pressed", vkCode);
                        }
                    }
                }

                // Cập nhật danh sách phím đặc biệt
                if (currentSpecialKeys.Count != _specialKeys.Count ||
                    !currentSpecialKeys.All(_specialKeys.Contains))
                {
                    _specialKeys.Clear();
                    _specialKeys.UnionWith(currentSpecialKeys);
                    _logger.LogInformation("🔍 SPECIAL KEYS UPDATED: Found {Count} special keys: [{Keys}]",
                        currentSpecialKeys.Count, string.Join(", ", currentSpecialKeys));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error scanning VK codes");
            }
        }

        private bool IsSpecialVKCode(int vkCode)
        {
            // BỎ QUA các phím thông thường đã được WPF xử lý
            return vkCode switch
            {
                // Bỏ qua modifier keys (đã có trong WPF)
                >= 0x10 and <= 0x12 => false, // Shift, Ctrl, Alt
                >= 0x5B and <= 0x5C => false, // Win keys

                // Bỏ qua chữ cái và số (đã có trong WPF)
                >= 0x30 and <= 0x39 => false, // 0-9
                >= 0x41 and <= 0x5A => false, // A-Z

                // Bỏ qua function keys thông thường
                >= 0x70 and <= 0x87 => false, // F1-F24

                // Bỏ qua navigation keys
                0x21 or 0x22 or 0x23 or 0x24 or 0x25 or 0x26 or 0x27 or 0x28 => false, // Page/Home/Arrow keys

                // Bỏ qua các phím thông thường khác
                0x08 or 0x09 or 0x0D or 0x1B or 0x20 => false, // Backspace, Tab, Enter, Esc, Space

                // TẤT CẢ PHÍM KHÁC là đặc biệt
                _ => true
            };
        }

        private void UpdateDisplaySimple()
        {
            _logger.LogInformation("🔍 UPDATE DISPLAY SIMPLE: Called with {PressedCount} pressed keys, {SpecialCount} special keys",
                _pressedKeys.Count, _specialKeys.Count);

            // TẤT CẢ PHÍM: WPF keys + Special VK keys
            var allKeys = new List<string>();

            // Thêm WPF keys
            foreach (var key in _pressedKeys)
            {
                var displayName = GetKeyDisplayNameSimple(key);
                allKeys.Add(displayName);
                _logger.LogInformation("🔍 WPF KEY: {Key} → '{DisplayName}'", key, displayName);
            }

            // Thêm Special VK keys
            foreach (var specialKey in _specialKeys)
            {
                allKeys.Add(specialKey);
                _logger.LogInformation("🔍 SPECIAL KEY: '{SpecialKey}'", specialKey);
            }

            if (allKeys.Count == 0)
            {
                ShortcutDisplayTextBlock.Text = "Nhấn phím tắt...";
                OkButton.IsEnabled = false;
                return;
            }

            // Hiển thị tất cả phím
            var displayText = allKeys.Count == 1 ? allKeys[0] : string.Join("+", allKeys);
            ShortcutDisplayTextBlock.Text = displayText;
            _logger.LogInformation("🔍 FINAL DISPLAY: '{DisplayText}' (from {WPFCount} WPF + {SpecialCount} special keys)",
                displayText, _pressedKeys.Count, _specialKeys.Count);

            // Enable OK nếu có ít nhất 1 phím (WPF main key hoặc special key)
            bool hasMainKey = _pressedKeys.Any(k => !IsModifierKey(k)) || _specialKeys.Count > 0;
            if (hasMainKey)
            {
                _capturedShortcut = displayText;
                OkButton.IsEnabled = true;
                _logger.LogInformation("✅ OK ENABLED: Has main key, shortcut = '{Shortcut}'", displayText);
            }
            else
            {
                _logger.LogInformation("⏳ WAITING: Only modifier keys, waiting for main key");
            }
        }

        private string GetKeyDisplayNameSimple(Key key)
        {
            // ĐƠN GIẢN: Hiển thị tên phím hoặc mã số
            var keyCode = (int)key;
            _logger.LogInformation("🔍 GET DISPLAY NAME: Key={Key}, KeyCode={KeyCode}", key, keyCode);

            return key switch
            {
                Key.LeftCtrl or Key.RightCtrl => "Ctrl",
                Key.LeftAlt or Key.RightAlt => "Alt",
                Key.LeftShift or Key.RightShift => "Shift",
                Key.LWin or Key.RWin => "Win",
                Key.Space => "Space",
                Key.Enter => "Enter",
                Key.Escape => "Esc",
                Key.Tab => "Tab",
                Key.Back => "Backspace",
                Key.Delete => "Delete",
                // Nếu không nhận diện được, hiển thị mã số
                _ when keyCode >= 0 && keyCode <= 255 => $"Key{keyCode}",
                _ => $"Unknown{keyCode}"
            };
        }

        private static string ConvertKeysToShortcutString(HashSet<Key> keys, List<string> specialKeys = null)
        {
            if (keys.Count == 0) return string.Empty;

            var modifiers = new List<string>();
            var mainKeys = new List<string>();

            foreach (var key in keys.OrderBy(k => k.ToString()))
            {
                switch (key)
                {
                    case Key.LeftCtrl:
                    case Key.RightCtrl:
                        if (!modifiers.Contains("Ctrl")) modifiers.Add("Ctrl");
                        break;
                    case Key.LeftAlt:
                    case Key.RightAlt:
                        if (!modifiers.Contains("Alt")) modifiers.Add("Alt");
                        break;
                    case Key.LeftShift:
                    case Key.RightShift:
                        if (!modifiers.Contains("Shift")) modifiers.Add("Shift");
                        break;
                    case Key.LWin:
                    case Key.RWin:
                        if (!modifiers.Contains("Win")) modifiers.Add("Win");
                        break;
                    default:
                        mainKeys.Add(key.ToString());
                        break;
                }
            }

            // Show modifiers even without main key for real-time display
            if (mainKeys.Count == 0 && modifiers.Count > 0)
            {
                // Chỉ hiển thị modifier đơn lẻ, không có dấu +
                if (modifiers.Count == 1)
                {
                    return modifiers[0];
                }
                // Nhiều modifier thì hiển thị với dấu +
                return string.Join("+", modifiers);
            }

            // Must have at least one main key for complete shortcut
            if (mainKeys.Count == 0) return string.Empty;

            // Add special keys to the result
            var allKeys = new List<string>();
            allKeys.AddRange(modifiers);
            allKeys.AddRange(mainKeys);

            // Add special keys if provided
            if (specialKeys != null && specialKeys.Count > 0)
            {
                allKeys.AddRange(specialKeys);
            }

            // Combine all keys
            var result = string.Join("+", allKeys);
            return result;
        }

        private static string GetKeyDisplayName(Key key)
        {
            return key switch
            {
                Key.LeftCtrl or Key.RightCtrl => "Ctrl",
                Key.LeftAlt or Key.RightAlt => "Alt",
                Key.LeftShift or Key.RightShift => "Shift",
                Key.LWin or Key.RWin => "Win",
                // Handle common keys with better display names
                Key.Space => "Space",
                Key.Enter => "Enter",
                Key.Escape => "Esc",
                Key.Tab => "Tab",
                Key.Back => "Backspace",
                Key.Delete => "Delete",
                Key.Home => "Home",
                Key.End => "End",
                Key.PageUp => "PageUp",
                Key.PageDown => "PageDown",
                Key.Left => "Left",
                Key.Up => "Up",
                Key.Right => "Right",
                Key.Down => "Down",
                // Function keys
                Key.F1 => "F1", Key.F2 => "F2", Key.F3 => "F3", Key.F4 => "F4",
                Key.F5 => "F5", Key.F6 => "F6", Key.F7 => "F7", Key.F8 => "F8",
                Key.F9 => "F9", Key.F10 => "F10", Key.F11 => "F11", Key.F12 => "F12",
                // Default case - check if it's an unknown special key
                _ => IsUnknownSpecialKey(key) ? $"Phím {(int)key}" : key.ToString()
            };
        }

        private static bool IsUnknownSpecialKey(Key key)
        {
            // Check if this is a key that doesn't have a standard name
            var keyCode = (int)key;
            return keyCode > 255 || (keyCode < 32 && keyCode != 8 && keyCode != 9 && keyCode != 13 && keyCode != 27);
        }

        protected override void OnClosed(EventArgs e)
        {
            // Cleanup timer
            _keyCheckTimer?.Stop();
            _keyCheckTimer = null;

            base.OnClosed(e);
        }
    }
}
