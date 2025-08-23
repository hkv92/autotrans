using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Serilog;
using AutoTrans.UITests.Framework;

namespace AutoTrans.UITests.PageObjects
{
    /// <summary>
    /// Page Object Model for AutoTrans Main Window
    /// Encapsulates all UI interactions with the main window
    /// </summary>
    public class MainWindowPage
    {
        #region Fields
        private readonly Window _mainWindow;
        private readonly ILogger _logger;
        #endregion

        #region Constructor
        public MainWindowPage(Window mainWindow, ILogger logger)
        {
            _mainWindow = mainWindow ?? throw new ArgumentNullException(nameof(mainWindow));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }
        #endregion

        #region Properties - UI Elements
        public TextBox TranslationShortcutTextBox
        {
            get
            {
                var textBox = _mainWindow.FindFirstDescendant(cf => cf.ByName("TranslationShortcut"))?.AsTextBox() ??
                             _mainWindow.FindFirstDescendant(cf => cf.ByAutomationId("TranslationShortcut"))?.AsTextBox() ??
                             _mainWindow.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Edit)).FirstOrDefault()?.AsTextBox();

                if (textBox == null)
                {
                    _logger.Error("❌ Translation shortcut textbox not found. Available textboxes:");
                    var allTextBoxes = _mainWindow.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Edit));
                    foreach (var tb in allTextBoxes)
                    {
                        _logger.Error("   TextBox: Name='{Name}', AutomationId='{Id}'", tb.Name, tb.AutomationId);
                    }
                    throw new ElementNotAvailableException("Translation Shortcut TextBox not found");
                }

                return textBox;
            }
        }

        public TextBox ReplaceShortcutTextBox
        {
            get
            {
                var textBox = _mainWindow.FindFirstDescendant(cf => cf.ByName("ReplaceShortcut"))?.AsTextBox() ??
                             _mainWindow.FindFirstDescendant(cf => cf.ByAutomationId("ReplaceShortcut"))?.AsTextBox() ??
                             _mainWindow.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Edit)).Skip(1).FirstOrDefault()?.AsTextBox();

                if (textBox == null)
                {
                    _logger.Error("❌ Replace shortcut textbox not found. Available textboxes:");
                    var allTextBoxes = _mainWindow.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Edit));
                    foreach (var tb in allTextBoxes)
                    {
                        _logger.Error("   TextBox: Name='{Name}', AutomationId='{Id}'", tb.Name, tb.AutomationId);
                    }
                    throw new ElementNotAvailableException("Replace Shortcut TextBox not found");
                }

                return textBox;
            }
        }

        public Button StartButton
        {
            get
            {
                // Try different possible names for Start button
                var button = _mainWindow.FindFirstDescendant(cf => cf.ByName("Start"))?.AsButton() ??
                            _mainWindow.FindFirstDescendant(cf => cf.ByName("Bắt đầu"))?.AsButton() ??
                            _mainWindow.FindFirstDescendant(cf => cf.ByName("START"))?.AsButton() ??
                            _mainWindow.FindFirstDescendant(cf => cf.ByAutomationId("StartButton"))?.AsButton() ??
                            _mainWindow.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button)).FirstOrDefault()?.AsButton();

                if (button == null)
                {
                    _logger.Error("❌ Start button not found. Available buttons:");
                    var allButtons = _mainWindow.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button));
                    foreach (var btn in allButtons)
                    {
                        _logger.Error("   Button: Name='{Name}', AutomationId='{Id}'", btn.Name, btn.AutomationId);
                    }
                    throw new ElementNotAvailableException("Start Button not found");
                }

                return button;
            }
        }

        public Button StopButton => 
            _mainWindow.FindFirstDescendant(cf => cf.ByName("Stop"))?.AsButton() ??
            throw new ElementNotAvailableException("Stop Button not found");

        public TextBox StatusTextBox => 
            _mainWindow.FindFirstDescendant(cf => cf.ByName("Status"))?.AsTextBox() ??
            throw new ElementNotAvailableException("Status TextBox not found");

        // Add more UI elements as needed
        #endregion

        #region Shortcut Capture Methods
        /// <summary>
        /// Start capturing translation shortcut by clicking the textbox
        /// </summary>
        public void StartTranslationShortcutCapture()
        {
            _logger.Information("🎯 Starting translation shortcut capture");
            TranslationShortcutTextBox.Click();
            Thread.Sleep(100); // Small delay for focus
        }

        /// <summary>
        /// Start capturing replace shortcut by clicking the textbox
        /// </summary>
        public void StartReplaceShortcutCapture()
        {
            _logger.Information("🎯 Starting replace shortcut capture");
            ReplaceShortcutTextBox.Click();
            Thread.Sleep(100); // Small delay for focus
        }

        /// <summary>
        /// Send duplicate keys (e.g., Ctrl+Ctrl) for testing
        /// </summary>
        public void SendDuplicateKeys(VirtualKeyShort key, int count = 2)
        {
            _logger.Information("⌨️ Sending duplicate keys: {Key} x{Count}", key, count);
            
            for (int i = 0; i < count; i++)
            {
                Keyboard.Press(key);
                Thread.Sleep(50); // Small delay between presses
            }
        }

        /// <summary>
        /// Send key combination (e.g., Ctrl+Shift+A)
        /// </summary>
        public void SendKeyCombo(params VirtualKeyShort[] keys)
        {
            _logger.Information("⌨️ Sending key combination: {Keys}", string.Join("+", keys));
            
            if (keys.Length == 1)
            {
                Keyboard.Press(keys[0]);
            }
            else if (keys.Length == 2)
            {
                using (Keyboard.Pressing(keys[0]))
                {
                    Keyboard.Press(keys[1]);
                }
            }
            else if (keys.Length == 3)
            {
                using (Keyboard.Pressing(keys[0]))
                using (Keyboard.Pressing(keys[1]))
                {
                    Keyboard.Press(keys[2]);
                }
            }
            // Add more combinations as needed
        }

        /// <summary>
        /// Complete shortcut capture by clicking background
        /// </summary>
        public void CompleteShortcutCaptureByBackground()
        {
            _logger.Information("🖱️ Completing shortcut capture by clicking background");
            _mainWindow.Click();
            Thread.Sleep(200); // Wait for completion
        }

        /// <summary>
        /// Complete shortcut capture by clicking outside app
        /// </summary>
        public void CompleteShortcutCaptureByClickingOutside()
        {
            _logger.Information("🖱️ Completing shortcut capture by clicking outside app");
            
            // Click on desktop (outside app window)
            var desktop = _mainWindow.Automation.GetDesktop();
            var desktopBounds = desktop.BoundingRectangle;
            var appBounds = _mainWindow.BoundingRectangle;
            
            // Find a point outside the app window
            var clickPoint = new System.Drawing.Point(
                (int)(desktopBounds.Right - 50), 
                (int)(desktopBounds.Bottom - 50)
            );
            
            Mouse.Click(clickPoint);
            Thread.Sleep(200); // Wait for completion
        }

        /// <summary>
        /// Cancel shortcut capture by pressing Escape
        /// </summary>
        public void CancelShortcutCapture()
        {
            _logger.Information("⌨️ Cancelling shortcut capture with Escape");
            Keyboard.Press(VirtualKeyShort.ESCAPE);
            Thread.Sleep(100);
        }
        #endregion

        #region Verification Methods
        /// <summary>
        /// Get current translation shortcut text
        /// </summary>
        public string GetTranslationShortcutText()
        {
            var text = TranslationShortcutTextBox.Text;
            _logger.Debug("📖 Translation shortcut text: '{Text}'", text);
            return text;
        }

        /// <summary>
        /// Get current replace shortcut text
        /// </summary>
        public string GetReplaceShortcutText()
        {
            var text = ReplaceShortcutTextBox.Text;
            _logger.Debug("📖 Replace shortcut text: '{Text}'", text);
            return text;
        }

        /// <summary>
        /// Check if translation shortcut textbox has focus
        /// </summary>
        public bool IsTranslationShortcutFocused()
        {
            // Check if element is the focused element
            var focusedElement = TranslationShortcutTextBox.Automation.FocusedElement();
            var isFocused = focusedElement != null && focusedElement.Equals(TranslationShortcutTextBox);
            _logger.Debug("🔍 Translation shortcut focused: {Focused}", isFocused);
            return isFocused;
        }

        /// <summary>
        /// Check if replace shortcut textbox has focus
        /// </summary>
        public bool IsReplaceShortcutFocused()
        {
            // Check if element is the focused element
            var focusedElement = ReplaceShortcutTextBox.Automation.FocusedElement();
            var isFocused = focusedElement != null && focusedElement.Equals(ReplaceShortcutTextBox);
            _logger.Debug("🔍 Replace shortcut focused: {Focused}", isFocused);
            return isFocused;
        }

        /// <summary>
        /// Get current status text
        /// </summary>
        public string GetStatusText()
        {
            var text = StatusTextBox.Text;
            _logger.Debug("📖 Status text: '{Text}'", text);
            return text;
        }

        /// <summary>
        /// Check if Start button is enabled
        /// </summary>
        public bool IsStartButtonEnabled()
        {
            var enabled = StartButton.IsEnabled;
            _logger.Debug("🔍 Start button enabled: {Enabled}", enabled);
            return enabled;
        }

        /// <summary>
        /// Check if Stop button is enabled
        /// </summary>
        public bool IsStopButtonEnabled()
        {
            var enabled = StopButton.IsEnabled;
            _logger.Debug("🔍 Stop button enabled: {Enabled}", enabled);
            return enabled;
        }
        #endregion

        #region Application Control Methods
        /// <summary>
        /// Click Start button
        /// </summary>
        public void ClickStart()
        {
            _logger.Information("🚀 Clicking Start button");
            StartButton.Click();
            Thread.Sleep(500); // Wait for start process
        }

        /// <summary>
        /// Click Stop button
        /// </summary>
        public void ClickStop()
        {
            _logger.Information("🛑 Clicking Stop button");
            StopButton.Click();
            Thread.Sleep(500); // Wait for stop process
        }

        /// <summary>
        /// Wait for application to be ready (Start button enabled)
        /// </summary>
        public void WaitForReady(int timeoutSeconds = 10)
        {
            _logger.Information("⏳ Waiting for application to be ready...");
            
            var timeout = TimeSpan.FromSeconds(timeoutSeconds);
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            
            while (stopwatch.Elapsed < timeout)
            {
                if (IsStartButtonEnabled())
                {
                    _logger.Information("✅ Application is ready");
                    return;
                }
                
                Thread.Sleep(100);
            }
            
            throw new TimeoutException($"Application not ready within {timeoutSeconds} seconds");
        }
        #endregion

        #region Advanced Testing Methods
        /// <summary>
        /// Test complete shortcut capture workflow
        /// </summary>
        public void TestShortcutCaptureWorkflow(VirtualKeyShort[] keys, string expectedResult, bool clickBackground = true)
        {
            _logger.Information("🧪 Testing shortcut capture workflow: {Keys} -> {Expected}", 
                string.Join("+", keys), expectedResult);
            
            // Start capture
            StartTranslationShortcutCapture();
            
            // Send keys
            SendKeyCombo(keys);
            
            // Complete capture
            if (clickBackground)
            {
                CompleteShortcutCaptureByBackground();
            }
            else
            {
                CompleteShortcutCaptureByClickingOutside();
            }
            
            // Verify result
            var actualResult = GetTranslationShortcutText();
            if (actualResult != expectedResult)
            {
                throw new AssertionException($"Expected '{expectedResult}', but got '{actualResult}'");
            }
            
            _logger.Information("✅ Shortcut capture workflow test passed");
        }

        /// <summary>
        /// Test duplicate key capture specifically
        /// </summary>
        public void TestDuplicateKeyCapture(VirtualKeyShort key, int count, string expectedResult)
        {
            _logger.Information("🧪 Testing duplicate key capture: {Key} x{Count} -> {Expected}", 
                key, count, expectedResult);
            
            // Start capture
            StartTranslationShortcutCapture();
            
            // Send duplicate keys
            SendDuplicateKeys(key, count);
            
            // Complete capture
            CompleteShortcutCaptureByBackground();
            
            // Verify result
            var actualResult = GetTranslationShortcutText();
            if (actualResult != expectedResult)
            {
                throw new AssertionException($"Expected '{expectedResult}', but got '{actualResult}'");
            }
            
            _logger.Information("✅ Duplicate key capture test passed");
        }
        #endregion
    }

    /// <summary>
    /// Custom exception for element not available
    /// </summary>
    public class ElementNotAvailableException : Exception
    {
        public ElementNotAvailableException(string message) : base(message) { }
        public ElementNotAvailableException(string message, Exception innerException) : base(message, innerException) { }
    }

    /// <summary>
    /// Custom exception for assertion failures
    /// </summary>
    public class AssertionException : Exception
    {
        public AssertionException(string message) : base(message) { }
        public AssertionException(string message, Exception innerException) : base(message, innerException) { }
    }
}
