# Sở Thích Cá Nhân - Hướng Dẫn Cho AI Agent

## UI/UX - Giao Diện & Trải Nghiệm

### Error Handling & Notifications
- **Consistent error dialogs**: Sử dụng BaseForm.create_error_dialog cho tất cả thông báo lỗi thay vì QMessageBox tiêu chuẩn
  - **Yêu cầu user**: Muốn giao diện thông báo nhất quán và professional
- **Gradual feedback**: Hiển thị thông tin chi tiết trong log nhưng thông báo user ngắn gọn, dễ hiểu
  - **Yêu cầu user**: Muốn biết tình trạng hệ thống nhưng không bị overwhelm bởi technical details

### Form Design
- **Professional appearance**: Giao diện form phải trông chuyên nghiệp và đáng tin cậy
  - **Yêu cầu user**: Ứng dụng phải tạo ấn tượng tốt với người dùng cuối
- **Clear visual hierarchy**: Các thành phần quan trọng phải nổi bật, dễ nhận diện
  - **Yêu cầu user**: User có thể nhanh chóng tìm thấy chức năng cần thiết

## Interaction - Tương Tác

### Security UX
- **Non-disruptive security**: Các biện pháp bảo mật không được gây gián đoạn trải nghiệm người dùng
  - **Yêu cầu user**: Muốn hệ thống bảo mật cao nhưng vẫn smooth trong sử dụng
- **Progressive security measures**: Sử dụng cơ chế đếm (3 strikes) thay vì hành động ngay lập tức
  - **Yêu cầu user**: Tránh false positive logout do lỗi mạng tạm thời

### Input Validation
- **Real-time feedback**: Validation và feedback ngay khi user nhập liệu
  - **Yêu cầu user**: Muốn biết ngay nếu có lỗi thay vì đợi đến khi submit
- **Clear error messages**: Thông báo lỗi phải rõ ràng và hướng dẫn cách khắc phục
  - **Yêu cầu user**: Muốn hiểu vấn đề và biết cách giải quyết

## Logic - Cách Tiếp Cận Technical

### Data Consistency
- **String normalization**: Luôn chuẩn hóa dữ liệu thành string và strip whitespace trước khi xử lý
  - **Yêu cầu user**: Hệ thống phải hoạt động ổn định, không bị lỗi do data format
- **Type safety**: Ghi log cả giá trị và kiểu dữ liệu để dễ debug
  - **Yêu cầu user**: Khi có lỗi phải dễ dàng tìm ra nguyên nhân

### Performance Optimization
- **Realtime over polling**: Ưu tiên realtime monitoring thay vì polling để tăng responsiveness
  - **Yêu cầu user**: Hệ thống phải phản hồi nhanh, không lag
- **Efficient resource usage**: Tối ưu hóa việc sử dụng tài nguyên, tránh waste
  - **Yêu cầu user**: Ứng dụng không được làm chậm máy tính

### Error Recovery
- **Graceful degradation**: Khi có lỗi, hệ thống vẫn hoạt động được ở mức cơ bản
  - **Yêu cầu user**: Không muốn ứng dụng crash hoàn toàn khi có lỗi nhỏ
- **Comprehensive logging**: Log chi tiết để debug nhưng không ảnh hưởng performance
  - **Yêu cầu user**: Khi có vấn đề cần có đủ thông tin để khắc phục

## Design Philosophy - Triết Lý Thiết Kế

### Security Philosophy
- **Security by design**: Bảo mật phải được tích hợp từ đầu, không phải add-on
  - **Yêu cầu user**: Muốn hệ thống an toàn từ foundation
- **Transparent security**: Các biện pháp bảo mật phải trong suốt với user experience
  - **Yêu cầu user**: Bảo mật cao nhưng không phức tạp hóa việc sử dụng

### Development Approach
- **Incremental improvements**: Ưu tiên cải tiến từng bước thay vì thay đổi lớn
  - **Yêu cầu user**: Muốn hệ thống ổn định, không bị break khi update
- **User-centric design**: Mọi quyết định technical phải xem xét impact đến user experience
  - **Yêu cầu user**: Công nghệ phải phục vụ người dùng, không phải ngược lại

### Quality Standards
- **Professional grade**: Code và UI phải đạt tiêu chuẩn commercial application
  - **Yêu cầu user**: Sản phẩm phải đủ chất lượng để bán cho khách hàng
- **Maintainable architecture**: Code phải dễ maintain và extend trong tương lai
  - **Yêu cầu user**: Muốn có thể phát triển thêm tính năng mà không refactor lại toàn bộ
