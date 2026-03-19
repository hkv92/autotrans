# Service Account vs OAuth 2.0

## Tình huống sử dụng

**Bạn có**: 1 Google Sheet để lưu database (username, password, hardware ID, trial data...)

**User của bạn**: Dùng app để đăng ký/kích hoạt license

**Yêu cầu**: App tự động ghi data vào Sheet **MÀ USER KHÔNG ĐƯỢC XEM SHEET ĐÓ**

---

## Service Account (✅ Phương thức đúng)

### Cách hoạt động:
```
User dùng app → App tự động ghi vào Sheet
                    ↓
              Sheet của ADMIN (bạn)
              User KHÔNG thấy Sheet này
```

### Đặc điểm:
- App có "chìa khóa" cố định (service account JSON file) để ghi vào Sheet của bạn
- User chỉ dùng app, **KHÔNG cần đăng nhập Google**
- User **KHÔNG thấy Sheet**, KHÔNG cần quyền truy cập
- App hoạt động như một "robot" với credentials được cấp sẵn
- **Đơn giản, nhanh, không cần user interaction**

### Khi nào dùng:
- ✅ App backend tự động đọc/ghi Sheet
- ✅ Sheet là database của admin, không chia sẻ cho user
- ✅ Không cần truy cập data của người dùng cụ thể
- ✅ Chỉ cần share Sheet cho service account email

### Setup:
1. Tạo Service Account trong Google Cloud Console
2. Download file JSON credentials
3. Share Google Sheet với email service account (ví dụ: `my-service@project.iam.gserviceaccount.com`)
4. App sử dụng file JSON để authenticate tự động

---

## OAuth 2.0 (❌ Không phù hợp cho use case này)

### Cách hoạt động:
```
User dùng app → App yêu cầu user ĐĂNG NHẬP Google
                    ↓
              User phải CHO PHÉP app truy cập
                    ↓
              App truy cập Sheet của USER đó
              (KHÔNG phải Sheet của admin!)
```

### Đặc điểm:
- Yêu cầu user đăng nhập tài khoản Google của họ
- Mở trình duyệt để user xác nhận và cho phép quyền truy cập
- App truy cập **Sheet của user đó**, KHÔNG phải Sheet của admin
- Token được lưu trong `token.json` sau lần đầu authorize
- **Phức tạp hơn, cần user interaction**

### Khi nào dùng:
- ✅ App cho phép user đăng nhập bằng tài khoản Google của họ
- ✅ Truy cập Sheets **thuộc về user đó** (không phải sheet admin tạo)
- ✅ Ví dụ: App giống Google Drive viewer, user đăng nhập để xem sheets của chính họ
- ✅ User cần kiểm soát quyền truy cập của app

### Tại sao KHÔNG dùng cho database admin:
- ❌ User không có quyền truy cập Sheet database của bạn
- ❌ Cần user đăng nhập → trải nghiệm phức tạp không cần thiết
- ❌ App chỉ có thể truy cập data của user đó, không phải Sheet chung

---

## Kết luận

**Cho use case: Sheet database bí mật của admin**
- ✅ **CHỈ dùng Service Account**
- ❌ KHÔNG dùng OAuth 2.0

**Lý do**:
- User không cần và không được phép xem Sheet database
- App tự động ghi data vào Sheet của admin
- Đơn giản, nhanh, không cần user can thiệp

---

## So sánh tóm tắt

| Tiêu chí | Service Account | OAuth 2.0 |
|----------|----------------|-----------|
| **User cần đăng nhập?** | ❌ Không | ✅ Có (qua trình duyệt) |
| **Truy cập Sheet nào?** | Sheet của admin | Sheet của user |
| **User thấy Sheet?** | ❌ Không | ✅ Có (Sheet của họ) |
| **Setup phức tạp?** | ⭐ Đơn giản | ⭐⭐⭐ Phức tạp |
| **Cho database admin?** | ✅ Hoàn hảo | ❌ Không phù hợp |
| **Cho app cá nhân user?** | ❌ Không phù hợp | ✅ Hoàn hảo |
