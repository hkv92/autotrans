using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Serilog;

namespace TestSheetApp
{
    public partial class MainWindow : Window
    {
        private const int REQUEST_TIMEOUT_SECONDS = 30;
        private const string TOKEN_FILE = "token.json";
        private SheetsService? _sheetsService;
        private string? _serviceAccountPath;
        private string? _oauthClientSecretPath;
        private string _currentAuthMode = "ServiceAccount";
        private AppSettings _settings = new AppSettings();
        private bool _isLoadingSettings = false;

        public MainWindow()
        {
            try
            {
                // Setup Serilog
                InitializeSerilog();

                InitializeComponent();

                // Attach TextChanged events
                TxtSpreadsheetId.TextChanged += OnSettingChanged;
                TxtSheetName.TextChanged += OnSettingChanged;
                TxtHardwareId.TextChanged += OnSettingChanged;

                // IMPORTANT: Set loading flag BEFORE setting ComboBox to prevent premature SaveSettings()
                _isLoadingSettings = true;

                // Set default mode
                CmbMode.SelectedIndex = 0;

                // Load settings (this will set _isLoadingSettings = false at the end)
                LoadSettings();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Lỗi khởi động app:\n\n{ex.Message}\n\n{ex.InnerException?.Message}",
                    "Lỗi",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                throw;
            }
        }

        private void InitializeSerilog()
        {
            try
            {
                // Tính toán project root từ baseDir
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var parent1 = Directory.GetParent(baseDir);           // net8.0-windows
                var parent2 = parent1?.Parent;                          // Debug
                var parent3 = parent2?.Parent;                          // bin
                var parent4 = parent3?.Parent;                          // test-wpf-sheet (PROJECT ROOT)
                var projectRoot = parent4?.FullName ?? baseDir;
                
                var logsDir = Path.Combine(projectRoot, "logs");
                if (!Directory.Exists(logsDir))
                    Directory.CreateDirectory(logsDir);

                Serilog.Log.Logger = new LoggerConfiguration()
                    .MinimumLevel.Information()
                    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                    .WriteTo.File(Path.Combine(logsDir, "test.log"),
                        outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] {Message:lj}{NewLine}{Exception}",
                        rollingInterval: RollingInterval.Infinite,
                        retainedFileCountLimit: null,
                        flushToDiskInterval: TimeSpan.FromSeconds(1))
                    .CreateLogger();

                Serilog.Log.Information("🚀 Serilog initialized successfully");
                Serilog.Log.Information("📁 BaseDir: {BaseDir}", baseDir);
                Serilog.Log.Information("📁 ProjectRoot: {ProjectRoot}", projectRoot);
                Serilog.Log.Information("📁 LogsDir: {LogsDir}", logsDir);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ Failed to initialize Serilog: {ex.Message}");
            }
        }

        private void LoadSettings()
        {
            try
            {
                _isLoadingSettings = true;

                _settings = AppSettings.Load();

                // Load auth mode
                _currentAuthMode = _settings.AuthMode;
                if (_currentAuthMode == "OAuth")
                {
                    CmbMode.SelectedIndex = 1;
                }
                else
                {
                    CmbMode.SelectedIndex = 0;
                }

                // Load Service Account path
                if (!string.IsNullOrEmpty(_settings.ServiceAccountPath))
                {
                    _serviceAccountPath = _settings.ServiceAccountPath;
                    TxtServiceAccountPath.Text = _serviceAccountPath;
                }

                // Load OAuth Client Secret path
                if (!string.IsNullOrEmpty(_settings.OAuthClientSecretPath))
                {
                    _oauthClientSecretPath = _settings.OAuthClientSecretPath;
                    TxtOAuthPath.Text = _oauthClientSecretPath;
                }

                // Backward compatibility với JsonCredentialsPath cũ
                if (!string.IsNullOrEmpty(_settings.JsonCredentialsPath) && string.IsNullOrEmpty(_serviceAccountPath))
                {
                    _serviceAccountPath = _settings.JsonCredentialsPath;
                    TxtServiceAccountPath.Text = _serviceAccountPath;
                }

                if (!string.IsNullOrEmpty(_settings.SpreadsheetId))
                {
                    TxtSpreadsheetId.Text = _settings.SpreadsheetId;
                }

                if (!string.IsNullOrEmpty(_settings.SheetName))
                {
                    TxtSheetName.Text = _settings.SheetName;
                }

                if (!string.IsNullOrEmpty(_settings.HardwareId))
                {
                    TxtHardwareId.Text = _settings.HardwareId;
                }

                _isLoadingSettings = false;
                
                // Tạo file settings nếu chưa tồn tại
                var settingsPath = Path.Combine(GetProjectRoot(), "settings.json");
                if (!File.Exists(settingsPath))
                {
                    SaveSettings();
                }
            }
            catch (Exception ex)
            {
                _isLoadingSettings = false;
            }
        }
        
        private string GetProjectRoot()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var parent1 = Directory.GetParent(baseDir);
            var parent2 = parent1?.Parent;
            var parent3 = parent2?.Parent;
            var parent4 = parent3?.Parent;
            return parent4?.FullName ?? baseDir;
        }

        private void SaveSettings()
        {
            try
            {
                if (_isLoadingSettings)
                {
                    return;
                }
                
                if (_settings == null)
                {
                    return;
                }

                _settings.AuthMode = _currentAuthMode;
                _settings.ServiceAccountPath = _serviceAccountPath ?? "";
                _settings.OAuthClientSecretPath = _oauthClientSecretPath ?? "";
                // JsonCredentialsPath removed - no longer saved (backward compat only)
                _settings.SpreadsheetId = TxtSpreadsheetId?.Text?.Trim() ?? "";
                _settings.SheetName = TxtSheetName?.Text?.Trim() ?? "";
                _settings.HardwareId = TxtHardwareId?.Text?.Trim() ?? "";

                _settings.Save();
            }
            catch (Exception ex)
            {
                // Log to Serilog only
                Serilog.Log.Warning($"Lỗi khi lưu settings: {ex.Message}");
            }
        }

        private void OnSettingChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (_isLoadingSettings) return;

            SaveSettings();
        }



        private void CmbMode_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (_isLoadingSettings) return;

            var selectedItem = CmbMode.SelectedItem as System.Windows.Controls.ComboBoxItem;
            if (selectedItem == null) return;

            var mode = selectedItem.Tag?.ToString() ?? "ServiceAccount";
            _currentAuthMode = mode;

            if (mode == "OAuth")
            {
                PanelServiceAccount.Visibility = System.Windows.Visibility.Collapsed;
                PanelOAuth.Visibility = System.Windows.Visibility.Visible;
            }
            else
            {
                PanelServiceAccount.Visibility = System.Windows.Visibility.Visible;
                PanelOAuth.Visibility = System.Windows.Visibility.Collapsed;
            }

            // Reset service khi đổi mode
            _sheetsService = null;

            SaveSettings();
        }

        private void BtnBrowseServiceAccount_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                Title = "Chọn file Service Account JSON"
            };

            if (dialog.ShowDialog() == true)
            {
                _serviceAccountPath = dialog.FileName;
                TxtServiceAccountPath.Text = _serviceAccountPath;

                // Reset service khi đổi credentials
                _sheetsService = null;

                // Auto-save settings
                SaveSettings();
            }
        }

        private void BtnBrowseOAuth_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                Title = "Chọn file OAuth Client Secret JSON"
            };

            if (dialog.ShowDialog() == true)
            {
                _oauthClientSecretPath = dialog.FileName;
                TxtOAuthPath.Text = _oauthClientSecretPath;

                // Reset service khi đổi credentials
                _sheetsService = null;

                // Auto-save settings
                SaveSettings();
            }
        }

        private void Log(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            var logMessage = $"[{timestamp}] {message}\n";

            // Ghi vào Serilog
            try
            {
                Serilog.Log.Information(message);
            }
            catch { }

            // Ghi vào UI
            Dispatcher.Invoke(() =>
            {
                TxtLog.Text += logMessage;
                LogScrollViewer.ScrollToEnd();
            });
        }

        private void BtnSaveSettings_Click(object sender, RoutedEventArgs e)
        {
            SaveSettings();
            TxtStatus.Text = "💾 Settings đã lưu";
            TxtStatus.Foreground = new SolidColorBrush(Colors.Green);
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            TxtLog.Text = "";
            TxtStatus.Text = "";
        }

        private async void BtnTestConnection_Click(object sender, RoutedEventArgs e)
        {
            DisableAllButtons();
            TxtStatus.Text = "⏳ Đang test connection...";
            TxtStatus.Foreground = new SolidColorBrush(Colors.Orange);

            try
            {
                Log("\n========================================");
                Log("🚀 TEST 1: KIỂM TRA KẾT NỐI GOOGLE API");
                Log("========================================");

                if (!ValidateInputs())
                {
                    TxtStatus.Text = "❌ Lỗi: Thiếu thông tin";
                    TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
                    return;
                }

                // Initialize service
                Log("\n--- Khởi tạo Google Sheets Service ---");
                var initSuccess = await InitializeGoogleSheetsAsync();
                if (!initSuccess)
                {
                    Log("❌ FAILED: Không thể khởi tạo service");
                    TxtStatus.Text = "❌ Lỗi khởi tạo service";
                    TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
                    return;
                }
                Log("✅ Service khởi tạo thành công");

                // Test connection by getting spreadsheet metadata
                Log("\n--- Ping Google Sheets API ---");
                var startPing = DateTime.Now;

                var spreadsheetId = TxtSpreadsheetId.Text.Trim();
                var metaRequest = _sheetsService!.Spreadsheets.Get(spreadsheetId);
                metaRequest.Fields = "spreadsheetId,properties.title";

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                var metadata = await metaRequest.ExecuteAsync(cts.Token);

                var pingDuration = (DateTime.Now - startPing).TotalSeconds;
                Log($"✅ Kết nối thành công trong {pingDuration:F2}s");
                Log($"   Spreadsheet Title: {metadata.Properties.Title}");
                Log($"   Spreadsheet ID: {metadata.SpreadsheetId}");

                Log("\n✅✅✅ TEST CONNECTION THÀNH CÔNG ✅✅✅");
                TxtStatus.Text = "✅ Connection OK!";
                TxtStatus.Foreground = new SolidColorBrush(Colors.Green);
            }
            catch (TaskCanceledException)
            {
                Log("❌ TIMEOUT: Không kết nối được Google API");
                Log("💡 Kiểm tra: Firewall, Proxy, VPN, DNS");
                TxtStatus.Text = "❌ Connection timeout";
                TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
            }
            catch (Google.GoogleApiException gex)
            {
                Log($"❌ GoogleApiException: {gex.HttpStatusCode}");
                Log($"   Message: {gex.Message}");
                if (gex.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    Log("💡 Spreadsheet ID không tồn tại hoặc không có quyền truy cập");
                }
                TxtStatus.Text = $"❌ API Error: {gex.HttpStatusCode}";
                TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
            }
            catch (Exception ex)
            {
                Log($"❌ Exception: {ex.GetType().Name}");
                Log($"   Message: {ex.Message}");
                TxtStatus.Text = "❌ Exception";
                TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
            }
            finally
            {
                EnableAllButtons();
            }
        }

        private async void BtnTestRead_Click(object sender, RoutedEventArgs e)
        {
            DisableAllButtons();
            TxtStatus.Text = "⏳ Đang test read...";
            TxtStatus.Foreground = new SolidColorBrush(Colors.Orange);

            try
            {
                Log("\n========================================");
                Log("🚀 TEST 2: KIỂM TRA QUYỀN ĐỌC SHEET");
                Log("========================================");

                if (!ValidateInputs())
                {
                    TxtStatus.Text = "❌ Lỗi: Thiếu thông tin";
                    TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
                    return;
                }

                // Initialize if needed
                if (_sheetsService == null)
                {
                    Log("\n--- Khởi tạo Google Sheets Service ---");
                    var initSuccess = await InitializeGoogleSheetsAsync();
                    if (!initSuccess)
                    {
                        Log("❌ FAILED: Không thể khởi tạo service");
                        TxtStatus.Text = "❌ Lỗi khởi tạo service";
                        TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
                        return;
                    }
                }

                // Test read
                Log("\n--- Đọc dữ liệu từ Sheet ---");
                var spreadsheetId = TxtSpreadsheetId.Text.Trim();
                var sheetName = TxtSheetName.Text.Trim();
                var range = $"{sheetName}!A:I";

                Log($"📤 GET request: {range}");
                var startRead = DateTime.Now;

                var request = _sheetsService!.Spreadsheets.Values.Get(spreadsheetId, range);
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(REQUEST_TIMEOUT_SECONDS));
                var response = await request.ExecuteAsync(cts.Token);

                var readDuration = (DateTime.Now - startRead).TotalSeconds;
                var rowCount = response.Values?.Count ?? 0;

                Log($"✅ Đọc thành công trong {readDuration:F2}s");
                Log($"   Range: {response.Range}");
                Log($"   Số dòng: {rowCount}");

                if (rowCount > 0)
                {
                    Log($"   Dòng đầu tiên ({response.Values![0].Count} cột):");
                    for (int i = 0; i < Math.Min(response.Values[0].Count, 9); i++)
                    {
                        var colName = (char)('A' + i);
                        var value = response.Values[0][i]?.ToString() ?? "(trống)";
                        Log($"      {colName}: {value}");
                    }
                }

                Log("\n✅✅✅ TEST READ THÀNH CÔNG ✅✅✅");
                TxtStatus.Text = $"✅ Read OK! ({rowCount} rows)";
                TxtStatus.Foreground = new SolidColorBrush(Colors.Green);
            }
            catch (TaskCanceledException)
            {
                Log("❌ TIMEOUT: Request đọc Sheet bị timeout");
                TxtStatus.Text = "❌ Read timeout";
                TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
            }
            catch (Google.GoogleApiException gex)
            {
                Log($"❌ GoogleApiException: {gex.HttpStatusCode}");
                Log($"   Message: {gex.Message}");
                if (gex.HttpStatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    Log("💡 Service account không có quyền READ trên Sheet này");
                }
                else if (gex.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    Log("💡 Sheet name không tồn tại trong Spreadsheet");
                }
                TxtStatus.Text = $"❌ API Error: {gex.HttpStatusCode}";
                TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
            }
            catch (Exception ex)
            {
                Log($"❌ Exception: {ex.GetType().Name}");
                Log($"   Message: {ex.Message}");
                TxtStatus.Text = "❌ Exception";
                TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
            }
            finally
            {
                EnableAllButtons();
            }
        }

        private async void BtnTestWrite_Click(object sender, RoutedEventArgs e)
        {
            DisableAllButtons();
            TxtStatus.Text = "⏳ Đang test write...";
            TxtStatus.Foreground = new SolidColorBrush(Colors.Orange);

            try
            {
                Log("\n========================================");
                Log("🚀 TEST 3: KIỂM TRA QUYỀN GHI SHEET");
                Log("========================================");

                if (!ValidateInputs())
                {
                    TxtStatus.Text = "❌ Lỗi: Thiếu thông tin";
                    TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
                    return;
                }

                var hardwareId = TxtHardwareId.Text.Trim();
                if (string.IsNullOrEmpty(hardwareId))
                {
                    Log("❌ ERROR: Hardware ID không được để trống");
                    TxtStatus.Text = "❌ Lỗi: Hardware ID trống";
                    TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
                    return;
                }

                // Initialize if needed
                if (_sheetsService == null)
                {
                    Log("\n--- Khởi tạo Google Sheets Service ---");
                    var initSuccess = await InitializeGoogleSheetsAsync();
                    if (!initSuccess)
                    {
                        Log("❌ FAILED: Không thể khởi tạo service");
                        TxtStatus.Text = "❌ Lỗi khởi tạo service";
                        TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
                        return;
                    }
                }

                // Write to Sheet
                Log("\n--- Ghi dữ liệu vào Sheet ---");
                var writeSuccess = await WriteAutoTrialAsync(hardwareId);

                if (writeSuccess)
                {
                    Log("\n✅✅✅ TEST WRITE THÀNH CÔNG ✅✅✅");
                    TxtStatus.Text = "✅ Write OK!";
                    TxtStatus.Foreground = new SolidColorBrush(Colors.Green);
                }
                else
                {
                    Log("\n❌❌❌ TEST WRITE THẤT BẠI ❌❌❌");
                    TxtStatus.Text = "❌ Write failed";
                    TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
                }
            }
            catch (Exception ex)
            {
                Log($"\n❌ EXCEPTION: {ex.GetType().Name}");
                Log($"   Message: {ex.Message}");
                TxtStatus.Text = "❌ Exception";
                TxtStatus.Foreground = new SolidColorBrush(Colors.Red);
            }
            finally
            {
                EnableAllButtons();
            }
        }

        private bool ValidateInputs()
        {
            if (_currentAuthMode == "ServiceAccount")
            {
                if (string.IsNullOrEmpty(_serviceAccountPath) || !File.Exists(_serviceAccountPath))
                {
                    Log("❌ ERROR: Chưa chọn file Service Account JSON hoặc file không tồn tại");
                    return false;
                }
            }
            else if (_currentAuthMode == "OAuth")
            {
                if (string.IsNullOrEmpty(_oauthClientSecretPath) || !File.Exists(_oauthClientSecretPath))
                {
                    Log("❌ ERROR: Chưa chọn file OAuth Client Secret JSON hoặc file không tồn tại");
                    return false;
                }
            }

            if (string.IsNullOrEmpty(TxtSpreadsheetId.Text.Trim()))
            {
                Log("❌ ERROR: Spreadsheet ID không được để trống");
                return false;
            }

            if (string.IsNullOrEmpty(TxtSheetName.Text.Trim()))
            {
                Log("❌ ERROR: Sheet Name không được để trống");
                return false;
            }

            return true;
        }

        private void DisableAllButtons()
        {
            BtnTestConnection.IsEnabled = false;
            BtnTestRead.IsEnabled = false;
            BtnTestWrite.IsEnabled = false;
        }

        private void EnableAllButtons()
        {
            BtnTestConnection.IsEnabled = true;
            BtnTestRead.IsEnabled = true;
            BtnTestWrite.IsEnabled = true;
        }

        private async Task<bool> InitializeGoogleSheetsAsync()
        {
            try
            {
                var startTime = DateTime.Now;

                if (_currentAuthMode == "ServiceAccount")
                {
                    return await InitializeServiceAccountAsync(startTime);
                }
                else if (_currentAuthMode == "OAuth")
                {
                    return await InitializeOAuthAsync(startTime);
                }
                else
                {
                    Log($"❌ Unknown auth mode: {_currentAuthMode}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log($"❌ Exception trong InitializeGoogleSheetsAsync:");
                Log($"   Type: {ex.GetType().Name}");
                Log($"   Message: {ex.Message}");
                return false;
            }
        }

        private Task<bool> InitializeServiceAccountAsync(DateTime startTime)
        {
            if (string.IsNullOrEmpty(_serviceAccountPath) || !File.Exists(_serviceAccountPath))
            {
                Log($"❌ Service Account file không tồn tại: {_serviceAccountPath}");
                return Task.FromResult(false);
            }

            Log($"📂 Đang load Service Account: {Path.GetFileName(_serviceAccountPath)}");

            Log("🔧 Đang khởi tạo GoogleCredential...");
            GoogleCredential credential;
            using (var stream = new FileStream(_serviceAccountPath, FileMode.Open, FileAccess.Read))
            {
                credential = GoogleCredential.FromStream(stream)
                    .CreateScoped(SheetsService.Scope.Spreadsheets);
            }
            Log("✅ GoogleCredential đã được tạo");

            Log("🔧 Đang khởi tạo SheetsService...");
            _sheetsService = new SheetsService(new BaseClientService.Initializer()
            {
                HttpClientInitializer = credential,
                ApplicationName = "TestSheetApp"
            });

            var duration = (DateTime.Now - startTime).TotalSeconds;
            Log($"✅ SheetsService khởi tạo thành công trong {duration:F2}s");

            return Task.FromResult(true);
        }

        private async Task<bool> InitializeOAuthAsync(DateTime startTime)
        {
            if (string.IsNullOrEmpty(_oauthClientSecretPath) || !File.Exists(_oauthClientSecretPath))
            {
                Log($"❌ OAuth Client Secret file không tồn tại: {_oauthClientSecretPath}");
                return false;
            }

            Log($"📂 Đang load OAuth Client Secret: {Path.GetFileName(_oauthClientSecretPath)}");

            try
            {
                Log("🔧 Đang khởi tạo OAuth 2.0 flow...");

                UserCredential credential;
                using (var stream = new FileStream(_oauthClientSecretPath, FileMode.Open, FileAccess.Read))
                {
                    var secrets = GoogleClientSecrets.FromStream(stream).Secrets;

                    credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                        secrets,
                        new[] { SheetsService.Scope.Spreadsheets },
                        "user",
                        CancellationToken.None,
                        new Google.Apis.Util.Store.FileDataStore(TOKEN_FILE, true));
                }

                Log("✅ OAuth authorization thành công");

                Log("🔧 Đang khởi tạo SheetsService...");
                _sheetsService = new SheetsService(new BaseClientService.Initializer()
                {
                    HttpClientInitializer = credential,
                    ApplicationName = "TestSheetApp"
                });

                var duration = (DateTime.Now - startTime).TotalSeconds;
                Log($"✅ SheetsService khởi tạo thành công trong {duration:F2}s");

                return true;
            }
            catch (Exception ex)
            {
                Log($"❌ OAuth initialization failed:");
                Log($"   Type: {ex.GetType().Name}");
                Log($"   Message: {ex.Message}");
                return false;
            }
        }

        private async Task<bool> WriteAutoTrialAsync(string hardwareId)
        {
            try
            {
                if (_sheetsService == null)
                {
                    Log("❌ SheetsService chưa được khởi tạo");
                    return false;
                }

                var spreadsheetId = TxtSpreadsheetId.Text.Trim();
                var sheetName = TxtSheetName.Text.Trim();

                var startTime = DateTime.Now;
                var endTime = startTime.AddMinutes(1); // Trial 1 phút
                var ip = GetLocalIPAddress();

                Log($"📝 Chuẩn bị dữ liệu ghi vào các cột:");
                Log($"   Cột A: {startTime:yyyy-MM-dd HH:mm:ss}");
                Log($"   Cột B: (trống)");
                Log($"   Cột C: {hardwareId}");
                Log($"   Cột D: (trống)");
                Log($"   Cột E: {endTime:yyyy-MM-dd HH:mm:ss}");
                Log($"   Cột F: Trial");
                Log($"   Cột G: (trống)");
                Log($"   Cột H: WPF Test App");
                Log($"   Cột I: {ip}");

                var values = new ValueRange
                {
                    Values = new System.Collections.Generic.List<System.Collections.Generic.IList<object>>
                    {
                        new System.Collections.Generic.List<object>
                        {
                            startTime.ToString("yyyy-MM-dd HH:mm:ss"), // Cột A
                            "", // Cột B
                            hardwareId, // Cột C
                            "", // Cột D
                            endTime.ToString("yyyy-MM-dd HH:mm:ss"), // Cột E
                            "Trial", // Cột F
                            "", // Cột G
                            "WPF Test App", // Cột H
                            ip // Cột I
                        }
                    }
                };

                var range = $"{sheetName}!A:I";
                Log($"📤 Tạo append request:");
                Log($"   SpreadsheetID: {spreadsheetId}");
                Log($"   Range: {range}");

                var request = _sheetsService.Spreadsheets.Values.Append(
                    values,
                    spreadsheetId,
                    range);
                request.ValueInputOption = SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.USERENTERED;

                Log($"📤 Đang gửi request tới Google Sheets API...");
                Log($"⏱️  Timeout: {REQUEST_TIMEOUT_SECONDS}s");

                var requestStartTime = DateTime.Now;
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(REQUEST_TIMEOUT_SECONDS));

                try
                {
                    var response = await request.ExecuteAsync(cts.Token);
                    
                    var requestDuration = (DateTime.Now - requestStartTime).TotalSeconds;
                    Log($"✅ Request hoàn thành trong {requestDuration:F2}s");
                    Log($"📊 Response:");
                    Log($"   UpdatedRange: {response.Updates.UpdatedRange}");
                    Log($"   UpdatedRows: {response.Updates.UpdatedRows}");
                    Log($"   UpdatedColumns: {response.Updates.UpdatedColumns}");
                    Log($"   UpdatedCells: {response.Updates.UpdatedCells}");

                    return true;
                }
                catch (TaskCanceledException)
                {
                    var duration = (DateTime.Now - requestStartTime).TotalSeconds;
                    Log($"⏱️ REQUEST TIMEOUT sau {duration:F2}s");
                    Log("❌ Request bị hủy do vượt quá thời gian chờ");
                    return false;
                }
                catch (Google.GoogleApiException gex)
                {
                    var duration = (DateTime.Now - requestStartTime).TotalSeconds;
                    Log($"❌ GoogleApiException sau {duration:F2}s:");
                    Log($"   StatusCode: {gex.HttpStatusCode}");
                    Log($"   Message: {gex.Message}");
                    Log($"   Error: {gex.Error?.Message}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log($"❌ Exception trong WriteAutoTrialAsync:");
                Log($"   Type: {ex.GetType().Name}");
                Log($"   Message: {ex.Message}");
                Log($"   StackTrace: {ex.StackTrace}");
                return false;
            }
        }

        private string GetLocalIPAddress()
        {
            try
            {
                var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
                var ip = host.AddressList
                    .FirstOrDefault(ip => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
                return ip?.ToString() ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }
    }
}

