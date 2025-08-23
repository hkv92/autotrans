# 📋 QUY TRÌNH: TỐI ƯU HÓA ĐỊNH DẠNG BẢNG ASCII

## 🎯 VAI TRÒ VÀ TRÁCH NHIỆM

```
TRÁCH NHIỆM          → MÔ TẢ
=================================================================================
Chức năng chính      → Tối ưu hóa định dạng bảng ASCII trong file Markdown
Mục tiêu             → Tạo bảng chuẩn, dễ đọc, chuyên nghiệp
```

```
KÍCH HOẠT QUY TRÌNH      → TÌNH HUỐNG SỬ DỤNG
=====================================================================
"tối ưu bảng ASCII"      → Cần cải thiện định dạng bảng hiện có
"căn chỉnh bảng"         → Bảng không thẳng hàng, khó đọc
"định dạng lại bảng"     → Cần áp dụng chuẩn định dạng mới
```

## 🛠️ CHUẨN BỊ TRƯỚC KHI BẮT ĐẦU

```
CÔNG CỤ CẦN THIẾT        → MỤC ĐÍCH SỬ DỤNG                      → GHI CHÚ
====================================================================================
view tool                → Đọc file và kiểm tra nội dung        → Luôn đọc real-time
str-replace-editor       → Chỉnh sửa từng bảng riêng biệt       → Không dùng save-file
Giấy và bút (tư duy)     → Ghi chép tính toán trung gian        → Tránh nhầm lẫn
Mindset kiên nhẫn        → Đo đạc chính xác từng ký tự          → Không ước lượng
```

```
NGUYÊN TẮC TUYỆT ĐỐI    → MÔ TẢ                                 → HẬU QUẢ NẾU VI PHẠM
====================================================================================
Đọc file real-time       → Luôn dùng view tool trước khi sửa    → Sửa sai nội dung
Đo chính xác từng ký tự  → Đếm thủ công, không ước lượng       → Tính toán sai
Kiểm tra sau mỗi bảng    → Xem kết quả ngay sau khi sửa        → Lỗi tích lũy
Tuân thủ công thức +5    → Không được tự ý thay đổi            → Bảng không chuẩn
```

## 🧮 CÔNG THỨC TÍNH TOÁN CHI TIẾT

### **Bước 1: Đo chiều rộng từng cột chính xác**

```
BƯỚC ĐO CHIỀU RỘNG CỘT                    → HÀNH ĐỘNG CỤ THỂ                           → VÍ DỤ MINH HỌA
=======================================================================================================
1. Liệt kê TẤT CẢ nội dung trong cột     → Ghi ra từng dòng text trong cột            → "TRÁCH NHIỆM", "Chức năng chính"
2. Đếm ký tự TỪNG dòng riêng biệt        → Dùng công cụ đếm hoặc đếm thủ công         → "TRÁCH NHIỆM" = 12, "Chức năng chính" = 16
3. Tìm dòng có ký tự NHIỀU NHẤT          → So sánh tất cả số đã đếm                   → 16 > 12 → chọn 16
4. Cộng CHÍNH XÁC +5 padding            → Lấy số lớn nhất + 5                        → 16 + 5 = 21
5. Ghi chép kết quả cho từng cột         → Lưu lại để tính tổng                       → Cột 1 = 21, Cột 2 = 59
```

### **Bước 2: Tính tổng chiều rộng bảng**

```
THÀNH PHẦN TÍNH TOÁN        → CÔNG THỨC                          → VÍ DỤ TÍNH TOÁN
========================================================================================
Cột 1                       → Nội dung dài nhất + 5             → 16 + 5 = 21
Cột 2                       → Nội dung dài nhất + 5             → 54 + 5 = 59
Cột 3 (nếu có)              → Nội dung dài nhất + 5             → 27 + 5 = 32
Ký tự phân cách             → " → " = 3 ký tự                   → 3 (cho 2 cột)
                            → " → " × 2 = 6 ký tự               → 6 (cho 3 cột)
Tổng chiều rộng bảng        → Cột1 + Cột2 + Cột3 + Phân cách   → 21+59+3 = 83
```

## 📐 CÔNG THỨC CĂN CHỈNH DỌC CHI TIẾT

```
CÔNG THỨC CĂN CHỈNH DỌC                   → CÁCH TÍNH                                  → KIỂM TRA
=======================================================================================================
Xác định chiều rộng cột đã tính          → Từ bước trước: Cột 1 = 21 ký tự           → Ghi chép rõ ràng
Đếm ký tự nội dung thực tế               → "TRÁCH NHIỆM" = 12 ký tự                  → Đếm chính xác
Tính khoảng cách cần thêm                → 21 - 12 = 9 khoảng cách                   → Phép trừ đơn giản
Áp dụng khoảng cách vào text             → "TRÁCH NHIỆM" + 9 spaces = 21 ký tự       → Đếm lại để kiểm tra
Lặp lại cho TẤT CẢ dòng trong cột        → Mỗi dòng phải kết thúc ở vị trí 21        → Kiểm tra từng dòng
```

## 🔍 QUY TRÌNH THỰC HIỆN TUẦN TỰ

```
BƯỚC THỰC HIỆN                     → HÀNH ĐỘNG CỤ THỂ                      → CÔNG CỤ
=============================================================================================
1. Phân tích từng bảng riêng       → Xác định ranh giới bảng               → view
                                   → Đếm số cột trong bảng                 → Quan sát
                                   → Liệt kê tất cả nội dung từng cột      → Ghi chép

2. Đo độ dài nội dung              → Đếm ký tự từng dòng trong cột         → Tính toán
                                   → Tìm nội dung dài nhất mỗi cột         → So sánh
                                   → Ghi chép độ dài tối đa                → Lưu trữ

3. Tính chiều rộng tối ưu          → Áp dụng công thức +5 padding          → Công thức
                                   → Tính tổng chiều rộng bảng             → Cộng tổng
                                   → Xác định độ dài đường phân cách       → Đếm ký tự =

4. Căn chỉnh dọc nội dung          → Căn trái tất cả nội dung cột          → str-replace
                                   → Thẳng hàng theo vị trí cột            → Khoảng cách
                                   → Xử lý dòng trống với padding          → Căn chỉnh

5. Áp dụng định dạng mới           → Sử dụng str-replace-editor            → Chỉnh sửa
                                   → Kiểm tra kết quả từng bảng            → Xem lại
                                   → Sửa lỗi nếu cần thiết                 → Điều chỉnh
```

## 📊 VÍ DỤ MINH HỌA ĐẦY ĐỦ

### **Ví dụ 1: Đo chiều rộng từng bước (Bảng 2 cột)**

**Bước 1: Liệt kê nội dung**
```
Cột 1: "TRÁCH NHIỆM", "Chức năng chính", "Mục tiêu"
Cột 2: "MÔ TẢ", "Tối ưu hóa định dạng bảng ASCII trong file Markdown", "Tạo bảng chuẩn, dễ đọc, chuyên nghiệp"
```

**Bước 2: Đếm ký tự từng dòng**
```
Cột 1: "TRÁCH NHIỆM" = 12, "Chức năng chính" = 16, "Mục tiêu" = 8 → Dài nhất = 16
Cột 2: "MÔ TẢ" = 5, "Tối ưu hóa..." = 52, "Tạo bảng..." = 37 → Dài nhất = 52
```

**Bước 3: Áp dụng công thức +5**
```
Cột 1: 16 + 5 = 21 ký tự
Cột 2: 52 + 5 = 57 ký tự
Phân cách: 3 ký tự
Tổng: 21 + 57 + 3 = 81 ký tự
```

### **Ví dụ 2: Căn chỉnh dọc từng bước**

**Trước khi căn chỉnh:**
```
TRÁCH NHIỆM → MÔ TẢ
Chức năng chính → Tối ưu hóa định dạng bảng ASCII trong file Markdown
```

**Tính toán khoảng cách:**
```
"TRÁCH NHIỆM" = 12 ký tự, cần 21 → thêm 9 khoảng cách
"Chức năng chính" = 16 ký tự, cần 21 → thêm 5 khoảng cách
```

**Sau khi căn chỉnh:**
```
TRÁCH NHIỆM          → MÔ TẢ
=================================================================================
Chức năng chính      → Tối ưu hóa định dạng bảng ASCII trong file Markdown
Mục tiêu             → Tạo bảng chuẩn, dễ đọc, chuyên nghiệp
```

## ✅ CHECKLIST KIỂM TRA NGHIÊM NGẶT

```
CHECKLIST KIỂM TRA TỪNG BẢNG              → CÁCH THỰC HIỆN                             → TIÊU CHÍ PASS/FAIL
=======================================================================================================
Đếm tổng số bảng trong file               → Quét toàn bộ file, đếm khối ```           → Ghi chép số chính xác
Kiểm tra công thức +5 cho từng bảng       → Đo lại nội dung dài nhất + 5              → Sai lệch = 0 ký tự
Đếm ký tự đường phân cách                 → Đếm số ký tự = trên mỗi bảng              → Bằng tổng chiều rộng tính toán
Kiểm tra căn chỉnh dọc từng cột           → Đếm ký tự từ đầu dòng đến →               → Tất cả dòng = chiều rộng cột
Kiểm tra tất cả dòng trống                → Dòng trống phải căn chỉnh đúng vị trí     → Khoảng cách = chiều rộng cột 1
So sánh với bảng mẫu chuẩn                → Đối chiếu với template hoàn hảo           → Trùng khớp 100%
```

## 🎯 TIÊU CHÍ CHẤT LƯỢNG CUỐI CÙNG

```
TIÊU CHÍ ĐÁNH GIÁ                → CHUẨN CHẤP NHẬN
==============================================================
Công thức +5 padding được áp dụng → ✅ Tất cả cột
Căn chỉnh dọc hoàn hảo            → ✅ Thẳng hàng 100%
Đường phân cách chính xác         → ✅ Đúng tổng chiều rộng
Nội dung căn trái nhất quán       → ✅ Tất cả dòng
Xử lý dòng trống đúng cách        → ✅ Căn chỉnh đúng vị trí
```

## 🚨 XỬ LÝ LỖI VÀ DEBUG

### **Các lỗi thường gặp và cách phát hiện**

```
LOẠI LỖI                       → CÁCH PHÁT HIỆN                             → CÁCH SỬA CHÍNH XÁC
=======================================================================================================
Tính toán sai chiều rộng cột   → Đường phân cách không khớp tổng tính toán  → Đo lại từng nội dung, cộng lại +5
Căn chỉnh dọc sai lệch         → Nội dung không thẳng hàng khi nhìn         → Đếm lại khoảng cách từng dòng
Bỏ sót bảng trong file         → Số bảng kiểm tra < số bảng thực tế          → Quét lại toàn bộ file bằng view
Áp dụng sai công thức +5       → Kết quả không khớp với ví dụ mẫu          → Kiểm tra lại từng phép cộng
Dòng trống không căn chỉnh     → Dòng trống không thẳng với cột 1           → Thêm khoảng cách = chiều rộng cột 1
```

### **Quy trình debug từng bước**

```
BƯỚC DEBUG                     → HÀNH ĐỘNG CỤ THỂ                           → KẾT QUẢ MONG ĐỢI
=======================================================================================================
1. Phát hiện có lỗi            → So sánh với template chuẩn                 → Xác định loại lỗi
2. Cô lập bảng có lỗi          → Kiểm tra từng bảng riêng biệt              → Tìm ra bảng sai
3. Phân tích nguyên nhân       → Áp dụng bảng "Các lỗi thường gặp"          → Hiểu tại sao sai
4. Sửa lỗi theo đúng công thức → Làm lại từ đầu cho bảng đó                → Bảng hoàn hảo
5. Kiểm tra lại toàn bộ        → Chạy lại checklist nghiêm ngặt             → Không còn lỗi
```

## 📋 CHECKLIST HOÀN THÀNH CUỐI CÙNG

```
BƯỚC KIỂM TRA                            → TRẠNG THÁI
============================================================
Đã phân tích tất cả bảng trong file      → [ ]
Đã tính toán chiều rộng theo công thức   → [ ]
Đã căn chỉnh dọc tất cả nội dung         → [ ]
Đã kiểm tra đường phân cách              → [ ]
Đã xử lý dòng trống                      → [ ]
Đã chạy quy trình debug                  → [ ]
Đã so sánh với template chuẩn            → [ ]
Đã kiểm tra kết quả cuối cùng            → [ ]
```

**🎯 Template này đảm bảo tính nhất quán và chất lượng cao cho việc tối ưu hóa bảng ASCII trong tất cả file Markdown!**
