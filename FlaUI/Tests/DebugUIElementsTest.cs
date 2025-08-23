using AutoTrans.UITests.Framework;
using AutoTrans.UITests.PageObjects;
using FluentAssertions;
using NUnit.Framework;

namespace AutoTrans.UITests.Tests
{
    /// <summary>
    /// Debug test to discover UI elements in AutoTrans
    /// </summary>
    [TestFixture]
    [Category("Debug")]
    public class DebugUIElementsTest : BaseUITest
    {
        [Test]
        [Description("Debug: Discover all UI elements")]
        public void TestDebugDiscoverAllElements()
        {
            // Arrange
            Logger.Information("🔍 DEBUG: Discovering all UI elements in AutoTrans");
            
            // Act & Assert
            MainWindow.Should().NotBeNull("Main window should be available");
            
            Logger.Information("📋 MAIN WINDOW INFO:");
            Logger.Information("   Title: {Title}", MainWindow!.Title);
            Logger.Information("   Name: {Name}", MainWindow.Name);
            Logger.Information("   AutomationId: {AutomationId}", MainWindow.AutomationId);
            Logger.Information("   ClassName: {ClassName}", MainWindow.ClassName);
            
            // Find ALL buttons
            Logger.Information("🔘 ALL BUTTONS:");
            var allButtons = MainWindow.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button));
            foreach (var button in allButtons)
            {
                Logger.Information("   Button: Name='{Name}', AutomationId='{AutomationId}', ClassName='{ClassName}'",
                    button.Name, button.AutomationId, button.ClassName);
            }

            // Find ALL textboxes
            Logger.Information("📝 ALL TEXTBOXES:");
            var allTextBoxes = MainWindow.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Edit));
            foreach (var textBox in allTextBoxes)
            {
                Logger.Information("   TextBox: Name='{Name}', AutomationId='{AutomationId}', ClassName='{ClassName}'",
                    textBox.Name, textBox.AutomationId, textBox.ClassName);
            }

            // Find ALL labels/text elements
            Logger.Information("🏷️ ALL LABELS/TEXT:");
            var allLabels = MainWindow.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Text));
            foreach (var label in allLabels)
            {
                Logger.Information("   Label: Name='{Name}', AutomationId='{AutomationId}', ClassName='{ClassName}'",
                    label.Name, label.AutomationId, label.ClassName);
            }
            
            // Find ALL other controls
            Logger.Information("🎛️ ALL OTHER CONTROLS:");
            var allControls = MainWindow.FindAllDescendants();
            var controlTypes = allControls.Select(c => c.ControlType).Distinct().ToList();
            foreach (var controlType in controlTypes)
            {
                var count = allControls.Count(c => c.ControlType == controlType);
                Logger.Information("   ControlType: {ControlType} (Count: {Count})", controlType, count);
            }
            
            // Take a screenshot for manual inspection
            TakeScreenshot("DEBUG_AllElements");
            
            Logger.Information("✅ DEBUG: Element discovery completed. Check logs and screenshot.");
        }
    }
}
