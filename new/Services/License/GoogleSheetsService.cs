using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Google;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Google.Apis.Services;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Services.License;

/// <summary>
/// Service để ghi dữ liệu license lên Google Sheets
/// Sử dụng Service Account để authenticate
/// </summary>
public class GoogleSheetsService
{
    private readonly ILogger<GoogleSheetsService> _logger;
    private SheetsService? _sheetsService;
    
    private const string SPREADSHEET_ID = "16q3Fj9uB51YLzMuomQxLbC28oVwp7iDjaDIEOsXvn-c";
    private const string SHEET_NAME = "AutoTrans_Licenses";
    private const int REQUEST_TIMEOUT_SECONDS = 30; // Timeout cho mọi request
    private readonly string _credentialsPath;

    public GoogleSheetsService(ILogger<GoogleSheetsService> logger)
    {
        _logger = logger;
        
        // Tìm credentials file trong thư mục json key/
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var projectRoot = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", ".."));
        _credentialsPath = Path.Combine(projectRoot, "json key");
        
        _logger.LogInformation("📂 SHEETS: Credentials path: {Path}", _credentialsPath);
    }

    /// <summary>
    /// Initialize Google Sheets service với Service Account credentials
    /// </summary>
    private async Task<bool> InitializeAsync()
    {
        try
        {
            if (_sheetsService != null)
                return true;

            _logger.LogInformation("🔧 SHEETS: Initializing Google Sheets service...");

            // Tìm file JSON credentials
            if (!Directory.Exists(_credentialsPath))
            {
                _logger.LogError("❌ SHEETS: Credentials directory not found: {Path}", _credentialsPath);
                return false;
            }

            var jsonFiles = Directory.GetFiles(_credentialsPath, "*.json");
            if (jsonFiles.Length == 0)
            {
                _logger.LogError("❌ SHEETS: No JSON credentials file found in {Path}", _credentialsPath);
                return false;
            }

            var credentialFile = jsonFiles[0];
            _logger.LogInformation("📂 SHEETS: Using credentials: {File}", Path.GetFileName(credentialFile));

            // Load Service Account credentials
            GoogleCredential credential;
            using (var stream = new FileStream(credentialFile, FileMode.Open, FileAccess.Read))
            {
                credential = GoogleCredential.FromStream(stream)
                    .CreateScoped(SheetsService.Scope.Spreadsheets);
            }

            // Tạo Sheets service
            _sheetsService = new SheetsService(new BaseClientService.Initializer()
            {
                HttpClientInitializer = credential,
                ApplicationName = "AutoTrans License System"
            });

            _logger.LogInformation("✅ SHEETS: Google Sheets service initialized");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SHEETS: Failed to initialize Google Sheets service");
            return false;
        }
    }

    /// <summary>
    /// Ghi thông tin trial tự động khi cài app (không cần email)
    /// </summary>
    public async Task<bool> WriteAutoTrialAsync(string hardwareId)
    {
        try
        {
            var startInitTime = DateTime.Now;
            _logger.LogInformation("🔧 SHEETS: Starting initialization for WriteAutoTrialAsync...");
            
            if (!await InitializeAsync())
            {
                _logger.LogWarning("⚠️ SHEETS: Initialization failed");
                return false;
            }

            var initDuration = (DateTime.Now - startInitTime).TotalSeconds;
            _logger.LogInformation("✅ SHEETS: Initialization completed in {Duration}s", initDuration);
            _logger.LogInformation("📝 SHEETS: Writing auto trial - HW: {HardwareId}", hardwareId);

            var startTime = DateTime.Now;
            var endTime = startTime.AddMinutes(TrialManager.TRIAL_MINUTES); // Dùng từ TrialManager (single source of truth)

            var values = new ValueRange
            {
                Values = new List<IList<object>>
                {
                    new List<object>
                    {
                        startTime.ToString("yyyy-MM-dd HH:mm:ss"), // Timestamp (A) - Start Time
                        "", // Email (B) - empty for trial
                        hardwareId, // Hardware_ID (C)
                        "", // Key (D) - empty for trial
                        endTime.ToString("yyyy-MM-dd HH:mm:ss"), // Expiry_Time (E) - End Time
                        "Trial", // Status (F)
                        "", // Pro_Time (G)
                        "Auto trial registration", // Payment_Note (H)
                        GetLocalIPAddress() // IP Address (I)
                    }
                }
            };

            var request = _sheetsService!.Spreadsheets.Values.Append(
                values,
                SPREADSHEET_ID,
                $"{SHEET_NAME}!A:I");
            request.ValueInputOption = SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.USERENTERED;

            var startRequestTime = DateTime.Now;
            _logger.LogInformation("📤 SHEETS: Sending append request to Google Sheets...");
            _logger.LogInformation("📤 SHEETS: SpreadsheetID={SpreadsheetId}, Range={Range}", SPREADSHEET_ID, $"{SHEET_NAME}!A:I");
            
            // Timeout theo constant
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(REQUEST_TIMEOUT_SECONDS));
            
            try
            {
                var response = await request.ExecuteAsync(cts.Token);
                
                var requestDuration = (DateTime.Now - startRequestTime).TotalSeconds;
                _logger.LogInformation("✅ SHEETS: Auto trial written - StartTime: {Start}, EndTime: {End}, RequestDuration: {Duration}s", 
                    startTime, endTime, requestDuration);
                _logger.LogInformation("✅ SHEETS: Response UpdatedRange={UpdatedRange}, UpdatedRows={UpdatedRows}", 
                    response.Updates.UpdatedRange, response.Updates.UpdatedRows);
                return true;
            }
            catch (TaskCanceledException tcex)
            {
                var duration = (DateTime.Now - startRequestTime).TotalSeconds;
                _logger.LogError("⏱️ SHEETS: Request TIMEOUT after {Duration}s - TaskCanceledException", duration);
                _logger.LogError(tcex, "⏱️ SHEETS: TaskCanceledException details");
                throw;
            }
            catch (Google.GoogleApiException gex)
            {
                _logger.LogError("🚫 SHEETS: Google API Exception - StatusCode={StatusCode}, Message={Message}", 
                    gex.HttpStatusCode, gex.Message);
                _logger.LogError(gex, "🚫 SHEETS: Google API Exception details");
                
                if (gex.Error != null)
                {
                    _logger.LogError("🚫 SHEETS: Error Code={Code}, Errors={Errors}", 
                        gex.Error.Code, string.Join(", ", gex.Error.Errors?.Select(e => $"{e.Reason}: {e.Message}") ?? Array.Empty<string>()));
                }
                throw;
            }
            catch (HttpRequestException hex)
            {
                _logger.LogError(hex, "🌐 SHEETS: HTTP Request Exception - Network issue or DNS problem");
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SHEETS: Failed to write auto trial - ExceptionType={Type}", ex.GetType().Name);
            return false;
        }
    }

    /// <summary>
    /// Check status theo mã máy (hardware ID) với timeout
    /// Returns: (found, status, startTime, endTime, email)
    /// </summary>
    public async Task<(bool found, string? status, DateTime? startTime, DateTime? endTime, string? email)> 
        CheckStatusByHardwareAsync(string hardwareId)
    {
        _logger.LogInformation("🔍 SHEETS: CheckStatusByHardwareAsync START - HW: {HardwareId}", hardwareId);
        
        // Wrap toàn bộ logic trong Task.Run với timeout
        var checkTask = Task.Run(async () => await CheckStatusByHardwareInternalAsync(hardwareId));
        
        if (await Task.WhenAny(checkTask, Task.Delay(TimeSpan.FromSeconds(REQUEST_TIMEOUT_SECONDS))) == checkTask)
        {
            // Task completed before timeout
            var result = await checkTask;
            _logger.LogInformation("✅ SHEETS: CheckStatusByHardwareAsync COMPLETED - Found={Found}", result.found);
            return result;
        }
        else
        {
            // Timeout
            _logger.LogError("⏱️ SHEETS: CheckStatusByHardwareAsync TIMEOUT after {Timeout}s", REQUEST_TIMEOUT_SECONDS);
            return (false, null, null, null, null);
        }
    }

    /// <summary>
    /// Internal method để check status (không có timeout wrapper)
    /// </summary>
    private async Task<(bool found, string? status, DateTime? startTime, DateTime? endTime, string? email)> 
        CheckStatusByHardwareInternalAsync(string hardwareId)
    {
        try
        {
            if (!await InitializeAsync())
            {
                _logger.LogWarning("⚠️ SHEETS: Initialize failed");
                return (false, null, null, null, null);
            }

            _logger.LogInformation("📤 SHEETS: Sending GET request - SpreadsheetID={SpreadsheetId}", SPREADSHEET_ID);

            var range = $"{SHEET_NAME}!A:I";
            var request = _sheetsService!.Spreadsheets.Values.Get(SPREADSHEET_ID, range);
            var response = await request.ExecuteAsync();

            _logger.LogInformation("✅ SHEETS: GET request SUCCESS");

            if (response.Values == null || response.Values.Count < 2)
            {
                _logger.LogInformation("📂 SHEETS: Sheet is empty or only has header");
                return (false, null, null, null, null);
            }

            _logger.LogInformation("📊 SHEETS: Found {RowCount} rows, searching for HW...", response.Values.Count - 1);

            // Tìm row theo Hardware_ID (column C = index 2)
            for (int i = 1; i < response.Values.Count; i++) // Skip header
            {
                var row = response.Values[i];
                if (row.Count < 6) continue;

                var existingHardwareId = row[2]?.ToString()?.Trim();
                
                if (existingHardwareId == hardwareId)
                {
                    var startTimeStr = row[0]?.ToString()?.Trim();
                    var email = row.Count > 1 ? row[1]?.ToString()?.Trim() : "";
                    var status = row.Count > 5 ? row[5]?.ToString()?.Trim() : "";
                    var endTimeStr = row.Count > 4 ? row[4]?.ToString()?.Trim() : "";

                    DateTime? startTime = null;
                    DateTime? endTime = null;

                    if (!string.IsNullOrEmpty(startTimeStr) && DateTime.TryParse(startTimeStr, out var parsedStart))
                        startTime = parsedStart;

                    if (!string.IsNullOrEmpty(endTimeStr) && DateTime.TryParse(endTimeStr, out var parsedEnd))
                        endTime = parsedEnd;

                    _logger.LogInformation("✅ SHEETS: FOUND at row {Row} - Status={Status}", i + 1, status);

                    return (true, status, startTime, endTime, email);
                }
            }

            _logger.LogInformation("📂 SHEETS: Hardware NOT FOUND in {RowCount} rows", response.Values.Count - 1);
            return (false, null, null, null, null);
        }
        catch (Google.GoogleApiException gex)
        {
            _logger.LogError("🚫 SHEETS: Google API Exception - StatusCode={StatusCode}, Message={Message}", 
                gex.HttpStatusCode, gex.Message);
            return (false, null, null, null, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SHEETS: Exception in CheckStatusByHardwareInternalAsync");
            return (false, null, null, null, null);
        }
    }

    /// <summary>
    /// Ghi thông tin trial vào Google Sheets (legacy - giữ lại cho tương thích)
    /// </summary>
    public async Task<bool> WriteTrialDataAsync(string email, string hardwareId)
    {
        try
        {
            if (!await InitializeAsync())
                return false;

            _logger.LogInformation("📝 SHEETS: Writing trial data - Email: {Email}, HW: {HardwareId}", 
                email, hardwareId);

            var values = new ValueRange
            {
                Values = new List<IList<object>>
                {
                    new List<object>
                    {
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                        email,
                        hardwareId,
                        "", // Key (empty for trial)
                        "", // Expiry Time
                        "Trial", // Status
                        "", // Activated Time
                        "", // Payment Note
                        GetLocalIPAddress() // IP Address
                    }
                }
            };

            var request = _sheetsService!.Spreadsheets.Values.Append(
                values,
                SPREADSHEET_ID,
                $"{SHEET_NAME}!A:N");
            request.ValueInputOption = SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.USERENTERED;

            var response = await request.ExecuteAsync();
            _logger.LogInformation("✅ SHEETS: Trial data written - Updates: {Updates}", 
                response.Updates?.UpdatedRows);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SHEETS: Failed to write trial data");
            return false;
        }
    }

    /// <summary>
    /// Ghi activation request (email + key) vào Google Sheets
    /// </summary>
    public async Task<bool> WriteActivationRequestAsync(string email, string hardwareId, string key, DateTime expiryTime)
    {
        try
        {
            if (!await InitializeAsync())
                return false;

            _logger.LogInformation("📝 SHEETS: Writing activation request - Email: {Email}, Key: {Key}", 
                email, key);

            var values = new ValueRange
            {
                Values = new List<IList<object>>
                {
                    new List<object>
                    {
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                        email,
                        hardwareId,
                        key,
                        expiryTime.ToString("yyyy-MM-dd HH:mm:ss"),
                        "Pending", // Status
                        "", // Activated Time
                        "User requested key", // Payment Note
                        GetLocalIPAddress()
                    }
                }
            };

            var request = _sheetsService!.Spreadsheets.Values.Append(
                values,
                SPREADSHEET_ID,
                $"{SHEET_NAME}!A:N");
            request.ValueInputOption = SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.USERENTERED;

            var response = await request.ExecuteAsync();
            _logger.LogInformation("✅ SHEETS: Activation request written - Updates: {Updates}", 
                response.Updates?.UpdatedRows);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SHEETS: Failed to write activation request");
            return false;
        }
    }

    /// <summary>
    /// Cập nhật status = "Pro" sau khi user nhập key thành công
    /// </summary>
    public async Task<bool> UpdateProStatusAsync(string email, string hardwareId)
    {
        try
        {
            if (!await InitializeAsync())
                return false;

            _logger.LogInformation("📝 SHEETS: Updating activation status - Email: {Email}", email);

            // Tìm row của email + hardwareId
            var range = $"{SHEET_NAME}!A:N";
            var request = _sheetsService!.Spreadsheets.Values.Get(SPREADSHEET_ID, range);
            var response = await request.ExecuteAsync();

            if (response.Values == null || response.Values.Count == 0)
            {
                _logger.LogWarning("⚠️ SHEETS: No data found to update");
                return false;
            }

            // Tìm row matching email + hardwareId
            int rowIndex = -1;
            for (int i = 0; i < response.Values.Count; i++)
            {
                var row = response.Values[i];
                if (row.Count >= 3 && 
                    row[1].ToString() == email && 
                    row[2].ToString() == hardwareId)
                {
                    rowIndex = i + 1; // Sheet rows are 1-based
                    break;
                }
            }

            if (rowIndex == -1)
            {
                _logger.LogWarning("⚠️ SHEETS: Row not found for email: {Email}", email);
                return false;
            }

            // Update status và pro time
            var updateValues = new ValueRange
            {
                Values = new List<IList<object>>
                {
                    new List<object>
                    {
                        "Pro", // Status (column F)
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") // Pro Time (column G)
                    }
                }
            };

            var updateRequest = _sheetsService.Spreadsheets.Values.Update(
                updateValues,
                SPREADSHEET_ID,
                $"{SHEET_NAME}!F{rowIndex}:G{rowIndex}");
            updateRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;

            var updateResponse = await updateRequest.ExecuteAsync();
            _logger.LogInformation("✅ SHEETS: Status updated - Row: {Row}, Updates: {Updates}", 
                rowIndex, updateResponse.UpdatedCells);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SHEETS: Failed to update activation status");
            return false;
        }
    }

    /// <summary>
    /// Ghi đè activation request cũ (email + hardware trùng nhưng chưa kích hoạt)
    /// Update: Key, Expiry Time, Timestamp, Status = Pending
    /// </summary>
    public async Task<bool> UpdatePendingActivationRequestAsync(string email, string hardwareId, string newKey, DateTime newExpiryTime)
    {
        try
        {
            if (!await InitializeAsync())
                return false;

            _logger.LogInformation("🔄 SHEETS: Updating pending request - Email: {Email}, NewKey: {Key}", 
                email, newKey);

            // Tìm row của email + hardwareId
            var range = $"{SHEET_NAME}!A:N";
            var request = _sheetsService!.Spreadsheets.Values.Get(SPREADSHEET_ID, range);
            var response = await request.ExecuteAsync();

            if (response.Values == null || response.Values.Count == 0)
            {
                _logger.LogWarning("⚠️ SHEETS: No data found to update");
                return false;
            }

            // Tìm row matching email ONLY (không check hardware ID vì có thể khác)
            int rowIndex = -1;
            for (int i = 1; i < response.Values.Count; i++)
            {
                var row = response.Values[i];
                if (row.Count >= 2 && 
                    row[1].ToString()?.Trim().Equals(email, StringComparison.OrdinalIgnoreCase) == true)
                {
                    rowIndex = i + 1; // Sheet rows are 1-based
                    _logger.LogInformation("🔍 SHEETS: Found email at row {Row}, will overwrite with new hardware", rowIndex);
                    break;
                }
            }

            if (rowIndex == -1)
            {
                _logger.LogWarning("⚠️ SHEETS: Row not found for email: {Email}", email);
                return false;
            }

            // Update: Timestamp (A), Key (D), Expiry (E), Status=Pending (F), Clear Pro Time (G)
            var updateValues = new ValueRange
            {
                Values = new List<IList<object>>
                {
                    new List<object>
                    {
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), // Timestamp (A)
                        email, // Email (B) - keep same
                        hardwareId, // Hardware ID (C) - keep same
                        newKey, // Key (D) - NEW
                        newExpiryTime.ToString("yyyy-MM-dd HH:mm:ss"), // Expiry Time (E) - NEW
                        "Pending", // Status (F) - Reset to Pending
                        "", // Pro Time (G) - Clear
                        "Re-registration (pending overwrite)", // Payment Note (H)
                        GetLocalIPAddress() // IP Address (I)
                    }
                }
            };

            var updateRequest = _sheetsService.Spreadsheets.Values.Update(
                updateValues,
                SPREADSHEET_ID,
                $"{SHEET_NAME}!A{rowIndex}:I{rowIndex}");
            updateRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;

            var updateResponse = await updateRequest.ExecuteAsync();
            _logger.LogInformation("✅ SHEETS: Pending request updated - Row: {Row}, Updates: {Updates}", 
                rowIndex, updateResponse.UpdatedCells);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SHEETS: Failed to update pending request");
            return false;
        }
    }

    /// <summary>
    /// Xóa registration từ Google Sheets (dùng khi timeout 10 phút)
    /// </summary>
    public async Task<bool> DeleteActivationRequestAsync(string email, string hardwareId)
    {
        try
        {
            if (!await InitializeAsync() || _sheetsService == null)
                return false;

            _logger.LogInformation("🗑️ SHEETS: Deleting registration - Email: {Email}, HW: {HardwareId}", email, hardwareId);

            // Tìm row chứa email + hardwareId
            var range = $"{SHEET_NAME}!A:H";
            var request = _sheetsService.Spreadsheets.Values.Get(SPREADSHEET_ID, range);
            var response = await request.ExecuteAsync();
            var values = response.Values;

            if (values == null || values.Count == 0)
            {
                _logger.LogWarning("⚠️ SHEETS: No data found in sheet");
                return false;
            }

            // Tìm row (bỏ qua header row 1)
            int rowIndex = -1;
            for (int i = 1; i < values.Count; i++)
            {
                var row = values[i];
                if (row.Count >= 2)
                {
                    var rowEmail = row[0]?.ToString() ?? "";
                    var rowHardwareId = row[1]?.ToString() ?? "";

                    if (rowEmail.Equals(email, StringComparison.OrdinalIgnoreCase) &&
                        rowHardwareId.Equals(hardwareId, StringComparison.OrdinalIgnoreCase))
                    {
                        rowIndex = i + 1; // Sheet rows are 1-indexed
                        break;
                    }
                }
            }

            if (rowIndex == -1)
            {
                _logger.LogWarning("⚠️ SHEETS: Row not found for Email: {Email}, HW: {HardwareId}", email, hardwareId);
                return false;
            }

            // Xóa row bằng cách clear content
            var clearRequest = _sheetsService.Spreadsheets.Values.Clear(
                new ClearValuesRequest(),
                SPREADSHEET_ID,
                $"{SHEET_NAME}!A{rowIndex}:H{rowIndex}");
            
            await clearRequest.ExecuteAsync();
            _logger.LogInformation("✅ SHEETS: Registration deleted - Row: {Row}", rowIndex);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SHEETS: Failed to delete registration");
            return false;
        }
    }

    /// <summary>
    /// Lấy local IP address
    /// </summary>
    private string GetLocalIPAddress()
    {
        try
        {
            var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    return ip.ToString();
                }
            }
            return "N/A";
        }
        catch
        {
            return "N/A";
        }
    }

    /// <summary>
    /// Kiểm tra email đã tồn tại trong Google Sheets chưa
    /// </summary>
    public async Task<bool> CheckEmailExistsAsync(string email)
    {
        try
        {
            if (!await InitializeAsync())
                return false;

            _logger.LogInformation("🔍 SHEETS: Checking if email exists: {Email}", email);

            // Đọc tất cả data trong sheet
            var range = $"{SHEET_NAME}!B:B"; // Column B chứa email
            var request = _sheetsService!.Spreadsheets.Values.Get(SPREADSHEET_ID, range);
            var response = await request.ExecuteAsync();

            if (response.Values == null || response.Values.Count == 0)
            {
                _logger.LogInformation("✅ SHEETS: No data found, email is new");
                return false;
            }

            // Tìm email trong danh sách (bỏ qua header row)
            email = email.ToLower().Trim();
            for (int i = 1; i < response.Values.Count; i++) // Skip header row
            {
                var row = response.Values[i];
                if (row.Count > 0)
                {
                    var existingEmail = row[0]?.ToString()?.ToLower().Trim();
                    if (existingEmail == email)
                    {
                        _logger.LogWarning("⚠️ SHEETS: Email already exists: {Email} at row {Row}", email, i + 1);
                        return true;
                    }
                }
            }

            _logger.LogInformation("✅ SHEETS: Email not found, it's new");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SHEETS: Failed to check email existence");
            // Return false để cho phép tiếp tục nếu Google Sheets lỗi
            return false;
        }
    }

    /// <summary>
    /// Kiểm tra Email + Hardware ID có match trong Google Sheets không
    /// Return: (emailExists, hardwareMatch, existingKey, status)
    /// </summary>
    public async Task<(bool emailExists, bool hardwareMatch, string? existingKey, string? status)> 
        CheckEmailAndHardwareAsync(string email, string hardwareId)
    {
        try
        {
            if (!await InitializeAsync())
                return (false, false, null, null);

            _logger.LogInformation("🔍 SHEETS: Checking Email+Hardware - Email: {Email}, HW: {HardwareId}", 
                email, hardwareId);

            // Đọc tất cả data trong sheet (columns A-I)
            var range = $"{SHEET_NAME}!A:I";
            var request = _sheetsService!.Spreadsheets.Values.Get(SPREADSHEET_ID, range);
            var response = await request.ExecuteAsync();

            if (response.Values == null || response.Values.Count == 0)
            {
                _logger.LogInformation("✅ SHEETS: No data found, email+hardware are new");
                return (false, false, null, null);
            }

            // Tìm email trong danh sách (bỏ qua header row)
            email = email.ToLower().Trim();
            
            for (int i = 1; i < response.Values.Count; i++) // Skip header row
            {
                var row = response.Values[i];
                
                // Column indices: A=0(Timestamp), B=1(Email), C=2(Hardware_ID), 
                //                 D=3(Key), E=4(Expiry), F=5(Status), G=6(Pro_Time)
                if (row.Count < 6) continue; // Cần ít nhất đến column F (Status)
                
                var existingEmail = row[1]?.ToString()?.ToLower().Trim();
                
                if (existingEmail == email)
                {
                    // Email match! Check hardware ID
                    var existingHardwareId = row.Count > 2 ? row[2]?.ToString()?.Trim() : null;
                    var existingKey = row.Count > 3 ? row[3]?.ToString()?.Trim() : null;
                    var status = row.Count > 5 ? row[5]?.ToString()?.Trim() : null;
                    
                    var hardwareMatch = existingHardwareId == hardwareId;
                    
                    _logger.LogInformation("🔍 SHEETS: Found email at row {Row} - HardwareMatch: {Match}, Status: {Status}", 
                        i + 1, hardwareMatch, status);
                    
                    return (true, hardwareMatch, existingKey, status);
                }
            }

            _logger.LogInformation("✅ SHEETS: Email not found, it's new");
            return (false, false, null, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SHEETS: Failed to check email+hardware");
            return (false, false, null, null);
        }
    }

    /// <summary>
    /// Verify license online từ Google Sheets mỗi 1 phút
    /// Returns: (isOnline, isValid, status)
    /// </summary>
    public async Task<(bool isOnline, bool isValid, string? status)> VerifyLicenseOnlineAsync(string email, string hardwareId)
    {
        try
        {
            _logger.LogInformation("🌐 SHEETS: Verifying license online - Email: {Email}, HW: {HardwareId}", email, hardwareId);

            // Try to connect to Sheets
            var request = _sheetsService.Spreadsheets.Values.Get(SPREADSHEET_ID, $"{SHEET_NAME}!A:H");
            var response = await request.ExecuteAsync();

            if (response?.Values == null || response.Values.Count < 2)
            {
                _logger.LogWarning("⚠️ SHEETS: No data found online");
                return (true, false, null); // Online but no data
            }

            // Find row with matching email + hardware
            for (int i = 1; i < response.Values.Count; i++)
            {
                var row = response.Values[i];
                if (row.Count < 6) continue;

                var existingEmail = row[1]?.ToString()?.Trim();
                var existingHardwareId = row[2]?.ToString()?.Trim();
                var status = row[5]?.ToString()?.Trim();

                if (existingEmail?.Equals(email, StringComparison.OrdinalIgnoreCase) == true &&
                    existingHardwareId == hardwareId)
                {
                    // Found matching row
                    bool isValid = status?.Equals("Pro", StringComparison.OrdinalIgnoreCase) == true;
                    _logger.LogInformation("✅ SHEETS: Online verification - Status: {Status}, Valid: {IsValid}", status, isValid);
                    return (true, isValid, status);
                }
            }

            // Email+Hardware not found in sheets
            _logger.LogWarning("⚠️ SHEETS: License not found online - Email: {Email}", email);
            return (true, false, null);
        }
        catch (Exception ex)
        {
            // Network error or no internet
            _logger.LogError(ex, "❌ SHEETS: Failed to verify online (no internet?)");
            return (false, false, null); // Offline
        }
    }

}
