using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.Logging;
using AutoTrans.Services.License;

namespace AutoTrans.Views.License;

public partial class TrialExpiredDialog : Window
{
    private readonly ILogger<TrialExpiredDialog> _logger;
    private readonly HardwareIdService _hardwareIdService;
    private readonly LicenseService? _licenseService; // Keep for GenerateKey only
    private readonly GoogleSheetsService _sheetsService;
    
    public string UserEmail { get; private set; } = string.Empty;
    public bool ActivatedSuccessfully { get; private set; }

    public TrialExpiredDialog(
        ILogger<TrialExpiredDialog> logger,
        HardwareIdService hardwareIdService,
        LicenseService? licenseService, // Keep for GenerateKey
        GoogleSheetsService sheetsService,
        TrialManager? trialManager) // Not used anymore
    {
        InitializeComponent();
        
        _logger = logger;
        _hardwareIdService = hardwareIdService;
        _licenseService = licenseService; // Keep for GenerateKey only
        _sheetsService = sheetsService;

        _logger.LogInformation("⚠️ TRIAL EXPIRED: Dialog opened - Trial has expired");
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        _logger.LogInformation("❌ TRIAL EXPIRED: User clicked Close button - App will exit");
        
        // Set DialogResult = false → App.xaml.cs will call Shutdown()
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

    private void EmailTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        // Reset hint về default khi user đang nhập
        ResetEmailHint();
        
        // Enable/disable RegisterProButton based on email validity
        var email = EmailTextBox.Text.Trim();
        
        if (string.IsNullOrEmpty(email))
        {
            RegisterProButton.IsEnabled = false;
            return;
        }
        
        // Check email format
        if (IsValidEmailFormat(email))
        {
            RegisterProButton.IsEnabled = true;
        }
        else
        {
            RegisterProButton.IsEnabled = false;
        }
    }

    private async void RegisterProButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // Get email (already validated by EmailTextBox_TextChanged)
            var email = EmailTextBox.Text.Trim();

            _logger.LogInformation("📞 TRIAL EXPIRED: User clicked Register PRO - Email: {Email}", email);

            UserEmail = email;
            
            var hardwareId = _hardwareIdService.GetHardwareId();
            _logger.LogInformation("🔑 HARDWARE ID: {HardwareId}", hardwareId);
            
            // ✅ CHECK EMAIL TRONG SHEETS TRƯỚC
            _logger.LogInformation("🔍 TRIAL EXPIRED: Checking email in Sheets - Email: {Email}, HW: {HardwareId}", email, hardwareId);
            var (emailExists, hardwareMatch, existingKey, status) = 
                await _sheetsService.CheckEmailAndHardwareAsync(email, hardwareId);
            
            _logger.LogInformation("🔍 TRIAL EXPIRED: Check result - EmailExists: {EmailExists}, HardwareMatch: {HardwareMatch}, Status: {Status}", 
                emailExists, hardwareMatch, status ?? "NULL");
            
            bool isNewRegistration = false;
            string keyToUse = existingKey ?? "";
            
            if (!emailExists)
            {
                // ✅ CASE 1: EMAIL MỚI - Tạo key + Ghi Sheets
                _logger.LogInformation("🆕 TRIAL EXPIRED: New email - Creating key and writing to Sheets");
                isNewRegistration = true;
                
                // Tạo key mới
                keyToUse = _licenseService.GenerateKey(email, hardwareId);
                var keyCreatedTime = DateTime.Now;
                var keyValidDuration = TimeSpan.FromMinutes(10);
                var expiryTime = keyCreatedTime.Add(keyValidDuration);
                
                _logger.LogInformation("🔑 KEY GENERATED: {Key}, Expiry: {ExpiryTime}", keyToUse, expiryTime);
                
                // Ghi vào Sheets (đồng bộ, cần đợi)
                await _sheetsService.WriteActivationRequestAsync(email, hardwareId, keyToUse, expiryTime);
                _logger.LogInformation("✅ TRIAL EXPIRED: New registration written to Sheets");
            }
            else if (hardwareMatch)
            {
                // ✅ CASE 2: EMAIL CŨ + HARDWARE TRÙNG
                // Check Status: Pending/Trial = cho đăng ký lại, Pro = thông báo re-activation
                if (status?.Equals("Pro", StringComparison.OrdinalIgnoreCase) == true)
                {
                    // Status = Pro → Re-activation mode
                    _logger.LogInformation("🔄 TRIAL EXPIRED: Email Pro + Hardware match - Re-activation mode");
                    isNewRegistration = false;
                    ShowEmailHint("Email đã đăng ký. Nhập key để kích hoạt lại.", "#4CAF50");
                }
                else
                {
                    // Status = Pending/Trial → GHI ĐÈ row cũ (không tạo row mới)
                    _logger.LogInformation("🔄 TRIAL EXPIRED: Email Pending + Hardware match - Overwriting existing request");
                    isNewRegistration = true;
                    
                    // Tạo key mới
                    keyToUse = _licenseService.GenerateKey(email, hardwareId);
                    var keyCreatedTime = DateTime.UtcNow;
                    var keyValidDuration = TimeSpan.FromMinutes(10);
                    var expiryTime = keyCreatedTime.Add(keyValidDuration);
                    
                    _logger.LogInformation("🔑 KEY GENERATED: {Key}, Expiry: {ExpiryTime}", keyToUse, expiryTime);
                    // GHI ĐÈ row cũ thay vì tạo mới
                    await _sheetsService.UpdatePendingActivationRequestAsync(email, hardwareId, keyToUse, expiryTime);
                }
            }
            else
            {
                // ❌ CASE 3: EMAIL CŨ + HARDWARE KHÁC
                // Check Status: Pro = block, Pending/Trial = cho đăng ký lại như email mới
                if (status?.Equals("Pro", StringComparison.OrdinalIgnoreCase) == true)
                {
                    // Status = Pro → Block
                    _logger.LogWarning("🚫 TRIAL EXPIRED: Email Pro + Hardware mismatch - Blocking");
                    ShowEmailHint("Email đã đăng ký, nhập email mới hoặc liên hệ Phone/Zalo: 0376838024", "#F44336");
                    return; // Không mở ActivationDialog
                }
                else
                {
                    // Status = Pending/Trial + Hardware khác → GHI ĐÈ ROW CŨ (update hardware ID)
                    _logger.LogInformation("🔄 TRIAL EXPIRED: Email Pending + Hardware mismatch - Overwriting with new hardware");
                    isNewRegistration = true;
                    
                    // Tạo key mới với hardware ID mới
                    keyToUse = _licenseService.GenerateKey(email, hardwareId);
                    var keyCreatedTime = DateTime.UtcNow;
                    var keyValidDuration = TimeSpan.FromMinutes(10);
                    var expiryTime = keyCreatedTime.Add(keyValidDuration);
                    
                    _logger.LogInformation("🔑 KEY GENERATED: {Key}, Expiry: {ExpiryTime}", keyToUse, expiryTime);
                    // GHI ĐÈ ROW CŨ (cập nhật hardware ID mới)
                    await _sheetsService.UpdatePendingActivationRequestAsync(email, hardwareId, keyToUse, expiryTime);
                }
            }

            // ✅ ẨN TrialExpiredDialog trước khi mở ActivationDialog
            _logger.LogInformation("🔄 TRIAL EXPIRED: Hiding TrialExpiredDialog temporarily");
            this.Hide();
            
            // Tạo ActivationDialog KHÔNG CÓ OWNER (independent window)
            var loggerFactory = Microsoft.Extensions.Logging.LoggerFactory.Create(builder =>
            {
                builder.AddConsole();
            });
            var activationLogger = loggerFactory.CreateLogger<ActivationDialog>();

            var activationDialog = new ActivationDialog(
                email,
                isNewRegistration, // true = new registration, false = re-activation
                activationLogger,
                _hardwareIdService,
                _licenseService,
                _sheetsService,
                null); // TrialManager not used

            var activationResult = activationDialog.ShowDialog();
            _logger.LogInformation("🔍 TRIAL EXPIRED: ActivationDialog closed - DialogResult={Result}", activationResult);
            
            if (activationResult == true)
            {
                // User activated successfully - Đóng TrialExpiredDialog
                _logger.LogInformation("✅ TRIAL EXPIRED: User activated successfully");
                ActivatedSuccessfully = true;
                
                // Close TrialExpiredDialog (không set DialogResult vì dialog đã Hidden)
                _logger.LogInformation("✅ TRIAL EXPIRED: Closing TrialExpiredDialog (ActivatedSuccessfully=true)");
                Close();
            }
            else
            {
                // User closed activation dialog without activating - Show lại TrialExpiredDialog
                _logger.LogWarning("⚠️ TRIAL EXPIRED: User closed activation dialog without activating - Showing TrialExpiredDialog again");
                this.Show();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ TRIAL EXPIRED: Error in RegisterProButton_Click");
            MessageBox.Show("Có lỗi xảy ra. Vui lòng thử lại.", "Lỗi",
                MessageBoxButton.OK, MessageBoxImage.Error);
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
        
        // Kiểm tra format hợp lệ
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

    /// <summary>
    /// Override OnClosing - Allow close nếu user đã activate hoặc click "Đóng"
    /// Nếu user dùng Alt+F4 hoặc ESC, cho phép đóng (app sẽ exit)
    /// </summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        // Cho phép đóng nếu:
        // 1. User đã activate successfully, hoặc
        // 2. DialogResult đã được set (user clicked "Đóng" button)
        
        if (!ActivatedSuccessfully && DialogResult == null)
        {
            // User trying to close by Alt+F4/ESC without using button
            _logger.LogWarning("⚠️ TRIAL EXPIRED: User tried to close dialog with Alt+F4/ESC - Allow (app will exit)");
            DialogResult = false; // App will exit
        }

        base.OnClosing(e);
    }
}
