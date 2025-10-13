using System;
using System.IO;
using System.Windows;
using Microsoft.Extensions.Logging;
using AutoTrans.Services.License;

namespace AutoTrans.Views.License;

public partial class ProInfoDialog : Window
{
    private readonly ILogger<ProInfoDialog> _logger;
    private readonly LicenseService _licenseService;
    private readonly TrialManager _trialManager;
    public bool ShouldResetToTrial { get; private set; }

    public ProInfoDialog(
        ILogger<ProInfoDialog> logger,
        LicenseService licenseService,
        TrialManager trialManager)
    {
        InitializeComponent();
        
        _logger = logger;
        _licenseService = licenseService;
        _trialManager = trialManager;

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

    private void DeactivateButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _logger.LogInformation("🔓 PRO INFO: User clicked Deactivate button");

            // Xác nhận
            var result = MessageBox.Show(
                "Bạn có chắc muốn HỦY PRO và khôi phục về phiên bản TRIAL?\n\n" +
                "⚠️ Lưu ý:\n" +
                "- License sẽ bị xóa khỏi máy này\n" +
                "- Bạn sẽ có 1 ngày trial mới\n" +
                "- Cần kích hoạt lại nếu muốn dùng PRO",
                "Xác nhận hủy PRO",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
            {
                _logger.LogInformation("🔓 PRO INFO: User cancelled deactivation");
                return;
            }

            _logger.LogInformation("🔓 PRO INFO: Deactivating license...");

            // Xóa license file
            var appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AutoTrans");
            var licenseFile = Path.Combine(appDataPath, "license.dat");
            
            if (File.Exists(licenseFile))
            {
                File.Delete(licenseFile);
                _logger.LogInformation("✅ PRO INFO: License file deleted");
            }

            // Xóa trial file cũ
            var trialFile = Path.Combine(appDataPath, "trial.dat");
            if (File.Exists(trialFile))
            {
                File.Delete(trialFile);
                _logger.LogInformation("✅ PRO INFO: Old trial file deleted");
            }

            // Tạo trial mới
            _trialManager.StartTrial();
            _logger.LogInformation("✅ PRO INFO: New trial started");

            // Success
            MessageBox.Show(
                "✅ Đã hủy PRO thành công!\n\n" +
                "Bạn có 1 ngày trial mới.\n" +
                "App sẽ khởi động lại để cập nhật.",
                "Thành công",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ShouldResetToTrial = true;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ PRO INFO: Error during deactivation");
            MessageBox.Show(
                "Có lỗi xảy ra khi hủy PRO.\nVui lòng thử lại.",
                "Lỗi",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
