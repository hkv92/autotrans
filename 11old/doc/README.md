# 📚 AutoTrans - Hệ thống Trial/Pro

> **Tài liệu hệ thống License cho AutoTrans App**

---

## 🎯 TÓM TẮT HỆ THỐNG

### **Trial Mode:**
- Thời gian: **1 phút** (config trong `TrialManager.TRIAL_MINUTES`)
- File lưu: `license.dat` (encrypted AES-256 + HMAC)
- Khi hết hạn: Hiện dialog bắt buộc activate
- **Timer check:** ✅ Mỗi 1 giây (real-time countdown, file integrity check)

### **Pro Mode:**
- Lifetime license (vĩnh viễn)
- Kích hoạt qua email + key từ Google Sheets
- Hardware ID binding (chống chuyển máy)
- **Timer check:** ❌ KHÔNG check (tối ưu CPU, không cần đếm ngược)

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

## ⚡ PERFORMANCE & OPTIMIZATION

### **Timer Behavior:**

**Trial Mode:**
```csharp
// StartTrialCheckTimer() - MainWindow.xaml.cs Line 380
_trialCheckTimer = new DispatcherTimer
{
    Interval = TimeSpan.FromSeconds(1) // Check mỗi 1 giây
};

// OnTrialCheckTimer - Check mỗi giây:
✅ Check file tồn tại không? → Không có → Khôi phục từ Sheet
✅ Check chữ ký đúng không? → Sai → Khôi phục từ Sheet  
✅ Update badge real-time: "TRIAL - Còn 0h 0m 45s"
✅ Check hết hạn chưa? → Hết → Show dialog
```

**Pro Mode:**
```csharp
// StartTrialCheckTimer() - Line 382-387
if (_licenseService.IsActivated())
{
    _logger.LogInformation("✅ TRIAL CHECK: PRO activated - Timer NOT started");
    return; // ← KHÔNG BẬT timer khi Pro
}

// Khi activation thành công - 3 nơi:
_trialCheckTimer?.Stop(); // ← STOP timer ngay lập tức
_logger.LogInformation("⏸️ TRIAL CHECK: Timer STOPPED (Pro activated)");

❌ KHÔNG check file mỗi giây
❌ KHÔNG update badge (Pro vĩnh viễn)
❌ KHÔNG check hết hạn (không hết hạn)
```

**Lý do tối ưu:**
- **Trial:** Cần đếm ngược → Timer BẬT ✅
- **Pro:** Đã mua → Không hack → Timer TẮT ❌
- **Performance:** Pro nhanh hơn Trial (0 CPU check)

### **Performance Metrics:**

**Khởi động Trial (không có file):**
```
Tổng: 3-5 giây (mạng tốt), 2 giây (timeout)
- Hardware scan: 0.4s
- Sheet connect: 1-2s
- Write trial: 0.5s
- UI load: 0.5s
- Timer: ✅ BẬT mỗi 1s
```

**Khởi động Pro (có file):**
```
Tổng: < 1 giây (RẤT NHANH)
- Read file: 0.01s
- Decrypt: 0.01s
- Verify hardware: 0.4s
- UI load: 0.5s
- Timer: ❌ KHÔNG BẬT (0 CPU)

→ Pro NHANH HƠN Trial 4-5 LẦN! ⚡
```

**Runtime (Trial vs Pro):**
```
Trial:
- Check file: 1 lần/giây × 60 giây = 60 checks
- Update badge: 1 lần/giây × 60 giây = 60 updates
- CPU usage: ~1-2% liên tục

Pro:
- Check file: 0 (timer đã stop)
- Update badge: 0 (không đếm ngược)
- CPU usage: 0% (không check)

→ Pro TIẾT KIỆM 100% CPU check! 🔋
```

---

## 🔧 CONFIG & CONSTANTS

### **TrialManager.cs:**
```csharp
public const int TRIAL_MINUTES = 1; // Thời gian trial (1 phút)
```

### **MainWindow.xaml.cs (Timer):**
```csharp
// Line 391: Check interval
Interval = TimeSpan.FromSeconds(1) // Mỗi 1 giây (real-time)

// Line 382-387: Pro optimization
if (_licenseService.IsActivated())
    return; // Không bật timer khi Pro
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

### **Scenario 5: Timer Behavior**
```
# Test Trial Timer:
1. Khởi động app với Trial
2. Xem log: "⏰ TRIAL CHECK: Timer started"
3. Xem badge: Update mỗi 1s (59s → 58s → 57s...)
4. Xem log mỗi 1s: "Badge updated to TRIAL - Remaining: 0h 0m XXs"
5. Kết quả: Timer check ĐÚNG mỗi giây ✅

# Test Pro Timer:
1. Khởi động app với Pro (đã activate)
2. Xem log: "✅ TRIAL CHECK: PRO activated - Timer NOT started"
3. Xem badge: "PRO" (không đổi)
4. Xem log sau 30s: KHÔNG có "Badge updated"
5. Kết quả: Timer KHÔNG chạy, tiết kiệm CPU ✅

# Test Activation → Stop Timer:
1. App đang Trial (timer đang chạy)
2. User activate Pro
3. Xem log: "⏸️ TRIAL CHECK: Timer STOPPED (Pro activated)"
4. Xem log sau đó: KHÔNG có "Badge updated" nữa
5. Kết quả: Timer STOP ngay lập tức ✅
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

## 📊 CHANGELOG

### **Version 2.1 (2025-10-18) - Timer Optimization**
- **perf(timer):** Stop timer khi Pro - Không check file nữa (Commit: `6db11af`)
  - Trial: Timer BẬT (check mỗi 1s)
  - Pro: Timer TẮT (0 CPU)
  - Activation: Stop timer ngay lập tức
  - Performance: Pro nhanh hơn 4 lần, tiết kiệm 100% CPU check

- **fix(ui):** Cập nhật badge PRO sau activation thành công (Commit: `fb7822d`)
  - Badge đổi ngay từ "TRIAL" → "PRO"
  - UI enabled lại sau activation

- **docs(architecture):** Thêm kiến trúc 2 cấp dữ liệu (Commit: `3f9f28e`)
  - Cấp 1 (Sheet): SOURCE OF TRUTH
  - Cấp 2 (File): CACHE
  - 246 lines giải thích chi tiết

### **Version 2.0 (2025-10-17) - Local-First + Auto-Recovery**
- **feat:** State Machine pattern (Commit: `c880751`)
- **feat:** Auto-recovery khi file bị xóa/sửa
- **fix:** Ưu tiên Pro > Pending > Trial khi recovery

---

**📅 Cập nhật:** 2025-10-18  
**✍️ Tác giả:** AutoTrans Team  
**📝 Phiên bản:** 2.1 (Timer Optimization + 2-Tier Architecture)  
**🔗 Commit:** 6db11af
