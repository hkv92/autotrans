# Hệ thống quản lý đăng nhập thiết bị và đăng xuất tự động

## Tổng quan
Hệ thống có cơ chế theo dõi thiết bị đăng nhập và tự động đăng xuất khi phát hiện người dùng đăng nhập trên thiết bị khác. Cơ chế này hoạt động thông qua việc lưu trữ và kiểm tra `active_device_id` trong bảng `users` của Supabase.

## Luồng đăng nhập
1. Người dùng nhập email và mật khẩu
2. Hệ thống kiểm tra thông tin đăng nhập
3. Lấy thông tin thiết bị hiện tại (`device_id`)
4. Đăng ký/cập nhật thiết bị trong bảng `devices`
5. Cập nhật `active_device_id` trong bảng `users`
6. Thiết lập theo dõi thay đổi `active_device_id` qua Supabase Realtime

## Cơ chế phát hiện đăng nhập trên thiết bị khác
Hệ thống sử dụng hai phương pháp để phát hiện khi người dùng đăng nhập trên thiết bị khác:

### 1. Supabase Realtime (ưu tiên)
- Theo dõi sự thay đổi trong bảng `users` cho người dùng hiện tại
- Khi `active_device_id` thay đổi, hệ thống phát hiện ngay lập tức
- Phương pháp này cung cấp phản hồi gần như tức thì

### 2. Polling định kỳ (dự phòng)
- Hệ thống kiểm tra `active_device_id` mỗi 5 giây
- Chỉ đăng xuất khi phát hiện không khớp 3 lần liên tiếp để tránh false positive
- Hoạt động như biện pháp dự phòng khi Realtime không khả dụng

## Xử lý đăng xuất tự động
Khi phát hiện `active_device_id` không khớp với thiết bị hiện tại:
1. Dừng tất cả các cơ chế theo dõi
2. Phát signal `device_logged_out`
3. Hiển thị thông báo cho người dùng
4. Xóa thông tin đăng nhập và hiển thị màn hình đăng nhập

## Quản lý thiết bị và xác thực
### Đăng ký thiết bị
- Mỗi thiết bị được xác định bằng `device_id` duy nhất (từ phần cứng máy tính)
- Khi đăng nhập lần đầu trên thiết bị mới, hệ thống đăng ký thiết bị vào bảng `devices`
- Thiết bị ban đầu được đánh dấu là `is_verified = false` và yêu cầu xác thực OTP
- Khi đã xác thực thành công, thiết bị được đánh dấu là `is_verified = true`

### Giới hạn thiết bị đăng nhập
- Hệ thống cho phép một số lượng giới hạn thiết bị đăng nhập cùng lúc (mặc định là 1)
- Khi vượt quá giới hạn, thiết bị cũ sẽ bị hủy kích hoạt (`is_active = false`)
- Số lượng thiết bị tối đa có thể cấu hình thông qua `autovideo_max_devices`

### Xử lý chuyển thiết bị
- Khi phát hiện thiết bị đã tồn tại nhưng thuộc người dùng khác
- Hệ thống sẽ chuyển thiết bị sang người dùng mới và đánh dấu `is_verified = false`
- Thời gian dùng thử được giữ nguyên nếu đã có, hoặc tạo mới nếu chưa có

## Cơ chế xác thực OTP
### Tạo và gửi mã OTP
- Mã OTP là dãy số 4 chữ số ngẫu nhiên
- Khi đăng nhập trên thiết bị mới, hệ thống tự động tạo mã OTP
- Mã OTP được lưu trong bảng `users` cùng với thời gian hết hạn
- Hệ thống gửi mã OTP qua email của người dùng

### Thời hạn của mã OTP
- Mã OTP có thời hạn 10 phút kể từ khi tạo
- Thời hạn được lưu trong trường `otp_expiry` của bảng `users`
- Nếu mã OTP hết hạn, người dùng phải yêu cầu gửi lại mã mới

### Xác thực thiết bị bằng OTP
- Người dùng nhập mã OTP nhận được qua email
- Hệ thống kiểm tra mã OTP có khớp với mã đã lưu không
- Nếu khớp và chưa hết hạn, thiết bị được đánh dấu là đã xác thực
- Điều này được thực hiện bằng cách cập nhật `is_verified = true` trong bảng `devices`

### Gửi lại mã OTP
- Người dùng có thể yêu cầu gửi lại mã OTP nếu cần
- Hệ thống sẽ tạo mã OTP mới, cập nhật thời hạn, và gửi lại qua email
- Có giới hạn số lần gửi lại để tránh lạm dụng

## Quản lý thời gian dùng thử
### Thời gian dùng thử theo thiết bị
- Mỗi thiết bị có thời gian dùng thử riêng, được lưu trong `trial_start_date` và `trial_end_date`
- Thời gian dùng thử được tính từ khi thiết bị được đăng ký lần đầu
- Số ngày dùng thử được lấy từ cấu hình `trial_days` (mặc định là 3 ngày)

### Tính toán ngày dùng thử còn lại
- Hệ thống tính toán số ngày dùng thử còn lại dựa trên `trial_end_date`
- Nếu thời gian dùng thử hết hạn, trả về 0 ngày
- Tính toán thông qua phương thức `get_trial_days_left` trong lớp `SupabaseDevice`

### Cập nhật thời gian dùng thử
- Thời gian dùng thử có thể được cập nhật khi người dùng đăng nhập
- Việc cập nhật được thực hiện trong phương thức `on_login_success` của `ActivateTab`

## Cải tiến so với phiên bản cũ
- Sử dụng Supabase Realtime để phát hiện nhanh chóng thay đổi thiết bị
- Cơ chế phát hiện 3 lần liên tiếp để giảm false positive
- Đảm bảo các giá trị ID thiết bị được xử lý nhất quán (chuyển về string và loại bỏ khoảng trắng)
- Ghi log chi tiết để dễ dàng debug
- Thời gian dùng thử được liên kết với thiết bị thay vì tài khoản người dùng
- Xác thực OTP cho thiết bị mới giúp tăng tính bảo mật

## Quá trình khởi động ứng dụng
Khi ứng dụng khởi động, hệ thống:
1. Khởi tạo `device_id`
2. Kiểm tra token đăng nhập
3. Kiểm tra xem thiết bị hiện tại có bị đăng xuất không (`check_if_logged_out`)
4. Nếu token hợp lệ và thiết bị chưa bị đăng xuất, tiếp tục đăng nhập
5. Nếu không, hiển thị màn hình đăng nhập 