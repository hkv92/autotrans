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
    private readonly HardwareIdService _hardwareIdService;
    private readonly DispatcherTimer _timer;
    public string UserEmail { get; private set; } = string.Empty;
    public bool ShouldOpenActivationDialog { get; private set; }
    public bool IsReactivation { get; private set; } // Flag để phân biệt new activation vs reactivation

    public TrialStatusDialog(
        ILogger<TrialStatusDialog> logger,
        TrialManager trialManager,
        GoogleSheetsService sheetsService,
        HardwareIdService hardwareIdService)
    {
        InitializeComponent();
        _logger = logger;
        _trialManager = trialManager;
        _sheetsService = sheetsService;
        _hardwareIdService = hardwareIdService;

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
            
            // Kiểm tra email + hardware ID
            var hardwareId = _hardwareIdService.GetHardwareId();
            var (emailExists, hardwareMatch, existingKey, status) = 
                await _sheetsService.CheckEmailAndHardwareAsync(email, hardwareId);
            
            if (emailExists)
            {
                if (hardwareMatch)
                {
                    // ✅ TRƯỜNG HỢP 1: Email + Hardware ID MATCH (Reinstall cùng máy)
                    _logger.LogInformation("✅ DIALOG: Email+Hardware MATCH - Email: {Email}, Status: {Status}", 
                        email, status);
                    
                    MessageBox.Show(
                        $"Email {email} đã được đăng ký trên máy này!\n\n" +
                        "Bạn có thể đã:\n" +
                        "• Xóa app và cài lại\n" +
                        "• Format Windows\n\n" +
                        "Tiếp theo:\n" +
                        "→ Nhập key cũ để kích hoạt lại PRO\n" +
                        "→ Nếu quên key, liên hệ: 0376838024",
                        "Kích hoạt lại PRO",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    
                    // Mở ActivationDialog ở chế độ REACTIVATION
                    UserEmail = email;
                    ShouldOpenActivationDialog = true;
                    IsReactivation = true; // Flag reactivation mode
                    DialogResult = true;
                    Close();
                    return;
                }
                else
                {
                    // ❌ TRƯỜNG HỢP 2: Email MATCH nhưng Hardware ID KHÁC (Máy mới)
                    _logger.LogWarning("⚠️ DIALOG: Email EXISTS but Hardware MISMATCH - Email: {Email}", email);
                    
                    var result = MessageBox.Show(
                        $"Email {email} đang được kích hoạt trên máy khác!\n\n" +
                        "Hệ thống chỉ cho phép 1 email kích hoạt trên 1 máy.\n\n" +
                        "Nếu bạn đã thay máy tính, liên hệ nhà cung cấp:\n" +
                        "📞 SĐT/Zalo: 0376838024\n\n" +
                        "Admin sẽ hỗ trợ chuyển license sang máy mới.\n\n" +
                        "Bạn có muốn copy số điện thoại không?",
                        "Email đã đăng ký trên máy khác",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);
                    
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
            }

            // ✅ TRƯỜNG HỢP 3: Email mới (chưa đăng ký)
            _logger.LogInformation("📞 DIALOG: New email - Opening ActivationDialog: {Email}", email);

            UserEmail = email;
            ShouldOpenActivationDialog = true;
            IsReactivation = false; // New activation mode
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
