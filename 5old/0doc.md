# 🌐 AUTOTRANS APP - MA TRẬN TÍNH NĂNG TOÀN DIỆN

## 🎯 MỤC TIÊU FILE NÀY

**Đây là "bản đồ tổng thể" của AutoTrans App - hiểu cách các tính năng liên kết và tương tác với nhau.**

AutoTrans là ứng dụng dịch thuật tự động với hệ sinh thái xác thực, thanh toán, và công cụ dịch thuật hoàn chỉnh. Không phải tập hợp các tính năng độc lập, mà là hệ thống liên kết chặt chẽ với quy tắc kinh doanh phức tạp. File này mô tả ma trận tương quan để tránh thiếu sót chức năng và trải nghiệm người dùng.

## 🚀 HÀNH TRÌNH NGƯỜI DÙNG - AUTOTRANS

### 📋 Tổng quan chu trình người dùng

**Hành trình người dùng AutoTrans:**
`Khởi động ứng dụng → Xác thực (Đăng nhập/Đăng ký/Google) → Sử dụng dịch thuật → Quản lý tài khoản → Thanh toán (nếu cần)`

**Mỗi bước liên quan đến nhiều tính năng:**
- **Khởi động:** Dấu vân tay phần cứng + Xác thực phiên thiết bị + Tự động đăng nhập + Kiểm tra phiên bản + Quản lý sau xác thực
- **Xác thực:** Email/Mật khẩu + Xác thực OTP + Google OAuth + Đăng ký thiết bị + Hệ thống chống lạm dụng (tối đa 3 tài khoản/thiết bị)
- **Dịch thuật:** API Google Translate + Theo dõi clipboard + Phím tắt toàn cục + Xử lý văn bản + Cửa sổ popup
- **Quản lý:** Thông tin tài khoản + Đổi mật khẩu + Quản lý thiết bị + Theo dõi thời gian dùng thử + Trạng thái biểu tượng
- **Thanh toán:** Tích hợp SePay + Tạo mã QR + Xác thực thanh toán + Nâng cấp tài khoản + Ghi log giao dịch

### 🔗 MA TRẬN TƯƠNG QUAN TÍNH NĂNG

**Dấu vân tay phần cứng ↔ Quản lý thiết bị ↔ Hệ thống chống lạm dụng:**
- Dấu vân tay phần cứng (CPU + Bo mạch chủ + MAC + Windows ID) tạo danh tính thiết bị duy nhất
- Mỗi thiết bị giới hạn tối đa 3 tài khoản để chống đăng ký spam
- Xác thực phiên thiết bị kiểm tra IP + dấu vân tay phần cứng + mối quan hệ người dùng
- Hệ thống tự động đăng xuất dựa trên phiên thiết bị và chính sách thời gian

**AuthenticationService ↔ SupabaseClient ↔ Kiến trúc hybrid:**
- AuthenticationService xử lý validation và core authentication logic
- SupabaseClient xử lý database operations và complex integrations
- Hybrid approach: Core methods (login/register) moved hoàn toàn, OTP/Password methods dùng delegation
- Clean separation of concerns với preserved functionality

**Hệ thống xác thực ↔ OTP ↔ Tích hợp email:**
- Đăng ký thường: Email → Xác thực OTP → Kích hoạt tài khoản → Bắt đầu dùng thử
- Google OAuth: Đăng nhập Google → Tạo/liên kết tài khoản → Đăng ký thiết bị → Bắt đầu dùng thử
- Đặt lại mật khẩu: Email → OTP → Mật khẩu mới → Cập nhật phiên thiết bị
- Hệ thống email với SMTP client và cơ chế ngăn chặn crash

**Hệ thống dùng thử ↔ Hệ thống thanh toán ↔ Quản lý tài khoản:**
- Theo dõi thời gian dùng thử với giám sát thời gian thực (mặc định 24h)
- Tích hợp SePay cho xử lý thanh toán với tạo mã QR
- Nâng cấp tài khoản từ dùng thử → pro với ghi log giao dịch
- Xác thực thanh toán với webhook và API polling

**Quản lý sau xác thực ↔ Bộ đếm thống nhất ↔ Hoạt động nền:**
- Hoạt động sau xác thực tập trung cho tất cả loại xác thực
- Bộ đếm thống nhất (khoảng 10s) cho kiểm tra phiên bản, xác thực thiết bị, giám sát dùng thử
- Pipeline nền với dọn dẹp nhẹ nhàng và quản lý bộ đếm
- Điều khiển chế độ thanh toán để tạm dừng/tiếp tục giám sát trong quá trình thanh toán

**Hệ thống nhắc đăng nhập ↔ Quản lý dialog ↔ Kiểm soát system tray:**
- Timer-based login reminder mỗi 10 giây cho user chưa đăng nhập với priority cao nhất
- Smart duplicate dialog prevention - giữ nguyên dialog đang mở thay vì đóng/mở lại
- Login-based system tray access control - chỉ hide to tray khi đã login, tắt app khi chưa login
- System tray exit functionality với dedicated method để đảm bảo app tắt hoàn toàn

**Hệ thống UI/UX ↔ Quản lý giao diện ↔ Quản lý biểu tượng:**
- Chuyển đổi giao diện (sáng/tối) với màu chuẩn #e8e8e8
- Trạng thái biểu tượng phản ánh trạng thái xác thực và dùng thử
- Hệ thống thông báo với thiết kế nhỏ gọn (300x150px)
- Tích hợp khay hệ thống với menu ngữ cảnh và chức năng khôi phục

## 🎮 CÁC TÌNH HUỐNG KINH DOANH CỐT LÕI

### 🔄 Tình huống 1: Đăng ký người dùng lần đầu (Thường)
**Luồng:** `Đăng ký Email/Mật khẩu → Xác thực OTP → Đăng ký thiết bị → Kích hoạt dùng thử → Pipeline quản lý sau xác thực`
**Tính năng liên quan:** Quản lý xác thực + Quản lý OTP + Quản lý thiết bị + SupabaseClient + Quản lý sau xác thực + Gửi email
**Kết quả:** Tài khoản người dùng được tạo với trạng thái "dùng thử", dấu vân tay thiết bị được lưu, kích hoạt dùng thử 24h, bắt đầu bộ đếm thống nhất

### 🔄 Tình huống 2: Đăng ký Google OAuth
**Luồng:** `Google OAuth → Tạo tài khoản → Xác thực OTP → Đăng ký thiết bị → Kích hoạt dùng thử`
**Tính năng liên quan:** Tích hợp Google OAuth + Tạo tài khoản + Liên kết thiết bị + Hệ thống dùng thử + Quản lý sau xác thực
**Kết quả:** Tài khoản Google được liên kết, thiết bị được đăng ký, dùng thử được kích hoạt, trải nghiệm người dùng mượt mà

### 🔄 Tình huống 3: Đăng nhập người dùng hiện có (Phiên thiết bị hợp lệ)
**Luồng:** `Đăng nhập Email/Mật khẩu → Xác thực phiên thiết bị → Tự động đăng nhập thành công → Tiếp tục quản lý sau xác thực`
**Tính năng liên quan:** Xác thực phiên thiết bị + Kiểm tra IP + Dấu vân tay phần cứng + Chính sách tự động đăng xuất
**Kết quả:** Trải nghiệm đăng nhập mượt mà, phiên thiết bị được cập nhật, tiếp tục giám sát nền

### 🔄 Tình huống 4: Phiên thiết bị hết hạn/Không hợp lệ
**Luồng:** `Xác thực phiên thất bại → Tự động đăng xuất → Hộp thoại xác thực bắt buộc → Yêu cầu xác thực lại`
**Tính năng liên quan:** Giám sát phiên thiết bị + Hệ thống tự động đăng xuất + Xác thực bắt buộc + Dọn dẹp phiên
**Kết quả:** Người dùng bị buộc xác thực lại, phiên thiết bị được làm mới, bảo mật được duy trì

### 🔄 Tình huống 5: Hết hạn dùng thử → Luồng thanh toán
**Luồng:** `Phát hiện hết hạn dùng thử → Hộp thoại thanh toán → Tạo QR SePay → Xác thực thanh toán → Nâng cấp tài khoản`
**Tính năng liên quan:** Giám sát dùng thử + Tích hợp SePay + Tạo mã QR + Xác thực thanh toán + Nâng cấp tài khoản
**Kết quả:** Người dùng được nâng cấp lên tài khoản Pro, thanh toán được ghi nhận, cấp quyền truy cập đầy đủ tính năng

### 🔄 Tình huống 6: Thực thi giới hạn thiết bị (Chống lạm dụng)
**Luồng:** `Thử đăng ký → Kiểm tra thiết bị → Xác thực số lượng tài khoản → Chặn/Cho phép đăng ký`
**Tính năng liên quan:** Dấu vân tay thiết bị + Xác thực giới hạn tài khoản + Hệ thống chống lạm dụng (tối đa 3 tài khoản)
**Kết quả:** Thực thi tối đa 3 tài khoản mỗi thiết bị, ngăn chặn đăng ký spam, thông báo lỗi rõ ràng

## ⚙️ ĐIỂM TÍCH HỢP KỸ THUẬT

### 🔗 Các thành phần kiến trúc cốt lõi
**SupabaseClient:** Hoạt động cơ sở dữ liệu trung tâm + xác thực + quản lý cấu hình
**PostAuthManager:** Pipeline sau xác thực thống nhất với quản lý bộ đếm và dọn dẹp nhẹ nhàng
**AuthManager:** Xác thực email/mật khẩu với tích hợp OTP
**DeviceManager:** Dấu vân tay phần cứng + quản lý phiên thiết bị + thực thi chống lạm dụng
**OTPManager:** Tạo OTP email + xác thực + logic gửi lại với giới hạn tần suất

### 🔗 Tích hợp luồng xác thực
**AuthDialog:** Container UI đa form (đăng nhập, đăng ký, quên mật khẩu, xác thực, tài khoản, thanh toán)
**MainWindow:** Quản lý trạng thái ứng dụng + trạng thái biểu tượng + tích hợp khay hệ thống
**IconManager:** Chuyển đổi biểu tượng theo giao diện phản ánh trạng thái xác thực và dùng thử
**ThemeManager:** Chuyển đổi giao diện sáng/tối với màu chuẩn #e8e8e8

### 🔗 Tích hợp lược đồ cơ sở dữ liệu
**autotrans_users:** Tài khoản người dùng với trạng thái dùng thử/pro, trường OTP, mối quan hệ thiết bị
**autotrans_devices:** Dấu vân tay thiết bị với active_user_id, account_register_count, thông tin phiên
**autotrans_payments:** Giao dịch thanh toán với tích hợp SePay
**app_config:** Cấu hình ứng dụng với kiểm soát phiên bản, cài đặt tự động đăng xuất
**sepay_config:** Cấu hình cổng thanh toán với API tokens và chi tiết ngân hàng

### 🔗 Tích hợp hệ thống thanh toán
**SePay API:** Xác thực thanh toán thời gian thực với polling giao dịch
**Tạo mã QR:** Mã QR thanh toán động với mã hóa số tiền và nội dung
**Giám sát thanh toán:** Xác thực thanh toán nền với hỗ trợ webhook
**Nâng cấp tài khoản:** Chuyển đổi mượt mà từ dùng thử → pro với ghi log giao dịch

### 🔗 Tích hợp công cụ dịch thuật
**Google Translate API:** Dịch văn bản với phân đoạn cho văn bản lớn
**Giám sát clipboard:** Phát hiện clipboard thời gian thực với tự động dịch
**Phím tắt toàn cục:** Phím nóng toàn hệ thống cho kích hoạt dịch thuật
**Cửa sổ popup:** Hiển thị kết quả dịch với kiểu dáng theo giao diện
**Xử lý văn bản:** Phát hiện nội dung thông minh (URLs, code, numbers) để tối ưu chi phí dịch thuật

## 🎯 MA TRẬN QUY TẮC KINH DOANH

### 📋 Quy tắc hệ thống chống lạm dụng
- **Tối đa 3 tài khoản mỗi thiết bị** (có thể cấu hình qua app_config)
- **Dấu vân tay phần cứng = CPU + Bo mạch chủ + MAC + Windows ID** (danh tính thiết bị duy nhất)
- **Trường account_register_count** theo dõi số lượng tài khoản trên mỗi thiết bị
- **Xác thực phiên thiết bị** với IP + dấu vân tay phần cứng + mối quan hệ người dùng
- **Chính sách tự động đăng xuất** dựa trên quy tắc thời gian (có thể cấu hình auto_logout_days)

### 📋 Quy tắc hệ thống dùng thử
- **24 giờ thời gian dùng thử mỗi tài khoản** (có thể cấu hình qua trial_minutes_default)
- **Giám sát dùng thử thời gian thực** với bộ đếm thống nhất (khoảng 10s)
- **Tính toán dùng thử** dựa trên timestamp trial_start với theo dõi giây chính xác
- **Hết hạn dùng thử** kích hoạt hộp thoại thanh toán với tích hợp SePay
- **Nâng cấp tài khoản** từ dùng thử → pro với ghi log giao dịch

### 📋 Quy tắc xác thực và bảo mật
- **Xác thực OTP** cho đăng ký với tích hợp email
- **Hỗ trợ Google OAuth** với liên kết tài khoản
- **Đặt lại mật khẩu** với xác thực dựa trên OTP
- **Lưu trữ phiên thiết bị** với Registry storage (Windows)
- **Quản lý token** với xác thực hết hạn và cơ chế làm mới
- **Xác thực bắt buộc** khi phiên thiết bị không hợp lệ

### 📋 Quy tắc thanh toán và đăng ký
- **Tích hợp SePay** với xác thực thanh toán thời gian thực
- **Tạo mã QR** với số tiền và nội dung động
- **Giám sát thanh toán** với polling nền và hỗ trợ webhook
- **Ghi log giao dịch** trong bảng autotrans_payments
- **Nâng cấp tài khoản** mượt mà từ trạng thái dùng thử → pro
- **Xác thực thanh toán** với logic thử lại và xử lý lỗi

### 📋 Quy tắc UI/UX và trải nghiệm người dùng
- **Trạng thái biểu tượng** phản ánh trạng thái xác thực + dùng thử (xanh = hoạt động, xám = không hoạt động)
- **Quản lý giao diện** với chuyển đổi sáng/tối và chuẩn #e8e8e8
- **Hệ thống thông báo** với thiết kế nhỏ gọn (300x150px)
- **Tích hợp khay hệ thống** với menu ngữ cảnh và chức năng khôi phục
- **Xử lý lỗi nhẹ nhàng** với thông báo rõ ràng và tùy chọn khôi phục
- **Hoạt động im lặng** với chuyển đổi vô hình và trải nghiệm người dùng mượt mà

## 🔍 DANH SÁCH KIỂM TRA XÁC THỰC

### ✅ Luồng xác thực đầu cuối đến cuối
**Đăng ký thường:** Email/mật khẩu → xác thực OTP → đăng ký thiết bị → kích hoạt dùng thử → biểu tượng xanh
**Đăng ký Google OAuth:** Đăng nhập Google → tạo tài khoản → xác thực OTP → liên kết thiết bị → kích hoạt dùng thử
**Đăng nhập người dùng hiện có:** Email/mật khẩu → xác thực phiên thiết bị → tự động đăng nhập → tiếp tục giám sát nền
**Hết hạn phiên thiết bị:** Xác thực phiên thất bại → tự động đăng xuất → xác thực bắt buộc → xác thực lại
**Đặt lại mật khẩu:** Quên mật khẩu → OTP email → mật khẩu mới → cập nhật phiên thiết bị

### ✅ Luồng thanh toán và đăng ký
**Hết hạn dùng thử:** Giám sát dùng thử → phát hiện hết hạn → hộp thoại thanh toán → QR SePay → xác thực thanh toán → nâng cấp tài khoản
**Xác thực thanh toán:** Tạo QR → người dùng thanh toán → polling API SePay → xác nhận giao dịch → cập nhật trạng thái tài khoản
**Nâng cấp tài khoản:** Chuyển đổi dùng thử → Pro với ghi log giao dịch và mở khóa tính năng

### ✅ Xác thực chống lạm dụng và bảo mật
**Thực thi giới hạn thiết bị:** Thử đăng ký → kiểm tra thiết bị → xác thực số lượng tài khoản → quyết định chặn/cho phép
**Dấu vân tay phần cứng:** CPU + Bo mạch chủ + MAC + Windows ID → danh tính thiết bị duy nhất → chống giả mạo
**Bảo mật phiên:** Xác thực IP + dấu vân tay thiết bị + chính sách tự động đăng xuất → quản lý phiên an toàn

### ✅ Điểm tích hợp kỹ thuật
**Pipeline quản lý sau xác thực:** Xác thực thành công → hoạt động nền → kiểm tra phiên bản → giám sát dùng thử → bộ đếm runtime
**Tính nhất quán cơ sở dữ liệu:** Tạo người dùng → đăng ký thiết bị → kích hoạt dùng thử → ghi log thanh toán → cập nhật trạng thái
**Quản lý trạng thái UI:** Trạng thái xác thực → trạng thái biểu tượng → áp dụng giao diện → hiển thị thông báo
**Xử lý lỗi:** Lỗi mạng → cơ chế thử lại → giảm chất lượng nhẹ nhàng → phản hồi người dùng

### ✅ Trường hợp đặc biệt và tình huống lỗi
**Mất kết nối mạng trong quá trình đăng ký/thanh toán**
**Thay đổi phần cứng ảnh hưởng đến dấu vân tay thiết bị**
**Nhiều người dùng thử đăng ký đồng thời**
**Độ trễ xác thực thanh toán và xử lý timeout**
**Xung đột phiên thiết bị và giải quyết**
**Độ chính xác tính toán thời gian dùng thử qua múi giờ**

## 🎨 TÍNH NĂNG UI/UX ENHANCEMENT

### 📋 Info Button & About Dialog Integration

**Tính năng mới:** Nút thông tin trong thanh tiêu đề tùy chỉnh cho phép truy cập thông tin ứng dụng

**Tương tác với hệ thống hiện có:**
- **Title Bar System ↔ Info Button:** Tích hợp vào custom title bar với styling nhất quán
- **AuthDialog Ecosystem ↔ About Dialog:** Mở rộng AuthDialog với FormState::ABOUT thay vì tạo dialog riêng
- **Theme Management ↔ About UI:** Đồng bộ hoàn toàn với ThemeManager cho consistent appearance
- **Resource Management ↔ Icon System:** info-32x32.png được quản lý trong resources.qrc và CMakeLists.txt

**Luồng tương tác người dùng:**
`Click Info Button → AuthDialog mở với About form → Hiển thị app info → Close dialog → Quay về main window`

**Điểm tích hợp kỹ thuật:**
- **UI Integration:** info button trong ui/mainwindow.ui với hover effects và mouse event handling
- **Dialog Extension:** FormState::ABOUT + setupAboutForm() + dynamic stackedWidget switching
- **Public API:** switchToAboutInfo() public method cho external access từ MainWindow
- **Build System:** ui/auth_about.ui integration trong CMakeLists.txt và resource management

**Trải nghiệm người dùng:**
- **Easy Access:** Single click từ title bar để xem app information
- **Consistent Design:** Giống hệt styling của auth dialogs khác
- **Professional Appearance:** Modal dialog với proper cleanup và button state management
- **Theme Responsive:** Tự động adapt theo light/dark theme settings

## 🎨 UI PERFORMANCE & STYLING SYSTEM

### 🚀 Responsive Font System (Phase 4)

**Hành trình responsive design:**
`Font metrics calculation → Dynamic sizing → DPI awareness → System font integration`

**Điểm tích hợp kỹ thuật:**
- **Font Metrics:** QFontMetrics calculation với getSystemFont() cho accurate measurements
- **Dynamic Heights:** getResponsiveButtonHeight() (font * 1.8), getResponsiveInputHeight() (font * 1.5)
- **Proportional Spacing:** getResponsiveMargin(), getResponsivePadding() based on font height
- **DPI Support:** Automatic scaling cho high-resolution screens và different monitor setups

**Trải nghiệm người dùng:**
- **Accessibility:** App scales với system font size changes cho visual impairment users
- **Professional:** Consistent proportions across different screen resolutions
- **Modern:** Enterprise-ready appearance với proper scaling behavior

### ⚡ Performance Optimization System (Phase 5)

**Hành trình optimization:**
`Batch operations → CSS optimization → Memory management → Performance monitoring`

**Điểm tích hợp kỹ thuật:**
- **Batch Theme Application:** batchApplyTheme() với setUpdatesEnabled(false) during changes
- **CSS Selector Optimization:** Simple class selectors (.form-button) thay vì complex :not() chains
- **Memory Management:** clearStyleCache(), cleanupUnusedWidgets(), comprehensive cleanup
- **Single Repaint Cycle:** performOptimizedThemeUpdate() với minimal redraws

**Trải nghiệm người dùng:**
- **Faster Theme Switching:** Immediate response với no lag hay flicker
- **Smoother UI:** Optimized rendering pipeline cho better responsiveness
- **Stable Memory:** No memory leaks với proper resource management

### 🎯 Theme Toggle Enhancement

**Hành trình theme switching:**
`Direct toggle button → Dynamic icon switching → Immediate theme change → Icon update`

**Điểm tích hợp kỹ thuật:**
- **Toggle Logic:** toggleTheme() method thay vì dropdown menu complexity
- **Dynamic Icons:** Light/dark icons theo current theme với tooltip updates
- **No Auto Theme:** Simplified UX với chỉ light/dark options
- **Performance Optimized:** Immediate switching với optimized update cycle

**Trải nghiệm người dùng:**
- **Intuitive:** Click = toggle, no menu navigation required
- **Visual Feedback:** Icon shows current state và next action
- **Modern UX:** Follows contemporary toggle button patterns

### 🔧 LearnKeyboardDialog Enhancement

**Hành trình dialog improvement:**
`Real rounded corners → Professional styling → Drag functionality → Clean layout`

**Điểm tích hợp kỹ thuật:**
- **Windows API Corners:** DwmSetWindowAttribute cho real system-level rounded corners
- **Transparent Mouse Events:** Qt::WA_TransparentForMouseEvents cho drag functionality
- **Two-line Layout:** "Hãy nhấn phím" (16px) + "Fn" (50px, accent color)
- **Link Button Styling:** Underline hover without color change

**Trải nghiệm người dùng:**
- **Professional Appearance:** Real rounded corners không bị mất khi interact
- **Better Usability:** Drag từ anywhere trong dialog
- **Clear Hierarchy:** Large Fn text với accent color highlighting
- **Simplified Interface:** Removed skip functionality cho focused UX

### 🎨 Centralized Color Management

**Hành trình color unification:**
`Hardcoded colors → ThemeManager centralization → Single source of truth → Automatic theme sync`

**Điểm tích hợp kỹ thuật:**
- **Color Methods:** getPrimaryButtonColor(), getAccentButtonColor(), getSuccessButtonColor()
- **Dialog Integration:** NotificationDialog, AuthDialog, PopupWindow unified colors
- **Theme Responsive:** Colors automatically update với theme changes
- **Maintenance Easy:** Single location cho all color definitions

**Trải nghiệm người dùng:**
- **Consistent Branding:** Uniform colors across all dialogs và UI elements
- **Professional Look:** No scattered color variations
- **Theme Integration:** Colors properly follow light/dark theme switching

## 🧹 DIALOG CONSISTENCY & SIMPLIFICATION SYSTEM

### 🔧 LearnKeyboardDialog Simplification

**Hành trình UI simplification:**
`Skip button removal → Single button layout → Clean interface → Focused UX`

**Điểm tích hợp kỹ thuật:**
- **UI Layout Cleanup:** Cancel button spans full width với colspan="2"
- **Code Removal:** Complete skip functionality removal - methods, includes, declarations
- **Styling Consistency:** Link-style button với underline hover
- **Interface Focus:** Single action choice - learn hoặc cancel

**Trải nghiệm người dùng:**
- **Simplified Decision:** Chỉ có 2 choices - học phím hoặc hủy
- **Reduced Confusion:** Không còn skip option gây ambiguity
- **Clean Interface:** Single centered button với professional appearance
- **Focused Learning:** User concentrate on learning thay vì skip options

### 🔄 PopupWindow Rounded Corners System

**Hành trình dialog consistency:**
`Windows API integration → CSS fallback → Resize preservation → Reuse fix`

**Điểm tích hợp kỹ thuật:**
- **Windows API:** DwmSetWindowAttribute với DWMWCP_ROUND preference
- **CSS Fallback:** border-radius: 8px backup cho compatibility
- **Functionality Preservation:** 4-edge + 4-corner resize maintained
- **Reuse Fix:** showEvent() re-application cho persistent rounded corners

**Trải nghiệm người dùng:**
- **Visual Consistency:** PopupWindow matches LearnKeyboardDialog appearance
- **Professional Look:** Real system-level rounded corners
- **Full Functionality:** Resize, drag, auto-scroll preserved
- **Reliable Behavior:** Rounded corners persist across show/hide cycles

### 📊 Resize System Analysis & Optimization

**Hành trình complexity assessment:**
`Current system evaluation → Alternative research → Complexity justification → Optimization recommendations`

**Điểm tích hợp kỹ thuật:**
- **Professional Implementation:** ~150 lines cho full 4-edge+4-corner+auto-scroll
- **Windows Native Integration:** WM_NCHITTEST handling cho native behavior
- **DPI Awareness:** Cross-screen drag support với proper scaling
- **Performance Optimization:** Efficient hit testing với minimal overhead

**Trải nghiệm người dùng:**
- **Enterprise-Grade Resize:** Professional Windows application behavior
- **Full Flexibility:** Resize từ any edge hoặc corner
- **Smooth Performance:** No lag hay glitches during resize operations
- **Content Adaptation:** Auto-scroll cho long content với proper constraints

## 🎯 LOGIN DIALOG EXPERIENCE OPTIMIZATION

### 📋 Conditional Dialog Title System

**Hành trình context-aware messaging:**
`Dialog trigger detection → Context classification → Appropriate title display → User understanding improvement`

**Điểm tích hợp kỹ thuật:**
- **LoginContext Enum:** MANUAL, REMINDER, MANDATORY classification
- **Dynamic Title Setting:** Context-based window title updates
- **Trigger Source Tracking:** Accurate context detection từ different entry points
- **Logout Reset Logic:** Manual context restoration sau logout actions

**Trải nghiệm người dùng:**
- **Clear Communication:** User hiểu rõ dialog purpose từ title
- **Context Appropriate:** Manual login → "Đăng nhập", Reminders → "Đăng nhập để sử dụng"
- **Consistent Behavior:** Logout resets về manual context cho clarity
- **Reduced Confusion:** No generic titles, always contextual messaging

## 💾 ACCOUNT INFO CACHE SYSTEM

### 📋 Immediate Display với Background Verification

**Hành trình cache-first approach:**
`Timer 10s cache updates → Immediate cached display → Background database verification → Smooth updates nếu có changes`

**Điểm tích hợp kỹ thuật:**
- **Timer Integration:** Cache updates từ existing 10s monitoring system
- **Immediate Display:** Account status và trial time hiển thị ngay từ cache
- **Background Sync:** Database queries vẫn chạy để verify accuracy
- **Smart Expiry Logic:** Trial expiry calculation từ cached timestamps

**Trải nghiệm người dùng:**
- **No Loading States:** Account Info mở ngay với cached data
- **Real-time Accuracy:** Background verification đảm bảo data freshness
- **Correct Status Display:** "Hết dùng thử" khi trial expired thay vì "Dùng thử 0s"
- **Performance Improvement:** Instant feedback thay vì 1-2s loading

## 🏆 PRO LIFETIME ACTIVATION SYSTEM

### 📋 Simplified Business Model Implementation

**Hành trình lifetime activation:**
`PRO purchase → Permanent activation → No expiry tracking → Simplified account management`

**Điểm tích hợp kỹ thuật:**
- **Expiry Logic Removal:** Xóa bỏ PRO expiry checking mechanisms
- **Database Optimization:** Loại bỏ pro_end_time dependencies
- **Simplified Monitoring:** PRO accounts không cần expiry monitoring
- **Clean Architecture:** Reduced complexity trong account status logic

**Trải nghiệm người dùng:**
- **Lifetime Value:** PRO purchase = permanent access
- **No Subscription Anxiety:** Không lo lắng về renewal dates
- **Simplified Account Status:** Clear "PRO" status without expiry information
- **Reduced Complexity:** Easier understanding của account benefits
