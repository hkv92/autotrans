using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Presentation.Views
{
    /// <summary>
    /// Professional shortcut capture dialog - Industry standard UX pattern
    /// </summary>
    public partial class ShortcutCaptureDialog : Window
    {
        // XÓA LOGIC DƯ THỪA - P/Invoke và VK constants không cần thiết

        private readonly ILogger<ShortcutCaptureDialog> _logger;
        private readonly HashSet<Key> _pressedKeys = new();

        private string _capturedShortcut = string.Empty;
        private readonly string _originalShortcut;
        // XÓA LOGIC DƯ THỪA - Timer fields không cần thiết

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

            _logger.LogInformation("🎯 DIALOG CONSTRUCTOR: Starting ShortcutCaptureDialog initialization");
            _logger.LogInformation("🎯 DIALOG CONSTRUCTOR: Title='{Title}', CurrentShortcut='{CurrentShortcut}'", title, currentShortcut);

            _originalShortcut = currentShortcut;
            
            // Set dialog title in window title
            this.Title = title;
            
            // Always start in capture mode - show placeholder
            ShortcutDisplayTextBlock.Text = "Nhấn phím tắt...";
            OkButton.IsEnabled = !string.IsNullOrEmpty(currentShortcut); // Enable OK if has current shortcut
            _capturedShortcut = currentShortcut; // Keep current as fallback

            // Focus the window for immediate key capture + Timer để scan VK codes
            this.Loaded += (s, e) =>
            {
                _logger.LogInformation("🎯 DIALOG LOADED: Window loaded event triggered");
                this.Focus();
                _logger.LogInformation("🎯 DIALOG LOADED: Focus set, IsFocused={IsFocused}", this.IsFocused);

                // XÓA LOGIC DƯ THỪA - Timer VK scanning không cần thiết
                _logger.LogInformation("🔍 DIALOG LOADED: Ready for WPF key events only");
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

                // VK SCANNING ĐÃ XÓA - WPF xử lý đủ tốt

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

        // XÓA LOGIC DƯ THỪA - ScanAllVKCodes() không cần thiết
        // WPF OnPreviewKeyDown đã xử lý đủ tốt

        // XÓA LOGIC DƯ THỪA - IsSpecialVKCode() và IsWPFHandledKey() không cần thiết

        private void UpdateDisplaySimple()
        {
            _logger.LogInformation("🔍 UPDATE DISPLAY SIMPLE: Called with {PressedCount} pressed keys",
                _pressedKeys.Count);

            // CHỈ WPF KEYS - đơn giản và rõ ràng
            var allKeys = new List<string>();

            // Thêm WPF keys
            foreach (var key in _pressedKeys)
            {
                var displayName = GetKeyDisplayNameSimple(key);
                allKeys.Add(displayName);
                _logger.LogInformation("🔍 WPF KEY: {Key} → '{DisplayName}'", key, displayName);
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
            _logger.LogInformation("🔍 FINAL DISPLAY: '{DisplayText}' (from {WPFCount} WPF keys)",
                displayText, _pressedKeys.Count);

            // Enable OK nếu có ít nhất 1 main key (không phải modifier)
            bool hasMainKey = _pressedKeys.Any(k => !IsModifierKey(k));
            if (hasMainKey)
            {
                _capturedShortcut = displayText;
                OkButton.IsEnabled = true;
                _logger.LogInformation("✅ OK ENABLED: Has main key, shortcut = '{Shortcut}'", displayText);
            }
            else
            {
                OkButton.IsEnabled = false;
                _logger.LogInformation("❌ OK DISABLED: Only modifier keys, no main key");
            }
        }

        private string GetKeyDisplayNameSimple(Key key)
        {
            // HOÀN CHỈNH: Sao chép logic từ ShortcutService.GetKeyName()
            var keyCode = (int)key;
            _logger.LogInformation("🔍 GET DISPLAY NAME: Key={Key}, KeyCode={KeyCode}", key, keyCode);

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

                // NumPad
                Key.NumPad0 => "NumPad0", Key.NumPad1 => "NumPad1", Key.NumPad2 => "NumPad2",
                Key.NumPad3 => "NumPad3", Key.NumPad4 => "NumPad4", Key.NumPad5 => "NumPad5",
                Key.NumPad6 => "NumPad6", Key.NumPad7 => "NumPad7", Key.NumPad8 => "NumPad8", Key.NumPad9 => "NumPad9",
                Key.Add => "NumPad+", Key.Subtract => "NumPad-", Key.Multiply => "NumPad*", Key.Divide => "NumPad/",
                Key.Decimal => "NumPad.", Key.Separator => "NumPadSeparator",

                // Punctuation and symbols
                Key.OemComma => ",", Key.OemPeriod => ".", Key.OemQuestion => "/", Key.OemSemicolon => ";",
                Key.OemQuotes => "'", Key.OemOpenBrackets => "[", Key.OemCloseBrackets => "]",
                Key.OemBackslash => "\\", Key.OemMinus => "-", Key.OemPlus => "=",
                Key.OemTilde => "`",

                // Fallback for unknown keys
                _ => key.ToString()
            };
        }

        // XÓA LOGIC DƯ THỪA - ConvertKeysToShortcutString() không cần thiết
        // UpdateDisplaySimple() đã xử lý trực tiếp

        // XÓA LOGIC DƯ THỪA - GetVKCodeDisplayName() và IsCommonVKCode() không cần thiết
        // WPF GetKeyDisplayNameSimple() đã đủ

        protected override void OnClosed(EventArgs e)
        {
            // XÓA LOGIC DƯ THỪA - Timer cleanup không cần thiết
            base.OnClosed(e);
        }
    }
}
