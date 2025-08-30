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
        /// Enhanced with multiple detection strategies for different control types
        /// </summary>
        private async Task<TextSelectionResult> TryGetSelectedTextViaWindowsApi()
        {
            try
            {
                _logger.LogDebug("🔍 API METHOD: Starting enhanced Windows API text selection");

                // Get foreground window
                IntPtr foregroundWindow = GetForegroundWindow();
                if (!IsValidWindow(foregroundWindow))
                {
                    return new TextSelectionResult { Success = false, ErrorMessage = "No foreground window", Method = "WindowsAPI" };
                }

                LogWindowInfo(foregroundWindow, "Foreground");

                // Strategy 1: Try focused control first
                IntPtr focusedControl = await GetFocusedControlAsync(foregroundWindow);
                if (IsValidWindow(focusedControl))
                {
                    LogWindowInfo(focusedControl, "Focused Control");
                    var result = await TryGetTextFromControl(focusedControl, "FocusedControl");
                    if (result.Success) return result;
                }

                // Strategy 2: Try child controls (for complex applications like Notepad++)
                var childResult = await TryGetTextFromChildControls(foregroundWindow);
                if (childResult.Success) return childResult;

                // Strategy 3: Try Scintilla-specific approach (for Notepad++, VS Code, etc.)
                var scintillaResult = await TryGetTextFromScintilla(foregroundWindow);
                if (scintillaResult.Success) return scintillaResult;

                // Strategy 4: Fallback to main window
                var mainResult = await TryGetTextFromControl(foregroundWindow, "MainWindow");
                if (mainResult.Success) return mainResult;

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
        /// Try to get selected text from a specific control with multiple approaches
        /// </summary>
        private async Task<TextSelectionResult> TryGetTextFromControl(IntPtr hWnd, string controlType)
        {
            try
            {
                _logger.LogDebug("🔍 CONTROL TEXT: Trying {ControlType}", controlType);

                // Approach 1: Direct selection messages (most reliable)
                var directResult = TryGetSelectionViaDirect(hWnd);
                if (!string.IsNullOrEmpty(directResult))
                {
                    _logger.LogDebug("✅ CONTROL TEXT: Direct selection successful for {ControlType}", controlType);
                    return new TextSelectionResult { Success = true, Text = directResult, Method = $"WindowsAPI-Direct-{controlType}" };
                }

                // Approach 2: Range-based selection (handles offset issues)
                var rangeResult = TryGetSelectionViaRangeFixed(hWnd);
                if (!string.IsNullOrEmpty(rangeResult))
                {
                    _logger.LogDebug("✅ CONTROL TEXT: Range selection successful for {ControlType}", controlType);
                    return new TextSelectionResult { Success = true, Text = rangeResult, Method = $"WindowsAPI-Range-{controlType}" };
                }

                // Approach 3: Legacy edit control messages
                var editResult = TryGetSelectionViaEditMessage(hWnd);
                if (!string.IsNullOrEmpty(editResult))
                {
                    _logger.LogDebug("✅ CONTROL TEXT: Edit message successful for {ControlType}", controlType);
                    return new TextSelectionResult { Success = true, Text = editResult, Method = $"WindowsAPI-Edit-{controlType}" };
                }

                return new TextSelectionResult { Success = false, ErrorMessage = $"No text from {controlType}", Method = "WindowsAPI" };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error getting text from {ControlType}", controlType);
                return new TextSelectionResult { Success = false, ErrorMessage = ex.Message, Method = "WindowsAPI" };
            }
        }

        /// <summary>
        /// Method 2: UI Automation approach - works with modern applications and special dialogs
        /// Enhanced for rename dialogs and complex controls
        /// </summary>
        private async Task<TextSelectionResult> TryGetSelectedTextViaUIAutomation()
        {
            try
            {
                _logger.LogDebug("🔍 AUTOMATION METHOD: Starting enhanced UI Automation text selection");

                await Task.Delay(50); // Small delay for UI thread

                // Strategy 1: Try focused element first
                var focusedResult = await TryGetTextFromFocusedElement();
                if (focusedResult.Success) return focusedResult;

                // Strategy 2: Try to find rename dialog or edit controls
                var renameResult = await TryGetTextFromRenameDialog();
                if (renameResult.Success) return renameResult;

                // Strategy 3: Try to find any text control with selection
                var anyTextResult = await TryGetTextFromAnyTextControl();
                if (anyTextResult.Success) return anyTextResult;

                _logger.LogDebug("❌ AUTOMATION METHOD: No text found via UI Automation");
                return new TextSelectionResult { Success = false, ErrorMessage = "No UI Automation text found", Method = "UIAutomation" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ AUTOMATION METHOD: UI Automation text selection failed");
                return new TextSelectionResult { Success = false, ErrorMessage = ex.Message, Method = "UIAutomation" };
            }
        }

        /// <summary>
        /// Try to get text from focused element
        /// </summary>
        private async Task<TextSelectionResult> TryGetTextFromFocusedElement()
        {
            try
            {
                AutomationElement focusedElement = AutomationElement.FocusedElement;
                if (focusedElement == null)
                {
                    return new TextSelectionResult { Success = false, ErrorMessage = "No focused element", Method = "UIAutomation-Focused" };
                }

                _logger.LogDebug("🔍 FOCUSED ELEMENT: Name='{Name}', ControlType='{ControlType}', ClassName='{ClassName}'",
                    focusedElement.Current.Name,
                    focusedElement.Current.ControlType.LocalizedControlType,
                    focusedElement.Current.ClassName);

                // Try TextPattern with selection
                if (focusedElement.TryGetCurrentPattern(TextPattern.Pattern, out object textPatternObj))
                {
                    var textPattern = (TextPattern)textPatternObj;
                    var selections = textPattern.GetSelection();

                    if (selections != null && selections.Length > 0)
                    {
                        string selectedText = selections[0].GetText(-1);
                        if (!string.IsNullOrEmpty(selectedText))
                        {
                            _logger.LogDebug("✅ FOCUSED ELEMENT: TextPattern selection successful");
                            return new TextSelectionResult { Success = true, Text = selectedText, Method = "UIAutomation-TextPattern-Focused" };
                        }
                    }

                    // If no selection, try to get all text (for rename scenarios)
                    try
                    {
                        var documentRange = textPattern.DocumentRange;
                        string allText = documentRange.GetText(-1);
                        if (!string.IsNullOrEmpty(allText) && allText.Length < 1000) // Reasonable limit for filenames
                        {
                            _logger.LogDebug("✅ FOCUSED ELEMENT: TextPattern full text successful (rename scenario)");
                            return new TextSelectionResult { Success = true, Text = allText, Method = "UIAutomation-TextPattern-FullText" };
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug("TextPattern full text failed: {Message}", ex.Message);
                    }
                }

                // Try ValuePattern (for input controls like rename dialog)
                if (focusedElement.TryGetCurrentPattern(ValuePattern.Pattern, out object valuePatternObj))
                {
                    var valuePattern = (ValuePattern)valuePatternObj;
                    string value = valuePattern.Current.Value;

                    if (!string.IsNullOrEmpty(value))
                    {
                        _logger.LogDebug("✅ FOCUSED ELEMENT: ValuePattern successful (rename dialog)");
                        return new TextSelectionResult { Success = true, Text = value, Method = "UIAutomation-ValuePattern-Focused" };
                    }
                }

                return new TextSelectionResult { Success = false, ErrorMessage = "No patterns available on focused element", Method = "UIAutomation-Focused" };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error getting text from focused element");
                return new TextSelectionResult { Success = false, ErrorMessage = ex.Message, Method = "UIAutomation-Focused" };
            }
        }

        /// <summary>
        /// Try to find and get text from rename dialog
        /// </summary>
        private async Task<TextSelectionResult> TryGetTextFromRenameDialog()
        {
            try
            {
                _logger.LogDebug("🔍 RENAME DIALOG: Searching for rename dialog");

                // Find rename dialog by looking for edit controls in dialogs
                var desktop = AutomationElement.RootElement;
                var condition = new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit),
                    new PropertyCondition(AutomationElement.IsEnabledProperty, true)
                );

                var editControls = desktop.FindAll(TreeScope.Descendants, condition);

                foreach (AutomationElement editControl in editControls)
                {
                    try
                    {
                        // Check if this might be a rename dialog
                        var parent = TreeWalker.ControlViewWalker.GetParent(editControl);
                        if (parent != null)
                        {
                            string parentName = parent.Current.Name;
                            string parentClassName = parent.Current.ClassName;

                            _logger.LogDebug("🔍 RENAME DIALOG: Found edit in parent '{Name}' class '{ClassName}'",
                                parentName, parentClassName);

                            // Check for rename-related indicators
                            if (parentName.ToLower().Contains("rename") ||
                                parentClassName.Contains("Dialog") ||
                                parentClassName.Contains("Edit"))
                            {
                                // Try to get text from this edit control
                                if (editControl.TryGetCurrentPattern(ValuePattern.Pattern, out object valuePatternObj))
                                {
                                    var valuePattern = (ValuePattern)valuePatternObj;
                                    string value = valuePattern.Current.Value;

                                    if (!string.IsNullOrEmpty(value))
                                    {
                                        _logger.LogDebug("✅ RENAME DIALOG: Found text in rename dialog");
                                        return new TextSelectionResult { Success = true, Text = value, Method = "UIAutomation-RenameDialog" };
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug("Error checking edit control: {Message}", ex.Message);
                    }
                }

                return new TextSelectionResult { Success = false, ErrorMessage = "No rename dialog found", Method = "UIAutomation-RenameDialog" };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error searching for rename dialog");
                return new TextSelectionResult { Success = false, ErrorMessage = ex.Message, Method = "UIAutomation-RenameDialog" };
            }
        }

        /// <summary>
        /// Try to find any text control with selection
        /// </summary>
        private async Task<TextSelectionResult> TryGetTextFromAnyTextControl()
        {
            try
            {
                _logger.LogDebug("🔍 ANY TEXT: Searching for any text control with selection");

                // This is a fallback - search for any text control that might have selection
                var desktop = AutomationElement.RootElement;
                var condition = new OrCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit),
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document),
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text)
                );

                var textControls = desktop.FindAll(TreeScope.Descendants, condition);

                foreach (AutomationElement textControl in textControls)
                {
                    try
                    {
                        if (textControl.TryGetCurrentPattern(TextPattern.Pattern, out object textPatternObj))
                        {
                            var textPattern = (TextPattern)textPatternObj;
                            var selections = textPattern.GetSelection();

                            if (selections != null && selections.Length > 0)
                            {
                                string selectedText = selections[0].GetText(-1);
                                if (!string.IsNullOrEmpty(selectedText))
                                {
                                    _logger.LogDebug("✅ ANY TEXT: Found selection in text control");
                                    return new TextSelectionResult { Success = true, Text = selectedText, Method = "UIAutomation-AnyText" };
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug("Error checking text control: {Message}", ex.Message);
                    }
                }

                return new TextSelectionResult { Success = false, ErrorMessage = "No text controls with selection", Method = "UIAutomation-AnyText" };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error searching for any text control");
                return new TextSelectionResult { Success = false, ErrorMessage = ex.Message, Method = "UIAutomation-AnyText" };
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

        /// <summary>
        /// Try to get text from child controls (for complex applications)
        /// </summary>
        private async Task<TextSelectionResult> TryGetTextFromChildControls(IntPtr parentWindow)
        {
            try
            {
                _logger.LogDebug("🔍 CHILD CONTROLS: Searching child controls");

                // Get cursor position to find control under cursor
                if (GetCursorPos(out POINT cursorPos))
                {
                    IntPtr childWindow = ChildWindowFromPoint(parentWindow, cursorPos);
                    if (IsValidWindow(childWindow) && childWindow != parentWindow)
                    {
                        LogWindowInfo(childWindow, "Child Under Cursor");
                        var result = await TryGetTextFromControl(childWindow, "ChildControl");
                        if (result.Success) return result;
                    }
                }

                // Enumerate child windows to find edit controls
                // This is a simplified approach - in production, you'd use EnumChildWindows
                IntPtr firstChild = GetWindow(parentWindow, GW_CHILD);
                if (IsValidWindow(firstChild))
                {
                    var result = await TryGetTextFromControl(firstChild, "FirstChild");
                    if (result.Success) return result;
                }

                return new TextSelectionResult { Success = false, ErrorMessage = "No child controls found", Method = "WindowsAPI-Child" };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error searching child controls");
                return new TextSelectionResult { Success = false, ErrorMessage = ex.Message, Method = "WindowsAPI-Child" };
            }
        }

        /// <summary>
        /// Try Scintilla-specific approach (for Notepad++, VS Code, etc.)
        /// </summary>
        private async Task<TextSelectionResult> TryGetTextFromScintilla(IntPtr parentWindow)
        {
            try
            {
                _logger.LogDebug("🔍 SCINTILLA: Trying Scintilla-specific approach");

                // Scintilla uses specific messages: SCI_GETSELTEXT = 2161
                const uint SCI_GETSELTEXT = 2161;
                const uint SCI_GETSELECTIONSTART = 2143;
                const uint SCI_GETSELECTIONEND = 2145;

                // Try to find Scintilla control
                IntPtr scintillaControl = await FindScintillaControl(parentWindow);
                if (!IsValidWindow(scintillaControl))
                {
                    return new TextSelectionResult { Success = false, ErrorMessage = "No Scintilla control found", Method = "WindowsAPI-Scintilla" };
                }

                LogWindowInfo(scintillaControl, "Scintilla Control");

                // Get selection range
                int selStart = SendMessage(scintillaControl, SCI_GETSELECTIONSTART, 0, 0);
                int selEnd = SendMessage(scintillaControl, SCI_GETSELECTIONEND, 0, 0);

                _logger.LogDebug("🔍 SCINTILLA: Selection range {Start}-{End}", selStart, selEnd);

                if (selStart == selEnd)
                {
                    return new TextSelectionResult { Success = false, ErrorMessage = "No Scintilla selection", Method = "WindowsAPI-Scintilla" };
                }

                // Get selected text
                int selLength = selEnd - selStart;
                if (selLength > 0 && selLength < 10000) // Reasonable limit
                {
                    IntPtr buffer = Marshal.AllocHGlobal(selLength + 1);
                    try
                    {
                        int result = SendMessage(scintillaControl, SCI_GETSELTEXT, 0, buffer);
                        if (result > 0)
                        {
                            string selectedText = Marshal.PtrToStringAnsi(buffer);
                            if (!string.IsNullOrEmpty(selectedText))
                            {
                                _logger.LogDebug("✅ SCINTILLA: Got selected text length={Length}", selectedText.Length);
                                return new TextSelectionResult { Success = true, Text = selectedText, Method = "WindowsAPI-Scintilla" };
                            }
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(buffer);
                    }
                }

                return new TextSelectionResult { Success = false, ErrorMessage = "Scintilla selection failed", Method = "WindowsAPI-Scintilla" };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error with Scintilla approach");
                return new TextSelectionResult { Success = false, ErrorMessage = ex.Message, Method = "WindowsAPI-Scintilla" };
            }
        }

        /// <summary>
        /// Find Scintilla control in window hierarchy
        /// </summary>
        private async Task<IntPtr> FindScintillaControl(IntPtr parentWindow)
        {
            try
            {
                // Check if parent is Scintilla
                string className = GetWindowClassName(parentWindow);
                if (className.Contains("Scintilla"))
                {
                    return parentWindow;
                }

                // Check first child
                IntPtr child = GetWindow(parentWindow, GW_CHILD);
                if (IsValidWindow(child))
                {
                    string childClassName = GetWindowClassName(child);
                    if (childClassName.Contains("Scintilla"))
                    {
                        return child;
                    }
                }

                return IntPtr.Zero;
            }
            catch
            {
                return IntPtr.Zero;
            }
        }

        /// <summary>
        /// Get window class name
        /// </summary>
        private string GetWindowClassName(IntPtr hWnd)
        {
            try
            {
                StringBuilder className = new StringBuilder(256);
                GetClassName(hWnd, className, className.Capacity);
                return className.ToString();
            }
            catch
            {
                return "";
            }
        }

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

        /// <summary>
        /// Direct selection approach - most reliable for standard controls
        /// </summary>
        private string TryGetSelectionViaDirect(IntPtr hWnd)
        {
            try
            {
                _logger.LogDebug("🔍 DIRECT: Trying direct selection approach");

                // Try EM_GETSELTEXT first (most direct)
                StringBuilder sb = new StringBuilder(1024);
                int length = SendMessage(hWnd, EM_GETSELTEXT, 0, sb);

                if (length > 0)
                {
                    string result = sb.ToString();
                    _logger.LogDebug("✅ DIRECT: EM_GETSELTEXT returned {Length} chars", result.Length);
                    return result;
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogDebug("❌ DIRECT: Exception {Message}", ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Fixed range approach - handles offset issues better
        /// </summary>
        private string TryGetSelectionViaRangeFixed(IntPtr hWnd)
        {
            try
            {
                _logger.LogDebug("🔍 RANGE FIXED: Trying fixed range approach");

                // Get selection range with proper validation
                int result = SendMessage(hWnd, EM_GETSEL, 0, 0);
                int startPos = result & 0xFFFF;
                int endPos = (result >> 16) & 0xFFFF;

                _logger.LogDebug("🔍 RANGE FIXED: Selection range {Start}-{End}", startPos, endPos);

                if (startPos == endPos)
                {
                    _logger.LogDebug("❌ RANGE FIXED: No selection (start == end)");
                    return null; // No selection
                }

                // Validate range
                if (startPos < 0 || endPos < startPos || (endPos - startPos) > 10000)
                {
                    _logger.LogDebug("❌ RANGE FIXED: Invalid range");
                    return null;
                }

                // Get full text with proper buffer size
                int textLength = SendMessage(hWnd, WM_GETTEXTLENGTH, 0, 0);
                if (textLength <= 0 || textLength > 100000)
                {
                    _logger.LogDebug("❌ RANGE FIXED: Invalid text length {Length}", textLength);
                    return null;
                }

                StringBuilder fullText = new StringBuilder(textLength + 1);
                int actualLength = SendMessage(hWnd, WM_GETTEXT, fullText.Capacity, fullText);

                if (actualLength <= 0)
                {
                    _logger.LogDebug("❌ RANGE FIXED: Failed to get text");
                    return null;
                }

                string text = fullText.ToString();

                // Validate positions against actual text length
                if (endPos > text.Length)
                {
                    _logger.LogDebug("⚠️ RANGE FIXED: Adjusting end position from {End} to {TextLength}", endPos, text.Length);
                    endPos = text.Length;
                }

                if (startPos >= text.Length)
                {
                    _logger.LogDebug("❌ RANGE FIXED: Start position beyond text length");
                    return null;
                }

                // Extract selection with bounds checking
                int selectionLength = endPos - startPos;
                if (selectionLength <= 0)
                {
                    _logger.LogDebug("❌ RANGE FIXED: Invalid selection length {Length}", selectionLength);
                    return null;
                }

                string selectedText = text.Substring(startPos, selectionLength);
                _logger.LogDebug("✅ RANGE FIXED: Extracted {Length} chars: '{Text}'",
                    selectedText.Length, selectedText.Substring(0, Math.Min(20, selectedText.Length)));

                return selectedText;
            }
            catch (Exception ex)
            {
                _logger.LogDebug("❌ RANGE FIXED: Exception {Message}", ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Legacy edit message approach - for compatibility
        /// </summary>
        private string TryGetSelectionViaEditMessage(IntPtr hWnd)
        {
            try
            {
                _logger.LogDebug("🔍 EDIT MESSAGE: Trying legacy edit message approach");

                // Get selection range
                int result = SendMessage(hWnd, EM_GETSEL, 0, 0);
                int startPos = result & 0xFFFF;
                int endPos = (result >> 16) & 0xFFFF;

                if (startPos == endPos) return null; // No selection

                // Try EM_GETSELTEXT with proper buffer
                int selLength = endPos - startPos;
                if (selLength > 0 && selLength < 10000)
                {
                    StringBuilder sb = new StringBuilder(selLength + 1);
                    int length = SendMessage(hWnd, EM_GETSELTEXT, 0, sb);

                    if (length > 0)
                    {
                        _logger.LogDebug("✅ EDIT MESSAGE: Got {Length} chars", length);
                        return sb.ToString();
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogDebug("❌ EDIT MESSAGE: Exception {Message}", ex.Message);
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
