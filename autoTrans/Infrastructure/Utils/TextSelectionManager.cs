using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Extensions.Logging;
using static AutoTrans.Infrastructure.Utils.WindowsApiHelper;

namespace AutoTrans.Infrastructure.Utils
{
    /// <summary>
    /// Advanced text selection manager using multiple approaches for maximum reliability
    /// Approach 1: Windows API (fastest, works with basic controls)
    /// Approach 2: UI Automation (modern apps, accessibility)
    /// Approach 3: SendKeys fallback (legacy compatibility)
    /// </summary>
    public class TextSelectionManager
    {
        private readonly ILogger<TextSelectionManager> _logger;

        public TextSelectionManager(ILogger<TextSelectionManager> logger)
        {
            _logger = logger;
            WindowsApiHelper.SetLogger(logger);
        }

        /// <summary>
        /// Get selected text using multiple approaches for maximum reliability
        /// </summary>
        public async Task<TextSelectionResult> GetSelectedTextAsync()
        {
            _logger.LogInformation("🔍 TEXT SELECTION: Starting multi-approach text selection");

            // Method 1: Windows API (fastest)
            var apiResult = await TryGetSelectedTextViaWindowsApi();
            if (apiResult.Success)
            {
                _logger.LogInformation("✅ TEXT SELECTION: Windows API successful - Length={Length}", apiResult.Text?.Length ?? 0);
                return apiResult;
            }

            // Method 2: UI Automation (modern apps)
            var automationResult = await TryGetSelectedTextViaUIAutomation();
            if (automationResult.Success)
            {
                _logger.LogInformation("✅ TEXT SELECTION: UI Automation successful - Length={Length}", automationResult.Text?.Length ?? 0);
                return automationResult;
            }

            // Method 3: SendKeys fallback (legacy compatibility)
            var sendKeysResult = await TryGetSelectedTextViaSendKeys();
            if (sendKeysResult.Success)
            {
                _logger.LogInformation("✅ TEXT SELECTION: SendKeys fallback successful - Length={Length}", sendKeysResult.Text?.Length ?? 0);
                return sendKeysResult;
            }

            _logger.LogError("❌ TEXT SELECTION: All methods failed");
            return new TextSelectionResult
            {
                Success = false,
                ErrorMessage = "All text selection methods failed",
                Method = "None"
            };
        }

        /// <summary>
        /// Method 1: Windows API approach - fastest and most reliable for basic controls
        /// </summary>
        private async Task<TextSelectionResult> TryGetSelectedTextViaWindowsApi()
        {
            try
            {
                _logger.LogDebug("🔍 API METHOD: Starting Windows API text selection");

                // Get foreground window
                IntPtr foregroundWindow = GetForegroundWindow();
                if (!IsValidWindow(foregroundWindow))
                {
                    return new TextSelectionResult { Success = false, ErrorMessage = "No foreground window", Method = "WindowsAPI" };
                }

                LogWindowInfo(foregroundWindow, "Foreground");

                // Try to get focused control
                IntPtr focusedControl = await GetFocusedControlAsync(foregroundWindow);
                if (!IsValidWindow(focusedControl))
                {
                    focusedControl = foregroundWindow; // Fallback to main window
                }

                LogWindowInfo(focusedControl, "Focused Control");

                // Try different edit control message approaches
                string selectedText = null;

                // Approach 1: EM_GETSELTEXT (standard edit controls)
                selectedText = TryGetSelectionViaEditMessage(focusedControl);
                if (!string.IsNullOrEmpty(selectedText))
                {
                    _logger.LogDebug("✅ API METHOD: EM_GETSELTEXT successful");
                    return new TextSelectionResult { Success = true, Text = selectedText, Method = "WindowsAPI-EditMessage" };
                }

                // Approach 2: Get selection range then extract text
                selectedText = TryGetSelectionViaRange(focusedControl);
                if (!string.IsNullOrEmpty(selectedText))
                {
                    _logger.LogDebug("✅ API METHOD: Selection range successful");
                    return new TextSelectionResult { Success = true, Text = selectedText, Method = "WindowsAPI-Range" };
                }

                _logger.LogDebug("❌ API METHOD: No selected text found via Windows API");
                return new TextSelectionResult { Success = false, ErrorMessage = "No selection found", Method = "WindowsAPI" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ API METHOD: Windows API text selection failed");
                return new TextSelectionResult { Success = false, ErrorMessage = ex.Message, Method = "WindowsAPI" };
            }
        }

        /// <summary>
        /// Method 2: UI Automation approach - works with modern applications
        /// </summary>
        private async Task<TextSelectionResult> TryGetSelectedTextViaUIAutomation()
        {
            try
            {
                _logger.LogDebug("🔍 AUTOMATION METHOD: Starting UI Automation text selection");

                await Task.Delay(50); // Small delay for UI thread

                // Get focused element
                AutomationElement focusedElement = AutomationElement.FocusedElement;
                if (focusedElement == null)
                {
                    _logger.LogDebug("❌ AUTOMATION METHOD: No focused element");
                    return new TextSelectionResult { Success = false, ErrorMessage = "No focused element", Method = "UIAutomation" };
                }

                _logger.LogDebug("🔍 AUTOMATION METHOD: Focused element - Name='{Name}', ControlType='{ControlType}'", 
                    focusedElement.Current.Name, focusedElement.Current.ControlType.LocalizedControlType);

                // Try TextPattern (most common)
                if (focusedElement.TryGetCurrentPattern(TextPattern.Pattern, out object textPatternObj))
                {
                    var textPattern = (TextPattern)textPatternObj;
                    var selections = textPattern.GetSelection();
                    
                    if (selections != null && selections.Length > 0)
                    {
                        string selectedText = selections[0].GetText(-1);
                        if (!string.IsNullOrEmpty(selectedText))
                        {
                            _logger.LogDebug("✅ AUTOMATION METHOD: TextPattern successful");
                            return new TextSelectionResult { Success = true, Text = selectedText, Method = "UIAutomation-TextPattern" };
                        }
                    }
                }

                // Try ValuePattern (for input controls)
                if (focusedElement.TryGetCurrentPattern(ValuePattern.Pattern, out object valuePatternObj))
                {
                    var valuePattern = (ValuePattern)valuePatternObj;
                    string value = valuePattern.Current.Value;
                    
                    if (!string.IsNullOrEmpty(value))
                    {
                        _logger.LogDebug("✅ AUTOMATION METHOD: ValuePattern successful (full text)");
                        return new TextSelectionResult { Success = true, Text = value, Method = "UIAutomation-ValuePattern" };
                    }
                }

                _logger.LogDebug("❌ AUTOMATION METHOD: No text patterns available");
                return new TextSelectionResult { Success = false, ErrorMessage = "No supported text patterns", Method = "UIAutomation" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ AUTOMATION METHOD: UI Automation text selection failed");
                return new TextSelectionResult { Success = false, ErrorMessage = ex.Message, Method = "UIAutomation" };
            }
        }

        /// <summary>
        /// Method 3: SendKeys fallback - for legacy compatibility
        /// </summary>
        private async Task<TextSelectionResult> TryGetSelectedTextViaSendKeys()
        {
            try
            {
                _logger.LogDebug("🔍 SENDKEYS METHOD: Starting SendKeys fallback text selection");

                // Backup current clipboard
                string originalClipboard = "";
                try
                {
                    if (System.Windows.Clipboard.ContainsText())
                    {
                        originalClipboard = System.Windows.Clipboard.GetText();
                    }
                }
                catch (Exception clipEx)
                {
                    _logger.LogWarning(clipEx, "Could not backup clipboard for SendKeys method");
                }

                // Progressive retry with validation
                for (int attempt = 1; attempt <= 5; attempt++)
                {
                    try
                    {
                        _logger.LogDebug("🔍 SENDKEYS METHOD: Attempt {Attempt}/5", attempt);

                        // Send Ctrl+C with progressive delay
                        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                        {
                            SendKeys.SendWait("^c");
                        });

                        // Progressive delay: 100ms, 200ms, 300ms, 500ms, 1000ms
                        int delay = attempt <= 3 ? attempt * 100 : (attempt == 4 ? 500 : 1000);
                        await Task.Delay(delay);

                        // Check if clipboard changed
                        string newClipboard = "";
                        try
                        {
                            if (System.Windows.Clipboard.ContainsText())
                            {
                                newClipboard = System.Windows.Clipboard.GetText();
                            }
                        }
                        catch (Exception clipEx)
                        {
                            _logger.LogWarning(clipEx, "Could not read clipboard on attempt {Attempt}", attempt);
                            continue;
                        }

                        // Success if clipboard changed
                        if (newClipboard != originalClipboard && !string.IsNullOrEmpty(newClipboard))
                        {
                            _logger.LogDebug("✅ SENDKEYS METHOD: Success on attempt {Attempt}", attempt);
                            return new TextSelectionResult 
                            { 
                                Success = true, 
                                Text = newClipboard, 
                                Method = $"SendKeys-Attempt{attempt}",
                                OriginalClipboard = originalClipboard
                            };
                        }
                    }
                    catch (Exception attemptEx)
                    {
                        _logger.LogWarning(attemptEx, "SendKeys attempt {Attempt} failed", attempt);
                    }
                }

                _logger.LogDebug("❌ SENDKEYS METHOD: All attempts failed");
                return new TextSelectionResult { Success = false, ErrorMessage = "SendKeys failed after 5 attempts", Method = "SendKeys" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ SENDKEYS METHOD: SendKeys text selection failed");
                return new TextSelectionResult { Success = false, ErrorMessage = ex.Message, Method = "SendKeys" };
            }
        }

        #region Helper Methods

        private async Task<IntPtr> GetFocusedControlAsync(IntPtr parentWindow)
        {
            try
            {
                // Try to attach to the window's thread to get accurate focus
                uint currentThreadId = GetCurrentThreadId();
                uint windowThreadId = GetWindowThreadProcessId(parentWindow, out uint processId);

                if (windowThreadId != currentThreadId)
                {
                    AttachThreadInput(currentThreadId, windowThreadId, true);
                    await Task.Delay(10);
                }

                IntPtr focusedWindow = GetFocus();

                if (windowThreadId != currentThreadId)
                {
                    AttachThreadInput(currentThreadId, windowThreadId, false);
                }

                return focusedWindow;
            }
            catch
            {
                return IntPtr.Zero;
            }
        }

        private string TryGetSelectionViaEditMessage(IntPtr hWnd)
        {
            try
            {
                // Get selection range
                int result = SendMessage(hWnd, EM_GETSEL, 0, 0);
                int startPos = result & 0xFFFF;
                int endPos = (result >> 16) & 0xFFFF;

                if (startPos == endPos) return null; // No selection

                // Try EM_GETSELTEXT
                StringBuilder sb = new StringBuilder(endPos - startPos + 1);
                int length = SendMessage(hWnd, EM_GETSELTEXT, 0, sb);
                
                return length > 0 ? sb.ToString() : null;
            }
            catch
            {
                return null;
            }
        }

        private string TryGetSelectionViaRange(IntPtr hWnd)
        {
            try
            {
                // Get selection range
                int result = SendMessage(hWnd, EM_GETSEL, 0, 0);
                int startPos = result & 0xFFFF;
                int endPos = (result >> 16) & 0xFFFF;

                if (startPos == endPos) return null; // No selection

                // Get full text and extract selection
                int textLength = SendMessage(hWnd, WM_GETTEXTLENGTH, 0, 0);
                if (textLength <= 0) return null;

                StringBuilder fullText = new StringBuilder(textLength + 1);
                SendMessage(hWnd, WM_GETTEXT, fullText.Capacity, fullText);

                string text = fullText.ToString();
                if (endPos <= text.Length)
                {
                    return text.Substring(startPos, endPos - startPos);
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        #endregion

        /// <summary>
        /// Replace selected text using multiple approaches for maximum reliability
        /// </summary>
        public async Task<TextReplacementResult> ReplaceSelectedTextAsync(string newText, TextSelectionResult selectionResult)
        {
            _logger.LogInformation("🔍 TEXT REPLACEMENT: Starting multi-approach text replacement");

            // Method 1: Windows API (fastest)
            var apiResult = await TryReplaceTextViaWindowsApi(newText);
            if (apiResult.Success)
            {
                _logger.LogInformation("✅ TEXT REPLACEMENT: Windows API successful");
                return apiResult;
            }

            // Method 2: UI Automation (modern apps)
            var automationResult = await TryReplaceTextViaUIAutomation(newText);
            if (automationResult.Success)
            {
                _logger.LogInformation("✅ TEXT REPLACEMENT: UI Automation successful");
                return automationResult;
            }

            // Method 3: SendKeys fallback (legacy compatibility)
            var sendKeysResult = await TryReplaceTextViaSendKeys(newText, selectionResult);
            if (sendKeysResult.Success)
            {
                _logger.LogInformation("✅ TEXT REPLACEMENT: SendKeys fallback successful");
                return sendKeysResult;
            }

            _logger.LogError("❌ TEXT REPLACEMENT: All methods failed");
            return new TextReplacementResult
            {
                Success = false,
                ErrorMessage = "All text replacement methods failed",
                Method = "None"
            };
        }

        /// <summary>
        /// Method 1: Windows API text replacement
        /// </summary>
        private async Task<TextReplacementResult> TryReplaceTextViaWindowsApi(string newText)
        {
            try
            {
                _logger.LogDebug("🔍 API REPLACE: Starting Windows API text replacement");

                IntPtr foregroundWindow = GetForegroundWindow();
                if (!IsValidWindow(foregroundWindow))
                {
                    return new TextReplacementResult { Success = false, ErrorMessage = "No foreground window", Method = "WindowsAPI" };
                }

                IntPtr focusedControl = await GetFocusedControlAsync(foregroundWindow);
                if (!IsValidWindow(focusedControl))
                {
                    focusedControl = foregroundWindow;
                }

                // Try EM_REPLACESEL (replace selected text)
                IntPtr textPtr = Marshal.StringToHGlobalAnsi(newText);
                try
                {
                    int result = SendMessage(focusedControl, EM_REPLACESEL, 1, textPtr); // 1 = can undo
                    if (result != 0)
                    {
                        _logger.LogDebug("✅ API REPLACE: EM_REPLACESEL successful");
                        return new TextReplacementResult { Success = true, Method = "WindowsAPI-ReplaceSelection" };
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(textPtr);
                }

                _logger.LogDebug("❌ API REPLACE: Windows API replacement failed");
                return new TextReplacementResult { Success = false, ErrorMessage = "EM_REPLACESEL failed", Method = "WindowsAPI" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ API REPLACE: Windows API text replacement failed");
                return new TextReplacementResult { Success = false, ErrorMessage = ex.Message, Method = "WindowsAPI" };
            }
        }

        /// <summary>
        /// Method 2: UI Automation text replacement
        /// </summary>
        private async Task<TextReplacementResult> TryReplaceTextViaUIAutomation(string newText)
        {
            try
            {
                _logger.LogDebug("🔍 AUTOMATION REPLACE: Starting UI Automation text replacement");

                await Task.Delay(50);

                AutomationElement focusedElement = AutomationElement.FocusedElement;
                if (focusedElement == null)
                {
                    return new TextReplacementResult { Success = false, ErrorMessage = "No focused element", Method = "UIAutomation" };
                }

                // Try TextPattern
                if (focusedElement.TryGetCurrentPattern(TextPattern.Pattern, out object textPatternObj))
                {
                    var textPattern = (TextPattern)textPatternObj;
                    var selections = textPattern.GetSelection();

                    if (selections != null && selections.Length > 0)
                    {
                        // Replace selected text
                        selections[0].Select();
                        await Task.Delay(50);

                        // Use SendKeys to replace (UI Automation doesn't have direct replace)
                        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                        {
                            SendKeys.SendWait(newText);
                        });

                        _logger.LogDebug("✅ AUTOMATION REPLACE: TextPattern replacement successful");
                        return new TextReplacementResult { Success = true, Method = "UIAutomation-TextPattern" };
                    }
                }

                // Try ValuePattern (set entire value)
                if (focusedElement.TryGetCurrentPattern(ValuePattern.Pattern, out object valuePatternObj))
                {
                    var valuePattern = (ValuePattern)valuePatternObj;
                    if (!valuePattern.Current.IsReadOnly)
                    {
                        valuePattern.SetValue(newText);
                        _logger.LogDebug("✅ AUTOMATION REPLACE: ValuePattern replacement successful");
                        return new TextReplacementResult { Success = true, Method = "UIAutomation-ValuePattern" };
                    }
                }

                return new TextReplacementResult { Success = false, ErrorMessage = "No supported replacement patterns", Method = "UIAutomation" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ AUTOMATION REPLACE: UI Automation text replacement failed");
                return new TextReplacementResult { Success = false, ErrorMessage = ex.Message, Method = "UIAutomation" };
            }
        }

        /// <summary>
        /// Method 3: SendKeys fallback text replacement
        /// </summary>
        private async Task<TextReplacementResult> TryReplaceTextViaSendKeys(string newText, TextSelectionResult selectionResult)
        {
            try
            {
                _logger.LogDebug("🔍 SENDKEYS REPLACE: Starting SendKeys text replacement");

                // Set new text to clipboard
                System.Windows.Clipboard.SetText(newText);
                await Task.Delay(100);

                // Paste with retry
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    try
                    {
                        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                        {
                            SendKeys.SendWait("^v");
                        });

                        await Task.Delay(100 * attempt);

                        _logger.LogDebug("✅ SENDKEYS REPLACE: Paste successful on attempt {Attempt}", attempt);

                        // Restore original clipboard if available
                        if (!string.IsNullOrEmpty(selectionResult.OriginalClipboard))
                        {
                            await Task.Delay(200);
                            System.Windows.Clipboard.SetText(selectionResult.OriginalClipboard);
                        }

                        return new TextReplacementResult { Success = true, Method = $"SendKeys-Paste-Attempt{attempt}" };
                    }
                    catch (Exception attemptEx)
                    {
                        _logger.LogWarning(attemptEx, "SendKeys paste attempt {Attempt} failed", attempt);
                    }
                }

                return new TextReplacementResult { Success = false, ErrorMessage = "SendKeys paste failed after 3 attempts", Method = "SendKeys" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ SENDKEYS REPLACE: SendKeys text replacement failed");
                return new TextReplacementResult { Success = false, ErrorMessage = ex.Message, Method = "SendKeys" };
            }
        }
    }

    /// <summary>
    /// Result of text selection operation
    /// </summary>
    public class TextSelectionResult
    {
        public bool Success { get; set; }
        public string? Text { get; set; }
        public string? ErrorMessage { get; set; }
        public string Method { get; set; } = "";
        public string? OriginalClipboard { get; set; } // For SendKeys method
    }

    /// <summary>
    /// Result of text replacement operation
    /// </summary>
    public class TextReplacementResult
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public string Method { get; set; } = "";
    }
}
