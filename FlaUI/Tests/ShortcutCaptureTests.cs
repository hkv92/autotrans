using AutoTrans.UITests.Framework;
using AutoTrans.UITests.PageObjects;
using FlaUI.Core.WindowsAPI;
using FluentAssertions;
using NUnit.Framework;

namespace AutoTrans.UITests.Tests
{
    /// <summary>
    /// Comprehensive test suite for shortcut capture functionality
    /// Tests focus-based duplicate detection, background click behavior, and edge cases
    /// </summary>
    [TestFixture]
    [Category("ShortcutCapture")]
    public class ShortcutCaptureTests : BaseUITest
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
            _mainPage.WaitForReady();
        }
        #endregion

        #region Basic Shortcut Capture Tests
        [Test]
        [Description("Test single key capture")]
        public void TestSingleKeyCapture()
        {
            // Arrange
            Logger.Information("🧪 Testing single key capture: Ctrl");
            
            // Act
            _mainPage!.StartTranslationShortcutCapture();
            _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL);
            _mainPage.CompleteShortcutCaptureByBackground();
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be("Ctrl", "Single Ctrl key should be captured correctly");
            
            Logger.Information("✅ Single key capture test passed: {Result}", result);
        }

        [Test]
        [Description("Test key combination capture")]
        public void TestKeyCombinationCapture()
        {
            // Arrange
            Logger.Information("🧪 Testing key combination capture: Ctrl+Shift");
            
            // Act
            _mainPage!.StartTranslationShortcutCapture();
            _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT);
            _mainPage.CompleteShortcutCaptureByBackground();
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be("Ctrl+Shift", "Ctrl+Shift combination should be captured correctly");
            
            Logger.Information("✅ Key combination capture test passed: {Result}", result);
        }

        [Test]
        [Description("Test triple key combination capture")]
        public void TestTripleKeyCombinationCapture()
        {
            // Arrange
            Logger.Information("🧪 Testing triple key combination capture: Ctrl+Shift+Alt");
            
            // Act
            _mainPage!.StartTranslationShortcutCapture();
            _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.LMENU);
            _mainPage.CompleteShortcutCaptureByBackground();
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be("Ctrl+Shift+Alt", "Ctrl+Shift+Alt combination should be captured correctly");
            
            Logger.Information("✅ Triple key combination capture test passed: {Result}", result);
        }
        #endregion

        #region Duplicate Key Tests - CORE FUNCTIONALITY
        [Test]
        [Description("Test duplicate Ctrl key capture - FOCUS-BASED")]
        public void TestDuplicateCtrlCapture()
        {
            // Arrange
            Logger.Information("🧪 Testing FOCUS-BASED duplicate Ctrl capture: Ctrl+Ctrl");
            
            // Act
            _mainPage!.StartTranslationShortcutCapture();
            _mainPage.SendDuplicateKeys(VirtualKeyShort.CONTROL, 2);
            _mainPage.CompleteShortcutCaptureByBackground();
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be("Ctrl+Ctrl", "Focus-based duplicate Ctrl detection should work correctly");
            
            Logger.Information("✅ Duplicate Ctrl capture test passed: {Result}", result);
        }

        [Test]
        [Description("Test duplicate Shift key capture")]
        public void TestDuplicateShiftCapture()
        {
            // Arrange
            Logger.Information("🧪 Testing duplicate Shift capture: Shift+Shift");
            
            // Act
            _mainPage!.StartTranslationShortcutCapture();
            _mainPage.SendDuplicateKeys(VirtualKeyShort.SHIFT, 2);
            _mainPage.CompleteShortcutCaptureByBackground();
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be("Shift+Shift", "Duplicate Shift detection should work correctly");
            
            Logger.Information("✅ Duplicate Shift capture test passed: {Result}", result);
        }

        [Test]
        [Description("Test triple duplicate key capture")]
        public void TestTripleDuplicateKeyCapture()
        {
            // Arrange
            Logger.Information("🧪 Testing triple duplicate key capture: Ctrl+Ctrl+Ctrl");
            
            // Act
            _mainPage!.StartTranslationShortcutCapture();
            _mainPage.SendDuplicateKeys(VirtualKeyShort.CONTROL, 3);
            _mainPage.CompleteShortcutCaptureByBackground();
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be("Ctrl+Ctrl+Ctrl", "Triple duplicate key detection should work correctly");
            
            Logger.Information("✅ Triple duplicate key capture test passed: {Result}", result);
        }

        [Test]
        [Description("Test mixed duplicate and regular keys")]
        public void TestMixedDuplicateAndRegularKeys()
        {
            // Arrange
            Logger.Information("🧪 Testing mixed keys: Ctrl+Shift+Ctrl");
            
            // Act
            _mainPage!.StartTranslationShortcutCapture();
            _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL);
            Thread.Sleep(50);
            _mainPage.SendKeyCombo(VirtualKeyShort.SHIFT);
            Thread.Sleep(50);
            _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL);
            _mainPage.CompleteShortcutCaptureByBackground();
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be("Ctrl+Shift+Ctrl", "Mixed duplicate and regular keys should be captured in order");
            
            Logger.Information("✅ Mixed keys capture test passed: {Result}", result);
        }
        #endregion

        #region Background Click Tests - RACE CONDITION FIX
        [Test]
        [Description("Test background click restores original shortcut")]
        public void TestBackgroundClickRestoresOriginal()
        {
            // Arrange
            Logger.Information("🧪 Testing background click restores original shortcut");
            var originalShortcut = _mainPage!.GetTranslationShortcutText();
            
            // Act
            _mainPage.StartTranslationShortcutCapture();
            _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL);
            
            // Background click should restore original
            _mainPage.CompleteShortcutCaptureByBackground();
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be(originalShortcut, "Background click should restore original shortcut");
            
            Logger.Information("✅ Background click restore test passed: {Original} -> {Result}", originalShortcut, result);
        }

        [Test]
        [Description("Test click outside app confirms new shortcut")]
        public void TestClickOutsideConfirmsShortcut()
        {
            // Arrange
            Logger.Information("🧪 Testing click outside app confirms new shortcut");
            
            // Act
            _mainPage!.StartTranslationShortcutCapture();
            _mainPage.SendDuplicateKeys(VirtualKeyShort.CONTROL, 2);
            
            // Click outside should confirm new shortcut
            _mainPage.CompleteShortcutCaptureByClickingOutside();
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be("Ctrl+Ctrl", "Click outside should confirm new shortcut");
            
            Logger.Information("✅ Click outside confirm test passed: {Result}", result);
        }

        [Test]
        [Description("Test race condition prevention between background click and focus events")]
        public void TestRaceConditionPrevention()
        {
            // Arrange
            Logger.Information("🧪 Testing race condition prevention");
            var originalShortcut = _mainPage!.GetTranslationShortcutText();
            
            // Act - Rapid sequence to trigger potential race condition
            _mainPage.StartTranslationShortcutCapture();
            _mainPage.SendDuplicateKeys(VirtualKeyShort.CONTROL, 2);
            
            // Immediate background click (should trigger race prevention)
            _mainPage.CompleteShortcutCaptureByBackground();
            
            // Assert - Should restore original, not set new shortcut
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be(originalShortcut, "Race condition prevention should restore original shortcut");
            
            Logger.Information("✅ Race condition prevention test passed: {Result}", result);
        }
        #endregion

        #region Focus Management Tests
        [Test]
        [Description("Test focus-based capture session isolation")]
        public void TestFocusBasedSessionIsolation()
        {
            // Arrange
            Logger.Information("🧪 Testing focus-based session isolation");
            
            // Act - First session
            _mainPage!.StartTranslationShortcutCapture();
            _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL);
            _mainPage.CompleteShortcutCaptureByClickingOutside();
            
            // Second session - should start fresh
            _mainPage.StartTranslationShortcutCapture();
            _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL);
            _mainPage.CompleteShortcutCaptureByClickingOutside();
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be("Ctrl", "Each focus session should be isolated");
            
            Logger.Information("✅ Focus session isolation test passed: {Result}", result);
        }

        [Test]
        [Description("Test multiple focus cycles")]
        public void TestMultipleFocusCycles()
        {
            // Arrange
            Logger.Information("🧪 Testing multiple focus cycles");
            
            // Act - Multiple focus/unfocus cycles
            for (int i = 0; i < 3; i++)
            {
                _mainPage!.StartTranslationShortcutCapture();
                _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL);
                _mainPage.CompleteShortcutCaptureByClickingOutside();
                Thread.Sleep(100);
            }
            
            // Assert
            var result = _mainPage!.GetTranslationShortcutText();
            result.Should().Be("Ctrl", "Multiple focus cycles should work consistently");
            
            Logger.Information("✅ Multiple focus cycles test passed: {Result}", result);
        }

        [Test]
        [Description("Test focus state verification")]
        public void TestFocusStateVerification()
        {
            // Arrange
            Logger.Information("🧪 Testing focus state verification");
            
            // Act & Assert
            _mainPage!.IsTranslationShortcutFocused().Should().BeFalse("Initially should not be focused");
            
            _mainPage.StartTranslationShortcutCapture();
            _mainPage.IsTranslationShortcutFocused().Should().BeTrue("Should be focused after click");
            
            _mainPage.CompleteShortcutCaptureByBackground();
            _mainPage.IsTranslationShortcutFocused().Should().BeFalse("Should lose focus after background click");
            
            Logger.Information("✅ Focus state verification test passed");
        }
        #endregion

        #region Edge Cases and Error Handling
        [Test]
        [Description("Test empty capture (no keys pressed)")]
        public void TestEmptyCapture()
        {
            // Arrange
            Logger.Information("🧪 Testing empty capture (no keys pressed)");
            var originalShortcut = _mainPage!.GetTranslationShortcutText();
            
            // Act
            _mainPage.StartTranslationShortcutCapture();
            // Don't press any keys
            _mainPage.CompleteShortcutCaptureByBackground();
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be(originalShortcut, "Empty capture should restore original shortcut");
            
            Logger.Information("✅ Empty capture test passed: {Result}", result);
        }

        [Test]
        [Description("Test escape key cancellation")]
        public void TestEscapeCancellation()
        {
            // Arrange
            Logger.Information("🧪 Testing escape key cancellation");
            var originalShortcut = _mainPage!.GetTranslationShortcutText();
            
            // Act
            _mainPage.StartTranslationShortcutCapture();
            _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL);
            _mainPage.CancelShortcutCapture(); // Press Escape
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be(originalShortcut, "Escape should cancel capture and restore original");
            
            Logger.Information("✅ Escape cancellation test passed: {Result}", result);
        }

        [Test]
        [Description("Test rapid key presses")]
        public void TestRapidKeyPresses()
        {
            // Arrange
            Logger.Information("🧪 Testing rapid key presses");
            
            // Act
            _mainPage!.StartTranslationShortcutCapture();
            
            // Rapid key presses
            for (int i = 0; i < 5; i++)
            {
                _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL);
                Thread.Sleep(10); // Very short delay
            }
            
            _mainPage.CompleteShortcutCaptureByClickingOutside();
            
            // Assert
            var result = _mainPage.GetTranslationShortcutText();
            result.Should().Be("Ctrl+Ctrl+Ctrl+Ctrl+Ctrl", "Rapid key presses should be captured correctly");
            
            Logger.Information("✅ Rapid key presses test passed: {Result}", result);
        }
        #endregion

        #region Performance Tests
        [Test]
        [Description("Test capture performance under load")]
        public void TestCapturePerformanceUnderLoad()
        {
            // Arrange
            Logger.Information("🧪 Testing capture performance under load");
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            
            // Act - Multiple rapid captures
            for (int i = 0; i < 10; i++)
            {
                _mainPage!.StartTranslationShortcutCapture();
                _mainPage.SendDuplicateKeys(VirtualKeyShort.CONTROL, 2);
                _mainPage.CompleteShortcutCaptureByClickingOutside();
            }
            
            stopwatch.Stop();
            
            // Assert
            stopwatch.ElapsedMilliseconds.Should().BeLessThan(5000, "10 captures should complete within 5 seconds");
            
            var result = _mainPage!.GetTranslationShortcutText();
            result.Should().Be("Ctrl+Ctrl", "Final result should be correct after performance test");
            
            Logger.Information("✅ Performance test passed: {ElapsedMs}ms, Result: {Result}", 
                stopwatch.ElapsedMilliseconds, result);
        }
        #endregion

        #region UX/UI Experience Tests
        [Test]
        [Description("Test user experience flow - complete shortcut setup workflow")]
        public void TestCompleteShortcutSetupWorkflow()
        {
            // Arrange
            Logger.Information("🧪 Testing complete UX workflow");

            // Act & Assert - Complete user workflow
            // 1. User starts app
            _mainPage!.WaitForReady();
            _mainPage.IsStartButtonEnabled().Should().BeTrue("Start button should be enabled initially");

            // 2. User sets translation shortcut
            _mainPage.StartTranslationShortcutCapture();
            _mainPage.IsTranslationShortcutFocused().Should().BeTrue("Textbox should have focus");

            _mainPage.SendDuplicateKeys(VirtualKeyShort.CONTROL, 2);
            _mainPage.CompleteShortcutCaptureByClickingOutside();
            _mainPage.GetTranslationShortcutText().Should().Be("Ctrl+Ctrl");

            // 3. User sets replace shortcut
            _mainPage.StartReplaceShortcutCapture();
            _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT);
            _mainPage.CompleteShortcutCaptureByClickingOutside();
            _mainPage.GetReplaceShortcutText().Should().Be("Ctrl+Shift");

            // 4. User starts the service
            _mainPage.ClickStart();
            _mainPage.IsStopButtonEnabled().Should().BeTrue("Stop button should be enabled after start");

            Logger.Information("✅ Complete UX workflow test passed");
        }

        [Test]
        [Description("Test UI responsiveness during shortcut capture")]
        public void TestUIResponsivenessDuringCapture()
        {
            // Arrange
            Logger.Information("🧪 Testing UI responsiveness during capture");
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            // Act
            _mainPage!.StartTranslationShortcutCapture();
            var focusTime = stopwatch.ElapsedMilliseconds;

            _mainPage.SendDuplicateKeys(VirtualKeyShort.CONTROL, 2);
            var keyProcessTime = stopwatch.ElapsedMilliseconds;

            _mainPage.CompleteShortcutCaptureByBackground();
            var completeTime = stopwatch.ElapsedMilliseconds;

            // Assert
            focusTime.Should().BeLessThan(500, "Focus should be immediate");
            (keyProcessTime - focusTime).Should().BeLessThan(200, "Key processing should be fast");
            (completeTime - keyProcessTime).Should().BeLessThan(300, "Completion should be quick");

            Logger.Information("✅ UI responsiveness test passed: Focus={0}ms, Keys={1}ms, Complete={2}ms",
                focusTime, keyProcessTime - focusTime, completeTime - keyProcessTime);
        }

        [Test]
        [Description("Test visual feedback during shortcut capture")]
        public void TestVisualFeedbackDuringCapture()
        {
            // Arrange
            Logger.Information("🧪 Testing visual feedback during capture");

            // Act & Assert
            var initialText = _mainPage!.GetTranslationShortcutText();

            _mainPage.StartTranslationShortcutCapture();
            // Text should be cleared or show capture state

            _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL);
            var afterFirstKey = _mainPage.GetTranslationShortcutText();
            afterFirstKey.Should().Contain("Ctrl", "Should show first key immediately");

            _mainPage.SendKeyCombo(VirtualKeyShort.CONTROL);
            var afterSecondKey = _mainPage.GetTranslationShortcutText();
            afterSecondKey.Should().Be("Ctrl+Ctrl", "Should show duplicate keys immediately");

            _mainPage.CompleteShortcutCaptureByClickingOutside();
            var finalText = _mainPage.GetTranslationShortcutText();
            finalText.Should().Be("Ctrl+Ctrl", "Final text should match captured keys");

            Logger.Information("✅ Visual feedback test passed: {Initial} -> {Final}", initialText, finalText);
        }
        #endregion
    }
}
