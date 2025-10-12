using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Serilog;

namespace cutV.Services
{
    /// <summary>
    /// Service để làm việc với Google Sheets API
    /// </summary>
    public class GoogleSheetsService
    {
        private readonly ILogger _logger;
        private SheetsService? _sheetsService;
        private string? _currentSpreadsheetId;

        public GoogleSheetsService()
        {
            _logger = Log.ForContext<GoogleSheetsService>();
        }

        /// <summary>
        /// Lấy Google credential từ file JSON (static method cho reuse)
        /// </summary>
        public static GoogleCredential GetCredentialFromFile(string jsonCredentialsPath)
        {
            using (var stream = new FileStream(jsonCredentialsPath, FileMode.Open, FileAccess.Read))
            {
                return GoogleCredential.FromStream(stream)
                    .CreateScoped(
                        SheetsService.Scope.Spreadsheets,
                        Google.Apis.Drive.v3.DriveService.Scope.DriveReadonly
                    );
            }
        }

        /// <summary>
        /// Khởi tạo service với JSON credentials
        /// </summary>
        public async Task<bool> InitializeAsync(string jsonCredentialsPath, string sheetUrl)
        {
            try
            {
                _logger.Information("🔧 GOOGLE SHEETS: Initializing with credentials: {Path}", jsonCredentialsPath);

                if (!File.Exists(jsonCredentialsPath))
                {
                    _logger.Error("❌ GOOGLE SHEETS: Credentials file not found: {Path}", jsonCredentialsPath);
                    return false;
                }

                // Extract spreadsheet ID from URL
                _currentSpreadsheetId = ExtractSpreadsheetId(sheetUrl);
                if (string.IsNullOrEmpty(_currentSpreadsheetId))
                {
                    _logger.Error("❌ GOOGLE SHEETS: Invalid sheet URL: {Url}", sheetUrl);
                    return false;
                }

                _logger.Information("📊 GOOGLE SHEETS: Spreadsheet ID: {Id}", _currentSpreadsheetId);

                // Load credentials using static method
                var credential = GetCredentialFromFile(jsonCredentialsPath);

                // Create service
                _sheetsService = new SheetsService(new BaseClientService.Initializer()
                {
                    HttpClientInitializer = credential,
                    ApplicationName = "cutV"
                });

                _logger.Information("✅ GOOGLE SHEETS: Service initialized successfully");
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ GOOGLE SHEETS: Failed to initialize");
                return false;
            }
        }

        /// <summary>
        /// Tìm hàng có giá trị cụ thể trong cột
        /// </summary>
        public async Task<(int rowIndex, IList<object> rowData)?> FindRowByColumnValueAsync(
            string sheetName, 
            string columnName, 
            string searchValue)
        {
            try
            {
                if (_sheetsService == null || string.IsNullOrEmpty(_currentSpreadsheetId))
                {
                    _logger.Error("❌ GOOGLE SHEETS: Service not initialized");
                    return null;
                }

                _logger.Information("🔍 GOOGLE SHEETS: Finding row with {Column}='{Value}' in sheet '{Sheet}'", 
                    columnName, searchValue, sheetName);

                // Read all data from sheet
                var range = $"{sheetName}!A:Z"; // Read columns A to Z
                var request = _sheetsService.Spreadsheets.Values.Get(_currentSpreadsheetId, range);
                var response = await request.ExecuteAsync();

                if (response.Values == null || response.Values.Count == 0)
                {
                    _logger.Warning("⚠️ GOOGLE SHEETS: No data found in sheet '{Sheet}'", sheetName);
                    return null;
                }

                // Find column index
                var headerRow = response.Values[0];

                // Debug: Log all column names
                _logger.Information("🔍 GOOGLE SHEETS: Found {Count} columns:", headerRow.Count);
                for (int i = 0; i < headerRow.Count; i++)
                {
                    var colName = headerRow[i]?.ToString() ?? "";
                    _logger.Information("   Column {Index}: '{Name}' (Length: {Length})", i, colName, colName.Length);
                }

                var columnIndex = -1;
                for (int i = 0; i < headerRow.Count; i++)
                {
                    var colName = headerRow[i]?.ToString()?.Trim() ?? "";
                    if (colName == columnName.Trim())
                    {
                        columnIndex = i;
                        break;
                    }
                }

                if (columnIndex == -1)
                {
                    _logger.Error("❌ GOOGLE SHEETS: Column '{Column}' not found. Available columns logged above.", columnName);
                    return null;
                }

                _logger.Information("📍 GOOGLE SHEETS: Column '{Column}' found at index {Index}", columnName, columnIndex);

                // Find row with matching value
                for (int i = 1; i < response.Values.Count; i++) // Skip header row
                {
                    var row = response.Values[i];
                    if (columnIndex < row.Count && row[columnIndex]?.ToString() == searchValue)
                    {
                        _logger.Information("✅ GOOGLE SHEETS: Found row at index {Index} (row {RowNumber})", 
                            i, i + 1);
                        return (i + 1, row); // Return 1-based row number
                    }
                }

                _logger.Warning("⚠️ GOOGLE SHEETS: No row found with {Column}='{Value}'", columnName, searchValue);
                return null;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ GOOGLE SHEETS: Error finding row");
                return null;
            }
        }

        /// <summary>
        /// Cập nhật giá trị trong cell cụ thể
        /// </summary>
        public async Task<bool> UpdateCellAsync(string sheetName, int rowNumber, string columnLetter, string newValue)
        {
            try
            {
                if (_sheetsService == null || string.IsNullOrEmpty(_currentSpreadsheetId))
                {
                    _logger.Error("❌ GOOGLE SHEETS: Service not initialized");
                    return false;
                }

                var range = $"{sheetName}!{columnLetter}{rowNumber}";
                _logger.Information("📝 GOOGLE SHEETS: Updating {Range} to '{Value}'", range, newValue);

                var valueRange = new ValueRange
                {
                    Values = new List<IList<object>> { new List<object> { newValue } }
                };

                var updateRequest = _sheetsService.Spreadsheets.Values.Update(
                    valueRange, 
                    _currentSpreadsheetId, 
                    range);
                updateRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;

                await updateRequest.ExecuteAsync();

                _logger.Information("✅ GOOGLE SHEETS: Cell updated successfully");
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ GOOGLE SHEETS: Failed to update cell");
                return false;
            }
        }

        /// <summary>
        /// Lấy giá trị từ cell cụ thể
        /// </summary>
        public async Task<string?> GetCellValueAsync(string sheetName, int rowNumber, string columnLetter)
        {
            try
            {
                if (_sheetsService == null || string.IsNullOrEmpty(_currentSpreadsheetId))
                {
                    _logger.Error("❌ GOOGLE SHEETS: Service not initialized");
                    return null;
                }

                var range = $"{sheetName}!{columnLetter}{rowNumber}";
                var request = _sheetsService.Spreadsheets.Values.Get(_currentSpreadsheetId, range);
                var response = await request.ExecuteAsync();

                if (response.Values != null && response.Values.Count > 0 && response.Values[0].Count > 0)
                {
                    return response.Values[0][0]?.ToString();
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ GOOGLE SHEETS: Failed to get cell value");
                return null;
            }
        }

        /// <summary>
        /// Extract spreadsheet ID from Google Sheets URL
        /// </summary>
        private string? ExtractSpreadsheetId(string url)
        {
            try
            {
                // URL format: https://docs.google.com/spreadsheets/d/[SPREADSHEET_ID]/edit
                var uri = new Uri(url);
                var segments = uri.AbsolutePath.Split('/');
                var dIndex = Array.IndexOf(segments, "d");
                if (dIndex >= 0 && dIndex + 1 < segments.Length)
                {
                    return segments[dIndex + 1];
                }
                return null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Lấy tên sheet từ spreadsheet (sheet đầu tiên)
        /// </summary>
        public async Task<string?> GetFirstSheetNameAsync()
        {
            try
            {
                if (_sheetsService == null || string.IsNullOrEmpty(_currentSpreadsheetId))
                {
                    return null;
                }

                var request = _sheetsService.Spreadsheets.Get(_currentSpreadsheetId);
                var spreadsheet = await request.ExecuteAsync();

                if (spreadsheet.Sheets != null && spreadsheet.Sheets.Count > 0)
                {
                    return spreadsheet.Sheets[0].Properties.Title;
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ GOOGLE SHEETS: Failed to get sheet name");
                return null;
            }
        }
    }
}

