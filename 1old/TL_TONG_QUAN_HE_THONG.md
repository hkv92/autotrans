# Tổng Quan Hệ Thống

## Giới Thiệu
Đây là tài liệu tổng quan về hệ thống quản lý thiết bị, xác thực người dùng và kích hoạt ứng dụng. Hệ thống được thiết kế để đảm bảo chỉ những thiết bị được ủy quyền mới có thể sử dụng ứng dụng, đồng thời theo dõi thời gian dùng thử và trạng thái kích hoạt.

## Các Thành Phần Chính

### 1. Quản Lý Thiết Bị
- **Tạo ID Thiết Bị**: Tạo ID duy nhất dựa trên thông tin phần cứng (hostname và địa chỉ MAC)
- **Đăng Ký Thiết Bị**: Đăng ký thiết bị mới với máy chủ Supabase
- **Kích Hoạt Thiết Bị**: Xác minh và kích hoạt thiết bị để sử dụng ứng dụng
- **Theo Dõi Thời Gian Dùng Thử**: Quản lý và hiển thị thời gian dùng thử còn lại

### 2. Xác Thực Người Dùng
- **Đăng Nhập/Đăng Ký**: Quản lý quá trình đăng nhập và đăng ký người dùng
- **Xác Minh OTP**: Sử dụng mã OTP để xác minh thiết bị mới
- **Quên Mật Khẩu**: Quy trình đặt lại mật khẩu qua email
- **Quản Lý Phiên**: Theo dõi và duy trì trạng thái đăng nhập của người dùng

### 3. Giao Tiếp với Supabase
- **Supabase Client**: Kết nối với dịch vụ Supabase để quản lý dữ liệu
- **API Keys**: Quản lý khóa API để truy cập dịch vụ Supabase
- **Theo Dõi Thiết Bị**: Giám sát trạng thái thiết bị và phát hiện thay đổi

### 4. Hệ Thống Ghi Log
- **Logger Manager**: Quản lý việc ghi log cho toàn bộ ứng dụng
- **Theo Dõi Lỗi**: Ghi lại và báo cáo lỗi xảy ra trong quá trình sử dụng
- **Ghi Log Hoạt Động**: Ghi lại các hoạt động chính của người dùng và hệ thống

## Quy Trình Kích Hoạt

1. **Khởi Tạo Ứng Dụng**
   - Tạo ID thiết bị duy nhất
   - Kiểm tra kết nối internet
   - Tạo file cấu hình với giá trị mặc định

2. **Kiểm Tra Trạng Thái Kích Hoạt**
   - Xác minh thiết bị đã được kích hoạt chưa
   - Kiểm tra thời gian dùng thử còn lại (nếu có)
   - Hiển thị thông tin phù hợp cho người dùng

3. **Xử Lý Các Trường Hợp Kích Hoạt**
   - Thiết bị đã kích hoạt: cho phép sử dụng tất cả chức năng
   - Thiết bị mới: yêu cầu đăng ký thông tin người dùng
   - Thiết bị trong thời gian dùng thử: hiển thị số ngày còn lại

4. **Đăng Ký Người Dùng Mới**
   - Thu thập thông tin người dùng
   - Tạo tài khoản trên Supabase
   - Liên kết ID thiết bị với tài khoản người dùng

5. **Xác Minh Thiết Bị**
   - Gửi mã OTP qua email
   - Xác minh mã OTP nhập vào
   - Kích hoạt thiết bị sau khi xác minh thành công

## Các Cải Tiến Bảo Mật

1. **Xử Lý ID Thiết Bị**
   - Chuyển đổi từ mã hóa MD5 sang SHA-256 mạnh hơn
   - Đảm bảo ID thiết bị luôn ở định dạng chuỗi nhất quán
   - Loại bỏ khoảng trắng trước khi lưu trữ

2. **Kiểm Tra Thiết Bị Đăng Nhập**
   - Đếm số lần không khớp thiết bị liên tiếp trước khi đăng xuất
   - Giảm tần suất kiểm tra từ 10 giây xuống 30 giây
   - Cải thiện hệ thống ghi log để theo dõi quá trình kiểm tra

3. **Lưu Trữ Thông Tin Nhạy Cảm**
   - Sử dụng biến môi trường thay vì mã hóa cứng các khóa API
   - Mã hóa file lưu trữ token
   - Nâng cấp hàm băm mật khẩu lên bcrypt

4. **Xử Lý Dữ Liệu Người Dùng**
   - Xác thực và làm sạch dữ liệu đầu vào
   - Ngăn chặn tấn công SQL Injection và XSS
   - Cập nhật schema cơ sở dữ liệu để theo dõi số lần thử OTP 