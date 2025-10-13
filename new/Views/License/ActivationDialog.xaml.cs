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
    private readonly DispatcherTimer _expiryTimer;
    
    private string _generatedKey = string.Empty;
    private DateTime _keyCreatedTime;
    private readonly TimeSpan _keyValidDuration = TimeSpan.FromMinutes(10);
    private readonly bool _isReactivation; // Flag để phân biệt new activation vs reactivation

    public ActivationDialog(
        string userEmail,
        bool isReactivation,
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
        _isReactivation = isReactivation;

        // Set email từ dialog trước
        EmailTextBox.Text = userEmail;

        // Timer để check expiry time (chỉ dùng cho new activation)
        _expiryTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(30)
        };
        _expiryTimer.Tick += ExpiryTimer_Tick;

        Loaded += OnLoaded;
        Closing += OnClosing;
    }
    
    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Clear activation in progress flag khi dialog đóng
        MainWindow.IsActivationInProgress = false;
        _logger.LogInformation("🔓 ACTIVATION: Dialog closing - Cleared IsActivationInProgress flag");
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

            if (_isReactivation)
            {
                // REACTIVATION MODE: Không generate key mới, user nhập key cũ
                _logger.LogInformation("🔄 REACTIVATION: Dialog opened for email: {Email} (reactivation mode)", email);
                _logger.LogInformation("💡 REACTIVATION: User will enter existing key to reactivate");
                
                // Không start expiry timer vì không có key mới
                // User sẽ nhập key cũ (không giới hạn thời gian)
            }
            else
            {
                // NEW ACTIVATION MODE: Generate key mới
                _logger.LogInformation("📋 NEW ACTIVATION: Dialog opened for email: {Email} (new activation mode)", email);

                _logger.LogInformation("🔑 ACTIVATION: Generating key - Email: {Email}, HW: {HardwareId}", 
                    email, hardwareId);

                _generatedKey = _licenseService.GenerateKey(email, hardwareId);
                _keyCreatedTime = DateTime.UtcNow;

                _logger.LogInformation("✅ ACTIVATION: Key generated: {Key}", _generatedKey);

                // Gửi key về Google Sheets
                var expiryTime = _keyCreatedTime.Add(_keyValidDuration);
                var sheetsSuccess = await _sheetsService.WriteActivationRequestAsync(
                    email, hardwareId, _generatedKey, expiryTime);

                if (sheetsSuccess)
                {
                    _logger.LogInformation("✅ ACTIVATION: Key sent to Google Sheets");
                }
                else
                {
                    _logger.LogWarning("⚠️ ACTIVATION: Failed to send key to Google Sheets (continuing anyway)");
                }

                // Start expiry timer
                _expiryTimer.Start();

                _logger.LogInformation("⏰ ACTIVATION: Key valid until {ExpiryTime} (10 minutes)", expiryTime);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ ACTIVATION: Error during dialog load");
            MessageBox.Show("Có lỗi xảy ra khi tạo key. Vui lòng thử lại.", "Lỗi",
                MessageBoxButton.OK, MessageBoxImage.Error);
            DialogResult = false;
            Close();
        }
    }

    private void ExpiryTimer_Tick(object? sender, EventArgs e)
    {
        try
        {
            var elapsed = DateTime.UtcNow - _keyCreatedTime;
            if (elapsed >= _keyValidDuration)
            {
                _logger.LogWarning("⏰ ACTIVATION: Key expired after 10 minutes");
                _expiryTimer.Stop();

                MessageBox.Show(
                    "Key đã hết hạn sau 10 phút.\nVui lòng đóng dialog và mở lại để nhận key mới.",
                    "Key hết hạn",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                DialogResult = false;
                Close();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ ACTIVATION: Error in expiry timer");
        }
    }

    private async void ActivateButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _logger.LogInformation("🔐 ACTIVATION: User clicked Activate button");

            // Disable nút để tránh double-click
            ActivateButton.IsEnabled = false;

            var email = EmailTextBox.Text.Trim();
            var inputKey = KeyTextBox.Text.Trim().ToUpper();

            // Validate key format
            if (string.IsNullOrEmpty(inputKey))
            {
                MessageBox.Show("Vui lòng nhập key kích hoạt", "Thông báo",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                ActivateButton.IsEnabled = true;
                KeyTextBox.Focus();
                return;
            }

            if (!inputKey.StartsWith("KEY-") || inputKey.Length != 23)
            {
                MessageBox.Show(
                    "Key không đúng định dạng.\nĐịnh dạng đúng: KEY-XXXX-XXXX-XXXX-XXXX",
                    "Key không hợp lệ",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                ActivateButton.IsEnabled = true;
                KeyTextBox.Focus();
                return;
            }

            _logger.LogInformation("🔐 ACTIVATION: Validating key: {Key} (Mode: {Mode})", 
                inputKey, _isReactivation ? "Reactivation" : "New");

            var hardwareId = _hardwareIdService.GetHardwareId();
            bool isValid;

            if (_isReactivation)
            {
                // REACTIVATION MODE: Verify với key cũ từ Sheets (không check expiry)
                _logger.LogInformation("🔄 REACTIVATION: Checking key against Google Sheets");
                
                var (emailExists, hardwareMatch, existingKey, status) = 
                    await _sheetsService.CheckEmailAndHardwareAsync(email, hardwareId);
                
                if (!emailExists || !hardwareMatch)
                {
                    _logger.LogWarning("⚠️ REACTIVATION: Email+Hardware not found in Sheets");
                    MessageBox.Show(
                        "Không tìm thấy license cho email và máy này trong hệ thống.\n" +
                        "Vui lòng liên hệ nhà cung cấp: 0376838024",
                        "Không tìm thấy license",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    ActivateButton.IsEnabled = true;
                    return;
                }
                
                // Check key match với key trong Sheets
                isValid = !string.IsNullOrEmpty(existingKey) && 
                          existingKey.Equals(inputKey, StringComparison.OrdinalIgnoreCase);
                
                if (!isValid)
                {
                    _logger.LogWarning("⚠️ REACTIVATION: Input key does not match key in Sheets");
                    MessageBox.Show(
                        "Key không khớp với key đã đăng ký.\n\n" +
                        "Nếu bạn quên key, liên hệ: 0376838024",
                        "Key không đúng",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    ActivateButton.IsEnabled = true;
                    KeyTextBox.SelectAll();
                    KeyTextBox.Focus();
                    return;
                }
                
                _logger.LogInformation("✅ REACTIVATION: Key matched with Sheets - Status: {Status}", status);
            }
            else
            {
                // NEW ACTIVATION MODE: Verify với key vừa generate (check expiry)
                _logger.LogInformation("📋 NEW ACTIVATION: Checking key expiry and validity");
                
                // Check expiry time
                var elapsed = DateTime.UtcNow - _keyCreatedTime;
                if (elapsed >= _keyValidDuration)
                {
                    _logger.LogWarning("⚠️ ACTIVATION: Key expired - Elapsed: {Elapsed}", elapsed);
                    MessageBox.Show(
                        "Key đã hết hạn (quá 10 phút).\nVui lòng đóng dialog và mở lại để nhận key mới.",
                        "Key hết hạn",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    ActivateButton.IsEnabled = true;
                    return;
                }

                // Verify key
                var createdTimestamp = new DateTimeOffset(_keyCreatedTime).ToUnixTimeSeconds();
                isValid = _licenseService.VerifyKey(email, inputKey, hardwareId, createdTimestamp);

                if (!isValid)
                {
                    _logger.LogWarning("⚠️ ACTIVATION: Key verification failed");
                    MessageBox.Show(
                        "Key không hợp lệ hoặc không khớp với email/máy này.\nVui lòng kiểm tra lại.",
                        "Key không hợp lệ",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    ActivateButton.IsEnabled = true;
                    KeyTextBox.SelectAll();
                    KeyTextBox.Focus();
                    return;
                }

                _logger.LogInformation("✅ NEW ACTIVATION: Key verified successfully");
            }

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

    protected override void OnClosed(EventArgs e)
    {
        _expiryTimer.Stop();
        base.OnClosed(e);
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
