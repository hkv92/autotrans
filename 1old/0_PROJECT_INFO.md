# Thông Tin Dự Án AutoVideo

## Tổng Quan
**autoVideo v1.0 by aiautotool** là ứng dụng tạo video tự động với hệ thống quản lý thiết bị và xác thực người dùng tiên tiến.

## Mục Tiêu Chính
- Tạo video tự động từ kịch bản văn bản
- Tích hợp AI để sinh nội dung thông minh
- Quản lý bản quyền và thiết bị an toàn
- Hỗ trợ templates CapCut chuyên nghiệp

## Kiến Trúc Hệ Thống

### Backend Services
- **Supabase**: Database và authentication
- **OpenAI API**: Tạo nội dung bằng AI
- **Email Service**: Gửi OTP và thông báo
- **Payment Gateway**: Xử lý thanh toán (SePay)

### Core Modules
- **Authentication System**: Đăng nhập/đăng ký với device verification
- **Device Management**: Theo dõi và quản lý thiết bị
- **Project Creation**: Tạo dự án video từ script
- **AI Chat**: Tương tác với AI để tạo nội dung
- **Configuration**: Quản lý cài đặt và API keys

### Security Features
- **Device ID**: SHA-256 hashing cho unique identification
- **OTP Verification**: Xác thực thiết bị mới qua email
- **Session Management**: Theo dõi phiên đăng nhập realtime
- **Trial Period**: Quản lý thời gian dùng thử 3 ngày
- **Password Security**: bcrypt hashing cho mật khẩu

## Quy Trình Sử Dụng

### 1. Kích Hoạt Lần Đầu
1. Tạo Device ID duy nhất
2. Đăng ký tài khoản người dùng
3. Xác thực thiết bị qua OTP email
4. Bắt đầu trial period 3 ngày

### 2. Tạo Dự Án Video
1. Nhập/tải script content
2. Sử dụng AI để tối ưu nội dung
3. Chọn CapCut template
4. Xuất dự án hoàn chỉnh

### 3. Quản Lý Bản Quyền
1. Theo dõi thời gian trial
2. Thanh toán kích hoạt bản quyền
3. Quản lý nhiều thiết bị

## Công Nghệ Sử Dụng
- **Frontend**: PyQt5 với custom styling
- **Backend**: Python với Supabase client
- **Database**: PostgreSQL (via Supabase)
- **AI Integration**: OpenAI GPT models
- **Security**: bcrypt, SHA-256, OTP verification
- **Payment**: SePay API integration

