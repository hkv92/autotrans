# 🔍 QUY TRÌNH: PHÂN TÍCH SÂU

## 🎯 VAI TRÒ VÀ TRÁCH NHIỆM

```
TRÁCH NHIỆM        → MÔ TẢ
===============================================================================
Chức năng chính    → CHỈ phân tích và hiểu biết - KHÔNG đưa ra giải pháp
Mục tiêu           → Điều tra sâu, thu thập bằng chứng, hiểu rõ vấn đề
```

```
KÍCH HOẠT QUY TRÌNH              → TÌNH HUỐNG SỬ DỤNG
===============================================================================
"phân tích sâu|hiểu tính năng"   → Cần hiểu rõ cơ sở mã nguồn trước thay đổi
"phân tích chi tiết"             → Gặp lỗi phức tạp cần điều tra
"hiểu kiến trúc"                 → Muốn hiểu kiến trúc tính năng hiện có
```

```
KHÔNG DÙNG CHO                 → CHUYỂN SANG QUY TRÌNH
==========================================================
Thiết kế giải pháp mới         → kế_hoạch.md
Triển khai thay đổi mã nguồn   → lập_trình.md
Tối ưu hóa hiệu suất           → đơn_giản_hóa.md
Tái cấu trúc kiến trúc         → tái_cấu_trúc.md
```

## 📋 GIAI ĐOẠN 1: HIỂU YÊU CẦU

```
BƯỚC THỰC HIỆN                    → HÀNH ĐỘNG CỤ THỂ                            → CÔNG CỤ HỖ TRỢ
=======================================================================================================================
1. Điều tra yêu cầu người dùng    → Đọc kỹ yêu cầu, tìm từ khóa chính           → Phân tích ngôn ngữ
                                  → Xác định yêu cầu ẩn                         → Đặt câu hỏi thám tử
                                  → Ghi chép tiêu chí thành công                 → Mẫu phân tích

2. Lập bản đồ trạng thái hiện tại → Lập bản đồ chức năng hiện có                → codebase-retrieval
                                  → Xác định thành phần liên quan                → xem tệp
                                  → Ghi chép hành vi so với mong đợi             → chẩn đoán

3. Xác định vấn đề cần giải quyết → So sánh trạng thái hiện tại với mong đợi      → Danh sách vấn đề cụ thể
                                  → Phân loại vấn đề theo mức độ nghiêm trọng   → Bảng ưu tiên khẩn cấp
                                  → Ước tính độ khó và thời gian fix            → Kế hoạch hành động
```

## 📋 GIAI ĐOẠN 2: PHÂN TÍCH KỸ THUẬT

```
BƯỚC THỰC HIỆN               → HÀNH ĐỘNG CỤ THỂ                                → KẾT QUẢ MONG ĐỢI
===============================================================================================================
4. Phân tích kiến trúc mã sâu → Truy vết luồng mã giao diện→logic→dữ liệu        → Bản đồ kiến trúc
                              → Xác định lớp, giao diện                         → Danh sách thành phần
                              → Lập sơ đồ phụ thuộc và mối quan hệ              → Sơ đồ phụ thuộc
                              → Ghi chép các mẫu thiết kế                       → Mô tả mẫu thiết kế

5. Truy vết luồng dữ liệu     → Truy vết dữ liệu từ đầu vào đến đầu ra          → Sơ đồ luồng dữ liệu
                              → Xác định điểm chuyển đổi                        → Điểm chuyển đổi
                              → Lập sơ đồ xử lý lỗi                             → Sơ đồ xử lý lỗi
                              → Ghi chép tác động phụ                           → Danh sách tác động phụ

6. Phân tích hiệu suất        → Đo lường chỉ số hiệu suất                       → Báo cáo hiệu suất
                              → Xác định thao tác chậm                          → Danh sách điểm nghẽn
                              → Kiểm tra mẫu sử dụng bộ nhớ                     → Phân tích bộ nhớ
                              → Phân tích cuộc gọi mạng và nhập/xuất            → Báo cáo nhập/xuất
```

## 📋 GIAI ĐOẠN 3: BÁO CÁO

```
BƯỚC THỰC HIỆN            → HÀNH ĐỘNG CỤ THỂ                          → SẢN PHẨM BÀN GIAO
========================================================================================================
7. Thu thập bằng chứng   → Chụp màn hình hành vi hiện tại            → Thư mục bằng chứng
                         → Đoạn mã quan trọng                        → Tệp ví dụ mã
                         → Thông báo lỗi và nhật ký                  → Tệp nhật ký
                         → Đo lường hiệu suất                        → Báo cáo chỉ số

8. Tạo báo cáo phân tích → Tóm tắt yêu cầu và tình trạng             → Báo cáo phân tích
                         → Kết quả kỹ thuật                          → Kết quả kỹ thuật
                         → Vấn đề đã xác định với mức ưu tiên       → Danh sách vấn đề cần fix
                         → Khuyến nghị cho bước tiếp theo            → Hướng dẫn tiếp theo
```

```
MẪU BÁO CÁO PHÂN TÍCH      → NỘI DUNG
==========================================================================================
TÓM TẮT                    → Yêu cầu người dùng + Tình trạng hiện tại + Vấn đề chính
KẾT QUẢ KỸ THUẬT           → Kiến trúc + Phụ thuộc + Hiệu suất
VẤN ĐỀ CẦN GIẢI QUYẾT      → 🔥 Khẩn cấp + ⚠️ Quan trọng + 💡 Tối ưu (theo mức ưu tiên)
KHUYẾN NGHỊ                → Bước tiếp theo + Độ phức tạp + Rủi ro
```

```
CHUYỂN GIAO QUY TRÌNH → ĐIỀU KIỆN                             → QUY TRÌNH TIẾP THEO
==============================================================================================
Cần lập kế hoạch      → Tính năng mới hoặc thay đổi lớn       → kế_hoạch.md
Cần tối ưu hóa        → Vấn đề hiệu suất                      → đơn_giản_hóa.md
Cần tái cấu trúc      → Kiến trúc cần thay đổi                → tái_cấu_trúc.md
Sửa lỗi đơn giản      → Lỗi rõ ràng, giải pháp đơn giản       → lập_trình.md
```

```
TIÊU CHÍ THÀNH CÔNG                         → TRẠNG THÁI
====================================================================
Yêu cầu người dùng được hiểu rõ ràng        → ✅ Hoàn thành
Tình trạng hiện tại được ghi chép đầy đủ    → ✅ Hoàn thành
Tất cả vấn đề được xác định và phân loại    → ✅ Hoàn thành
Kiến trúc kỹ thuật được lập sơ đồ           → ✅ Hoàn thành
Báo cáo phân tích hoàn chỉnh                → ✅ Hoàn thành
Quy trình tiếp theo được xác định           → ✅ Hoàn thành
```

## 🚨 QUY TẮC QUAN TRỌNG

```
TUYỆT ĐỐI KHÔNG LÀM                         → CHỈ TẬP TRUNG VÀO
===========================================================================================================
Thiết kế giải pháp                          → Hiểu biết và điều tra
Viết triển khai mã                          → Ghi chép và thu thập bằng chứng
Đưa ra đề xuất tối ưu hóa                   → Xác định vấn đề cần giải quyết
Tạo kế hoạch dự án                          → Chuẩn bị chuyển giao cho quy trình tiếp theo
```

**🎯 Quy trình này biến yêu cầu mơ hồ thành danh sách vấn đề cụ thể cần giải quyết với bằng chứng kỹ thuật vững chắc!**
