using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace TextReplaceTester
{
    public partial class MainWindow : Window
    {
        private string? _lastSelectedText;
        private IntPtr _lastTargetWindow;
        private string? _lastMethod;

        public MainWindow()
        {
            InitializeComponent();

            LogMessage("🚀 Text Replace Tester started");
            LogMessage("📝 Ready to test text selection and replacement");
        }

        #region Windows API Declarations

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetFocus();

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, uint Msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, uint Msg, int wParam, StringBuilder lParam);

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, uint Msg, int wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

        [DllImport("user32.dll")]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string? lpszClass, string? lpszWindow);

        // Edit control messages
        private const uint EM_GETSEL = 0x00B0;
        private const uint EM_GETSELTEXT = 0x00B1;
        private const uint EM_REPLACESEL = 0x00C2;

        // Scintilla messages (for Notepad++, VS Code, etc.)
        private const uint SCI_GETSELECTIONSTART = 2143;
        private const uint SCI_GETSELECTIONEND = 2145;
        private const uint SCI_GETSELTEXT = 2161;
        private const uint SCI_REPLACESEL = 2170;

        #endregion

        private void DetectButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LogMessage("🔍 DETECT: Starting text selection detection...");
                
                // Get foreground window (the app user is working with)
                IntPtr foregroundWindow = GetForegroundWindow();
                IntPtr ourWindow = new System.Windows.Interop.WindowInteropHelper(this).Handle;

                LogMessage($"🔍 DETECT: Foreground window handle = {foregroundWindow}");
                LogMessage($"🔍 DETECT: Our window handle = {ourWindow}");

                if (foregroundWindow == IntPtr.Zero)
                {
                    LogMessage("❌ DETECT: No foreground window found");
                    UpdateStatus("No active window", false);
                    return;
                }

                // Skip our own window
                if (foregroundWindow == ourWindow)
                {
                    LogMessage("⚠️ DETECT: Skipping our own window - please select text in another app");
                    LogMessage("💡 DETECT: Try: 1) Open Notepad 2) Select text 3) Alt+Tab to this app 4) Click Detect");
                    UpdateStatus("Please select text in another app", false);
                    return;
                }

                string windowTitle = GetWindowTitle(foregroundWindow);
                LogMessage($"🔍 DETECT: Target window - '{windowTitle}' (Handle={foregroundWindow})");

                // Try multiple detection approaches
                var result = TryDetectSelection(foregroundWindow, windowTitle);
                
                if (result.Success)
                {
                    _lastSelectedText = result.Text;
                    _lastTargetWindow = result.WindowHandle;
                    _lastMethod = result.Method;
                    
                    UpdateSelectionInfo(result.Text ?? "", windowTitle, result.Method ?? "");
                    UpdateStatus($"Selection detected: {result.Text.Length} chars", true);
                    ReplaceButton.IsEnabled = true;
                    
                    LogMessage($"✅ DETECT: Success! Text='{result.Text}' Method={result.Method}");
                }
                else
                {
                    UpdateStatus($"No selection found: {result.Error}", false);
                    ReplaceButton.IsEnabled = false;
                    LogMessage($"❌ DETECT: Failed - {result.Error}");
                }
            }
            catch (Exception ex)
            {
                LogMessage($"💥 DETECT: Exception - {ex.Message}");
                UpdateStatus($"Error: {ex.Message}", false);
            }
        }

        private void ReplaceButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(_lastSelectedText) || _lastTargetWindow == IntPtr.Zero)
                {
                    LogMessage("❌ REPLACE: No selection data available");
                    return;
                }

                LogMessage($"🔄 REPLACE: Starting replacement with '12345'...");
                LogMessage($"🔄 REPLACE: Target window={_lastTargetWindow}, Method={_lastMethod}");

                string replacementText = "12345";
                var result = TryReplaceText(_lastTargetWindow, replacementText, _lastMethod ?? "Unknown");

                if (result.Success)
                {
                    LogMessage($"✅ REPLACE: Success! '{_lastSelectedText}' → '{replacementText}' via {result.Method}");
                    UpdateStatus($"Replaced with '{replacementText}'", true);
                    
                    // Clear selection data after successful replacement
                    _lastSelectedText = null;
                    _lastTargetWindow = IntPtr.Zero;
                    _lastMethod = null;
                    ReplaceButton.IsEnabled = false;
                    UpdateSelectionInfo("[Replaced]", "[Previous Window]", "[Previous Method]");
                }
                else
                {
                    LogMessage($"❌ REPLACE: Failed - {result.Error}");
                    UpdateStatus($"Replace failed: {result.Error}", false);
                }
            }
            catch (Exception ex)
            {
                LogMessage($"💥 REPLACE: Exception - {ex.Message}");
                UpdateStatus($"Replace error: {ex.Message}", false);
            }
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            LogDisplay.Text = "📋 LOG:\n";
            LogMessage("🗑️ Log cleared");
        }

        private string GetWindowTitle(IntPtr hWnd)
        {
            try
            {
                int length = GetWindowTextLength(hWnd);
                if (length == 0) return "[No Title]";

                StringBuilder sb = new StringBuilder(length + 1);
                GetWindowText(hWnd, sb, sb.Capacity);
                return sb.ToString();
            }
            catch
            {
                return "[Error Getting Title]";
            }
        }

        private void UpdateSelectionInfo(string text, string window, string method)
        {
            SelectedTextDisplay.Text = $"Selected Text: {text}";
            WindowInfoDisplay.Text = $"Window: {window}";
            MethodDisplay.Text = $"Method: {method}";
        }

        private void UpdateStatus(string message, bool success)
        {
            StatusDisplay.Text = $"Status: {message}";
            StatusDisplay.Foreground = success ? System.Windows.Media.Brushes.Green : System.Windows.Media.Brushes.Red;
        }

        private void LogMessage(string message)
        {
            string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            string logEntry = $"[{timestamp}] {message}";

            // Display in UI
            LogDisplay.Text += logEntry + "\n";

            // Log to file using SimpleLogger (like new project)
            SimpleLogger.Log(message);

            // Auto-scroll to bottom
            if (LogDisplay.Parent is ScrollViewer scrollViewer)
            {
                scrollViewer.ScrollToEnd();
            }
        }

        private DetectionResult TryDetectSelection(IntPtr targetWindow, string windowTitle)
        {
            // Approach 1: Try focused window first
            IntPtr focusedWindow = GetFocus();
            if (focusedWindow != IntPtr.Zero && focusedWindow != targetWindow)
            {
                LogMessage($"🔍 DETECT: Trying focused window - Handle={focusedWindow}");
                var focusResult = TryGetSelectionFromWindow(focusedWindow, "FocusedWindow");
                if (focusResult.Success) return focusResult;
            }

            // Approach 2: Try target window directly
            LogMessage($"🔍 DETECT: Trying target window - Handle={targetWindow}");
            var targetResult = TryGetSelectionFromWindow(targetWindow, "TargetWindow");
            if (targetResult.Success) return targetResult;

            // Approach 3: Try child windows
            LogMessage($"🔍 DETECT: Trying child windows...");
            var childResult = TryGetSelectionFromChildWindows(targetWindow);
            if (childResult.Success) return childResult;

            return new DetectionResult { Success = false, Error = "No text selection found in any window" };
        }

        private DetectionResult TryGetSelectionFromWindow(IntPtr hWnd, string windowType)
        {
            try
            {
                LogMessage($"🔍 WINDOW: Testing {windowType} - Handle={hWnd}");

                // Method 1: Standard Edit Control (EM_GETSEL + EM_GETSELTEXT)
                var editResult = TryGetSelectionUsingEditMessages(hWnd);
                if (editResult.Success)
                {
                    editResult.Method = $"{windowType}-EditControl";
                    editResult.WindowHandle = hWnd;
                    return editResult;
                }

                // Method 2: Scintilla Control (for Notepad++, VS Code)
                var scintillaResult = TryGetSelectionUsingScintilla(hWnd);
                if (scintillaResult.Success)
                {
                    scintillaResult.Method = $"{windowType}-Scintilla";
                    scintillaResult.WindowHandle = hWnd;
                    return scintillaResult;
                }

                LogMessage($"❌ WINDOW: No selection in {windowType}");
                return new DetectionResult { Success = false, Error = $"No selection in {windowType}" };
            }
            catch (Exception ex)
            {
                LogMessage($"💥 WINDOW: Exception in {windowType} - {ex.Message}");
                return new DetectionResult { Success = false, Error = ex.Message };
            }
        }

        private DetectionResult TryGetSelectionUsingEditMessages(IntPtr hWnd)
        {
            try
            {
                LogMessage($"🔍 EDIT: Testing EM_GETSEL on Handle={hWnd}");

                // Get selection range
                IntPtr result = (IntPtr)SendMessage(hWnd, EM_GETSEL, 0, 0);
                int selStart = (int)(result.ToInt64() & 0xFFFF);
                int selEnd = (int)((result.ToInt64() >> 16) & 0xFFFF);

                LogMessage($"🔍 EDIT: Raw result={result.ToInt64()}, Start={selStart}, End={selEnd}");

                if (selStart == selEnd)
                {
                    LogMessage($"❌ EDIT: No selection (cursor at position {selStart})");
                    return new DetectionResult { Success = false, Error = "No text selected" };
                }

                int selLength = selEnd - selStart;
                if (selLength <= 0 || selLength > 10000)
                {
                    LogMessage($"❌ EDIT: Invalid selection length - {selLength}");
                    return new DetectionResult { Success = false, Error = "Invalid selection length" };
                }

                // Get selected text
                StringBuilder selectedText = new StringBuilder(selLength + 1);
                int textResult = SendMessage(hWnd, EM_GETSELTEXT, 0, selectedText);

                if (textResult > 0 && selectedText.Length > 0)
                {
                    string text = selectedText.ToString();
                    LogMessage($"✅ EDIT: Got selected text - '{text}' (Length={text.Length})");
                    return new DetectionResult { Success = true, Text = text, Method = "EditControl" };
                }

                LogMessage($"❌ EDIT: Failed to get selected text (textResult={textResult})");
                return new DetectionResult { Success = false, Error = "Failed to get selected text" };
            }
            catch (Exception ex)
            {
                LogMessage($"💥 EDIT: Exception - {ex.Message}");
                return new DetectionResult { Success = false, Error = ex.Message };
            }
        }

        private DetectionResult TryGetSelectionUsingScintilla(IntPtr hWnd)
        {
            try
            {
                LogMessage($"🔍 SCINTILLA: Testing SCI_GETSELECTION on Handle={hWnd}");

                // Get selection range using Scintilla messages
                int selStart = SendMessage(hWnd, SCI_GETSELECTIONSTART, 0, 0);
                int selEnd = SendMessage(hWnd, SCI_GETSELECTIONEND, 0, 0);

                LogMessage($"🔍 SCINTILLA: Start={selStart}, End={selEnd}");

                if (selStart == selEnd)
                {
                    LogMessage($"❌ SCINTILLA: No selection (cursor at position {selStart})");
                    return new DetectionResult { Success = false, Error = "No text selected" };
                }

                int selLength = selEnd - selStart;
                if (selLength <= 0 || selLength > 10000)
                {
                    LogMessage($"❌ SCINTILLA: Invalid selection length - {selLength}");
                    return new DetectionResult { Success = false, Error = "Invalid selection length" };
                }

                // Get selected text using SCI_GETSELTEXT
                StringBuilder selectedText = new StringBuilder(selLength + 1);
                int textResult = SendMessage(hWnd, SCI_GETSELTEXT, 0, selectedText);

                if (textResult > 0 && selectedText.Length > 0)
                {
                    string text = selectedText.ToString();
                    LogMessage($"✅ SCINTILLA: Got selected text - '{text}' (Length={text.Length})");
                    return new DetectionResult { Success = true, Text = text, Method = "Scintilla" };
                }

                LogMessage($"❌ SCINTILLA: Failed to get selected text (textResult={textResult})");
                return new DetectionResult { Success = false, Error = "Failed to get selected text" };
            }
            catch (Exception ex)
            {
                LogMessage($"💥 SCINTILLA: Exception - {ex.Message}");
                return new DetectionResult { Success = false, Error = ex.Message };
            }
        }

        private DetectionResult TryGetSelectionFromChildWindows(IntPtr parentWindow)
        {
            try
            {
                LogMessage($"🔍 CHILD: Searching child windows of parent Handle={parentWindow}");

                string[] editClassNames = { "Edit", "RichEdit", "RichEdit20A", "RichEdit20W", "Scintilla" };

                foreach (string className in editClassNames)
                {
                    IntPtr childWindow = FindWindowEx(parentWindow, IntPtr.Zero, className, null);
                    if (childWindow != IntPtr.Zero)
                    {
                        LogMessage($"✅ CHILD: Found {className} child window - Handle={childWindow}");
                        var result = TryGetSelectionFromWindow(childWindow, $"Child-{className}");
                        if (result.Success) return result;
                    }
                    else
                    {
                        LogMessage($"❌ CHILD: No {className} child window found");
                    }
                }

                LogMessage($"❌ CHILD: No suitable child windows found");
                return new DetectionResult { Success = false, Error = "No child windows with selection" };
            }
            catch (Exception ex)
            {
                LogMessage($"💥 CHILD: Exception - {ex.Message}");
                return new DetectionResult { Success = false, Error = ex.Message };
            }
        }

        private ReplaceResult TryReplaceText(IntPtr hWnd, string newText, string detectionMethod)
        {
            try
            {
                LogMessage($"🔄 REPLACE: Attempting replacement using method based on {detectionMethod}");

                // Choose replacement method based on detection method
                if (detectionMethod.Contains("EditControl"))
                {
                    return TryReplaceUsingEditMessage(hWnd, newText);
                }
                else if (detectionMethod.Contains("Scintilla"))
                {
                    return TryReplaceUsingScintilla(hWnd, newText);
                }
                else
                {
                    // Try both methods
                    var editResult = TryReplaceUsingEditMessage(hWnd, newText);
                    if (editResult.Success) return editResult;

                    var scintillaResult = TryReplaceUsingScintilla(hWnd, newText);
                    if (scintillaResult.Success) return scintillaResult;

                    return new ReplaceResult { Success = false, Error = "No suitable replacement method" };
                }
            }
            catch (Exception ex)
            {
                LogMessage($"💥 REPLACE: Exception - {ex.Message}");
                return new ReplaceResult { Success = false, Error = ex.Message };
            }
        }

        private ReplaceResult TryReplaceUsingEditMessage(IntPtr hWnd, string newText)
        {
            try
            {
                LogMessage($"🔄 EDIT REPLACE: Trying EM_REPLACESEL with '{newText}'");

                IntPtr textPtr = Marshal.StringToHGlobalAnsi(newText);
                try
                {
                    int result = SendMessage(hWnd, EM_REPLACESEL, 1, textPtr); // 1 = can undo
                    if (result != 0)
                    {
                        LogMessage($"✅ EDIT REPLACE: EM_REPLACESEL successful");
                        return new ReplaceResult { Success = true, Method = "EM_REPLACESEL" };
                    }
                    else
                    {
                        LogMessage($"❌ EDIT REPLACE: EM_REPLACESEL failed (result={result})");
                        return new ReplaceResult { Success = false, Error = "EM_REPLACESEL failed" };
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(textPtr);
                }
            }
            catch (Exception ex)
            {
                LogMessage($"💥 EDIT REPLACE: Exception - {ex.Message}");
                return new ReplaceResult { Success = false, Error = ex.Message };
            }
        }

        private ReplaceResult TryReplaceUsingScintilla(IntPtr hWnd, string newText)
        {
            try
            {
                LogMessage($"🔄 SCINTILLA REPLACE: Trying SCI_REPLACESEL with '{newText}'");

                IntPtr textPtr = Marshal.StringToHGlobalAnsi(newText);
                try
                {
                    int result = SendMessage(hWnd, SCI_REPLACESEL, 0, textPtr);
                    if (result >= 0) // Scintilla returns >= 0 on success
                    {
                        LogMessage($"✅ SCINTILLA REPLACE: SCI_REPLACESEL successful");
                        return new ReplaceResult { Success = true, Method = "SCI_REPLACESEL" };
                    }
                    else
                    {
                        LogMessage($"❌ SCINTILLA REPLACE: SCI_REPLACESEL failed (result={result})");
                        return new ReplaceResult { Success = false, Error = "SCI_REPLACESEL failed" };
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(textPtr);
                }
            }
            catch (Exception ex)
            {
                LogMessage($"💥 SCINTILLA REPLACE: Exception - {ex.Message}");
                return new ReplaceResult { Success = false, Error = ex.Message };
            }
        }
    }

    public class DetectionResult
    {
        public bool Success { get; set; }
        public string? Text { get; set; }
        public string? Error { get; set; }
        public string? Method { get; set; }
        public IntPtr WindowHandle { get; set; }
    }

    public class ReplaceResult
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public string? Method { get; set; }
    }
}
