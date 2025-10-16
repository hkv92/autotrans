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

namespace TestSheetApp
{
    public partial class MainWindow : Window
    {
        private const int REQUEST_TIMEOUT_SECONDS = 30;
        private SheetsService? _sheetsService;
        private string? _credentialsPath;
        private AppSettings _settings = new AppSettings();
        private bool _isLoadingSettings = false;

        public MainWindow()
        {
            try
            {
                InitializeComponent();
                Log("✅ App khởi động thành công");
                Log($"📂 Working Directory: {Environment.CurrentDirectory}");

                // Attach TextChanged events
                TxtSpreadsheetId.TextChanged += OnSettingChanged;
                TxtSheetName.TextChanged += OnSettingChanged;
                TxtHardwareId.TextChanged += OnSettingChanged;

                // Load settings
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

        private void LoadSettings()
        {
            try
            {
                _isLoadingSettings = true;

                _settings = AppSettings.Load();

                // Apply settings to UI
                if (!string.IsNullOrEmpty(_settings.JsonCredentialsPath))
                {
                    _credentialsPath = _settings.JsonCredentialsPath;
                    TxtJsonPath.Text = _credentialsPath;
                    Log($"✅ Loaded credentials từ settings: {Path.GetFileName(_credentialsPath)}");
                }
                else
                {
                    // Không tự động tìm credentials - để trống
                    Log("📋 Chưa có credentials. Vui lòng click Browse để chọn file JSON.");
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

                Log("📋 Settings đã được load");

                _isLoadingSettings = false;
            }
            catch (Exception ex)
            {
                Log($"⚠️ Lỗi khi load settings: {ex.Message}");
                _isLoadingSettings = false;
            }
        }

        private void SaveSettings()
        {
            try
            {
                if (_isLoadingSettings) return;
                if (_settings == null) return;

                _settings.JsonCredentialsPath = _credentialsPath ?? "";
                _settings.SpreadsheetId = TxtSpreadsheetId?.Text?.Trim() ?? "";
                _settings.SheetName = TxtSheetName?.Text?.Trim() ?? "";
                _settings.HardwareId = TxtHardwareId?.Text?.Trim() ?? "";

                _settings.Save();
            }
            catch (Exception ex)
            {
                Log($"⚠️ Lỗi khi lưu settings: {ex.Message}");
            }
        }

        private void OnSettingChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (_isLoadingSettings) return;

            SaveSettings();
        }

        private void AutoFindCredentials()
        {
            try
            {
                // Thử nhiều đường dẫn khác nhau
                var searchPaths = new[]
                {
                    // Từ bin/Debug/net8.0-windows lên project root rồi lên autotrans root
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "..", "json key"),
                    // Từ working directory
                    Path.Combine(Environment.CurrentDirectory, "..", "json key"),
                    // Trực tiếp từ working directory
                    Path.Combine(Environment.CurrentDirectory, "json key")
                };

                foreach (var searchPath in searchPaths)
                {
                    try
                    {
                        var credPath = Path.GetFullPath(searchPath);
                        if (Directory.Exists(credPath))
                        {
                            var jsonFiles = Directory.GetFiles(credPath, "*.json");
                            if (jsonFiles.Length > 0)
                            {
                                _credentialsPath = jsonFiles[0];
                                TxtJsonPath.Text = _credentialsPath;
                                Log($"✅ Tự động tìm thấy credentials: {Path.GetFileName(_credentialsPath)}");
                                return;
                            }
                        }
                    }
                    catch
                    {
                        // Thử path tiếp theo
                    }
                }

                Log("⚠️ Không tìm thấy credentials tự động. Vui lòng click Browse để chọn file.");
            }
            catch (Exception ex)
            {
                Log($"⚠️ Lỗi khi tìm credentials: {ex.Message}");
            }
        }

        private void BtnBrowseJson_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                Title = "Chọn file JSON credentials"
            };

            if (dialog.ShowDialog() == true)
            {
                _credentialsPath = dialog.FileName;
                TxtJsonPath.Text = _credentialsPath;
                Log($"✅ Đã chọn credentials: {Path.GetFileName(_credentialsPath)}");

                // Reset service khi đổi credentials
                _sheetsService = null;

                // Auto-save settings
                SaveSettings();
                Log("💾 Settings tự động lưu");
            }
        }

        private void Log(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            var logMessage = $"[{timestamp}] {message}\n";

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
            if (string.IsNullOrEmpty(_credentialsPath) || !File.Exists(_credentialsPath))
            {
                Log("❌ ERROR: Chưa chọn file JSON credentials hoặc file không tồn tại");
                return false;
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

                if (string.IsNullOrEmpty(_credentialsPath) || !File.Exists(_credentialsPath))
                {
                    Log($"❌ Credentials file không tồn tại: {_credentialsPath}");
                    return false;
                }

                Log($"📂 Đang load credentials: {Path.GetFileName(_credentialsPath)}");

                // Initialize service
                Log("🔧 Đang khởi tạo GoogleCredential...");
                GoogleCredential credential;
                using (var stream = new FileStream(_credentialsPath, FileMode.Open, FileAccess.Read))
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

                return true;
            }
            catch (Exception ex)
            {
                Log($"❌ Exception trong InitializeGoogleSheetsAsync:");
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

