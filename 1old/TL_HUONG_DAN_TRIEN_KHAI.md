# Hướng dẫn triển khai hệ thống quản lý đăng nhập và đăng xuất thiết bị

Tài liệu này cung cấp hướng dẫn chi tiết để triển khai hệ thống quản lý đăng nhập và đăng xuất thiết bị trong ứng dụng Python sử dụng PyQt5 và Supabase.

## Chuẩn bị database Supabase

### 1. Cấu trúc bảng Users

Cập nhật bảng `users` với các trường cần thiết:

```sql
CREATE TABLE users (
  id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
  email VARCHAR NOT NULL UNIQUE,
  password VARCHAR NOT NULL,
  full_name VARCHAR,
  phone VARCHAR,
  status VARCHAR DEFAULT 'pending', -- 'pending', 'trial', 'premium', 'expired'
  subscription_type VARCHAR DEFAULT 'trial',
  created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
  updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
  subscription_start_date TIMESTAMP WITH TIME ZONE,
  subscription_end_date TIMESTAMP WITH TIME ZONE,
  activation_token VARCHAR,
  verified_at TIMESTAMP WITH TIME ZONE,
  otp_code VARCHAR, -- Mã OTP 4 chữ số
  otp_expiry TIMESTAMP WITH TIME ZONE, -- Thời gian hết hạn OTP
  otp_resend_count INTEGER DEFAULT 0, -- Số lần gửi lại OTP
  active_device_id VARCHAR -- ID thiết bị đang hoạt động
);
```

### 2. Cấu trúc bảng Devices

```sql
CREATE TABLE devices (
  id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
  user_id UUID REFERENCES users(id),
  device_id VARCHAR NOT NULL,
  device_name VARCHAR,
  os_info VARCHAR,
  ip_address VARCHAR,
  is_active BOOLEAN DEFAULT TRUE,
  is_verified BOOLEAN DEFAULT FALSE,
  last_active_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
  created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
  updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
  trial_start_date TIMESTAMP WITH TIME ZONE,
  trial_end_date TIMESTAMP WITH TIME ZONE
);
```

### 3. Cấu trúc bảng Config

```sql
CREATE TABLE configs (
  id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
  key VARCHAR NOT NULL UNIQUE,
  value VARCHAR NOT NULL,
  description VARCHAR,
  created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
  updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- Thêm cấu hình mặc định
INSERT INTO configs (key, value, description) VALUES
('trial_days', '3', 'Số ngày dùng thử mặc định'),
('autovideo_max_devices', '1', 'Số thiết bị tối đa được đăng nhập cùng lúc'),
('otp_expiry_minutes', '10', 'Thời gian hết hạn của mã OTP (phút)');
```

## Cài đặt cần thiết

Đảm bảo cài đặt các thư viện Python sau:
- PyQt5
- requests
- python-dotenv
- (Optional) supabase-py

## Triển khai các lớp chính

### 1. Lớp SupabaseClient

Lớp này làm nhiệm vụ quản lý kết nối và tương tác với Supabase API.

Các chức năng chính:
- Khởi tạo kết nối Supabase
- Thiết lập và quản lý theo dõi Realtime
- Thiết lập và quản lý theo dõi Polling
- Quản lý tính năng đăng nhập/đăng xuất
- Quản lý cấu hình hệ thống

### 2. Lớp SupabaseDevice

Lớp này quản lý các tác vụ liên quan đến thiết bị:
- Lấy thông tin thiết bị hiện tại
- Đăng ký thiết bị mới
- Cập nhật trạng thái hoạt động của thiết bị
- Tính toán thời gian dùng thử còn lại

### 3. Lớp SupabaseOTP

Lớp này quản lý việc tạo và xác thực mã OTP:
- Tạo mã OTP ngẫu nhiên
- Lưu mã OTP vào cơ sở dữ liệu
- Gửi mã OTP qua email
- Xác thực mã OTP nhập vào

### 4. Lớp ActivateTab

Lớp giao diện quản lý tương tác người dùng:
- Hiển thị form đăng nhập/đăng ký
- Xử lý tác vụ đăng nhập/đăng xuất
- Hiển thị thông báo đăng xuất tự động
- Kiểm tra trạng thái thiết bị đăng nhập

## Các cài đặt quan trọng

### 1. Thiết lập theo dõi Realtime

```python
def setup_realtime_monitoring(self, user_id, current_device_id):
    # Dừng subscription hiện tại nếu có
    self.teardown_realtime_monitoring()
    
    # Lưu thông tin theo dõi
    self.monitoring_user_id = user_id
    self.monitoring_device_id = str(current_device_id).strip()
    
    # Tạo channel để theo dõi bảng users với filter theo user_id
    channel = self.supabase.channel('schema-db-changes')
    
    # Thiết lập subscription với filter theo user_id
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
    
    # Lưu subscription để có thể hủy sau này
    self.realtime_subscription = channel
    self.is_realtime_active = True
    
    # Thiết lập polling backup với thời gian kiểm tra
    self.setup_device_monitoring(user_id, current_device_id)
    
    return True
```

### 2. Xử lý trạng thái thiết bị

```python
def _check_device_status(self):
    # Kiểm tra xem có đủ thông tin cần thiết không
    if not self.monitoring_user_id or not self.monitoring_device_id:
        return
        
    # Gọi API lấy thông tin người dùng hiện tại
    url = f"{self.supabase_url}/rest/v1/users?id=eq.{self.monitoring_user_id}&select=active_device_id"
    response = requests.get(url, headers=self.headers)
    
    if response.status_code != 200 or not response.json():
        return
        
    # Lấy active_device_id hiện tại
    user_data = response.json()[0]
    active_device_id = user_data.get('active_device_id')
    
    # Đảm bảo active_device_id từ response là chuỗi để so sánh
    current_device_id = str(self.monitoring_device_id).strip()
    
    # Reset biến đếm nếu active_device_id là None/null
    if not active_device_id:
        self.mismatch_count = 0
        return
        
    # Chuyển active_device_id về chuỗi để so sánh chuẩn xác
    active_device_id = str(active_device_id).strip()
    
    # Kiểm tra nếu active_device_id khớp với thiết bị hiện tại
    if active_device_id == current_device_id:
        # Reset biến đếm nếu tìm thấy khớp
        self.mismatch_count = 0
        return
    
    # Nếu không khớp, tăng biến đếm
    self.mismatch_count += 1
    
    # Chỉ đăng xuất sau khi phát hiện không khớp 3 lần liên tiếp
    if self.mismatch_count >= 3:
        # Dừng timer kiểm tra
        self.monitor_timer.stop()
        
        # Phát signal thông báo đăng xuất
        self.device_logged_out.emit()
```

### 3. Quản lý thiết bị đăng nhập

```python
def register_device(self, user_id, device_info):
    # Kiểm tra thiết bị đã tồn tại chưa
    existing_device = self._get_device_by_id(device_info['device_id'])
    
    # Lấy cấu hình số ngày dùng thử
    trial_days = int(self.client.get_config("trial_days", "3"))
            
    if existing_device:
        # Kiểm tra xem có thuộc về user hiện tại không
        if str(existing_device['user_id']) == str(user_id):
            # Thiết bị thuộc về user hiện tại, chỉ cập nhật thời gian hoạt động
            self.update_device_activity(existing_device['id'])
            return True
        else:
            # Thiết bị thuộc về user khác, chuyển sang user hiện tại
            # Giữ nguyên thời gian dùng thử nếu có, hoặc tạo mới
            if existing_device.get('trial_start_date') and existing_device.get('trial_end_date'):
                trial_start_date = existing_device['trial_start_date']
                trial_end_date = existing_device['trial_end_date']
            else:
                trial_start_date = datetime.datetime.now().isoformat()
                trial_end_date = (datetime.datetime.now() + datetime.timedelta(days=trial_days)).isoformat()
            
            # Cập nhật thiết bị với user mới
            url = f"{self.client.supabase_url}/rest/v1/devices?id=eq.{existing_device['id']}"
            update_data = {
                "user_id": str(user_id),
                "is_active": "true",
                "is_verified": False,  # Yêu cầu xác thực lại
                "last_active_at": datetime.datetime.now().isoformat(),
                "updated_at": datetime.datetime.now().isoformat(),
                "trial_start_date": trial_start_date,
                "trial_end_date": trial_end_date
            }
            response = requests.patch(url, headers=self.client.headers, json=update_data)
            return response.status_code == 204
    
    # Tạo dữ liệu thiết bị mới với thời gian dùng thử
    now = datetime.datetime.now()
    trial_start_date = now.isoformat()
    trial_end_date = (now + datetime.timedelta(days=trial_days)).isoformat()
    
    device_data = {
        "user_id": str(user_id),
        "device_id": device_info['device_id'],
        "device_name": device_info['device_name'],
        "os_info": device_info['os_info'],
        "ip_address": device_info['ip_address'],
        "is_active": "true",
        "is_verified": False,  # Thiết bị mới cần xác thực
        "last_active_at": now.isoformat(),
        "created_at": now.isoformat(),
        "updated_at": now.isoformat(),
        "trial_start_date": trial_start_date,
        "trial_end_date": trial_end_date
    }
    
    # Gọi API đăng ký thiết bị
    url = f"{self.client.supabase_url}/rest/v1/devices"
    response = requests.post(url, headers=self.client.headers, json=device_data)
    
    return response.status_code == 201
```

### 4. Xác thực thiết bị với OTP

```python
def verify_device(self, otp, user_data):
    # Kiểm tra OTP có đúng không
    user_id = user_data['id']
    stored_otp = user_data.get('otp_code')
    
    if stored_otp and stored_otp != otp:
        return False
    
    # Lấy thông tin thiết bị hiện tại
    device_info = self.client.device._get_device_info()
    device = self.client.device._get_active_device(user_id, device_info['device_id'])
    
    if not device:
        return False
    
    # Cập nhật trạng thái xác thực thiết bị
    url = f"{self.client.supabase_url}/rest/v1/devices?id=eq.{device['id']}"
    update_data = {
        "is_verified": True,
        "updated_at": datetime.datetime.now().isoformat()
    }
    
    response = requests.patch(url, headers=self.client.headers, json=update_data)
    
    return response.status_code == 204
```

## Các lưu ý quan trọng

1. **Đảm bảo nhất quán trong xử lý device_id**:
   - Luôn chuyển đổi device_id thành chuỗi và loại bỏ khoảng trắng trước khi so sánh
   - Sử dụng `.strip()` để loại bỏ khoảng trắng đầu và cuối

2. **Xử lý Realtime và Polling**:
   - Realtime là phương pháp được ưu tiên cho phản hồi nhanh
   - Polling là biện pháp dự phòng khi Realtime không khả dụng
   - Sử dụng cơ chế đếm sự kiện không khớp liên tiếp để tránh false positive

3. **Bảo mật**:
   - Hạn chế số lượng thiết bị đăng nhập đồng thời
   - Xác thực OTP cho thiết bị mới
   - Giới hạn số lần gửi lại OTP

4. **Quản lý lỗi và logging**:
   - Ghi log đầy đủ cho mọi hoạt động quan trọng
   - Xử lý ngoại lệ cho mọi tương tác với API
   - Cung cấp thông báo lỗi thân thiện với người dùng

## Kết luận

Bằng cách triển khai hệ thống này, ứng dụng của bạn sẽ có khả năng:
- Quản lý đăng nhập trên nhiều thiết bị
- Tự động đăng xuất thiết bị cũ khi đăng nhập trên thiết bị mới
- Theo dõi thời gian dùng thử theo từng thiết bị
- Tăng cường bảo mật với xác thực OTP cho thiết bị mới 