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

### 🔍 Bước 1: Điều tra yêu cầu người dùng
- **Đọc kỹ yêu cầu** và tìm từ khóa chính
- **Xác định yêu cầu ẩn** bằng cách đặt câu hỏi thám tử
- **Ghi chép hiện trạng** mà người dùng mô tả
- **Công cụ hỗ trợ**: Phân tích ngôn ngữ tự nhiên

### 🗺️ Bước 2: Lập bản đồ trạng thái hiện tại
- **Lập bản đồ chức năng hiện có** bằng codebase-retrieval
- **Xác định thành phần liên quan** bằng cách xem tệp
- **Ghi chép hành vi thực tế** so với mong đợi của người dùng
- **Công cụ hỗ trợ**: codebase-retrieval, view, diagnostics

### 📊 Bước 3: Xác định vấn đề cần giải quyết
- **So sánh trạng thái hiện tại** với mong đợi của người dùng
- **Phân loại vấn đề** theo mức độ nghiêm trọng (🔥 Khẩn cấp, ⚠️ Quan trọng, 💡 Tối ưu)
- **Ghi chép chi tiết vấn đề** với bằng chứng cụ thể
- **Kết quả**: Danh sách vấn đề cụ thể cần giải quyết

## 📋 GIAI ĐOẠN 2: PHÂN TÍCH KỸ THUẬT

### 🏗️ Bước 4: Phân tích kiến trúc mã sâu
- **Truy vết luồng mã** từ giao diện → logic → dữ liệu
- **Xác định lớp và giao diện** liên quan đến vấn đề
- **Lập sơ đồ phụ thuộc** và mối quan hệ giữa các thành phần
- **Ghi chép các mẫu thiết kế** đang được sử dụng
- **Kết quả**: Bản đồ kiến trúc, danh sách thành phần, sơ đồ phụ thuộc, mô tả mẫu thiết kế

### 🔄 Bước 5: Truy vết luồng dữ liệu
- **Truy vết dữ liệu** từ đầu vào đến đầu ra
- **Xác định điểm chuyển đổi** dữ liệu quan trọng
- **Lập sơ đồ xử lý lỗi** hiện tại
- **Ghi chép tác động phụ** có thể xảy ra
- **Kết quả**: Sơ đồ luồng dữ liệu, điểm chuyển đổi, sơ đồ xử lý lỗi, danh sách tác động phụ

### ⚡ Bước 6: Phân tích hiệu suất
- **Đo lường chỉ số hiệu suất** hiện tại
- **Xác định thao tác chậm** và điểm nghẽn
- **Kiểm tra mẫu sử dụng bộ nhớ**
- **Phân tích cuộc gọi mạng** và nhập/xuất
- **Kết quả**: Báo cáo hiệu suất, danh sách điểm nghẽn, phân tích bộ nhớ, báo cáo nhập/xuất

## 📋 GIAI ĐOẠN 3: BÁO CÁO PHÂN TÍCH

### 📸 Bước 7: Thu thập bằng chứng
- **Chụp màn hình** hành vi hiện tại của ứng dụng
- **Sao chép đoạn mã** quan trọng liên quan đến vấn đề
- **Thu thập thông báo lỗi** và nhật ký hệ thống
- **Đo lường hiệu suất** với số liệu cụ thể
- **Kết quả**: Thư mục bằng chứng, tệp ví dụ mã, tệp nhật ký, báo cáo chỉ số

### 📋 Bước 8: Tạo báo cáo phân tích
- **Tóm tắt yêu cầu** người dùng và tình trạng hiện tại
- **Trình bày kết quả kỹ thuật** đã phân tích
- **Liệt kê vấn đề đã xác định** với mức ưu tiên rõ ràng
- **CHỈ MÔ TẢ HIỆN TRẠNG** - KHÔNG đưa ra giải pháp hay khuyến nghị
- **Kết quả**: Báo cáo phân tích hoàn chỉnh

## 📊 MẪU BÁO CÁO PHÂN TÍCH

### **📝 TÓM TẮT**
- **Yêu cầu người dùng**: [Mô tả yêu cầu gốc]
- **Tình trạng hiện tại**: [Mô tả trạng thái hiện tại]
- **Vấn đề chính**: [Vấn đề cốt lõi đã phát hiện]

### **🔧 KẾT QUẢ KỸ THUẬT**
- **Kiến trúc**: [Mô tả kiến trúc hiện tại]
- **Phụ thuộc**: [Danh sách phụ thuộc quan trọng]
- **Hiệu suất**: [Số liệu hiệu suất đo được]

### **🚨 VẤN ĐỀ ĐÃ XÁC ĐỊNH**
- **🔥 Khẩn cấp**: [Vấn đề cần sửa ngay]
- **⚠️ Quan trọng**: [Vấn đề cần sửa sớm]
- **💡 Tối ưu**: [Vấn đề có thể cải thiện]

## 🎯 CHUYỂN GIAO CHO QUY TRÌNH TIẾP THEO

**Phân tích.md CHỈ xác định vấn đề - KHÔNG đưa ra giải pháp**

Dựa trên loại vấn đề đã xác định, chuyển sang quy trình phù hợp:
- **Tính năng mới hoặc thay đổi lớn** → chuyển sang kế_hoạch.md
- **Vấn đề hiệu suất** → chuyển sang đơn_giản_hóa.md
- **Kiến trúc cần thay đổi** → chuyển sang tái_cấu_trúc.md
- **Lỗi rõ ràng, giải pháp đơn giản** → chuyển sang lập_trình.md

## ✅ TIÊU CHÍ THÀNH CÔNG

- ✅ **Yêu cầu người dùng được hiểu rõ ràng**: Biết chính xác người dùng muốn gì
- ✅ **Tình trạng hiện tại được ghi chép đầy đủ**: Có bằng chứng cụ thể về hiện trạng
- ✅ **Tất cả vấn đề được xác định và phân loại**: Danh sách vấn đề với mức ưu tiên
- ✅ **Kiến trúc kỹ thuật được lập sơ đồ**: Hiểu rõ cấu trúc mã hiện tại
- ✅ **Báo cáo phân tích hoàn chỉnh**: Tài liệu phân tích đầy đủ
- ✅ **Quy trình tiếp theo được xác định**: Biết chuyển sang quy trình nào

## 🚨 QUY TẮC QUAN TRỌNG PHẢI NHỚ

### ❌ TUYỆT ĐỐI KHÔNG LÀM
- **Thiết kế giải pháp** - đó là việc của kế_hoạch.md
- **Viết triển khai mã** - đó là việc của lập_trình.md
- **Đưa ra đề xuất tối ưu hóa** - đó là việc của đơn_giản_hóa.md
- **Tạo kế hoạch dự án** - đó là việc của kế_hoạch.md

### ✅ CHỈ TẬP TRUNG VÀO
- **Hiểu biết và điều tra** vấn đề thực tế
- **Ghi chép và thu thập bằng chứng** cụ thể
- **Xác định vấn đề cần giải quyết** với bằng chứng
- **Chuẩn bị chuyển giao** cho quy trình tiếp theo

**🎯 Nhiệm vụ duy nhất: Biến yêu cầu mơ hồ thành danh sách vấn đề cụ thể với bằng chứng kỹ thuật vững chắc!**
