**File test nhanh và các chức năng ẩn và lưu ý


** Khởi động app:
- App checkcache **đăng nhập/trial
- Sau đó tiếp tục check 10 giây **block/đăng nhập/ver/máy/trial

** Đăng ký thường:
- Nhập form> trang xác thực otp>đợi otp
- cập nhật bảng **user**> để trống **trial_start, trial_minutes
- không cập nhật bảng **device** để không bị rác
- nhập thành công>icon user chuyển
- bảng **user**:cập nhật **trial_start, trial_minutes
- bảng **devices**:cập nhật **active_user_id,account_register_count
- check **máy/ver/trial**>luôn ưu tiên hiển thị **máy>ver>trial** nếu có cả 3> lưu đăng nhập
- thông báo đạt giới hạn đăng ký tài khoản nếu có
Trường hợp khác:
- trang otp> ấn **quay lại/tắt** otp dialog>**xoá acc pending
- Chỉ khi đăng ký thành công thì mới tăng đếm acc đăng ký trên máy

** Đăng nhập thường:
- nhập form>icon user chuyển
- bảng **user**:cập nhật **trial_minutes
- bảng **devices**:cập nhật **active_user_id
- check **block/máy/ver/trial**>luôn ưu tiên hiển thị **block/máy/ver/trial** nếu có cả 3> lưu đăng nhập
- khi **đổi ip/login máy khác/hết đăng nhập** thì app đăng xuất, cần đăng nhập lại

** Đăng nhập gg:
- nhập form>icon user chuyển
- bảng **user**:cập nhật **trial_minutes(thời gian còn lại)
- bảng **devices**:cập nhật **active_user_id
- check **block/máy/ver/trial**>luôn ưu tiên hiển thị **block/máy/ver/trial** nếu có cả 3> lưu đăng nhập
- khi **đổi ip/login máy khác/hết đăng nhập** thì app đăng xuất, cần đăng nhập lại

** Đăng ký gg:
- Click tiếp tục với gg>chọn gmail>nhập **sđt/mk**>icon user chuyển
- bảng **user**: cập nhật **trial_start, trial_minutes
- bảng **devices**: cập nhật **active_user_id,account_register_count
- check **máy/ver/trial**>luôn ưu tiên hiển thị **máy/ver/trial** nếu có cả 3> lưu đăng nhập
- thông báo đạt giới hạn đăng ký tài khoản nếu có

** Giới hạn đăng ký tài khoản trên 1 máy:
Set số tài khoản đăng ký trên 1 máy trong bảng autotrans_config

** Tiến trình app check block/login/máy/ver/trial:
- **Khi khởi động** app **không checktime** ngay lập tức mà **checkcache**
- Khởi động app **checkcache** để kiểm tra trạng thái **login**
tuy nhiên check time 10 giây vẫn chạy liên tục sau **checkcache**
- App **buộc login** để sử dụng
-> **Khi đăng nhập**:
- App check định kỳ 10 giây **block/login/máy/ver/trial**(ưu tiên theo thứ tự)
- Trang **thông tin acc bật** app **không check trial**(vì đã thấy thông tin trial)
- Khi **thanh toán** và **đăng ký** app sẽ **dừng hoàn toàn checktime** để ưu tiên thanh toán, đăng ký
- Khi **dịch** app sẽ **dừng hoàn toàn checktime** để ưu tiên tính năng dịch

- Tắt trang **login** tắt app
- Tắt thông báo **máy** tắt app
- Tắt thông báo **ver** sau **24h sẽ check ver tiếp
- Tắt thông báo **trial** hiển thị lại sau 10 giây
- Check trial kể cả khi đã hết **trial** để gia hạn từ xa real-time: 
Thay đổi **start-trial** trong bảng user là được

**Tính năng Dịch:
- **Dừng** khi có **Dialog/thông báo/cảnh báo** xuất hiện
- **Vô hiệu hoá** khi **Chưa login**
- **check login** cache trước khi dịch

**Auth diolog bật/tắt:
- 




** Đăng nhập máy mới:
- Cập nhật device mới, từ đây mọi dữ liệu cập nhật và sử dụng trên máy mới, máy cũ out
- Máy cũ out, nếu đang dùng sẽ có thêm thông báo, tắt thông báo sẽ tắt app, tương đương đăng xuất

** Thanh toán:
- Tắt mọi tiến trình khác chỉ luồng thanh toán hoạt động

** Điều khiển từ xa real-time:
- App real time các thống số **config/trial** để khi có thay đổi database real-time
- Đồng bộ hiển thị database và ui để thay đổi từ xa real-time
- Thay đổi **trial_start** bảng **user** để tăng giảm thời gian dùng thử real-time

** Tự động đăng xuất tài khoản
- Hết thời gian (trial/pro/auto-logout)
- Đổi thiết bị (hardware/IP/device conflict)
- Tài khoản có vấn đề (suspend/delete/invalid)
- Mạng/server lỗi (connection/timeout/server down)
- Hành động: App "đóng băng" → Dialog bắt login → Phải đăng nhập lại → App hoạt động bình thường

** App GIỮ lưu đăng nhập khi:
- App crash/force close - Registry không bị xóa
- Payment process - Monitoring pause nhưng giữ token
- Network temporary issues - Chỉ retry, không clear token
- Trial expired dialog - Chỉ show dialog, không logout

** App MẤT lưu đăng nhập khi:
- Device/IP thay đổi - Security logout
- Auto-logout timeout - Quá 30 ngày không login
- New device conflict - Bảo mật multi-device
- Manual logout - User chủ động đăng xuất
- Account status invalid - Tài khoản bị suspend/delete

** Kinh nghiệm triển khai app:
- Nên dùng flag nếu cần nó sẽ tối ưu hơn

**Lưu ý:
- Cửa sổ nên để rộng hơn để size font tăng
- biến trial_minutes trong bảng user là biến giúp kiểm tra nhanh,
- thực chất thì trial_start mới là nơi quan trọng nhất lưu trữ thời gian dùng thử bắt đầu.