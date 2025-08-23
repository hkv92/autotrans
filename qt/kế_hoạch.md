# 📋 QUY TRÌNH: LẬP KẾ HOẠCH DỰ ÁN

## 🎯 VAI TRÒ VÀ TRÁCH NHIỆM

```
TRÁCH NHIỆM      → MÔ TẢ
===================================================================================
Chức năng chính  → CHỈ lập kế hoạch và quản lý tác vụ - KHÔNG triển khai
Mục tiêu         → Chia nhỏ dự án phức tạp thành các tác vụ có thể quản lý
```

```
KÍCH HOẠT QUY TRÌNH                           → TÌNH HUỐNG SỬ DỤNG
=========================================================================================
"lập kế hoạch|chia tác vụ|yêu cầu"            → Dự án phức tạp cần chia nhỏ
"lộ trình|quản lý dự án"                      → Cần phối hợp nhiều thay đổi
"theo dõi tiến độ"                            → Muốn theo dõi tiến độ sáng kiến lớn
```

```
KHÔNG DÙNG CHO                → CHUYỂN SANG QUY TRÌNH
=========================================================
Sửa lỗi đơn giản             → lập_trình.md
Công việc phân tích          → phân_tích.md
Thiết kế kiến trúc           → tái_cấu_trúc.md
Tối ưu hóa mã nguồn          → đơn_giản_hóa.md
```

## 📋 KIỂM TRA ĐIỀU KIỆN TIÊN QUYẾT

```
ĐIỀU KIỆN BẮT BUỘC                    → TRẠNG THÁI                          → HÀNH ĐỘNG NẾU THIẾU
=======================================================================================================================
Yêu cầu rõ ràng và được ghi chép      → ✅ Có từ phân_tích.md               → Thực hiện phân_tích.md
Ranh giới phạm vi được xác định       → ✅ Đã xác định                      → Xác định phạm vi dự án
Tiêu chí thành công được thiết lập    → ✅ Đã thiết lập                     → Thiết lập tiêu chí thành công
Đánh giá độ phức tạp đã có            → ✅ Đã đánh giá                      → Đánh giá độ phức tạp
```

## 📋 GIAI ĐOẠN 1: THIẾT LẬP DỰ ÁN

```
BƯỚC THỰC HIỆN               → HÀNH ĐỘNG CỤ THỂ                                → CÔNG CỤ HỖ TRỢ
===============================================================================================================
1. Tạo tổng quan dự án       → Tạo tổng quan cấp cao của dự án                 → Mẫu hiến chương dự án
                             → Xác định mục tiêu và phạm vi                    → Phân tích yêu cầu
                             → Ước tính thời gian và tài nguyên               → Công cụ lập kế hoạch
                             → Xác định tiêu chí thành công                    → Khung chỉ số

2. Phạm vi & Yêu cầu         → Xác định chính xác những gì cần làm            → Mẫu yêu cầu
                             → Phân loại chức năng/phi chức năng               → Ma trận ưu tiên
                             → Thiết lập ràng buộc kỹ thuật                   → Xem xét kiến trúc
                             → Ghi chép ràng buộc kinh doanh                  → Đầu vào bên liên quan

3. Thiết lập tiêu chí thành công → Xác định chỉ số thành công có thể đo được → Khung thành công
                             → Thiết lập tiêu chí chấp nhận                   → Cổng chất lượng
                             → Lập kế hoạch phương pháp xác thực              → Chiến lược kiểm tra
                             → Thiết lập điểm kiểm tra xem xét                → Lập kế hoạch cột mốc
```

```
MẪU BÁO CÁO DỰ ÁN           → NỘI DUNG
==========================================================================================
HIẾN CHƯƠNG DỰ ÁN           → Mục tiêu + Phạm vi + Thời gian + Tiêu chí thành công
PHÂN TÍCH YÊU CẦU            → Chức năng + Phi chức năng + Kỹ thuật + Kinh doanh
TIÊU CHÍ CHẤP NHẬN          → Định dạng Cho-Khi-Thì + Định nghĩa hoàn thành
CHỈ SỐ THÀNH CÔNG           → Thành công chức năng + Chất lượng + Người dùng + Kinh doanh
```

## 📋 GIAI ĐOẠN 2: CHIA NHỎ CÔNG VIỆC

```
BƯỚC THỰC HIỆN            → HÀNH ĐỘNG CỤ THỂ                                → KẾT QUẢ MONG ĐỢI
========================================================================================================
4. Cấu trúc phân chia công việc → Chia dự án thành các tác vụ có thể quản lý    → Phân cấp tác vụ
                            → Cấp 1: Giai đoạn chính hoặc thành phần         → Phân chia giai đoạn
                            → Cấp 2: Tính năng hoặc mô-đun                   → Danh sách tính năng
                            → Cấp 3: Tác vụ cá nhân (20-60 phút)             → Danh sách tác vụ

5. Phụ thuộc tác vụ         → Xác định mối quan hệ tác vụ và thứ tự tối ưu   → Bản đồ phụ thuộc
                            → Phụ thuộc kỹ thuật (nền tảng trước)            → Kế hoạch trình tự
                            → Giảm thiểu rủi ro (tác vụ rủi ro sớm)          → Kế hoạch rủi ro
                            → Lập kế hoạch khả dụng tài nguyên               → Kế hoạch tài nguyên

```

## 📋 GIAI ĐOẠN 3: QUẢN LÝ VÀ THEO DÕI

```
BƯỚC THỰC HIỆN            → HÀNH ĐỘNG CỤ THỂ                          → SẢN PHẨM BÀN GIAO
========================================================================================================
6. Tạo tác vụ             → Thêm tất cả tác vụ đã lập kế hoạch vào 1t.md → Danh sách tác vụ hoàn chỉnh
                          → Nhóm các tác vụ liên quan lại với nhau    → Tổ chức tác vụ
                          → Sử dụng tên rõ ràng, mô tả                → Mẫu tác vụ

7. Đánh giá rủi ro        → Xác định và lập kế hoạch cho rủi ro tiềm ẩn → Sổ đăng ký rủi ro
                          → Kỹ thuật/Tài nguyên/Bên ngoài   → Danh mục rủi ro
                          → Đánh giá xác suất và tác động             → Ma trận rủi ro
                          → Kế hoạch giảm thiểu và dự phòng           → Kế hoạch ứng phó rủi ro

8. Theo dõi tiến độ       → Thiết lập hệ thống để theo dõi tiến độ    → Hệ thống giám sát
                          → Chỉ số hoàn thành tác vụ                  → Bảng điều khiển tiến độ
                          → Theo dõi tuân thủ thời gian               → Báo cáo trạng thái
                          → Quản lý thay đổi chất lượng và phạm vi    → Kiểm soát thay đổi
```

## 🎯 ĐIỀU HƯỚNG QUY TRÌNH

```
CHUYỂN GIAO CHO LẬP_TRÌNH → ĐIỀU KIỆN
=========================================================================================
Task list hoàn chỉnh      → Tất cả tasks đã được tạo trong 1t.md
Tiêu chí thành công       → Success criteria cho mỗi task đã rõ ràng
Sẵn sàng triển khai       → Kế hoạch chi tiết đã được approve
```

```
TIÊU CHÍ THÀNH CÔNG                         → TRẠNG THÁI
====================================================================
Phạm vi dự án được xác định rõ ràng        → ✅ Hoàn thành
Tất cả tác vụ được xác định                → ✅ Hoàn thành
Phụ thuộc được lập bản đồ                  → ✅ Hoàn thành
Rủi ro được xác định với kế hoạch giảm thiểu → ✅ Hoàn thành
Tác vụ được thêm vào 1t.md                 → ✅ Hoàn thành
Hệ thống theo dõi tiến độ được thiết lập   → ✅ Hoàn thành
```

## 🚨 QUY TẮC QUAN TRỌNG

```
TUYỆT ĐỐI KHÔNG LÀM        → CHỈ TẬP TRUNG VÀO
==================================================================================
Triển khai mã thực tế     → Lập kế hoạch dự án và phân chia tác vụ
Thực hiện phân tích sâu   → Lập lịch
Thiết kế kiến trúc        → Đánh giá rủi ro và giảm thiểu
Tối ưu hóa mã hiện có     → Thiết lập theo dõi tiến độ
```

**🎯 Quy trình này biến các dự án phức tạp thành các tác vụ có thể quản lý, theo dõi được với thời gian rõ ràng và tiêu chí thành công!**
