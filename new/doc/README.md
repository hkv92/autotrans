# 📚 AutoTrans - Hệ thống Trial/Pro

> **Tài liệu hệ thống License cho AutoTrans App**

---

## 🎯 TÓM TẮT HỆ THỐNG

### **Trial Mode:**
- Thời gian: **1 phút** (config trong `TrialManager.TRIAL_MINUTES`)
- File lưu: `license.dat` (encrypted AES-256 + HMAC)
- Khi hết hạn: Hiện dialog bắt buộc activate

### **Pro Mode:**
- Lifetime license (vĩnh viễn)
- Kích hoạt qua email + key từ Google Sheets
- Hardware ID binding (chống chuyển máy)

---

## 🏗️ KIẾN TRÚC

### **LOCAL-FIRST Approach:**
```
App luôn ưu tiên check file LOCAL trước
↓
Nếu file hợp lệ → Continue bình thường ✅
↓
Nếu file lỗi/không có → Sync với Google Sheets
↓
Tìm Hardware ID trên Sheet:
  ├─ Chưa có → Tạo Trial mới
  └─ Đã có → Lấy thông tin (ưu tiên Pro > Pending > Trial)
↓
Recreate file local → Continue ✅
↓
Nếu timeout (3s × 2 lần) → Block app với FatalErrorDialog ❌
```

---

## 📂 CẤU TRÚC FILES

### **Services/License/**
```
TrialManager.cs          - Quản lý Trial period, load/save file
LicenseService.cs        - Generate/verify key, lưu activation  
GoogleSheetsService.cs   - Sync với Google Sheets (SyncWithSheetAsync)
EncryptionService.cs     - AES-256 + HMAC encryption
HardwareIdService.cs     - Generate Hardware ID binding
```

### **Views/License/**
```
TrialExpiredDialog.xaml     - Dialog khi trial hết hạn (blocking)
ActivationDialog.xaml       - Dialog nhập key activation
ProInfoDialog.xaml          - Dialog thông tin Pro sau khi activate
TrialStatusDialog.xaml      - Dialog xem trạng thái trial/pro
FatalErrorDialog.xaml       - Dialog lỗi nghiêm trọng (Zalo support)
```

### **App.xaml.cs:**
- Startup logic: Check local → Sync Sheet → Start FileSystemWatcher
- `CheckAndRecoverFromSheetAsync()`: Retry 2 lần, timeout 3s/lần
- `HandleFileIntegrityCheckAsync()`: Auto-recovery khi file bị xóa/sửa
- `StartFileIntegrityMonitor()`: FileSystemWatcher theo dõi license.dat

---

## 🔄 QUY TRÌNH HOẠT ĐỘNG

### **1. First Install (Lần đầu cài app):**
```
App khởi động
→ Không có file license.dat
→ Sync với Sheet theo Hardware ID
→ Sheet chưa có → Tạo Trial mới (1 phút)
→ Ghi lên Sheet + Tạo file local
→ App chạy ở Trial mode ⏰
```

### **2. Trial Active:**
```
App khởi động
→ Load file local
→ File hợp lệ + Status=Trial + Chưa hết hạn
→ App chạy bình thường với badge "Trial"
→ FileSystemWatcher theo dõi file
```

### **3. Trial Expired:**
```
App khởi động
→ Load file local
→ File hợp lệ + Status=Trial + Đã hết hạn ⛔
→ Hiện TrialExpiredDialog (blocking)
→ User phải activate hoặc thoát app
```

### **4. Activation (Trial → Pro):**
```
User nhập email trong TrialExpiredDialog
→ Ghi lên Sheet với Status=Pending
→ Admin tạo key trên Sheet
→ User nhập key trong ActivationDialog
→ Verify key (10 phút expiry)
→ Cập nhật file local → Status=Pro
→ App chuyển sang Pro mode 💎
```

### **5. Runtime Auto-Recovery:**
```
App đang chạy (Pro mode)
→ User xóa file license.dat
→ FileSystemWatcher phát hiện ngay lập tức ⚠️
→ CheckAndRecoverFromSheetAsync() (retry 2 lần, 3s/lần)
→ Tìm Hardware ID trên Sheet
→ Tìm thấy 3 rows: Trial, Pending, Pro
→ Ưu tiên Pro > Pending > Trial ✅
→ Parse row Pro (Email, Key, ActivatedDate)
→ Recreate file local với Status=Pro
→ Thông báo "✅ Đã khôi phục thông tin license thành công!"
```

### **6. Timeout/Error:**
```
Sync Sheet timeout sau 2 lần thử (3s × 2)
→ Hiện FatalErrorDialog
→ "App lỗi cập nhật thông tin"
→ "Vui lòng liên hệ Zalo: 0376838024"
→ Disable toàn bộ UI (mainWindow.IsEnabled = false)
```

---

## 🔐 BẢO MẬT

### **File Encryption:**
- Algorithm: **AES-256** với random IV
- Integrity: **HMAC-SHA256** signature
- Location: `{ProjectRoot}/license.dat`

### **Hardware ID Binding:**
```csharp
SHA256(ProcessorId + MotherboardSerial + MachineName + UserName)
→ Ngăn chuyển license sang máy khác
```

### **Key Generation:**
```csharp
SHA256(email + hardwareId + expiryTime + secretKey)
→ Key format: KEY-XXXX-XXXX-XXXX-XXXX
→ Expiry: 10 phút sau khi tạo
```

---

## 📊 GOOGLE SHEETS STRUCTURE

### **Columns:**
```
A = Timestamp       - Thời gian tạo trial
B = Email           - Email user (Pro/Pending)
C = Hardware_ID     - Mã máy ← TÌM KIẾM Ở ĐÂY
D = Key             - Activation key (Pro)
E = Expiry_Time     - Thời gian hết trial
F = Status          - "Trial" | "Pending" | "Pro"
G = Pro_Time        - Thời gian activate Pro
H = Payment_Note    - Ghi chú thanh toán
I = IP_Address      - IP khi đăng ký
```

### **Priority khi tìm Hardware ID:**
```
Nếu có nhiều rows cùng Hardware ID:
1. Tìm row có Status = "Pro" → Ưu tiên 1 ✅
2. Nếu không có Pro → Tìm "Pending" → Ưu tiên 2
3. Nếu không có Pending → Tìm "Trial" → Ưu tiên 3
4. Không tìm thấy → Tạo Trial mới
```

---

## 🔧 CONFIG & CONSTANTS

### **TrialManager.cs:**
```csharp
public const int TRIAL_MINUTES = 1; // Thời gian trial (1 phút)
```

### **GoogleSheetsService.cs:**
```csharp
const string SPREADSHEET_ID = "16q3Fj9uB51YLzMuomQxLbC28oVwp7iDjaDIEOsXvn-c"
const string SHEET_NAME = "AutoTrans_Licenses"
const int REQUEST_TIMEOUT_SECONDS = 30
```

### **App.xaml.cs:**
```csharp
// FileSystemWatcher settings
NotifyFilter = LastWrite | Size | FileName | CreationTime

// Retry settings  
Timeout: 3s per attempt
Retry: 2 lần
Delay between retries: 5s
```

---

## 🧪 TEST SCENARIOS

### **Scenario 1: First Install**
```
1. Xóa file license.dat
2. Khởi động app
3. Xem log: "📂 STARTUP: No local file found"
4. Xem log: "🔍 STARTUP: Syncing with Google Sheets"
5. Kết quả: Trial 1 phút được tạo ✅
```

### **Scenario 2: Runtime Recovery (Pro → Pro)**
```
1. App đang chạy ở Pro mode
2. Xóa file license.dat
3. Xem log: "⚠️ FILE MONITOR: License file DELETED!"
4. Xem log: "✅ SHEET SYNC: Selected PRO row"
5. Kết quả: File recreated với Status=Pro ✅
```

### **Scenario 3: Timeout**
```
1. Tắt mạng/tắt WiFi
2. Xóa file license.dat  
3. App cố sync Sheet (3s × 2 lần)
4. Kết quả: FatalErrorDialog hiện Zalo ❌
```

### **Scenario 4: Trial Expired**
```
1. Đợi 1 phút (trial hết hạn)
2. Restart app
3. Kết quả: TrialExpiredDialog (blocking) ⛔
```

---

## 📝 DEBUGGING

### **Log Files:**
- Location: `{ProjectRoot}/logs/test.log`
- Format: `[yyyy-MM-dd HH:mm:ss.fff LEVEL] Message`

### **Key Log Messages:**
```
🔍 SHEET SYNC START        - Bắt đầu sync Sheet
📊 SHEET SYNC: Found X rows - Tìm thấy X rows matching Hardware ID
✅ SHEET SYNC: Selected PRO - Đã chọn row Pro
🔄 RECREATE: Creating local - Đang tạo file local
⚠️ FILE MONITOR: DELETED   - File bị xóa
❌ SHEET SYNC TIMEOUT      - Timeout kết nối
```

### **Common Issues:**

**Issue 1: File bị recreate nhưng sai Status**
- **Nguyên nhân:** Tìm nhầm row Trial thay vì Pro
- **Fix:** Đã sửa trong commit c880751 - Ưu tiên Pro > Pending > Trial

**Issue 2: Timeout khi sync Sheet**
- **Nguyên nhân:** Mạng chậm hoặc Google Sheets API chậm
- **Fix:** Tăng timeout hoặc check mạng

**Issue 3: FileSystemWatcher không trigger**
- **Nguyên nhân:** File ở thư mục khác hoặc permission issue
- **Check:** Xem log "✅ FILE MONITOR: Started watching {Path}"

---

## 🚀 FUTURE IMPROVEMENTS

### **Phase 3 (Nice-to-have):**
1. ⏸️ Offline grace period cho Pro (7 ngày không cần mạng)
2. 📊 Telemetry/analytics cho Sheet sync performance
3. 🔄 Background sync mỗi 1 giờ để update Sheet info
4. 📱 Push notification khi license sắp hết hạn

---

## 📞 SUPPORT

**Nếu gặp vấn đề:**
- Zalo: **0376838024**
- Check logs: `new/logs/test.log`
- Check Sheet: [AutoTrans_Licenses](https://docs.google.com/spreadsheets/d/16q3Fj9uB51YLzMuomQxLbC28oVwp7iDjaDIEOsXvn-c/)

---

**📅 Cập nhật:** 2025-10-17  
**✍️ Tác giả:** AutoTrans Team  
**📝 Phiên bản:** 2.0 (Local-First + Auto-Recovery)  
**🔗 Commit:** c880751
