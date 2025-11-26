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
    public async Task<bool> WriteAutoTrialAsync(string hardwareId, int timeoutSeconds = REQUEST_TIMEOUT_SECONDS)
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
            _logger.LogInformation("📤 SHEETS: SpreadsheetID={SpreadsheetId}, Range={Range}, Timeout={Timeout}s", SPREADSHEET_ID, $"{SHEET_NAME}!A:I", timeoutSeconds);
            
            // Timeout theo parameter
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
            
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
    /// Check status theo mã máy (hardware ID)
    /// Returns: (found, status, startTime, endTime, email, key, activatedDate)
    /// </summary>
    public async Task<(bool found, string? status, DateTime? startTime, DateTime? endTime, string? email, string? key, DateTime? activatedDate)>
        CheckStatusByHardwareAsync(string hardwareId, int timeoutSeconds = REQUEST_TIMEOUT_SECONDS)
    {
        try
        {
            if (!await InitializeAsync())
            {
                _logger.LogWarning("⚠️ SHEETS: Initialize failed");
                return (false, null, null, null, null, null, null);
            }

            _logger.LogInformation("📤 SHEETS: Sending GET request - SpreadsheetID={SpreadsheetId}, Timeout={Timeout}s", SPREADSHEET_ID, timeoutSeconds);

            var range = $"{SHEET_NAME}!A:I";
            var request = _sheetsService!.Spreadsheets.Values.Get(SPREADSHEET_ID, range);

            // ✅ DOUBLE-LAYER TIMEOUT để đảm bảo không block mãi mãi
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
            var startRequestTime = DateTime.Now;

            try
            {
                // Layer 1: CancellationToken
                var requestTask = request.ExecuteAsync(cts.Token);

                // Layer 2: Task.WhenAny với timeout
                var timeoutTask = Task.Delay(TimeSpan.FromSeconds(timeoutSeconds));
                var completedTask = await Task.WhenAny(requestTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    // TIMEOUT!
                    var duration = (DateTime.Now - startRequestTime).TotalSeconds;
                    _logger.LogError("⏱️ SHEETS: Request TIMEOUT after {Duration}s (Task.WhenAny)", duration);
                    _logger.LogWarning("⚠️ SHEETS: Returning (found=false) due to timeout");
                    return (false, null, null, null, null, null, null);
                }

                // Request completed
                var response = await requestTask;
                var successDuration = (DateTime.Now - startRequestTime).TotalSeconds;
                _logger.LogInformation("✅ SHEETS: GET request SUCCESS in {Duration}s", successDuration);

                if (response.Values == null || response.Values.Count < 2)
                {
                    _logger.LogInformation("📂 SHEETS: Sheet is empty or only has header");
                    return (false, null, null, null, null, null, null);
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
                        // Sheet columns: A=StartTime, B=Email, C=HardwareID, D=Key, E=EndTime, F=Status, G=ActivatedTime, H=PaymentNote, I=IP
                        var startTimeStr = row[0]?.ToString()?.Trim();
                        var email = row.Count > 1 ? row[1]?.ToString()?.Trim() : "";
                        var key = row.Count > 3 ? row[3]?.ToString()?.Trim() : "";
                        var endTimeStr = row.Count > 4 ? row[4]?.ToString()?.Trim() : "";
                        var status = row.Count > 5 ? row[5]?.ToString()?.Trim() : "";
                        var activatedTimeStr = row.Count > 6 ? row[6]?.ToString()?.Trim() : "";

                        DateTime? startTime = null;
                        DateTime? endTime = null;
                        DateTime? activatedDate = null;

                        if (!string.IsNullOrEmpty(startTimeStr) && DateTime.TryParse(startTimeStr, out var parsedStart))
                            startTime = parsedStart;

                        if (!string.IsNullOrEmpty(endTimeStr) && DateTime.TryParse(endTimeStr, out var parsedEnd))
                            endTime = parsedEnd;

                        if (!string.IsNullOrEmpty(activatedTimeStr) && DateTime.TryParse(activatedTimeStr, out var parsedActivated))
                            activatedDate = parsedActivated;

                        _logger.LogInformation("✅ SHEETS: FOUND at row {Row} - Status={Status}, Key={Key}, ActivatedDate={ActivatedDate}",
                            i + 1, status, key, activatedDate);

                        return (true, status, startTime, endTime, email, key, activatedDate);
                    }
                }

                _logger.LogInformation("📂 SHEETS: Hardware NOT FOUND in {RowCount} rows", response.Values.Count - 1);
                _logger.LogInformation("📤 SHEETS: Returning (found=false)");
                return (false, null, null, null, null, null, null);
            }
            catch (TaskCanceledException tcex)
            {
                var duration = (DateTime.Now - startRequestTime).TotalSeconds;
                _logger.LogError("⏱️ SHEETS: Request TIMEOUT after {Duration}s - TaskCanceledException", duration);
                _logger.LogError(tcex, "⏱️ SHEETS: TaskCanceledException details");
                _logger.LogWarning("⚠️ SHEETS: Returning (found=false) due to timeout");
                return (false, null, null, null, null, null, null);
            }
            catch (OperationCanceledException ocex)
            {
                var duration = (DateTime.Now - startRequestTime).TotalSeconds;
                _logger.LogError("⏱️ SHEETS: Request TIMEOUT after {Duration}s - OperationCanceledException", duration);
                _logger.LogError(ocex, "⏱️ SHEETS: OperationCanceledException details");
                _logger.LogWarning("⚠️ SHEETS: Returning (found=false) due to timeout");
                return (false, null, null, null, null, null, null);
            }
        }
        catch (Google.GoogleApiException gex)
        {
            _logger.LogError("🚫 SHEETS: Google API Exception - StatusCode={StatusCode}, Message={Message}",
                gex.HttpStatusCode, gex.Message);
            return (false, null, null, null, null, null, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SHEETS: Exception in CheckStatusByHardwareAsync");
            return (false, null, null, null, null, null, null);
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
    /// KEY không hết hạn - Column E (Expiry_Time) bỏ trống
    /// </summary>
    public async Task<bool> WriteActivationRequestAsync(string email, string hardwareId, string key)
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
                        "", // Expiry Time - Bỏ trống (Column E chỉ dùng cho Auto Trial, không dùng cho KEY expiry)
                        "Trial", // Status - GIỮ NGUYÊN Trial (không dùng Pending)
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
    /// Update: Key, Timestamp, Status = Trial (không update Expiry Time)
    /// </summary>
    public async Task<bool> UpdatePendingActivationRequestAsync(string email, string hardwareId, string newKey)
    {
        try
        {
            if (!await InitializeAsync())
                return false;

            _logger.LogInformation("🔄 SHEETS: Updating pending request - HW: {HardwareId}, Email: {Email}, NewKey: {Key}", 
                hardwareId, email, newKey);

            // Tìm row theo Hardware_ID
            var range = $"{SHEET_NAME}!A:N";
            var request = _sheetsService!.Spreadsheets.Values.Get(SPREADSHEET_ID, range);
            var response = await request.ExecuteAsync();

            if (response.Values == null || response.Values.Count == 0)
            {
                _logger.LogWarning("⚠️ SHEETS: No data found to update");
                return false;
            }

            // TÌM ROW THEO HARDWARE_ID (không phải email!)
            int rowIndex = -1;
            for (int i = 1; i < response.Values.Count; i++)
            {
                var row = response.Values[i];
                if (row.Count >= 3)
                {
                    var existingHardwareId = row[2]?.ToString()?.Trim();
                    if (existingHardwareId == hardwareId)
                    {
                        rowIndex = i + 1; // Sheet rows are 1-based
                        _logger.LogInformation("✅ SHEETS: Found Hardware_ID at row {Row}, will update with new email + key", rowIndex);
                        break;
                    }
                }
            }

            if (rowIndex == -1)
            {
                _logger.LogWarning("⚠️ SHEETS: Row not found for Hardware_ID: {HardwareId}", hardwareId);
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
                        "", // Expiry Time (E) - Bỏ trống (Column E chỉ dùng cho Auto Trial)
                        "Trial", // Status (F) - GIỮ NGUYÊN Trial (không dùng Pending)
                        "", // Pro Time (G) - Clear
                        "Re-registration (overwriting key)", // Payment Note (H)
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
    /// Kiểm tra Hardware ID trong Google Sheets và lấy thông tin row
    /// Flow: Tìm row theo Hardware_ID → Trả về thông tin row đó
    /// Return: (rowFound, existingEmail, existingKey, status)
    /// </summary>
    public async Task<(bool rowFound, string? existingEmail, string? existingKey, string? status)> 
        CheckEmailAndHardwareAsync(string email, string hardwareId)
    {
        try
        {
            if (!await InitializeAsync())
                return (false, null, null, null);

            _logger.LogInformation("🔍 SHEETS: Checking Hardware_ID - HW: {HardwareId}, InputEmail: {Email}", 
                hardwareId, email);

            // Đọc tất cả data trong sheet (columns A-I)
            var range = $"{SHEET_NAME}!A:I";
            var request = _sheetsService!.Spreadsheets.Values.Get(SPREADSHEET_ID, range);
            var response = await request.ExecuteAsync();

            if (response.Values == null || response.Values.Count == 0)
            {
                _logger.LogInformation("✅ SHEETS: No data found (sheet empty), hardware is new");
                return (false, null, null, null);
            }

            _logger.LogInformation("🔍 SHEETS: Sheet has {RowCount} rows (including header)", response.Values.Count);
            
            // TÌM THEO HARDWARE_ID (không phải email!)
            for (int i = 1; i < response.Values.Count; i++) // Skip header row
            {
                var row = response.Values[i];
                
                // Column indices: A=0(Timestamp), B=1(Email), C=2(Hardware_ID), 
                //                 D=3(Key), E=4(Expiry), F=5(Status), G=6(Pro_Time)
                if (row.Count < 3)
                {
                    _logger.LogWarning("⚠️ SHEETS: Row {Row} has < 3 columns (no Hardware_ID), skipping", i + 1);
                    continue;
                }
                
                var existingHardwareId = row[2]?.ToString()?.Trim();
                
                // TÌM THEO HARDWARE_ID
                if (existingHardwareId == hardwareId)
                {
                    // FOUND ROW! Lấy thông tin
                    var existingEmail = row.Count > 1 ? row[1]?.ToString()?.ToLower().Trim() : null;
                    var existingKey = row.Count > 3 ? row[3]?.ToString()?.Trim() : null;
                    var status = row.Count > 5 ? row[5]?.ToString()?.Trim() : null;
                    
                    _logger.LogInformation("✅ SHEETS: Found Hardware_ID at row {Row} - ExistingEmail: '{ExistingEmail}', Status: '{Status}'", 
                        i + 1, existingEmail ?? "EMPTY", status ?? "NULL");
                    
                    return (true, existingEmail, existingKey, status);
                }
            }

            _logger.LogInformation("✅ SHEETS: Hardware_ID not found, this machine is new");
            return (false, null, null, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ SHEETS: Failed to check hardware");
            return (false, null, null, null);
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

    /// <summary>
    /// SYNC WITH SHEET - Tìm mã máy và lấy/tạo thông tin
    /// Dùng cho cả startup và runtime recovery
    /// </summary>
    public async Task<SheetSyncResult> SyncWithSheetAsync(
        string hardwareId, 
        int timeoutSeconds = 3,
        System.Threading.CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        
        try 
        {
            _logger.LogInformation("🔍 SHEET SYNC START: HwID={HwId}, Timeout={Timeout}s", 
                hardwareId.Substring(0, Math.Min(8, hardwareId.Length)) + "...", 
                timeoutSeconds);
            
            // Initialize service
            if (!await InitializeAsync())
            {
                return new SheetSyncResult 
                { 
                    Success = false, 
                    ErrorMessage = "Không thể khởi tạo Google Sheets service"
                };
            }

            // Create timeout token
            using var cts = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
            
            _logger.LogInformation("🔧 SHEET SYNC: CancellationToken created, timeout={Timeout}s", timeoutSeconds);
            
            // ═══════════════════════════════════════════════════════
            // STEP 1: TÌM ROW THEO HARDWARE ID (CỘT C - INDEX 2)
            // ═══════════════════════════════════════════════════════
            var range = $"{SHEET_NAME}!A:I";
            var request = _sheetsService!.Spreadsheets.Values.Get(SPREADSHEET_ID, range);
            
            _logger.LogInformation("📡 SHEET SYNC: Created GET request, starting ExecuteAsync...");
            
            // ✅ DOUBLE-LAYER TIMEOUT: CancellationToken + Task.WhenAny
            var requestTask = request.ExecuteAsync(cts.Token);
            _logger.LogInformation("🚀 SHEET SYNC: ExecuteAsync started, creating timeout task...");
            
            var timeoutTask = System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(timeoutSeconds), cts.Token);
            _logger.LogInformation("⏰ SHEET SYNC: Waiting for WhenAny (request vs timeout)...");
            
            var completedTask = await System.Threading.Tasks.Task.WhenAny(requestTask, timeoutTask);
            
            if (completedTask == timeoutTask)
            {
                // TIMEOUT!
                var timeoutDuration = (DateTime.UtcNow - startTime).TotalMilliseconds;
                _logger.LogError("⏱️ SHEET SYNC: Request TIMEOUT after {Timeout}s (Task.WhenAny)", timeoutSeconds);
                
                return new SheetSyncResult 
                { 
                    Success = false, 
                    ErrorMessage = $"Timeout kết nối Google Sheets sau {timeoutSeconds} giây",
                    DurationMs = timeoutDuration
                };
            }
            
            var response = await requestTask;
            var values = response.Values ?? new System.Collections.Generic.List<System.Collections.Generic.IList<object>>();
            
            _logger.LogInformation("📊 SHEET SYNC: Got {Count} rows from Sheet", values.Count);
            
            // Find ALL rows by Hardware ID (cột C - index 2), ưu tiên Pro > Pending > Trial
            System.Collections.Generic.List<(System.Collections.Generic.IList<object> row, int index)> matchingRows = new();
            
            for (int i = 1; i < values.Count; i++) // Start from row 1 (skip header)
            {
                var row = values[i];
                // Column C (index 2) = Hardware_ID
                if (row.Count > 2 && row[2].ToString() == hardwareId)
                {
                    matchingRows.Add((row, i + 1)); // Sheet rows are 1-indexed
                }
            }
            
            _logger.LogInformation("📊 SHEET SYNC: Found {Count} matching rows for Hardware ID", matchingRows.Count);
            
            // Ưu tiên: Pro > Pending > Trial
            System.Collections.Generic.IList<object>? existingRow = null;
            int rowIndex = -1;
            
            if (matchingRows.Count > 0)
            {
                // Priority: Pro > Pending > Trial
                var proRow = matchingRows.FirstOrDefault(r => r.row.Count > 5 && r.row[5].ToString() == "Pro");
                var pendingRow = matchingRows.FirstOrDefault(r => r.row.Count > 5 && r.row[5].ToString() == "Pending");
                var trialRow = matchingRows.FirstOrDefault(r => r.row.Count > 5 && r.row[5].ToString() == "Trial");
                
                if (proRow.row != null)
                {
                    existingRow = proRow.row;
                    rowIndex = proRow.index;
                    _logger.LogInformation("✅ SHEET SYNC: Selected PRO row at index {Index}", rowIndex);
                }
                else if (pendingRow.row != null)
                {
                    existingRow = pendingRow.row;
                    rowIndex = pendingRow.index;
                    _logger.LogInformation("✅ SHEET SYNC: Selected PENDING row at index {Index}", rowIndex);
                }
                else if (trialRow.row != null)
                {
                    existingRow = trialRow.row;
                    rowIndex = trialRow.index;
                    _logger.LogInformation("✅ SHEET SYNC: Selected TRIAL row at index {Index}", rowIndex);
                }
            }
            
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            
            if (existingRow == null)
            {
                // ╔════════════════════════════════════════════════════╗
                // ║ CASE 1: MÃ MÁY MỚI → TẠO TRIAL TRÊN SHEET         ║
                // ╚════════════════════════════════════════════════════╝
                _logger.LogInformation("🆕 CASE 1: New machine - Creating Trial on Sheet...");
                
                var now = DateTime.Now;
                var trialData = new TrialData 
                {
                    Status = "Trial",
                    HardwareId = hardwareId,
                    StartDate = now,
                    EndDate = now.AddMinutes(TrialManager.TRIAL_MINUTES),
                    IsActive = true,
                    CreatedMachineId = Environment.MachineName,
                    Email = null,
                    Key = null,
                    ActivatedDate = null
                };
                
                // Append new row to Sheet
                // Columns: A=Timestamp, B=Email, C=Hardware_ID, D=Key, E=Expiry, F=Status, G=Pro_Time, H=Payment_Note, I=IP
                var appendRange = $"{SHEET_NAME}!A:I";
                var valueRange = new ValueRange
                {
                    Values = new System.Collections.Generic.List<System.Collections.Generic.IList<object>>
                    {
                        new System.Collections.Generic.List<object>
                        {
                            trialData.StartDate.ToString("yyyy-MM-dd HH:mm:ss"), // A=Timestamp
                            trialData.Email ?? "", // B=Email (empty for Trial)
                            trialData.HardwareId, // C=Hardware_ID
                            trialData.Key ?? "", // D=Key (empty for Trial)
                            trialData.EndDate.ToString("yyyy-MM-dd HH:mm:ss"), // E=Expiry
                            trialData.Status, // F=Status ("Trial")
                            trialData.ActivatedDate?.ToString("yyyy-MM-dd HH:mm:ss") ?? "", // G=Pro_Time
                            "Auto trial via SyncWithSheetAsync", // H=Payment_Note
                            GetLocalIPAddress() // I=IP Address
                        }
                    }
                };
                
                var appendRequest = _sheetsService.Spreadsheets.Values.Append(
                    valueRange, SPREADSHEET_ID, appendRange);
                appendRequest.ValueInputOption = 
                    SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.USERENTERED;
                
                _logger.LogDebug("📝 CASE 1: Writing Trial to Sheet...");
                
                // ✅ DOUBLE-LAYER TIMEOUT cho Append request
                var appendTask = appendRequest.ExecuteAsync(cts.Token);
                var appendTimeoutTask = System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(timeoutSeconds), cts.Token);
                var appendCompletedTask = await System.Threading.Tasks.Task.WhenAny(appendTask, appendTimeoutTask);
                
                if (appendCompletedTask == appendTimeoutTask)
                {
                    // TIMEOUT!
                    var timeoutDuration = (DateTime.UtcNow - startTime).TotalMilliseconds;
                    _logger.LogError("⏱️ CASE 1: Append TIMEOUT after {Timeout}s", timeoutSeconds);
                    
                    return new SheetSyncResult 
                    { 
                        Success = false, 
                        ErrorMessage = $"Timeout ghi dữ liệu lên Sheet sau {timeoutSeconds} giây",
                        DurationMs = timeoutDuration
                    };
                }
                
                var appendResponse = await appendTask;
                _logger.LogInformation("✅ CASE 1: Append completed, appendResponse={Response}", appendResponse != null ? "OK" : "NULL");
                
                duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
                _logger.LogInformation(
                    "✅ CASE 1 SUCCESS: Trial created - Duration={Duration}ms, End={EndDate}", 
                    duration,
                    trialData.EndDate.ToString("yyyy-MM-dd HH:mm:ss"));
                
                _logger.LogInformation("🔧 CASE 1: Creating SheetSyncResult object...");
                var result = new SheetSyncResult 
                { 
                    Success = true, 
                    IsNewMachine = true,
                    Data = trialData,
                    DurationMs = duration
                };
                _logger.LogInformation("🔧 CASE 1: SheetSyncResult created, returning...");
                return result;
            }
            else
            {
                // ╔════════════════════════════════════════════════════╗
                // ║ CASE 2: MÃ MÁY ĐÃ TỒN TẠI → LẤY THÔNG TIN         ║
                // ╚════════════════════════════════════════════════════╝
                _logger.LogInformation("📥 CASE 2: Existing machine at row {Row} - Retrieving info...", 
                    rowIndex);
                
                // Parse row to TrialData
                // Columns: A=Timestamp(StartDate), B=Email, C=Hardware_ID, D=Key, E=Expiry(EndDate), F=Status, G=Pro_Time(ActivatedDate)
                var data = new TrialData
                {
                    HardwareId = existingRow.Count > 2 ? existingRow[2].ToString() ?? "" : "",
                    Email = existingRow.Count > 1 && !string.IsNullOrEmpty(existingRow[1].ToString()) 
                        ? existingRow[1].ToString() 
                        : null,
                    Key = existingRow.Count > 3 && !string.IsNullOrEmpty(existingRow[3].ToString()) 
                        ? existingRow[3].ToString() 
                        : null,
                    Status = existingRow.Count > 5 ? existingRow[5].ToString() ?? "Trial" : "Trial",
                    StartDate = existingRow.Count > 0 && !string.IsNullOrEmpty(existingRow[0].ToString())
                        ? DateTime.Parse(existingRow[0].ToString()!) 
                        : DateTime.Now,
                    EndDate = existingRow.Count > 4 && !string.IsNullOrEmpty(existingRow[4].ToString())
                        ? DateTime.Parse(existingRow[4].ToString()!) 
                        : DateTime.Now.AddMinutes(TrialManager.TRIAL_MINUTES),
                    ActivatedDate = existingRow.Count > 6 && !string.IsNullOrEmpty(existingRow[6].ToString())
                        ? DateTime.Parse(existingRow[6].ToString()!) 
                        : null,
                    IsActive = true,
                    CreatedMachineId = Environment.MachineName
                };
                
                duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
                _logger.LogInformation(
                    "✅ CASE 2 SUCCESS: Retrieved - Status={Status}, End={End}, Email={Email}, Duration={Duration}ms", 
                    data.Status,
                    data.EndDate.ToString("yyyy-MM-dd HH:mm:ss"),
                    data.Email ?? "N/A",
                    duration);
                
                return new SheetSyncResult 
                { 
                    Success = true, 
                    IsNewMachine = false,
                    Data = data,
                    DurationMs = duration
                };
            }
        }
        catch (OperationCanceledException)
        {
            // Timeout
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            _logger.LogError("❌ SHEET SYNC TIMEOUT: Failed after {Timeout}s (actual: {Actual}ms)", 
                timeoutSeconds, duration);
            
            return new SheetSyncResult 
            { 
                Success = false, 
                ErrorMessage = $"Timeout kết nối Google Sheets sau {timeoutSeconds} giây",
                DurationMs = duration
            };
        }
        catch (Exception ex)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            _logger.LogError(ex, "❌ SHEET SYNC ERROR: Failed after {Duration}ms", duration);
            
            return new SheetSyncResult 
            { 
                Success = false, 
                ErrorMessage = $"Lỗi kết nối: {ex.Message}",
                DurationMs = duration
            };
        }
    }
}

/// <summary>
/// Kết quả sync với Sheet
/// </summary>
public class SheetSyncResult
{
    public bool Success { get; set; }
    public bool IsNewMachine { get; set; }
    public TrialData? Data { get; set; }
    public string? ErrorMessage { get; set; }
    public double DurationMs { get; set; }
}
