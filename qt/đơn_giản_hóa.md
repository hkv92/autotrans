# 🎯 QUY TRÌNH: ĐƠN GIẢN HÓA VÀ TỐI ỦU

## 🎯 VAI TRÒ VÀ TRÁCH NHIỆM

```
TRÁCH NHIỆM      → MÔ TẢ
===================================================================================
Chức năng chính  → CHỈ tối ưu hóa giải pháp hiện có - KHÔNG tạo giải pháp mới
Mục tiêu         → Đơn giản hóa, tối ưu hiệu suất, dọn dẹp mã nguồn
```

```
KÍCH HOẠT QUY TRÌNH                           → TÌNH HUỐNG SỬ DỤNG
=========================================================================================
"đơn giản hóa|tối ưu|dọn dẹp"                 → Mã nguồn quá phức tạp, khó bảo trì
"hiệu suất|tốc độ"                            → Vấn đề hiệu suất cần tối ưu hóa
"trùng lặp|lặp lại|cải tổ"                    → Có mã nguồn trùng lặp hoặc logic dư thừa
```

```
KHÔNG DÙNG CHO                → CHUYỂN SANG QUY TRÌNH
=========================================================
Tạo tính năng mới             → kế_hoạch.md + lập_trình.md
Phân tích yêu cầu             → phân_tích.md
Thiết kế lại kiến trúc        → tái_cấu_trúc.md
Sửa lỗi                       → lập_trình.md
```

## 📋 KIỂM TRA ĐIỀU KIỆN TIÊN QUYẾT

```
ĐIỀU KIỆN BẮT BUỘC                    → TRẠNG THÁI                          → HÀNH ĐỘNG NẾU THIẾU
=======================================================================================================================
Trạng thái hiện tại được ghi chép     → ✅ Có từ phân_tích.md               → Thực hiện phân_tích.md
Điểm nghẽn hiệu suất đã xác định      → ✅ Đã xác định                      → Xác định điểm nghẽn hiệu suất
Độ phức tạp mã đã được đánh giá       → ✅ Đã đánh giá                      → Đánh giá độ phức tạp mã
Mục tiêu tối ưu đã xác định           → ✅ Đã thiết lập                     → Thiết lập mục tiêu tối ưu
```

## 📋 GIAI ĐOẠN 1: THIẾT LẬP ĐƯỜNG CƠ SỞ

```
BƯỚC THỰC HIỆN            → HÀNH ĐỘNG CỤ THỂ                                → KẾT QUẢ MONG ĐỢI
========================================================================================================
1. Đo lường hiệu suất      → Đo lường hiệu suất hiện tại để có đường cơ sở    → Đường cơ sở hiệu suất
                           → Chạy .\2-auto-build.bat để xác minh trạng thái → Xác minh xây dựng
                           → Đo thời gian xây dựng, bộ nhớ, thời gian phản hồi → Thu thập chỉ số
                           → Ghi chép chỉ số độ phức tạp                     → Đánh giá độ phức tạp

2. Xác định mục tiêu       → Xác định chính xác những gì cần tối ưu hóa     → Mục tiêu tối ưu hóa
                           → Xem xét báo cáo phân tích để xác định điểm nghẽn → Phân tích điểm nghẽn
                           → Ưu tiên mục tiêu theo tác động so với nỗ lực    → Ma trận ưu tiên
                           → Hiệu suất/Độ phức tạp/Dư thừa/Khả năng bảo trì  → Danh mục mục tiêu

3. Thiết kế chiến lược    → Thiết kế chiến lược để đạt mục tiêu tối ưu hóa  → Chiến lược tối ưu hóa
                           → KISS: Đơn giản hóa logic phức tạp              → Kế hoạch đơn giản hóa
                           → DRY: Loại bỏ mã trùng lặp                      → Kế hoạch khử trùng lặp
                           → YAGNI: Loại bỏ tính năng không cần thiết       → Kế hoạch dọn dẹp tính năng
```

## 📋 GIAI ĐOẠN 2: THỰC HIỆN TỐI ỦU

```
BƯỚC THỰC HIỆN            → HÀNH ĐỘNG CỤ THỂ                                → PHƯƠNG PHÁP
========================================================================================================
4. Giảm độ phức tạp       → Giảm độ phức tạp nhận thức của mã               → Giảm lồng nhau
                          → Thay thế if/else sâu bằng trả về sớm           → Trích xuất phương thức
                          → Chia phương thức lớn thành phương thức nhỏ hơn  → Đơn giản hóa điều kiện
                          → Sử dụng biểu thức boolean rõ ràng              → Loại bỏ số ma thuật

5. Loại bỏ dư thừa        → Loại bỏ mã trùng lặp và trừu tượng hóa         → Xác định trùng lặp
                          → Trích xuất chức năng chung                     → Phương thức chia sẻ
                          → Loại bỏ biến, phương thức, lớp không sử dụng   → Dọn dẹp mã
                          → Hợp nhất các mẫu logic tương tự                → Hợp nhất mẫu

6. Tối ưu hóa hiệu suất   → Cải thiện chỉ số hiệu suất                     → Tối ưu hóa bộ nhớ
                          → Giảm tạo đối tượng, sửa rò rỉ bộ nhớ          → Tối ưu hóa CPU
                          → Tối ưu hóa thuật toán, giảm tính toán          → Tối ưu hóa I/O
                          → Xử lý hàng loạt, xử lý bất đồng bộ             → Tối ưu hóa mạng
```

## 📋 GIAI ĐOẠN 3: KIỂM TRA VÀ XÁC THỰC

```
BƯỚC THỰC HIỆN            → HÀNH ĐỘNG CỤ THỂ                                → CHUYỂN GIAO
========================================================================================================
7. Chuyển giao triển khai → Chuyển giao triển khai cho lập_trình.md          → Kế hoạch triển khai
                          → Thay đổi đơn giản hóa đã được thiết kế         → Tài liệu thiết kế
                          → Chỉ số mục tiêu đã được thiết lập              → Tiêu chí thành công
                          → Sẵn sàng cho xử lý lập_trình.md               → Gói tối ưu hóa

8. So sánh hiệu suất      → So sánh hiệu suất trước/sau                    → Báo cáo hiệu suất
                          → Chạy .\2-auto-build.bat sau triển khai        → Xác minh xây dựng
                          → Đo cùng chỉ số như đường cơ sở                 → So sánh chỉ số
                          → Tính toán phần trăm cải thiện                  → Phân tích cải thiện

9. Xác thực UX            → Đảm bảo UX không bị ảnh hưởng                  → Báo cáo xác thực
                          → Kiểm tra thủ công tất cả tính năng bị ảnh hưởng → Kiểm tra tính năng
                          → Xác minh khả năng phản hồi UI                  → Xác thực hiệu suất
                          → Xác nhận không có hồi quy chức năng            → Kiểm tra hồi quy
```

## 🎯 ĐIỀU HƯỚNG QUY TRÌNH

```
CHUYỂN GIAO CHO LẬP_TRÌNH → ĐIỀU KIỆN
=========================================================================================
Thiết kế tối ưu hoàn thành → Chiến lược đơn giản hóa đã được thiết kế
Metrics đã được thiết lập  → Chỉ số đo lường hiệu suất đã rõ ràng
Sẵn sàng triển khai        → Kế hoạch implementation đã sẵn sàng
```

```
TIÊU CHÍ THÀNH CÔNG                         → TRẠNG THÁI
====================================================================
Mã dễ đọc và hiểu hơn                       → ✅ Hoàn thành
Hiệu suất tốt hơn hoặc không đổi            → ✅ Hoàn thành
Ít lỗi hơn                                  → ✅ Hoàn thành
Dễ bảo trì và mở rộng hơn                   → ✅ Hoàn thành
```

## 🚨 QUY TẮC QUAN TRỌNG

```
TUYỆT ĐỐI KHÔNG LÀM        → CHỈ TẬP TRUNG VÀO
==================================================================================
Triển khai mã thực tế     → Thiết kế chiến lược tối ưu hóa
Tạo tính năng mới         → Đo lường hiệu suất và so sánh
Thiết kế lại kiến trúc    → Lập kế hoạch đơn giản hóa
Phân tích sâu             → Định nghĩa tiêu chí xác thực
```

**🎯 Quy trình này biến mã phức tạp thành mã đơn giản, dễ bảo trì mà vẫn giữ nguyên chức năng!**
