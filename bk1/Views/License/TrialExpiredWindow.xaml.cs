using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using AutoTrans.Services.License;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Views.License;

public partial class TrialExpiredWindow : Window
{
    private readonly ILogger<TrialExpiredWindow> _logger;
    private readonly HardwareIdService _hardwareIdService;

    public TrialExpiredWindow(ILogger<TrialExpiredWindow> logger, HardwareIdService hardwareIdService)
    {
        _logger = logger;
        _hardwareIdService = hardwareIdService;
        
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            // Populate Hardware ID
            var hardwareId = _hardwareIdService?.GetHardwareId() ?? "N/A";
            HardwareIdTextBlock.Text = hardwareId;
            
            _logger?.LogInformation("🔒 TRIAL EXPIRED: Window shown - Hardware ID: {HardwareId}", hardwareId);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "❌ Failed to load trial expired window");
        }
    }

    private void PhoneNumber_Click(object sender, MouseButtonEventArgs e)
    {
        try
        {
            Clipboard.SetText("0376838024");
            _logger?.LogInformation("📋 USER: Copied phone number from expired window");
            
            // Show feedback
            var originalText = PhoneNumberTextBlock.Text;
            PhoneNumberTextBlock.Text = "0376838024 ✅ Đã copy!";
            
            // Reset sau 2 giây
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (s, args) =>
            {
                PhoneNumberTextBlock.Text = originalText;
                timer.Stop();
            };
            timer.Start();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "❌ Failed to copy phone number");
        }
    }

    private void HardwareId_Click(object sender, MouseButtonEventArgs e)
    {
        try
        {
            var hardwareId = HardwareIdTextBlock.Text;
            if (!string.IsNullOrEmpty(hardwareId) && hardwareId != "N/A" && hardwareId != "Loading...")
            {
                Clipboard.SetText(hardwareId);
                _logger?.LogInformation("📋 USER: Copied Hardware ID from expired window: {HardwareId}", hardwareId);
                
                // Show feedback
                var originalText = HardwareIdTextBlock.Text;
                HardwareIdTextBlock.Text = "✅ Đã copy mã máy!";
                
                // Reset sau 2 giây
                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                timer.Tick += (s, args) =>
                {
                    HardwareIdTextBlock.Text = originalText;
                    timer.Stop();
                };
                timer.Start();
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "❌ Failed to copy hardware ID");
        }
    }

    private void ActivateProButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _logger?.LogInformation("✅ USER: Clicked activate from expired window");
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "❌ Failed to handle activate button");
        }
    }

    private void ExitAppButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _logger?.LogInformation("❌ USER: Exiting app from expired window");
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "❌ Failed to exit app");
        }
    }
}
