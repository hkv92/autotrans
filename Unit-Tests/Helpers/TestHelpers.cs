using Moq;
using Microsoft.Extensions.Logging;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using AutoTrans.Presentation.ViewModels;
using AutoTrans.Presentation.Views;
using FluentAssertions;
using System.Threading.Tasks;
using System.Threading;

namespace AutoTrans.UnitTests.Helpers;

/// <summary>
/// Helper methods để tạo test objects và mock services
/// </summary>
public static class TestHelpers
{
    /// <summary>
    /// Tạo MainWindowViewModel với mock services
    /// </summary>
    public static MainWindowViewModel CreateTestViewModel(
        Mock<ISettingsManager>? settingsManager = null,
        Mock<ILanguageService>? languageService = null,
        Mock<IShortcutService>? shortcutService = null,
        Mock<ITranslationService>? translationService = null,
        Mock<ILogger<MainWindowViewModel>>? logger = null)
    {
        var mockSettings = settingsManager ?? new Mock<ISettingsManager>();
        var mockLanguage = languageService ?? new Mock<ILanguageService>();
        var mockShortcut = shortcutService ?? new Mock<IShortcutService>();
        var mockTranslation = translationService ?? new Mock<ITranslationService>();
        var mockLogger = logger ?? new Mock<ILogger<MainWindowViewModel>>();

        return new MainWindowViewModel(
            mockSettings.Object,
            mockLanguage.Object,
            mockShortcut.Object,
            mockTranslation.Object,
            null, // TranslationPopup not needed for unit tests
            mockLogger.Object
        );
    }

    /// <summary>
    /// Setup mock SettingsManager với default values
    /// </summary>
    public static Mock<ISettingsManager> CreateMockSettingsManager()
    {
        var mock = new Mock<ISettingsManager>();
        
        // Setup default return values for ISettingsManager
        mock.Setup(x => x.GetLanguages()).Returns(("vi", "en"));
        mock.Setup(x => x.GetSettingsAsync()).ReturnsAsync(new UserSettings
        {
            TranslationShortcut = "Ctrl+Shift+T",
            ReplaceShortcut = "Ctrl+Shift+R",
            Language1 = "vi",
            Language2 = "en"
        });
        
        return mock;
    }

    /// <summary>
    /// Setup mock ShortcutService
    /// </summary>
    public static Mock<IShortcutService> CreateMockShortcutService()
    {
        var mock = new Mock<IShortcutService>();
        
        // Setup async methods to return completed tasks
        mock.Setup(x => x.PauseShortcutProcessingAsync(It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        mock.Setup(x => x.ResumeShortcutProcessingAsync(It.IsAny<string>()))
            .Returns(Task.CompletedTask);
            
        return mock;
    }

    /// <summary>
    /// Setup mock TranslationService
    /// </summary>
    public static Mock<ITranslationService> CreateMockTranslationService()
    {
        var mock = new Mock<ITranslationService>();

        // Setup default translation - fix method signature
        mock.Setup(x => x.TranslateAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TranslationResult
            {
                OriginalText = "Original text",
                TranslatedText = "Translated text",
                SourceLanguage = "en",
                TargetLanguage = "vi",
                IsSuccess = true
            });

        return mock;
    }

    /// <summary>
    /// Verify rằng ViewModel state đã được reset đúng cách
    /// </summary>
    public static void VerifyViewModelStateReset(MainWindowViewModel viewModel)
    {
        // Verify capture states
        viewModel.IsCapturingTranslationShortcut.Should().BeFalse();
        viewModel.IsCapturingReplaceShortcut.Should().BeFalse();
        
        // Verify không còn placeholder text
        viewModel.TranslationShortcut.Should().NotBe("Nhấn phím tắt...");
        viewModel.ReplaceShortcut.Should().NotBe("Nhấn phím tắt...");
    }

    /// <summary>
    /// Verify rằng ViewModel đang trong capture mode
    /// </summary>
    public static void VerifyViewModelInCaptureMode(MainWindowViewModel viewModel, bool isTranslation = true)
    {
        if (isTranslation)
        {
            viewModel.IsCapturingTranslationShortcut.Should().BeTrue();
            viewModel.TranslationShortcut.Should().Be("Nhấn phím tắt...");
        }
        else
        {
            viewModel.IsCapturingReplaceShortcut.Should().BeTrue();
            viewModel.ReplaceShortcut.Should().Be("Nhấn phím tắt...");
        }
    }

    /// <summary>
    /// Test data cho shortcut combinations
    /// </summary>
    public static class TestData
    {
        public static readonly string[] ValidShortcuts = 
        {
            "Ctrl+T",
            "Ctrl+Shift+T", 
            "Ctrl+Alt+T",
            "Ctrl+Shift+Alt+T",
            "F1",
            "Shift+F1"
        };

        public static readonly string[] InvalidShortcuts =
        {
            "",
            " ",
            "InvalidKey",
            "Ctrl+",
            "+T"
        };

        public static readonly string PlaceholderText = "Nhấn phím tắt...";
    }
}
