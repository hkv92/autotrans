using System;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.Logging;
using AutoTrans.Services.License;

namespace AutoTrans.Views.License;

public partial class ActivationDialog : Window
{
    private readonly ILogger<ActivationDialog> _logger;
    private readonly HardwareIdService _hardwareIdService;
    private readonly LicenseService _licenseService;
    private readonly GoogleSheetsService _sheetsService;
    private readonly TrialManager _trialManager;
    
    private readonly bool _isNewRegistration;
    private readonly string _userEmail;
    private readonly DispatcherTimer? _expiryTimer;
    private DateTime _keyCreatedTime;
    private readonly TimeSpan _keyValidDuration = TimeSpan.FromMinutes(10);

    public ActivationDialog(
        string userEmail,
        bool isNewRegistration, // true = new registration (countdown), false = re-activation
        ILogger<ActivationDialog> logger,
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
        _isNewRegistration = isNewRegistration;
        _userEmail = userEmail;

        // Set email từ dialog trước
        EmailTextBox.Text = userEmail;

        // Setup countdown timer nếu là new registration
        if (_isNewRegistration)
        {
            _keyCreatedTime = DateTime.UtcNow;
            _expiryTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _expiryTimer.Tick += ExpiryTimer_Tick;
            _logger.LogInformation("⏱️ ACTIVATION: Setup 10-minute countdown for new registration");
        }

        Loaded += OnLoaded;
        Closing += OnClosing;
    }
    
    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Stop timer nếu có
        _expiryTimer?.Stop();
        
        // Clear activation in progress flag khi dialog đóng
        MainWindow.IsActivationInProgress = false;
        _logger.LogInformation("🔓 ACTIVATION: Dialog closing - Cleared IsActivationInProgress flag");
    }
    
    private async void ExpiryTimer_Tick(object? sender, EventArgs e)
    {
        try
        {
            var elapsed = DateTime.UtcNow - _keyCreatedTime;
            var remaining = _keyValidDuration - elapsed;
            
            if (remaining.TotalSeconds <= 0)
            {
                // ⏰ HẾT GIỜ - Xóa row trong Sheets + Đóng dialog
                _logger.LogWarning("⏰ ACTIVATION: 10 minutes expired - Deleting registration from Sheets");
                _expiryTimer?.Stop();
                
                // Xóa row trong Sheets
                var hardwareId = _hardwareIdService.GetHardwareId();
                await _sheetsService.DeleteActivationRequestAsync(_userEmail, hardwareId);
                _logger.LogInformation("🗑️ ACTIVATION: Registration deleted from Sheets");
                
                MessageBox.Show(
                    "Thời gian đăng ký đã hết (10 phút).\n\nVui lòng đăng ký lại.",
                    "Hết thời gian",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                
                DialogResult = false;
                Close();
            }
            else
            {
                // Cập nhật UI countdown (nếu có TextBlock hiển thị)
                // TODO: Thêm TextBlock trong XAML để hiển thị countdown
                _logger.LogDebug("⏱️ ACTIVATION: Remaining time - {Minutes}m {Seconds}s", 
                    (int)remaining.TotalMinutes, remaining.Seconds);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ ACTIVATION: Error in expiry timer");
        }
    }
    
    private void ShowKeyError(string message)
    {
        KeyErrorText.Text = message;
        KeyErrorText.Visibility = Visibility.Visible;
    }
    
    private void HideKeyError()
    {
        KeyErrorText.Visibility = Visibility.Collapsed;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            // Set flag để prevent MainWindow shutdown trong lúc activation
            MainWindow.IsActivationInProgress = true;
            _logger.LogInformation("🔒 ACTIVATION: Dialog loaded - Set IsActivationInProgress flag");
            
            var email = EmailTextBox.Text.Trim();
            var hardwareId = _hardwareIdService.GetHardwareId();

            // ✅ MANUAL KEY ENTRY MODE: User nhập key được tạo sẵn từ Google Sheets
            _logger.LogInformation("📋 ACTIVATION: Dialog opened for email: {Email} - User will enter key from Google Sheets", email);
            _logger.LogInformation("🔑 HARDWARE ID: {HardwareId}", hardwareId);
            
            if (_isNewRegistration)
            {
                _logger.LogInformation("🆕 ACTIVATION: New registration mode - 10 minute countdown started");
                _logger.LogInformation("💡 INSTRUCTION: User should contact support (0376838024) to get activation key");
                _expiryTimer?.Start();
            }
            else
            {
                _logger.LogInformation("🔄 ACTIVATION: Re-activation mode - No countdown");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ ACTIVATION: Error during dialog load");
            MessageBox.Show("Có lỗi xảy ra. Vui lòng thử lại.", "Lỗi",
                MessageBoxButton.OK, MessageBoxImage.Error);
            DialogResult = false;
            Close();
        }
    }



    private async void ActivateButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _logger.LogInformation("🔐 ACTIVATION: User clicked Activate button");

            // Ẩn error trước khi validate
            HideKeyError();

            // Disable nút để tránh double-click
            ActivateButton.IsEnabled = false;

            var email = EmailTextBox.Text.Trim();
            var inputKey = KeyTextBox.Text.Trim().ToUpper();

            // Validate key format
            if (string.IsNullOrEmpty(inputKey))
            {
                ShowKeyError("Vui lòng nhập key kích hoạt");
                ActivateButton.IsEnabled = true;
                KeyTextBox.Focus();
                return;
            }

            if (!inputKey.StartsWith("KEY-") || inputKey.Length != 23)
            {
                ShowKeyError("Key không đúng định dạng: KEY-XXXX-XXXX-XXXX-XXXX");
                ActivateButton.IsEnabled = true;
                KeyTextBox.Focus();
                return;
            }

            _logger.LogInformation("🔐 ACTIVATION: Validating key: {Key}", inputKey);

            var hardwareId = _hardwareIdService.GetHardwareId();

            // ✅ VERIFY KEY FROM GOOGLE SHEETS: Kiểm tra key trực tiếp từ Sheets
            _logger.LogInformation("🔍 ACTIVATION: Checking key against Google Sheets - Email: {Email}, Key: {Key}", email, inputKey);
            
            var (emailExists, hardwareMatch, existingKey, status) = 
                await _sheetsService.CheckEmailAndHardwareAsync(email, hardwareId);
            
            if (!emailExists)
            {
                _logger.LogWarning("⚠️ ACTIVATION: Email not found in Sheets");
                ShowKeyError("Email chưa được đăng ký. Liên hệ: 0376838024");
                ActivateButton.IsEnabled = true;
                return;
            }
            
            if (!hardwareMatch)
            {
                _logger.LogWarning("⚠️ ACTIVATION: Hardware ID mismatch");
                ShowKeyError("Máy tính này chưa được liên kết với email. Liên hệ: 0376838024");
                ActivateButton.IsEnabled = true;
                return;
            }
            
            // Check key match với key trong Sheets
            var isValid = !string.IsNullOrEmpty(existingKey) && 
                          existingKey.Equals(inputKey, StringComparison.OrdinalIgnoreCase);
            
            if (!isValid)
            {
                _logger.LogWarning("⚠️ ACTIVATION: Input key does not match key in Sheets - Expected: {Expected}, Got: {Got}", 
                    existingKey, inputKey);
                ShowKeyError("Key không đúng. Vui lòng kiểm tra lại hoặc liên hệ: 0376838024");
                ActivateButton.IsEnabled = true;
                KeyTextBox.SelectAll();
                KeyTextBox.Focus();
                return;
            }
            
            _logger.LogInformation("✅ ACTIVATION: Key matched with Sheets - Status: {Status}", status);

            // Save license
            _licenseService.SaveLicense(email, inputKey, hardwareId);
            _logger.LogInformation("💾 ACTIVATION: License saved");

            // Update Google Sheets status = "Activated"
            var sheetsSuccess = await _sheetsService.UpdateActivationStatusAsync(email, hardwareId);
            if (sheetsSuccess)
            {
                _logger.LogInformation("✅ ACTIVATION: Google Sheets updated to 'Activated'");
            }
            else
            {
                _logger.LogWarning("⚠️ ACTIVATION: Failed to update Google Sheets (license still saved locally)");
            }

            // Invalidate trial
            _trialManager.InvalidateTrial();
            _logger.LogInformation("✅ ACTIVATION: Trial invalidated");

            // Success! - Không show MessageBox, đóng dialog trực tiếp
            _logger.LogInformation("🎉 ACTIVATION: Activation successful! Setting DialogResult=true and closing...");
            DialogResult = true;
            _logger.LogInformation("🔍 ACTIVATION: Calling Close()...");
            Close();
            _logger.LogInformation("✅ ACTIVATION: Dialog closed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ ACTIVATION: Error during activation");
            MessageBox.Show(
                "Có lỗi xảy ra trong quá trình kích hoạt.\nVui lòng thử lại.",
                "Lỗi",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            ActivateButton.IsEnabled = true;
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        _logger.LogInformation("❌ ACTIVATION: User closed dialog");
        DialogResult = false;
        Close();
    }

    private void PhoneNumber_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        try
        {
            // Copy số điện thoại vào clipboard
            Clipboard.SetText("0376838024");
            _logger.LogInformation("📋 ACTIVATION: Phone number copied to clipboard");

            // Show tooltip
            PhoneNumberText.ToolTip = "✅ Đã copy!";
            
            // Reset tooltip sau 2 giây
            var resetTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(2)
            };
            resetTimer.Tick += (s, args) =>
            {
                PhoneNumberText.ToolTip = "Click để copy số điện thoại";
                resetTimer.Stop();
            };
            resetTimer.Start();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ ACTIVATION: Failed to copy phone number");
        }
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
