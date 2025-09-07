# 🗺️ Bản đồ hoạt động ứng dụng autoTrans

📱 Ứng dụng autoTrans - Cách thức hoạt động
├── 🗄️ Cơ sở dữ liệu chính (trên mạng)
│   ├── Bảng **autotrans_users**: Thông tin tài khoản, trạng thái dùng thử/trả phí
│   ├── Bảng **autotrans_devices**: Dấu vân tay máy tính, người dùng đang hoạt động
│   └── Bảng **app_config**: Phiên bản mới nhất, cài đặt bảo mật
├── 💾 Lưu trữ cục bộ (**Windows Registry**)
│   ├── **auth_token**: Để tự động đăng nhập lần sau
│   ├── **device_session**: Dấu vân tay máy + địa chỉ IP + ID người dùng
│   └── **user_cache**: Thông tin cơ bản của người dùng
└── ⏰ Giám sát liên tục
    ├── **Unified Timer**: Kiểm tra mỗi 10 giây
    ├── **Version check**: Có cần cập nhật không?
    ├── **Device session**: Còn hợp lệ không?
    └── **Trial status**: Đã hết hạn chưa?

---

## 🚀 Khi khởi động ứng dụng

📱 Ứng dụng bắt đầu chạy
├── 🔍 Bước 1: Kiểm tra xem người dùng đã đăng nhập chưa
│   ├── 💾 Đọc thông tin lưu trong máy (**Windows Registry**)
│   │   ├── Có mã đăng nhập được lưu không?
│   │   │   ├── Đọc field: **auth_token** từ **Registry**
│   │   │   ├── Đọc field: **token_expiry** từ **Registry**
│   │   │   └── Kiểm tra: **token_expiry** > **thời gian hiện tại**?
│   │   ├── Dấu vân tay máy tính có đúng không?
│   │   │   ├── Đọc field: **device_fingerprint** từ **Registry**
│   │   │   ├── Tạo: **hardware_fingerprint** hiện tại từ **CPU+RAM+Disk**
│   │   │   └── So sánh: **device_fingerprint** == **hardware_fingerprint**?
│   │   ├── Địa chỉ IP có giống với lần trước không?
│   │   │   ├── Đọc field: **last_ip** từ **Registry**
│   │   │   ├── Lấy: **current_ip** từ **network adapter**
│   │   │   └── So sánh: **last_ip** == **current_ip**?
│   │   └── ID người dùng có được ghi nhớ không?
│   │       ├── Đọc field: **user_id** từ **Registry**
│   │       └── Kiểm tra: **user_id** > 0?
│   ├── 🗄️ Kiểm tra với cơ sở dữ liệu (nếu có **auth_token**)
│   │   ├── Thông tin người dùng có tồn tại không?
│   │   │   ├── Query: **SELECT * FROM autotrans_users WHERE id = user_id**
│   │   │   ├── Kiểm tra field: **email** có null không?
│   │   │   ├── Kiểm tra field: **status** có = **active** không?
│   │   │   └── Kiểm tra field: **account_type** có = **trial** hoặc **pro** không?
│   │   ├── Thông tin thiết bị có khớp không?
│   │   │   ├── Query: **SELECT * FROM autotrans_devices WHERE hardware_fingerprint = device_fingerprint**
│   │   │   ├── So sánh field: **active_user_id** == **user_id**?
│   │   │   ├── So sánh field: **last_login_ip** == **current_ip**?
│   │   │   └── Kiểm tra field: **is_active** == **true**?
│   │   └── Trạng thái tài khoản như thế nào?
│   │       ├── Đọc field: **account_type** từ **autotrans_users**
│   │       ├── Nếu **trial**: Đọc field **trial_end_time**, so sánh với **thời gian hiện tại**
│   │       ├── Nếu **pro**: Đọc field **pro_end_time**, so sánh với **thời gian hiện tại**
│   │       └── Kiểm tra field: **last_login_time** có quá **auto_logout_days** không?
│   └── 🖥️ Lấy thông tin hiện tại của máy
│       ├── Dấu vân tay phần cứng bây giờ
│       │   ├── **CPU ID** từ **system registry**
│       │   ├── **RAM serial** từ **WMI**
│       │   ├── **Disk serial** từ **WMI**
│       │   └── Tạo **SHA256 hash** từ **CPU+RAM+Disk**
│       ├── Địa chỉ IP hiện tại
│       │   ├── Lấy từ **active network adapter**
│       │   ├── Ưu tiên **Ethernet** trước **WiFi**
│       │   └── Loại bỏ **loopback** và **virtual adapters**
│       └── Thời gian hiện tại
│           ├── **System timestamp (UTC)**
│           └── **Timezone offset**
└── 🎯 Bước 2: Quyết định làm gì tiếp theo

    ├── ✅ Trường hợp 1: Đã có thông tin đăng nhập hợp lệ
    │   ├── 🔄 Ứng dụng so sánh thông tin chi tiết
    │   │   ├── Dấu vân tay máy: So sánh 3 giá trị
    │   │   │   ├── **Registry.device_fingerprint** (đã lưu)
    │   │   │   ├── **Database.autotrans_devices.hardware_fingerprint** (trên server)
    │   │   │   └── **Current hardware_fingerprint** (tạo mới từ **CPU+RAM+Disk**)
    │   │   ├── Địa chỉ IP: So sánh 3 giá trị
    │   │   │   ├── **Registry.last_ip** (IP lần trước)
    │   │   │   ├── **Database.autotrans_users.last_login_ip** (IP trong DB)
    │   │   │   └── **Current IP** (từ **network adapter** hiện tại)
    │   │   ├── Trạng thái tài khoản: Kiểm tra các field
    │   │   │   ├── **Database.autotrans_users.account_type** == **trial** hoặc **pro**?
    │   │   │   ├── **Database.autotrans_users.status** == **active**?
    │   │   │   ├── Nếu **trial**: **trial_end_time** > **current_time**?
    │   │   │   └── Nếu **pro**: **pro_end_time** > **current_time**?
    │   │   └── Thời gian đăng nhập: Kiểm tra auto-logout
    │   │       ├── **Database.autotrans_users.last_login_time**
    │   │       ├── **Database.app_config.auto_logout_days**
    │   │       └── So sánh: (**current_time** - **last_login_time**) < **auto_logout_days**?
    │   ├── ✅ Kiểm tra thành công (tất cả validation pass)
    │   │   ├── 🗄️ Thao tác cập nhật cơ sở dữ liệu
    │   │   │   ├── **UPDATE autotrans_users SET last_active_time = current_time WHERE id = user_id**
    │   │   │   ├── **UPDATE autotrans_devices SET last_active_time = current_time WHERE hardware_fingerprint = device_fingerprint**
    │   │   │   ├── Nếu IP thay đổi: **UPDATE autotrans_users SET last_login_ip = current_ip WHERE id = user_id**
    │   │   │   └── **UPDATE autotrans_devices SET active_user_id = user_id WHERE hardware_fingerprint = device_fingerprint**
    │   │   ├── 💾 Cập nhật **Registry** local
    │   │   │   ├── **Registry.last_ip** = **current_ip** (nếu thay đổi)
    │   │   │   ├── **Registry.session_timestamp** = **current_time**
    │   │   │   └── **Registry.user_cache** = **basic user info**
    │   │   ├── ⏰ Khởi động bộ đếm giám sát (mỗi 10 giây)
    │   │   │   ├── **Timer check**: app version từ **app_config.latest_version**
    │   │   │   ├── **Timer check**: device session validation
    │   │   │   └── **Timer check**: trial/pro status
    │   │   └── 👤 Người dùng thấy: Vào giao diện chính ngay lập tức
    │   └── ❌ Kiểm tra thất bại (bất kỳ validation nào fail)
    │       ├── 💾 Ứng dụng xóa dữ liệu local
    │       │   ├── **DELETE** **Registry.auth_token**
    │       │   ├── **DELETE** **Registry.device_fingerprint**
    │       │   ├── **DELETE** **Registry.user_id**
    │       │   └── **CLEAR** **Registry.user_cache**
    │       ├── 🔐 Ứng dụng hiển thị: Cửa sổ đăng nhập bắt buộc
    │       │   ├── Set app flag: **mandatory_auth_required** = **true**
    │       │   ├── Show **AuthDialog** với property: **isMandatory** = **true**
    │       │   └── User không thể close dialog (chỉ có thể login hoặc exit)
    │       └── 👤 Người dùng phải: Đăng nhập lại bắt buộc
    ├── ❌ Trường hợp 2: Chưa có thông tin đăng nhập
    │   ├── 🔐 Xác thực bắt buộc
    │   │   ├── 🎯 Ứng dụng hiển thị **Mandatory Auth Dialog**
    │   │   │   ├── Người dùng không thể đóng cửa sổ này
    │   │   │   ├── Người dùng phải đăng nhập hoặc đăng ký
    │   │   │   └── Nếu đóng cửa sổ → **QApplication::quit()**
    │   │   ├── 📝 Người dùng đăng nhập/đăng ký
    │   │   │   ├── 🏗️ **AuthenticationService** xử lý validation
    │   │   │   │   ├── Validate email format và password requirements
    │   │   │   │   ├── Hash password với SHA256
    │   │   │   │   └── Delegate database operations tới **SupabaseClient**
    │   │   │   ├── 🗄️ **SupabaseClient** gửi: **email + password_hash** lên **autotrans_users**
    │   │   │   ├── 🗄️ Cơ sở dữ liệu kiểm tra: **WHERE email = ? AND password_hash = ?**
    │   │   │   ├── 🗄️ Ứng dụng nhận: **id, email, account_type, trial_end_time, status**
    │   │   │   └── 💾 Ứng dụng lưu: **Registry auth_token + device_session**
    │   │   └── ✅ Đăng nhập thành công
    │   │       ├── 🗄️ Thao tác với cơ sở dữ liệu
    │   │       │   ├── Kiểm tra: **SELECT * FROM autotrans_users WHERE email = ? AND password_hash = ?**
    │   │       │   ├── Tạo mới: **INSERT INTO autotrans_devices (hardware_fingerprint, active_user_id)** nếu chưa có
    │   │       │   └── Cập nhật: **UPDATE autotrans_users SET last_login_time, last_login_ip, last_login_device_id**
    │   │       ├── 💾 Lưu trong máy: **Registry auth_token, device_fingerprint, last_ip, user_id**
    │   │       ├── ⏰ Khởi động **Unified Timer**
    │   │       └── 👤 Người dùng thấy: Vào giao diện chính

    └── ⚠️ Trường hợp 3: Phiên đăng nhập đã hết hạn
        ├── 🔄 Quá trình tự động đăng xuất
        │   ├── 💾 Ứng dụng xóa: **Registry auth_token**
        │   ├── 🎯 Ứng dụng đặt: **m_isLoggedIn** = **false**
        │   └── 🔐 Ứng dụng hiển thị: **Mandatory Auth Dialog**
        ├── 🗄️ Dọn dẹp cơ sở dữ liệu
        │   ├── Cập nhật: **UPDATE autotrans_users SET status** nếu cần
        │   └── Ghi log: **INSERT INTO login_logs (event_type = auto_logout)**
        └── 👤 Người dùng thấy: Yêu cầu đăng nhập lại

---

## ⚡ Hoạt động khi đang sử dụng ứng dụng

⏰ **Unified Timer** - Kiểm tra liên tục (mỗi 10 giây)
├── 🔍 Kiểm tra 1: Phiên bản ứng dụng
│   ├── 🗄️ Cơ sở dữ liệu: Lấy **app_config.latest_version**
│   ├── 💾 Trong máy: So sánh với **current_app_version**
│   ├── ✅ Nếu có phiên bản mới (**latest_version > current_version**)
│   │   ├── 🎯 Hiển thị: **Update Dialog** với **force_update** flag
│   │   ├── 👤 Người dùng chọn: **Update now** hoặc **Remind later**
│   │   └── 🔄 Tải về và cài đặt nếu người dùng đồng ý
│   └── ✅ Nếu đã là phiên bản mới nhất → Bỏ qua
├── 🔍 Kiểm tra 2: Phiên đăng nhập của thiết bị
│   ├── 🗄️ Thao tác với cơ sở dữ liệu
│   │   ├── Lấy: **SELECT * FROM autotrans_devices WHERE hardware_fingerprint = ?**
│   │   ├── Lấy: **SELECT * FROM autotrans_users WHERE id = active_user_id**
│   │   └── Lấy: **SELECT auto_logout_days FROM app_config**
│   ├── 🖥️ Thao tác với hệ thống
│   │   ├── Lấy: **current_ip** từ **network adapter**
│   │   ├── Lấy: **current_hardware_fingerprint** từ **CPU+RAM+Disk**
│   │   └── Lấy: **current_timestamp**
│   ├── 🔄 So sánh để kiểm tra
│   │   ├── Dấu vân tay thiết bị: **DB hardware_fingerprint** == **System current_fingerprint**?
│   │   ├── Địa chỉ IP: **DB last_login_ip** == **System current_ip**?
│   │   ├── Trạng thái người dùng: **account_type** = **trial** vs **pro** vs **expired**?
│   │   └── Thời gian đăng nhập: (**current_time** - **last_login_time**) < **auto_logout_days**?
│   ├── ✅ Nếu kiểm tra thành công
│   │   ├── 🗄️ Cập nhật: **UPDATE autotrans_devices SET last_active_time = NOW()**
│   │   └── ⏰ Tiếp tục giám sát
│   └── ❌ Nếu kiểm tra thất bại
│       ├── 🚨 Kích hoạt: **deviceSessionExpired() signal**
│       ├── 🔄 Quá trình tự động đăng xuất
│       └── 🔐 Hiển thị: **Mandatory Auth Dialog**
└── 🔍 Kiểm tra 3: Trạng thái dùng thử/trả phí
    ├── 🗄️ Cơ sở dữ liệu: Lấy **autotrans_users.trial_end_time**
    ├── 🖥️ Hệ thống: Lấy **current_timestamp**
    ├── 🔄 So sánh: **current_time** vs **trial_end_time**
    ├── ✅ Nếu dùng thử còn hạn (**trial_end_time > current_time**)
    │   ├── 🎯 Hiển thị: **Trial time remaining** trong UI
    │   └── ⏰ Tiếp tục giám sát
    ├── ⚠️ Nếu dùng thử hết hạn (**trial_end_time <= current_time**)
    │   ├── 🗄️ Cập nhật: **UPDATE autotrans_users SET trial_minutes = 0**
    │   ├── 🎯 Hiển thị: **Trial Expired Dialog**
    │   ├── 👤 Người dùng chọn: **Upgrade to Pro** hoặc **Continue with limits**
    │   └── 🔄 Áp dụng: **Feature limitations** nếu không nâng cấp
    └── ✅ Nếu là người dùng trả phí (**account_type = pro**) → Bỏ qua kiểm tra dùng thử

---

## 🎯 Các trường hợp phát hiện vấn đề

⚠️ Phiên đăng nhập thiết bị hết hạn
├── 🔍 Nguyên nhân có thể là
│   ├── Địa chỉ IP thay đổi
│   │   ├── Chuyển từ **WiFi** sang **dây mạng**
│   │   ├── Bật/tắt **VPN**
│   │   ├── Router cấp **IP mới** (**DHCP renewal**)
│   │   └── Tắt/bật **card mạng**
│   ├── Dấu vân tay thiết bị thay đổi
│   │   ├── Thay đổi **linh kiện phần cứng**
│   │   ├── **Cập nhật hệ thống** lớn
│   │   └── **Registry** hoặc **file hệ thống** bị lỗi
│   ├── Người dùng đăng nhập từ thiết bị khác
│   │   ├── Cùng tài khoản, **máy tính khác**
│   │   ├── Phát hiện **xung đột thiết bị**
│   │   └── Thực thi **chính sách bảo mật**
│   └── Thời gian tự động đăng xuất quá hạn
│       ├── Cấu hình trong **app_config.auto_logout_days**
│       ├── **last_login_time** quá cũ
│       └── **Security timeout policy**
├── 🔄 Ứng dụng xử lý
│   ├── 🎯 Ứng dụng đặt: **m_isLoggedIn = false**
│   ├── 💾 Ứng dụng xóa: **Registry auth_token** và **device_session**
│   ├── 🖥️ Ứng dụng cập nhật: **UI logout state**
│   ├── 🔐 Ứng dụng hiển thị: **Mandatory Auth Dialog**
│   └── 🗄️ Ghi log: **INSERT INTO login_logs (event_type = device_session_expired)**
└── 👤 Người dùng thấy
    ├── Ứng dụng "tự động đăng xuất"
    ├── Phải đăng nhập lại
    ├── Sau khi đăng nhập → **current_ip** được cập nhật vào **autotrans_users.last_login_ip**
    └── Ứng dụng hoạt động bình thường trở lại

⌛ Thời gian dùng thử hết hạn
├── 🔍 Ứng dụng kiểm tra
│   ├── 🗄️ Cơ sở dữ liệu: **SELECT trial_end_time FROM autotrans_users WHERE id = user_id**
│   ├── 🖥️ Hệ thống: **current_timestamp**
│   ├── 🔄 So sánh: **current_time > trial_end_time**?
│   └── 📊 Tính toán: **trial_minutes_remaining**
├── 🔄 Ứng dụng xử lý
│   ├── 🗄️ Ứng dụng cập nhật: **UPDATE autotrans_users SET trial_minutes = 0**
│   ├── 🎯 Ứng dụng hiển thị: **Trial Expired Dialog**
│   ├── 💳 Ứng dụng đề xuất: **Upgrade to Pro options**
│   ├── 🔒 Ứng dụng áp dụng: **Feature limitations**
│   └── ⏰ Ứng dụng tiếp tục: **Monitoring với giới hạn**
└── 👤 Người dùng thấy
    ├── Thông báo dùng thử hết hạn
    ├── Có thể nâng cấp lên trả phí
    │   ├── Tích hợp **Payment flow**
    │   ├── Tạo **QR code** thanh toán
    │   └── **Real-time payment verification**
    ├── Hoặc tiếp tục dùng với giới hạn
    │   ├── Giảm **translation quota**
    │   ├── Giới hạn **feature access**
    │   └── **Periodic upgrade reminders**
    └── Ứng dụng vẫn hoạt động nhưng bị hạn chế

---

## 🔐 Quá trình đăng nhập/đăng xuất

📝 Đăng nhập thành công
├── 🔄 Thao tác với cơ sở dữ liệu
│   ├── 🔍 Kiểm tra thông tin đăng nhập
│   │   ├── **SELECT email FROM autotrans_users WHERE email = ?** có tồn tại không?
│   │   ├── **password_hash = SHA256(input_password)** có khớp với **DB password_hash** không?
│   │   ├── **status = active** và không bị **banned**?
│   │   └── **account_type** có hợp lệ (**trial** hoặc **pro**)?
│   ├── 📊 Lấy dữ liệu người dùng
│   │   ├── **SELECT id, email, full_name FROM autotrans_users**
│   │   ├── **account_type, trial_end_time, pro_end_time**
│   │   ├── **device_permissions** và **usage_limits**
│   │   └── **user_preferences** và **app_settings**
│   ├── 🔄 Cập nhật thông tin đăng nhập
│   │   ├── **UPDATE autotrans_users SET last_login_time = NOW()**
│   │   ├── **UPDATE autotrans_users SET last_login_ip = current_ip**
│   │   ├── **UPDATE autotrans_users SET last_login_device_id = hardware_fingerprint**
│   │   └── **UPDATE autotrans_users SET login_count = login_count + 1**
│   └── 🖥️ Cập nhật thông tin thiết bị
│       ├── **UPDATE autotrans_devices SET active_user_id = user_id**
│       ├── **UPDATE autotrans_devices SET last_active_time = NOW()**
│       ├── **UPDATE autotrans_devices SET is_active = true**
│       └── **UPDATE autotrans_devices SET status = verified**
├── 💾 Thao tác lưu trữ cục bộ
│   ├── 🔐 Lưu mã đăng nhập
│   │   ├── **Registry auth_token = encrypted_user_session**
│   │   ├── **Registry token_expiry = expiration_timestamp**
│   │   └── **Registry refresh_token = token_renewal_info**
│   ├── 🖥️ Lưu phiên thiết bị
│   │   ├── **Registry device_fingerprint = hardware_id**
│   │   ├── **Registry last_ip = current_ip**
│   │   ├── **Registry user_id = logged_in_user**
│   │   └── **Registry session_timestamp = login_time**
│   └── 📊 Cache dữ liệu người dùng
│       ├── **Registry user_cache = basic_user_info (name, email)**
│       ├── **Registry account_status = trial/pro_status**
│       └── **Registry ui_preferences**
├── 🎯 Thay đổi trạng thái ứng dụng
│   ├── 🔄 Đặt các cờ
│   │   ├── **m_isLoggedIn = true**
│   │   ├── **m_hasLoggedInThisSession = true**
│   │   └── **m_mandatoryAuthDialogShown = false**
│   ├── ⏰ Bắt đầu giám sát
│   │   ├── **Unified Timer (10s interval)**
│   │   ├── **Version check timer**
│   │   └── **Trial monitoring timer**
│   ├── 🖥️ Cập nhật giao diện
│   │   ├── **User icon → logged_in_state**
│   │   ├── **Display user_info**
│   │   ├── **Update menu_options**
│   │   └── **Unlock feature_access**
│   └── 🔐 Đóng cửa sổ xác thực
└── 👤 Người dùng thấy
    ├── Giao diện chính ngay lập tức
    ├── Thông tin người dùng hiển thị ở **title bar**
    ├── Truy cập đầy đủ tính năng (theo **account_type**)
    └── Ứng dụng sẵn sàng sử dụng

🚪 Quá trình đăng xuất
├── 🎯 Thay đổi trạng thái ứng dụng
│   ├── 🔄 Cập nhật các cờ
│   │   ├── **m_isLoggedIn = false**
│   │   ├── **m_hasLoggedInThisSession = true** (THÔNG MINH: người dùng đã ở **login form**)
│   │   └── Giữ nguyên các **session flags** khác
│   ├── 🖥️ Cập nhật giao diện ngay lập tức
│   │   ├── **User icon → logout_state**
│   │   ├── **Hide user_info**
│   │   ├── **Reset menu_options**
│   │   └── **Show login_form**
│   └── 🔐 Chuyển đổi cửa sổ xác thực
│       ├── Từ **account_info_form**
│       ├── Sang **login_form**
│       ├── **Clear all form_fields**
│       └── **Reset form_states**
├── 💾 Thao tác dọn dẹp dữ liệu
│   ├── 🔐 Xóa mã đăng nhập
│   │   ├── **DELETE Registry auth_token**
│   │   ├── **CLEAR memory_cache**
│   │   └── **Invalidate session**
│   ├── 🖥️ Giữ thông tin phiên thiết bị
│   │   ├── **KEEP Registry device_fingerprint** (cho lần đăng nhập sau)
│   │   ├── **KEEP Registry last_ip** (để so sánh)
│   │   └── **KEEP basic device_info**
│   ├── 📊 Reset cache dữ liệu người dùng
│   │   ├── **CLEAR Registry user_cache**
│   │   ├── **CLEAR account_status**
│   │   └── **RESET ui_preferences**
│   └── ⏰ Hành vi bộ đếm
│       ├── **Unified Timer** vẫn chạy
│       ├── Nhưng **skip user-specific checks**
│       └── Chỉ **check version updates**
├── 🧠 Logic thông minh ngăn chặn
│   ├── 🔍 Phân biệt các tình huống đăng xuất
│   │   ├── **User tự logout** → **Keep session_flag = true**
│   │   ├── **Session expired** → **Reset session_flag = false**
│   │   └── **Device conflict** → **Reset session_flag = false**
│   ├── 🚫 Ngăn chặn cửa sổ trùng lặp
│   │   ├── **User đã ở login_form** → **Skip mandatory dialog**
│   │   ├── **Check session_flag** trước khi **show dialog**
│   │   └── **Avoid multiple login_windows**
│   └── 🔄 Xử lý xung đột bộ đếm
│       ├── **Timer detect logout_state**
│       ├── **Skip device_session_check**
│       └── **No auto-logout trigger**
└── 👤 Người dùng thấy
    ├── **1 login form** duy nhất (KHÔNG trùng lặp)
    ├── Có thể đăng nhập lại ngay
    ├── Không bị bắt buộc **mandatory dialog**
    ├── Chuyển đổi mượt mà từ **account → login**
    └── Không bị gián đoạn từ **background timers**

---

## 🎯 Các trường hợp đặc biệt

📱 Thu xuống khay hệ thống
├── 🔄 Hành vi ứng dụng khi thu nhỏ
│   ├── 🖥️ Thao tác cửa sổ
│   │   ├── **Main window** ẩn xuống **system tray**
│   │   ├── **Tray icon** xuất hiện
│   │   ├── **Tray menu** có sẵn (**show/hide/exit**)
│   │   └── **First time notification** hiển thị
│   ├── ⏰ Giám sát nền
│   │   ├── **Unified Timer** vẫn chạy ngầm (mỗi **10 giây**)
│   │   ├── **Version check** tiếp tục
│   │   ├── **Device session validation** tiếp tục
│   │   └── **Trial monitoring** tiếp tục
│   ├── 🎯 Bảo tồn trạng thái đăng nhập
│   │   ├── **m_isLoggedIn** được giữ nguyên
│   │   ├── **Registry auth_token** vẫn hợp lệ
│   │   ├── **Device session info** được bảo tồn
│   │   └── **User data cache** được duy trì
│   └── 🔄 Tích hợp hệ thống
│       ├── **Tray icon** phản hồi khi click
│       ├── **Context menu** hoạt động
│       └── **Restore window** theo yêu cầu
├── ⚠️ Vấn đề có thể xảy ra
│   ├── 🌐 Thay đổi mạng khi ứng dụng ẩn
│   │   ├── **IP address** thay đổi (chuyển **WiFi**, **VPN**, **DHCP**)
│   │   ├── **Timer** phát hiện **IP mismatch**
│   │   ├── **Device session validation** thất bại
│   │   └── Kích hoạt **auto logout**
│   ├── 🔄 Xung đột bộ đếm
│   │   ├── **Background timer** vẫn chạy
│   │   ├── Phát hiện **session expired**
│   │   ├── Kích hoạt **mandatory login dialog**
│   │   └── User thấy **login dialog** khi **restore**
│   └── 👤 Vấn đề trải nghiệm người dùng
│       ├── Ứng dụng "**tự động logout**" không rõ lý do
│       ├── Phải **login lại** sau khi khôi phục
│       └── Nhầm lẫn về **app behavior**
└── ✅ Giải pháp đã triển khai
    ├── 🔄 Cập nhật IP thông minh
    │   ├── **current_ip** được cập nhật khi **login thành công**
    │   ├── **Database sync** với **IP mới**
    │   ├── **Validation accurate** với **current IP**
    │   └── Tránh **false positive logout**
    ├── 🧠 Xác thực thông minh
    │   ├── So sánh chính xác **device fingerprint**
    │   ├── **IP comparison** với **tolerance**
    │   ├── **Time-based validation** hợp lý
    │   └── Tránh **unnecessary logouts**
    └── 🎯 Tối ưu hóa trải nghiệm người dùng
        ├── Giảm thiểu **interruptions**
        ├── **Smooth restore process**
        └── **Clear feedback** khi có vấn đề

🔄 Các tình huống khởi động lại ứng dụng
├── 🔍 Quá trình thử tự động đăng nhập
│   ├── 💾 Kiểm tra dữ liệu cục bộ
│   │   ├── Đọc **Registry auth_token** từ **Windows Registry**
│   │   ├── Kiểm tra **token_expiry** vs **current_time**
│   │   ├── Xác thực **token format** và **integrity**
│   │   └── Tải **Registry device_session** info
│   ├── 🗄️ Xác thực cơ sở dữ liệu
│   │   ├── Gửi **auth_token** lên **server** để xác minh
│   │   ├── Kiểm tra **user status** (**active/banned/expired**)
│   │   ├── Xác thực **device session** với **current device**
│   │   └── So sánh **IP** và **device fingerprint**
│   ├── 🖥️ Thu thập thông tin hệ thống
│   │   ├── Tạo **current hardware_fingerprint**
│   │   ├── Lấy **current_ip** address
│   │   ├── Kiểm tra **system_time**
│   │   └── Xác thực **hardware consistency**
│   └── 🔄 Xác thực chéo
│       ├── **Token** vs **Database user record**
│       ├── **Device fingerprint consistency**
│       ├── **IP address validation**
│       └── **Time-based checks**
├── ✅ Tự động đăng nhập thành công
│   ├── 👤 Trải nghiệm người dùng
│   │   ├── Vào ứng dụng ngay lập tức
│   │   ├── Không cần nhập **credentials**
│   │   ├── **UI** hiển thị **user info**
│   │   └── **Full feature access** được khôi phục
│   ├── ⏰ Khôi phục hệ thống
│   │   ├── **Unified Timer** khởi động
│   │   ├── **Background monitoring** hoạt động
│   │   ├── **Version check** tiếp tục
│   │   └── **Trial monitoring** nếu áp dụng
│   ├── 🗄️ Đồng bộ cơ sở dữ liệu
│   │   ├── **UPDATE autotrans_devices SET last_active_time = NOW()**
│   │   ├── **Refresh device session**
│   │   ├── **INSERT INTO login_logs (event_type = auto_login_success)**
│   │   └── **Sync pending data**
│   └── 💾 Làm mới cache cục bộ
│       ├── **UPDATE Registry user_cache**
│       ├── **Refresh Registry device_session**
│       └── **Sync app_settings**
└── ❌ Tự động đăng nhập thất bại
    ├── 🔍 Lý do thất bại
    │   ├── **Token expired** hoặc **invalid**
    │   ├── **User account suspended/deleted**
    │   ├── **Device fingerprint mismatch**
    │   ├── **IP address security policy violation**
    │   └── **Database connection issues**
    ├── 🔄 Quá trình dọn dẹp
    │   ├── **CLEAR Registry auth_token**
    │   ├── **RESET Registry device_session**
    │   ├── **CLEAR Registry user_cache**
    │   └── **RESET app state flags**
    ├── 🔐 Xác thực bắt buộc
    │   ├── **Show Mandatory Auth Dialog**
    │   ├── **User cannot close dialog**
    │   ├── **Must login hoặc exit app**
    │   └── **Fresh authentication required**
    └── 👤 Trải nghiệm người dùng
        ├── **Clear indication** về **auth failure**
        ├── **Smooth transition** sang đăng nhập
        ├── **No data loss**
        └── **Secure re-authentication process**

---

## 📊 Tóm tắt hệ sinh thái dữ liệu

🗄️ Cơ sở dữ liệu (**Supabase Cloud**)
├── Bảng người dùng (**autotrans_users**)
│   ├── Thông tin đăng nhập (**email**, **password_hash**)
│   ├── Thông tin hồ sơ (**full_name**, **phone**)
│   ├── Trạng thái tài khoản (**account_type**: **trial**, **pro**, **expired**)
│   ├── Thông tin dùng thử (**trial_start_time**, **trial_end_time**, **trial_minutes_used**)
│   ├── Theo dõi đăng nhập (**last_login_time**, **last_login_ip**, **last_login_device_id**)
│   └── Cài đặt tài khoản và **user_preferences**
├── Bảng thiết bị (**autotrans_devices**)
│   ├── Nhận dạng thiết bị (**hardware_fingerprint**)
│   ├── Thông tin thiết bị (**os**, **browser**, **screen_resolution**)
│   ├── Liên kết người dùng (**active_user_id**)
│   ├── Theo dõi hoạt động (**last_active_time**, **last_login_time**)
│   ├── Thông tin bảo mật (**is_verified**, **is_active**)
│   └── Theo dõi dùng thử (**trial_start_date**, **trial_end_date**)
└── Bảng cấu hình (**app_config**)
    ├── Quản lý phiên bản (**latest_version**, **force_update**)
    ├── Cài đặt bảo mật (**auto_logout_days**)
    ├── Cờ tính năng (**trial_minutes_default**)
    └── **System configurations**

💾 Lưu trữ cục bộ (**Windows Registry/Settings**)
├── Dữ liệu xác thực
│   ├── **auth_token** (phiên người dùng được mã hóa)
│   ├── **token_expiry** (timestamp hết hạn)
│   └── **refresh_token** (để gia hạn mã)
├── Thông tin phiên thiết bị
│   ├── **device_fingerprint** (ID phần cứng)
│   ├── **last_ip** (địa chỉ IP được biết cuối cùng)
│   ├── **user_id** (người dùng liên kết)
│   └── **session_timestamp** (thời gian đăng nhập)
├── Cache dữ liệu người dùng
│   ├── **user_cache** (tên, email)
│   ├── **account_status** (trial/pro status)
│   └── **ui_preferences**
└── Cài đặt ứng dụng
    ├── **window_position** và **window_size**
    ├── **theme_preferences**
    └── **feature_settings**

🔄 Bộ nhớ runtime (**App State**)
├── Trạng thái xác thực
│   ├── **m_isLoggedIn** (trạng thái đăng nhập hiện tại)
│   ├── **m_hasLoggedInThisSession** (cờ dựa trên phiên)
│   ├── **m_mandatoryAuthDialogShown** (ngăn chặn cửa sổ)
│   └── **m_newDeviceDialogShown** (xử lý xung đột thiết bị)
├── Trạng thái bộ đếm
│   ├── **Unified timer** (giám sát nền)
│   ├── **Version check timer**
│   ├── **Trial monitoring timer**
│   └── **Payment verification timer**
├── Trạng thái giao diện
│   ├── **Current user info display**
│   ├── **Icon states** (login/logout)
│   ├── **Menu availability**
│   └── **Feature access levels**
└── Tích hợp hệ thống
    ├── **System tray icon state**
    ├── **Window visibility state**
    ├── **Network monitoring**
    └── **Hardware fingerprint cache**

**🎯 Mục tiêu tài liệu:** Người test hiểu được ứng dụng đang làm gì ở từng bước, kiểm tra gì, lấy dữ liệu từ đâu, cập nhật ở đâu, và tại sao có những hành vi nhất định trong từng tình huống test.
