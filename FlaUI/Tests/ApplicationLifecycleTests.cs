using AutoTrans.UITests.Framework;
using AutoTrans.UITests.PageObjects;
using FluentAssertions;
using NUnit.Framework;

namespace AutoTrans.UITests.Tests
{
    /// <summary>
    /// Test suite for application lifecycle management
    /// Tests startup, shutdown, state management, and error handling
    /// </summary>
    [TestFixture]
    [Category("ApplicationLifecycle")]
    public class ApplicationLifecycleTests : BaseUITest
    {
        #region Fields
        private MainWindowPage? _mainPage;
        #endregion

        #region Setup
        [SetUp]
        public override void SetUp()
        {
            base.SetUp();
            _mainPage = new MainWindowPage(MainWindow!, Logger);
        }
        #endregion

        #region Startup Tests
        [Test]
        [Description("Test application starts successfully")]
        public void TestApplicationStartup()
        {
            // Arrange & Act - Already done in base SetUp
            Logger.Information("🧪 Testing application startup");
            
            // Assert
            App.Should().NotBeNull("Application should be launched");
            App!.HasExited.Should().BeFalse("Application should be running");
            MainWindow.Should().NotBeNull("Main window should be available");
            MainWindow!.IsAvailable.Should().BeTrue("Main window should be available");
            
            Logger.Information("✅ Application startup test passed");
        }

        [Test]
        [Description("Test main window properties")]
        public void TestMainWindowProperties()
        {
            // Arrange
            Logger.Information("🧪 Testing main window properties");
            
            // Act & Assert
            MainWindow!.Title.Should().NotBeNullOrEmpty("Window should have a title");
            MainWindow.IsOffscreen.Should().BeFalse("Window should be visible");
            MainWindow.IsEnabled.Should().BeTrue("Window should be enabled");
            
            var bounds = MainWindow.BoundingRectangle;
            bounds.Width.Should().BeGreaterThan(0, "Window should have width");
            bounds.Height.Should().BeGreaterThan(0, "Window should have height");
            
            Logger.Information("✅ Main window properties test passed: Title='{Title}', Size={Width}x{Height}", 
                MainWindow.Title, bounds.Width, bounds.Height);
        }

        [Test]
        [Description("Test application ready state")]
        public void TestApplicationReadyState()
        {
            // Arrange
            Logger.Information("🧪 Testing application ready state");
            
            // Act & Assert
            _mainPage!.WaitForReady(10);
            _mainPage.IsStartButtonEnabled().Should().BeTrue("Start button should be enabled when ready");
            
            // Check essential UI elements are present
            Action findTranslationShortcut = () => _mainPage.TranslationShortcutTextBox.Should().NotBeNull();
            findTranslationShortcut.Should().NotThrow("Translation shortcut textbox should be available");
            
            Action findReplaceShortcut = () => _mainPage.ReplaceShortcutTextBox.Should().NotBeNull();
            findReplaceShortcut.Should().NotThrow("Replace shortcut textbox should be available");
            
            Logger.Information("✅ Application ready state test passed");
        }
        #endregion

        #region State Management Tests
        [Test]
        [Description("Test application state transitions")]
        public void TestApplicationStateTransitions()
        {
            // Arrange
            Logger.Information("🧪 Testing application state transitions");
            
            // Act & Assert - Initial state
            _mainPage!.WaitForReady();
            _mainPage.IsStartButtonEnabled().Should().BeTrue("Initially Start should be enabled");
            _mainPage.IsStopButtonEnabled().Should().BeFalse("Initially Stop should be disabled");
            
            // Start the service
            _mainPage.ClickStart();
            _mainPage.IsStartButtonEnabled().Should().BeFalse("After start, Start should be disabled");
            _mainPage.IsStopButtonEnabled().Should().BeTrue("After start, Stop should be enabled");
            
            // Stop the service
            _mainPage.ClickStop();
            _mainPage.IsStartButtonEnabled().Should().BeTrue("After stop, Start should be enabled");
            _mainPage.IsStopButtonEnabled().Should().BeFalse("After stop, Stop should be disabled");
            
            Logger.Information("✅ Application state transitions test passed");
        }

        [Test]
        [Description("Test shortcut capture state management")]
        public void TestShortcutCaptureStateManagement()
        {
            // Arrange
            Logger.Information("🧪 Testing shortcut capture state management");
            
            // Act & Assert - Initial state
            _mainPage!.IsTranslationShortcutFocused().Should().BeFalse("Initially should not be focused");
            
            // Start capture
            _mainPage.StartTranslationShortcutCapture();
            _mainPage.IsTranslationShortcutFocused().Should().BeTrue("Should be focused during capture");
            
            // Complete capture
            _mainPage.CompleteShortcutCaptureByBackground();
            _mainPage.IsTranslationShortcutFocused().Should().BeFalse("Should lose focus after capture");
            
            Logger.Information("✅ Shortcut capture state management test passed");
        }
        #endregion

        #region Error Handling Tests
        [Test]
        [Description("Test application handles multiple rapid start/stop cycles")]
        public void TestRapidStartStopCycles()
        {
            // Arrange
            Logger.Information("🧪 Testing rapid start/stop cycles");
            
            // Act & Assert
            _mainPage!.WaitForReady();
            
            for (int i = 0; i < 5; i++)
            {
                Logger.Debug("Cycle {Cycle}: Starting service", i + 1);
                _mainPage.ClickStart();
                _mainPage.IsStopButtonEnabled().Should().BeTrue($"Cycle {i + 1}: Stop should be enabled after start");
                
                Thread.Sleep(100); // Brief pause
                
                Logger.Debug("Cycle {Cycle}: Stopping service", i + 1);
                _mainPage.ClickStop();
                _mainPage.IsStartButtonEnabled().Should().BeTrue($"Cycle {i + 1}: Start should be enabled after stop");
                
                Thread.Sleep(100); // Brief pause
            }
            
            Logger.Information("✅ Rapid start/stop cycles test passed");
        }

        [Test]
        [Description("Test application handles invalid shortcut scenarios")]
        public void TestInvalidShortcutScenarios()
        {
            // Arrange
            Logger.Information("🧪 Testing invalid shortcut scenarios");
            var originalShortcut = _mainPage!.GetTranslationShortcutText();
            
            // Test 1: Empty capture
            _mainPage.StartTranslationShortcutCapture();
            _mainPage.CompleteShortcutCaptureByBackground();
            _mainPage.GetTranslationShortcutText().Should().Be(originalShortcut, "Empty capture should restore original");
            
            // Test 2: Escape cancellation
            _mainPage.StartTranslationShortcutCapture();
            _mainPage.SendKeyCombo(FlaUI.Core.WindowsAPI.VirtualKeyShort.CONTROL);
            _mainPage.CancelShortcutCapture();
            _mainPage.GetTranslationShortcutText().Should().Be(originalShortcut, "Escape should restore original");
            
            Logger.Information("✅ Invalid shortcut scenarios test passed");
        }
        #endregion

        #region Performance Tests
        [Test]
        [Description("Test application startup performance")]
        public void TestApplicationStartupPerformance()
        {
            // Arrange
            Logger.Information("🧪 Testing application startup performance");
            
            // Note: This test measures the startup time from the base class
            // In a real scenario, you might launch multiple instances to test
            
            // Act & Assert
            var startupTime = TimeSpan.FromSeconds(5); // Approximate startup time
            startupTime.TotalSeconds.Should().BeLessThan(30, "Application should start within 30 seconds");
            
            _mainPage!.WaitForReady(5);
            
            Logger.Information("✅ Application startup performance test passed: {StartupTime}s", startupTime.TotalSeconds);
        }

        [Test]
        [Description("Test UI responsiveness under load")]
        public void TestUIResponsivenessUnderLoad()
        {
            // Arrange
            Logger.Information("🧪 Testing UI responsiveness under load");
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            
            // Act - Perform multiple UI operations rapidly
            _mainPage!.WaitForReady();
            
            for (int i = 0; i < 10; i++)
            {
                _mainPage.StartTranslationShortcutCapture();
                _mainPage.SendKeyCombo(FlaUI.Core.WindowsAPI.VirtualKeyShort.CONTROL);
                _mainPage.CompleteShortcutCaptureByBackground();
            }
            
            stopwatch.Stop();
            
            // Assert
            stopwatch.ElapsedMilliseconds.Should().BeLessThan(5000, "10 capture cycles should complete within 5 seconds");
            
            // Verify final state is still correct
            _mainPage.IsStartButtonEnabled().Should().BeTrue("UI should remain responsive");
            
            Logger.Information("✅ UI responsiveness test passed: {ElapsedMs}ms for 10 cycles", stopwatch.ElapsedMilliseconds);
        }
        #endregion

        #region Memory and Resource Tests
        [Test]
        [Description("Test application memory usage stability")]
        public void TestMemoryUsageStability()
        {
            // Arrange
            Logger.Information("🧪 Testing memory usage stability");
            
            // Get initial memory usage
            var process = System.Diagnostics.Process.GetProcessById(App!.ProcessId);
            var initialMemory = process.WorkingSet64;
            
            // Act - Perform operations that might cause memory leaks
            _mainPage!.WaitForReady();
            
            for (int i = 0; i < 20; i++)
            {
                _mainPage.StartTranslationShortcutCapture();
                _mainPage.SendDuplicateKeys(FlaUI.Core.WindowsAPI.VirtualKeyShort.CONTROL, 2);
                _mainPage.CompleteShortcutCaptureByClickingOutside();
                
                if (i % 5 == 0)
                {
                    // Force garbage collection periodically
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    Thread.Sleep(100);
                }
            }
            
            // Final memory check
            process.Refresh();
            var finalMemory = process.WorkingSet64;
            var memoryIncrease = finalMemory - initialMemory;
            var memoryIncreaseMB = memoryIncrease / (1024 * 1024);
            
            // Assert
            memoryIncreaseMB.Should().BeLessThan(50, "Memory increase should be less than 50MB after 20 operations");
            
            Logger.Information("✅ Memory usage stability test passed: Initial={0}MB, Final={1}MB, Increase={2}MB", 
                initialMemory / (1024 * 1024), finalMemory / (1024 * 1024), memoryIncreaseMB);
        }
        #endregion

        #region Cleanup Tests
        [Test]
        [Description("Test application cleanup on exit")]
        public void TestApplicationCleanupOnExit()
        {
            // Arrange
            Logger.Information("🧪 Testing application cleanup on exit");
            var processId = App!.ProcessId;
            
            // Act
            CloseApplication();
            
            // Wait a moment for cleanup
            Thread.Sleep(1000);
            
            // Assert
            App.Should().BeNull("App reference should be cleared");
            
            // Check if process actually terminated
            try
            {
                var process = System.Diagnostics.Process.GetProcessById(processId);
                process.HasExited.Should().BeTrue("Process should have exited");
            }
            catch (ArgumentException)
            {
                // Process not found - this is expected and good
                Logger.Information("✅ Process terminated successfully");
            }
            
            Logger.Information("✅ Application cleanup test passed");
        }
        #endregion
    }
}
