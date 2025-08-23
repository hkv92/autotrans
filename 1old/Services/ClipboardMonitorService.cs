using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace AutoTrans.POC.Services
{
    /// <summary>
    /// Clipboard Monitor Service for Auto Translation
    /// Monitors clipboard changes and triggers auto translation for pure text copy events
    /// </summary>
    public class ClipboardMonitorService : IDisposable
    {
        // Windows API constants
        private const int WM_CLIPBOARDUPDATE = 0x031D;
        
        // Windows API imports
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AddClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

        // Events
        public event Action<string>? TextCopied;
        public event Action<string>? DebugMessage;

        // State
        private Window? _window;
        private HwndSource? _hwndSource;
        private bool _isMonitoring = false;
        private bool _isDisposed = false;
        private string _lastClipboardText = string.Empty;
        private DateTime _lastClipboardTime = DateTime.MinValue;

        /// <summary>
        /// Start monitoring clipboard changes
        /// </summary>
        public bool StartMonitoring(Window window)
        {
            try
            {
                if (_isMonitoring || _isDisposed)
                    return false;

                _window = window;
                
                // Get window handle
                var windowInteropHelper = new WindowInteropHelper(_window);
                var hwnd = windowInteropHelper.Handle;
                
                if (hwnd == IntPtr.Zero)
                {
                    DebugMessage?.Invoke("ERROR: Cannot get window handle for clipboard monitoring");
                    return false;
                }

                // Create HwndSource for message handling
                _hwndSource = HwndSource.FromHwnd(hwnd);
                if (_hwndSource == null)
                {
                    DebugMessage?.Invoke("ERROR: Cannot create HwndSource for clipboard monitoring");
                    return false;
                }

                // Add message hook
                _hwndSource.AddHook(WndProc);

                // Register for clipboard notifications
                bool success = AddClipboardFormatListener(hwnd);
                if (!success)
                {
                    var error = Marshal.GetLastWin32Error();
                    DebugMessage?.Invoke($"ERROR: Failed to register clipboard listener. Error: {error}");
                    return false;
                }

                _isMonitoring = true;
                DebugMessage?.Invoke("✅ Clipboard monitoring started successfully");
                return true;
            }
            catch (Exception ex)
            {
                DebugMessage?.Invoke($"ERROR: Failed to start clipboard monitoring: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Stop monitoring clipboard changes
        /// </summary>
        public void StopMonitoring()
        {
            try
            {
                if (!_isMonitoring)
                    return;

                if (_hwndSource != null && _window != null)
                {
                    var windowInteropHelper = new WindowInteropHelper(_window);
                    var hwnd = windowInteropHelper.Handle;
                    
                    if (hwnd != IntPtr.Zero)
                    {
                        RemoveClipboardFormatListener(hwnd);
                    }

                    _hwndSource.RemoveHook(WndProc);
                    _hwndSource = null;
                }

                _isMonitoring = false;
                _window = null;
                
                DebugMessage?.Invoke("✅ Clipboard monitoring stopped");
            }
            catch (Exception ex)
            {
                DebugMessage?.Invoke($"ERROR: Failed to stop clipboard monitoring: {ex.Message}");
            }
        }

        /// <summary>
        /// Windows message procedure
        /// </summary>
        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_CLIPBOARDUPDATE)
            {
                HandleClipboardUpdate();
                handled = true;
            }
            
            return IntPtr.Zero;
        }

        /// <summary>
        /// Handle clipboard update notification
        /// </summary>
        private void HandleClipboardUpdate()
        {
            try
            {
                // Debounce rapid clipboard changes
                var now = DateTime.Now;
                if ((now - _lastClipboardTime).TotalMilliseconds < 100)
                {
                    return;
                }
                _lastClipboardTime = now;

                // Check if clipboard contains text
                if (!Clipboard.ContainsText())
                {
                    DebugMessage?.Invoke("📋 Clipboard update: No text content");
                    return;
                }

                // Get clipboard text
                string clipboardText = string.Empty;
                try
                {
                    clipboardText = Clipboard.GetText(TextDataFormat.UnicodeText) ?? 
                                   Clipboard.GetText(TextDataFormat.Text) ?? 
                                   string.Empty;
                }
                catch (Exception ex)
                {
                    DebugMessage?.Invoke($"ERROR: Failed to get clipboard text: {ex.Message}");
                    return;
                }

                // Validate text
                if (string.IsNullOrWhiteSpace(clipboardText))
                {
                    DebugMessage?.Invoke("📋 Clipboard update: Empty text");
                    return;
                }

                // Check if text changed (avoid duplicate processing)
                if (clipboardText == _lastClipboardText)
                {
                    DebugMessage?.Invoke("📋 Clipboard update: Same text as before");
                    return;
                }

                _lastClipboardText = clipboardText;

                // Filter out non-translatable content
                if (IsTranslatableText(clipboardText))
                {
                    DebugMessage?.Invoke($"📋 Pure text copied: '{clipboardText.Substring(0, Math.Min(50, clipboardText.Length))}...'");
                    TextCopied?.Invoke(clipboardText);
                }
                else
                {
                    DebugMessage?.Invoke($"📋 Non-translatable content filtered out");
                }
            }
            catch (Exception ex)
            {
                DebugMessage?.Invoke($"ERROR: Clipboard update handling failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Check if text is suitable for translation
        /// </summary>
        private bool IsTranslatableText(string text)
        {
            // Filter out very short text
            if (text.Length < 2)
                return false;

            // Filter out single characters or symbols
            if (text.Length == 1 && !char.IsLetter(text[0]))
                return false;

            // Filter out URLs
            if (text.StartsWith("http://") || text.StartsWith("https://") || text.StartsWith("www."))
                return false;

            // Filter out file paths
            if (text.Contains(":\\") || text.StartsWith("\\\\"))
                return false;

            // Filter out email addresses
            if (text.Contains("@") && text.Contains(".") && text.Split('@').Length == 2)
                return false;

            // Filter out pure numbers
            if (text.All(c => char.IsDigit(c) || char.IsWhiteSpace(c) || c == '.' || c == ','))
                return false;

            // Filter out very long single-line text (likely not natural language)
            if (!text.Contains(' ') && text.Length > 100)
                return false;

            return true;
        }

        /// <summary>
        /// Check if monitoring is active
        /// </summary>
        public bool IsMonitoring => _isMonitoring;

        public void Dispose()
        {
            if (!_isDisposed)
            {
                StopMonitoring();
                _isDisposed = true;
            }
            GC.SuppressFinalize(this);
        }
    }
}
