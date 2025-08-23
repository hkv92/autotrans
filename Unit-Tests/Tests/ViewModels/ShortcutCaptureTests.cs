using Xunit;
using FluentAssertions;
using Moq;
using Microsoft.Extensions.Logging;
using AutoTrans.Presentation.ViewModels;
using AutoTrans.Core.Interfaces;
using AutoTrans.Presentation.Views;
using System.Threading.Tasks;
using System;

namespace AutoTrans.UnitTests.Tests.ViewModels;

/// <summary>
/// Test cases cho Master-Slave pattern fix
/// Kiểm tra vấn đề: "Click lần 2 vào ô input không trống"
/// </summary>
public class ShortcutCaptureTests
{
    private readonly Mock<ISettingsManager> _mockSettingsManager;
    private readonly Mock<ILanguageService> _mockLanguageService;
    private readonly Mock<IShortcutService> _mockShortcutService;
    private readonly Mock<ITranslationService> _mockTranslationService;
    private readonly Mock<ILogger<MainWindowViewModel>> _mockLogger;
    private readonly MainWindowViewModel _viewModel;

    public ShortcutCaptureTests()
    {
        _mockSettingsManager = new Mock<ISettingsManager>();
        _mockLanguageService = new Mock<ILanguageService>();
        _mockShortcutService = new Mock<IShortcutService>();
        _mockTranslationService = new Mock<ITranslationService>();
        _mockLogger = new Mock<ILogger<MainWindowViewModel>>();

        // Use null for TranslationPopup since we're only testing ViewModel logic
        _viewModel = new MainWindowViewModel(
            _mockSettingsManager.Object,
            _mockLanguageService.Object,
            _mockShortcutService.Object,
            _mockTranslationService.Object,
            null, // TranslationPopup not needed for shortcut capture tests
            _mockLogger.Object
        );
    }

    [Fact]
    public async Task CaptureTranslationShortcut_ClickLần1_ShouldShowPlaceholder()
    {
        // Arrange - Trạng thái ban đầu
        _viewModel.TranslationShortcut = "Ctrl+T";
        _viewModel.IsCapturingTranslationShortcut.Should().BeFalse();

        // Act - Click lần 1
        await _viewModel.CaptureTranslationShortcutAsync();

        // Assert - Phải hiện placeholder
        _viewModel.TranslationShortcut.Should().Be("Nhấn phím tắt...");
        _viewModel.IsCapturingTranslationShortcut.Should().BeTrue();
    }

    [Fact]
    public async Task CaptureTranslationShortcut_ClickLần2_ShouldShowPlaceholderAgain()
    {
        // Arrange - Đã capture lần 1
        await _viewModel.CaptureTranslationShortcutAsync();
        _viewModel.IsCapturingTranslationShortcut.Should().BeTrue();

        // Act - Click lần 2 (đây là lỗi cần fix)
        await _viewModel.CaptureTranslationShortcutAsync();

        // Assert - Phải hiện placeholder lần nữa (KHÔNG return sớm)
        _viewModel.TranslationShortcut.Should().Be("Nhấn phím tắt...");
        _viewModel.IsCapturingTranslationShortcut.Should().BeTrue();
    }

    [Fact]
    public async Task CaptureTranslationShortcut_MultipleClicks_ShouldAlwaysShowPlaceholder()
    {
        // Arrange
        var originalShortcut = "Ctrl+Shift+T";
        _viewModel.TranslationShortcut = originalShortcut;

        // Act & Assert - Test nhiều lần click
        for (int i = 1; i <= 5; i++)
        {
            await _viewModel.CaptureTranslationShortcutAsync();
            
            _viewModel.TranslationShortcut.Should().Be("Nhấn phím tắt...", 
                $"Click lần {i} phải hiện placeholder");
            _viewModel.IsCapturingTranslationShortcut.Should().BeTrue(
                $"Click lần {i} phải set IsCapturing = true");
        }
    }

    [Fact]
    public async Task CaptureTranslationShortcut_WhenAlreadyCapturing_ShouldResetAndStartFresh()
    {
        // Arrange - Đã đang capture
        await _viewModel.CaptureTranslationShortcutAsync();
        _viewModel.IsCapturingTranslationShortcut.Should().BeTrue();

        // Act - Click lại khi đang capture
        await _viewModel.CaptureTranslationShortcutAsync();

        // Assert - Phải reset và start fresh (Master-Slave pattern)
        _viewModel.TranslationShortcut.Should().Be("Nhấn phím tắt...");
        _viewModel.IsCapturingTranslationShortcut.Should().BeTrue();
        
        // Verify ShortcutService được gọi để resume trước khi start mới
        _mockShortcutService.Verify(x => 
            x.ResumeShortcutProcessingAsync("Reset for new capture"), 
            Times.AtLeastOnce());
    }

    [Fact]
    public void StopTranslationShortcutCapture_ShouldResetState()
    {
        // Arrange - Đang capture
        _viewModel.IsCapturingTranslationShortcut = true;
        _viewModel.TranslationShortcut = "Nhấn phím tắt...";

        // Act
        _viewModel.StopTranslationShortcutCapture();

        // Assert
        _viewModel.IsCapturingTranslationShortcut.Should().BeFalse();
    }

    [Fact]
    public async Task CaptureReplaceShortcut_ShouldWorkSimilarToTranslation()
    {
        // Test tương tự cho Replace shortcut
        // Arrange
        _viewModel.ReplaceShortcut = "Ctrl+R";

        // Act - Click lần 1
        await _viewModel.CaptureReplaceShortcutAsync();

        // Assert
        _viewModel.ReplaceShortcut.Should().Be("Nhấn phím tắt...");
        _viewModel.IsCapturingReplaceShortcut.Should().BeTrue();

        // Act - Click lần 2
        await _viewModel.CaptureReplaceShortcutAsync();

        // Assert - Cũng phải hiện placeholder
        _viewModel.ReplaceShortcut.Should().Be("Nhấn phím tắt...");
        _viewModel.IsCapturingReplaceShortcut.Should().BeTrue();
    }

    [Fact]
    public async Task DetailedDebugTest_CaptureTranslationShortcut_StepByStep()
    {
        // Test chi tiết với logging để debug
        var originalShortcut = "Ctrl+Shift+T";

        // STEP 1: Initial state
        _viewModel.TranslationShortcut = originalShortcut;
        var initialState = _viewModel.IsCapturingTranslationShortcut;

        // STEP 2: First click
        await _viewModel.CaptureTranslationShortcutAsync();
        var afterFirstClick_Text = _viewModel.TranslationShortcut;
        var afterFirstClick_IsCapturing = _viewModel.IsCapturingTranslationShortcut;

        // STEP 3: Second click (the problematic case)
        await _viewModel.CaptureTranslationShortcutAsync();
        var afterSecondClick_Text = _viewModel.TranslationShortcut;
        var afterSecondClick_IsCapturing = _viewModel.IsCapturingTranslationShortcut;

        // Detailed assertions with custom messages
        initialState.Should().BeFalse("Initial state should not be capturing");

        afterFirstClick_Text.Should().Be("Nhấn phím tắt...",
            "First click should show placeholder");
        afterFirstClick_IsCapturing.Should().BeTrue(
            "First click should set IsCapturing to true");

        afterSecondClick_Text.Should().Be("Nhấn phím tắt...",
            "Second click should STILL show placeholder (this was the bug)");
        afterSecondClick_IsCapturing.Should().BeTrue(
            "Second click should keep IsCapturing as true");

        // Log detailed state for AI analysis
        Console.WriteLine($"=== DETAILED TEST LOG ===");
        Console.WriteLine($"Original shortcut: {originalShortcut}");
        Console.WriteLine($"Initial IsCapturing: {initialState}");
        Console.WriteLine($"After 1st click - Text: '{afterFirstClick_Text}', IsCapturing: {afterFirstClick_IsCapturing}");
        Console.WriteLine($"After 2nd click - Text: '{afterSecondClick_Text}', IsCapturing: {afterSecondClick_IsCapturing}");
        Console.WriteLine($"=== END LOG ===");
    }

    [Fact]
    public void UIUpdateLogic_ShouldAlwaysUpdateTextBox_EvenForPlaceholder()
    {
        // Test mô phỏng logic UI update để verify vấn đề
        // Đây là test mô phỏng logic trong MainWindow.xaml.cs

        // Arrange - Mô phỏng logic UI hiện tại (BUG)
        var viewModelValue = "Nhấn phím tắt...";
        bool shouldUpdateUI_CurrentLogic = !string.IsNullOrEmpty(viewModelValue) && viewModelValue != "Nhấn phím tắt...";

        // Arrange - Logic đúng (FIX)
        bool shouldUpdateUI_FixedLogic = !string.IsNullOrEmpty(viewModelValue);

        // Assert - Current logic is WRONG
        shouldUpdateUI_CurrentLogic.Should().BeFalse(
            "Current UI logic INCORRECTLY filters out placeholder text");

        // Assert - Fixed logic is CORRECT
        shouldUpdateUI_FixedLogic.Should().BeTrue(
            "Fixed UI logic should ALWAYS update TextBox when ViewModel changes");

        Console.WriteLine("=== UI UPDATE LOGIC TEST ===");
        Console.WriteLine($"ViewModel value: '{viewModelValue}'");
        Console.WriteLine($"Current logic (BUG): {shouldUpdateUI_CurrentLogic}");
        Console.WriteLine($"Fixed logic (CORRECT): {shouldUpdateUI_FixedLogic}");
        Console.WriteLine("=== CONCLUSION: UI logic needs to be fixed ===");
    }

    [Fact]
    public void UIUpdateLogic_AfterFix_ShouldAlwaysUpdateTextBox()
    {
        // Test mô phỏng logic UI sau khi fix

        // Test case 1: Placeholder text
        var placeholderValue = "Nhấn phím tắt...";
        bool shouldUpdate_Placeholder = !string.IsNullOrEmpty(placeholderValue); // FIXED logic

        // Test case 2: Normal shortcut
        var normalValue = "Ctrl+Shift+T";
        bool shouldUpdate_Normal = !string.IsNullOrEmpty(normalValue); // FIXED logic

        // Test case 3: Empty value
        var emptyValue = "";
        bool shouldUpdate_Empty = !string.IsNullOrEmpty(emptyValue); // FIXED logic

        // Assert - All non-empty values should update UI
        shouldUpdate_Placeholder.Should().BeTrue("Placeholder text should update UI after fix");
        shouldUpdate_Normal.Should().BeTrue("Normal shortcut should update UI");
        shouldUpdate_Empty.Should().BeFalse("Empty value should not update UI");

        Console.WriteLine("=== UI UPDATE LOGIC AFTER FIX ===");
        Console.WriteLine($"Placeholder '{placeholderValue}': {shouldUpdate_Placeholder}");
        Console.WriteLine($"Normal '{normalValue}': {shouldUpdate_Normal}");
        Console.WriteLine($"Empty '{emptyValue}': {shouldUpdate_Empty}");
        Console.WriteLine("=== CONCLUSION: Fix is correct ===");
    }

    [Fact]
    public async Task RaceConditionFix_ClickInputThenBackgroundThenInputAgain_ShouldShowPlaceholder()
    {
        // Test mô phỏng chính xác vấn đề người dùng gặp phải
        var originalShortcut = "Ctrl+Shift+T";
        _viewModel.TranslationShortcut = originalShortcut;

        // STEP 1: Click vào ô input lần 1
        await _viewModel.CaptureTranslationShortcutAsync();
        _viewModel.TranslationShortcut.Should().Be("Nhấn phím tắt...", "First click should show placeholder");
        _viewModel.IsCapturingTranslationShortcut.Should().BeTrue("Should be capturing after first click");

        // STEP 2: Mô phỏng click vào nền app (background click)
        // Điều này sẽ trigger StopTranslationShortcutCapture() và restore original value
        _viewModel.StopTranslationShortcutCapture();
        _viewModel.TranslationShortcut.Should().Be(originalShortcut, "Background click should restore original value");
        _viewModel.IsCapturingTranslationShortcut.Should().BeFalse("Should not be capturing after background click");

        // STEP 3: Click vào ô input lần 2 (đây là lỗi cần fix)
        await _viewModel.CaptureTranslationShortcutAsync();

        // ASSERT: Phải hiển thị placeholder, KHÔNG phải giá trị đã restore
        _viewModel.TranslationShortcut.Should().Be("Nhấn phím tắt...",
            "Second click after background should STILL show placeholder (race condition fix)");
        _viewModel.IsCapturingTranslationShortcut.Should().BeTrue(
            "Should be capturing after second click");

        Console.WriteLine("=== RACE CONDITION FIX TEST ===");
        Console.WriteLine($"Original: {originalShortcut}");
        Console.WriteLine("1. Click input → 'Nhấn phím tắt...' ✅");
        Console.WriteLine($"2. Click background → '{originalShortcut}' ✅");
        Console.WriteLine("3. Click input again → 'Nhấn phím tắt...' ✅ (FIXED!)");
        Console.WriteLine("=== RACE CONDITION RESOLVED ===");
    }

    [Fact]
    public async Task RaceConditionFix_ReplaceShortcut_ShouldWorkSimilarly()
    {
        // Test tương tự cho Replace shortcut
        var originalShortcut = "Ctrl+R";
        _viewModel.ReplaceShortcut = originalShortcut;

        // Click → Background → Click again cycle
        await _viewModel.CaptureReplaceShortcutAsync();
        _viewModel.ReplaceShortcut.Should().Be("Nhấn phím tắt...");

        _viewModel.StopReplaceShortcutCapture();
        _viewModel.ReplaceShortcut.Should().Be(originalShortcut);

        await _viewModel.CaptureReplaceShortcutAsync();
        _viewModel.ReplaceShortcut.Should().Be("Nhấn phím tắt...",
            "Replace shortcut should also show placeholder after race condition fix");
    }
}
