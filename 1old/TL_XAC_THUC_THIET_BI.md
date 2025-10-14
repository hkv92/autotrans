# Quy Trình Xác Thực Thiết Bị Mới

## Tổng Quan
Quy trình xác thực thiết bị là một cơ chế bảo mật quan trọng nhằm đảm bảo rằng người dùng chỉ có thể đăng nhập từ các thiết bị được ủy quyền. Quy trình này sử dụng mã OTP (One-Time Password) được gửi qua email để xác minh danh tính của người dùng khi họ đăng nhập từ một thiết bị mới.

## Kiến Trúc Hệ Thống

### Các Thành Phần Chính
1. **Lớp OtpService (`supabase_otp.py`)**: Quản lý việc tạo, gửi và xác thực mã OTP
2. **Lớp DeviceService (`supabase_device.py`)**: Quản lý thông tin về thiết bị và trạng thái kích hoạt
3. **Giao diện xác thực (`form_verify.py`)**: Giao diện người dùng để nhập mã OTP
4. **Dịch vụ Email**: Gửi mã xác thực đến email của người dùng

## Quy Trình Chi Tiết

### 1. Phát Hiện Thiết Bị Mới
Khi người dùng đăng nhập, hệ thống sẽ kiểm tra xem thiết bị hiện tại có phải là thiết bị đã được đăng ký và xác thực trước đó không:

```python
# supabase_auth.py - login()
def login(self, email, password, device_info, remember_me=False):
    # Xác thực thông tin đăng nhập
    user_id = self._authenticate_user(email, password)
    
    # Lấy thông tin thiết bị hiện tại
    device_id = device_info.get("device_id")
    
    # Kiểm tra xem thiết bị đã được đăng ký chưa
    device = self.supabase.device._get_active_device(user_id, device_id)
    
    if not device:
        # Nếu thiết bị chưa được đăng ký, gửi mã OTP
        otp_result = self.supabase.otp.send_verification_code(email)
        
        # Trả về thông tin để chuyển hướng đến màn hình xác thực
        return {
            "status": "verification_required",
            "user_id": user_id,
            "email": email,
            "device_info": device_info,
            "otp": otp_result.get("otp")
        }
    
    # Nếu thiết bị đã được đăng ký, tiếp tục quy trình đăng nhập bình thường
    # ...
```

### 2. Tạo và Gửi Mã OTP

Khi phát hiện thiết bị mới, hệ thống sẽ tạo mã OTP và gửi đến email của người dùng:

```python
# supabase_otp.py - send_verification_code()
def send_verification_code(self, email):
    try:
        # Tạo mã OTP ngẫu nhiên (4 chữ số)
        otp = ''.join(random.choices('0123456789', k=4))
        
        # Lưu mã OTP vào cơ sở dữ liệu (có thời hạn 10 phút)
        expiry_time = datetime.now() + timedelta(minutes=10)
        otp_data = {
            "email": email,
            "otp": otp,
            "created_at": datetime.now().isoformat(),
            "expires_at": expiry_time.isoformat(),
            "verified": False
        }
        
        # Lưu vào bảng otp_verification
        self.supabase.table("otp_verification").insert(otp_data).execute()
        
        # Gửi email chứa mã OTP
        self._send_otp_email(email, otp)
        
        return {"status": "success", "otp": otp}
    except Exception as e:
        logging.error(f"Error sending verification code: {str(e)}")
        raise SupabaseException(f"Không thể gửi mã xác thực: {str(e)}")
```

Phương thức gửi email:

```python
# supabase_otp.py - _send_otp_email()
def _send_otp_email(self, email, otp):
    try:
        subject = "Mã xác thực đăng nhập từ thiết bị mới"
        body = f"""
        <html>
        <body>
            <h2>Xác thực thiết bị mới</h2>
            <p>Chúng tôi phát hiện bạn đang đăng nhập từ một thiết bị mới.</p>
            <p>Mã xác thực của bạn là: <strong>{otp}</strong></p>
            <p>Mã này có hiệu lực trong vòng 10 phút.</p>
            <p>Nếu bạn không thực hiện hành động này, vui lòng bỏ qua email này và đổi mật khẩu ngay lập tức.</p>
        </body>
        </html>
        """
        
        # Gửi email
        send_email(email, subject, body)
        
        logging.info(f"Verification code sent to {email}")
    except Exception as e:
        logging.error(f"Error sending OTP email: {str(e)}")
        raise SupabaseException(f"Không thể gửi email: {str(e)}")
```

### 3. Hiển Thị Giao Diện Nhập Mã Xác Thực

Sau khi gửi mã OTP, người dùng sẽ được chuyển hướng đến màn hình nhập mã:

```python
# form_verify.py - setup_ui()
def setup_ui(self):
    # Thiết lập giao diện nhập mã OTP
    self.otp_layout = QHBoxLayout()
    self.otp_edits = []
    
    # Tạo 4 ô nhập cho 4 chữ số của mã OTP
    for i in range(4):
        edit = QLineEdit()
        edit.setMaxLength(1)
        edit.setFixedWidth(50)
        edit.setAlignment(Qt.AlignCenter)
        edit.setStyleSheet("font-size: 24px;")
        
        # Thiết lập xử lý sự kiện focus và nhập liệu
        edit.textChanged.connect(lambda text, idx=i: self.handle_text_changed(text, idx))
        self.otp_edits.append(edit)
        self.otp_layout.addWidget(edit)
    
    # Thêm nút "Xác thực"
    self.verify_button = QPushButton("Xác thực")
    self.verify_button.clicked.connect(self.verify_device)
    
    # Thêm nút "Gửi lại mã"
    self.resend_button = QPushButton("Gửi lại mã")
    self.resend_button.clicked.connect(self.resend_otp)
    
    # Bố trí các thành phần giao diện
    # ...
```

### 4. Xác Thực Mã OTP

Khi người dùng nhập mã OTP và nhấn nút "Xác thực":

```python
# form_verify.py - verify_device()
def verify_device(self):
    try:
        # Lấy mã OTP từ 4 ô nhập
        otp = "".join([self.otp_edits[i].text() for i in range(4)])
        
        # Kiểm tra định dạng OTP
        if len(otp) != 4 or not otp.isdigit():
            self.show_error("Mã xác thực không hợp lệ")
            return
        
        # Lấy thông tin người dùng đã lưu
        user_data = self.user_data
        stored_otp = user_data.get("otp")
        
        # So sánh mã OTP nhập vào với mã được lưu
        if otp == stored_otp:
            # Gọi API để xác thực thiết bị
            result = supabase.otp.verify_device(
                user_data.get("id"),
                user_data.get("email"),
                self.device_info
            )
            
            if result:
                # Cập nhật giao diện và phát tín hiệu xác thực thành công
                self.show_message("Thiết bị đã được xác thực thành công")
                self.verification_successful.emit(user_data)
        else:
            # Hiển thị thông báo lỗi nếu mã OTP không khớp
            self.show_error("Mã xác thực không chính xác")
    except Exception as e:
        logging.error(f"Error verifying device: {str(e)}")
        self.show_error(f"Lỗi xác thực thiết bị: {str(e)}")
```

### 5. Đăng Ký Thiết Bị Mới

Khi mã OTP được xác thực thành công, hệ thống sẽ đăng ký thiết bị mới cho người dùng:

```python
# supabase_otp.py - verify_device()
def verify_device(self, user_id, email, device_info):
    try:
        # Lấy thông tin OTP đã lưu
        otp_data = self.supabase.table("otp_verification")
            .select("*")
            .eq("email", email)
            .eq("verified", False)
            .order("created_at", desc=True)
            .limit(1)
            .execute()
        
        if not otp_data.data:
            raise SupabaseException("Không tìm thấy mã xác thực")
        
        # Kiểm tra thời hạn của mã OTP
        expiry_time = datetime.fromisoformat(otp_data.data[0]["expires_at"])
        if datetime.now() > expiry_time:
            raise SupabaseException("Mã xác thực đã hết hạn")
        
        # Cập nhật trạng thái đã xác thực
        self.supabase.table("otp_verification")
            .update({"verified": True})
            .eq("id", otp_data.data[0]["id"])
            .execute()
        
        # Đăng ký thiết bị mới
        device_id = device_info.get("device_id")
        device_name = device_info.get("device_name", "Thiết bị không xác định")
        
        # Gọi phương thức đăng ký thiết bị từ DeviceService
        result = self.supabase.device.register_device(
            user_id, 
            device_id, 
            device_name,
            is_verified=True
        )
        
        logging.info(f"Device {device_id} verified for user {user_id}")
        return result
    except Exception as e:
        logging.error(f"Error verifying device: {str(e)}")
        raise SupabaseException(f"Lỗi xác thực thiết bị: {str(e)}")
```

### 6. Đăng Ký Thiết Bị trong DeviceService

```python
# supabase_device.py - register_device()
def register_device(self, user_id, device_id, device_name, is_verified=False):
    try:
        # Kiểm tra kết nối internet
        if not check_internet_connection():
            raise SupabaseException("Không có kết nối internet")
        
        # Kiểm tra thiết bị đã tồn tại chưa
        existing_device = self._get_device_by_id(device_id)
        
        if existing_device:
            # Nếu thiết bị đã tồn tại, cập nhật thông tin
            device_data = {
                "last_used_at": datetime.now().isoformat(),
                "is_verified": is_verified
            }
            
            result = self.supabase.table("devices")
                .update(device_data)
                .eq("id", existing_device["id"])
                .execute()
            
            # Kích hoạt thiết bị nếu đã xác thực
            if is_verified:
                self._activate_device(user_id, device_id)
            
            return result.data[0] if result.data else None
        else:
            # Nếu thiết bị chưa tồn tại, tạo mới
            device_data = {
                "user_id": user_id,
                "device_id": str(device_id).strip(),
                "device_name": device_name,
                "created_at": datetime.now().isoformat(),
                "last_used_at": datetime.now().isoformat(),
                "is_verified": is_verified,
                "is_active": is_verified
            }
            
            result = self.supabase.table("devices").insert(device_data).execute()
            logging.info(f"New device registered: {device_id} for user {user_id}")
            
            return result.data[0] if result.data else None
    except Exception as e:
        logging.error(f"Error registering device: {str(e)}")
        raise SupabaseException(f"Không thể đăng ký thiết bị: {str(e)}")
```

### 7. Kích Hoạt Thiết Bị

```python
# supabase_device.py - _activate_device()
def _activate_device(self, user_id, device_id):
    try:
        # Chuẩn hóa ID thiết bị
        device_id_str = str(device_id).strip()
        
        # Cập nhật ID thiết bị hoạt động trong bảng users
        update_data = {
            "active_device_id": device_id_str,
            "last_device_update": datetime.now().isoformat()
        }
        
        result = self.supabase.table("users")
            .update(update_data)
            .eq("id", user_id)
            .execute()
        
        logging.info(f"Activated device {device_id_str} for user {user_id}")
        return result.data[0] if result.data else None
    except Exception as e:
        logging.error(f"Error activating device: {str(e)}")
        raise SupabaseException(f"Không thể kích hoạt thiết bị: {str(e)}")
```

## Gửi Lại Mã OTP

Nếu người dùng không nhận được mã OTP, họ có thể yêu cầu gửi lại:

```python
# form_verify.py - resend_otp()
def resend_otp(self):
    try:
        # Lấy thông tin người dùng
        email = self.user_data.get("email")
        
        # Kiểm tra giới hạn gửi lại
        result = supabase.table("otp_verification")
            .select("created_at")
            .eq("email", email)
            .order("created_at", desc=True)
            .limit(3)
            .execute()
        
        if result.data and len(result.data) >= 3:
            latest_time = datetime.fromisoformat(result.data[0]["created_at"])
            earliest_time = datetime.fromisoformat(result.data[2]["created_at"])
            
            # Kiểm tra nếu đã gửi 3 mã trong vòng 10 phút
            if (latest_time - earliest_time).total_seconds() < 600:
                self.show_error("Bạn đã gửi quá nhiều yêu cầu. Vui lòng thử lại sau.")
                return
        
        # Gửi mã OTP mới
        otp_result = supabase.otp.send_verification_code(email)
        
        if otp_result.get("status") == "success":
            # Cập nhật mã OTP mới
            self.user_data["otp"] = otp_result.get("otp")
            self.show_message("Mã xác thực mới đã được gửi đến email của bạn")
        else:
            self.show_error("Không thể gửi lại mã xác thực")
    except Exception as e:
        logging.error(f"Error resending OTP: {str(e)}")
        self.show_error(f"Lỗi khi gửi lại mã: {str(e)}")
```

## Lưu Ý Bảo Mật

1. **Giới Hạn Thời Gian**: Mã OTP chỉ có hiệu lực trong 10 phút
2. **Giới Hạn Số Lần Gửi**: Tối đa 3 mã OTP có thể được gửi trong vòng 10 phút
3. **Mã Hóa Thông Tin**: Thông tin thiết bị được mã hóa khi lưu trữ
4. **Ghi Log**: Mọi hoạt động xác thực đều được ghi log để theo dõi

## Cải Tiến Trong Tương Lai

1. **Xác Thực Hai Yếu Tố (2FA)**: Bổ sung xác thực hai yếu tố sử dụng ứng dụng như Google Authenticator
2. **Xác Thực Sinh Trắc Học**: Tích hợp xác thực bằng vân tay hoặc khuôn mặt trên các thiết bị hỗ trợ
3. **Thông Báo Đẩy**: Sử dụng thông báo đẩy thay vì email để gửi mã xác thực
4. **Phân Tích Rủi Ro**: Phát hiện đăng nhập bất thường dựa trên vị trí địa lý, thời gian, và thói quen người dùng 