# 🧪 TEST CHỨC NĂNG APP - AutoTranslate Authentication System

## 📋 MỤC TIÊU TEST
- Kiểm tra toàn bộ authentication flows và scenarios thực tế
- Bao gồm cả user experience và backend operations
- Track variables, data changes, và app state transitions
- Cover edge cases và error handling scenarios

## 🔐 AUTHENTICATION SCENARIOS

### 📝 ĐĂNG KÝ LẦN ĐẦU - EMAIL THƯỜNG
🎯 **Tình huống**: User mới đăng ký bằng email thường lần đầu tiên
├── 📱 **User action**
│   ├── Mở app lần đầu
│   ├── Click **Đăng ký** button
│   ├── Nhập **email** (ví dụ: test@gmail.com)
│   ├── Nhập **password** (ví dụ: 123456)
│   ├── Click **Đăng ký** button
│   └── Chờ kết quả
├── 🔄 **App processing**
│   ├── **InternetChecker** kiểm tra kết nối mạng (3s timeout)
│   ├── Validate **email format** và **password length**
│   ├── **SupabaseClient::registerUser()** được gọi
│   ├── Tạo **device_fingerprint** từ system info
│   ├── Generate **trial_start_time** = current timestamp
│   └── Calculate **trial_end_time** = start + 7 days
├── 💾 **Database operations (Supabase)**
│   ├── INSERT vào table **users**
│   │   ├── **email**: test@gmail.com
│   │   ├── **password**: (hashed)
│   │   ├── **created_at**: current timestamp
│   │   ├── **trial_start**: current timestamp
│   │   ├── **trial_end**: current + 7 days
│   │   ├── **is_trial**: true
│   │   ├── **is_pro**: false
│   │   └── **device_fingerprint**: generated hash
│   ├── Kiểm tra **email đã tồn tại** chưa
│   └── Return **user_id** nếu thành công
├── 🗃️ **Local storage (Windows Registry)**
│   ├── Lưu **active_user_id** = returned user_id
│   ├── Lưu **user_email** = test@gmail.com
│   ├── Lưu **login_state** = logged_in
│   ├── Lưu **trial_start_time** = timestamp
│   ├── Lưu **trial_end_time** = timestamp + 7 days
│   └── Lưu **device_fingerprint** = generated hash
├── 🧮 **Variables updated**
│   ├── **m_isLoggedIn** = true
│   ├── **m_currentUserId** = returned user_id
│   ├── **m_userEmail** = test@gmail.com
│   ├── **m_isTrialUser** = true
│   ├── **m_isProUser** = false
│   ├── **m_trialDaysLeft** = 7
│   └── **m_deviceFingerprint** = generated hash
├── 👤 **User sees**
│   ├── Loading spinner biến mất
│   ├── **Đăng ký thành công** message (nếu có popup)
│   ├── Auth dialog đóng lại
│   ├── Main window hiển thị
│   ├── **User icon** thay đổi từ ☰ thành 👤
│   ├── **Trial countdown** hiển thị 7 ngày còn lại
│   └── App ready để sử dụng
└── ✅ **Expected result**
    ├── User được tạo thành công trong database
    ├── App chuyển sang logged-in state
    ├── Trial period bắt đầu (7 ngày)
    ├── Device fingerprint được lưu
    └── User có thể sử dụng app với trial limitations

### 🌐 ĐĂNG KÝ LẦN ĐẦU - GOOGLE OAUTH

🎯 **Tình huống**: User mới đăng ký bằng Google OAuth lần đầu tiên
├── 📱 **User action**
│   ├── Mở app lần đầu
│   ├── Click **Tiếp tục với Google** button
│   ├── Browser mở → Google OAuth page
│   ├── Nhập **Google credentials**
│   ├── Click **Allow** permissions
│   └── Browser redirect về app
├── 🔄 **App processing**
│   ├── **InternetChecker** kiểm tra kết nối mạng
│   ├── **Google OAuth flow** được khởi tạo
│   ├── Nhận **OAuth token** từ Google
│   ├── **SupabaseClient::registerWithGoogle()** được gọi
│   ├── Extract **email** và **name** từ Google profile
│   ├── Tạo **device_fingerprint** từ system info
│   ├── Generate **trial_start_time** = current timestamp
│   └── Calculate **trial_end_time** = start + 7 days
├── 💾 **Database operations (Supabase)**
│   ├── INSERT vào table **users**
│   │   ├── **email**: từ Google profile
│   │   ├── **google_id**: Google user ID
│   │   ├── **name**: từ Google profile
│   │   ├── **auth_provider**: google
│   │   ├── **created_at**: current timestamp
│   │   ├── **trial_start**: current timestamp
│   │   ├── **trial_end**: current + 7 days
│   │   ├── **is_trial**: true
│   │   ├── **is_pro**: false
│   │   └── **device_fingerprint**: generated hash
│   ├── Kiểm tra **Google ID đã tồn tại** chưa
│   └── Return **user_id** nếu thành công
├── 🗃️ **Local storage (Windows Registry)**
│   ├── Lưu **active_user_id** = returned user_id
│   ├── Lưu **user_email** = Google email
│   ├── Lưu **auth_provider** = google
│   ├── Lưu **google_token** = OAuth token
│   ├── Lưu **login_state** = logged_in
│   ├── Lưu **trial_start_time** = timestamp
│   ├── Lưu **trial_end_time** = timestamp + 7 days
│   └── Lưu **device_fingerprint** = generated hash
├── 🧮 **Variables updated**
│   ├── **m_isLoggedIn** = true
│   ├── **m_currentUserId** = returned user_id
│   ├── **m_userEmail** = Google email
│   ├── **m_authProvider** = google
│   ├── **m_isTrialUser** = true
│   ├── **m_isProUser** = false
│   ├── **m_trialDaysLeft** = 7
│   └── **m_deviceFingerprint** = generated hash
├── 👤 **User sees**
│   ├── Browser đóng lại
│   ├── **Đăng ký thành công** message (nếu có popup)
│   ├── Auth dialog đóng lại
│   ├── Main window hiển thị
│   ├── **User icon** thay đổi từ ☰ thành 👤
│   ├── **Trial countdown** hiển thị 7 ngày còn lại
│   ├── **User name** hiển thị từ Google profile
│   └── App ready để sử dụng
└── ✅ **Expected result**
    ├── User được tạo thành công với Google OAuth
    ├── App chuyển sang logged-in state
    ├── Trial period bắt đầu (7 ngày)
    ├── Google token được lưu để auto-login
    └── User có thể sử dụng app với trial limitations

## 📝 GHI CHÚ TEST

### 🔍 Điểm cần kiểm tra đặc biệt:
- **Device fingerprint** phải unique và consistent
- **Trial countdown** phải accurate và update real-time
- **Registry data** phải persist sau khi restart app
- **Database sync** phải consistent giữa local và remote
- **Error handling** cho network issues, duplicate email, etc.

### ⚠️ Edge cases cần test:
- Mất mạng giữa chừng đăng ký
- Email đã tồn tại
- Google OAuth bị cancel
- App crash giữa chừng registration
- Multiple registration attempts

### 📝 ĐĂNG NHẬP BÌNH THƯỜNG - EMAIL THƯỜNG

🎯 **Tình huống**: User đã có tài khoản, đăng nhập bằng email thường
├── 📱 **User action**
│   ├── Mở app
│   ├── Click **Đăng nhập** button
│   ├── Nhập **email** đã đăng ký
│   ├── Nhập **password**
│   ├── Click **Đăng nhập** button
│   └── Chờ kết quả
├── 🔄 **App processing**
│   ├── **InternetChecker** kiểm tra kết nối mạng
│   ├── Validate **email format** và **password length**
│   ├── **SupabaseClient::loginUser()** được gọi
│   ├── So sánh **device_fingerprint** hiện tại với database
│   ├── Kiểm tra **trial_end_time** vs current time
│   └── Calculate **trial_days_left**
├── 💾 **Database operations (Supabase)**
│   ├── SELECT từ table **users** WHERE **email** = input
│   ├── Verify **password** hash
│   ├── Kiểm tra **is_trial**, **is_pro**, **trial_end**
│   ├── So sánh **device_fingerprint**
│   ├── UPDATE **last_login** = current timestamp
│   └── Return **user data** nếu thành công
├── 🗃️ **Local storage (Windows Registry)**
│   ├── Lưu **active_user_id** = user_id
│   ├── Lưu **user_email** = email
│   ├── Lưu **login_state** = logged_in
│   ├── Lưu **trial_start_time** = từ database
│   ├── Lưu **trial_end_time** = từ database
│   ├── Lưu **is_pro** = từ database
│   └── Update **last_login** = current timestamp
├── 🧮 **Variables updated**
│   ├── **m_isLoggedIn** = true
│   ├── **m_currentUserId** = user_id
│   ├── **m_userEmail** = email
│   ├── **m_isTrialUser** = từ database
│   ├── **m_isProUser** = từ database
│   ├── **m_trialDaysLeft** = calculated
│   └── **m_deviceFingerprint** = current device
├── 👤 **User sees**
│   ├── Loading spinner biến mất
│   ├── Auth dialog đóng lại
│   ├── Main window hiển thị
│   ├── **User icon** thay đổi từ ☰ thành 👤
│   ├── **Trial countdown** hiển thị số ngày còn lại (nếu trial)
│   ├── **Pro badge** hiển thị (nếu pro user)
│   └── App ready để sử dụng
└── ✅ **Expected result**
    ├── User đăng nhập thành công
    ├── App restore đúng user state (trial/pro)
    ├── Trial countdown accurate với database
    ├── Device fingerprint được verify
    └── App functionality match với user tier

### 🌐 ĐĂNG NHẬP BÌNH THƯỜNG - GOOGLE OAUTH

🎯 **Tình huống**: User đã có tài khoản Google, đăng nhập lại
├── 📱 **User action**
│   ├── Mở app
│   ├── Click **Đăng nhập** button
│   ├── Click **Đăng nhập với Google** button
│   ├── Browser mở → Google OAuth (có thể auto-login)
│   ├── Confirm permissions (nếu cần)
│   └── Browser redirect về app
├── 🔄 **App processing**
│   ├── **InternetChecker** kiểm tra kết nối mạng
│   ├── **Google OAuth flow** được khởi tạo
│   ├── Nhận **OAuth token** từ Google
│   ├── **SupabaseClient::loginWithGoogle()** được gọi
│   ├── Extract **google_id** từ token
│   ├── So sánh **device_fingerprint**
│   └── Kiểm tra **trial/pro status**
├── 💾 **Database operations (Supabase)**
│   ├── SELECT từ table **users** WHERE **google_id** = extracted_id
│   ├── Verify **auth_provider** = google
│   ├── Kiểm tra **is_trial**, **is_pro**, **trial_end**
│   ├── So sánh **device_fingerprint**
│   ├── UPDATE **last_login** = current timestamp
│   └── Return **user data** nếu thành công
├── 🗃️ **Local storage (Windows Registry)**
│   ├── Lưu **active_user_id** = user_id
│   ├── Lưu **user_email** = Google email
│   ├── Lưu **auth_provider** = google
│   ├── Lưu **google_token** = new token
│   ├── Lưu **login_state** = logged_in
│   ├── Lưu **trial_start_time**, **trial_end_time**
│   └── Lưu **is_pro** status
├── 🧮 **Variables updated**
│   ├── **m_isLoggedIn** = true
│   ├── **m_currentUserId** = user_id
│   ├── **m_userEmail** = Google email
│   ├── **m_authProvider** = google
│   ├── **m_isTrialUser** = từ database
│   ├── **m_isProUser** = từ database
│   └── **m_trialDaysLeft** = calculated
├── 👤 **User sees**
│   ├── Browser đóng lại
│   ├── Auth dialog đóng lại
│   ├── Main window hiển thị
│   ├── **User icon** thay đổi từ ☰ thành 👤
│   ├── **User name** từ Google profile
│   ├── **Trial/Pro status** hiển thị đúng
│   └── App ready với đúng permissions
└── ✅ **Expected result**
    ├── Google OAuth login thành công
    ├── Token được refresh và lưu
    ├── User state được restore chính xác
    ├── Device verification passed
    └── App functionality match user tier

### 🆕 ĐĂNG NHẬP MÁY MỚI - DEVICE VERIFICATION

🎯 **Tình huống**: User đăng nhập trên máy mới, device fingerprint khác
├── 📱 **User action**
│   ├── Mở app trên máy mới lần đầu
│   ├── Click **Đăng nhập** button
│   ├── Nhập **email** và **password** đã có
│   ├── Click **Đăng nhập** button
│   ├── Thấy **Device verification required** dialog
│   ├── Click **Send verification code**
│   ├── Check email → nhập **OTP code**
│   └── Click **Verify** button
├── 🔄 **App processing**
│   ├── **InternetChecker** kiểm tra kết nối
│   ├── Login credentials được verify
│   ├── **Device fingerprint mới** được tạo
│   ├── So sánh với **device_fingerprint** trong database → KHÁC
│   ├── Trigger **device verification flow**
│   ├── Generate **OTP code** và send email
│   ├── User nhập OTP → verify code
│   └── Update **device_fingerprint** trong database
├── 💾 **Database operations (Supabase)**
│   ├── SELECT user WHERE **email** = input
│   ├── Verify password hash
│   ├── Compare **device_fingerprint** → MISMATCH detected
│   ├── INSERT vào **device_verification_logs**
│   ├── Generate và send **OTP email**
│   ├── Verify **OTP code** từ user input
│   ├── UPDATE **device_fingerprint** = new fingerprint
│   └── UPDATE **last_login** và **verified_devices**
├── 🗃️ **Local storage (Windows Registry)**
│   ├── Lưu **active_user_id** = user_id
│   ├── Lưu **user_email** = email
│   ├── Lưu **device_fingerprint** = new fingerprint
│   ├── Lưu **login_state** = logged_in
│   ├── Lưu **device_verified** = true
│   ├── Lưu **verification_date** = current timestamp
│   └── Lưu user **trial/pro data**
├── 🧮 **Variables updated**
│   ├── **m_isLoggedIn** = true
│   ├── **m_currentUserId** = user_id
│   ├── **m_deviceFingerprint** = new fingerprint
│   ├── **m_deviceVerified** = true
│   ├── **m_isTrialUser** = từ database
│   ├── **m_isProUser** = từ database
│   └── **m_trialDaysLeft** = calculated
├── 👤 **User sees**
│   ├── **Device verification required** dialog
│   ├── **Verification code sent to email** message
│   ├── **OTP input field** hiển thị
│   ├── **Device verified successfully** message
│   ├── Auth dialog đóng lại
│   ├── Main window hiển thị
│   └── App ready với **new device registered**
└── ✅ **Expected result**
    ├── Device verification flow hoàn thành
    ├── New device được register trong database
    ├── User có thể sử dụng app bình thường
    ├── Security log được ghi lại
    └── Future logins trên máy này không cần verify

### ⚠️ AUTO LOGOUT - TRIAL EXPIRED

🎯 **Tình huống**: User đang dùng app, trial hết hạn, bị auto logout
├── 📱 **User action**
│   ├── Đang sử dụng app bình thường
│   ├── **Trial countdown** về 0
│   ├── Thấy **Trial expired** notification
│   ├── App tự động logout
│   ├── Auth dialog hiển thị với **upgrade prompt**
│   └── User phải đăng nhập lại hoặc upgrade
├── 🔄 **App processing**
│   ├── **Unified timer** check **trial_end_time** mỗi giây
│   ├── Detect **current_time > trial_end_time**
│   ├── Trigger **auto logout sequence**
│   ├── **pauseAllMonitoring()** được gọi
│   ├── Clear **active session data**
│   ├── Show **trial expired notification**
│   └── Force **authentication dialog**
├── 💾 **Database operations (Supabase)**
│   ├── UPDATE **is_trial** = false WHERE user_id
│   ├── UPDATE **trial_expired_at** = current timestamp
│   ├── INSERT vào **trial_expiry_logs**
│   ├── Log **auto_logout_reason** = trial_expired
│   └── Kiểm tra **upgrade_prompts_shown** count
├── 🗃️ **Local storage (Windows Registry)**
│   ├── Clear **active_user_id**
│   ├── Set **login_state** = logged_out
│   ├── Set **logout_reason** = trial_expired
│   ├── Lưu **trial_expired_at** = timestamp
│   ├── Clear **session_data**
│   └── Keep **user_email** để pre-fill login
├── 🧮 **Variables updated**
│   ├── **m_isLoggedIn** = false
│   ├── **m_currentUserId** = null
│   ├── **m_isTrialUser** = false
│   ├── **m_trialExpired** = true
│   ├── **m_logoutReason** = trial_expired
│   ├── **m_allMonitoringPaused** = true
│   └── **m_upgradePromptShown** = true
├── 👤 **User sees**
│   ├── **Trial period expired** notification
│   ├── App features bị disable
│   ├── **User icon** thay đổi từ 👤 về ☰
│   ├── Auth dialog hiển thị
│   ├── **Upgrade to Pro** button prominent
│   ├── **Continue with limited features** option
│   └── **Email pre-filled** trong login form
└── ✅ **Expected result**
    ├── User bị logout khi trial hết hạn
    ├── App chuyển về limited functionality
    ├── Upgrade prompt được hiển thị
    ├── Database logs trial expiry
    └── User có option upgrade hoặc login lại

### 🚫 AUTO LOGOUT - TRIAL ABUSE DETECTED

🎯 **Tình huống**: Hệ thống phát hiện trial abuse, auto logout user
├── 📱 **User action**
│   ├── Đang sử dụng app
│   ├── Hệ thống detect **suspicious activity**
│   ├── Thấy **Account suspended** notification
│   ├── App tự động logout
│   └── Auth dialog hiển thị với **contact support** message
├── 🔄 **App processing**
│   ├── **Anti-abuse system** detect patterns:
│   │   ├── Multiple **device_fingerprint** changes
│   │   ├── **Trial reset** attempts
│   │   ├── **System clock manipulation**
│   │   └── **Registry tampering** detection
│   ├── Trigger **abuse detection alert**
│   ├── **Force logout** sequence
│   ├── **pauseAllMonitoring()** được gọi
│   ├── **Disable app functionality**
│   └── Show **account suspended** dialog
├── 💾 **Database operations (Supabase)**
│   ├── UPDATE **account_status** = suspended WHERE user_id
│   ├── INSERT vào **abuse_detection_logs**
│   │   ├── **abuse_type**: detected pattern
│   │   ├── **device_fingerprints**: list of fingerprints used
│   │   ├── **detection_timestamp**: current time
│   │   └── **evidence**: system data collected
│   ├── UPDATE **trial_abuse_flag** = true
│   └── Log **auto_logout_reason** = abuse_detected
├── 🗃️ **Local storage (Windows Registry)**
│   ├── Clear **active_user_id**
│   ├── Set **login_state** = suspended
│   ├── Set **logout_reason** = abuse_detected
│   ├── Set **account_suspended** = true
│   ├── Clear **session_data**
│   └── Keep **suspension_timestamp**
├── 🧮 **Variables updated**
│   ├── **m_isLoggedIn** = false
│   ├── **m_currentUserId** = null
│   ├── **m_accountSuspended** = true
│   ├── **m_logoutReason** = abuse_detected
│   ├── **m_allMonitoringPaused** = true
│   └── **m_appDisabled** = true
├── 👤 **User sees**
│   ├── **Account suspended due to policy violation** dialog
│   ├── **Contact support** button
│   ├── App features hoàn toàn disabled
│   ├── **User icon** thay đổi về ☰ với warning
│   ├── **Support email** được hiển thị
│   └── **Appeal process** instructions
└── ✅ **Expected result**
    ├── Account bị suspend khi detect abuse
    ├── App functionality bị disable hoàn toàn
    ├── Abuse logs được ghi chi tiết
    ├── User được hướng dẫn contact support
    └── Prevention của further abuse attempts

### 🔄 TRIAL TO PRO UPGRADE

🎯 **Tình huống**: Trial user upgrade lên Pro thành công
├── 📱 **User action**
│   ├── Click **Upgrade to Pro** button
│   ├── Chọn **payment method** (QR code/card)
│   ├── Complete **payment process**
│   ├── Thấy **Payment successful** confirmation
│   └── App tự động refresh với **Pro features**
├── 🔄 **App processing**
│   ├── **Payment verification** với payment gateway
│   ├── Verify **transaction_id** và **amount**
│   ├── **SupabaseClient::upgradeToPro()** được gọi
│   ├── Update **user tier** trong database
│   ├── **Refresh user session** với Pro permissions
│   ├── **Enable Pro features** trong UI
│   └── **Stop trial countdown** timer
├── 💾 **Database operations (Supabase)**
│   ├── UPDATE **is_pro** = true WHERE user_id
│   ├── UPDATE **is_trial** = false
│   ├── UPDATE **pro_activated_at** = current timestamp
│   ├── INSERT vào **payment_records**
│   │   ├── **transaction_id**: from payment gateway
│   │   ├── **amount**: payment amount
│   │   ├── **payment_method**: QR/card
│   │   └── **payment_timestamp**: current time
│   ├── UPDATE **subscription_end** = null (lifetime)
│   └── Log **upgrade_source** = trial_upgrade
├── 🗃️ **Local storage (Windows Registry)**
│   ├── Update **is_pro** = true
│   ├── Update **is_trial** = false
│   ├── Lưu **pro_activated_at** = timestamp
│   ├── Lưu **transaction_id** = payment reference
│   ├── Clear **trial_end_time**
│   └── Set **subscription_type** = pro_lifetime
├── 🧮 **Variables updated**
│   ├── **m_isTrialUser** = false
│   ├── **m_isProUser** = true
│   ├── **m_proActivatedAt** = current timestamp
│   ├── **m_trialDaysLeft** = null
│   ├── **m_subscriptionType** = pro_lifetime
│   └── **m_paymentVerified** = true
├── 👤 **User sees**
│   ├── **Welcome to Pro!** celebration dialog
│   ├── **Trial countdown** biến mất
│   ├── **Pro badge** hiển thị trong UI
│   ├── **All features unlocked** notification
│   ├── **Pro-only features** become available
│   ├── **Settings** show Pro status
│   └── **Thank you** message với Pro benefits
└── ✅ **Expected result**
    ├── User successfully upgraded to Pro
    ├── All Pro features immediately available
    ├── Payment recorded và verified
    ├── Trial limitations removed
    └── App maintains login state during upgrade

### 🌐 NETWORK ERROR SCENARIOS

🎯 **Tình huống**: Mất mạng giữa chừng authentication process
├── 📱 **User action**
│   ├── Đang trong quá trình đăng nhập/đăng ký
│   ├── **Internet connection** bị mất
│   ├── Thấy **No internet connection** dialog
│   ├── Kết nối lại internet
│   └── Click **Retry** button
├── 🔄 **App processing**
│   ├── **InternetChecker** detect connection loss
│   ├── **Timeout** sau 10 giây không response
│   ├── **pauseAllMonitoring()** được gọi
│   ├── Show **internet connection dialog**
│   ├── **Continuous internet checking** mỗi 3 giây
│   ├── Detect **connection restored**
│   └── **Resume authentication** process
├── 💾 **Database operations (Supabase)**
│   ├── **Connection timeout** → no database operations
│   ├── **Retry mechanism** khi internet restored
│   ├── **Resume pending operations**
│   ├── Log **network_interruption** event
│   └── **Verify data integrity** sau reconnect
├── 🗃️ **Local storage (Windows Registry)**
│   ├── **Temporary save** authentication state
│   ├── Lưu **pending_operation** = login/register
│   ├── Lưu **retry_count** = number of attempts
│   ├── **Restore state** khi connection back
│   └── Clear **pending_operation** khi success
├── 🧮 **Variables updated**
│   ├── **m_internetConnected** = false → true
│   ├── **m_authenticationPending** = true → false
│   ├── **m_retryCount** = incremented
│   ├── **m_allMonitoringPaused** = true → false
│   └── **m_connectionRestored** = true
├── 👤 **User sees**
│   ├── **Checking internet connection...** spinner
│   ├── **No internet connection** dialog
│   ├── **Please connect to internet** message
│   ├── **Retry** button available
│   ├── **Connection restored** notification
│   └── **Authentication continues** automatically
└── ✅ **Expected result**
    ├── App handles network interruption gracefully
    ├── User can retry when connection restored
    ├── Authentication state preserved during outage
    ├── No data loss during network issues
    └── Smooth resume of operations

### 🔐 FORGOT PASSWORD FLOW

🎯 **Tình huống**: User quên mật khẩu, reset password
├── 📱 **User action**
│   ├── Click **Quên mật khẩu?** link
│   ├── Nhập **email** address
│   ├── Click **Send reset link** button
│   ├── Check email → click **reset link**
│   ├── Nhập **new password** (2 lần)
│   ├── Click **Reset password** button
│   └── Đăng nhập với **new password**
├── 🔄 **App processing**
│   ├── **InternetChecker** verify connection
│   ├── Validate **email format**
│   ├── **SupabaseClient::sendPasswordReset()** được gọi
│   ├── Generate **reset token** với expiry
│   ├── Send **reset email** với secure link
│   ├── User clicks link → verify **token validity**
│   ├── **Hash new password** với salt
│   └── Update **password** trong database
├── 💾 **Database operations (Supabase)**
│   ├── SELECT user WHERE **email** = input
│   ├── Generate **password_reset_token** với expiry
│   ├── UPDATE **reset_token** và **reset_expires_at**
│   ├── Send **reset email** via email service
│   ├── Verify **reset_token** khi user clicks link
│   ├── UPDATE **password** = new hashed password
│   ├── Clear **reset_token** và **reset_expires_at**
│   └── Log **password_reset_completed**
├── 🗃️ **Local storage (Windows Registry)**
│   ├── **Không lưu** reset token (security)
│   ├── Clear **saved_password** (nếu có)
│   ├── **Pre-fill email** trong login form
│   └── Set **password_recently_reset** = true
├── 🧮 **Variables updated**
│   ├── **m_passwordResetSent** = true
│   ├── **m_resetTokenValid** = true/false
│   ├── **m_passwordResetCompleted** = true
│   └── **m_loginRequired** = true
├── 👤 **User sees**
│   ├── **Reset link sent to email** confirmation
│   ├── **Check your email** instruction
│   ├── **Reset password form** (từ email link)
│   ├── **Password requirements** guidance
│   ├── **Password reset successful** message
│   ├── **Login form** với email pre-filled
│   └── **Please login with new password** prompt
└── ✅ **Expected result**
    ├── Password reset email sent successfully
    ├── Reset link works và secure
    ├── New password được set thành công
    ├── User có thể login với new password
    └── Old password không còn valid

### 📱 APP RESTART WITH SAVED LOGIN

🎯 **Tình huống**: User restart app, auto-login với saved credentials
├── 📱 **User action**
│   ├── Đóng app (không logout)
│   ├── Mở app lại sau một thời gian
│   ├── App tự động check **saved login state**
│   └── App tự động login hoặc show login form
├── 🔄 **App processing**
│   ├── **App startup** → check Registry data
│   ├── Read **active_user_id** và **login_state**
│   ├── Verify **session validity**
│   ├── Check **trial_end_time** vs current time
│   ├── **Auto-login** nếu session valid
│   ├── **Force login** nếu session expired
│   └── **Restore app state** với user data
├── 💾 **Database operations (Supabase)**
│   ├── SELECT user WHERE **user_id** = saved_id
│   ├── Verify **account_status** = active
│   ├── Check **trial/pro status**
│   ├── Update **last_seen** = current timestamp
│   └── **Sync local data** với database
├── 🗃️ **Local storage (Windows Registry)**
│   ├── Read **active_user_id**
│   ├── Read **login_state**
│   ├── Read **trial_end_time**
│   ├── Read **device_fingerprint**
│   ├── Verify **data integrity**
│   └── Update **last_app_start** = timestamp
├── 🧮 **Variables updated**
│   ├── **m_isLoggedIn** = true/false based on validation
│   ├── **m_currentUserId** = từ Registry
│   ├── **m_userEmail** = từ Registry
│   ├── **m_isTrialUser** = từ database sync
│   ├── **m_isProUser** = từ database sync
│   ├── **m_trialDaysLeft** = calculated
│   └── **m_sessionValid** = validation result
├── 👤 **User sees**
│   ├── **App loading** với user data
│   ├── **Auto-login successful** (nếu valid session)
│   ├── **Main window** với correct user state
│   ├── **Trial countdown** accurate
│   ├── **Pro features** available (nếu pro user)
│   ├── **Login form** (nếu session expired)
│   └── **Session expired, please login** (nếu cần)
└── ✅ **Expected result**
    ├── App remembers user login state
    ├── Auto-login works khi session valid
    ├── Graceful fallback khi session expired
    ├── Data sync between local và database
    └── Consistent user experience across restarts

### 🚪 MANUAL LOGOUT

🎯 **Tình huống**: User tự logout khỏi app
├── 📱 **User action**
│   ├── Click **User icon** (👤)
│   ├── Click **Đăng xuất** button trong dropdown
│   ├── Confirm logout trong **confirmation dialog**
│   └── App logout và show login form
├── 🔄 **App processing**
│   ├── **pauseAllMonitoring()** được gọi
│   ├── Clear **active session data**
│   ├── **SupabaseClient::logout()** được gọi
│   ├── Clear **Google OAuth tokens** (nếu có)
│   ├── **Reset app state** về logged-out
│   └── Show **authentication dialog**
├── 💾 **Database operations (Supabase)**
│   ├── UPDATE **last_logout** = current timestamp
│   ├── Log **logout_reason** = manual_logout
│   ├── Clear **active_sessions** (nếu có session management)
│   └── **Invalidate tokens** (nếu có token-based auth)
├── 🗃️ **Local storage (Windows Registry)**
│   ├── Clear **active_user_id**
│   ├── Set **login_state** = logged_out
│   ├── Clear **session_data**
│   ├── Clear **google_token** (nếu có)
│   ├── Keep **user_email** để pre-fill login
│   └── Set **logout_timestamp** = current time
├── 🧮 **Variables updated**
│   ├── **m_isLoggedIn** = false
│   ├── **m_currentUserId** = null
│   ├── **m_userEmail** = null (hoặc keep để pre-fill)
│   ├── **m_isTrialUser** = false
│   ├── **m_isProUser** = false
│   ├── **m_allMonitoringPaused** = true
│   └── **m_logoutReason** = manual
├── 👤 **User sees**
│   ├── **Đăng xuất thành công** notification (brief)
│   ├── **User icon** thay đổi từ 👤 về ☰
│   ├── **Auth dialog** hiển thị
│   ├── **Email pre-filled** trong login form
│   ├── **App features** disabled/hidden
│   └── **Please login to continue** message
└── ✅ **Expected result**
    ├── User successfully logged out
    ├── All session data cleared securely
    ├── App state reset to logged-out
    ├── Login form ready for next user
    └── No residual user data in memory

### 🔄 THEME SWITCHING WITH DIFFERENT USER STATES

🎯 **Tình huống**: User thay đổi theme trong các trạng thái khác nhau
├── 📱 **User action**
│   ├── Click **Theme dropdown** button
│   ├── Chọn theme khác (Light/Dark/Auto)
│   ├── Theme immediately changes
│   └── App saves theme preference
├── 🔄 **App processing**
│   ├── **ThemeManager::setTheme()** được gọi
│   ├── Update **UI colors** và **icon sets**
│   ├── **Title bar icons** switch theo theme
│   ├── **Save theme preference** locally
│   ├── **Sync theme** với user account (nếu logged in)
│   └── **Apply theme** to all UI components
├── 💾 **Database operations (Supabase)**
│   ├── **Nếu logged in**: UPDATE **theme_preference** WHERE user_id
│   ├── **Nếu logged out**: Không sync với database
│   └── **Theme sync** khi user login lại
├── 🗃️ **Local storage (Windows Registry)**
│   ├── Lưu **theme_preference** = selected theme
│   ├── **Independent** của user login state
│   ├── **Persist** across app restarts
│   └── **Apply** khi app startup
├── 🧮 **Variables updated**
│   ├── **m_currentTheme** = new theme
│   ├── **m_themeChanged** = true
│   └── **Theme-related UI variables** updated
├── 👤 **User sees**
│   ├── **Immediate theme change** across entire app
│   ├── **Title bar icons** change color (light/dark)
│   ├── **Theme dropdown icon** updates
│   ├── **Consistent theming** across all dialogs
│   └── **Smooth transition** without flicker
└── ✅ **Expected result**
    ├── Theme changes immediately và consistently
    ├── Theme preference saved locally
    ├── Theme syncs với user account khi logged in
    ├── Theme persists across app restarts
    └── All UI components respect new theme

## 📝 GHI CHÚ TEST

### 🔍 Điểm cần kiểm tra đặc biệt:
- **Device fingerprint** phải unique và consistent across scenarios
- **Trial countdown** phải accurate và update real-time trong mọi state
- **Registry data** phải persist sau restart và survive system changes
- **Database sync** phải consistent giữa local và remote trong mọi tình huống
- **Error handling** graceful cho network issues, server errors, invalid data
- **Memory management** - không memory leaks khi switch users/states
- **Security** - sensitive data cleared properly khi logout
- **Performance** - app responsive trong mọi authentication flows

### ⚠️ Edge cases cần test đặc biệt:
- **Concurrent logins** - cùng user login nhiều devices
- **System clock changes** - user thay đổi system time
- **Registry corruption** - Registry data bị corrupt/missing
- **Database connection issues** - server maintenance, slow connection
- **Google OAuth failures** - OAuth server down, token expired
- **Payment gateway issues** - payment timeout, failed transactions
- **App crash recovery** - crash giữa chừng critical operations
- **Multiple app instances** - user mở nhiều instances cùng lúc
- **System shutdown** - Windows shutdown giữa chừng operations
- **Antivirus interference** - antivirus block network/registry access

### 🎯 Test scenarios priority:
1. **Critical**: Đăng ký/đăng nhập flows (email + Google)
2. **High**: Trial expiry, auto logout, device verification
3. **Medium**: Network errors, password reset, theme switching
4. **Low**: Edge cases, concurrent scenarios, system interference

### 💡 Testing approach:
- **Manual testing** cho user experience flows
- **Automated testing** cho data consistency checks
- **Stress testing** cho concurrent operations
- **Security testing** cho data protection
- **Performance testing** cho response times
