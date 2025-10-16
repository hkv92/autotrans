#!/usr/bin/env dotnet-script
#r "nuget: Google.Apis.Sheets.v4, 1.68.0.3498"

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;

const string SPREADSHEET_ID = "16q3Fj9uB51YLzMuomQxLbC28oVwp7iDjaDIEOsXvn-c";
const string SHEET_NAME = "AutoTrans_Licenses";
const int TIMEOUT_SECONDS = 30;

Console.WriteLine("========================================");
Console.WriteLine("🚀 QUICK TEST - Google Sheets Write");
Console.WriteLine("========================================\n");

// Step 1: Find credentials
Console.WriteLine("--- STEP 1: Tìm credentials ---");
var currentDir = Directory.GetCurrentDirectory();
Console.WriteLine($"Current Dir: {currentDir}");

var projectRoot = Directory.GetParent(currentDir)?.FullName;
if (projectRoot == null)
{
    Console.WriteLine("❌ Không tìm thấy project root");
    return 1;
}

var credPath = Path.Combine(projectRoot, "json key");
Console.WriteLine($"Credentials Path: {credPath}");

if (!Directory.Exists(credPath))
{
    Console.WriteLine($"❌ Thư mục không tồn tại: {credPath}");
    return 1;
}

var jsonFiles = Directory.GetFiles(credPath, "*.json");
if (jsonFiles.Length == 0)
{
    Console.WriteLine($"❌ Không tìm thấy file .json");
    return 1;
}

var credFile = jsonFiles[0];
Console.WriteLine($"✅ Credentials: {Path.GetFileName(credFile)}\n");

// Step 2: Initialize service
Console.WriteLine("--- STEP 2: Khởi tạo Google Sheets Service ---");
var startInit = DateTime.Now;

GoogleCredential credential;
using (var stream = new FileStream(credFile, FileMode.Open, FileAccess.Read))
{
    credential = GoogleCredential.FromStream(stream)
        .CreateScoped(SheetsService.Scope.Spreadsheets);
}

var service = new SheetsService(new BaseClientService.Initializer()
{
    HttpClientInitializer = credential,
    ApplicationName = "QuickTest"
});

var initDuration = (DateTime.Now - startInit).TotalSeconds;
Console.WriteLine($"✅ Service khởi tạo trong {initDuration:F2}s\n");

// Step 3: Test network connectivity to Google API
Console.WriteLine("--- STEP 3: Test kết nối Google API ---");
var startPing = DateTime.Now;

try
{
    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    
    // Test bằng cách GET metadata của spreadsheet (nhẹ hơn GET values)
    var metaRequest = service.Spreadsheets.Get(SPREADSHEET_ID);
    metaRequest.Fields = "spreadsheetId,properties.title";
    
    Console.WriteLine("📤 Đang ping Google Sheets API...");
    var metadata = await metaRequest.ExecuteAsync(cts.Token);
    
    var pingDuration = (DateTime.Now - startPing).TotalSeconds;
    Console.WriteLine($"✅ Kết nối OK trong {pingDuration:F2}s");
    Console.WriteLine($"   Spreadsheet Title: {metadata.Properties.Title}");
    Console.WriteLine($"   Spreadsheet ID: {metadata.SpreadsheetId}\n");
}
catch (TaskCanceledException)
{
    var pingDuration = (DateTime.Now - startPing).TotalSeconds;
    Console.WriteLine($"❌ TIMEOUT sau {pingDuration:F2}s - Google API bị chặn hoặc mạng chậm\n");
    Console.WriteLine("💡 Nguyên nhân có thể:");
    Console.WriteLine("   - Firewall/Proxy chặn Google API");
    Console.WriteLine("   - Mạng không ổn định");
    Console.WriteLine("   - VPN/DNS issue");
    return 1;
}
catch (Google.GoogleApiException gex)
{
    var pingDuration = (DateTime.Now - startPing).TotalSeconds;
    Console.WriteLine($"❌ GoogleApiException sau {pingDuration:F2}s");
    Console.WriteLine($"   StatusCode: {gex.HttpStatusCode}");
    Console.WriteLine($"   Message: {gex.Message}");
    
    if (gex.HttpStatusCode == System.Net.HttpStatusCode.Forbidden || 
        gex.HttpStatusCode == System.Net.HttpStatusCode.Unauthorized)
    {
        Console.WriteLine("\n💡 Lỗi quyền truy cập! Kiểm tra:");
        Console.WriteLine("   - Service account có được share quyền Editor không?");
        Console.WriteLine("   - Spreadsheet ID có đúng không?");
    }
    return 1;
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Exception: {ex.GetType().Name}");
    Console.WriteLine($"   Message: {ex.Message}");
    return 1;
}

// Step 4: Write data
Console.WriteLine("--- STEP 4: Ghi dữ liệu vào Sheet ---");
var hwId = $"TEST-{DateTime.Now:HHmmss}";
var startTime = DateTime.Now;
var endTime = startTime.AddMinutes(1);

Console.WriteLine($"Cột A: {startTime:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"Cột B: (trống)");
Console.WriteLine($"Cột C: {hwId}");
Console.WriteLine($"Cột D: (trống)");
Console.WriteLine($"Cột E: {endTime:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"Cột F: Trial");
Console.WriteLine($"Cột G: (trống)");
Console.WriteLine($"Cột H: QuickTest Script");
Console.WriteLine($"Cột I: {GetLocalIP()}\n");

var values = new ValueRange
{
    Values = new List<IList<object>>
    {
        new List<object>
        {
            startTime.ToString("yyyy-MM-dd HH:mm:ss"),
            "",
            hwId,
            "",
            endTime.ToString("yyyy-MM-dd HH:mm:ss"),
            "Trial",
            "",
            "QuickTest Script",
            GetLocalIP()
        }
    }
};

var appendRequest = service.Spreadsheets.Values.Append(
    values,
    SPREADSHEET_ID,
    $"{SHEET_NAME}!A:I");
appendRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.USERENTERED;

Console.WriteLine($"📤 Đang gửi append request (timeout {TIMEOUT_SECONDS}s)...");
var startWrite = DateTime.Now;

try
{
    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(TIMEOUT_SECONDS));
    var response = await appendRequest.ExecuteAsync(cts.Token);
    
    var writeDuration = (DateTime.Now - startWrite).TotalSeconds;
    Console.WriteLine($"✅ GHI THÀNH CÔNG trong {writeDuration:F2}s");
    Console.WriteLine($"   UpdatedRange: {response.Updates.UpdatedRange}");
    Console.WriteLine($"   UpdatedRows: {response.Updates.UpdatedRows}");
    Console.WriteLine($"   UpdatedCells: {response.Updates.UpdatedCells}\n");
    
    Console.WriteLine("========================================");
    Console.WriteLine("✅✅✅ TEST HOÀN TOÀN THÀNH CÔNG ✅✅✅");
    Console.WriteLine("========================================");
    return 0;
}
catch (TaskCanceledException)
{
    var writeDuration = (DateTime.Now - startWrite).TotalSeconds;
    Console.WriteLine($"❌ WRITE TIMEOUT sau {writeDuration:F2}s\n");
    Console.WriteLine("💡 Kết nối OK nhưng write bị timeout - có thể do:");
    Console.WriteLine("   - Service account không có quyền WRITE");
    Console.WriteLine("   - Sheet bị lock/protected");
    Console.WriteLine("   - Request quá lớn (không phải trường hợp này)");
    return 1;
}
catch (Google.GoogleApiException gex)
{
    var writeDuration = (DateTime.Now - startWrite).TotalSeconds;
    Console.WriteLine($"❌ GoogleApiException sau {writeDuration:F2}s");
    Console.WriteLine($"   StatusCode: {gex.HttpStatusCode}");
    Console.WriteLine($"   Message: {gex.Message}");
    
    if (gex.HttpStatusCode == System.Net.HttpStatusCode.Forbidden)
    {
        Console.WriteLine("\n💡 LỖI QUYỀN! Service account cần:");
        Console.WriteLine("   - Được share quyền Editor trên Spreadsheet");
        Console.WriteLine("   - Email: (xem trong credentials .json file)");
    }
    return 1;
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Exception: {ex.GetType().Name}");
    Console.WriteLine($"   Message: {ex.Message}");
    return 1;
}

string GetLocalIP()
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

