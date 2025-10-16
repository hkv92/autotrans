#!/usr/bin/env dotnet-script
#r "nuget: Google.Apis.Sheets.v4, 1.68.0.3498"
#r "nuget: Serilog, 4.2.0"
#r "nuget: Serilog.Sinks.Console, 6.0.0"

using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Serilog;
using System;
using System.IO;
using System.Threading.Tasks;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

const string SPREADSHEET_ID = "16q3Fj9uB51YLzMuomQxLbC28oVwp7iDjaDIEOsXvn-c";
const string SHEET_NAME = "AutoTrans_Licenses";

Log.Information("🔧 TEST: Initializing Google Sheets test...");

var credPath = Path.Combine(Directory.GetCurrentDirectory(), "..", "json key");
var credFiles = Directory.GetFiles(credPath, "*.json");

if (credFiles.Length == 0)
{
    Log.Error("❌ No credentials file found in: {Path}", credPath);
    return;
}

var credFile = credFiles[0];
Log.Information("📂 Using credentials: {File}", Path.GetFileName(credFile));

try
{
    GoogleCredential credential;
    using (var stream = new FileStream(credFile, FileMode.Open, FileAccess.Read))
    {
        credential = GoogleCredential.FromStream(stream)
            .CreateScoped(SheetsService.Scope.Spreadsheets);
    }

    var service = new SheetsService(new BaseClientService.Initializer()
    {
        HttpClientInitializer = credential,
        ApplicationName = "AutoTrans Test",
    });

    Log.Information("✅ Google Sheets service initialized");

    // TEST 1: Read existing data
    Log.Information("📖 TEST 1: Reading existing data from Sheet...");
    var range = $"{SHEET_NAME}!A:I";
    var request = service.Spreadsheets.Values.Get(SPREADSHEET_ID, range);
    
    var response = await request.ExecuteAsync();
    
    if (response.Values != null && response.Values.Count > 0)
    {
        Log.Information("✅ SUCCESS: Found {Count} rows", response.Values.Count);
        Log.Information("📊 First row: {Row}", string.Join(", ", response.Values[0]));
    }
    else
    {
        Log.Warning("📂 Sheet is empty or only has header");
    }

    // TEST 2: Write test data
    Log.Information("📝 TEST 2: Writing test data to Sheet...");
    var testHwId = $"HW-TEST-{DateTime.Now:yyyyMMdd-HHmmss}";
    var now = DateTime.Now;
    var endTime = now.AddMinutes(1);

    var valueRange = new Google.Apis.Sheets.v4.Data.ValueRange();
    var values = new List<object>
    {
        now.ToString("yyyy-MM-dd HH:mm:ss"),
        "test@example.com",
        testHwId,
        "Test Machine",
        endTime.ToString("yyyy-MM-dd HH:mm:ss"),
        "Trial",
        "ACTIVE",
        "Test",
        "Auto-generated test entry"
    };
    valueRange.Values = new List<IList<object>> { values };

    var appendRequest = service.Spreadsheets.Values.Append(valueRange, SPREADSHEET_ID, $"{SHEET_NAME}!A:I");
    appendRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.USERENTERED;

    var appendResponse = await appendRequest.ExecuteAsync();
    Log.Information("✅ SUCCESS: Test data written to Sheet");
    Log.Information("📊 Updated range: {Range}", appendResponse.Updates.UpdatedRange);

    Log.Information("🎉 ALL TESTS PASSED!");
}
catch (Google.GoogleApiException gex)
{
    Log.Error("🚫 Google API Exception:");
    Log.Error("   Status: {Status}", gex.HttpStatusCode);
    Log.Error("   Message: {Message}", gex.Message);
    if (gex.Error != null)
    {
        Log.Error("   Error Code: {Code}", gex.Error.Code);
        foreach (var err in gex.Error.Errors ?? new List<Google.Apis.Requests.SingleError>())
        {
            Log.Error("   - {Reason}: {Message}", err.Reason, err.Message);
        }
    }
}
catch (Exception ex)
{
    Log.Error(ex, "❌ EXCEPTION: {Message}", ex.Message);
}
