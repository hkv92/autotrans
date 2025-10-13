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
    private readonly GoogleSheetsService _sheetsService;
    private readonly DispatcherTimer _timer;
    public string UserEmail { get; private set; } = string.Empty;
    public bool ShouldOpenActivationDialog { get; private set; }

    public TrialStatusDialog(
        ILogger<TrialStatusDialog> logger,
        TrialManager trialManager,
        GoogleSheetsService sheetsService)
    {
        InitializeComponent();
        _logger = logger;
        _trialManager = trialManager;
        _sheetsService = sheetsService;

        // Timer để update thời gian còn lại
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += Timer_Tick;
        _timer.Start();

        Loaded += OnLoaded;
        
        // Disable nút đăng ký ban đầu
        RegisterProButton.IsEnabled = false;
        
        // Lắng nghe sự kiện thay đổi email
        EmailTextBox.TextChanged += EmailTextBox_TextChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateRemainingTime();
        _logger.LogInformation("📋 DIALOG: Trial Status dialog opened");
        
        // Set placeholder cho email
        if (string.IsNullOrEmpty(EmailTextBox.Text))
        {
            EmailTextBox.Foreground = System.Windows.Media.Brushes.Gray;
        }
    }
    
    private void EmailTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        ValidateEmailAndUpdateButton();
    }
    
    private void ValidateEmailAndUpdateButton()
    {
        var email = EmailTextBox.Text.Trim();
        
        if (string.IsNullOrEmpty(email))
        {
            RegisterProButton.IsEnabled = false;
            EmailTextBox.Foreground = System.Windows.Media.Brushes.Gray;
            return;
        }
        
        EmailTextBox.Foreground = System.Windows.Media.Brushes.Black;
        
        // Kiểm tra định dạng email hợp lệ
        if (IsValidEmailFormat(email))
        {
            RegisterProButton.IsEnabled = true;
        }
        else
        {
            RegisterProButton.IsEnabled = false;
        }
    }
    
    private bool IsValidEmailFormat(string email)
    {
        if (string.IsNullOrEmpty(email))
            return false;
            
        // Chỉ chấp nhận @gmail.com hoặc @hotmail.com
        email = email.ToLower();
        
        if (!email.EndsWith("@gmail.com") && !email.EndsWith("@hotmail.com"))
            return false;
        
        // Kiểm tra định dạng email cơ bản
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

    private async void RegisterProButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // Disable nút để tránh double click
            RegisterProButton.IsEnabled = false;
            
            // Validate email
            var email = EmailTextBox.Text.Trim().ToLower();
            
            if (!IsValidEmailFormat(email))
            {
                MessageBox.Show(
                    "Email không hợp lệ!\n\n" +
                    "Chỉ chấp nhận:\n" +
                    "• Gmail: xxxx@gmail.com\n" +
                    "• Hotmail: xxxx@hotmail.com",
                    "Email không hợp lệ",
                    MessageBoxButton.OK, 
                    MessageBoxImage.Warning);
                EmailTextBox.Focus();
                RegisterProButton.IsEnabled = true;
                return;
            }

            _logger.LogInformation("📞 DIALOG: Checking if email already registered: {Email}", email);
            
            // Kiểm tra email đã đăng ký chưa
            var isRegistered = await _sheetsService.CheckEmailExistsAsync(email);
            
            if (isRegistered)
            {
                _logger.LogWarning("⚠️ DIALOG: Email already registered: {Email}", email);
                
                var result = MessageBox.Show(
                    $"Email {email} đã được đăng ký trước đó!\n\n" +
                    "Bạn có thể đã:\n" +
                    "• Mất key kích hoạt\n" +
                    "• Cài lại Windows/máy mới\n" +
                    "• Cần lấy lại key\n\n" +
                    "Liên hệ nhà cung cấp để lấy lại key:\n" +
                    "📞 SĐT/Zalo: 0376838024\n\n" +
                    "Bạn có muốn copy số điện thoại không?",
                    "Email đã đăng ký",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                
                if (result == MessageBoxResult.Yes)
                {
                    Clipboard.SetText("0376838024");
                    MessageBox.Show(
                        "✅ Đã copy số điện thoại!\n\n0376838024",
                        "Thành công",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                
                RegisterProButton.IsEnabled = true;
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
            RegisterProButton.IsEnabled = true;
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        _logger.LogInformation("❌ DIALOG: User closed Trial Status dialog");
        DialogResult = false;
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        base.OnClosed(e);
    }
}
