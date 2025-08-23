# 🏗️ QUY TRÌNH: TÁI CẤU TRÚC KIẾN TRÚC

## 🎯 VAI TRÒ VÀ TRÁCH NHIỆM

```
TRÁCH NHIỆM      → MÔ TẢ
===================================================================================
Chức năng chính  → CHỈ thiết kế chiến lược tái cấu trúc - KHÔNG triển khai code
Mục tiêu         → Thiết kế kiến trúc mới và chiến lược di chuyển
Kết quả          → Chuyển giao cho kế_hoạch.md để tạo task list chi tiết
```

```
KÍCH HOẠT QUY TRÌNH                           → TÌNH HUỐNG SỬ DỤNG
=========================================================================================
"tái cấu trúc|di chuyển|cải tổ"               → Kiến trúc hiện tại không thể mở rộng
"thay đổi mẫu thiết kế"                       → Cần thay đổi mẫu thiết kế cơ bản
"di chuyển|chuyển đổi"                        → Di chuyển từ hệ thống cũ sang mới
```

```
KHÔNG DÙNG CHO                → CHUYỂN SANG QUY TRÌNH
=========================================================
Dọn dẹp mã nguồn đơn giản     → đơn_giản_hóa.md
Sửa lỗi                       → lập_trình.md
Tối ưu hóa hiệu suất          → đơn_giản_hóa.md
Phát triển tính năng mới      → kế_hoạch.md
```

## 📋 KIỂM TRA ĐIỀU KIỆN TIÊN QUYẾT

```
ĐIỀU KIỆN BẮT BUỘC                    → TRẠNG THÁI                          → HÀNH ĐỘNG NẾU THIẾU
=======================================================================================================================
Kiến trúc hiện tại được ghi chép      → ✅ Có từ phân_tích.md               → Thực hiện phân_tích.md
Điểm đau được xác định                → ✅ Đã xác định                      → Xác định vấn đề kiến trúc
Phụ thuộc được lập bản đồ            → ✅ Đã lập bản đồ                    → Lập bản đồ phụ thuộc
Nợ kỹ thuật được đánh giá             → ✅ Đã đánh giá                      → Đánh giá nợ kỹ thuật
```

## 📋 GIAI ĐOẠN 1: THIẾT KẾ CHIẾN LƯỢC

```
BƯỚC THỰC HIỆN            → HÀNH ĐỘNG CỤ THỂ                                → KẾT QUẢ MONG ĐỢI
========================================================================================================
1. Phạm vi tái cấu trúc   → Xác định chính xác phạm vi tái cấu trúc           → Định nghĩa phạm vi
                          → Cấp thành phần/Mô-đun/Hệ thống/Dữ liệu         → Phân tích tác động
                          → Thay đổi gì so với giữ nguyên gì               → Đánh giá rủi ro
                          → Bán kính tác động và mức độ rủi ro             → Tài liệu phạm vi

2. Kiến trúc mục tiêu     → Thiết kế kiến trúc mới                          → Bản thiết kế kiến trúc
                          → Mẫu thiết kế (MVVM, Repository, v.v.)          → Lựa chọn mẫu
                          → Tách biệt mối quan tâm                         → Thiết kế lớp
                          → Quản lý phụ thuộc và khả năng mở rộng          → Thiết kế thành phần

3. Chiến lược di chuyển   → Chọn phương pháp phù hợp cho di chuyển          → Lựa chọn chiến lược
                          → Đột phá vs Từng bước vs Song song               → So sánh phương pháp
                          → Thời gian, tài nguyên, khả năng chịu rủi ro    → Ma trận quyết định
                          → Đánh giá độ phức tạp                           → Tài liệu chiến lược
```

## 📋 GIAI ĐOẠN 2: LẬP KẾ HOẠCH DI CHUYỂN

```
BƯỚC THỰC HIỆN            → HÀNH ĐỘNG CỤ THỂ                                → SẢN PHẨM BÀN GIAO
========================================================================================================
4. Phân chia giai đoạn    → Chia di chuyển thành các giai đoạn có thể quản lý → Kế hoạch giai đoạn
                          → Nền tảng → Cốt lõi → Tích hợp → Dọn dẹp         → Thời gian giai đoạn
                          → Thời lượng, thành phần, phụ thuộc              → Chi tiết giai đoạn
                          → Tiêu chí thành công và kế hoạch khôi phục       → Danh sách kiểm tra giai đoạn

5. Phân tích phụ thuộc    → Lập bản đồ tất cả phụ thuộc và tác động        → Bản đồ phụ thuộc
                          → Phụ thuộc trực tiếp/gián tiếp/bên ngoài/dữ liệu → Ma trận tác động
                          → Thay đổi đột phá và tác động người dùng         → Đánh giá tác động
                          → Tác động hiệu suất và kiểm tra                 → Phân tích rủi ro

6. Giảm thiểu rủi ro      → Xác định rủi ro và lập kế hoạch giảm thiểu      → Sổ đăng ký rủi ro
                          → Rủi ro kỹ thuật/kinh doanh/thời gian/tài nguyên → Danh mục rủi ro
                          → Xác suất, tác động, giảm thiểu                  → Kế hoạch giảm thiểu
                          → Lập kế hoạch dự phòng                           → Chiến lược ứng phó
```

## 📋 GIAI ĐOẠN 3: CHUẨN BỊ THỰC HIỆN

```
BƯỚC THỰC HIỆN            → HÀNH ĐỘNG CỤ THỂ                                → CHUYỂN GIAO
========================================================================================================
7. Phân chia tác vụ       → Tạo danh sách tác vụ chi tiết cho triển khai     → Mẫu tác vụ
                          → Thiết lập/Triển khai/Kiểm tra/Tài liệu         → Danh mục tác vụ
                          → Thời gian ước tính, phụ thuộc, tiêu chí thành công → Đặc tả tác vụ
                          → Sẵn sàng cho xử lý kế_hoạch.md                 → Gói lập kế hoạch

8. Chuyển giao kế hoạch   → Chuyển giao lập kế hoạch cho kế_hoạch.md       → Tài liệu chiến lược
                          → Chiến lược tái cấu trúc đã thiết kế            → Giai đoạn di chuyển
                          → Phân chia tác vụ đã sẵn sàng                   → Kế hoạch giảm thiểu rủi ro
                          → Sẵn sàng cho lập kế hoạch dự án chi tiết       → Lộ trình triển khai

9. Kiểm tra sẵn sàng      → Đảm bảo sẵn sàng cho giai đoạn triển khai      → Danh sách kiểm tra sẵn sàng
                          → Kiến trúc mục tiêu được xác định rõ ràng       → Tài liệu kiến trúc
                          → Chiến lược di chuyển được chọn và ghi chép      → Xác nhận chiến lược
                          → Phụ thuộc được lập bản đồ và rủi ro được xác định → Đánh giá rủi ro
```

## 🎯 CHUYỂN GIAO KẾ HOẠCH

```
SAU KHI HOÀN THÀNH TÁI CẤU TRÚC   → CHUYỂN GIAO CHO
=========================================================================================
Thiết kế kiến trúc hoàn thành     → kế_hoạch.md để tạo task list chi tiết
Chiến lược di chuyển đã sẵn sàng  → kế_hoạch.md để phân chia tác vụ cụ thể
Đánh giá rủi ro đã hoàn thành     → kế_hoạch.md để lập timeline triển khai
```

```
TIÊU CHÍ THÀNH CÔNG                         → TRẠNG THÁI
====================================================================
Kiến trúc mục tiêu rõ ràng được ghi chép    → ✅ Hoàn thành
Chiến lược di chuyển được chọn với lý do   → ✅ Hoàn thành
Giai đoạn được xác định với tiêu chí thành công → ✅ Hoàn thành
Rủi ro được xác định với kế hoạch giảm thiểu → ✅ Hoàn thành
Sẵn sàng cho giai đoạn lập kế hoạch tác vụ  → ✅ Hoàn thành
```

## 🚨 QUY TẮC QUAN TRỌNG

```
TUYỆT ĐỐI KHÔNG LÀM        → CHỈ TẬP TRUNG VÀO
==================================================================================
Triển khai mã thực tế     → Thiết kế kiến trúc và chiến lược
Tạo tác vụ chi tiết       → Lập kế hoạch di chuyển và phân giai đoạn
Thực hiện phân tích sâu   → Đánh giá rủi ro và giảm thiểu
Tối ưu hóa mã hiện có     → Chuẩn bị cho triển khai
```

**🎯 Quy trình này biến kiến trúc hỗn loạn thành thiết kế sạch, có thể mở rộng với đường dẫn di chuyển rõ ràng!**

## 🚀 HOÀN THÀNH VÀ CHUYỂN GIAO

```
KHI HOÀN THÀNH TÁI_CẤU_TRÚC.MD    → HÀNH ĐỘNG TIẾP THEO
==========================================================================================
✅ Kiến trúc mục tiêu đã thiết kế  → Chuyển sang kế_hoạch.md
✅ Chiến lược di chuyển đã chọn    → Tạo task list chi tiết trong 1t.md
✅ Rủi ro đã được đánh giá         → Lập timeline và phụ thuộc
✅ Sẵn sàng cho triển khai         → TUYỆT ĐỐI KHÔNG code trực tiếp
```

**⚠️ LƯU Ý: Sau tái_cấu_trúc.md, AI PHẢI chuyển sang kế_hoạch.md để tạo task list trước khi lập_trình.md!**
