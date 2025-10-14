# Hệ Thống Xác Thực Thiết Bị

## Tổng quan

Hệ thống xác thực thiết bị đảm bảo rằng người dùng chỉ có thể đăng nhập vào tài khoản của họ từ các thiết bị đã được xác thực trước đó. Điều này giúp tăng cường bảo mật và ngăn chặn truy cập trái phép vào tài khoản.

## Tạo ID Thiết Bị

ID thiết bị là một định danh duy nhất cho mỗi máy tính. Quy trình tạo ID thiết bị như sau:

1. Thu thập thông tin phần cứng của thiết bị:
   - Tên máy tính (hostname)
   - Địa chỉ MAC
   
2. Tạo một chuỗi duy nhất từ các thông tin thu thập được:
   ```python
   unique_string = f"{hostname}:{mac_address}"
   ```
   
3. Tạo hash SHA-256 từ chuỗi duy nhất:
   ```python
   device_id = hashlib.sha256(unique_string.encode()).hexdigest()
   ```

4. Nếu không thể lấy thông tin phần cứng, sử dụng UUID ngẫu nhiên thay thế:
   ```python
   device_id = str(uuid.uuid4())
   ```

## Lưu Trữ và Truy Xuất ID Thiết Bị

ID thiết bị được lưu trữ:
- Cục bộ: trong file cấu hình `.autovideo_config.json`
- Máy chủ: trong bảng `devices` của Supabase

Quy trình xác thực thiết bị:
1. Khi người dùng đăng nhập, hệ thống kiểm tra xem ID thiết bị hiện tại có trong danh sách thiết bị đã xác thực của người dùng không
2. Nếu thiết bị đã được xác thực, người dùng có thể đăng nhập ngay
3. Nếu thiết bị chưa được xác thực, hệ thống yêu cầu xác thực bằng mã OTP gửi qua email

## Kiểm Tra Trạng Thái Kích Hoạt

Hệ thống thường xuyên kiểm tra trạng thái kích hoạt của thiết bị:

1. Kiểm tra cục bộ: đọc file `activation.json`
   ```python
   # Kiểm tra xem thiết bị đã được kích hoạt chưa
   activation_file = os.path.join(PROJECT_ROOT, 'data', 'activation.json')
   if os.path.exists(activation_file):
       with open(activation_file, 'r') as f:
           activation_data = json.load(f)
   ```

2. Xác thực với máy chủ: kiểm tra thông tin kích hoạt trong bảng `devices`
   ```python
   # Kiểm tra trạng thái thiết bị trên máy chủ
   device = supabase.device._get_active_device(user_id, device_id)
   ```

## Biện Pháp Bảo Mật

1. **Hash Mã Hóa**: Sử dụng SHA-256 thay vì MD5 để tạo ID thiết bị
2. **Kiểm Tra Kép**: Kiểm tra ID thiết bị cả ở phía máy khách và máy chủ
3. **Xác Thực Đa Yếu Tố**: Yêu cầu mã OTP khi đăng nhập từ thiết bị mới
4. **Chuẩn Hóa Dữ Liệu**: Chuẩn hóa ID thiết bị để tránh sai lệch giữa các định dạng
   ```python
   device_id_str = str(device_id).strip()
   ```

## Theo Dõi Thiết Bị Hoạt Động

Hệ thống cung cấp hai cơ chế để theo dõi thay đổi thiết bị hoạt động:

1. **Theo dõi realtime**: Sử dụng kênh realtime của Supabase để nhận thông báo ngay lập tức khi có thay đổi
   ```python
   channel.on(
       'postgres_changes',
       {
           'event': 'UPDATE',
           'schema': 'public',
           'table': 'users',
           'filter': f"id=eq.{user_id}"
       },
       lambda payload: self._handle_user_update(payload)
   ).subscribe()
   ```

2. **Kiểm tra định kỳ**: Sử dụng timer để kiểm tra trạng thái thiết bị hoạt động mỗi 30 giây (dự phòng)
   ```python
   self.monitor_timer.setInterval(30000)  # 30 giây
   self.monitor_timer.start()
   ```

## Ghi Log và Xử Lý Lỗi

Hệ thống ghi lại các hoạt động chính và lỗi liên quan đến thiết bị:

1. **Ghi log hoạt động**: Các hoạt động như tạo ID thiết bị, kích hoạt, xác thực
2. **Xử lý lỗi**: Phát hiện và xử lý các lỗi như không thể lấy thông tin phần cứng, không kết nối được với máy chủ
3. **Thông báo người dùng**: Thông báo cho người dùng khi phát hiện đăng nhập từ thiết bị khác 