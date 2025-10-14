# Tài liệu bảo mật

Tài liệu này mô tả các cải tiến bảo mật đã được triển khai trong ứng dụng và hướng dẫn thiết lập.

## Cải tiến bảo mật đã triển khai

### 1. Bảo vệ thông tin nhạy cảm
- **Sử dụng biến môi trường**: API keys và thông tin nhạy cảm được lưu trong file `.env` thay vì hardcode
- **Mã hóa file token**: Token xác thực được mã hóa trước khi lưu vào file cục bộ

### 2. Tăng cường hash mật khẩu
- **Sử dụng bcrypt**: Thay thế SHA-256 bằng bcrypt để hash mật khẩu
- **Salt ngẫu nhiên**: Mỗi mật khẩu được hash với salt riêng biệt
- **Xác thực tương thích**: Hỗ trợ cả mật khẩu đã hash bằng bcrypt và SHA-256 (cho phiên bản cũ)

### 3. Bảo mật ID thiết bị
- **SHA-256 thay cho MD5**: Sử dụng SHA-256 thay cho MD5 để tạo device_id
- **Logging tăng cường**: Cải thiện logging để dễ dàng debug và phát hiện vấn đề

### 4. Bảo vệ chống brute force OTP
- **Giới hạn số lần thử OTP**: Tối đa 5 lần thử OTP
- **Giới hạn số lần gửi lại OTP**: Tối đa 5 lần gửi lại OTP
- **Reset OTP**: Tự động tạo OTP mới khi vượt quá số lần thử

### 5. Bảo vệ chống SQL Injection và XSS
- **Sanitize input**: Dữ liệu đầu vào được sanitize để ngăn chặn tấn công SQL injection và XSS
- **Xử lý ký tự đặc biệt**: Loại bỏ các ký tự nguy hiểm trong input

## Hướng dẫn thiết lập

### 1. Cài đặt các thư viện cần thiết
```bash
pip install python-dotenv bcrypt cryptography
```

### 2. Thiết lập file .env
Tạo file `.env` trong thư mục gốc của ứng dụng và thêm các thông tin sau:
```
SUPABASE_URL=https://your-project-url.supabase.co
SUPABASE_KEY=your-supabase-api-key
EMAIL_SERVER=smtp.example.com
EMAIL_PORT=587
EMAIL_USER=your-email@example.com
EMAIL_PASSWORD=your-email-password
```

### 3. Cập nhật Schema Supabase
Thêm các trường sau vào bảng `users`:
```sql
ALTER TABLE users 
ADD COLUMN otp_attempts INTEGER DEFAULT 0,
ADD COLUMN otp_resend_count INTEGER DEFAULT 0;
```

## Các biện pháp bảo mật bổ sung nên áp dụng

1. **Kích hoạt xác thực 2 yếu tố (2FA)**
2. **Thiết lập HTTPS cho tất cả kết nối API**
3. **Thiết lập Rate Limiting trên API**
4. **Thiết lập WAF (Web Application Firewall)**
5. **Sao lưu dữ liệu định kỳ**

## Báo cáo lỗi bảo mật

Nếu bạn phát hiện lỗi bảo mật, vui lòng báo cáo tới:
- Email: security@example.com
- Không công khai lỗi bảo mật trên các kênh công cộng

## Kiểm tra bảo mật định kỳ

Nên thực hiện kiểm tra bảo mật định kỳ, bao gồm:
- Quét vulnerability trong các dependencies
- Penetration testing
- Code review tập trung vào bảo mật 