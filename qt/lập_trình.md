# 🔧 QUY TRÌNH: SỬA ĐỔI MÃ NGUỒN

## 🎯 VAI TRÒ VÀ TRÁCH NHIỆM

```
TRÁCH NHIỆM      → MÔ TẢ
===================================================================================
Chức năng chính  → CHỈ thực thi thay đổi mã nguồn - KHÔNG phân tích hay lập kế hoạch
Mục tiêu         → Triển khai giải pháp đã được thiết kế
```

```
KÍCH HOẠT QUY TRÌNH                           → TÌNH HUỐNG SỬ DỤNG
=========================================================================================
"sửa mã nguồn|sửa lỗi|triển khai"             → Đã có kế hoạch rõ ràng về những gì cần làm
"thêm tính năng"                              → Sẵn sàng thực hiện sửa đổi mã nguồn thực tế
"triển khai|lập trình"                        → Cần triển khai giải pháp đã được thiết kế
```

```
KHÔNG DÙNG CHO                → CHUYỂN SANG QUY TRÌNH
=========================================================
Phân tích yêu cầu             → phân_tích.md
Thiết kế kiến trúc            → tái_cấu_trúc.md
Lập kế hoạch dự án            → kế_hoạch.md
Chiến lược tối ưu hóa         → đơn_giản_hóa.md
```

## 📋 KIỂM TRA ĐIỀU KIỆN TIÊN QUYẾT

```
ĐIỀU KIỆN BẮT BUỘC                    → TRẠNG THÁI                          → HÀNH ĐỘNG NẾU THIẾU
=======================================================================================================================
Yêu cầu rõ ràng                       → ✅ Có từ phân_tích.md               → Thực hiện phân_tích.md
Kế hoạch triển khai                   → ✅ Có từ kế_hoạch.md/tái_cấu_trúc.md → Thực hiện kế_hoạch.md
Tiêu chí thành công được xác định     → ✅ Đã xác định                      → Xác định tiêu chí thành công
Phạm vi công việc được giới hạn       → ✅ Đã giới hạn                      → Giới hạn phạm vi công việc
```

## 📋 GIAI ĐOẠN 1: CHUẨN BỊ

```
BƯỚC THỰC HIỆN               → HÀNH ĐỘNG CỤ THỂ                                → CÔNG CỤ HỖ TRỢ
===============================================================================================================
1. Xem xét kế hoạch triển khai → Xem lại yêu cầu từ quy trình trước                  → Tài liệu
                              → Hiểu tiêu chí thành công                              → Phân tích
                              → Xác định tệp cần sửa đổi                             → codebase-retrieval
                              → Ước tính độ phức tạp                                  → Đánh giá

2. Điều tra mã hiện tại       → Đọc mã hiện có cẩn thận                              → view
                              → Hiểu mẫu và quy ước                                  → codebase-retrieval
                              → Xác định điểm tích hợp                               → diagnostics
                              → Lập bản đồ cách tiếp cận xử lý lỗi                   → view + diagnostics
```

## 📋 GIAI ĐOẠN 2: THỰC HIỆN

```
BƯỚC THỰC HIỆN            → NGUYÊN TẮC VÀ QUY TRÌNH                                → KẾT QUẢ MONG ĐỢI
========================================================================================================
3. Triển khai mã          → Tuân theo mẫu hiện có + Thay đổi từng bước nhỏ           → Mã hoạt động
                          → Quy ước đặt tên rõ ràng + Xử lý lỗi phù hợp           → Dễ bảo trì
                          → Bắt đầu với thay đổi đơn giản nhất                     → Ít rủi ro
                          → Kiểm tra từng thay đổi + Thêm chú thích và tài liệu    → Chất lượng cao

4. Kiểm tra đơn vị        → Kiểm tra từng thành phần + Bao phủ trường hợp biên    → Độ bao phủ cao
                          → Xác minh điểm tích hợp                                → Tích hợp ổn định
                          → Viết kiểm tra cho chức năng mới                       → An toàn hồi quy
                          → Đường dẫn vui + Trường hợp biên + Trường hợp lỗi      → Toàn diện

5. Kiểm tra tích hợp      → Kiểm tra quy trình đầu cuối + Xác minh tương tác UI   → UX hoạt động
                          → Kiểm tra lưu trữ dữ liệu + Xác thực cuộc gọi API ngoài → Tính toàn vẹn dữ liệu
                          → Quy trình người dùng vẫn hoạt động + Hiệu suất không giảm → Hiệu suất ổn định
                          → Xử lý lỗi + Bảo mật nguyên vẹn                        → Bảo mật tốt
```

## 📋 GIAI ĐOẠN 3: KIỂM TRA VÀ TRIỂN KHAI

```
BƯỚC THỰC HIỆN            → TIÊU CHÍ KIỂM TRA                   → HÀNH ĐỘNG CỤ THỂ                    → SẢN PHẨM BÀN GIAO
========================================================================================================
6. Xem xét mã & Chất lượng → Mã tuân theo quy ước dự án            → Danh sách tự kiểm tra              → Mã chất lượng
                          → Không có giá trị mã hóa cứng        → Sử dụng cấu hình                   → Dễ bảo trì
                          → Xử lý lỗi phù hợp                  → Chú thích giải thích logic phức tạp → Tài liệu đầy đủ
                          → Không còn mã gỡ lỗi                → Đánh giá chỉ số chất lượng         → Chuẩn lập trình

7. Hiệu suất & Bảo mật    → Giám sát sử dụng bộ nhớ            → Đo thời gian phản hồi               → Báo cáo hiệu suất
                          → Kiểm tra tải nếu áp dụng           → Kiểm tra sử dụng tài nguyên        → Báo cáo bảo mật
                          → Xác thực đầu vào                   → Xác thực/ủy quyền                  → Danh sách kiểm tra bảo mật
                          → Mã hóa dữ liệu + Ngăn chèn SQL     → Xem xét bảo mật                    → Quét lỗ hổng

8. Kiểm tra chấp nhận     → Kiểm tra tình huống người dùng thực → Xác minh UI/UX không bị hỏng        → Báo cáo UAT
                          → Kiểm tra yêu cầu khả năng tiếp cận → Xác thực logic kinh doanh          → Phản hồi người dùng
                          → Tất cả yêu cầu người dùng được đáp ứng → Không hồi quy tính năng hiện có → Ký duyệt chấp nhận
                          → Hiệu suất chấp nhận được           → Thông báo lỗi thân thiện người dùng → Danh sách kiểm tra UAT

9. Xây dựng & Triển khai  → 🚨 BẮT BUỘC: .\2-auto-build.bat    → Xây dựng hoàn thành không lỗi       → Gói triển khai
                          → Tất cả kiểm tra đều vượt qua       → Không có cảnh báo được đưa ra      → Kết quả kiểm tra
                          → Ứng dụng khởi động thành công      → Kiểm tra ứng dụng đầu cuối         → Hướng dẫn triển khai
                          → Kiểm tra nhật ký lỗi              → Xác nhận sẵn sàng triển khai       → Ghi chú phát hành
```

## 🎯 ĐIỀU HƯỚNG QUY TRÌNH

```
CHUYỂN GIAO HOÀN THÀNH    → ĐIỀU KIỆN
=========================================================================================
Hoàn thành triển khai     → Code đã được test và build thành công
Tài liệu đã cập nhật     → README và comments đã được cập nhật
Sẵn sàng cho production   → Tất cả tiêu chí thành công đã đạt được
```

```
TIÊU CHÍ THÀNH CÔNG                         → TRẠNG THÁI
====================================================================
Tất cả yêu cầu được triển khai             → ✅ Hoàn thành
Kiểm tra vượt qua (đơn vị + tích hợp + UAT) → ✅ Hoàn thành
Xây dựng thành công                        → ✅ Hoàn thành
Hiệu suất chấp nhận được                   → ✅ Hoàn thành
Không có hồi quy được đưa ra               → ✅ Hoàn thành
```

## 🚨 QUY TẮC QUAN TRỌNG

```
TUYỆT ĐỐI PHẢI LÀM        → CHỈ TẬP TRUNG VÀO
==================================================================================
Chạy .\2-auto-build.bat   → Sau mọi thay đổi mã
Tuân theo mẫu hiện có    → Tính nhất quán với cơ sở mã
Kiểm tra sớm và thường xuyên → Đảm bảo chất lượng
```

**🎯 Quy trình này biến kế hoạch thành mã hoạt động với đảm bảo chất lượng và an toàn!**
