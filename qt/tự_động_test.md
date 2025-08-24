# 🧪 QUY TRÌNH: TỰ ĐỘNG KIỂM THỬ

## 🎯 **MỤC ĐÍCH**
Tự động kiểm thử ứng dụng autoTrans sau khi sửa đổi mã nguồn để đảm bảo chất lượng và phát hiện lỗi sớm.

## ⚡ **KHI NÀO DÙNG**
- Người dùng yêu cầu: "tự động test", "test bằng Unit-Tests", "Unit-Tests test",

## ✅ **KHÔNG TỰ ĐỘNG KÍCH HOẠT SAU CÁC QUY TRÌNH**
- phân_tích.md → kế_hoạch.md → lập_trình.md
- học_hỏi.md → phân_tích.md → kế_hoạch.md → lập_trình.md
- phân_tích.md → tái_cấu_trúc.md → kế_hoạch.md → lập_trình.md
- đơn_giản_hóa.md → phân_tích.md → kế_hoạch.md → lập_trình.md

## ❌ **KHÔNG KÍCH HOẠT KHI**
- Chỉ sửa tệp quy trình qt/ (không ảnh hưởng mã nguồn)
- Chỉ sửa tệp markdown/tài liệu
- Chỉ sửa tệp cấu hình không ảnh hưởng logic

## 🚨 **ĐIỀU KIỆN TIÊN QUYẾT**
- ✅ Mã nguồn đã được sửa đổi (từ lập_trình.md)
- ✅ Biên dịch thành công (đã build trong lập_trình.md)
- ✅ Khung kiểm thử Unit-Tests khả dụng trong dự án

## 📋 **BƯỚC 1: XÁC ĐỊNH KỊCH BẢN TEST CỤ THỂ**

### **🎯 Nguyên tắc: CHỈ TEST NHỮNG GÌ VỪA SỬA**
- Đọc task description để hiểu chính xác tính năng đã thay đổi
- Xác định Unit-Tests test cases liên quan trực tiếp đến code vừa sửa
- **Bỏ qua** tất cả test cases không liên quan để tiết kiệm thời gian

### **🔍 Cách xác định test cases phù hợp:**
1. **Đọc task list** để biết chức năng vừa sửa
2. **Tìm trong Unit-Tests/** các test file có tên liên quan
3. **Chỉ chạy** test methods liên quan đến thay đổi mã
4. **Ưu tiên** test cases cho chức năng cốt lõi vừa sửa

## 📋 **BƯỚC 2: CHẠY TEST TARGETED**

### **🏗️ Build và chạy Unit-Tests tests**
**⚙️ Vị trí & Lệnh**:
- **Vị trí**: Tìm file **run-tests.bat** trong dự án
- **Lệnh**: `start run-tests.bat`
- **Terminal**: Windows CMD (không phải bash)

1. **Build dự án Unit-Tests** trước khi chạy test
2. **Chạy chỉ test cases đã xác định** ở bước 1
3. **Thu thập logs chi tiết** cho analysis
4. **Giám sát exceptions** và crashes

### **📊 Phân tích kết quả**
1. **Xác định test failures** và root cause
2. **Phân loại vấn đề**: Nghiêm trọng / Lớn / Nhỏ
3. **Trích xuất actionable information** để fix
4. **Tạo report** với specific findings

## 📋 **BƯỚC 3: XỬ LÝ KẾT QUẢ**

### **🔧 Nếu có test failures:**
1. **Phân tích lỗi** để xác định có phải do code changes không
2. **Sửa lỗi nghiêm trọng** ngay lập tức nếu có thể
3. **Chạy lại test** để verify fix
4. **Document** các vấn đề không thể fix ngay

### **📝 Báo cáo cuối cùng:**
1. **Tóm tắt test results**: Passed/Failed/Skipped
2. **Liệt kê issues** được phát hiện và status
3. **Đánh giá impact** của code changes
4. **Khuyến nghị** next steps nếu cần

## ✅ **TIÊU CHÍ THÀNH CÔNG**
- Tất cả test cases liên quan đến code changes đều pass
- Không có critical issues được phát hiện
- Chức năng vừa sửa hoạt động đúng như mong đợi
- Không có regression trong existing functionality
- Tất cả issues được document rõ ràng

## 🚨 **QUY TẮC QUAN TRỌNG**
- **Build trước test**: Đảm bảo app có thể chạy
- **Log tất cả kết quả**: Để analysis và debug
- **Fix critical issues ngay**: Không để lỗi nghiêm trọng tồn tại
- **Focus on changed code**: Chỉ test những gì vừa sửa

## 🎯 **KỊCH BẢN TEST ƯU TIÊN THEO NHIỆM VỤ**

| **Loại nhiệm vụ** | **Test cases ưu tiên** |
|-------------------|------------------------|
| **Shortcut Capture** | ShortcutCaptureTests, Focus Management Tests |
| **Translation** | Translation workflow, Language detection |
| **UI Changes** | Application lifecycle, UI interaction tests |
| **Settings** | Settings persistence, Configuration tests |
| **Performance** | Memory usage, Response time tests |

**🎯 Quy trình này đảm bảo test hiệu quả và targeted cho từng loại thay đổi mã nguồn!**
