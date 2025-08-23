# Sở Thích Cá Nhân - Hướng Dẫn Cho AI Agent

## 🆕 WPF APP PREFERENCES - 2024-12-19

### Translation Popup Management
- **Single popup instance**: Chỉ hiển thị 1 popup tại một thời điểm, auto-close popup cũ khi có translation mới
- **Smart routing display**: Hiển thị "en → vi (confidence: 0.85)" trong popup title để user hiểu logic
- **Auto-close timing**: 10 seconds auto-close với visual countdown, user có thể extend bằng hover
- **Popup positioning**: Luôn hiển thị ở giữa màn hình, không theo cursor position

### Fn Key Behavior
- **Pure Fn display**: Khi nhấn Fn key alone, chỉ hiển thị "Fn" trong shortcut textbox, ignore system artifacts
- **VK code isolation**: Detect learned Fn VK code (VK:255) và isolate hoàn toàn khỏi system-generated keys
- **Cross-brand compatibility**: Support different laptop brands với different Fn VK codes
- **Debug visibility**: Show VK codes trong debug output để troubleshoot Fn key issues

### Auto Translation Preferences
- **Pure text only**: Chỉ auto-translate pure text, filter out URLs, file paths, emails, pure numbers
- **Clipboard monitoring**: Real-time monitoring với debouncing, avoid duplicate processing
- **Smart filtering**: Intelligent content detection để avoid translating non-language content
- **Mode switching**: Clear visual indication giữa Auto mode và Manual mode trong status bar

### Encoding & Character Handling
- **Unicode priority**: Luôn ưu tiên UnicodeText format, fallback to regular Text với UTF-8 conversion
- **Character integrity**: Unicode normalization (FormC) cho both input và output để prevent corruption
- **Font consistency**: Không character corruption khi dịch Vietnamese ↔ English
- **API encoding**: Proper UTF-8 handling trong Google Translate API calls

### Smart Language Detection
- **Multi-method detection**: Character ranges + common words + statistical analysis cho accuracy
- **Confidence display**: Show detection confidence trong UI để user hiểu reliability
- **Intelligent routing**: Auto-route EN→VI, VI→EN, Other→EN based on detected language
- **11 language support**: EN, VI, ZH, JA, KO, FR, DE, ES, RU, AR, TH với proper detection patterns

## UI/UX - Giao Diện & Trải Nghiệm

### Màu Sắc
- **Light theme**: Dùng #e8e8e8 thay vì trắng (#ffffff) - ít chói, dễ chịu cho mắt
  - **Yêu cầu user**: Muốn light theme background là #e8e8e8 thay vì white
- **Consistency tuyệt đối**: Tất cả components phải cùng màu, không chấp nhận sai lệch
- **Popup/Dialog**: Phải match chính xác màu nền MainWindow, không darker/lighter variants
- **Theme sync**: ValidationFeedbackPopup, CopyFeedbackPopup phải đồng bộ hoàn toàn
- **Status color coding**: Subscription status cần màu phân biệt rõ ràng
  - **Yêu cầu user**: "Dùng thử" màu đỏ, "PRO" màu xanh để phân biệt subscription level
  - **Lý do**: Visual hierarchy, user hiểu ngay status level

### Typography
- **Font sync toàn cục**: Thay đổi font size → tất cả elements thay đổi (buttons, dialogs, UI components)
- **Đồng bộ hoàn toàn**: Font family, size, weight phải consistent across entire app
- **ValidationFeedbackPopup**: Phải sync với app font settings real-time
- **Global scaling**: Font size slider ảnh hưởng ALL text elements, không chỉ main content

### Dialog Titles & Context
- **Contextual titles**: Login dialog titles phải phản ánh đúng context
  - **Manual login**: "Đăng nhập" (ngắn gọn)
  - **Login reminder**: "Đăng nhập để sử dụng" (rõ ràng mục đích)
  - **Mandatory login**: "Đăng nhập để sử dụng" (thể hiện requirement)
- **Logout consistency**: Sau logout title chuyển về "Đăng nhập" (manual action)

### Layout & Positioning
- **Zero padding cho text**: Text chạm sát edges (top, left, right) để maximize content space
- **Popup theo cửa sổ**: Popup phải di chuyển theo MainWindow, không được "trôi nổi"
- **Minimalist clean**: Ít visual noise, professional appearance, thin borders
- **Title bar positioning**: Popup title bar ở bottom thay vì top
  - **Yêu cầu user**: Muốn popup title bar ở bottom thay vì top
- **Popup compact sizing**: Min height 20px cho text ngắn, max height 600px với scroll
  - **Yêu cầu user**: Min height 20px, max height 600px thay vì 800px để tiết kiệm space

## Interaction - Tương Tác

### Input Behavior
- **Cho phép nhập tự do**: QSpinBox wide range (1-9999), validate sau thay vì block typing
- **Click outside lose focus**: Click ra ngoài input → auto lose focus + apply changes
- **No validation spam**: Chỉ validate khi editingFinished, không trong valueChanged
- **Manual validation**: Prefer manual control over built-in blocking mechanisms
- **Lock mode với scroll**: Text locked phải giữ scroll functionality - lock selection nhưng vẫn scroll được
  - **Yêu cầu user**: Lock mode vẫn scroll được, chỉ disable text selection

### Feedback & Notifications
- **Visual feedback ngay lập tức**: Validation errors → popup thông báo professional
- **Temporary notifications**: 2-3 seconds display với fade animation, không cần user action
- **Animation smooth**: Fade in/out cho popups, không jarring transitions
- **Copy feedback**: "đã copy" popup 2 seconds, no title bar, clean styling
- **Popup positioning**: Hiển thị gần element trigger - copy feedback trên icon copy, validation feedback trên input
  - **Yêu cầu user**: Muốn popup thông báo gần với icon copy khi hiển thị
- **Unified popup system**: Prefer single popup class thay vì multiple duplicate classes
- **Popup notification borders**: Viền cam nhẹ (#ff9966) cho popup thông báo để nổi bật
  - **Yêu cầu user**: Muốn viền popup thông báo màu cam nhẹ
- **Không thích popup thông báo auth**: Thích feedback qua UI changes thay vì popup cho login/logout
- **Theme toggle preference**: Thích direct toggle button (light ↔ dark) thay vì dropdown menu với auto/light/dark options
  - **Yêu cầu user**: Bỏ chức năng auto theme, chỉ giữ 2 icon sáng/tối với toggle behavior
- **Dialog rounded corners**: Thích real Windows API rounded corners thay vì CSS fake border-radius
  - **Yêu cầu user**: Fix vấn đề bo góc dialog bị mất khi click, dùng Windows DWM API
- **Button styling consistency**: Thích nút có style giống nhau (login button style cho learn keyboard button)
  - **Yêu cầu user**: Learn keyboard button có style giống nút đăng nhập bao gồm chiều cao nhưng giữ nguyên chiều rộng
- **Link button hover**: Thích link buttons chỉ có gạch chân khi hover, không đổi màu
  - **Yêu cầu user**: Nút link khi hover không cần đổi màu, giữ nguyên khi hover có gạch chân
- **Dialog spacing**: Thích dialog có chiều cao đủ lớn cho comfortable spacing
  - **Yêu cầu user**: Tăng chiều cao dialog học phím thêm 40px, sau đó tăng thành 210px
- **Text layout preferences**: Thích text layout có hierarchy rõ ràng với size khác nhau
  - **Yêu cầu user**: "Hãy nhấn phím" size 16px, "Fn" size 50px màu cam, ngắt dòng riêng biệt
- **Drag functionality**: Thích dialog có thể drag từ bất kỳ đâu, không chỉ title bar
  - **Yêu cầu user**: Click vào text trong dialog vẫn có thể drag dialog được
- **Simplified UI**: Thích remove các chức năng không cần thiết để UI clean hơn
  - **Yêu cầu user**: Bỏ nút "Bỏ qua" và logic liên quan, chỉ giữ nút "Hủy"
- **Dialog consistency**: Thích tất cả dialogs có appearance consistent với nhau
  - **Yêu cầu user**: PopupWindow (dialog kết quả dịch) cần có rounded corners giống LearnKeyboardDialog
- **Real vs fake styling**: Thích Windows API real styling thay vì CSS fake styling
  - **Yêu cầu user**: Dùng Windows DwmSetWindowAttribute cho real rounded corners thay vì CSS border-radius
- **Functionality preservation**: Thích maintain existing functionality khi improve styling
  - **Yêu cầu user**: PopupWindow vẫn phải resize được 4 cạnh, 4 góc và auto-scroll khi add styling
- **Conditional implementation**: Thích safe implementation với fallback options
  - **Yêu cầu user**: Windows API + CSS fallback, showEvent() re-application cho dialog reuse
- **Circular hover effects**: Thích hover effects tròn cho icon buttons với subtle background
- **Consistent hover colors**: Hover effects cùng màu (xám nhạt) cho tất cả buttons, không phân biệt function
- **Hide + delayed delete pattern**: Thích dialog ẩn ngay lập tức khi click action, sau đó delete để tránh conflict
  - **Yêu cầu user**: Bỏ popup "đăng nhập thành công", "đăng ký thành công", "đăng xuất thành công"
  - **Lý do**: Popup làm gián đoạn workflow, UI changes đã đủ rõ ràng
- **Close button styling consistency**: Thích close button có styling giống các button khác trong notification dialogs
  - **Yêu cầu user**: Close button trong account blocked notification cần blue color (#0078d4) matching version update button
  - **Lý do**: UI consistency, professional appearance, matching button styles across dialogs
- **Silent error handling cho user cancellation**: Không hiển thị error khi user tự hủy OAuth flow
  - **Yêu cầu user**: Google OAuth "access_denied" không show error dialog, app im lặng quay về login
  - **Lý do**: User cancellation không phải lỗi thật sự, không cần bothering user với error message
- **Icon thay đổi thay vì màu sắc**: Thích dùng icon khác nhau để chỉ trạng thái
  - **Yêu cầu user**: Icon ☰ khi chưa login, 👤 khi đã login (thay vì đổi màu)
  - **Lý do**: Rõ ràng hơn, không phụ thuộc theme, user hiểu ngay ý nghĩa
- **Invisible operations**: Không muốn thấy quá trình clear fields, smooth transitions quan trọng hơn immediate feedback
  - **Yêu cầu user**: Password/OTP fields clearing phải hoàn toàn invisible - user không bao giờ thấy
  - **Lý do**: Smooth UX, không flickering, professional feel
- **Button focus management**: Nút đăng xuất không có keyboard focus, chỉ mouse click
  - **Yêu cầu user**: setFocusPolicy(Qt::NoFocus) cho nút đăng xuất và account info buttons
  - **Lý do**: Tránh accidental logout khi nhấn Enter
- **Enter key support**: Tất cả forms phải support Enter key để submit
  - **Yêu cầu user**: Google complete form cần Enter key support với setDefault(true)
  - **Lý do**: Standard UX expectation, faster workflow
- **Field focus restrictions**: Một số fields cần restrict focus để tránh confusion
  - **Yêu cầu user**: Email field trong Google complete form không được focus (setFocusPolicy(Qt::NoFocus))
  - **Lý do**: Email từ Google không thể edit, focus vào đó gây confusion
- **Password toggle interaction**: Thích click toggle thay vì press/hold cho password visibility
  - **Yêu cầu user**: Password toggle kiểu click bật/tắt với text thay đổi "Hiển thị mật khẩu" ↔ "Ẩn mật khẩu"
  - **Lý do**: Dễ dùng hơn trên mobile và desktop, không cần giữ chuột, UX mượt mà hơn

### Error Handling
- **FeedbackPopup style**: Theme sync + auto-hide
- **Non-intrusive**: Không block workflow, chỉ inform user
- **Auto-clamp values**: Invalid input → clamp về valid range + show feedback
- **Text selection**: Highlight toàn bộ invalid input, không partial selection
- **Dialog popup for errors**: Prefer dialog popup thay vì visual feedback cho OTP errors như 1old
  - **Yêu cầu user**: OTP error hiển thị dialog popup như 1old, không phải visual feedback
- **Seamless dialog flow**: Account info page nằm trong AuthDialog để tạo flow liền mạch từ đăng ký/đăng nhập/thông tin
  - **Yêu cầu user**: Trang thông tin tài khoản cần nằm trong cửa sổ auth để tạo cảm giác liền mạch
- **Specific error messages**: Prefer specific error messages cho từng step của flow thay vì generic errors
  - **Yêu cầu user**: Forgot password errors phải differentiate giữa email not found, OTP wrong, password update failed
  - **Lý do**: User hiểu rõ vấn đề ở đâu, biết cách fix, better UX

### OTP Experience
- **Smooth transition**: Bỏ dialog thông báo OTP để có smooth transition sang trang xác thực
  - **Yêu cầu user**: Không muốn dialog popup khi gửi OTP, chuyển trang trực tiếp
- **Auto-submit when complete**: Tự động verify khi nhập đủ 4 số, không cần Enter key
  - **Yêu cầu user**: Chỉ cần auto-submit khi đủ 4 số, bỏ Enter key submit (trùng chức năng)
- **Auto-save on focus lost**: Save form data khi rời khỏi ô nhập thay vì mỗi keystroke
  - **Yêu cầu user**: editingFinished thay vì textChanged để tránh spam logs
- **Clear state management**: OTP fields phải clear sau successful verification để prevent reuse
  - **Yêu cầu user**: Clear OTP inputs sau forgot password success để tránh confusion trong session tiếp theo
  - **Lý do**: Security best practice, clean UX, prevent accidental reuse

### Focus Management
- **Click outside behavior**: mousePressEvent detect click outside → trigger validation + lose focus
- **Auto-apply changes**: Không cần nhấn Enter, auto-apply khi lose focus
- **QKeySequenceEdit**: Cũng áp dụng click outside lose focus pattern

## Logic - Cách Tiếp Cận Technical

### Validation Approach
- **Separate validation logic**: onValueChanged (no validation) vs validateAndApply (validation)
- **Range handling**: Wide input range + manual validation thay vì restrictive built-in
- **Timing control**: editingFinished cho validation, valueChanged cho real-time updates
- **Manual triggering**: mousePressEvent manually trigger validation khi cần
- **Context-based validation**: Phân biệt validation theo context - login minimal for security, register detailed for guidance
  - **Yêu cầu user**: Login form chỉ check empty fields, Register form có đầy đủ validation để hướng dẫn user
  - **Lý do**: Login không leak system requirements (security), Register cần hướng dẫn user tạo account hợp lệ

### Architecture Philosophy
- **Single Source of Truth**: ThemeManager centralized, không duplicate logic
- **Simple over complex**: Khi có multiple approaches, chọn đơn giản nhất
- **Reference 1old**: Khi approach phức tạp, prefer proven working solutions
- **Modular design**: Separate concerns (validation vs display vs theme sync)
- **Unified classes**: Prefer single class thay vì multiple duplicate implementations
- **Code reuse**: Merge similar functionality thay vì maintain separate classes
- **Simple automatic behavior**: Prefer automatic scroll behavior thay vì complex intervention logic
- **Single rule logic**: Thích logic đơn giản "1 rule duy nhất" thay vì nhiều đường phức tạp
  - **Yêu cầu user**: "Login thành công → Device registration" thay vì multiple paths
  - **Lý do**: Dễ debug, dễ maintain, ít edge cases
  - **Yêu cầu user**: Prefer simple automatic scroll behavior, avoid complex scroll intervention logic
- **Incremental development**: Implement từng tính năng một, test kỹ trước khi sang tính năng khác để tránh crash
  - **Yêu cầu user**: Implement OTP experience từng bước: auto-advance → backspace → auto-submit → paste → visual feedback
- **Build process efficiency**: Chỉ build 1 lần sau khi hoàn thành tất cả code changes, không build liên tục
  - **Yêu cầu user**: Tránh build 2 lần liên tiếp, đợi build hoàn thành trước khi build lần tiếp theo
- **Lazy loading pattern**: Prefer lazy initialization cho UI components để giảm startup time
  - **Yêu cầu user**: Dialog hiển thị ngay lập tức, chấp nhận độ trễ nhỏ khi chuyển form lần đầu
- **Crash protection priority**: Comprehensive try-catch và detailed logging để identify exact crash location
  - **Yêu cầu user**: App không được crash, prefer simple solutions over complex logic
- **Timeout fallback pattern**: Force success transition sau timeout nếu server không response như 1old
  - **Yêu cầu user**: UX flow phải hoàn thành được ngay cả khi có network issues
- **Reuse existing systems**: Prefer tận dụng existing systems thay vì tạo mới - reuse OTP system thay vì token-based
  - **Yêu cầu user**: Forgot password dùng OTP system của registration thay vì tạo token-based reset system
  - **Lý do**: Ít code hơn, proven working, consistent UX với registration flow
- **Direct database operations**: Prefer direct operations sau verification thay vì complex token systems
  - **Yêu cầu user**: Direct password update sau OTP verification thay vì token-based reset
  - **Lý do**: Đơn giản hơn, ít security vulnerabilities, faster execution
- **hideEvent() pattern**: Invisible field clearing khi dialog hidden thay vì visible clearing
  - **Yêu cầu user**: Clear sensitive fields chỉ khi dialog thực sự bị ẩn, không clear trong success flows
  - **Lý do**: Zero visible clearing, security maintained without bothering user, 1old pattern reference
- **Safety checks trong timers**: QTimer callbacks cần null checks để tránh use-after-free crashes
  - **Yêu cầu user**: Auto-submit timer phải check dialog/UI validity trước khi proceed
- **Incremental refactoring approach**: Prefer phased cleanup với testing từng bước thay vì big-bang refactoring
  - **Yêu cầu user**: Tách God Object từng phase, test sau mỗi phase, rollback nếu có vấn đề
  - **Lý do**: Giảm risk, dễ debug, preserve functionality, có thể rollback từng bước
- **Hybrid architecture pattern**: Cân bằng giữa separation of concerns và functionality preservation
  - **Yêu cầu user**: Core methods move hoàn toàn, complex methods dùng validation + delegation
  - **Lý do**: Clean architecture nhưng vẫn giữ được complex integrations (OTP, email, database)
  - **Lý do**: Prevent crashes khi dialog destroyed while timer running
- **Database cleanup philosophy**: Chỉ giữ data khi user commit hoàn toàn, xóa tất cả trường hợp abandon
  - **Yêu cầu user**: Pending accounts tự động cleanup khi user đóng app/dialog, chỉ giữ khi OTP verify thành công
  - **Lý do**: Database integrity, không có data rác, user có thể retry clean
- **Logic simplification over complexity**: Prefer đơn giản hóa flow thay vì phức tạp - trusted sources bypass unnecessary steps
  - **Yêu cầu user**: Google accounts tạo "trial" trực tiếp thay vì "pending" → "trial" vì Google đã verify email
  - **Lý do**: Ít bước hơn, logic rõ ràng, performance tốt hơn
- **Auth token persistence consistency**: Tất cả auth flows phải có persistent login đồng nhất
  - **Yêu cầu user**: Google accounts phải được lưu như đăng ký thường - click icon user có thông tin
  - **Lý do**: User experience nhất quán, không phân biệt auth method

### Consistency Priority
- **Absolute consistency**: Prefer perfect sync over performance
- **Theme synchronization**: Real-time updates khi theme/font changes
- **Unified standards**: Single color/font standard, không variants
- **Position tracking**: Popups follow MainWindow movement real-time

## Design Philosophy - Triết Lý Thiết Kế

### Complexity Tolerance
- **Minimal complexity**: Ưu tiên giải pháp đơn giản, dễ maintain
- **Proven solutions**: Thích reference existing working code hơn custom complex implementations
- **Incremental improvement**: Cải tiến từng bước thay vì overhaul lớn
- **Avoid over-engineering**: Đủ functionality, không thêm features không cần thiết
- **Minimalist approach**: Thích bỏ những thứ không cần thiết thay vì thêm features
  - **Yêu cầu user**: Bỏ force success timeout, bỏ popup thông báo, bỏ dấu ngoặc device_id
  - **Lý do**: Ít code hơn = ít bug hơn, dễ maintain hơn
- **Security without visibility**: Maintain security measures nhưng không làm phiền user
  - **Yêu cầu user**: Fields vẫn được clear để bảo mật nhưng user không thấy quá trình clearing
  - **Lý do**: Best of both worlds - security + smooth UX
- **Simple effective solutions**: Prefer giải pháp đơn giản hiệu quả over complex implementations
  - **Yêu cầu user**: hideEvent() pattern thay vì complex timer-based clearing logic
  - **Lý do**: Đơn giản, reliable, proven pattern từ 1old
- **Security-first UX design**: Ưu tiên security không ảnh hưởng UX - smart approach thay vì trade-off
  - **Yêu cầu user**: Login validation tối giản để không leak system info, nhưng vẫn có UX tốt với smart button enable
  - **Lý do**: Cân bằng hoàn hảo giữa security và usability, không phải chọn một trong hai

### Process Philosophy
- **Copy + reorganize over rewrite + expand**: Thích giữ nguyên nội dung và sắp xếp lại thay vì viết lại và mở rộng
  - **Yêu cầu user**: "Giữ lại tất cả nội dung file gốc nhưng sắp xếp lại cho đúng luồng hơn"
- **Simplicity over complexity**: Thích quy trình đơn giản, không phức tạp hóa không cần thiết
  - **Yêu cầu user**: Phần non-programmer được đơn giản hóa chỉ còn nguyên tắc cơ bản và template báo lỗi
- **Task management simplification**: Thích cấu trúc task đơn giản, không tách bugs thành mục riêng
  - **Yêu cầu user**: Loại bỏ mục "🐛 Vấn đề đã giải quyết", merge bug fixes vào "✅ Hoàn thành"
  - **Lý do**: Đơn giản hóa workflow, tập trung vào actionable tasks, ít phân mục rối mắt

### Authentication System Philosophy (MỚI)
- **Trial system accuracy**: Config values phải chính xác từ database, không dùng default values
  - **Yêu cầu user**: App đọc config chính xác, set trial_minutes_remaining đúng khi tạo user
- **Config lookup pattern**: App-specific → global → default để support multi-app database
  - **Yêu cầu user**: autotranslate_trial_minutes → trial_minutes → default value hierarchy
- **Debug code lifecycle**: Thêm debug khi cần, dọn dẹp sau khi fix để code sạch sẽ
  - **Yêu cầu user**: Không để debug logs dư thừa trong production code

### Anti-Trial-Abuse Philosophy (MỚI)
- **Strict device limits**: Max 3 accounts per device, block registration khi vượt limit
  - **Yêu cầu user**: checkAccountLimitForDevice() trước khi tạo account, error message rõ ràng
- **Enhanced fingerprinting**: Multi-factor device ID để chống spoof
  - **Yêu cầu user**: CPU + Motherboard + MAC + Windows ID, không dễ fake
- **Minutes-based precision**: Trial tracking theo minutes thay vì hours/days
  - **Yêu cầu user**: 1440 minutes = 24h, precise timestamp calculation
- **Account-centric trial**: Trial time theo account, không theo device
  - **Yêu cầu user**: users.trial_minutes_remaining, sync across devices
- **Phase-based implementation**: Implement từng phase, test kỹ trước khi next
  - **Yêu cầu user**: Phase 1-3 hoàn thành, Phase 4 auto-logout đang làm

### File Editing Philosophy
- **LUÔN dùng str-replace-editor**: Edit block mode để sửa chính xác phần cần thiết
- **TUYỆT ĐỐI KHÔNG save-file**: Rewrite mode ghi đè toàn bộ → mất data, conflict IDE
- **Precision editing**: Muốn thấy chính xác phần nào được sửa, không overwrite
- **Safety first**: Tránh mất code, tránh conflict với version control và IDE

### User Experience Priority
- **Predictable behavior**: User biết chuyện gì sẽ xảy ra khi interact
- **No surprises**: Consistent interaction patterns across all components
- **Professional feel**: Clean, polished appearance, không amateur styling
- **Immediate feedback**: User actions có response ngay lập tức
- **First-time experience**: App phải hoạt động ngay từ lần đầu, không được fail
- **Visual clarity**: Text selection và feedback phải rõ ràng, không ambiguous

### Maintenance Philosophy
- **Easy to understand**: Code và logic phải dễ hiểu cho AI agent
- **Documentation focused**: Chi tiết để replicate across different projects
- **Future-proof**: Solutions phải work cho features tương tự trong tương lai
- **Pattern consistency**: Cùng pattern cho cùng loại problems

## Component-Specific Preferences

### Popup Windows
- **Background sync**: Exact same color như MainWindow
- **Title bar**: Bottom position, darker styling, pin functionality (📌)
- **Copy button**: Copy all text functionality với feedback popup
- **Lock/Unlock**: 🔓 default (allow text selection) vs 🔒 (prevent selection, allow drag)
- **No container borders**: Eliminate visual separation between elements

### Input Controls
- **QSpinBox**: Wide range input, manual validation, click outside lose focus
- **Font size slider**: Horizontal slider với 9 levels (8-16 range, default 12)
- **Settings persistence**: Auto-save pin/lock states, font preferences
- **Validation feedback**: Custom ValidationFeedbackPopup với theme sync

### Dialogs & Windows
- **Theme consistency**: Perfect sync với MainWindow colors/fonts
- **Custom title bars**: Consistent styling across all dialogs
- **Position behavior**: Follow MainWindow movement
- **Resize functionality**: Visual feedback, input updates on mouse release only

## Window Management - Quản Lý Cửa Sổ

### Resize Behavior
- **Resize borders**: 3px - không quá nhỏ khó target, không quá to chiếm space
- **Native Windows API**: Dùng WM_NCHITTEST cho resize thay vì Qt custom - performance tốt hơn
- **DPI awareness**: Auto-detect và convert coordinates properly (windowSize / qtSize)
- **Lock mode drag**: Khi text locked, cho phép drag popup từ text area để tăng vùng drag
- **Cursor feedback**: Native Windows cursors (↔ ↕ ↗ ↖ ↘ ↙) smooth và responsive

## Performance - Hiệu Năng

### API Optimization
- **Native over custom**: Prefer Windows native APIs (WM_NCHITTEST) thay vì Qt mouse events
- **API cost reduction**: Giảm thiểu API calls - detect content không cần process, limit detection size
- **Language detection optimization**: Chỉ gửi 500 ký tự đầu để detect ngôn ngữ thay vì toàn bộ text
  - **Yêu cầu user**: Tiết kiệm 48% API cost bằng cách limit detection text
- **Smart text chunking**: Chia văn bản lớn >5000 chars thành chunks 4000 chars với natural break points
  - **Yêu cầu user**: Xử lý văn bản không giới hạn độ dài bằng chunking thông minh
- **Chunking intelligence**: Smart text splitting giữ context và readability
- **Error isolation**: Individual failures không crash toàn bộ system
- **Real-time responsiveness**: UI updates smooth, không lag khi resize/drag

### Translation Logic Flow
- **Detection efficiency**: 500 chars đủ context cho Google AI, giảm cost đáng kể
- **Break point priority**: Paragraph → Sentence → Newline → Word boundary để giữ nghĩa
- **Parallel processing**: Multiple chunks dịch song song, join results cuối cùng
- **Size constraints**: Target 4000 chars, min 2000, max 4800 per chunk
- **Single result delivery**: Chờ tất cả chunks xong → ghép → hiển thị 1 lần duy nhất
  - **Yêu cầu user**: UX consistent - 1 popup thay vì nhiều popup rối mắt

## Device Operations - Quản Lý Thiết Bị (MỚI)

### Architecture Philosophy
- **Simplified over complex**: Prefer synchronous operations thay vì complex signal mechanisms
  - **Yêu cầu user**: Loại bỏ signal-based device operations, dùng synchronous approach
  - **Lý do**: Ít race conditions, dễ debug, reliable hơn
- **Sequential operations**: Device operations phải chạy tuần tự để tránh timing issues
  - **Yêu cầu user**: Check device → Create/Update → Update active_user_id theo thứ tự
  - **Lý do**: Đảm bảo device tồn tại trước khi update active_user_id
- **Unified auto-login**: Single method handle tất cả auto-login scenarios
  - **Yêu cầu user**: performAutoLogin(userData, deviceAlreadyExists) cho tất cả flows
  - **Lý do**: Consistent behavior, ít code duplication

### Google Registration Optimization
- **Synchronous device creation**: Device phải được tạo hoàn toàn trước khi emit signal
  - **Yêu cầu user**: createDeviceSynchronously() trong registration phase, không async
  - **Lý do**: Tránh race condition khi auto-login chạy trước device creation
- **Smart device checking**: Check device exists trước khi tạo để tránh duplicates
  - **Yêu cầu user**: registerDeviceSynchronously() với logic check → create/update
  - **Lý do**: Prevent duplicate devices khi đăng ký Google lần 2 trên cùng máy
- **Account count increment**: Update existing device với account count thay vì tạo mới
  - **Yêu cầu user**: Increment account_register_count khi device đã tồn tại
  - **Lý do**: Track số accounts per device cho anti-abuse system

### Timing & Race Condition Prevention
- **QEventLoop synchronous pattern**: Dùng QEventLoop để wait for operations complete
  - **Yêu cầu user**: Synchronous database operations với QEventLoop.exec()
  - **Lý do**: Đảm bảo operations hoàn thành trước khi proceed
- **No signal mechanism**: Loại bỏ deviceOperationCompleted signals phức tạp
  - **Yêu cầu user**: Direct method calls thay vì signal/slot connections
  - **Lý do**: Đơn giản hơn, ít bugs, dễ trace execution flow
- **Device-ready guarantee**: Device operations phải guarantee device exists trước auto-login
  - **Yêu cầu user**: Registration phase tạo device hoàn toàn → emit signal → auto-login
  - **Lý do**: active_user_id update sẽ thành công vì device đã tồn tại

## Session Management - Quản Lý Phiên (MỚI)

### Persistent Login Philosophy
- **Silent session management**: Tất cả session operations phải hoàn toàn im lặng
  - **Yêu cầu user**: Không thông báo login/logout/session expiry, chỉ UI changes
  - **Lý do**: Smooth UX, không gián đoạn workflow, professional feel
- **Device + IP strict validation**: Cả device và IP phải match để auto-login
  - **Yêu cầu user**: IP khác → logout, device khác → logout, không timeout
  - **Lý do**: Security cao nhất, 1 user = 1 device + 1 location tại 1 thời điểm
- **Universal session support**: Persistent login phải work cho tất cả auth flows
  - **Yêu cầu user**: Normal login, Google OAuth, registration đều update active_device_id và last_login_ip
  - **Lý do**: Consistent experience, không phân biệt auth method

### Timer Management Philosophy
- **Systematic timer enabling**: Enable từng timer một để tránh race conditions
  - **Yêu cầu user**: Test từng timer riêng biệt để isolate crash causes
  - **Lý do**: SIGSEGV crashes khi enable tất cả timers cùng lúc, systematic approach safer
- **Account check timer priority**: Timer này quan trọng cho trial system nhưng dễ crash
  - **Yêu cầu user**: Enable account check timer cuối cùng sau khi tất cả flows stable
  - **Lý do**: Core functionality nhưng có timing issues, cần careful implementation

### Debug & Troubleshooting Philosophy
- **Handler execution verification**: Debug logs phải confirm handler được gọi
  - **Yêu cầu user**: "CALLING handleDeviceSessionResponse" logs để verify execution flow
  - **Lý do**: Operation routing bugs khó detect, cần explicit confirmation
- **Operation routing priority**: Specific operations phải được check trước generic patterns
  - **Yêu cầu user**: device_session_validation check trước startsWith("device")
  - **Lý do**: Generic patterns catch specific operations, causing wrong handler calls
- **Variable scope management**: Tránh redefinition trong cùng scope
  - **Yêu cầu user**: Single deviceInfo declaration per function, reuse thay vì redeclare
  - **Lý do**: Compiler errors, code clarity, maintainability

### Trial & Version Management Philosophy
- **Trial expiry notification on startup**: App phải check trial status ngay khi khởi động
  - **Yêu cầu user**: performStartupCheck() với trial expiry detection và user notification
  - **Lý do**: User cần biết trial status ngay lập tức, không chờ đến khi sử dụng features
- **Version checking integration**: App cần check version updates từ database config
  - **Yêu cầu user**: autotrans_config table lookup cho app version, show update notifications
  - **Lý do**: Keep users updated với latest features, security patches
- **Detailed trial calculation**: Trial time calculation phải chi tiết và accurate
  - **Yêu cầu user**: "TRIAL ĐÃ HẾT HẠN!" message với detailed time breakdown
  - **Lý do**: User hiểu rõ trial status, transparent về thời gian còn lại

## Version Management - Quản Lý Phiên Bản (MỚI)

### Version Check Philosophy
- **Universal version checking**: Version check phải chạy cho mọi user, không phụ thuộc login status
  - **Yêu cầu user**: Version check luôn chạy cho dù đăng nhập hay chưa, trial check chỉ khi đã login
  - **Lý do**: Version updates quan trọng cho tất cả users, security patches cần reach everyone
- **Priority notification system**: Version update phải có ưu tiên tuyệt đối
  - **Yêu cầu user**: Nếu có version mới, chỉ hiển thị thông báo version, không hiển thị trial expired
  - **Lý do**: Ép user cập nhật trước, version mới có thể fix trial issues hoặc có features quan trọng

### Force Update Philosophy
- **No skip option**: Version update dialog không được có nút "Nhắc lại sau"
  - **Yêu cầu user**: Chỉ có nút "Tải về" và nút "X", đóng dialog = thoát app
  - **Lý do**: Force user cập nhật, tránh security vulnerabilities, ensure compatibility
- **Exit on close**: Đóng version dialog phải thoát app hoàn toàn
  - **Yêu cầu user**: QApplication::quit() khi user đóng version update dialog
  - **Lý do**: Không cho phép sử dụng version cũ, maintain system integrity

### Database Key Optimization
- **Short key names**: Prefer key names ngắn gọn thay vì verbose
  - **Yêu cầu user**: "ver" thay vì "autotrans_version" cho consistency với naming convention
  - **Lý do**: Consistent với pattern "max_device" thay vì "autotrans_max_device"
- **Timing optimization**: Version check sớm hơn trial check để ưu tiên
  - **Yêu cầu user**: Version check 800ms, trial check 1000ms
  - **Lý do**: Version updates quan trọng hơn, cần check trước

### Notification Deduplication
- **Single notification display**: Mỗi loại thông báo chỉ hiển thị 1 lần
  - **Yêu cầu user**: Tránh duplicate notifications, chỉ set flags trong signal handlers
  - **Lý do**: UX clean, không spam user với multiple popups cùng nội dung

## Runtime Trial Monitoring - Giám Sát Trial Thời Gian Thực (MỚI)

### Real-time Detection Philosophy
- **30-second timer monitoring**: App phải check trial status mỗi 30 giây khi đang chạy
  - **Yêu cầu user**: Timer tự động start khi app khởi động với user đã login
  - **Lý do**: User cần biết ngay khi trial hết hạn, không chờ đến restart app
- **Immediate notification**: Hiển thị dialog ngay khi detect trial expired
  - **Yêu cầu user**: onAccountExpired() hiển thị dialog ngay lập tức, không chờ
  - **Lý do**: Real-time feedback, user không bị surprise khi sử dụng features

### Duplicate Prevention Philosophy
- **Flag-based prevention**: Dùng flag để ngăn multiple dialogs cùng lúc
  - **Yêu cầu user**: m_trialExpiredDialogShown flag ngăn duplicate dialogs
  - **Lý do**: UX clean, không spam user với multiple popups cùng nội dung
- **Reset on dialog close**: Flag reset khi dialog đóng để cho phép future notifications
  - **Yêu cầu user**: connect dialog finished signal để reset flag
  - **Lý do**: Cho phép thông báo lại nếu user đóng dialog và trial vẫn expired

### Compact Notification Design
- **300x140px fixed size**: Dialog trial expired phải cực kỳ compact
  - **Yêu cầu user**: setFixedSize(300, 140) cho trial expired notification
  - **Lý do**: Không chiếm nhiều screen space, focus vào action
- **Version dialog consistency**: Version update dialog cùng style với trial dialog
  - **Yêu cầu user**: 300x150px cho version dialog, nút "Cập nhật" full width, bỏ nút đóng
  - **Lý do**: UI consistency, force user action, professional appearance
- **Minimalist elements**: Bỏ tất cả elements không cần thiết
  - **Yêu cầu user**: Bỏ icon, title label, nút đóng - chỉ giữ message và nút nâng cấp
  - **Lý do**: Clean design, force user action, professional appearance
- **Optimized spacing**: Giảm margins, spacing tối đa để compact
  - **Yêu cầu user**: 5px spacing, 10px margins, 25px button height
  - **Lý do**: Maximize content trong minimum space

### App Branding Consistency
- **autoTrans naming**: Tất cả references phải dùng "autoTrans" thay vì "AutoTranslate"
  - **Yêu cầu user**: Sửa tất cả window titles, messages, notifications
  - **Lý do**: Brand consistency, shorter naming convention preference
- **Window title optimization**: "Hết thời gian dùng thử!" cho trial expired
  - **Yêu cầu user**: setWindowTitle() specific cho trial expired dialog
  - **Lý do**: Clear, direct message, Vietnamese user-friendly

### Remote Trial Management Support
- **trial_start modification**: Hỗ trợ can thiệp từ xa bằng cách sửa trial_start timestamp
  - **Yêu cầu user**: App tính lại expiry time dựa trên trial_start mới từ database
  - **Lý do**: Admin có thể gia hạn trial mà không cần thay đổi code
- **Real-time config updates**: Config changes có hiệu lực trong 30 giây
  - **Yêu cầu user**: getAppConfig() query database mỗi lần, không cache
  - **Lý do**: Trial management linh hoạt, admin control real-time

## Icon & UI State Management - Quản Lý Icon & Trạng Thái UI (MỚI)

### Independent Icon Management Philosophy
- **Hybrid approach**: Kết hợp direct icon calls với signal maintenance
  - **Yêu cầu user**: Direct IconManager calls cho immediate reliability + signal emissions cho architecture preservation
  - **Lý do**: Best of both worlds - icon luôn update + maintain existing signal-slot patterns
- **Signal connection reliability**: Ensure signal connections sau logout
  - **Yêu cầu user**: ensureMainWindowConnections() method để reconnect signals khi cần
  - **Lý do**: Logout có thể break signal connections, cần mechanism để restore
- **Immediate visual feedback**: Icon changes phải immediate, không phụ thuộc async operations
  - **Yêu cầu user**: setLoginIcon()/setLogoutIcon() calls trước emit signals
  - **Lý do**: User thấy feedback ngay lập tức, không chờ signal processing

### Trial Time Display Philosophy
- **Readable time format**: Hiển thị thời gian trial theo format dễ đọc
  - **Yêu cầu user**: "1h30m45s" thay vì "1.5 phút" hoặc "90.75 phút"
  - **Lý do**: User hiểu rõ thời gian còn lại, professional appearance
- **Precise calculation**: Tính toán theo giây nhưng hiển thị thông minh
  - **Yêu cầu user**: formatSecondsToText() cho smart display - chỉ hiển thị units có giá trị
  - **Lý do**: Accuracy cao nhất trong calculation, user-friendly trong display
- **Database TEXT storage**: Lưu trial time dưới dạng TEXT thay vì số
  - **Yêu cầu user**: Database column trial_minutes dạng TEXT để lưu "1h30m45s"
  - **Lý do**: Dễ đọc trong database, admin có thể hiểu ngay thời gian còn lại

### Google Registration UX Philosophy
- **Universal button text**: Text nút phải phù hợp cho cả login và register
  - **Yêu cầu user**: "Tiếp tục với Google" thay vì "Đăng nhập bằng Google"
  - **Lý do**: Không phân biệt login/register, modern UX pattern, user-friendly
- **Single increment logic**: Tránh double counting trong registration flow
  - **Yêu cầu user**: Chỉ increment account_register_count 1 lần duy nhất
  - **Lý do**: Accurate statistics, prevent data corruption, clean logic

## Normal Registration Flow - Luồng Đăng Ký Thường (MỚI)

### Flow Separation Philosophy
- **Independent flows**: Normal registration hoàn toàn tách biệt khỏi Google registration
  - **Yêu cầu user**: Separate operation names, handlers, và logic flows
  - **Lý do**: Tránh conflicts, dễ debug, maintain riêng biệt
- **Trial timing precision**: Trial_start chỉ được set sau OTP verification thành công
  - **Yêu cầu user**: KHÔNG set trial_start khi tạo pending account, chỉ set sau verify OTP
  - **Lý do**: Trial chỉ bắt đầu khi user thực sự verify email, không phải khi tạo account

### Database Schema Alignment
- **Schema compliance**: Device creation phải tuân thủ chính xác database schema
  - **Yêu cầu user**: KHÔNG gửi user_id field vì autotrans_devices table không có column này
  - **Lý do**: Tránh "Could not find column" errors, database integrity
- **Trial minutes management**: Trial_minutes để trống cho auto-update system
  - **Yêu cầu user**: KHÔNG set trial_minutes khi tạo account, để auto-update từ config
  - **Lý do**: Flexible trial management, admin có thể thay đổi trial duration

### Enhanced Debug Logging
- **Visual separators**: Debug logs phải có visual separators rõ ràng
  - **Yêu cầu user**: === separators cho major steps, detailed tracking cho trial_start và active_user_id
  - **Lý do**: Dễ đọc logs, nhanh chóng identify issues, professional debugging
- **Timing verification**: Log phải verify timing của trial_start và device operations
  - **Yêu cầu user**: Explicit logs cho "NOW setting trial_start", "DEVICE creation", "ACTIVE_USER_ID update"
  - **Lý do**: Verify correct sequence, debug timing issues, ensure proper flow

## SMTP Crash Prevention - Ngăn Chặn Crash SMTP (MỚI)

### Crash Root Cause Philosophy
- **Dangling pointer prevention**: SMTP callbacks không được reference destroyed objects
  - **Yêu cầu user**: Disconnect ALL signals trước khi destroy dialog để prevent callbacks
  - **Lý do**: SMTP operations chạy async, callback có thể fire sau khi dialog destroyed → SIGSEGV crash
- **Signal disconnection priority**: Signal disconnection phải là bước đầu tiên trong cleanup
  - **Yêu cầu user**: disconnect() ALL signals TRƯỚC tất cả cleanup operations khác
  - **Lý do**: Prevent callbacks during cleanup process, ensure safe destruction

### SMTP Detachment Philosophy
- **Background completion**: SMTP operations phải được phép hoàn thành safely sau dialog close
  - **Yêu cầu user**: detachAndComplete() cho phép SMTP tiếp tục độc lập, không cancel abruptly
  - **Lý do**: User vẫn nhận được email OTP, app không crash, professional UX
- **Complete isolation**: Detached SMTP phải hoàn toàn isolated khỏi UI components
  - **Yêu cầu user**: setParent(nullptr), disconnect ALL signals, self-deletion scheduling
  - **Lý do**: Zero references từ UI, SMTP tự quản lý lifecycle, memory safe

### Centralized Cleanup Philosophy
- **Single responsibility**: Một method duy nhất handle tất cả critical cleanup
  - **Yêu cầu user**: performCriticalCleanup() tập trung cancel email, disconnect signals, cleanup accounts, clear forms
  - **Lý do**: Avoid duplicate code, ensure consistency, easier maintenance
- **Event handler optimization**: closeEvent, hideEvent, destructor có roles riêng biệt
  - **Yêu cầu user**: closeEvent → full cleanup, hideEvent → security clearing only, destructor → final safety
  - **Lý do**: Clear separation of concerns, avoid redundancy, optimal performance

### Lambda Safety Philosophy
- **Context parameter requirement**: QTimer::singleShot phải có context parameter
  - **Yêu cầu user**: QTimer::singleShot(delay, this, [this]() {...}) với this parameter
  - **Lý do**: Qt automatically cancels timer khi context object destroyed, prevent use-after-free
- **Null check requirement**: Lambda callbacks phải check object validity
  - **Yêu cầu user**: if (this && widget) check trước khi access objects trong lambda
  - **Lý do**: Extra safety layer, prevent crashes nếu context check fails

### Code Optimization Philosophy
- **Logging reduction**: Giảm 80% logging statements để improve performance
  - **Yêu cầu user**: Chỉ giữ critical logs cho debugging, bỏ verbose logging
  - **Lý do**: Faster execution, cleaner code, easier maintenance
- **Duplicate elimination**: Bỏ tất cả duplicate operations trong multiple event handlers
  - **Yêu cầu user**: Mỗi operation chỉ thực hiện 1 lần duy nhất trong appropriate handler
  - **Lý do**: Efficient resource usage, prevent conflicts, cleaner logic flow

## Unified Notification System - Hệ Thống Thông Báo Thống Nhất (MỚI)

### Version Update Absolute Priority Philosophy
- **Force update requirement**: Version updates phải có ưu tiên tuyệt đối
  - **Yêu cầu user**: Không cho phép skip version updates, graceful exit khi từ chối
  - **Lý do**: Security patches và compatibility critical, không thể sử dụng version cũ
- **Immediate display preference**: Version dialogs hiển thị ngay lập tức
  - **Yêu cầu user**: Không chờ timers hay completion signals, show immediately khi detect
  - **Lý do**: Version updates quan trọng hơn trial notifications, cần immediate attention

### Compact Notification Design Philosophy
- **300x150px fixed size**: Notification dialogs phải cực kỳ compact
  - **Yêu cầu user**: Fixed size 300x150px cho version dialogs, 300x140px cho trial dialogs
  - **Lý do**: Không chiếm nhiều screen space, professional appearance, focus vào action
- **Minimalist elements**: Bỏ tất cả elements không cần thiết
  - **Yêu cầu user**: Reduced margins (5px), compact spacing, essential buttons only
  - **Lý do**: Clean design, maximize content trong minimum space, modern UX

### App Branding Consistency Philosophy
- **autoTrans naming standard**: Tất cả references phải dùng "autoTrans"
  - **Yêu cầu user**: Sửa tất cả "AutoTranslate" → "autoTrans" trong UI, messages, titles
  - **Lý do**: Shorter naming convention preference, brand consistency, modern feel
- **Window title optimization**: Specific titles cho từng dialog type
  - **Yêu cầu user**: "Cập nhật phiên bản mới" cho version, "Hết thời gian dùng thử!" cho trial
  - **Lý do**: Clear, direct messaging, Vietnamese user-friendly, context-specific

### Database Key Optimization Philosophy
- **Short key preference**: Database keys phải ngắn gọn và consistent
  - **Yêu cầu user**: "ver" thay vì "autotrans_version", "max_device" pattern consistency
  - **Lý do**: Cleaner database queries, consistent naming convention, performance optimization
- **Endpoint optimization**: Database endpoints phải efficient và specific
  - **Yêu cầu user**: `/rest/v1/autotrans_config?key=eq.ver&select=value` format
  - **Lý do**: Minimal data transfer, precise queries, faster response times

### Unified Timer Philosophy
- **Single timer approach**: Prefer một timer duy nhất cho multiple checks
  - **Yêu cầu user**: Gộp version check + trial check thành 1 timer với priority logic
  - **Lý do**: Avoid conflicts, cleaner architecture, easier management, no race conditions
- **Priority-based execution**: Version checks luôn ưu tiên trước trial checks
  - **Yêu cầu user**: Version update skip trial notification hoàn toàn
  - **Lý do**: Version updates critical hơn, user cần update trước khi sử dụng features

## Priority Notification System - Hệ Thống Thông Báo Ưu Tiên (MỚI)

### High Priority Notification Philosophy
- **Timer stop for critical notifications**: Version update và new device login phải stop timer
  - **Yêu cầu user**: stopAccountCheckTimerForHighPriority() khi detect version update hoặc new device
  - **Lý do**: Critical notifications cần immediate attention, không bị gián đoạn bởi trial checks
- **Trial check suspension**: Trial checks bị suspend khi có high priority notifications
  - **Yêu cầu user**: Trial checks chỉ tiếp tục khi không có version update hoặc new device conflicts
  - **Lý do**: User phải resolve critical issues trước, trial notifications secondary priority

### Dialog Consistency Philosophy
- **Unified dialog titles**: Tất cả notification dialogs phải có cùng window title
  - **Yêu cầu user**: "Thông báo" cho version update, new device, trial expired dialogs
  - **Lý do**: Professional consistency, không confuse user với different titles
- **Single display prevention**: Mỗi dialog type chỉ hiển thị 1 lần per session
  - **Yêu cầu user**: Flag system ngăn repeated dialogs cho version và new device notifications
  - **Lý do**: Avoid spam user, clean UX, professional behavior

### Update Link Management Philosophy
- **Config-driven download links**: Update buttons phải dựa trên database config
  - **Yêu cầu user**: Config `link_update_ver` control enable/disable state của nút "Cập nhật"
  - **Lý do**: Flexible management, admin control, no false actions khi không có link
- **Smart button behavior**: Button state phải reflect link availability
  - **Yêu cầu user**: Disable button khi config trống, enable khi có link
  - **Lý do**: Clear user feedback, prevent confusion, professional UX

### Icon Choice Philosophy
- **Context-appropriate icons**: Icons phải match với notification context
  - **Yêu cầu user**: SP_BrowserReload cho version updates thay vì SP_MessageBoxInformation
  - **Lý do**: Reload icon = update context, more intuitive, better visual communication

## Network & Connectivity - Mạng & Kết Nối

### Internet Checking Philosophy
- **Timeout-triggered checking**: Chỉ check internet khi network operations timeout, không preemptive checking
  - **Yêu cầu user**: Check internet sau 10s timeout thay vì check trước mọi operation
  - **Lý do**: Performance tối ưu, không delay operations khi có internet, user experience mượt
- **Smart detection approach**: Phân biệt internet issues vs server issues
  - **Yêu cầu user**: Ping Google để xác định internet, nếu có internet nhưng operation fail = server issue
  - **Lý do**: Accurate diagnosis, đưa ra thông báo đúng nguyên nhân
- **User-friendly error messages**: Thông báo rõ ràng khi mất internet
  - **Yêu cầu user**: Message "Vui lòng kết nối internet để sử dụng app!" thay vì technical errors
  - **Lý do**: User hiểu ngay vấn đề, không confuse với technical jargon

### Resource Loading Philosophy
- **Qt resource paths**: Sử dụng embedded resources thay vì direct file paths
  - **Yêu cầu user**: Format `:/icon/filename.png` thay vì `icon/filename.png`
  - **Lý do**: Reliable loading sau full build, không phụ thuộc working directory
- **Debug logging cho icons**: Track icon loading process với null checks
  - **Yêu cầu user**: Log icon paths và null check results để debug loading issues
  - **Lý do**: Easy troubleshooting, identify resource loading problems quickly

## Time Display - Hiển Thị Thời Gian

### Time Format Philosophy
- **Smart time display**: Chỉ hiển thị 2 đơn vị cao nhất có giá trị, bỏ qua units = 0
  - **Yêu cầu user**: Tháng+ngày, ngày+giờ, giờ+phút, phút+giây, hoặc chỉ giây
  - **Lý do**: Clean display, user dễ đọc, không overwhelm với too many units
- **No redundant prefixes**: Bỏ prefix "Thời gian:" khi UI đã có label
  - **Yêu cầu user**: UI có label "Thời gian còn lại:" rồi thì value không cần prefix nữa
  - **Lý do**: Avoid redundancy, clean UI, professional appearance
- **Priority-based display**: Hiển thị theo thứ tự ưu tiên tháng→ngày→giờ→phút→giây
  - **Yêu cầu user**: Logic lấy 2 đơn vị đầu tiên từ list non-zero values
  - **Lý do**: Consistent logic, predictable behavior, most significant units first

## Icon & Visual Design - Biểu Tượng & Thiết Kế

### Icon Format Strategy Philosophy
- **App icon chính dùng .ico format**: Multi-resolution support cho professional appearance
  - **Yêu cầu user**: autotrans.ico cho title bar, taskbar, system tray
  - **Lý do**: Windows standard, chứa nhiều sizes, optimal cho system integration
- **UI icons dùng .png format**: High quality cho interface elements
  - **Yêu cầu user**: Tất cả UI buttons (user, login, edit, logout, theme) dùng .png
  - **Lý do**: Consistent quality, transparency support, optimal cho UI elements

### Title Bar Icon Philosophy
- **Separate icon label approach**: QLabel riêng cho icon thay vì combine với text
  - **Yêu cầu user**: m_titleIconLabel riêng biệt, không dùng setPixmap + setText cùng lúc
  - **Lý do**: QLabel limitation - không thể hiển thị cả pixmap và text simultaneously
- **Optimal spacing**: 3px khoảng cách giữa icon và text
  - **Yêu cầu user**: margin-left: 3px thay vì 6px cho titleLabel
  - **Lý do**: Professional spacing tương tự native Windows apps, không quá rộng

### Development Experience Philosophy
- **Clean console output**: Bỏ verbose debug logs trong production-ready code
  - **Yêu cầu user**: Loại bỏ DEBUG-NETWORK, DEBUG-SAVE, DEBUG-POSTAUTH logs
  - **Lý do**: Cleaner development experience, better performance, professional code
- **Essential logging only**: Chỉ giữ error logs và critical information
  - **Yêu cầu user**: Giữ LOG_NETWORK_ERROR, bỏ success messages và verbose details
  - **Lý do**: Focus on important information, easier debugging when needed

### Theme-Based Icon Visibility Philosophy
- **Light theme icon contrast**: Icons phải rõ nét trong light theme, đặc biệt title bar buttons
  - **Yêu cầu user**: Minimize (-) và close (X) icons đổi sang màu đen trong light theme
  - **Lý do**: Better visibility, professional appearance, user experience improvement
- **Image files thay vì text symbols**: Dùng icon files thay vì text cho title bar buttons
  - **Yêu cầu user**: Thay thế text "-" và "×" bằng minimize/close icon files
  - **Lý do**: Consistent với design system, theme-independent, scalable quality

### Icon Size Hierarchy Philosophy
- **Visual hierarchy qua icon sizes**: App icon nổi bật hơn function icons
  - **Yêu cầu user**: App icon 16x16px, function icons (user, info, theme, minimize, close) 12x12px
  - **Lý do**: Clear hierarchy, app branding prominence, balanced visual weight

### Title Bar Info Button Philosophy
- **Info button integration**: Info icon trong title bar cho app information access
  - **Yêu cầu user**: info-32x32.png icon với kích thước và effects tương tự theme buttons
  - **Lý do**: Easy access to app info, consistent với title bar design pattern
- **About dialog trong AuthDialog ecosystem**: Tận dụng existing dialog system

### Build & Development Philosophy
- **Incremental approach**: Thích phát triển từng bước nhỏ, test kỹ sau mỗi step
- **Conservative fixes**: Ưu tiên sửa focused problem areas thay vì comprehensive system changes
- **Rollback plans**: Luôn có kế hoạch rollback nếu có issues trong quá trình implement
- **Testing after each step**: Mandatory testing sau mỗi step trong multi-phase implementations
- **Impact analysis**: Cần comprehensive impact analysis trước khi implement fixes
- **Phased implementation**: Thích approach 5 phases over 5 weeks với mandatory testing
- **Incremental refactoring**: Tách dần, test kỹ sau mỗi step thay vì big bang changes
- **Build process workflow**: Complete all code changes first, then build once with appropriate script
  - **Yêu cầu user**: Hoàn thành TẤT CẢ code changes trước khi build, không build liên tục during development
  - **Lý do**: Workflow efficiency, avoid build spam, proper testing sequence

### Account Security Philosophy
- **Account blocking notification format**: Specific warning format cho policy violations
  - **Yêu cầu user**: Warning icon, title 'Tài khoản bị khoá', content 'Tài khoản bị vô hiệu do vi phạm chính sách'
  - **Lý do**: Clear communication, professional warning system, user understanding
  - **Yêu cầu user**: FormState::ABOUT extension thay vì separate dialog class
  - **Lý do**: Consistent styling, theme integration, maintain architecture patterns

### Performance & Responsiveness Philosophy
- **Immediate app responsiveness**: Login dialogs should appear immediately on startup (0.8s) rather than waiting for timer delays (10s)
  - **Yêu cầu user**: App check đăng nhập ngay khi khởi động để quyết định có hiển thị trang login hay không thay vì phải chờ 10 giây
  - **Lý do**: Better user experience, immediate feedback, avoid confusion
- **Continuous login reminders**: Login reminder dialogs should show every 10 seconds when not logged in
  - **Yêu cầu user**: Muốn app hiển thị liên tục khi check time, không chỉ 1 lần
  - **Lý do**: Persistent reminder for better conversion, clear app purpose
- **Dialog restart behavior**: When auth dialogs/notifications are dismissed, 10-second timer should restart from beginning
  - **Yêu cầu user**: Khi tắt các hiển thị thì việc đếm bắt đầu lại từ đầu thay vì đếm ngầm
  - **Lý do**: Prevent dialog spam, give user peace period, better UX
- **Clear login purpose**: Login button text should be "Đăng nhập để sử dụng app" instead of just "Đăng nhập"
  - **Yêu cầu user**: Window title "Đăng nhập" thành "Đăng nhập để sử dụng app"
  - **Lý do**: Clear communication of login purpose, better user understanding
- **Conditional login dialog titles**: Login dialog titles should vary based on context for better UX
  - **Yêu cầu user**: Manual login → "Đăng nhập", Login reminders → "Đăng nhập để sử dụng", Logout → "Đăng nhập"
  - **Lý do**: Context-appropriate messaging, better user understanding of dialog purpose
- **Immediate account info display**: Account Info should show cached data immediately instead of loading state
  - **Yêu cầu user**: Muốn cache tương tự như lưu đăng nhập để hiển thị ngay status và trial time thay vì "Đang tải..."
  - **Lý do**: Better UX, immediate feedback, reduce waiting time while maintaining real-time accuracy
- **Correct trial expiry display**: When trial expires (0 time left), should show "Hết dùng thử" not "Dùng thử"
  - **Yêu cầu user**: App hết hạn dùng thử thì hiển thị "Hết dùng thử" thay vì "Dùng thử" + "0 giây"
  - **Lý do**: Accurate status representation, clear user understanding of account state
- **PRO lifetime activation**: PRO accounts should be permanent without expiry checking
  - **Yêu cầu user**: App là kích hoạt pro vĩnh viễn, xóa luôn pro_end_time logic
  - **Lý do**: Simplified business model, no subscription complexity, permanent activation
- **Popup icon hover animation**: Translation popup icons should have hover effects like MainWindow
  - **Yêu cầu user**: Popup kết quả dịch có hàng icon bên dưới khi hover sẽ nhích lên giống icon cửa sổ chính
  - **Lý do**: Consistent interaction design, professional feel, unified hover behavior across app
