# GOOGLE SHEETS STRUCTURE & DATA FLOW

## 📊 SHEET COLUMNS

| Column | Name | Ý nghĩa | Khi nào ghi | Khi nào đọc |
|--------|------|---------|-------------|-------------|
| **A** | Timestamp | Thời gian ghi row | Mọi lúc ghi Sheet | Log only |
| **B** | Email | Email user | User đăng ký | Activation verify |
| **C** | Hardware_ID | Mã máy | Mọi lúc ghi Sheet | Tìm row |
| **D** | Key | KEY activation | User đăng ký | Activation verify |
| **E** | Expiry_Time | **⚠️ 2 ý nghĩa khác nhau!** | ⬇️ Xem chi tiết | RecreateLocalFile |
| **F** | Status | Trial/Pro | Mọi lúc | Xác định trạng thái |
| **G** | Pro_Time | Thời gian activate Pro | Activation thành công | Display only |
| **H** | Payment_Note | Ghi chú | Mọi lúc | Log only |
| **I** | IP_Address | IP máy | Mọi lúc | Log only |

---

## ⚠️ VẤN ĐỀ COLUMN E (Expiry_Time)

### **2 Ý NGHĨA KHÁC NHAU (CONFUSING!):**

#### **Ý nghĩa 1: Trial EndTime (1 phút)**
```
Khi nào: App tự động tạo trial (WriteAutoTrialAsync)
Giá trị: StartTime + 1 minute
Ví dụ: "2025-10-18 13:00:00" → "2025-10-18 13:01:00"
Dùng để: Khôi phục trial từ Sheet (RecreateLocalFile)
```

#### **Ý nghĩa 2: KEY Expiry (10 phút - CŨ) ❌**
```
Khi nào: User đăng ký email (WriteActivationRequestAsync)
Giá trị CŨ: Now + 10 minutes
Giá trị MỚI: DateTime.MaxValue ("9999-12-31 23:59:59")
Dùng để: KHÔNG DÙNG NỮA! (KEY không hết hạn)
```

---

## 🔄 DATA FLOW

### **Flow 1: Cài app lần đầu (Auto Trial)**

```
1. App khởi động → Không có file local → Không có row trên Sheet
   ↓
2. WriteAutoTrialAsync(hardwareId)
   Ghi Sheet:
   - A: "2025-10-18 13:00:00" (Timestamp)
   - B: "" (Email empty)
   - C: "HW-ABC123..." (Hardware ID)
   - D: "" (Key empty)
   - E: "2025-10-18 13:01:00" (Trial EndTime = Start + 1 phút) ✅
   - F: "Trial"
   - G: "" (Pro Time empty)
   - H: "Auto trial registration"
   - I: "192.168.xxx.xxx"
   ↓
3. Tạo file local: Status=Trial, EndDate="2025-10-18 13:01:00"
   ↓
4. User dùng thử 1 phút
```

**Column E trong trường hợp này: Trial EndTime ✅**

---

### **Flow 2: User đăng ký email (Request KEY)**

```
1. User đang Trial (còn 30s)
   ↓
2. User nhấn badge → Mở TrialStatusDialog
   ↓
3. User nhập email "user@email.com" → Nhấn "Đăng ký Pro"
   ↓
4. Dialog tạo KEY:
   - GenerateKey(email, hardwareId)
   - expiryTime = DateTime.MaxValue (KEY không hết hạn)
   ↓
5. WriteActivationRequestAsync(email, hardwareId, key, expiryTime)
   Ghi Sheet:
   - A: "2025-10-18 13:05:00" (Timestamp NOW)
   - B: "user@email.com" (Email)
   - C: "HW-ABC123..." (Hardware ID)
   - D: "KEY-XXXX-XXXX-..." (KEY example)
   - E: "9999-12-31 23:59:59" (expiryTime.ToString()) ❌ SAI!
   - F: "Trial" (vẫn là Trial)
   - G: "" (chưa activate)
   - H: "User requested key"
   - I: "192.168.xxx.xxx"
   ↓
6. File local: KHÔNG ĐỔI (vẫn Trial)
   ↓
7. User tiếp tục dùng 30s
   ↓
8. Hết 30s → Show TrialExpiredDialog → User nhập KEY
```

**Column E trong trường hợp này: DateTime.MaxValue ❌ KHÔNG NÊN GHI!**

**LÝ DO SAI:**
- Column E ban đầu dùng cho Trial EndTime
- Khi user đăng ký, ghi đè = DateTime.MaxValue
- Nếu file local bị xóa → RecreateLocalFile đọc E → EndDate = MaxValue → Trial "vô hạn"! ❌

---

### **Flow 3: User nhập KEY và activate thành công**

```
1. User nhập KEY trong ActivationDialog
   ↓
2. VerifyKey(email, key, hardwareId, createdTimestamp)
   → Verify thành công (không check expiry)
   ↓
3. UpdateActivationStatus(email, hardwareId, "Pro")
   Update Sheet (chỉ column F & G):
   - F: "Pro" (thay đổi)
   - G: "2025-10-18 13:10:00" (Pro Time)
   (Column E KHÔNG ĐỔI - vẫn là "9999-12-31...") ❌
   ↓
4. SaveLicense(email, key, hardwareId)
   Tạo file local:
   - Status: "Pro"
   - Email: "user@email.com"
   - Key: "KEY-1234..."
   - ActivatedDate: "2025-10-18 13:10:00"
   ↓
5. App chuyển sang Pro ✅
```

**Column E trong trường hợp này: Không quan trọng (Pro không hết hạn)**

---

### **Flow 4: File local bị xóa → Khôi phục từ Sheet**

```
1. App khởi động → Không có file local
   ↓
2. CheckStatusByHardwareAsync(hardwareId)
   Đọc Sheet:
   - C: "HW-ABC123..." (tìm row)
   - F: "Pro" (Status)
   - E: "9999-12-31 23:59:59" (endTime) ← ĐỌC GIÁ TRỊ SAI!
   ↓
3. RecreateLocalFile(status="Pro", startTime=?, endTime="9999-12-31")
   Tạo file local:
   - Status: "Pro"
   - EndDate: "9999-12-31 23:59:59" ← KHÔNG QUAN TRỌNG (Pro không check EndDate)
   ↓
4. App chạy Pro bình thường ✅
```

**Column E trong trường hợp này: Đọc sai nhưng không ảnh hưởng (Pro không check EndDate)**

---

## ❌ VẤN ĐỀ HIỆN TẠI

### **1. Column E bị overload (2 ý nghĩa):**
```
- Auto Trial: E = Trial EndTime (1 phút) ✅
- User đăng ký: E = KEY Expiry (MaxValue) ❌
- Pro: E = không quan trọng (nhưng có giá trị sai)
```

### **2. Khi user đăng ký, Column E bị ghi đè:**
```
Ban đầu: E = "13:01:00" (Trial EndTime)
          ↓
User đăng ký: E = "9999-12-31..." (KEY Expiry MaxValue)
          ↓
Mất thông tin Trial EndTime! ❌
```

### **3. RecreateLocalFile đọc E nhầm:**
```csharp
var endTime = sheetResult.endTime; // Đọc từ column E

if (status == "Trial")
{
    // Tính EndDate từ StartTime + 1 phút
    EndDate = StartTime + TRIAL_MINUTES; // ✅ ĐÃ FIX (không dùng E)
}
else if (status == "Pro")
{
    // Pro không quan trọng
    EndDate = endTime; // ← Nhận "9999-12-31" (nhưng không ảnh hưởng)
}
```

---

## ✅ GIẢI PHÁP

### **Option 1: Bỏ Column E khi đăng ký (Recommended)**

```csharp
// WriteActivationRequestAsync
new List<object>
{
    DateTime.Now.ToString(...),  // A: Timestamp
    email,                        // B: Email
    hardwareId,                   // C: Hardware ID
    key,                          // D: Key
    "",                           // E: ❌ BỎ TRỐNG (không ghi MaxValue)
    "Trial",                      // F: Status
    "",                           // G: Pro Time
    "User requested key",         // H: Payment Note
    GetLocalIPAddress()           // I: IP
}
```

**Ưu điểm:**
- Column E chỉ có giá trị khi Auto Trial (1 phút)
- User đăng ký → E = "" (không ghi đè)
- RecreateLocalFile → E = "" → Tính EndDate từ StartTime ✅

**Nhược điểm:**
- Phải sửa 2 nơi: WriteActivationRequestAsync, UpdatePendingActivationRequestAsync

---

### **Option 2: Column E luôn là Trial EndTime**

```csharp
// WriteActivationRequestAsync
var trialEndTime = DateTime.Now.AddMinutes(TrialManager.TRIAL_MINUTES);

new List<object>
{
    ...,
    trialEndTime.ToString(...), // E: Trial EndTime (1 phút từ NOW)
    ...
}
```

**Ưu điểm:**
- Column E luôn có ý nghĩa nhất quán (Trial EndTime)
- Khi user đăng ký → Reset trial thành 1 phút mới ✅

**Nhược điểm:**
- User đăng ký xong vẫn chỉ có 1 phút trial (nhưng đúng logic!)

---

### **Option 3: Tách Column E và Column J (KEY Expiry)**

```
- Column E: Trial EndTime (1 phút)
- Column J: KEY Expiry (không dùng nữa - để trống)
```

**Ưu điểm:**
- Rõ ràng, không overload

**Nhược điểm:**
- Phức tạp, thêm column

---

## 🎯 RECOMMENDATION

**Chọn Option 1: Bỏ Column E khi đăng ký**

**Lý do:**
1. Column E CHỈ dùng cho Auto Trial (1 phút)
2. User đăng ký → E = "" (không overwrite)
3. KEY không hết hạn → Không cần E cho KEY expiry
4. RecreateLocalFile đã FIX → Không phụ thuộc E cho Trial

**Changes cần làm:**
1. WriteActivationRequestAsync: E = "" (Line 394)
2. UpdatePendingActivationRequestAsync: E = "" (Line 554)
3. Update doc files: Giải thích Column E chỉ cho Auto Trial

---

## 📋 SUMMARY

| Trường hợp | Column E (Expiry_Time) | Ý nghĩa |
|------------|------------------------|---------|
| **Auto Trial** | StartTime + 1 phút | Trial EndTime ✅ |
| **User đăng ký** | "" (empty) | Không cần (KEY không hết hạn) ✅ |
| **Pro activated** | Giữ nguyên (hoặc "") | Không quan trọng ✅ |
| **File xóa → Khôi phục Trial** | StartTime + 1 phút (tính mới) | Từ StartTime, không từ E ✅ |
| **File xóa → Khôi phục Pro** | Bất kỳ | Pro không check EndDate ✅ |

**KẾT LUẬN: Column E chỉ dùng cho Auto Trial, không dùng cho KEY expiry!**
