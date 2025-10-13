using System;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.Logging;
using AutoTrans.Services.License;

namespace AutoTrans.Views.License;

public partial class TrialStatusDialog : Window
{
    private readonly ILogger<TrialStatusDialog> _logger;
    private readonly TrialManager _trialManager;
    private readonly DispatcherTimer _timer;
    public string UserEmail { get; private set; } = string.Empty;
    public bool ShouldOpenActivationDialog { get; private set; }

    public TrialStatusDialog(
        ILogger<TrialStatusDialog> logger,
        TrialManager trialManager)
    {
        InitializeComponent();
        _logger = logger;
        _trialManager = trialManager;

        // Timer để update thời gian còn lại
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += Timer_Tick;
        _timer.Start();

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateRemainingTime();
        _logger.LogInformation("📋 DIALOG: Trial Status dialog opened");
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        UpdateRemainingTime();
    }

    private void UpdateRemainingTime()
    {
        try
        {
            var remaining = _trialManager.GetRemainingTime();
            
            if (remaining.TotalSeconds <= 0)
            {
                RemainingTimeText.Text = "Đã hết hạn";
                RemainingTimeText.Foreground = System.Windows.Media.Brushes.Red;
            }
            else
            {
                var hours = (int)remaining.TotalHours;
                var minutes = remaining.Minutes;
                RemainingTimeText.Text = $"Còn lại: {hours} giờ {minutes} phút";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ DIALOG: Failed to update remaining time");
        }
    }

    private void RegisterProButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // Validate email
            var email = EmailTextBox.Text.Trim();
            if (string.IsNullOrEmpty(email))
            {
                MessageBox.Show("Vui lòng nhập email của bạn", "Thông báo",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                EmailTextBox.Focus();
                return;
            }

            if (!IsValidEmail(email))
            {
                MessageBox.Show("Email không hợp lệ. Vui lòng kiểm tra lại.", "Thông báo",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                EmailTextBox.Focus();
                return;
            }

            _logger.LogInformation("📞 DIALOG: User clicked Register PRO - Email: {Email}", email);

            UserEmail = email;
            ShouldOpenActivationDialog = true;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ DIALOG: Error in RegisterProButton_Click");
            MessageBox.Show("Có lỗi xảy ra. Vui lòng thử lại.", "Lỗi",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        _logger.LogInformation("❌ DIALOG: User closed Trial Status dialog");
        DialogResult = false;
        Close();
    }

    private bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        base.OnClosed(e);
    }
}
