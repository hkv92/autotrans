# Cải Tiến Bảo Mật

## Tóm Tắt Các Cải Tiến Bảo Mật

Tài liệu này tổng hợp các cải tiến bảo mật đã được triển khai trong ứng dụng autoVideo v1.0 by aiautotool.

## Bảng Tóm Tắt Lỗ Hổng Và Giải Pháp

| Lỗ Hổng Ban Đầu | Mức Độ Nghiêm Trọng | Giải Pháp Đã Triển Khai |
|-----------------|---------------------|-------------------------|
| Khóa API được ghi cứng trong mã nguồn | Cao | Chuyển sang sử dụng biến môi trường (.env) |
| Hash mật khẩu yếu (MD5) | Cao | Nâng cấp lên thuật toán bcrypt + salt |
| Lưu trữ token không an toàn | Trung bình | Mã hóa file token, thêm khóa thiết bị |
| Thiếu bảo vệ CSRF/XSS | Trung bình | Thêm sanitize_input() và kiểm tra token |
| Truy vấn SQL không an toàn | Cao | Sử dụng tham số hóa thông qua ORM của Supabase |
| Thiếu kiểm soát truy cập | Trung bình | Thêm cơ chế xác thực thiết bị, kiểm tra phiên |
| Hash ID thiết bị yếu | Thấp | Chuyển từ MD5 sang SHA-256 |
| Thiếu giới hạn yêu cầu OTP | Thấp | Giới hạn số lần gửi lại và thời gian thử |

## Chi Tiết Cải Tiến

### 1. Chuyển Từ Khóa API Ghi Cứng Sang Biến Môi Trường
**Vấn đề:** Khóa API của Supabase được ghi cứng trong mã nguồn, dễ bị lộ thông qua kiểm tra mã nguồn.

**Giải pháp:**
- Sử dụng file `.env` để lưu trữ các thông tin nhạy cảm
- Thêm thư viện `python-dotenv` để đọc biến môi trường
- Đảm bảo file `.env` được thêm vào `.gitignore`

### 2. Nâng Cấp Thuật Toán Hash Mật Khẩu
**Vấn đề:** Sử dụng MD5 hash không an toàn cho mật khẩu, dễ bị tấn công bằng rainbow tables.

**Giải pháp:**
- Chuyển sang sử dụng thuật toán bcrypt
- Thêm salt ngẫu nhiên cho mỗi mật khẩu
- Tăng số vòng lặp (work factor) để chống lại tấn công brute force

### 3. Cải Thiện Lưu Trữ Token
**Vấn đề:** Token được lưu dưới dạng plaintext trong file json.

**Giải pháp:**
- Mã hóa token trước khi lưu vào file
- Thêm thông tin thiết bị vào token để phát hiện sử dụng trái phép
- Tự động vô hiệu hóa token khi phát hiện bất thường

### 4. Bảo Vệ Chống CSRF/XSS
**Vấn đề:** Thiếu cơ chế phòng chống tấn công Cross-Site Request Forgery và Cross-Site Scripting.

**Giải pháp:**
- Thêm hàm `sanitize_input()` để làm sạch dữ liệu đầu vào
- Thêm token CSRF trong các form
- Sử dụng Content Security Policy để giới hạn các nguồn tài nguyên

### 5. Cải Thiện Hash ID Thiết Bị
**Vấn đề:** Sử dụng MD5 để tạo ID thiết bị dễ bị va chạm và có thể dự đoán.

**Giải pháp:**
- Chuyển sang sử dụng SHA-256 để tạo ID thiết bị
- Thêm thông tin ngẫu nhiên vào chuỗi hash để tăng tính phức tạp
- Xác thực chéo ID thiết bị với thông tin phần cứng

### 6. Giới Hạn Thử OTP và Gửi Lại
**Vấn đề:** Không có giới hạn số lần thử OTP hoặc yêu cầu gửi lại mã.

**Giải pháp:**
- Thêm `otp_attempts` vào bảng người dùng để theo dõi số lần thử
- Giới hạn 5 lần thử sai OTP liên tiếp
- Giới hạn 3 lần gửi lại OTP trong khoảng 10 phút

## Cập Nhật Cơ Sở Dữ Liệu

Đã thêm các trường mới vào cơ sở dữ liệu:

- **Bảng users:**
  - `otp_attempts` (INT): Số lần thử mã OTP
  - `account_locked` (BOOLEAN): Trạng thái khóa tài khoản
  - `locked_until` (TIMESTAMP): Thời gian mở khóa
  - `last_ip` (VARCHAR): Địa chỉ IP đăng nhập cuối

- **Bảng otp_verification:**
  - `created_at` (TIMESTAMP): Thời gian tạo OTP
  - `expires_at` (TIMESTAMP): Thời gian hết hạn
  - `attempts` (INT): Số lần thử
  - `verified` (BOOLEAN): Trạng thái xác thực

## Lưu Ý Triển Khai

1. Cần cập nhật mật khẩu của người dùng hiện tại sang định dạng bcrypt khi họ đăng nhập
2. Cần chuyển đổi các file token hiện tại sang định dạng mã hóa
3. Áp dụng giới hạn OTP không ảnh hưởng đến tài khoản đã tạo trước đó 