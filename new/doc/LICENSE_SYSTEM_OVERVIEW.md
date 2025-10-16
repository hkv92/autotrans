# 📚 TÀI LIỆU TOÀN CẢNH HỆ THỐNG LICENSE - AUTOTRANS

> **Tài liệu chi tiết về quy trình Trial/Pro, kiểm tra license, đăng ký, và các trang hoạt động**

---

## 📋 MỤC LỤC

1. [Tổng quan kiến trúc](#1-tổng-quan-kiến-trúc)
2. [Luồng hoạt động chính](#2-luồng-hoạt-động-chính)
3. [Chi tiết các thành phần](#3-chi-tiết-các-thành-phần)
4. [Quy trình Trial](#4-quy-trình-trial)
5. [Quy trình Pro Activation](#5-quy-trình-pro-activation)
6. [Quy trình Deactivation](#6-quy-trình-deactivation)
7. [Security & Anti-Tampering](#7-security--anti-tampering)
8. [Troubleshooting](#8-troubleshooting)

---

## 1. TỔNG QUAN KIẾN TRÚC

### 1.1. Kiến trúc 3 tầng

```
┌─────────────────────────────────────────────────────────────┐
│                    PRESENTATION LAYER                        │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐      │
│  │ MainWindow   │  │ Trial Dialogs│  │ Pro Dialogs  │      │
│  │ (Badge UI)   │  │              │  │              │      │
│  └──────────────┘  └──────────────┘  └──────────────┘      │
└─────────────────────────────────────────────────────────────┘
                            ↓
┌─────────────────────────────────────────────────────────────┐
│                     BUSINESS LOGIC LAYER                     │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐      │
│  │TrialManager  │  │LicenseService│  │GoogleSheets  │      │
│  │              │  │              │  │Service       │      │
│  └──────────────┘  └──────────────┘  └──────────────┘      │
└─────────────────────────────────────────────────────────────┘
                            ↓
┌─────────────────────────────────────────────────────────────┐
│                      DATA/SECURITY LAYER                     │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐      │
│  │Encryption    │  │HardwareId    │  │license.dat   │      │
│  │Service       │  │Service       │  │(Local File)  │      │
│  └──────────────┘  └──────────────┘  └──────────────┘      │
└─────────────────────────────────────────────────────────────┘
```

### 1.2. File lưu trữ

**📁 Vị trí file:**
- **DEV**: `c:\Users\hokha\Máy tính\autotrans\new\license.dat`
- **PRODUCTION**: `%AppData%\AutoTrans\license.dat`

**📄 Cấu trúc file `license.dat`:**
```json
{
  "Status": "Trial" | "Pending" | "Pro",
  "HardwareId": "HW-XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX",
  "CreatedMachineId": "DESKTOP-ABC123",
  
  // Trial fields
  "StartDate": "2025-10-16T10:00:00",
  "EndDate": "2025-10-16T10:01:00",
  "IsActive": true,
  
  // Pro fields
  "Email": "user@gmail.com",
  "Key": "KEY-XXXX-XXXX-XXXX-XXXX",
  "ActivatedDate": "2025-10-16T10:30:00"
}
```

**🔐 Mã hóa:**
- **AES-256** encryption
- **HMAC-SHA256** signature
- **Machine-bound** (chỉ hoạt động trên máy tạo ra nó)
- **Format**: `[HMAC 32 bytes] + [IV 16 bytes] + [Encrypted Data]`

---

## 2. LUỒNG HOẠT ĐỘNG CHÍNH

### 2.1. Sơ đồ tổng quan

```mermaid
graph TD
    A[App Start] --> B{Có license.dat?}
    B -->|Không| C[First Install]
    B -->|Có| D{Đọc file}
    
    D -->|Fail HMAC| E[File bị sửa]
    D -->|Success| F{Check Status}
    
    F -->|Status=Pro| G[✅ PRO Mode]
    F -->|Status=Trial| H{Trial còn hạn?}
    F -->|Status=Pending| I[Chờ nhập key]
    
    H -->|Còn| J[⏰ TRIAL Mode]
    H -->|Hết| K[❌ Trial Expired]
    
    C --> L{Check Sheet}
    L -->|Có data| M[Restore từ Sheet]
    L -->|Không| N[Tạo Trial mới]
    
    E --> L
    
    K --> O[TrialExpiredDialog]
    O -->|Đăng ký| P[ActivationDialog]
    O -->|Thoát| Q[Exit App]
    
    P -->|Success| G
    P -->|Fail| K
    
    G --> R[Show MainWindow]
    J --> S[Hide to Tray]
```

### 2.2. Chi tiết từng trạng thái

| Status | Mô tả | UI Behavior | File State |
|--------|-------|-------------|------------|
| **Trial** | Dùng thử 1 phút | Hide to tray, badge "TRIAL" cam | `IsActive=true`, có `EndDate` |
| **Pending** | Đã đăng ký, chờ nhập key | Không check expiry | `Email` có, `Key` rỗng |
| **Pro** | Đã kích hoạt | Show window, badge "PRO" xanh | `Email` + `Key` có, `ActivatedDate` |

---

## 3. CHI TIẾT CÁC THÀNH PHẦN

### 3.1. TrialManager

**Chức năng:**
- Quản lý trial period (1 phút - có thể config)
- Tạo/đọc/cập nhật file `license.dat`
- Check trial active/expired
- Recreate file từ Google Sheets (recovery)

**API chính:**
```csharp
// Tạo trial mới (first install)
void StartTrial()

// Check trial còn active không
bool IsTrialActive()

// Check trial đã hết hạn chưa (SKIP nếu Status=Pending/Pro)
bool IsTrialExpired()

// Lấy thời gian còn lại
TimeSpan GetRemainingTime()

// Recreate từ Sheet (khi file bị xóa/sửa)
void RecreateTrialFromSheet(DateTime startDate, DateTime endDate)
void RecreateProFromSheet(string email, string key, DateTime activatedDate)

// Cập nhật status
void UpdateToPending(string email)
void UpdateToPro(string email, string key)
```

**⚠️ Lưu ý:**
- `TRIAL_MINUTES = 1` (single source of truth)
- File được mã hóa với HMAC signature
- Nếu HMAC fail → File bị sửa → Restore từ Sheet

### 3.2. LicenseService

**Chức năng:**
- Generate activation key (KEY-XXXX-XXXX-XXXX-XXXX)
- Verify key (check format, expiry, hash)
- Save/Load license file
- Check app đã activated chưa

**API chính:**
```csharp
// Generate key (valid 10 phút)
string GenerateKey(string email, string hardwareId)

// Verify key
bool VerifyKey(string email, string key, string hardwareId, long createdTimestamp)

// Save license sau khi activate
void SaveLicense(string email, string key, string hardwareId)

// Check đã activate chưa
bool IsActivated()

// Get license info
TrialData? GetLicenseInfo()
```

**🔑 Key Format:**
- Format: `KEY-XXXX-XXXX-XXXX-XXXX`
- Hash: SHA256(email + hardwareId + expiryTime + secretKey)
- Valid: 10 phút từ lúc tạo
- Machine-bound: Chỉ hoạt động trên máy có cùng Hardware ID

### 3.3. GoogleSheetsService

**Chức năng:**
- Ghi/đọc data từ Google Sheets
- Sync trial/pro status
- Check email/hardware ID
- Update status sau activation

**API chính:**
```csharp
// Ghi auto trial (first install)
Task<bool> WriteAutoTrialAsync(string hardwareId)

// Check status theo Hardware ID
Task<(bool found, string? status, DateTime? startTime, DateTime? endTime, 
      string? email, string? key, DateTime? activatedDate)> 
    CheckStatusByHardwareAsync(string hardwareId)

// Check email + hardware (đăng ký)
Task<(bool rowFound, string? existingEmail, string? existingKey, string? status)> 
    CheckEmailAndHardwareAsync(string email, string hardwareId)

// Update pending request (đăng ký lại)
Task<bool> UpdatePendingActivationRequestAsync(string email, string hardwareId, 
                                                string newKey, DateTime newExpiryTime)

// Update status = Pro (sau khi nhập key)
Task<bool> UpdateProStatusAsync(string email, string hardwareId)
```

**📊 Sheet Structure:**
| Column | Name | Description |
|--------|------|-------------|
| A | Timestamp | Thời gian tạo/update |
| B | Email | Email đăng ký |
| C | Hardware_ID | Mã máy (unique) |
| D | Key | Activation key |
| E | Expiry_Time | Thời gian hết hạn key |
| F | Status | Trial/Pending/Pro |
| G | Pro_Time | Thời gian kích hoạt Pro |
| H | Payment_Note | Ghi chú |
| I | IP_Address | IP máy |

### 3.4. HardwareIdService

**Chức năng:**
- Tạo Hardware ID unique cho mỗi máy
- Verify Hardware ID

**Thông tin thu thập:**
1. CPU ID + Name
2. Motherboard Serial + Manufacturer + Product
3. BIOS Serial + Version + Manufacturer
4. Physical Disk Serials (tất cả ổ cứng)
5. MAC Addresses (tất cả adapters vật lý)
6. System UUID
7. Windows Product ID

**Format:**
```
HW-XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX (32 ký tự hex từ SHA256)
```

### 3.5. EncryptionService

**Chức năng:**
- Mã hóa/giải mã file với AES-256
- HMAC signature để detect tampering
- Machine-bound encryption

**Security:**
- **AES-256-CBC** encryption
- **HMAC-SHA256** signature
- **PBKDF2** key derivation (10000 iterations)
- **Machine-bound**: Key = PBKDF2(HardwareID + Salt)

---

## 4. QUY TRÌNH TRIAL

### 4.1. First Install (Lần đầu cài app)

```
┌─────────────────────────────────────────────────────────────┐
│ 1. App Start → Không có license.dat                         │
└─────────────────────────────────────────────────────────────┘
                            ↓
┌─────────────────────────────────────────────────────────────┐
│ 2. Check Google Sheets (SYNC, BLOCK)                        │
│    - Tìm Hardware_ID trong Sheet                            │
│    - Timeout: 30 giây                                        │
└─────────────────────────────────────────────────────────────┘
                            ↓
                    ┌───────┴───────┐
                    │               │
            ┌───────▼──────┐  ┌────▼─────┐
            │ Tìm thấy     │  │ Không    │
            │ trong Sheet  │  │ tìm thấy │
            └───────┬──────┘  └────┬─────┘
                    │               │
        ┌───────────▼───────────┐   │
        │ Status = Pro?         │   │
        └───────────┬───────────┘   │
                    │               │
            ┌───────┴───────┐       │
            │               │       │
      ┌─────▼─────┐  ┌─────▼─────┐ │
      │ Tạo file  │  │ Tạo file  │ │
      │ Pro       │  │ Trial     │ │
      │ từ Sheet  │  │ từ Sheet  │ │
      └─────┬─────┘  └─────┬─────┘ │
            │               │       │
            └───────┬───────┘       │
                    │               │
                    │         ┌─────▼─────┐
                    │         │ Tạo Trial │
                    │         │ mới + Sync│
                    │         │ lên Sheet │
                    │         └─────┬─────┘
                    │               │
                    └───────┬───────┘
                            ↓
┌─────────────────────────────────────────────────────────────┐
│ 3. Quyết định UI                                             │
│    - Pro → Show MainWindow                                   │
│    - Trial → Hide to Tray                                    │
└─────────────────────────────────────────────────────────────┘
```

**Code flow (App.xaml.cs):**
```csharp
// Line 201-258 trong App.xaml.cs
if (!trialManager.HasTrialFile())
{
    // CHECK SHEET NGAY (SYNC) - BLOCK APP
    var (found, status, startTime, endTime, email, key, activatedDate) = 
        await sheetsService.CheckStatusByHardwareAsync(hwId);
    
    if (found && status == "Pro")
    {
        // TẠO FILE PRO
        trialManager.RecreateProFromSheet(email, key, activatedDate);
    }
    else if (found && status == "Trial")
    {
        // TẠO FILE TRIAL
        trialManager.RecreateTrialFromSheet(startTime, endTime);
    }
    else
    {
        // TẠO TRIAL MỚI + SYNC LÊN SHEET
        trialManager.StartTrial();
        _ = Task.Run(() => sheetsService.WriteAutoTrialAsync(hwId));
    }
}
```

### 4.2. Trial Active (Đang dùng thử)

**UI Behavior:**
- App khởi động → Hide vào system tray
- Badge hiển thị: `TRIAL` (màu cam #FF6F00)
- Tooltip: `Trial - Còn Xh Ym Zs`
- Click badge → Mở `TrialStatusDialog`

**Background Check:**
- Timer check mỗi 1 giây (real-time display)
- Update badge tooltip với thời gian còn lại
- Nếu hết hạn → Show `TrialExpiredDialog`

**Code (MainWindow.xaml.cs):**
```csharp
// Line 376-462: StartTrialCheckTimer()
_trialCheckTimer.Tick += (s, e) =>
{
    if (_licenseService.IsActivated()) return; // Skip nếu đã Pro
    
    if (_trialManager.IsTrialExpired())
    {
        _trialCheckTimer.Stop();
        ShowTrialExpiredDialog(); // BLOCKING
    }
    else
    {
        UpdateStatusButton(); // Update badge real-time
    }
};
```

### 4.3. Trial Expired (Hết hạn)

**Flow:**
```
Trial hết hạn
    ↓
Show TrialExpiredDialog (BLOCKING)
    ↓
┌─────────────────────────────────────┐
│ User nhập email                     │
│ (Chỉ nhận @gmail.com, @hotmail.com)│
└─────────────────────────────────────┘
    ↓
Click "Đăng ký PRO"
    ↓
Check Hardware_ID trong Sheet
    ↓
┌───────────────┬───────────────┬───────────────┐
│ Không tìm thấy│ Tìm thấy      │ Tìm thấy      │
│               │ Status=Trial  │ Status=Pro    │
└───────┬───────┴───────┬───────┴───────┬───────┘
        │               │               │
    ❌ BLOCK      ✅ Đăng ký mới   ✅ Re-activation
    "Máy chưa     Mở Activation    (nếu email trùng)
    đăng ký"      Dialog           hoặc ❌ BLOCK
                                   (nếu email khác)
```

**Code (TrialExpiredDialog.xaml.cs):**
```csharp
// Line 96-270: RegisterProButton_Click()
var (rowFound, existingEmail, existingKey, status) = 
    await _sheetsService.CheckEmailAndHardwareAsync(email, hardwareId);

if (!rowFound)
{
    // BLOCK: Máy chưa đăng ký
    ShowEmailHint("Máy này chưa đăng ký. Liên hệ: 0376838024", "#F44336");
    return;
}

if (status == "Pro")
{
    if (existingEmail == email)
    {
        // Re-activation mode
        OpenActivationDialog(email, isReactivation: false);
    }
    else
    {
        // BLOCK: Email khác
        ShowEmailHint($"Máy này đã kích hoạt với email khác", "#F44336");
    }
}
else
{
    // New registration
    OpenActivationDialog(email, isReactivation: true);
}
```

---

## 5. QUY TRÌNH PRO ACTIVATION

### 5.1. Đăng ký mới (New Registration)

**Flow chi tiết:**
```
1. User nhập email trong TrialExpiredDialog/TrialStatusDialog
   ↓
2. Click "Đăng ký PRO"
   ↓
3. Check Hardware_ID trong Sheet
   ↓
4. Nếu Hardware_ID chưa có → BLOCK
   Nếu có → Mở ActivationDialog
   ↓
5. ActivationDialog: User nhập key từ Sheet
   ↓
6. Click "Kích hoạt"
   ↓
7. Verify key (format, expiry, hash)
   ↓
8. Nếu valid:
   - Update Status = Pro trong Sheet
   - Update file license.dat (Status=Pro)
   - Show ProInfoDialog
   - Update badge → PRO
   - Show MainWindow
   ↓
9. Nếu invalid:
   - Show error message
   - User nhập lại hoặc thoát
```

**Key Generation (Manual - từ Google Sheets):**
```
Admin tạo key trong Sheet:
1. Email: user@gmail.com
2. Hardware_ID: HW-XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX
3. Key: KEY-XXXX-XXXX-XXXX-XXXX (SHA256 hash)
4. Expiry: 10 phút từ lúc tạo
5. Status: Pending
```

**Code (ActivationDialog.xaml.cs):**
```csharp
// Line 137-371: ActivateButton_Click()
var key = KeyTextBox.Text.Trim().ToUpper();

// Validate format
if (!Regex.IsMatch(key, @"^KEY-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{4}$"))
{
    ShowKeyError("Key không đúng định dạng");
    return;
}

// Check key trong Sheet
var (found, sheetEmail, sheetKey, sheetStatus, createdTimestamp) = 
    await _sheetsService.CheckKeyInSheetAsync(email, hardwareId);

if (!found || sheetKey != key)
{
    ShowKeyError("Key không hợp lệ");
    return;
}

// Verify key expiry (10 phút)
if (!_licenseService.VerifyKey(email, key, hardwareId, createdTimestamp))
{
    ShowKeyError("Key đã hết hạn (10 phút)");
    return;
}

// ✅ ACTIVATE
_trialManager.UpdateToPro(email, key);
await _sheetsService.UpdateProStatusAsync(email, hardwareId);

DialogResult = true;
Close();
```

### 5.2. Re-activation (Kích hoạt lại)

**Khi nào xảy ra:**
- User đã kích hoạt Pro trước đó
- File `license.dat` bị xóa/mất
- Muốn kích hoạt lại trên cùng máy

**Flow:**
```
1. App start → Không có license.dat
   ↓
2. Check Sheet → Tìm thấy Status=Pro
   ↓
3. Recreate file Pro từ Sheet
   ↓
4. Show MainWindow với badge PRO
```

**Hoặc:**
```
1. Trial expired → User nhập email
   ↓
2. Email trùng với email đã kích hoạt
   ↓
3. Mở ActivationDialog (re-activation mode)
   ↓
4. User nhập key cũ (vẫn còn trong Sheet)
   ↓
5. Activate thành công
```

### 5.3. Pro Active (Đã kích hoạt)

**UI Behavior:**
- App khởi động → Show MainWindow
- Badge hiển thị: `PRO` (màu xanh #4CAF50)
- Tooltip: `PRO - user@gmail.com`
- Click badge → Mở `ProInfoDialog`

**ProInfoDialog:**
- Hiển thị email, ngày kích hoạt
- Nút "Hủy PRO" → Deactivate (xem mục 6)

---

## 6. QUY TRÌNH DEACTIVATION

**Flow:**
```
1. Click badge PRO → Mở ProInfoDialog
   ↓
2. Click "Hủy PRO"
   ↓
3. Show DeactivateConfirmDialog
   ↓
4. User xác nhận
   ↓
5. Xóa file license.dat
   ↓
6. Tạo trial mới (1 phút)
   ↓
7. Update badge → TRIAL
   ↓
8. Show MainWindow (không restart app)
```

**Code (ProInfoDialog.xaml.cs):**
```csharp
// Line 69-129: DeactivateButton_Click()
// Xóa license file
File.Delete(licenseFile);

// Tạo trial mới
_trialManager.StartTrial();

// Set flag để MainWindow update UI
ShouldResetToTrial = true;
DialogResult = true;
Close();
```

**⚠️ Lưu ý:**
- Deactivation KHÔNG xóa data trong Google Sheets
- Sheet vẫn giữ Status=Pro
- User có thể re-activate bất cứ lúc nào

---

## 7. SECURITY & ANTI-TAMPERING

### 7.1. File Tampering Detection

**Cơ chế:**
```
File license.dat được mã hóa với HMAC signature
    ↓
Mỗi lần đọc file:
1. Tách HMAC signature (32 bytes đầu)
2. Tính HMAC của (IV + Encrypted Data)
3. So sánh với signature đã lưu
    ↓
Nếu khác nhau → File bị sửa
    ↓
Restore từ Google Sheets
```

**Code (MainWindow.xaml.cs):**
```csharp
// Line 407-442: StartTrialCheckTimer()
var trialData = _trialManager.GetTrialInfo();

if (trialData == null)
{
    // FILE BỊ SỬA/CORRUPT (HMAC signature fail)
    _logger.LogWarning("🚨 TAMPERING: File bị sửa - Restoring từ Sheet...");
    RestoreFileFromSheet();
    return;
}
```

### 7.2. File Missing Detection

**Cơ chế:**
```
Timer check mỗi 1 giây
    ↓
Nếu file license.dat bị xóa trong lúc app đang chạy
    ↓
Restore từ Google Sheets
```

**Code (MainWindow.xaml.cs):**
```csharp
// Line 442-452
if (!_trialManager.HasTrialFile())
{
    // FILE MẤT TRONG KHI APP ĐANG CHẠY
    _logger.LogWarning("🚨 FILE MISSING: File bị xóa - Restoring từ Sheet...");
    RestoreFileFromSheet();
}
```

### 7.3. Restore từ Sheet

**Flow:**
```
1. Lấy Hardware_ID
   ↓
2. Check Sheet theo Hardware_ID
   ↓
3. Nếu tìm thấy:
   - Status=Pro → Recreate file Pro
   - Status=Trial → Recreate file Trial
   ↓
4. Nếu không tìm thấy:
   - Tạo trial mới
   ↓
5. Restart timer để tiếp tục check
```

**Code (MainWindow.xaml.cs):**
```csharp
// Line 468-527: RestoreFileFromSheet()
var (found, status, startTime, endTime, email, key, activatedDate) = 
    await _sheetsService.CheckStatusByHardwareAsync(hwId);

if (found && status == "Pro")
{
    _trialManager.RecreateProFromSheet(email, key, activatedDate);
}
else if (found && status == "Trial")
{
    _trialManager.RecreateTrialFromSheet(startTime, endTime);
}
else
{
    _trialManager.StartTrial();
}
```

### 7.4. Machine-Bound Encryption

**Cơ chế:**
- File được mã hóa với key = PBKDF2(HardwareID + Salt)
- Chỉ máy có cùng Hardware ID mới giải mã được
- Copy file sang máy khác → Giải mã fail

**Hardware ID Components:**
1. CPU ID + Name
2. Motherboard Serial + Manufacturer + Product
3. BIOS Serial + Version + Manufacturer
4. Physical Disk Serials
5. MAC Addresses
6. System UUID
7. Windows Product ID

---

## 8. TROUBLESHOOTING

### 8.1. Các vấn đề thường gặp

| Vấn đề | Nguyên nhân | Giải pháp |
|--------|-------------|-----------|
| Trial không tạo được | Không kết nối Sheet | Check internet, credentials |
| File bị xóa liên tục | Anti-virus | Whitelist app |
| Key không hợp lệ | Hết 10 phút | Tạo key mới |
| Hardware ID thay đổi | Thay phần cứng | Re-register |
| Duplicate rows trong Sheet | Race condition | Fix logic search by Hardware_ID |

### 8.2. Debug Logs

**Vị trí log:**
- `new/logs/test.log` (DEBUG mode)

**Log patterns:**
```
🚀 APP STARTUP: ...
🔐 LICENSE: ...
⏰ TRIAL: ...
📝 SHEETS: ...
🔍 HARDWARE: ...
✅ SUCCESS: ...
❌ ERROR: ...
⚠️ WARNING: ...
```

### 8.3. Manual Recovery

**Nếu app bị stuck:**
1. Xóa file `license.dat`
2. Restart app
3. App sẽ check Sheet và restore

**Nếu Sheet bị sai:**
1. Sửa trực tiếp trong Sheet
2. Xóa file `license.dat`
3. Restart app

---

## 📊 APPENDIX: FLOW DIAGRAMS

### A. Complete Startup Flow

```
App.xaml.cs OnStartup()
    ↓
Check license.dat exists?
    ├─ No → First Install Flow
    └─ Yes → Load & Verify
        ↓
    HMAC Verify
        ├─ Fail → Restore from Sheet
        └─ Pass → Check Status
            ├─ Pro → Show MainWindow
            ├─ Trial Active → Hide to Tray
            ├─ Trial Expired → TrialExpiredDialog
            └─ Pending → TrialExpiredDialog
```

### B. Dialog Navigation Flow

```
TrialExpiredDialog
    ├─ Close → Exit App
    └─ Register PRO → Check Sheet
        ├─ Not Found → BLOCK
        ├─ Found (Trial) → ActivationDialog (New)
        └─ Found (Pro) → ActivationDialog (Re-activation)

TrialStatusDialog
    ├─ Close → Continue Trial
    └─ Register PRO → (Same as above)

ActivationDialog
    ├─ Close → Back to previous dialog
    ├─ Timeout (10 min) → Back to previous dialog
    └─ Activate Success → ProInfoDialog → MainWindow

ProInfoDialog
    ├─ Close → Continue Pro
    └─ Deactivate → DeactivateConfirmDialog
        ├─ Cancel → Continue Pro
        └─ Confirm → Reset to Trial → MainWindow
```

---

## 9. CHI TIẾT CÁC DIALOG

### 9.1. TrialExpiredDialog

**Khi nào hiển thị:**
- Trial hết hạn (EndDate < Now)
- Status = Trial và IsActive = false

**UI Components:**
- Email TextBox (chỉ nhận @gmail.com, @hotmail.com)
- Email Hint Text (màu xám: "Chỉ nhận Gmail và Hotmail")
- Register PRO Button (disabled khi email invalid)
- Close Button (thoát app)

**Validation:**
```csharp
// Email format check
private bool IsValidEmailFormat(string email)
{
    if (!email.EndsWith("@gmail.com") && !email.EndsWith("@hotmail.com"))
        return false;

    var addr = new System.Net.Mail.MailAddress(email);
    return addr.Address == email;
}
```

**Logic flow:**
1. User nhập email → Validate real-time
2. Click "Đăng ký PRO" → Check Sheet
3. Nếu Hardware_ID không tồn tại → BLOCK với message "Máy này chưa đăng ký. Liên hệ: 0376838024"
4. Nếu Status=Pro + Email trùng → Re-activation mode
5. Nếu Status=Pro + Email khác → BLOCK với message "Máy này đã kích hoạt với email khác"
6. Nếu Status=Trial/Pending → New registration mode

**Error Messages:**
| Tình huống | Message | Color |
|------------|---------|-------|
| Hardware_ID không tìm thấy | "Máy này chưa đăng ký. Liên hệ: 0376838024" | #F44336 (đỏ) |
| Email khác với Pro đã kích hoạt | "Máy này đã kích hoạt với email khác" | #F44336 (đỏ) |
| Re-activation | "Máy này đã kích hoạt Pro. Nhập key để kích hoạt lại." | #4CAF50 (xanh) |
| Pending | "Đã gửi yêu cầu. Nhập key để kích hoạt." | #2196F3 (xanh dương) |

### 9.2. TrialStatusDialog

**Khi nào hiển thị:**
- User click badge "TRIAL" trong MainWindow
- Trial đang active

**UI Components:**
- Remaining Time Display (real-time countdown)
- Email TextBox
- Email Hint Text
- Register PRO Button
- Close Button

**Timer:**
- Update mỗi 1 giây
- Hiển thị: "Còn Xh Ym Zs"

**Logic flow:**
- Giống TrialExpiredDialog
- Khác biệt: Không block app khi close

**Flag:**
```csharp
// Prevent MainWindow shutdown trong lúc registration
MainWindow.IsActivationInProgress = true; // OnLoaded
MainWindow.IsActivationInProgress = false; // OnClosing
```

### 9.3. ActivationDialog

**Khi nào hiển thị:**
- Sau khi user đăng ký PRO thành công
- Sau khi user chọn re-activation

**UI Components:**
- Email TextBox (read-only, pre-filled)
- Key TextBox (user nhập)
- Key Error Text (ẩn mặc định)
- Activate Button
- Close Button

**Timer:**
- 10 phút auto-close
- Nếu hết thời gian → DialogResult = false → Quay lại dialog trước

**Validation:**
```csharp
// Key format: KEY-XXXX-XXXX-XXXX-XXXX
var keyPattern = @"^KEY-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{4}$";

if (!Regex.IsMatch(key, keyPattern))
{
    ShowKeyError("Key không đúng định dạng");
    return;
}
```

**Logic flow:**
1. User nhập key
2. Click "Kích hoạt"
3. Validate format
4. Check key trong Sheet (email + hardware_ID)
5. Verify key expiry (10 phút)
6. Verify key hash (SHA256)
7. Nếu valid:
   - Update Status = Pro trong Sheet
   - Update file license.dat
   - DialogResult = true
   - Close → MainWindow update UI
8. Nếu invalid:
   - Show error message
   - User nhập lại

**Error Messages:**
| Tình huống | Message |
|------------|---------|
| Format sai | "Key không đúng định dạng" |
| Key không tồn tại | "Key không hợp lệ" |
| Key hết hạn | "Key đã hết hạn (10 phút)" |
| Key không khớp hash | "Key không hợp lệ" |

**Flag:**
```csharp
MainWindow.IsActivationInProgress = true; // OnLoaded
MainWindow.IsActivationInProgress = false; // OnClosing
```

### 9.4. ProInfoDialog

**Khi nào hiển thị:**
- User click badge "PRO" trong MainWindow
- App đã kích hoạt Pro

**UI Components:**
- Email Display (read-only)
- Activated Date Display (read-only)
- Deactivate Button
- Close Button

**Logic flow:**
1. Load license info từ file
2. Display email + activated date
3. User click "Hủy PRO" → Show DeactivateConfirmDialog
4. Nếu confirm:
   - Xóa file license.dat
   - Tạo trial mới
   - ShouldResetToTrial = true
   - DialogResult = true
   - Close → MainWindow update UI

### 9.5. DeactivateConfirmDialog

**Khi nào hiển thị:**
- User click "Hủy PRO" trong ProInfoDialog

**UI Components:**
- Warning message
- Confirm Button
- Cancel Button

**Logic flow:**
- Confirm → DialogResult = true → ProInfoDialog thực hiện deactivate
- Cancel → DialogResult = false → Quay lại ProInfoDialog

---

## 10. EDGE CASES & SPECIAL SCENARIOS

### 10.1. Duplicate Rows trong Sheet

**Vấn đề:**
- User đăng ký nhiều lần → Tạo nhiều rows với cùng Hardware_ID

**Giải pháp:**
```csharp
// GoogleSheetsService.cs - UpdatePendingActivationRequestAsync()
// Search by email-only (không search Hardware_ID)
// Tìm row đầu tiên có email trùng → Update row đó
```

**Lưu ý:**
- Logic hiện tại: Search by email → Update row đầu tiên
- Nếu có nhiều rows cùng email → Chỉ update row đầu
- Recommend: Admin clean duplicate rows thủ công

### 10.2. Timezone Issues

**Vấn đề:**
- Google Sheets lưu timestamp theo UTC
- App sử dụng DateTime.Now (local time)

**Giải pháp:**
- **ĐÃ SỬA**: Tất cả DateTime.UtcNow → DateTime.Now (5 files)
- Consistent timezone: Local time everywhere

**Files đã sửa:**
1. `TrialManager.cs`
2. `LicenseService.cs`
3. `GoogleSheetsService.cs`
4. `TrialExpiredDialog.xaml.cs`
5. `TrialStatusDialog.xaml.cs`

### 10.3. Race Condition khi First Install

**Vấn đề:**
- App start → Check Sheet (30s timeout)
- Nếu Sheet chậm → User có thể close app
- Nếu Sheet fail → App tạo trial mới

**Giải pháp:**
- Blocking check (SYNC) trong App.xaml.cs OnStartup
- Timeout 30s → Nếu fail → Tạo trial mới
- User không thể tương tác trong lúc check

### 10.4. Key Expiry (10 phút)

**Vấn đề:**
- Admin tạo key trong Sheet
- User nhập key sau 10 phút → Fail

**Giải pháp:**
- Admin tạo key mới
- Update Expiry_Time trong Sheet
- User nhập key mới

**Recommend:**
- Admin nên tạo key ngay trước khi gửi cho user
- Hoặc extend expiry time lên 1 giờ/1 ngày

### 10.5. Hardware Change

**Vấn đề:**
- User thay CPU/Motherboard/Disk
- Hardware_ID thay đổi
- File license.dat không giải mã được

**Giải pháp:**
- App detect file corrupt → Restore từ Sheet
- Nếu Sheet không tìm thấy Hardware_ID mới → Tạo trial mới
- User phải đăng ký lại (liên hệ admin)

**Recommend:**
- Admin check Hardware_ID cũ trong Sheet
- Transfer license sang Hardware_ID mới
- Update Sheet với Hardware_ID mới

### 10.6. Multiple Machines cùng Email

**Vấn đề:**
- User muốn dùng cùng email trên nhiều máy

**Giải pháp hiện tại:**
- Mỗi máy có Hardware_ID riêng
- Mỗi máy cần đăng ký riêng
- Sheet có nhiều rows với cùng email nhưng khác Hardware_ID

**Recommend:**
- Admin track số máy theo email
- Limit số máy tối đa (ví dụ: 3 máy/email)

### 10.7. Sheet Service Account Credentials

**Vấn đề:**
- Credentials file bị xóa/corrupt
- App không kết nối được Sheet

**Giải pháp:**
- App fallback: Tạo trial mới (offline mode)
- User vẫn dùng được app (1 phút trial)
- Admin fix credentials → Restart app

**Credentials location:**
- `new/json key/` directory
- File: `autotrans-442506-c5e8e8e8e8e8.json` (example)

### 10.8. Internet Connection Loss

**Vấn đề:**
- App đang chạy → Mất internet
- Không sync được với Sheet

**Giải pháp:**
- App vẫn hoạt động bình thường (dựa vào file local)
- Chỉ cần internet khi:
  - First install (check Sheet)
  - Đăng ký PRO (write Sheet)
  - Restore file (read Sheet)

### 10.9. File Permission Issues

**Vấn đề:**
- Anti-virus block file write
- User không có quyền write vào AppData

**Giải pháp:**
- Catch exception khi write file
- Log error
- Show message box cho user
- Recommend: Run as Administrator hoặc whitelist app

### 10.10. Dialog Stack Management

**Vấn đề:**
- User mở nhiều dialog cùng lúc
- Dialog không đóng đúng thứ tự

**Giải pháp:**
- Flag `MainWindow.IsActivationInProgress`
- Prevent multiple dialogs
- Ensure dialog close → Clear flag

**Code:**
```csharp
// TrialStatusDialog.xaml.cs
private void OnLoaded(object sender, RoutedEventArgs e)
{
    MainWindow.IsActivationInProgress = true;
}

private void OnClosing(object? sender, CancelEventArgs e)
{
    MainWindow.IsActivationInProgress = false;
}
```

---

## 11. PERFORMANCE & OPTIMIZATION

### 11.1. Timer Intervals

| Timer | Interval | Purpose |
|-------|----------|---------|
| Trial Check Timer | 1 second | Real-time badge update |
| Periodic Validation | 5 minutes | Re-validate license |
| UI Integrity Check | 30 seconds | Detect tampering |
| Key Expiry Timer | 10 minutes | Auto-close ActivationDialog |

### 11.2. Sheet API Calls

**Minimize API calls:**
- First install: 1 call (CheckStatusByHardwareAsync)
- Đăng ký PRO: 1 call (CheckEmailAndHardwareAsync)
- Activation: 2 calls (CheckKeyInSheetAsync + UpdateProStatusAsync)
- Restore: 1 call (CheckStatusByHardwareAsync)

**Timeout:**
- All Sheet calls: 30 seconds
- Prevent app hang

### 11.3. File I/O

**Minimize file reads:**
- Cache license info in memory
- Only re-read when:
  - Timer detect file missing
  - HMAC verify fail
  - User action (activate, deactivate)

### 11.4. Encryption Performance

**AES-256 + HMAC:**
- Encrypt: ~1ms (file < 1KB)
- Decrypt: ~1ms
- HMAC verify: ~0.5ms

**PBKDF2:**
- 10000 iterations
- Key derivation: ~50ms
- Cached after first call

---

## 12. TESTING CHECKLIST

### 12.1. First Install

- [ ] Máy mới, chưa có file → Tạo trial mới
- [ ] Máy mới, có trong Sheet (Trial) → Restore trial
- [ ] Máy mới, có trong Sheet (Pro) → Restore Pro
- [ ] Sheet timeout → Tạo trial mới
- [ ] Sheet fail → Tạo trial mới

### 12.2. Trial Flow

- [ ] Trial active → Badge "TRIAL" cam
- [ ] Trial countdown real-time
- [ ] Trial expired → Show TrialExpiredDialog
- [ ] Click badge → Show TrialStatusDialog
- [ ] Close TrialStatusDialog → Continue trial

### 12.3. Registration Flow

- [ ] Email invalid → Button disabled
- [ ] Email valid → Button enabled
- [ ] Hardware_ID không tồn tại → BLOCK
- [ ] Hardware_ID tồn tại (Trial) → Open ActivationDialog
- [ ] Hardware_ID tồn tại (Pro, email trùng) → Re-activation
- [ ] Hardware_ID tồn tại (Pro, email khác) → BLOCK

### 12.4. Activation Flow

- [ ] Key format sai → Show error
- [ ] Key không tồn tại → Show error
- [ ] Key hết hạn → Show error
- [ ] Key valid → Activate success
- [ ] 10 phút timeout → Auto close
- [ ] Close dialog → Quay lại dialog trước

### 12.5. Pro Flow

- [ ] Pro active → Badge "PRO" xanh
- [ ] Click badge → Show ProInfoDialog
- [ ] Deactivate → Reset to trial
- [ ] Deactivate → Badge update to "TRIAL"

### 12.6. Security

- [ ] File bị sửa → Restore từ Sheet
- [ ] File bị xóa → Restore từ Sheet
- [ ] Copy file sang máy khác → Giải mã fail
- [ ] Thay phần cứng → Hardware_ID thay đổi

### 12.7. Edge Cases

- [ ] Duplicate rows trong Sheet → Update row đầu tiên
- [ ] Mất internet → App vẫn hoạt động (dựa file local)
- [ ] Sheet chậm → Timeout 30s
- [ ] Multiple dialogs → Flag prevent

---

## 13. ADMIN GUIDE

### 13.1. Tạo Trial cho User mới

**Bước 1:** User cài app lần đầu
**Bước 2:** App tự động ghi vào Sheet:
- Column A: Timestamp
- Column B: (empty)
- Column C: Hardware_ID
- Column D: (empty)
- Column E: (empty)
- Column F: "Trial"
- Column G: (empty)
- Column H: (empty)
- Column I: IP Address

**Admin không cần làm gì.**

### 13.2. Tạo Pro License cho User

**Bước 1:** User đăng ký PRO (nhập email)
**Bước 2:** App ghi vào Sheet:
- Column B: Email
- Column D: Key (auto-generated)
- Column E: Expiry_Time (10 phút)
- Column F: "Pending"

**Bước 3:** Admin check Sheet:
- Tìm row có Email + Hardware_ID
- Copy Key từ Column D
- Gửi Key cho user (email, chat, etc.)

**Bước 4:** User nhập Key → Activate
**Bước 5:** App update Sheet:
- Column F: "Pro"
- Column G: Pro_Time (activated date)

### 13.3. Re-activate Pro cho User

**Tình huống:** User mất file license.dat, muốn kích hoạt lại

**Bước 1:** User nhập email (trùng với email đã kích hoạt)
**Bước 2:** App check Sheet → Tìm thấy Status=Pro
**Bước 3:** App mở ActivationDialog (re-activation mode)
**Bước 4:** Admin tạo Key mới:
- Update Column D: Key mới
- Update Column E: Expiry_Time mới
**Bước 5:** Gửi Key mới cho user
**Bước 6:** User nhập Key → Activate

### 13.4. Transfer License sang Máy mới

**Tình huống:** User thay máy, muốn chuyển license

**Bước 1:** User cài app trên máy mới
**Bước 2:** App tạo trial mới → Ghi Hardware_ID mới vào Sheet
**Bước 3:** Admin check Sheet:
- Tìm row cũ (Hardware_ID cũ, Status=Pro)
- Tìm row mới (Hardware_ID mới, Status=Trial)
**Bước 4:** Admin update row mới:
- Column B: Email (copy từ row cũ)
- Column D: Key mới
- Column E: Expiry_Time
- Column F: "Pending"
**Bước 5:** Gửi Key cho user
**Bước 6:** User nhập Key → Activate
**Bước 7:** Admin xóa/archive row cũ

### 13.5. Revoke License

**Tình huống:** User vi phạm, cần thu hồi license

**Bước 1:** Admin tìm row trong Sheet (theo Email hoặc Hardware_ID)
**Bước 2:** Update Column F: "Revoked"
**Bước 3:** User restart app → App check Sheet → Tìm thấy Status=Revoked
**Bước 4:** App reset về Trial

**⚠️ Lưu ý:** Logic "Revoked" chưa implement, cần bổ sung.

### 13.6. Clean Duplicate Rows

**Tình huống:** User đăng ký nhiều lần → Nhiều rows cùng Hardware_ID

**Bước 1:** Admin sort Sheet theo Column C (Hardware_ID)
**Bước 2:** Tìm duplicate rows
**Bước 3:** Giữ row mới nhất (Status=Pro hoặc Pending)
**Bước 4:** Xóa/archive rows cũ

### 13.7. Monitor Sheet

**Metrics cần theo dõi:**
- Tổng số Trial
- Tổng số Pending
- Tổng số Pro
- Số lượng đăng ký mới/ngày
- Số lượng activate thành công/ngày

**Tools:**
- Google Sheets built-in charts
- Export to Excel for analysis

---

**📅 Ngày tạo:** 2025-10-16
**✍️ Tác giả:** AutoTrans Team
**📝 Phiên bản:** 1.0
**🔄 Cập nhật:** Khi có thay đổi logic license

