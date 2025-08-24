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
        private readonly ILogger<ShortcutCaptureDialog> _logger;
        private readonly HashSet<Key> _pressedKeys = new();
        private string _capturedShortcut = string.Empty;
        private readonly string _originalShortcut;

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
            
            // Set dialog title
            TitleTextBlock.Text = title;
            
            // Show current shortcut if exists
            if (!string.IsNullOrEmpty(currentShortcut))
            {
                ShortcutDisplayTextBlock.Text = currentShortcut;
                OkButton.IsEnabled = true;
                _capturedShortcut = currentShortcut;
            }
            
            // Focus the window for key capture
            this.Loaded += (s, e) => this.Focus();
            
            _logger.LogInformation("🎯 DIALOG: Shortcut capture dialog opened - Title: {Title}, Current: {Current}", 
                title, currentShortcut);
        }

        protected override void OnPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            try
            {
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
                    ClearButton_Click(this, new RoutedEventArgs());
                    return;
                }

                // Ignore standalone modifier keys
                if (IsModifierKey(e.Key))
                {
                    _pressedKeys.Add(e.Key);
                    e.Handled = true;
                    return;
                }

                // Add current key
                _pressedKeys.Add(e.Key);
                
                // Convert to shortcut string
                var shortcutString = ConvertKeysToShortcutString(_pressedKeys);
                
                if (!string.IsNullOrEmpty(shortcutString))
                {
                    _capturedShortcut = shortcutString;
                    ShortcutDisplayTextBlock.Text = shortcutString;
                    OkButton.IsEnabled = true;
                    
                    _logger.LogInformation("🔄 DIALOG: Shortcut captured: {Shortcut}", shortcutString);
                }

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
                _logger.LogInformation("✅ DIALOG: OK clicked - Shortcut: {Shortcut}", _capturedShortcut);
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
                _logger.LogInformation("🔄 DIALOG: Cancel clicked - Restored to: {Original}", _originalShortcut);
                this.DialogResult = false;
                this.Close();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling Cancel button click");
            }
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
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
                _logger.LogError(ex, "Error handling Clear button click");
            }
        }

        private static bool IsModifierKey(Key key)
        {
            return key == Key.LeftCtrl || key == Key.RightCtrl ||
                   key == Key.LeftAlt || key == Key.RightAlt ||
                   key == Key.LeftShift || key == Key.RightShift ||
                   key == Key.LWin || key == Key.RWin;
        }

        private static string ConvertKeysToShortcutString(HashSet<Key> keys)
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

            // Must have at least one main key
            if (mainKeys.Count == 0) return string.Empty;

            // Combine modifiers and main keys
            var result = string.Join("+", modifiers.Concat(mainKeys));
            return result;
        }
    }
}
