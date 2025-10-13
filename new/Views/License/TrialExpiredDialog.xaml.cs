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
    private readonly LicenseService _licenseService;
    private readonly GoogleSheetsService _sheetsService;
    private readonly TrialManager _trialManager;
    
    public string UserEmail { get; private set; } = string.Empty;
    public bool ActivatedSuccessfully { get; private set; }

    public TrialExpiredDialog(
        ILogger<TrialExpiredDialog> logger,
        HardwareIdService hardwareIdService,
        LicenseService licenseService,
        GoogleSheetsService sheetsService,
        TrialManager trialManager)
    {
        InitializeComponent();
        
        _logger = logger;
        _hardwareIdService = hardwareIdService;
        _licenseService = licenseService;
        _sheetsService = sheetsService;
        _trialManager = trialManager;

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

    private void EmailTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        // Enable/disable RegisterProButton based on email validity
        var email = EmailTextBox.Text.Trim();
        
        if (string.IsNullOrEmpty(email))
        {
            RegisterProButton.IsEnabled = false;
            EmailTextBox.Foreground = System.Windows.Media.Brushes.Gray;
            return;
        }
        
        EmailTextBox.Foreground = System.Windows.Media.Brushes.Black;
        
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

    private void RegisterProButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // Get email (already validated by EmailTextBox_TextChanged)
            var email = EmailTextBox.Text.Trim();

            _logger.LogInformation("📞 TRIAL EXPIRED: User clicked Register PRO - Email: {Email}", email);

            UserEmail = email;

            // Mở ActivationDialog
            var loggerFactory = Microsoft.Extensions.Logging.LoggerFactory.Create(builder =>
            {
                builder.AddConsole();
            });
            var activationLogger = loggerFactory.CreateLogger<ActivationDialog>();

            var activationDialog = new ActivationDialog(
                email,
                false, // TrialExpiredDialog always opens in new activation mode
                activationLogger,
                _hardwareIdService,
                _licenseService,
                _sheetsService,
                _trialManager)
            {
                Owner = this
            };

            var activationResult = activationDialog.ShowDialog();
            _logger.LogInformation("🔍 TRIAL EXPIRED: ActivationDialog closed - DialogResult={Result}", activationResult);
            
            if (activationResult == true)
            {
                // User activated successfully
                _logger.LogInformation("✅ TRIAL EXPIRED: User activated successfully");
                ActivatedSuccessfully = true;
                _logger.LogInformation("🔍 TRIAL EXPIRED: Set ActivatedSuccessfully=true, setting DialogResult=true and closing...");
                DialogResult = true;
                Close();
                _logger.LogInformation("✅ TRIAL EXPIRED: Dialog closed successfully");
            }
            else
            {
                // User closed activation dialog without activating
                _logger.LogWarning("⚠️ TRIAL EXPIRED: User closed activation dialog without activating");
                // Không đóng TrialExpiredDialog - user phải activate mới được dùng app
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
