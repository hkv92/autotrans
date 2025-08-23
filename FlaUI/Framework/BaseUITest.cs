using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using FlaUI.Core.Exceptions;
using FlaUI.Core.Capturing;
using FlaUI.UIA3;
using NUnit.Framework;
using Serilog;
using System.Diagnostics;
using System.IO;

namespace AutoTrans.UITests.Framework
{
    /// <summary>
    /// Base class for all UI automation tests
    /// Provides common functionality for launching app, finding elements, logging, screenshots
    /// </summary>
    [TestFixture]
    public abstract class BaseUITest
    {
        #region Fields
        protected Application? App;
        protected UIA3Automation? Automation;
        protected Window? MainWindow;
        protected ILogger Logger = null!;
        protected string TestName = "";
        protected string ScreenshotPath = "";
        protected string LogPath = "";
        
        // App paths
        protected static readonly string AppPath = Path.Combine(
            TestContext.CurrentContext.TestDirectory, 
            "..", "..", "..", "..", "autoTrans", "bin", "Debug", "net8.0-windows", "autoTrans.exe");
        #endregion

        #region Setup & Teardown
        [OneTimeSetUp]
        public virtual void OneTimeSetUp()
        {
            // Setup logging
            SetupLogging();
            
            // Create directories
            CreateTestDirectories();
            
            Logger.Information("🚀 UI Test Suite Starting");
        }

        [SetUp]
        public virtual void SetUp()
        {
            TestName = TestContext.CurrentContext.Test.Name;
            Logger.Information("🧪 Starting test: {TestName}", TestName);
            
            // Launch application
            LaunchApplication();
            
            // Wait for main window
            WaitForMainWindow();
        }

        [TearDown]
        public virtual void TearDown()
        {
            try
            {
                // Screenshots disabled for AI-only mode
                // if (TestContext.CurrentContext.Result.Outcome.Status == NUnit.Framework.Interfaces.TestStatus.Failed)
                // {
                //     TakeScreenshot($"FAILED_{TestName}");
                // }
                
                // Close application
                CloseApplication();
                
                Logger.Information("🏁 Test completed: {TestName} - {Status}", 
                    TestName, TestContext.CurrentContext.Result.Outcome.Status);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ Error in TearDown for test: {TestName}", TestName);
            }
        }

        [OneTimeTearDown]
        public virtual void OneTimeTearDown()
        {
            Automation?.Dispose();
            Logger.Information("🛑 UI Test Suite Completed");
        }
        #endregion

        #region Application Management
        protected virtual void LaunchApplication()
        {
            try
            {
                Logger.Information("🚀 Launching application: {AppPath}", AppPath);
                
                if (!File.Exists(AppPath))
                {
                    throw new FileNotFoundException($"Application not found: {AppPath}");
                }
                
                App = Application.Launch(AppPath);
                Automation = new UIA3Automation();
                
                Logger.Information("✅ Application launched successfully");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ Failed to launch application");
                throw;
            }
        }

        protected virtual void WaitForMainWindow(int timeoutSeconds = 10)
        {
            try
            {
                Logger.Information("⏳ Waiting for main window...");

                // Try to find WPF window, not console window
                var retryResult = Retry.WhileNull(() =>
                {
                    var allWindows = App?.GetAllTopLevelWindows(Automation!);
                    if (allWindows == null) return null;

                    foreach (var window in allWindows)
                    {
                        try
                        {
                            var className = window.ClassName;
                            var title = window.Title;

                            Logger.Debug("Found window: Title='{Title}', ClassName='{ClassName}'", title, className);

                            // Skip console windows
                            if (className == "ConsoleWindowClass")
                            {
                                Logger.Debug("Skipping console window");
                                continue;
                            }

                            // Look for WPF window patterns
                            if (className.Contains("HwndWrapper") ||
                                title.Contains("autoTrans") ||
                                window.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button)).Any())
                            {
                                Logger.Information("Found potential WPF window: {Title} ({ClassName})", title, className);
                                return window;
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Debug("Error checking window: {Error}", ex.Message);
                        }
                    }

                    return null;
                }, TimeSpan.FromSeconds(timeoutSeconds));

                MainWindow = retryResult.Result;

                if (MainWindow == null)
                {
                    throw new TimeoutException($"WPF main window not found within {timeoutSeconds} seconds");
                }

                Logger.Information("✅ Main window found: {Title}", MainWindow.Title);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ Failed to get main window");
                throw;
            }
        }

        protected virtual void CloseApplication()
        {
            try
            {
                if (App != null && !App.HasExited)
                {
                    Logger.Information("🔄 Closing application...");
                    App.Close();
                    Logger.Information("✅ Application closed");
                }
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "⚠️ Error closing application gracefully, forcing termination");
                try
                {
                    App?.Kill();
                }
                catch (Exception killEx)
                {
                    Logger.Error(killEx, "❌ Failed to kill application");
                }
            }
            finally
            {
                App?.Dispose();
                App = null;
                MainWindow = null;
            }
        }
        #endregion

        #region Element Finding Helpers
        protected AutomationElement FindElementByName(string name, int timeoutSeconds = 5)
        {
            return Retry.Find(() => 
                MainWindow?.FindFirstDescendant(cf => cf.ByName(name)),
                new RetrySettings 
                { 
                    Timeout = TimeSpan.FromSeconds(timeoutSeconds),
                    Interval = TimeSpan.FromMilliseconds(100)
                }) ?? throw new ElementNotAvailableException($"Element not found: {name}");
        }

        protected AutomationElement FindElementByAutomationId(string automationId, int timeoutSeconds = 5)
        {
            return Retry.Find(() => 
                MainWindow?.FindFirstDescendant(cf => cf.ByAutomationId(automationId)),
                new RetrySettings 
                { 
                    Timeout = TimeSpan.FromSeconds(timeoutSeconds),
                    Interval = TimeSpan.FromMilliseconds(100)
                }) ?? throw new ElementNotAvailableException($"Element not found: {automationId}");
        }

        protected TextBox FindTextBoxByName(string name, int timeoutSeconds = 5)
        {
            return FindElementByName(name, timeoutSeconds).AsTextBox();
        }

        protected Button FindButtonByName(string name, int timeoutSeconds = 5)
        {
            return FindElementByName(name, timeoutSeconds).AsButton();
        }
        #endregion

        #region Input Helpers
        protected void SendKeys(params VirtualKeyShort[] keys)
        {
            Logger.Debug("⌨️ Sending keys: {Keys}", string.Join("+", keys));
            
            foreach (var key in keys)
            {
                Keyboard.Press(key);
                Thread.Sleep(50); // Small delay between keys
            }
        }

        protected void SendKeysWithModifier(VirtualKeyShort modifier, VirtualKeyShort key)
        {
            Logger.Debug("⌨️ Sending {Modifier}+{Key}", modifier, key);
            
            using (Keyboard.Pressing(modifier))
            {
                Keyboard.Press(key);
            }
        }

        protected void TypeText(string text)
        {
            Logger.Debug("⌨️ Typing text: {Text}", text);
            Keyboard.Type(text);
        }

        protected void ClickBackground()
        {
            Logger.Debug("🖱️ Clicking background");
            MainWindow?.Click();
        }
        #endregion

        #region Utility Methods
        protected void TakeScreenshot(string? customName = null)
        {
            try
            {
                var fileName = customName ?? $"{TestName}_{DateTime.Now:yyyyMMdd_HHmmss}";
                var fullPath = Path.Combine(ScreenshotPath, $"{fileName}.png");
                
                // Take screenshot using FlaUI
                var screenshot = FlaUI.Core.Capturing.Capture.Screen();
                screenshot.ToFile(fullPath);
                
                // Logger.Information("📸 Screenshot saved: {Path}", fullPath);
                TestContext.AddTestAttachment(fullPath, "Screenshot");
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "⚠️ Failed to take screenshot");
            }
        }

        protected void WaitForCondition(Func<bool> condition, int timeoutSeconds = 5, string? description = null)
        {
            var timeout = TimeSpan.FromSeconds(timeoutSeconds);
            var stopwatch = Stopwatch.StartNew();
            
            while (stopwatch.Elapsed < timeout)
            {
                if (condition())
                {
                    Logger.Debug("✅ Condition met: {Description}", description ?? "Unknown");
                    return;
                }
                
                Thread.Sleep(100);
            }
            
            throw new TimeoutException($"Condition not met within {timeoutSeconds} seconds: {description}");
        }
        #endregion

        #region Private Setup Methods
        private void SetupLogging()
        {
            LogPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "Logs");
            Directory.CreateDirectory(LogPath);
            
            var logFile = Path.Combine(LogPath, $"UITests_{DateTime.Now:yyyyMMdd}.log");
            
            Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                .WriteTo.File(logFile, 
                    outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {Level:u3}] {Message:lj}{NewLine}{Exception}",
                    rollingInterval: RollingInterval.Day)
                .CreateLogger();
        }

        private void CreateTestDirectories()
        {
            ScreenshotPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "Screenshots");
            Directory.CreateDirectory(ScreenshotPath);
            Directory.CreateDirectory(Path.Combine(TestContext.CurrentContext.TestDirectory, "TestResults"));
        }
        #endregion
    }
}
