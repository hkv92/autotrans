# ⚡ LICENSE SYSTEM - QUICK REFERENCE

> **Tài liệu tham khảo nhanh cho developer**

---

## 📋 CONSTANTS & CONFIG

```csharp
// Trial duration
TrialManager.TRIAL_MINUTES = 1  // 1 phút

// Key expiry
LicenseService.KEY_EXPIRY_MINUTES = 10  // 10 phút

// Timer intervals
MainWindow.TRIAL_CHECK_INTERVAL = 1 second
MainWindow.PERIODIC_VALIDATION_INTERVAL = 5 minutes
MainWindow.UI_INTEGRITY_CHECK_INTERVAL = 30 seconds

// Sheet timeout
GoogleSheetsService.TIMEOUT = 30 seconds

// File location (DEV)
license.dat = "c:\Users\hokha\Máy tính\autotrans\new\license.dat"

// File location (PROD)
license.dat = "%AppData%\AutoTrans\license.dat"
```

---

## 🔑 KEY APIS

### TrialManager

```csharp
// Tạo trial mới
void StartTrial()

// Check trial active
bool IsTrialActive()

// Check trial expired (SKIP nếu Pending/Pro)
bool IsTrialExpired()

// Get remaining time
TimeSpan GetRemainingTime()

// Update status
void UpdateToPending(string email)
void UpdateToPro(string email, string key)

// Recreate từ Sheet
void RecreateTrialFromSheet(DateTime startDate, DateTime endDate)
void RecreateProFromSheet(string email, string key, DateTime activatedDate)
```

### LicenseService

```csharp
// Generate key (10 phút expiry)
string GenerateKey(string email, string hardwareId)

// Verify key
bool VerifyKey(string email, string key, string hardwareId, long createdTimestamp)

// Check activated
bool IsActivated()

// Get license info
TrialData? GetLicenseInfo()
```

### GoogleSheetsService

```csharp
// First install - Write auto trial
Task<bool> WriteAutoTrialAsync(string hardwareId)

// Check status by Hardware_ID
Task<(bool found, string? status, DateTime? startTime, DateTime? endTime, 
      string? email, string? key, DateTime? activatedDate)> 
    CheckStatusByHardwareAsync(string hardwareId)

// Check email + hardware (registration)
Task<(bool rowFound, string? existingEmail, string? existingKey, string? status)> 
    CheckEmailAndHardwareAsync(string email, string hardwareId)

// Update pending request
Task<bool> UpdatePendingActivationRequestAsync(string email, string hardwareId, 
                                                string newKey, DateTime newExpiryTime)

// Update Pro status
Task<bool> UpdateProStatusAsync(string email, string hardwareId)
```

### HardwareIdService

```csharp
// Get hardware ID
string GetHardwareId()

// Verify hardware ID
bool VerifyHardwareId(string hardwareId)
```

---

## 📊 DATA MODELS

### TrialData (license.dat)

```csharp
public class TrialData
{
    public string Status { get; set; } = "Trial";  // "Trial" | "Pending" | "Pro"
    public string HardwareId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; }
    
    // Pro fields
    public string? Email { get; set; }
    public string? Key { get; set; }
    public DateTime? ActivatedDate { get; set; }
}
```

### Google Sheets Columns

| Column | Name | Type | Description |
|--------|------|------|-------------|
| A | Timestamp | DateTime | Thời gian tạo/update |
| B | Email | String | Email đăng ký |
| C | Hardware_ID | String | Mã máy (unique) |
| D | Key | String | Activation key |
| E | Expiry_Time | DateTime | Thời gian hết hạn key |
| F | Status | String | "Trial" \| "Pending" \| "Pro" |
| G | Pro_Time | DateTime | Thời gian kích hoạt Pro |
| H | Payment_Note | String | Ghi chú thanh toán |
| I | IP_Address | String | IP máy |

---

## 🎯 STATUS TRANSITIONS

```
Trial → Pending → Pro
  ↓       ↓        ↓
  ↓       ↓     Deactivate
  ↓       ↓        ↓
  ←───────←────────←
```

**Chi tiết:**

| From | To | Trigger | Method |
|------|-----|---------|--------|
| Trial | Pending | User đăng ký | `UpdateToPending(email)` |
| Pending | Pro | User nhập key | `UpdateToPro(email, key)` |
| Pro | Trial | User deactivate | `StartTrial()` |
| Trial | Trial | Trial expired | `StartTrial()` (new trial) |

---

## 🔐 SECURITY CHECKLIST

### File Encryption

- [x] AES-256-CBC encryption
- [x] HMAC-SHA256 signature
- [x] PBKDF2 key derivation (10000 iterations)
- [x] Machine-bound (Hardware ID)
- [x] IV randomized per encryption

### Tampering Detection

- [x] HMAC verify on every read
- [x] File missing detection (timer)
- [x] Restore from Sheet on tampering
- [x] Periodic validation (5 minutes)

### Key Security

- [x] SHA256 hash (email + hardwareId + expiry + secret)
- [x] 10-minute expiry
- [x] Format validation (regex)
- [x] Machine-bound (Hardware ID)

---

## 🚨 ERROR HANDLING

### Common Errors

| Error | Cause | Solution |
|-------|-------|----------|
| HMAC verify fail | File tampered | Restore from Sheet |
| File missing | Deleted/moved | Restore from Sheet |
| Sheet timeout | No internet | Create trial offline |
| Key expired | > 10 minutes | Generate new key |
| Hardware ID changed | Hardware change | Re-register |
| Duplicate rows | Multiple registrations | Admin clean Sheet |

### Error Messages

```csharp
// TrialExpiredDialog
"Máy này chưa đăng ký. Liên hệ: 0376838024"  // Hardware_ID not found
"Máy này đã kích hoạt với email khác"         // Email mismatch

// ActivationDialog
"Key không đúng định dạng"                    // Format invalid
"Key không hợp lệ"                            // Key not found or hash fail
"Key đã hết hạn (10 phút)"                    // Key expired
```

---

## 🎨 UI STATES

### Badge Display

| Status | Text | Color | Tooltip |
|--------|------|-------|---------|
| Trial | TRIAL | #FF6F00 (cam) | "Trial - Còn Xh Ym Zs" |
| Pending | TRIAL | #FF6F00 (cam) | "Trial - Còn Xh Ym Zs" |
| Pro | PRO | #4CAF50 (xanh) | "PRO - user@gmail.com" |

### Dialog Flow

```
TrialExpiredDialog
    ├─ Close → Exit App
    └─ Register → ActivationDialog
        ├─ Close → Back to TrialExpiredDialog
        ├─ Timeout → Back to TrialExpiredDialog
        └─ Success → ProInfoDialog → MainWindow (Pro)

TrialStatusDialog (Trial active)
    ├─ Close → Continue Trial
    └─ Register → ActivationDialog
        └─ (same as above)

ProInfoDialog (Pro active)
    ├─ Close → Continue Pro
    └─ Deactivate → DeactivateConfirmDialog
        ├─ Cancel → Continue Pro
        └─ Confirm → Reset to Trial → MainWindow (Trial)
```

---

## 🔧 DEBUGGING TIPS

### Enable Debug Logs

```csharp
// App.xaml.cs - OnStartup()
#if DEBUG
    Log.Logger = new LoggerConfiguration()
        .MinimumLevel.Debug()
        .WriteTo.File("logs/test.log")
        .CreateLogger();
#endif
```

### Check License State

```csharp
var trialData = _trialManager.GetTrialInfo();
_logger.LogInformation("Status: {Status}", trialData?.Status);
_logger.LogInformation("Email: {Email}", trialData?.Email);
_logger.LogInformation("IsActive: {IsActive}", trialData?.IsActive);
_logger.LogInformation("EndDate: {EndDate}", trialData?.EndDate);
```

### Check Sheet Data

```csharp
var hwId = _hardwareIdService.GetHardwareId();
var (found, status, startTime, endTime, email, key, activatedDate) = 
    await _sheetsService.CheckStatusByHardwareAsync(hwId);

_logger.LogInformation("Found: {Found}", found);
_logger.LogInformation("Status: {Status}", status);
_logger.LogInformation("Email: {Email}", email);
```

### Force Restore from Sheet

```csharp
// Delete file
File.Delete("license.dat");

// Restart app → Auto restore from Sheet
```

---

## 📝 COMMON TASKS

### Task 1: Thay đổi Trial Duration

```csharp
// TrialManager.cs
private const int TRIAL_MINUTES = 1;  // Change this

// Rebuild app
```

### Task 2: Thay đổi Key Expiry

```csharp
// LicenseService.cs
private const int KEY_EXPIRY_MINUTES = 10;  // Change this

// Rebuild app
```

### Task 3: Thêm Email Domain mới

```csharp
// TrialExpiredDialog.xaml.cs, TrialStatusDialog.xaml.cs
private bool IsValidEmailFormat(string email)
{
    email = email.ToLower();
    
    if (!email.EndsWith("@gmail.com") && 
        !email.EndsWith("@hotmail.com") &&
        !email.EndsWith("@outlook.com"))  // Add new domain
        return false;
    
    // ...
}
```

### Task 4: Disable Sheet Sync (Offline Mode)

```csharp
// App.xaml.cs - OnStartup()
// Comment out Sheet check
/*
var (found, status, ...) = await sheetsService.CheckStatusByHardwareAsync(hwId);
*/

// Always create trial
trialManager.StartTrial();
```

### Task 5: Export Sheet Data

```csharp
// GoogleSheetsService.cs
public async Task<List<TrialData>> ExportAllDataAsync()
{
    var range = $"{SHEET_NAME}!A2:I";
    var request = _sheetsService.Spreadsheets.Values.Get(SPREADSHEET_ID, range);
    var response = await request.ExecuteAsync();
    
    var data = new List<TrialData>();
    foreach (var row in response.Values)
    {
        data.Add(new TrialData
        {
            // Parse row data
        });
    }
    
    return data;
}
```

---

## 🧪 TESTING SCENARIOS

### Scenario 1: First Install

```
1. Xóa file license.dat
2. Restart app
3. Expected: Check Sheet → Tạo trial mới → Hide to tray
4. Check Sheet: Row mới với Status=Trial
```

### Scenario 2: Trial Expired

```
1. Đợi trial hết hạn (1 phút)
2. Expected: Show TrialExpiredDialog
3. Click Close → App exit
```

### Scenario 3: Register PRO

```
1. Trial expired → TrialExpiredDialog
2. Nhập email → Click "Đăng ký PRO"
3. Expected: Check Sheet → Open ActivationDialog
4. Check Sheet: Row updated với Status=Pending, Key
```

### Scenario 4: Activate PRO

```
1. ActivationDialog opened
2. Nhập key từ Sheet → Click "Kích hoạt"
3. Expected: Verify key → Update file → Update Sheet → Show ProInfoDialog
4. Check file: Status=Pro, Email, Key
5. Check Sheet: Status=Pro, Pro_Time
6. Check UI: Badge "PRO" xanh
```

### Scenario 5: Deactivate PRO

```
1. Click badge PRO → ProInfoDialog
2. Click "Hủy PRO" → Confirm
3. Expected: Delete file → Create trial → Update UI
4. Check file: Status=Trial, new StartDate/EndDate
5. Check UI: Badge "TRIAL" cam
```

### Scenario 6: File Tampering

```
1. App running (Trial or Pro)
2. Sửa file license.dat bằng text editor
3. Expected: HMAC verify fail → Restore from Sheet
4. Check log: "🚨 TAMPERING: File bị sửa"
```

### Scenario 7: File Missing

```
1. App running
2. Xóa file license.dat
3. Expected: Detect missing → Restore from Sheet
4. Check log: "🚨 FILE MISSING: File bị xóa"
```

### Scenario 8: Re-activation

```
1. Pro active → Deactivate
2. Trial expired → TrialExpiredDialog
3. Nhập email cũ (đã kích hoạt Pro)
4. Expected: Re-activation mode → ActivationDialog
5. Nhập key cũ → Activate success
```

---

## 📚 RELATED FILES

### Core Services

- `new/Services/License/TrialManager.cs` - Trial/License management
- `new/Services/License/LicenseService.cs` - Key generation/verification
- `new/Services/License/GoogleSheetsService.cs` - Sheet sync
- `new/Services/License/HardwareIdService.cs` - Hardware fingerprinting
- `new/Services/License/EncryptionService.cs` - AES encryption

### Views

- `new/Views/MainWindow.xaml.cs` - Main UI, badge, timers
- `new/Views/License/TrialExpiredDialog.xaml.cs` - Trial expired
- `new/Views/License/TrialStatusDialog.xaml.cs` - Trial status
- `new/Views/License/ActivationDialog.xaml.cs` - Activation
- `new/Views/License/ProInfoDialog.xaml.cs` - Pro info
- `new/Views/License/DeactivateConfirmDialog.xaml.cs` - Deactivate confirm

### Entry Point

- `new/App.xaml.cs` - App startup, first-run check

### Documentation

- `new/doc/LICENSE_SYSTEM_OVERVIEW.md` - Tài liệu toàn cảnh
- `new/doc/LICENSE_FLOW_DIAGRAMS.md` - Sơ đồ flow
- `new/doc/LICENSE_QUICK_REFERENCE.md` - Tài liệu tham khảo nhanh (file này)

---

**📅 Ngày tạo:** 2025-10-16  
**✍️ Tác giả:** AutoTrans Team  
**📝 Phiên bản:** 1.0

