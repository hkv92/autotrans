using System;
using System.Windows;
using Microsoft.Extensions.Logging;
using AutoTrans.Services.License;

namespace AutoTrans.Views.License;

public partial class ProInfoDialog : Window
{
    private readonly ILogger<ProInfoDialog> _logger;
    private readonly LicenseService _licenseService;

    public ProInfoDialog(
        ILogger<ProInfoDialog> logger,
        LicenseService licenseService)
    {
        InitializeComponent();
        
        _logger = logger;
        _licenseService = licenseService;

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _logger.LogInformation("ℹ️ PRO INFO: Dialog opened");

            // Load license info
            var license = _licenseService.GetLicenseInfo();
            
            if (license == null)
            {
                _logger.LogError("❌ PRO INFO: No license info found");
                MessageBox.Show("Không tìm thấy thông tin license.", "Lỗi",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            // Display info
            EmailText.Text = license.Email;
            ActivatedDateText.Text = license.ActivatedDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
            HardwareIdText.Text = license.HardwareId;

            _logger.LogInformation("✅ PRO INFO: Displaying license for {Email}", license.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ PRO INFO: Error loading license info");
            MessageBox.Show("Có lỗi xảy ra khi tải thông tin license.", "Lỗi",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        _logger.LogInformation("❌ PRO INFO: User closed dialog");
        Close();
    }
}
