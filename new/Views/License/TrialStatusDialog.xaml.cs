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
    private readonly LicenseService _licenseService;
    private readonly DispatcherTimer _timer;
    public string UserEmail { get; private set; } = string.Empty;
    public bool ShouldOpenActivationDialog { get; private set; }
    public bool IsReactivation { get; private set; } // Flag để phân biệt new activation vs reactivation

    public TrialStatusDialog(
        ILogger<TrialStatusDialog> logger,
        TrialManager trialManager,
        GoogleSheetsService sheetsService,
        HardwareIdService hardwareIdService,
        LicenseService licenseService)
    {
        InitializeComponent();
        _logger = logger;
        _trialManager = trialManager;
        _sheetsService = sheetsService;
        _hardwareIdService = hardwareIdService;
        _licenseService = licenseService;

        // Timer để update thời gian còn lại
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += Timer_Tick;
        _timer.Start();

        Loaded += OnLoaded;
        Closing += OnClosing;
        
        // Disable nút đăng ký ban đầu
        RegisterProButton.IsEnabled = false;
        
        // Lắng nghe sự kiện thay đổi email
        EmailTextBox.TextChanged += EmailTextBox_TextChanged;
    }
    
    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Clear activation in progress flag khi dialog đóng
        MainWindow.IsActivationInProgress = false;
        _logger.LogInformation("🔓 TRIAL STATUS: Dialog closing - Cleared IsActivationInProgress flag");
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Set flag để prevent MainWindow shutdown trong lúc registration
        MainWindow.IsActivationInProgress = true;
        _logger.LogInformation("🔒 TRIAL STATUS: Dialog loaded - Set IsActivationInProgress flag");
        
        UpdateRemainingTime();
        _logger.LogInformation("📋 DIALOG: Trial Status dialog opened");
        
        // Email textbox ready
    }
    
    private void ShowEmailHint(string message, string color)
    {
        EmailHintText.Text = message;
        EmailHintText.Foreground = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color));
    }
    
    private void ResetEmailHint()
    {
        EmailHintText.Text = "Chỉ nhận Gmail và Hotmail";
        EmailHintText.Foreground = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#999999"));
    }

    private void EmailTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        // Reset hint về default khi user đang nhập
        ResetEmailHint();
        
        ValidateEmailAndUpdateButton();
    }

    private void Header_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        // Allow dragging the dialog by clicking on header
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
        {
            this.DragMove();
        }
    }
    
    private void ValidateEmailAndUpdateButton()
    {
        var email = EmailTextBox.Text.Trim();
        
        if (string.IsNullOrEmpty(email))
        {
            RegisterProButton.IsEnabled = false;
            return;
        }
        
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
                var seconds = remaining.Seconds;
                RemainingTimeText.Text = $"Còn lại: {hours} giờ {minutes} phút {seconds} giây";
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
            
            // Get email (already validated by EmailTextBox_TextChanged)
            var email = EmailTextBox.Text.Trim().ToLower();

            _logger.LogInformation("📞 DIALOG: Checking if email already registered: {Email}", email);
            
            // Kiểm tra email + hardware ID
            var hardwareId = _hardwareIdService.GetHardwareId();
            var (emailExists, hardwareMatch, existingKey, status) = 
                await _sheetsService.CheckEmailAndHardwareAsync(email, hardwareId);
            
            _logger.LogInformation("🔍 DIALOG: Check result - EmailExists: {EmailExists}, HardwareMatch: {HardwareMatch}, Status: {Status}", 
                emailExists, hardwareMatch, status ?? "NULL");
            
            bool shouldOverwrite = false; // Flag để quyết định ghi đè hay tạo mới
            
            if (emailExists)
            {
                if (hardwareMatch)
                {
                    // ✅ TRƯỜNG HỢP 1: Email + Hardware ID MATCH
                    // Check Status: Pending/Trial/Pro = ghi đè hoặc re-activation
                    _logger.LogInformation("📋 DIALOG: Email + Hardware MATCH - Status: {Status}", status ?? "NULL");
                    
                    if (status?.Equals("Pro", StringComparison.OrdinalIgnoreCase) == true ||
                        status?.Equals("Activated", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        // Status = Activated → Re-activation mode
                        _logger.LogInformation("✅ DIALOG: Email Activated + Hardware MATCH - Re-activation mode");
                        ShowEmailHint("Email đã đăng ký. Nhập key để kích hoạt lại.", "#4CAF50");
                        
                        UserEmail = email;
                        ShouldOpenActivationDialog = true;
                        IsReactivation = true;
                        DialogResult = true;
                        Close();
                        return;
                    }
                    else
                    {
                        // Status = Pending/Trial → GHI ĐÈ row cũ
                        _logger.LogInformation("🔄 DIALOG: Email Pending + Hardware MATCH - Will overwrite existing request");
                        shouldOverwrite = true;
                    }
                }
                else
                {
                    // ❌ TRƯỜNG HỢP 2: Email MATCH nhưng Hardware ID KHÁC
                    _logger.LogInformation("⚠️ DIALOG: Email MATCH but Hardware MISMATCH - Status: {Status}", status ?? "NULL");
                    
                    // Check Status: Pro/Activated = block, Pending/Trial = ghi đè
                    if (status?.Equals("Pro", StringComparison.OrdinalIgnoreCase) == true ||
                        status?.Equals("Activated", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        // Status = Activated → Block
                        _logger.LogWarning("⚠️ DIALOG: Email Activated + Hardware MISMATCH - Blocking");
                        ShowEmailHint("Email đã đăng ký, nhập email mới hoặc liên hệ Phone/Zalo: 0376838024", "#F44336");
                        
                        RegisterProButton.IsEnabled = true;
                        return;
                    }
                    else
                    {
                        // Status = Pending/Trial + Hardware khác → GHI ĐÈ ROW CŨ (update hardware ID)
                        _logger.LogInformation("🔄 DIALOG: Email Pending + Hardware MISMATCH - Will overwrite with new hardware");
                        shouldOverwrite = true;
                    }
                }
            }

            // ✅ TẠO KEY
            _logger.LogInformation("🔑 HARDWARE ID: {HardwareId}", hardwareId);
            
            var generatedKey = _licenseService.GenerateKey(email, hardwareId);
            var keyCreatedTime = DateTime.Now;
            var keyValidDuration = TimeSpan.FromMinutes(10);
            var expiryTime = keyCreatedTime.Add(keyValidDuration);
            
            _logger.LogInformation("🔑 KEY GENERATED: {Key}, Expiry: {ExpiryTime}", generatedKey, expiryTime);
            
            _logger.LogInformation("📝 DIALOG: Writing to Sheets - ShouldOverwrite: {ShouldOverwrite}", shouldOverwrite);
            
            // GHI VÀO GOOGLE SHEETS (ghi đè hoặc tạo mới)
            _ = Task.Run(async () =>
            {
                try
                {
                    if (shouldOverwrite)
                    {
                        // GHI ĐÈ row cũ
                        _logger.LogInformation("🔄 DIALOG: Calling UpdatePendingActivationRequestAsync - Email: {Email}, Key: {Key}", email, generatedKey);
                        await _sheetsService.UpdatePendingActivationRequestAsync(email, hardwareId, generatedKey, expiryTime);
                        _logger.LogInformation("✅ DIALOG: Overwritten existing request in Sheets");
                    }
                    else
                    {
                        // TẠO ROW MỚI
                        _logger.LogInformation("🆕 DIALOG: Calling WriteActivationRequestAsync - Email: {Email}, Key: {Key}", email, generatedKey);
                        await _sheetsService.WriteActivationRequestAsync(email, hardwareId, generatedKey, expiryTime);
                        _logger.LogInformation("✅ DIALOG: Created new row in Sheets");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ DIALOG: Failed to write to Sheets");
                }
            });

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
