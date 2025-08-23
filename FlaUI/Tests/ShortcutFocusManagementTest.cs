using AutoTrans.UITests.Framework;
using AutoTrans.UITests.PageObjects;
using FluentAssertions;
using NUnit.Framework;

namespace AutoTrans.UITests.Tests
{
    /// <summary>
    /// Test suite for shortcut input focus management
    /// Focuses on the specific issue: Click input → Click background → Repeat cycle
    /// </summary>
    [TestFixture]
    [Category("ShortcutFocusManagement")]
    public class ShortcutFocusManagementTest : BaseUITest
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

        #region Core Focus Management Tests
        [Test]
        [Description("Test the specific issue: Click input → Click background → Repeat cycle")]
        public void TestShortcutInputFocusManagementCycle()
        {
            // Arrange
            Logger.Information("🧪 Testing shortcut input focus management cycle");
            var originalShortcut = _mainPage!.GetTranslationShortcutText();
            Logger.Information("📝 Original shortcut: '{Shortcut}'", originalShortcut);

            // CYCLE 1: Click input → Click background
            Logger.Information("🔄 CYCLE 1: Starting first focus cycle");
            
            // Step 1.1: Click input (should start capture mode)
            _mainPage.StartTranslationShortcutCapture();
            _mainPage.IsTranslationShortcutFocused().Should().BeTrue("Input should be focused after click");
            var textAfterFocus1 = _mainPage.GetTranslationShortcutText();
            Logger.Information("📝 Text after focus (Cycle 1): '{Text}'", textAfterFocus1);
            
            // Step 1.2: Click background (should complete capture and restore)
            _mainPage.CompleteShortcutCaptureByBackground();
            _mainPage.IsTranslationShortcutFocused().Should().BeFalse("Input should lose focus after background click");
            var textAfterBackground1 = _mainPage.GetTranslationShortcutText();
            Logger.Information("📝 Text after background click (Cycle 1): '{Text}'", textAfterBackground1);
            
            // Verify Cycle 1 behavior
            textAfterBackground1.Should().Be(originalShortcut, "Should restore original shortcut after background click");

            // CYCLE 2: Click input → Click background (REPEAT)
            Logger.Information("🔄 CYCLE 2: Starting second focus cycle");
            
            // Step 2.1: Click input again (should start capture mode again)
            _mainPage.StartTranslationShortcutCapture();
            _mainPage.IsTranslationShortcutFocused().Should().BeTrue("Input should be focused after second click");
            var textAfterFocus2 = _mainPage.GetTranslationShortcutText();
            Logger.Information("📝 Text after focus (Cycle 2): '{Text}'", textAfterFocus2);
            
            // Step 2.2: Click background again (should complete capture and restore)
            _mainPage.CompleteShortcutCaptureByBackground();
            _mainPage.IsTranslationShortcutFocused().Should().BeFalse("Input should lose focus after second background click");
            var textAfterBackground2 = _mainPage.GetTranslationShortcutText();
            Logger.Information("📝 Text after background click (Cycle 2): '{Text}'", textAfterBackground2);
            
            // CRITICAL ASSERTION: Cycle 2 should behave exactly like Cycle 1
            textAfterFocus2.Should().BeEmpty("Input should be empty/placeholder during capture mode (Cycle 2)");
            textAfterBackground2.Should().Be(originalShortcut, "Should restore original shortcut after background click (Cycle 2)");
            
            Logger.Information("✅ Focus management cycle test completed");
        }

        [Test]
        [Description("Test focus state consistency across multiple cycles")]
        public void TestMultipleFocusCycles()
        {
            // Arrange
            Logger.Information("🧪 Testing multiple focus cycles for consistency");
            var originalShortcut = _mainPage!.GetTranslationShortcutText();

            // Test 5 cycles to ensure consistency
            for (int cycle = 1; cycle <= 5; cycle++)
            {
                Logger.Information("🔄 CYCLE {Cycle}: Testing focus management", cycle);
                
                // Click input
                _mainPage.StartTranslationShortcutCapture();
                _mainPage.IsTranslationShortcutFocused().Should().BeTrue($"Cycle {cycle}: Input should be focused");
                
                var textDuringCapture = _mainPage.GetTranslationShortcutText();
                Logger.Information("📝 Cycle {Cycle} - Text during capture: '{Text}'", cycle, textDuringCapture);
                
                // Click background
                _mainPage.CompleteShortcutCaptureByBackground();
                _mainPage.IsTranslationShortcutFocused().Should().BeFalse($"Cycle {cycle}: Input should lose focus");
                
                var textAfterBackground = _mainPage.GetTranslationShortcutText();
                Logger.Information("📝 Cycle {Cycle} - Text after background: '{Text}'", cycle, textAfterBackground);
                
                // Verify consistency
                textAfterBackground.Should().Be(originalShortcut, $"Cycle {cycle}: Should restore original shortcut");
                
                // Small delay between cycles
                Thread.Sleep(100);
            }
            
            Logger.Information("✅ Multiple focus cycles test completed");
        }
        #endregion
    }
}
