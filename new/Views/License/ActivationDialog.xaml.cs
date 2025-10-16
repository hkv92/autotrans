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
    private readonly LicenseService? _licenseService; // Keep for GenerateKey only
    private readonly GoogleSheetsService _sheetsService;
    private readonly TrialManager? _trialManager;
    
    private readonly bool _isNewRegistration;
    private readonly string _userEmail;
    private readonly DispatcherTimer _expiryTimer;

    public ActivationDialog(
        string userEmail,
        bool isNewRegistration, // true = new registration (countdown), false = re-activation
        ILogger<ActivationDialog> logger,
        HardwareIdService hardwareIdService,
        LicenseService? licenseService, // Nullable for backward compatibility
        GoogleSheetsService sheetsService,
        TrialManager? trialManager) // Nullable for backward compatibility
    {
        InitializeComponent();
        
        _logger = logger;
        _hardwareIdService = hardwareIdService;
        _licenseService = licenseService; // Keep for GenerateKey only
        _sheetsService = sheetsService;
        _trialManager = trialManager;
        _isNewRegistration = isNewRegistration;
        _userEmail = userEmail;

        // Set email từ dialog trước
        EmailTextBox.Text = userEmail;

        // Timer 10 phút tự động đóng dialog
        _expiryTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(10)
        };
        _expiryTimer.Tick += ExpiryTimer_Tick;

        Loaded += OnLoaded;
        Closing += OnClosing;
    }
    
    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Stop timer
        _expiryTimer.Stop();
        
        // Clear activation in progress flag khi dialog đóng
        MainWindow.IsActivationInProgress = false;
        _logger.LogInformation("🔓 ACTIVATION: Dialog closing - Cleared IsActivationInProgress flag");
    }
    
    private void ExpiryTimer_Tick(object? sender, EventArgs e)
    {
        // Hết 10 phút → Đóng dialog im lặng, quay lại trang trước
        _logger.LogWarning("⏰ ACTIVATION: Key expired (10 minutes) - Auto closing dialog");
        
        _expiryTimer.Stop();
        
        // Đóng dialog với DialogResult = false (không kích hoạt)
        // Quay lại trang trước (Trial hoặc TrialExpired)
        DialogResult = false;
        Close();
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
            _logger.LogInformation("╔═══════════════════════════════════════════════════════════════╗");
            _logger.LogInformation("║        🎯 ACTIVATION DIALOG OPENED - WAITING FOR KEY         ║");
            _logger.LogInformation("╚═══════════════════════════════════════════════════════════════╝");
            _logger.LogInformation("📧 Email: {Email}", email);
            _logger.LogInformation("🔑 Hardware ID: {HardwareId}", hardwareId);
            _logger.LogInformation("🆕 Mode: {Mode}", _isNewRegistration ? "NEW REGISTRATION" : "RE-ACTIVATION");
            
            if (_isNewRegistration)
            {
                _logger.LogInformation("💡 INSTRUCTION: User should get key from Google Sheet and paste here");
                _logger.LogInformation("📝 Next steps:");
                _logger.LogInformation("   1. User will paste key into textbox");
                _logger.LogInformation("   2. User will click 'Kích hoạt' button");
                _logger.LogInformation("   3. App will verify key and activate");
            }
            else
            {
                _logger.LogInformation("🔄 Re-activation: User can use existing key");
            }
            
            // Start timer 10 phút
            _expiryTimer.Start();
            _logger.LogInformation("⏰ Started 10-minute expiry timer");
            _logger.LogInformation("⏳ Waiting for user to enter key and click activate button...");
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
            _logger.LogInformation("╔═══════════════════════════════════════════════════════════════╗");
            _logger.LogInformation("║           🚀 USER CLICKED 'KÍCH HOẠT' BUTTON!               ║");
            _logger.LogInformation("╚═══════════════════════════════════════════════════════════════╝");

            // Ẩn error trước khi validate
            HideKeyError();

            // Disable nút để tránh double-click
            ActivateButton.IsEnabled = false;
            _logger.LogInformation("🔒 Button disabled to prevent double-click");

            var email = EmailTextBox.Text.Trim();
            var inputKey = KeyTextBox.Text.Trim().ToUpper();

            _logger.LogInformation("📧 Email from textbox: {Email}", email);
            _logger.LogInformation("🔑 Key from textbox: {Key}", inputKey);

            // Validate key format
            _logger.LogInformation("🔍 Step 1/5: Validating key format...");
            if (string.IsNullOrEmpty(inputKey))
            {
                _logger.LogWarning("❌ Validation failed: Key is empty");
                ShowKeyError("Vui lòng nhập key kích hoạt");
                ActivateButton.IsEnabled = true;
                KeyTextBox.Focus();
                return;
            }

            // Regex validation: KEY-XXXX-XXXX-XXXX-XXXX (chỉ chấp nhận chữ và số)
            var keyPattern = @"^KEY-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{4}$";
            if (!System.Text.RegularExpressions.Regex.IsMatch(inputKey, keyPattern))
            {
                _logger.LogWarning("❌ Validation failed: Key format incorrect - Expected: KEY-XXXX-XXXX-XXXX-XXXX");
                ShowKeyError("Key không đúng định dạng: KEY-XXXX-XXXX-XXXX-XXXX (chỉ chữ và số)");
                ActivateButton.IsEnabled = true;
                KeyTextBox.Focus();
                return;
            }

            _logger.LogInformation("✅ Step 1/5: Key format valid");
            _logger.LogInformation("🔍 Step 2/5: Checking key against Google Sheets...");

            var hardwareId = _hardwareIdService.GetHardwareId();

            // ✅ VERIFY KEY FROM GOOGLE SHEETS: Tìm row theo Hardware_ID
            _logger.LogInformation("   → Querying Google Sheets for Hardware_ID: {HardwareId}", hardwareId);
            
            var (rowFound, existingEmail, existingKey, status) = 
                await _sheetsService.CheckEmailAndHardwareAsync(email, hardwareId);
            
            if (!rowFound)
            {
                _logger.LogError("❌ Step 2/5 FAILED: Hardware_ID not found in Sheets!");
                _logger.LogError("   Machine has not been registered. Contact support.");
                ShowKeyError("Máy này chưa đăng ký. Liên hệ: 0376838024");
                ActivateButton.IsEnabled = true;
                return;
            }
            
            _logger.LogInformation("✅ Step 2/5: Found machine in Sheets");
            _logger.LogInformation("   → Existing Email: {ExistingEmail}", existingEmail ?? "EMPTY");
            _logger.LogInformation("   → Existing Key: {ExistingKey}", existingKey ?? "EMPTY");
            _logger.LogInformation("   → Current Status: {Status}", status ?? "NULL");
            
            _logger.LogInformation("🔍 Step 3/5: Comparing input key with key from Sheets...");
            
            // Check key match với key trong Sheets
            var isValid = !string.IsNullOrEmpty(existingKey) && 
                          existingKey.Equals(inputKey, StringComparison.OrdinalIgnoreCase);
            
            if (!isValid)
            {
                _logger.LogError("❌ Step 3/5 FAILED: Key mismatch!");
                _logger.LogError("   → Expected (from Sheet): {Expected}", existingKey ?? "NULL");
                _logger.LogError("   → Got (from user): {Got}", inputKey);
                ShowKeyError("Key không đúng. Vui lòng kiểm tra lại hoặc liên hệ: 0376838024");
                ActivateButton.IsEnabled = true;
                KeyTextBox.SelectAll();
                KeyTextBox.Focus();
                return;
            }
            
            _logger.LogInformation("✅ Step 3/5: Key matched! User entered correct key.");
            _logger.LogInformation("🔍 Step 4/5: Updating Google Sheets to Pro status...");

            // Update Google Sheets status = "Pro" (Online-only, không save local)
            _logger.LogInformation("   → Calling UpdateProStatusAsync...");
            var sheetsSuccess = await _sheetsService.UpdateProStatusAsync(email, hardwareId);
            if (!sheetsSuccess)
            {
                _logger.LogError("❌ Step 4/5 FAILED: Cannot update Google Sheets!");
                _logger.LogError("   Check internet connection or Sheet permissions.");
                ShowKeyError("Không thể kết nối Google Sheets. Kiểm tra internet.");
                ActivateButton.IsEnabled = true;
                return;
            }
            
            _logger.LogInformation("✅ Step 4/5: Google Sheets updated to 'Pro' successfully!");
            _logger.LogInformation("🔍 Step 5/5: Updating local file to Pro status...");

            // ✅ CẬP NHẬT FILE LOCAL → Status = Pro (WITH EXCEPTION HANDLING + RETRY)
            _logger.LogInformation("   → Calling TrialManager.UpdateToPro()...");
            bool fileSaved = false;
            Exception? lastException = null;
            
            for (int retry = 0; retry < 3; retry++)
            {
                try
                {
                    if (retry > 0)
                    {
                        _logger.LogWarning("   ⚠️ Retry attempt {Retry}/3 after failure...", retry);
                        await Task.Delay(500); // Đợi 0.5s trước khi retry
                    }
                    
                    _trialManager.UpdateToPro(email, inputKey);
                    _logger.LogInformation("   ✅ File saved successfully! (Attempt {Attempt}/3)", retry + 1);
                    fileSaved = true;
                    break; // Success → Thoát loop
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    _logger.LogError(ex, "   ❌ Failed to save file (Attempt {Attempt}/3): {Error}", retry + 1, ex.Message);
                    
                    if (retry < 2) // Còn retry
                    {
                        ShowKeyError($"Lỗi lưu file (lần {retry + 1}/3). Đang thử lại...");
                    }
                }
            }
            
            if (!fileSaved)
            {
                // Retry 3 lần đều fail → Hướng dẫn user
                _logger.LogError("╔═══════════════════════════════════════════════════════════════╗");
                _logger.LogError("║              ⚠️ CRITICAL ERROR AFTER 3 RETRIES!             ║");
                _logger.LogError("╚═══════════════════════════════════════════════════════════════╝");
                _logger.LogError("✅ Google Sheets: Updated to Pro successfully");
                _logger.LogError("❌ Local File: Failed to save after 3 attempts");
                _logger.LogError("💡 Solution: User should restart app to auto-restore from Sheet");
                _logger.LogError("🔧 Error details: {Error}", lastException?.Message);
                
                ShowKeyError(
                    "⚠️ ĐÃ KÍCH HOẠT THÀNH CÔNG TRÊN SERVER!\n\n" +
                    "Nhưng không thể lưu vào máy sau 3 lần thử.\n\n" +
                    "Giải pháp:\n" +
                    "1. Khởi động lại app → Tự động restore từ server\n" +
                    "2. Hoặc liên hệ: 0376838024\n\n" +
                    $"Chi tiết lỗi: {lastException?.Message}"
                );
                
                ActivateButton.IsEnabled = true;
                return; // Không close dialog để user đọc thông báo
            }

            _logger.LogInformation("✅ Step 5/5: Local file updated to Pro successfully!");
            _logger.LogInformation("╔═══════════════════════════════════════════════════════════════╗");
            _logger.LogInformation("║          🎉 ACTIVATION COMPLETED SUCCESSFULLY! 🎉            ║");
            _logger.LogInformation("╚═══════════════════════════════════════════════════════════════╝");
            _logger.LogInformation("📧 Email: {Email}", email);
            _logger.LogInformation("🔑 Key: {Key}", inputKey);
            _logger.LogInformation("✅ Google Sheets: Pro");
            _logger.LogInformation("✅ Local File: Pro");
            _logger.LogInformation("🔒 Closing dialog and continuing to ProInfoDialog...");

            // Success! - Stop timer và đóng dialog
            _expiryTimer.Stop();
            DialogResult = true;
            Close();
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
