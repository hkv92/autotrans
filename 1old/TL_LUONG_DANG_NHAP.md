# Luồng Đăng Nhập và Quản Lý Phiên Đăng Nhập

## Tổng Quan
Hệ thống đăng nhập được thiết kế để đảm bảo tính bảo mật, theo dõi thiết bị đăng nhập, và quản lý phiên người dùng. Quy trình này bao gồm nhiều bước từ xác thực đến kiểm tra thiết bị và quản lý phiên.

## Các Thành Phần Chính

### 1. Lớp `supabase_auth.py`
Đảm nhiệm việc xác thực người dùng và quản lý thông tin đăng nhập.

### 2. Lớp `supabase_client.py` 
Xử lý kết nối đến Supabase và theo dõi trạng thái thiết bị.

### 3. Lớp `supabase_device.py`
Quản lý thông tin thiết bị, đăng ký và kích hoạt thiết bị.

### 4. Lớp `supabase_otp.py`
Xử lý xác thực OTP (One-Time Password) cho các thiết bị mới.

## Quy Trình Đăng Nhập

### 1. Người Dùng Nhập Thông Tin
```python
# FormLoginWidget.login()
email = self.username_edit.text().strip()
password = self.password_edit.text()
remember_me = self.remember_me_checkbox.isChecked()
```

### 2. Gọi Phương Thức Đăng Nhập
```python
# Gọi phương thức đăng nhập từ đối tượng supabase
result = supabase.auth.login(email, password, device_info, remember_me)
```

### 3. Xác Thực Người Dùng (trong `supabase_auth.py`)
```python
# Xác thực người dùng bằng email và mật khẩu
user_data = self.supabase.table("users").select("*").eq("email", email).execute()
if not user_data.data:
    raise SupabaseException("Người dùng không tồn tại")

# Kiểm tra mật khẩu bằng phương thức verify_password
if not verify_password(password, user_data.data[0]["password_hash"]):
    raise SupabaseException("Mật khẩu không chính xác")
```

### 4. Cập Nhật ID Thiết Bị Hoạt Động
```python
# Chuẩn hóa ID thiết bị
device_id_str = str(device_info['device_id']).strip()

# Cập nhật thông tin người dùng
update_data = {
    "last_sign_in_at": datetime.now().isoformat(),
    "active_device_id": device_id_str
}

# Ghi log thông tin cập nhật
logging.info(f"Updating active_device_id for user {user_id} to {device_id_str}")
```

### 5. Thiết Lập Phiên Đăng Nhập
```python
# Tạo phiên đăng nhập
session = {
    "user_id": user_id,
    "email": email,
    "created_at": datetime.now().isoformat()
}

# Lưu phiên nếu người dùng chọn "Nhớ tài khoản"
if remember_me:
    save_session_to_file(session)
```

## Theo Dõi Thiết Bị (Device Monitoring)

### 1. Thiết Lập Theo Dõi
```python
# supabase_client.py - setup_device_monitoring()
def setup_device_monitoring(self, current_device_id):
    self.monitoring_device_id = str(current_device_id).strip()
    self.mismatch_count = 0
    
    # Thiết lập timer kiểm tra mỗi 30 giây
    self.monitor_timer = QTimer()
    self.monitor_timer.setInterval(30000)
    self.monitor_timer.timeout.connect(lambda: self._check_device_status(current_device_id))
    
    logging.info(f"Setting up device monitoring for user {self.user_id}, device {self.monitoring_device_id}")
    self.monitor_timer.start()
    self.is_monitoring_active = True
```

### 2. Kiểm Tra Trạng Thái Thiết Bị
```python
# supabase_client.py - _check_device_status()
def _check_device_status(self, current_device_id):
    try:
        # Lấy ID thiết bị từ cơ sở dữ liệu
        active_device_id = self._get_active_device_id()
        
        if active_device_id is None or active_device_id == "null":
            self.mismatch_count = 0
            logging.info(f"No active device for user {self.user_id}, skipping check")
            return

        # Chuẩn hóa định dạng ID thiết bị
        active_device_id = str(active_device_id).strip()
        current_device_id = str(current_device_id).strip()

        if active_device_id == current_device_id:
            # Reset đếm khi ID khớp
            self.mismatch_count = 0
            logging.debug(f"Device match for user {self.user_id}: {active_device_id}")
        else:
            # Tăng số đếm khi ID không khớp
            self.mismatch_count += 1
            logging.warning(
                f"Device mismatch for user {self.user_id}: Active={active_device_id}, Current={current_device_id}, "
                f"Mismatch count: {self.mismatch_count}"
            )
            
            # Chỉ đăng xuất sau 3 lần không khớp liên tiếp
            if self.mismatch_count >= 3:
                logging.warning(f"Logging out user {self.user_id} after {self.mismatch_count} consecutive mismatches")
                self.logout_requested.emit()
    except Exception as e:
        logging.error(f"Error checking device status: {str(e)}")
```

## Xác Thực Thiết Bị Mới

### 1. Kiểm Tra Thiết Bị Mới
```python
# Kiểm tra xem thiết bị hiện tại có phải là thiết bị đã đăng ký không
device = supabase.device._get_active_device(user_id, device_id)
if not device:
    # Gửi OTP nếu là thiết bị mới
    otp_result = supabase.otp.send_verification_code(email)
    # Chuyển hướng đến màn hình xác thực OTP
```

### 2. Xác Thực OTP
```python
# form_verify.py - verify_device()
def verify_device(self):
    try:
        # Lấy OTP từ người dùng
        otp = "".join([self.otp_edits[i].text() for i in range(4)])
        
        # Kiểm tra định dạng OTP
        if len(otp) != 4 or not otp.isdigit():
            self.show_error("Mã xác thực không hợp lệ")
            return
            
        # Xác thực OTP
        user_data = self.user_data
        stored_otp = user_data.get("otp")
        
        if otp == stored_otp:
            # Gọi API để xác thực thiết bị
            result = supabase.otp.verify_device(
                user_data.get("id"), 
                user_data.get("email"),
                self.device_info
            )
            
            if result:
                # Cập nhật thông tin người dùng và phát tín hiệu đăng nhập thành công
                self.verification_successful.emit(user_data)
        else:
            self.show_error("Mã xác thực không chính xác")
    except Exception as e:
        logging.error(f"Error verifying device: {str(e)}")
        self.show_error(f"Lỗi xác thực thiết bị: {str(e)}")
```

## Đăng Xuất

### 1. Đăng Xuất Thủ Công
```python
# Được gọi khi người dùng nhấn nút đăng xuất
def logout(self):
    try:
        # Xóa phiên đăng nhập
        delete_session_file()
        
        # Dừng theo dõi thiết bị
        if self.supabase.is_monitoring_active:
            self.supabase.stop_device_monitoring()
            
        # Phát tín hiệu đăng xuất
        self.logout_successful.emit()
    except Exception as e:
        logging.error(f"Error during logout: {str(e)}")
```

### 2. Đăng Xuất Tự Động
Được kích hoạt khi hệ thống phát hiện thiết bị hiện tại không khớp với thiết bị được lưu trong cơ sở dữ liệu sau 3 lần kiểm tra liên tiếp.

## Biện Pháp Bảo Mật Bổ Sung

1. **Mã Hóa Mật Khẩu**: Sử dụng bcrypt để mã hóa và kiểm tra mật khẩu
2. **Sanitization Đầu Vào**: Làm sạch dữ liệu đầu vào để ngăn chặn tấn công XSS và SQL Injection
3. **Giới Hạn Số Lần Đăng Nhập Sai**: Theo dõi và giới hạn số lần đăng nhập sai
4. **Chuẩn Hóa Dữ Liệu**: Đảm bảo dữ liệu (như ID thiết bị) được chuẩn hóa trước khi lưu trữ và so sánh

## Kết Luận
Luồng đăng nhập được thiết kế với sự tập trung vào bảo mật, khả năng theo dõi thiết bị và trải nghiệm người dùng. Các cải tiến như cơ chế đếm số lần không khớp thiết bị và chuẩn hóa dữ liệu giúp giảm thiểu các vấn đề đăng xuất sai và nâng cao độ tin cậy của hệ thống. 