using System;
using System.Windows;
using System.Windows.Media;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using cutV.Models;
using cutV.Services;
using Serilog;

namespace cutV.Views
{
    /// <summary>
    /// Connection status for status indicator
    /// </summary>
    public enum ConnectionStatus
    {
        Offline,    // Red - No API Key or connection failed
        Testing,    // Yellow - Currently testing connection
        Online      // Green - Connection successful
    }

    /// <summary>
    /// OpenRouter Settings Dialog
    /// </summary>
    public partial class OpenRouterSettingsDialog : Window
    {
        private readonly IOpenRouterService _openRouterService;
        private readonly ILogger _logger;
        private OpenRouterSettings _settings;
        private CancellationTokenSource? _connectionTestCts;
        private DispatcherTimer? _passwordCheckTimer;
        private string _lastApiKey = string.Empty;

        // Credits refresh
        private CancellationTokenSource? _creditsRefreshCts;

        public OpenRouterSettings Settings => _settings;
        public bool WasSaved { get; private set; } = false;

        public OpenRouterSettingsDialog(IOpenRouterService openRouterService, ILogger logger, OpenRouterSettings? currentSettings = null)
        {
            InitializeComponent();

            _openRouterService = openRouterService;
            _logger = logger;
            _settings = currentSettings ?? new OpenRouterSettings();

            LoadCurrentSettings();

            // Handle window closing
            Closing += OnWindowClosing;

            // Auto-refresh credits if API key is available
            _ = Task.Run(async () => await AutoRefreshCreditsOnLoadAsync());
        }

        /// <summary>
        /// Cleanup when window is closing
        /// </summary>
        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            StopPasswordMonitoring();
            _connectionTestCts?.Cancel();
            _passwordCheckTimer?.Stop();
            _creditsRefreshCts?.Cancel();
        }

        /// <summary>
        /// Load current settings into UI
        /// </summary>
        private void LoadCurrentSettings()
        {
            try
            {
                ApiKeyPasswordBox.Password = _settings.ApiKey;

                // Auto-test connection if API key exists
                if (!string.IsNullOrEmpty(_settings.ApiKey))
                {
                    UpdateStatusIndicator(ConnectionStatus.Testing);
                    _ = Task.Run(async () => await AutoTestConnectionOnLoad(_settings.ApiKey));
                }
                else
                {
                    UpdateStatusIndicator(ConnectionStatus.Offline);
                }

                _logger.Information("📋 OPENROUTER SETTINGS: Loaded current settings");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "💥 OPENROUTER SETTINGS: Error loading settings");
            }
        }

        /// <summary>
        /// Save button click handler
        /// </summary>
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Update settings - simplified to only API Key
                _settings.ApiKey = ApiKeyPasswordBox.Password.Trim();
                _settings.IsEnabled = !string.IsNullOrEmpty(_settings.ApiKey);

                // Save to persistent storage
                _openRouterService.SaveSettings(_settings);

                WasSaved = true;
                _logger.Information("💾 OPENROUTER SETTINGS: Settings saved successfully");

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "💥 OPENROUTER SETTINGS: Error saving settings");
                MessageBox.Show($"❌ Lỗi khi lưu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Cancel button click handler
        /// </summary>
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            WasSaved = false;
            DialogResult = false;
            Close();
        }

        /// <summary>
        /// API Key password box got focus - start monitoring
        /// </summary>
        private void ApiKeyPasswordBox_GotFocus(object sender, RoutedEventArgs e)
        {
            StartPasswordMonitoring();
        }

        /// <summary>
        /// API Key password box lost focus - stop monitoring
        /// </summary>
        private void ApiKeyPasswordBox_LostFocus(object sender, RoutedEventArgs e)
        {
            StopPasswordMonitoring();
            // Do final check when losing focus
            CheckPasswordChange();
        }

        /// <summary>
        /// Start monitoring password changes with timer
        /// </summary>
        private void StartPasswordMonitoring()
        {
            if (_passwordCheckTimer == null)
            {
                _passwordCheckTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(500) // Check every 500ms
                };
                _passwordCheckTimer.Tick += PasswordCheckTimer_Tick;
            }

            _lastApiKey = ApiKeyPasswordBox.Password;
            _passwordCheckTimer.Start();
        }

        /// <summary>
        /// Stop monitoring password changes
        /// </summary>
        private void StopPasswordMonitoring()
        {
            _passwordCheckTimer?.Stop();
        }

        /// <summary>
        /// Timer tick event to check password changes
        /// </summary>
        private void PasswordCheckTimer_Tick(object sender, EventArgs e)
        {
            CheckPasswordChange();
        }

        /// <summary>
        /// Check if password has changed and trigger auto-connect
        /// </summary>
        private async void CheckPasswordChange()
        {
            try
            {
                var currentApiKey = ApiKeyPasswordBox.Password.Trim();

                if (currentApiKey == _lastApiKey)
                    return; // No change

                _lastApiKey = currentApiKey;

                // Cancel previous connection test if running
                _connectionTestCts?.Cancel();
                _connectionTestCts = new CancellationTokenSource();

                if (string.IsNullOrEmpty(currentApiKey))
                {
                    UpdateStatusIndicator(ConnectionStatus.Offline);
                    return;
                }

                // Start testing connection
                UpdateStatusIndicator(ConnectionStatus.Testing);

                var isValid = await _openRouterService.TestConnectionAsync(currentApiKey, _connectionTestCts.Token);

                // Update status based on result
                if (!_connectionTestCts.Token.IsCancellationRequested)
                {
                    UpdateStatusIndicator(isValid ? ConnectionStatus.Online : ConnectionStatus.Offline);
                }
            }
            catch (OperationCanceledException)
            {
                // Connection test was cancelled - this is normal
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "💥 OPENROUTER SETTINGS: Error in auto-connect test");
                UpdateStatusIndicator(ConnectionStatus.Offline);
            }
        }

        /// <summary>
        /// Update status indicator color based on connection status
        /// </summary>
        private void UpdateStatusIndicator(ConnectionStatus status)
        {
            var color = status switch
            {
                ConnectionStatus.Online => Colors.Green,
                ConnectionStatus.Testing => Colors.Orange,
                ConnectionStatus.Offline => Colors.Red,
                _ => Colors.Red
            };

            StatusIndicator.Fill = new SolidColorBrush(color);

            var tooltip = status switch
            {
                ConnectionStatus.Online => "🟢 Kết nối thành công",
                ConnectionStatus.Testing => "🟡 Đang kiểm tra kết nối...",
                ConnectionStatus.Offline => "🔴 Chưa kết nối",
                _ => "🔴 Chưa kết nối"
            };

            StatusIndicator.ToolTip = tooltip;
        }
        /// <summary>
        /// Auto-test connection when loading settings
        /// </summary>
        private async Task AutoTestConnectionOnLoad(string apiKey)
        {
            try
            {
                var isValid = await _openRouterService.TestConnectionAsync(apiKey);

                // Update UI on main thread
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    UpdateStatusIndicator(isValid ? ConnectionStatus.Online : ConnectionStatus.Offline);
                });
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "💥 OPENROUTER SETTINGS: Error in auto-test connection");
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    UpdateStatusIndicator(ConnectionStatus.Offline);
                });
            }
        }

        #region Credits Management

        /// <summary>
        /// Auto-refresh credits when dialog loads (if API key available)
        /// </summary>
        private async Task AutoRefreshCreditsOnLoadAsync()
        {
            try
            {
                // Wait a bit for UI to load
                await Task.Delay(500);

                // Check if API key is available
                await Application.Current.Dispatcher.InvokeAsync(async () =>
                {
                    var currentApiKey = ApiKeyPasswordBox.Password.Trim();
                    if (!string.IsNullOrEmpty(currentApiKey))
                    {
                        _logger.Information("🔄 OPENROUTER SETTINGS: Auto-refreshing credits on dialog load");
                        await RefreshCreditsInfoAsync();
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "⚠️ OPENROUTER SETTINGS: Error in auto-refresh credits on load");
            }
        }

        /// <summary>
        /// Refresh Credits button click handler
        /// </summary>
        private async void RefreshCreditsButton_Click(object sender, RoutedEventArgs e)
        {
            await RefreshCreditsInfoAsync();
        }

        /// <summary>
        /// Refresh credits information from OpenRouter API
        /// </summary>
        private async Task RefreshCreditsInfoAsync()
        {
            try
            {
                var currentApiKey = ApiKeyPasswordBox.Password.Trim();
                if (string.IsNullOrEmpty(currentApiKey))
                {
                    UpdateCreditsDisplay(null, "Vui lòng nhập API Key");
                    return;
                }

                // Cancel previous request
                _creditsRefreshCts?.Cancel();
                _creditsRefreshCts = new CancellationTokenSource();

                // Update UI to show loading
                UpdateCreditsDisplay(null, "Đang tải thông tin Credits...");
                RefreshCreditsButton.IsEnabled = false;

                // Create temporary settings for API call
                var tempSettings = new OpenRouterSettings
                {
                    ApiKey = currentApiKey,
                    IsEnabled = true
                };

                // Save current settings temporarily to service
                var originalSettings = _openRouterService.GetCurrentSettings();
                _openRouterService.SaveSettings(tempSettings);

                try
                {
                    // Get credits info
                    var creditsInfo = await _openRouterService.GetCreditsAsync(_creditsRefreshCts.Token);

                    if (creditsInfo != null)
                    {
                        UpdateCreditsDisplay(creditsInfo, "Cập nhật lúc: " + DateTime.Now.ToString("HH:mm:ss - dd/MM/yyyy"));
                        _logger.Information("💰 OPENROUTER SETTINGS: Credits info refreshed successfully");
                    }
                    else
                    {
                        UpdateCreditsDisplay(null, "Không thể lấy thông tin Credits. Kiểm tra API Key.");
                    }
                }
                finally
                {
                    // Restore original settings
                    _openRouterService.SaveSettings(originalSettings);
                }
            }
            catch (OperationCanceledException)
            {
                UpdateCreditsDisplay(null, "Đã hủy tải thông tin Credits");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "💥 OPENROUTER SETTINGS: Error refreshing credits");
                UpdateCreditsDisplay(null, $"Lỗi: {ex.Message}");
            }
            finally
            {
                RefreshCreditsButton.IsEnabled = true;
            }
        }

        /// <summary>
        /// Update credits display in UI
        /// </summary>
        private void UpdateCreditsDisplay(OpenRouterCreditsData? creditsData, string statusMessage)
        {
            if (creditsData != null)
            {
                TotalCreditsText.Text = $"${creditsData.TotalCredits:F4}";
                UsedCreditsText.Text = $"${creditsData.TotalUsage:F4}";
                RemainingCreditsText.Text = $"${creditsData.RemainingCredits:F4}";

                // Color coding for remaining credits
                if (creditsData.RemainingCredits <= 0)
                {
                    RemainingCreditsText.Foreground = new SolidColorBrush(Colors.Red);
                }
                else if (creditsData.RemainingCredits < 1.0)
                {
                    RemainingCreditsText.Foreground = new SolidColorBrush(Colors.Orange);
                }
                else
                {
                    RemainingCreditsText.Foreground = new SolidColorBrush(Colors.Green);
                }
            }
            else
            {
                TotalCreditsText.Text = "--";
                UsedCreditsText.Text = "--";
                RemainingCreditsText.Text = "--";
                RemainingCreditsText.Foreground = new SolidColorBrush(Colors.Gray);
            }

            CreditsStatusText.Text = statusMessage;
        }

        #endregion
    }
}
