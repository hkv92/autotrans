using System;
using System.Windows;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Views.License;

/// <summary>
/// Dialog hiển thị lỗi nghiêm trọng - App không thể tiếp tục
/// </summary>
public partial class FatalErrorDialog : Window
{
    private readonly ILogger<FatalErrorDialog> _logger;

    public FatalErrorDialog(
        ILogger<FatalErrorDialog> logger,
        string errorMessage,
        string? technicalDetails = null)
    {
        InitializeComponent();
        
        _logger = logger;

        // Set error message
        ErrorMessageText.Text = errorMessage;

        // Set technical details if provided
        if (!string.IsNullOrEmpty(technicalDetails))
        {
            TechnicalDetailsText.Text = technicalDetails;
        }

        _logger.LogError("❌ FATAL ERROR DIALOG: Shown - {Message}", errorMessage);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        _logger.LogInformation("🚪 FATAL ERROR DIALOG: User clicked Close - App will exit");
        DialogResult = false;
        Close();
    }

    private void Header_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        // Allow dragging the dialog by clicking on header
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
        {
            this.DragMove();
        }
    }
}
