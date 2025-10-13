using System;
using System.ComponentModel;
using System.Windows;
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

            if (activationDialog.ShowDialog() == true)
            {
                // User activated successfully
                _logger.LogInformation("✅ TRIAL EXPIRED: User activated successfully");
                ActivatedSuccessfully = true;
                DialogResult = true;
                Close();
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

    /// <summary>
    /// Override OnClosing để prevent user đóng dialog
    /// User BẮT BUỘC phải activate mới được dùng app
    /// </summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        // Chỉ cho phép đóng nếu đã activate successfully
        if (!ActivatedSuccessfully)
        {
            _logger.LogWarning("⚠️ TRIAL EXPIRED: User tried to close dialog without activation - BLOCKED");
            
            // Hiển thị thông báo
            MessageBox.Show(
                "Bạn phải đăng ký PRO để tiếp tục sử dụng autoTrans.\n\nNếu không muốn đăng ký, hãy đóng app.",
                "Cần kích hoạt",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            
            // Cancel close event
            e.Cancel = true;
            return;
        }

        base.OnClosing(e);
    }
}
