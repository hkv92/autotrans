using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using WpfTextBox = System.Windows.Controls.TextBox;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;
using WpfApplication = System.Windows.Application;

namespace autoTrans.Presentation.Services
{
    /// <summary>
    /// Manages keyboard shortcut capture with real-time display and focus-based confirmation
    /// Supports standard keys, modifier keys, duplicate detection (Ctrl+Ctrl), and special VK codes (VK_255)
    /// </summary>
    public class ShortcutCaptureManager
    {
        #region P/Invoke for Special Keys
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        // Special VK codes
        private const int VK_255 = 255;
        private const int VK_LWIN = 0x5B;
        private const int VK_RWIN = 0x5C;
        #endregion

        #region Fields
        private readonly ILogger<ShortcutCaptureManager> _logger;
        private readonly WpfTextBox _textBox;
        private readonly List<string> _capturedKeys; // Keep for compatibility
        private readonly Dictionary<Key, int> _keyPressCount; // NEW: Focus-based counting
        private readonly List<string> _orderedKeys; // NEW: Maintain display order
        private string _originalText;

        // Master-Slave pattern: Delegate to query ViewModel state (SINGLE SOURCE OF TRUTH)
        private readonly Func<bool>? _shouldStartCapture;

        // REFACTOR: Removed _isCapturing - ViewModel is now single source of truth
        #endregion

        #region Events
        /// <summary>
        /// Fired when shortcut capture is completed (focus lost)
        /// </summary>
        public event Action<string> ShortcutCompleted;

        /// <summary>
        /// Fired when shortcut capture is cancelled
        /// </summary>
        public event Action ShortcutCancelled;
        #endregion

        #region Constructor
        public ShortcutCaptureManager(WpfTextBox textBox, ILogger<ShortcutCaptureManager> logger)
            : this(textBox, logger, null)
        {
        }

        public ShortcutCaptureManager(WpfTextBox textBox, ILogger<ShortcutCaptureManager> logger, Func<bool>? shouldStartCapture)
        {
            _textBox = textBox ?? throw new ArgumentNullException(nameof(textBox));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _shouldStartCapture = shouldStartCapture;

            _capturedKeys = new List<string>(); // Keep for compatibility
            _keyPressCount = new Dictionary<Key, int>(); // NEW: Focus-based counting
            _orderedKeys = new List<string>(); // NEW: Maintain display order

            // Attach events
            AttachEvents();

            var pattern = _shouldStartCapture != null ? "Master-Slave" : "Focus-based";
            _logger.LogInformation("🎯 ShortcutCaptureManager initialized for TextBox: {Name} ({Pattern} pattern)", _textBox.Name, pattern);
        }
        #endregion

        #region Event Attachment
        private void AttachEvents()
        {
            _textBox.PreviewKeyDown += OnPreviewKeyDown;
            _textBox.GotFocus += OnGotFocus;
            _textBox.LostFocus += OnLostFocus;
            
            // Window deactivation backup
            if (WpfApplication.Current.MainWindow != null)
            {
                WpfApplication.Current.MainWindow.Deactivated += OnWindowDeactivated;
            }
        }

        private void DetachEvents()
        {
            _textBox.PreviewKeyDown -= OnPreviewKeyDown;
            _textBox.GotFocus -= OnGotFocus;
            _textBox.LostFocus -= OnLostFocus;
            
            if (WpfApplication.Current.MainWindow != null)
            {
                WpfApplication.Current.MainWindow.Deactivated -= OnWindowDeactivated;
            }
        }
        #endregion

        #region Event Handlers
        private void OnGotFocus(object sender, RoutedEventArgs e)
        {
            StartCapture();
        }

        private void OnLostFocus(object sender, RoutedEventArgs e)
        {
            CompleteCapture();
        }

        private void OnWindowDeactivated(object sender, EventArgs e)
        {
            // REFACTOR: Check ViewModel state instead of _isCapturing
            // Backup completion when window loses focus
            if (_shouldStartCapture != null && _shouldStartCapture())
            {
                _logger.LogDebug("🔍 Window deactivated during capture - completing shortcut (ViewModel-controlled)");
                CompleteCapture();
            }
        }

        private void OnPreviewKeyDown(object sender, WpfKeyEventArgs e)
        {
            // REFACTOR: Check ViewModel state instead of _isCapturing
            if (_shouldStartCapture != null && !_shouldStartCapture())
            {
                return; // ViewModel says we're not capturing
            }

            e.Handled = true; // Prevent default behavior

            try
            {
                ProcessKeyPress(e.Key, e.SystemKey);
                UpdateDisplay();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing key press: {Key}", e.Key);
            }
        }
        #endregion

        #region Capture Management
        private void StartCapture()
        {
            // REFACTOR: Removed _isCapturing check - ViewModel is single source of truth
            // Master-Slave pattern: Ask ViewModel permission before clearing text
            if (_shouldStartCapture != null)
            {
                var shouldStart = _shouldStartCapture();
                _logger.LogInformation("🎯 MASTER-SLAVE: ViewModel permission check - ShouldStart={ShouldStart}", shouldStart);

                if (!shouldStart)
                {
                    _logger.LogInformation("🚫 MASTER-SLAVE: ViewModel denied capture start - skipping text clear");
                    return;
                }
            }

            // Store original text for potential restore
            _originalText = _textBox.Text;

            // Clear focus-session state (Master-Slave approach)
            _keyPressCount.Clear();
            _orderedKeys.Clear();
            _capturedKeys.Clear(); // Keep for compatibility

            // Always clear text when ViewModel allows (SINGLE SOURCE OF TRUTH)
            _textBox.Text = "";
            var pattern = _shouldStartCapture != null ? "Master-Slave" : "Focus-based";
            _logger.LogInformation("🎯 Started shortcut capture for {TextBox} ({Pattern} session) - ViewModel controls state", _textBox.Name, pattern);
        }

        private void CompleteCapture()
        {
            // REFACTOR: Removed _isCapturing check - always complete when called
            // ViewModel controls when this method is called via focus events

            // Use ordered keys for final shortcut (NEW approach)
            string finalShortcut = string.Join("+", _orderedKeys);

            if (string.IsNullOrEmpty(finalShortcut))
            {
                // IMMEDIATE RESTORE: Khôi phục ngay lập tức phím tắt cũ khi không có keys
                _textBox.Text = _originalText;
                _logger.LogInformation("🔄 IMMEDIATE RESTORE: No keys captured - restored original shortcut '{OriginalText}'", _originalText);

                // Fire cancelled event để ViewModel biết cần restore
                ShortcutCancelled?.Invoke();
            }
            else
            {
                // Keep the captured shortcut
                _textBox.Text = finalShortcut;
                _logger.LogInformation("🎯 Shortcut capture completed: '{Shortcut}' (ViewModel-controlled)", finalShortcut);
                ShortcutCompleted?.Invoke(finalShortcut);
            }
        }
        #endregion

        #region Key Processing
        private void ProcessKeyPress(Key key, Key systemKey)
        {
            // Use SystemKey for Alt combinations
            Key actualKey = (key == Key.System) ? systemKey : key;
            
            _logger.LogDebug("🔍 Processing key: {Key} (SystemKey: {SystemKey})", key, systemKey);

            // Check for special VK codes first
            if (CheckSpecialKeys())
            {
                return; // Special key handled
            }

            // Process standard WPF keys
            ProcessStandardKey(actualKey);
        }

        private bool CheckSpecialKeys()
        {
            // Check VK_255 (Fn key on some laptops)
            if (IsKeyPressed(VK_255))
            {
                _orderedKeys.Add("Fn"); // Add to ordered display
                AddKeyIfNotExists("Fn"); // Keep compatibility
                _logger.LogDebug("🔍 VK_255 (Fn) detected - added to focus session");
                return true;
            }

            // Check Windows keys
            if (IsKeyPressed(VK_LWIN) || IsKeyPressed(VK_RWIN))
            {
                _orderedKeys.Add("Win"); // Add to ordered display
                AddKeyIfNotExists("Win"); // Keep compatibility
                _logger.LogDebug("🔍 Windows key detected - added to focus session");
                return true;
            }

            return false;
        }

        private void ProcessStandardKey(Key key)
        {
            string keyName = GetKeyDisplayName(key);
            if (string.IsNullOrEmpty(keyName)) return;

            // FOCUS-BASED DUPLICATE DETECTION (NEW approach)
            // Count key presses in current focus session
            _keyPressCount[key] = _keyPressCount.GetValueOrDefault(key, 0) + 1;
            int currentCount = _keyPressCount[key];

            // Add to ordered display list
            _orderedKeys.Add(keyName);

            // Also add to legacy _capturedKeys for compatibility
            AddKeyIfNotExists(keyName);

            _logger.LogDebug("🔍 FOCUS-BASED: Key '{Key}' pressed {Count} times in session, added to display",
                keyName, currentCount);

            // Log duplicate detection
            if (currentCount > 1 && IsModifierKey(key))
            {
                _logger.LogInformation("🔄 FOCUS DUPLICATE: {Key} pressed {Count} times → will display as {Display}",
                    keyName, currentCount, string.Join("+", _orderedKeys));
            }
        }

        private void AddKeyIfNotExists(string keyName)
        {
            if (!_capturedKeys.Contains(keyName))
            {
                _capturedKeys.Add(keyName);
                _logger.LogDebug("🔍 Added key: {Key} (total: {Count})", keyName, _capturedKeys.Count);
            }
        }

        private void UpdateDisplay()
        {
            // Use ordered keys for real-time display (NEW approach)
            string displayText = string.Join("+", _orderedKeys);
            _textBox.Text = displayText;
            _logger.LogDebug("🔍 FOCUS DISPLAY: Updated to '{Text}' (from {Count} ordered keys)", displayText, _orderedKeys.Count);
        }
        #endregion

        #region Helper Methods
        private bool IsKeyPressed(int vkCode)
        {
            return (GetAsyncKeyState(vkCode) & 0x8000) != 0;
        }

        private bool IsModifierKey(Key key)
        {
            return key == Key.LeftCtrl || key == Key.RightCtrl ||
                   key == Key.LeftShift || key == Key.RightShift ||
                   key == Key.LeftAlt || key == Key.RightAlt ||
                   key == Key.LWin || key == Key.RWin;
        }

        private string GetKeyDisplayName(Key key)
        {
            return key switch
            {
                Key.LeftCtrl or Key.RightCtrl => "Ctrl",
                Key.LeftShift or Key.RightShift => "Shift", 
                Key.LeftAlt or Key.RightAlt => "Alt",
                Key.LWin or Key.RWin => "Win",
                Key.Space => "Space",
                Key.Tab => "Tab",
                Key.Enter => "Enter",
                Key.Escape => "Esc",
                Key.Back => "Backspace",
                Key.Delete => "Delete",
                Key.Insert => "Insert",
                Key.Home => "Home",
                Key.End => "End",
                Key.PageUp => "PageUp",
                Key.PageDown => "PageDown",
                Key.Up => "Up",
                Key.Down => "Down",
                Key.Left => "Left",
                Key.Right => "Right",
                Key.F1 => "F1", Key.F2 => "F2", Key.F3 => "F3", Key.F4 => "F4",
                Key.F5 => "F5", Key.F6 => "F6", Key.F7 => "F7", Key.F8 => "F8",
                Key.F9 => "F9", Key.F10 => "F10", Key.F11 => "F11", Key.F12 => "F12",
                _ => key.ToString()
            };
        }
        #endregion

        #region Dispose
        public void Dispose()
        {
            DetachEvents();
            _logger.LogInformation("🎯 ShortcutCaptureManager disposed");
        }
        #endregion
    }
}
