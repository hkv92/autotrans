# 📚 **TẤT CẢ TÌNH HUỐNG KHI DÙNG APP - CẬP NHẬT**

---

## 🆕 **PHẦN 1: LẦN ĐẦU CÀI APP**

### **Tình huống 1A: Cài lần đầu + Có mạng (BÌNH THƯỜNG)**

```
⏱️ THỜI GIAN: 3-5 giây (mạng tốt) hoặc 30-35 giây (mạng chậm)

Bước 1: Bạn cài app lần đầu, máy có internet
Bước 2: App kiểm tra thông tin trong máy (0.1 giây)
   → Không tìm thấy file thông tin
Bước 3: App quét thông tin máy (0.4 giây)
   → Tạo mã máy (Hardware ID)
Bước 4: App kết nối hệ thống Google Sheets (1 giây)
   → Kiểm tra mã máy bạn
   → Không tìm thấy (lần đầu cài)
Bước 5: App tự động ghi trial lên Sheet (0.5 giây)
   - Ghi mã máy lên hệ thống
   - Tạo bản dùng thử 1 phút
Bước 6: App tạo file local và hiện cửa sổ (0.7 giây)
Bước 7: Dùng được 1 phút

📌 File local: Có (vừa tạo)
📌 Sheet: Có (vừa ghi)
📌 Trạng thái: Trial - 1 phút
📌 Tốc độ: 
   - Mạng tốt: 3-5s (RẤT NHANH!)
   - Mạng chậm: 30-35s (do kết nối Sheet lâu)
```

### **Tình huống 1B: Cài lần đầu + Không có mạng (LỖI)**

```
⏱️ THỜI GIAN: 2 giây (thất bại)

Bước 1: Bạn cài app lần đầu, máy KHÔNG có internet
Bước 2: App kiểm tra thông tin trong máy (0.1 giây)
   → Không tìm thấy file
Bước 3: App thử kết nối hệ thống:
   → Timeout: 2 giây
   → TỔNG: 2 giây
Bước 4: Dialog lỗi hiện ra (ĐẸP, CÓ STYLE):

   ┌─────────────────────────────────────┐
   │    ⚠️  LỖI NGHIÊM TRỌNG             │
   │  App không thể tiếp tục hoạt động  │
   ├─────────────────────────────────────┤
   │                                     │
   │  Không kết nối được máy chủ        │
   │                                     │
   │  Vui lòng kiểm tra kết nối         │
   │  internet và thử lại               │
   │                                     │
   │  ┌───────────────────────────┐     │
   │  │ 📞 Liên hệ hỗ trợ          │     │
   │  │ Zalo: 0376838024          │     │
   │  └───────────────────────────┘     │
   │                                     │
   │  ▼ Chi tiết kỹ thuật               │
   │    Timeout 2 giây                  │
   │    Kết nối thất bại                │
   │                                     │
   │    Vui lòng kiểm tra:              │
   │    - Kết nối internet              │
   │    - Firewall có chặn app không    │
   │    - Thử lại sau vài phút          │
   │                                     │
   ├─────────────────────────────────────┤
   │         [Đóng App]                  │
   └─────────────────────────────────────┘

Bước 5: Bạn bấm "Đóng App"
Bước 6: App đóng hoàn toàn

📌 File local: KHÔNG có
📌 Sheet: KHÔNG có
📌 Trạng thái: BLOCKED_NO_CONNECTION (Bị chặn - Không có mạng)
📌 Giải pháp: Bật internet → Mở lại app
📌 Lưu ý: Chỉ timeout 2 giây (RẤT NHANH!)
```

---

## ⏱️ **PHẦN 2: MỞ APP LẦN SAU**

### **Tình huống 2A: Trial còn hạn**

```
⏱️ THỜI GIAN: < 0.1 giây (RẤT NHANH)

Bước 1: Bạn mở app (đã dùng trước đó)
Bước 2: App đọc thông tin trong máy (0.01 giây)
Bước 3: Còn hạn dùng thử (VD: còn 30 giây)
Bước 4: Cửa sổ app hiện ra NGAY LẬP TỨC
Bước 5: Dùng tiếp cho đến hết hạn

📌 File local: Có (đọc được)
📌 Sheet: KHÔNG kiểm tra (vì file local hợp lệ)
📌 Trạng thái: ALLOWED_TRIAL (Trial đang dùng)
📌 Tốc độ: RẤT NHANH (< 0.1 giây)
📌 Lưu ý: 99% trường hợp dùng app sẽ nhanh như thế này
```

### **Tình huống 2B: Trial hết hạn**

```
⏱️ THỜI GIAN: < 0.1 giây (NHANH)

Bước 1: Bạn mở app (đã hết 1 phút)
Bước 2: App đọc thông tin trong máy (0.01 giây)
Bước 3: Phát hiện hết hạn
Bước 4: Dialog hết hạn hiện ra (KHÔNG hiện cửa sổ chính):

   ┌─────────────────────────────────────┐
   │    ⏰ Hết lượt dùng thử              │
   ├─────────────────────────────────────┤
   │  Bạn đã hết lượt dùng thử 1 phút   │
   │                                     │
   │  Vui lòng kích hoạt để tiếp tục    │
   │                                     │
   │  [Kích hoạt]        [Thoát]        │
   └─────────────────────────────────────┘

Bước 5: Bạn chọn:
   - [Kích hoạt] → Sang Phần 3 (Đăng ký)
   - [Thoát] → App đóng

📌 File local: Có (nhưng hết hạn)
📌 Sheet: KHÔNG kiểm tra
📌 Trạng thái: BLOCKED_EXPIRED (Bị chặn - Hết hạn)
📌 Cửa sổ chính: KHÔNG hiện (chỉ hiện dialog)
📌 Tốc độ: RẤT NHANH
```

### **Tình huống 2C: Đã kích hoạt Pro**

```
⏱️ THỜI GIAN: < 0.1 giây (RẤT NHANH)

Bước 1: Bạn mở app (đã là Pro)
Bước 2: App đọc thông tin trong máy (0.01 giây)
Bước 3: Xác nhận Pro
Bước 4: Cửa sổ app hiện ra NGAY LẬP TỨC
Bước 5: Dùng vĩnh viễn, không hỏi lại

📌 File local: Có (Pro)
📌 Sheet: KHÔNG kiểm tra
📌 Trạng thái: ALLOWED_PRO (Pro - Vĩnh viễn)
📌 Tốc độ: RẤT NHANH (< 0.1 giây)
📌 Lưu ý: Pro giống Trial còn hạn, chỉ khác là vĩnh viễn
```

---

## 🔑 **PHẦN 3: ĐĂNG KÝ VÀ KÍCH HOẠT**

### **Tình huống 3A: Đăng ký email xin key**

```
⏱️ THỜI GIAN: 3-5 giây (mạng tốt)

Bước 1: Bạn bấm "Kích hoạt" trong dialog hết hạn
Bước 2: Dialog nhập email hiện ra
Bước 3: Nhập email của bạn
Bước 4: Bấm "Đăng ký"
Bước 5: App ghi email + mã máy lên Sheet (3-5 giây)
Bước 6: Thông báo thành công:
   "Đã gửi yêu cầu kích hoạt
    Vui lòng liên hệ Zalo: 0376838024
    để nhận key kích hoạt"
Bước 7: App đóng (chờ admin tạo key)

📌 File local: Vẫn là Trial hết hạn
📌 Sheet: Có thêm dòng mới:
   - Email: email bạn vừa nhập
   - Hardware ID: mã máy bạn
   - Status: "Pending" (Đang chờ)
📌 Trạng thái trên Sheet: PENDING (Chờ admin)
📌 Trạng thái app: Vẫn BLOCKED_EXPIRED (chưa có key)
📌 Bước tiếp: Chờ admin gửi key qua Zalo
```

### **Tình huống 3B: Nhận key và kích hoạt thành công**

```
⏱️ THỜI GIAN: 3-5 giây (mạng tốt)

Bước 1: Admin gửi key cho bạn qua Zalo (VD: KEY-A1B2-C3D4-E5F6)
Bước 2: Bạn mở app lại
Bước 3: Dialog hết hạn hiện ra
Bước 4: Bấm "Kích hoạt"
Bước 5: Nhập:
   - Email: (email đã đăng ký)
   - Key: KEY-A1B2-C3D4-E5F6
Bước 6: Bấm "Kích hoạt"
Bước 7: App kiểm tra key (3-5 giây):
   ✅ Email khớp với hệ thống
   ✅ Key đúng
   ✅ Key chưa hết hạn (< 10 phút)
Bước 8: Kích hoạt thành công!
Bước 9: Dialog thông báo:
   "🎉 Kích hoạt thành công!
    Bạn đã là người dùng Pro"
Bước 10: Cửa sổ app hiện ra
Bước 11: Dùng vĩnh viễn

📌 File local: Đã chuyển sang Pro
📌 Sheet: Status chuyển từ "Pending" → "Pro"
📌 Trạng thái: ALLOWED_PRO (Pro - Vĩnh viễn)
📌 Key: Đã xác thực thành công
```

### **Tình huống 3C: Key hết hạn (nhập quá 10 phút)**

```
⏱️ THỜI GIAN: 3-5 giây (nhưng thất bại)

Bước 1: Admin tạo key cho bạn lúc 10:00
Bước 2: Bạn bận, đến 10:15 mới nhập (15 phút sau)
Bước 3: App kiểm tra key (3-5 giây)
Bước 4: Phát hiện:
   ✅ Email đúng
   ✅ Key đúng
   ❌ Key hết hạn (> 10 phút)
Bước 5: Thông báo lỗi:
   "Key đã hết hạn (quá 10 phút)
    Vui lòng liên hệ admin để lấy key mới"
Bước 6: Bạn liên hệ Zalo
Bước 7: Admin tạo key MỚI
Bước 8: Quay lại Tình huống 3B

📌 File local: Vẫn là Trial hết hạn
📌 Sheet: Status vẫn "Pending"
📌 Trạng thái: BLOCKED_EXPIRED
📌 Giải pháp: Xin key mới từ admin
📌 Lưu ý: Key CHỈ hợp lệ 10 phút sau khi tạo
```

### **Tình huống 3D: Nhập sai email khi kích hoạt**

```
⏱️ THỜI GIAN: 3-5 giây (nhưng thất bại)

Bước 1: Bạn đăng ký bằng email: abc@gmail.com
Bước 2: Admin tạo key cho abc@gmail.com
Bước 3: Bạn nhập:
   - Email: xyz@gmail.com (SAI!)
   - Key: KEY-A1B2-C3D4-E5F6
Bước 4: App kiểm tra (3-5 giây)
Bước 5: Phát hiện:
   ❌ Email không khớp với key
Bước 6: Thông báo lỗi:
   "Email không khớp với key
    Vui lòng nhập đúng email đã đăng ký"
Bước 7: Nhập lại email đúng: abc@gmail.com
Bước 8: Thành công

📌 Lỗi thường gặp: Nhầm email
📌 Giải pháp: Kiểm tra kỹ email đã đăng ký
```

---

## 🗑️ **PHẦN 4: FILE BỊ XÓA/HỎNG**

### **Tình huống 4A: File bị xóa (Trial) + Có mạng**

```
⏱️ THỜI GIAN: 3-5 giây (khôi phục tự động)

Bước 1: Bạn đang dùng Trial (còn 30 giây)
Bước 2: Ai đó xóa file thông tin trong máy (Cấp 2)
Bước 3: App phát hiện ngay (< 1 giây)
   → FileSystemWatcher theo dõi file 24/7
Bước 4: App truy cập Sheet (Cấp 1) - 3-5 giây
   → Sheet là trung tâm dữ liệu
Bước 5: Tìm thấy mã máy bạn trên Sheet
   → Status: Trial
   → End time: Còn 30 giây
Bước 6: Tải thông tin từ Sheet về (Cấp 1 → Cấp 2)
Bước 7: Tạo lại file local (Cấp 2) từ Sheet (Cấp 1)
Bước 8: Thông báo:
   "✅ Đã khôi phục thông tin thành công!"
Bước 9: App tiếp tục chạy bình thường

📌 Cấp 1 (Sheet): Có - Nguồn dữ liệu CHÍNH
📌 Cấp 2 (File local): Bị xóa → Tạo lại từ Cấp 1 ✅
📌 Trạng thái: Vẫn là Trial
📌 Thời gian còn lại: GIỮ NGUYÊN (30 giây)
📌 Logic: Cấp 1 là TRUTH → Khôi phục Cấp 2 từ Cấp 1
📌 Lưu ý: Hoàn toàn tự động, không cần làm gì
```

### **Tình huống 4B: File bị xóa (Pro) + Có mạng**

```
⏱️ THỜI GIAN: 3-5 giây (khôi phục tự động)

Bước 1: Bạn đã là Pro
Bước 2: File thông tin bị xóa
Bước 3: App phát hiện ngay (< 1 giây)
Bước 4: Kết nối hệ thống (3-5 giây)
Bước 5: Tìm thấy:
   - Mã máy bạn
   - Status: "Pro"
   - Email: email đã kích hoạt
   - Key: key đã dùng
Bước 6: Tải thông tin về
Bước 7: Tạo lại file Pro trong máy
Bước 8: Thông báo:
   "✅ Đã khôi phục tài khoản Pro thành công!"
Bước 9: Tiếp tục dùng Pro

📌 File local: Bị xóa → Tạo lại TỰ ĐỘNG
📌 Sheet: Có (lưu trạng thái Pro)
📌 Trạng thái: Vẫn là Pro
📌 KHÔNG mất kích hoạt
📌 Lưu ý: Sheet là backup an toàn
```

### **Tình huống 4C: File bị xóa + Không có mạng (BLOCK APP)**

```
⏱️ THỜI GIAN: 2 giây (thất bại → block)

Bước 1: File thông tin bị xóa (Cấp 2 MẤT)
Bước 2: App phát hiện ngay
Bước 3: Thử truy cập Sheet (Cấp 1):
   → Timeout: 2 giây
   → KHÔNG kết nối được
Bước 4: KHÔNG THỂ verify dữ liệu từ Cấp 1
   → Không biết Cấp 1 có gì
   → Không biết Trial còn hạn không
   → Không biết Pro hay Trial
Bước 5: Logic bảo mật: KHÔNG tạo file mới
   → Vì không thể xác minh từ Cấp 1
Bước 6: FatalErrorDialog hiện ra:
   "⚠️ Không thể khôi phục thông tin
    Vui lòng kết nối internet"
Bước 7: UI bị disable (xám toàn bộ)
Bước 8: App bị BLOCK - Không dùng được

📌 Cấp 1 (Sheet): Có nhưng KHÔNG truy cập được
📌 Cấp 2 (File local): Bị xóa, KHÔNG tạo lại (vì không verify Cấp 1)
📌 Trạng thái: BLOCKED - Không thể xác định
📌 Logic: KHÔNG có Cấp 2 + KHÔNG access Cấp 1 = BLOCK
📌 Giải pháp: Bật internet → Khởi động lại app → Khôi phục từ Cấp 1
📌 Lý do: Ngăn hack tạo Trial mới khi offline
```

### **Tình huống 4D: File bị sửa đổi (hack)**

```
⏱️ THỜI GIAN: 3-5 giây (phát hiện + khôi phục)

Bước 1: Ai đó cố sửa file để kéo dài Trial (hack Cấp 2)
Bước 2: App đọc file → Phát hiện chữ ký KHÔNG ĐÚNG
   → File dùng mã hóa AES-256 + HMAC signature
   → Sửa 1 byte → Chữ ký sai ngay
Bước 3: Coi như Cấp 2 bị corrupt
Bước 4: Truy cập Cấp 1 (Sheet) - 3-5 giây
   → Sheet là SOURCE OF TRUTH
   → Không thể hack được
Bước 5: Tải thông tin GỐC từ Cấp 1
Bước 6: Tạo lại Cấp 2 ĐÚNG từ Cấp 1
Bước 7: Thông báo:
   "⚠️ Phát hiện file bị sửa đổi
    Đã khôi phục về trạng thái gốc từ hệ thống"

📌 Cấp 1 (Sheet): KHÔNG thể hack (trên Google Cloud)
📌 Cấp 2 (File local): Bị hack → Khôi phục từ Cấp 1 ✅
📌 Trạng thái: Giữ theo Cấp 1 (không hack được)
📌 Bảo mật: Cấp 1 luôn ĐÚNG > Cấp 2
📌 Logic: Cấp 2 sai → Tin Cấp 1 → Khôi phục
```

---

## 📡 **PHẦN 5: VẤN ĐỀ MẠNG**

### **Tình huống 5A: Mất mạng giữa chừng (đang dùng Trial)**

```
Bước 1: Bạn đang dùng Trial (còn 30 giây)
Bước 2: Mất mạng đột ngột
Bước 3: App VẪN chạy bình thường
Bước 4: Dùng tiếp cho đến hết 30 giây
Bước 5: Hết hạn → Dialog kích hoạt hiện ra
Bước 6: Bấm "Kích hoạt" → Cần internet
Bước 7: Không có mạng → Không kích hoạt được

📌 File local: Có
📌 Sheet: Không truy cập được (nhưng KHÔNG SAO)
📌 Trạng thái: Vẫn dùng được đến hết hạn
📌 Kích hoạt: CẦN có mạng
📌 Lưu ý: File local đủ để dùng đến hết hạn
```

### **Tình huống 5B: Mất mạng giữa chừng (đã Pro)**

```
Bước 1: Bạn đã là Pro
Bước 2: Mất mạng đột ngột
Bước 3: App VẪN chạy bình thường
Bước 4: Dùng vĩnh viễn (KHÔNG cần mạng)

📌 File local: Có (Pro)
📌 Sheet: Không cần truy cập
📌 Trạng thái: Pro - KHÔNG ảnh hưởng
📌 Kết luận: Pro KHÔNG phụ thuộc internet
📌 Lưu ý: Chỉ cần mạng khi kích hoạt lần đầu
```

### **Tình huống 5C: Mạng chậm khi đăng ký**

```
⏱️ THỜI GIAN: 2 giây (thất bại)

Bước 1: Bạn đăng ký email
Bước 2: Mạng RẤT chậm
Bước 3: App thử kết nối:
   → Timeout: 2 giây
Bước 4: Dialog lỗi hiện ra:
   "Không kết nối được máy chủ
    Vui lòng thử lại"
Bước 5: Bạn thử lại khi mạng tốt hơn

📌 Sheet: CHƯA ghi được
📌 Trạng thái: Vẫn là Trial hết hạn
📌 Giải pháp: Thử lại khi mạng tốt
```

---

## 💻 **PHẦN 6: ĐỔI MÁY/CÀI LẠI**

### **Tình huống 6A: Chuyển sang máy mới (Trial)**

```
Bước 1: Bạn dùng máy A với Trial
Bước 2: Chuyển sang máy B
Bước 3: Cài app trên máy B
Bước 4: App tạo mã máy B (KHÁC mã máy A)
Bước 5: Kiểm tra Sheet → Không tìm thấy mã máy B
Bước 6: Tạo Trial MỚI 1 phút cho máy B

📌 Mã máy: Mỗi máy MỘT MÃ khác nhau
📌 Trial: Mỗi máy được 1 lần dùng thử RIÊNG
📌 Sheet: Có 2 dòng (máy A + máy B)
📌 Lưu ý: Không chuyển Trial từ máy này sang máy khác
```

### **Tình huống 6B: Chuyển sang máy mới (Pro)**

```
Bước 1: Bạn đã kích hoạt Pro trên máy A
Bước 2: Chuyển sang máy B
Bước 3: Cài app trên máy B
Bước 4: App tạo mã máy B (KHÁC mã máy A)
Bước 5: Kiểm tra Sheet → Không tìm thấy mã máy B
Bước 6: Tạo Trial 1 phút cho máy B
Bước 7: Hết Trial → Đăng ký email + Nhận key mới
Bước 8: Kích hoạt Pro cho máy B

📌 Mã máy: Mỗi máy phải kích hoạt RIÊNG
📌 Pro: KHÔNG chuyển được sang máy khác
📌 Giải pháp: Mua thêm license hoặc liên hệ admin
📌 Lưu ý: Mỗi license = 1 máy
```

### **Tình huống 6C: Cài lại Windows (cùng máy)**

```
Bước 1: Bạn đã là Pro trên máy A
Bước 2: Cài lại Windows
Bước 3: Mã máy THAY ĐỔI (do Windows mới)
   → Windows Product ID mới
   → BIOS/Motherboard giữ nguyên
   → Kết quả: Mã máy KHÁC
Bước 4: Cài app lại
Bước 5: App coi như máy mới
Bước 6: Tạo Trial 1 phút
Bước 7: Cần đăng ký + kích hoạt lại

📌 Mã máy: Thay đổi khi cài lại Windows
📌 Pro: MẤT (cần kích hoạt lại)
📌 Lưu ý: NÊN liên hệ admin TRƯỚC khi cài lại Windows
📌 Giải pháp: Admin có thể hỗ trợ chuyển license
```

---

## 📊 **BẢNG TÓM TẮT THỜI GIAN**

| Tình huống | Thời gian | Kết quả |
|---|---|---|
| **Mở app (có file hợp lệ)** | < 0.1s | Cửa sổ hiện ngay |
| **Lần đầu cài (mạng tốt)** | 3-5s | Tạo Trial 1 phút (NHANH!) |
| **Lần đầu cài (mạng chậm)** | 30-35s | Tạo Trial 1 phút |
| **Lần đầu cài (không mạng)** | 2s | Dialog lỗi + Đóng app |
| **Đăng ký email** | 3-5s | Status: Pending |
| **Kích hoạt key** | 3-5s | Chuyển sang Pro |
| **Khôi phục file bị xóa** | 3-5s | Tự động recovery |
| **Timeout (không mạng)** | 2s | Timeout 2 giây |

---

## 🔒 **BẢNG TÓM TẮT TRẠNG THÁI**

| Trạng thái | Mô tả | Cửa sổ chính | Có dùng được không? |
|---|---|---|---|
| **INITIALIZING** | Đang kiểm tra | Chưa hiện | Chờ... |
| **ALLOWED_TRIAL** | Trial còn hạn | Hiện ngay | ✅ Dùng được |
| **ALLOWED_PRO** | Pro vĩnh viễn | Hiện ngay | ✅ Dùng được |
| **BLOCKED_EXPIRED** | Hết hạn Trial | KHÔNG hiện | ❌ Bị chặn |
| **BLOCKED_NO_CONNECTION** | Không có mạng | KHÔNG hiện | ❌ Bị chặn |
| **BLOCKED_ERROR** | Lỗi hệ thống | KHÔNG hiện | ❌ Bị chặn |
| **PENDING (Sheet)** | Chờ admin tạo key | Không phải trạng thái app | Chờ key |

---

## 💡 **NHỮNG LƯU Ý QUAN TRỌNG**

### ✅ **Nên làm:**
1. Dùng thử 1 phút trước khi quyết định mua
2. Lưu email và key đã nhận
3. Nhập key NGAY (trong 10 phút)
4. Liên hệ admin ngay khi có vấn đề
5. Giữ kết nối internet khi đăng ký/kích hoạt

### ❌ **Không nên:**
1. Xóa file thông tin (nhưng xóa cũng khôi phục được)
2. Sửa file để hack (bảo mật phát hiện ngay)
3. Chia sẻ key cho người khác (mỗi máy một key riêng)
4. Cài lại Windows mà không liên hệ admin trước
5. Chờ quá 10 phút mới nhập key

### 🆘 **Khi gặp vấn đề:**
1. Liên hệ Zalo: **0376838024**
2. Kiểm tra file log: `new/logs/test.log`
3. Chụp màn hình lỗi gửi cho admin
4. Mô tả chi tiết:
   - Bạn đang làm gì?
   - Lỗi gì hiện ra?
   - Có mạng không?
   - Trial hay Pro?

---

## 🔧 **CHI TIẾT KỸ THUẬT (Cho admin)**

### **Retry Logic:**
```
MAX_RETRIES = 1
TIMEOUT_SECONDS = 2

Chỉ 1 lần thử: 2 giây
TỔNG: 2 giây (RẤT NHANH!)
```

### **Dialog Style:**
```
- FatalErrorDialog.xaml: Dialog đẹp với header, contact box, technical details
- TrialExpiredDialog.xaml: Dialog hết hạn với nút kích hoạt
- ActivationDialog.xaml: Dialog nhập email/key
- ProInfoDialog.xaml: Dialog thông báo thành công
```

### **State Machine:**
```
AppStateManager: Boss quản lý trạng thái duy nhất
LicenseStateResolver: Quyết định trạng thái dựa trên file local + Sheet
App.xaml.cs: Event-driven, phản ứng với state changes
```

---

## 🏗️ **KIẾN TRÚC DỮ LIỆU 2 CẤP (QUAN TRỌNG!)**

### **📊 Cấp 1: Google Sheet - TRUNG TÂM DỮ LIỆU**

```
Vai trò: SOURCE OF TRUTH (Nguồn sự thật duy nhất)

Đặc điểm:
- Là trung tâm dữ liệu CHÍNH
- Có quyền cao nhất, ưu tiên số 1
- Lưu TẤT CẢ thông tin:
  • Hardware ID (mã máy)
  • Trial: Start time, End time, Status
  • Pro: Email, Key, Activated date
  • Pending: Email đăng ký chờ admin
- Backup an toàn trên Google Cloud
- Truy cập qua internet
- Không bao giờ bị mất (trừ khi admin xóa)

Vị trí: https://docs.google.com/spreadsheets/... (chỉ admin truy cập)
```

### **💾 Cấp 2: File Local - BẢN SAO CACHE**

```
Vai trò: CACHE (Bản sao để app chạy nhanh)

Đặc điểm:
- Là BẢN SAO từ Cấp 1
- Lưu trữ TẠM THỜI trên máy user
- Cho phép app chạy OFFLINE (sau khi đã sync)
- Mã hóa AES-256 + HMAC signature
- CÓ THỂ bị:
  • Xóa (user hoặc virus)
  • Sửa (hack attempt)
  • Corrupt (lỗi ổ cứng)
  • Rename/Move

Vị trí: C:\Users\...\autotrans\new\license.dat
```

---

### **🔄 LOGIC PHỤC HỒI - QUY TẮC VÀNG:**

#### **Rule 1: Cấp 1 luôn ĐÚNG, Cấp 2 có thể SAI**

```
Nếu Cấp 1 ≠ Cấp 2:
  → Tin Cấp 1
  → Khôi phục Cấp 2 từ Cấp 1
```

#### **Rule 2: Không có Cấp 2 → Truy cập Cấp 1**

```
Nếu file local bị xóa/corrupt:
  
  CÓ MẠNG:
  1. Truy cập Cấp 1 (Sheet)
  2. Nếu Cấp 1 có data:
     → Tải về → Tạo lại Cấp 2 ✅
     → App tiếp tục chạy
  3. Nếu Cấp 1 không có data:
     → Ghi mới lên Cấp 1
     → Tạo Cấp 2 từ Cấp 1 ✅
     → App cho dùng Trial mới
  
  KHÔNG CÓ MẠNG:
  1. Thử truy cập Cấp 1 → TIMEOUT (2s)
  2. KHÔNG thể verify dữ liệu
  3. ❌ BLOCK APP:
     → FatalErrorDialog
     → Disable UI
     → KHÔNG tạo Cấp 2 (vì không biết Cấp 1 có gì)
```

#### **Rule 3: Có Cấp 2 hợp lệ → Chạy OFFLINE**

```
Nếu Cấp 2 tồn tại + chữ ký đúng:
  → App chạy bình thường
  → KHÔNG cần kết nối Cấp 1
  → Dùng được offline (cho đến hết hạn)
```

---

### **🔐 BẢO MẬT: Tại sao PHẢI có Cấp 1?**

#### **Kịch bản hack bị chặn:**

```
❌ HACK #1: Tắt mạng → Xóa file → Tạo Trial mới?
   → App thử ghi lên Sheet → FAIL (no network)
   → KHÔNG tạo file mới
   → Dialog lỗi + Block app ✅

❌ HACK #2: Sửa file để kéo dài Trial?
   → Chữ ký HMAC sai ngay
   → App coi như corrupt → Truy cập Sheet
   → Khôi phục đúng từ Sheet ✅

❌ HACK #3: Xóa file → Bật mạng → Cài lại?
   → Sheet đã có mã máy
   → App tải data cũ về
   → Nếu hết hạn → Vẫn hết hạn ✅

✅ CHÍNH ĐÁNG: Mua Pro
   → Admin ghi vào Sheet
   → App tải về → Dùng vĩnh viễn ✅
```

---

### **📊 LƯU ĐỒ QUYẾT ĐỊNH:**

```
┌─────────────────────────────────────┐
│   App khởi động / File bị xóa       │
└──────────────┬──────────────────────┘
               │
               ▼
       ┌───────────────┐
       │ Có file local? │
       └───┬───────┬───┘
           │       │
          YES     NO
           │       │
           ▼       ▼
    ┌──────────┐  ┌──────────────────┐
    │ Chữ ký OK│  │ Truy cập Sheet   │
    └─┬────┬───┘  │ (Cấp 1)          │
      │    │      └─────┬────────┬───┘
     YES  NO            │        │
      │    │           YES      NO
      ▼    │            │        │
  ┌───────┐│       ┌────▼────┐  │
  │CHẠY OK││       │Có data? │  │
  └───────┘│       └──┬───┬──┘  │
           │          │   │     │
           │         YES  NO    │
           │          │   │     │
           ▼          ▼   ▼     ▼
    ┌──────────────┐ │  ┌────────────┐
    │Truy cập Sheet│ │  │Ghi Sheet?  │
    │Khôi phục file│ │  └─┬────────┬─┘
    └──────────────┘ │   YES      NO
                     │    │        │
                     ▼    ▼        ▼
              ┌────────────┐  ┌──────────┐
              │Tạo Cấp 2   │  │ BLOCK    │
              │từ Cấp 1    │  │ APP      │
              └────────────┘  └──────────┘
```

---

### **💡 HIỂU ĐƠN GIẢN:**

**Giống như ngân hàng:**
- **Cấp 1 (Sheet)** = Server ngân hàng (giữ tiền thật)
- **Cấp 2 (File)** = App ngân hàng trên điện thoại (cache)

**Khi mất điện thoại:**
- Mua điện thoại mới
- Đăng nhập app ngân hàng
- → Tải lại dữ liệu từ server ✅
- → Số dư vẫn đúng

**Nếu không có internet:**
- Không đăng nhập được
- Không xem được số dư
- → PHẢI có mạng để verify ✅

**Tương tự với app:**
- Xóa file = Mất điện thoại
- Sheet = Server ngân hàng
- Có mạng → Tải lại ✅
- Không mạng → Block ❌

---

**Bạn có câu hỏi về kiến trúc này không?**
