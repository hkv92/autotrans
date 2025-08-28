# QUY TRÌNH LƯU KINH NGHIỆM - FRAMEWORK LẬP LUẬN MỞ

## 🎯 **MỤC TIÊU**
Tạo kinh nghiệm **TÁI SỬ DỤNG** từ bản chất vấn đề, áp dụng được cho nhiều tình huống tương tự.

## 📋 **KHI NÀO DÙNG**
- Giải quyết vấn đề phức tạp có **nhiều thành phần liên quan**
- Phát hiện **mâu thuẫn thiết kế** hoặc **xung đột logic**
- Tìm ra **pattern chung** từ nhiều vấn đề nhỏ
- Học được **nguyên lý tổng quát** có thể áp dụng rộng

## 🧠 **FRAMEWORK LẬP LUẬN TỪ BẢN CHẤT**

### **BƯỚC 1: PHÂN TÍCH BẢN CHẤT**
#### **🔍 Tìm các THÀNH PHẦN chính**:
- Hệ thống có những **thành phần nào**?
- Mỗi thành phần có **vai trò gì**?
- Chúng **tương tác** như thế nào?

#### **⚡ Tìm các CÁCH THỨC hoạt động**:
- Có bao nhiêu **cách xử lý** khác nhau?
- Mỗi cách **phù hợp** với trường hợp nào?
- Chúng có **xung đột** với nhau không?

#### **🎯 Tìm các VẤN ĐỀ cốt lõi**:
- **Mâu thuẫn** nào giữa các thành phần?
- **Thiếu sót** nào trong thiết kế?
- **Không đồng bộ** ở đâu?

### **BƯỚC 2: KHÁI QUÁT HÓA VẤN ĐỀ**
#### **📊 Tạo MÔ HÌNH tổng quát**:
- Vấn đề này thuộc **dạng nào**? (Ví dụ: "Nhiều cách xử lý không đồng bộ")
- **Pattern chung** là gì? (Ví dụ: "A và B xử lý cùng dữ liệu nhưng khác logic")
- **Nguyên lý** nào bị vi phạm? (Ví dụ: "Single Source of Truth")

#### **🔄 Tìm các TÌNH HUỐNG tương tự**:
- Vấn đề này có thể xuất hiện ở **đâu khác**?
- **Dấu hiệu** nhận biết là gì?
- **Điều kiện** nào tạo ra vấn đề này?

### **BƯỚC 3: GIẢI PHÁP TỔNG QUÁT**
#### **⚡ Nguyên tắc giải quyết**:
- **Nguyên lý** nào cần áp dụng?
- **Chiến lược** tổng quát là gì?
- **Thứ tự** ưu tiên như thế nào?

#### **🛠️ Các kỹ thuật cụ thể**:
- **Kỹ thuật** nào hiệu quả nhất?
- **Cách triển khai** ra sao?
- **Lưu ý** gì khi áp dụng?

### **BƯỚC 4: BÀI HỌC TỔNG QUÁT**
#### **🎯 Nguyên lý quan trọng**:
- **Quy luật** nào được rút ra?
- **Mindset** nào cần thay đổi?
- **Cách tư duy** mới là gì?

#### **🔄 Khả năng áp dụng**:
- **Lĩnh vực** nào có thể dùng?
- **Dấu hiệu** để nhận biết tình huống tương tự?
- **Cách điều chỉnh** cho từng trường hợp?

## 📝 **TEMPLATE KINH NGHIỆM MỞ**

### **Template tổng quát**:
```
## [NGÀY] - [TÊN KINH NGHIỆM TỔNG QUÁT]

**🔍 BẢN CHẤT VẤN ĐỀ**: [Mô tả bản chất - không chỉ triệu chứng]

### **🧩 PHÂN TÍCH THÀNH PHẦN**:
- **Thành phần A**: [Vai trò và cách hoạt động]
- **Thành phần B**: [Vai trò và cách hoạt động]
- **Mâu thuẫn**: [Xung đột giữa A và B]

### **⚡ CÁC CÁCH XỬ LÝ**:
1. **Cách 1**: [Phù hợp với trường hợp nào]
2. **Cách 2**: [Phù hợp với trường hợp nào]
3. **Vấn đề**: [Tại sao không đồng bộ]

### **🎯 MÔ HÌNH TỔNG QUÁT**:
**Pattern**: [Tên pattern - ví dụ: "Nhiều đường xử lý không đồng bộ"]
**Nguyên lý**: [Nguyên lý bị vi phạm - ví dụ: "Single Source of Truth"]
**Dấu hiệu**: [Cách nhận biết vấn đề tương tự]

### **✅ GIẢI PHÁP TỔNG QUÁT**:
**Nguyên tắc**: [Nguyên tắc giải quyết]
**Kỹ thuật**: [Kỹ thuật cụ thể có thể áp dụng]
**Triển khai**: [Cách triển khai trong trường hợp cụ thể]

### **🔄 ÁP DỤNG RỘNG**:
**Lĩnh vực**: [UI, API, Database, etc.]
**Tình huống**: [Khi nào gặp pattern tương tự]
**Điều chỉnh**: [Cách thích ứng cho từng trường hợp]

---
```

## 🎯 **NGUYÊN TẮC VIẾT KINH NGHIỆM MỞ**

### **TƯ DUY TỔNG QUÁT**:
- **Từ cụ thể lên trừu tượng**: Bắt đầu từ vấn đề cụ thể → Tìm pattern chung
- **Từ triệu chứng đến bản chất**: Không chỉ mô tả "cái gì" mà tìm hiểu "tại sao"
- **Từ giải pháp đến nguyên lý**: Không chỉ "làm thế nào" mà hiểu "nguyên tắc gì"

### **PHÂN TÍCH SÂU**:
- **Tách thành phần**: Chia vấn đề thành các thành phần độc lập
- **Tìm mối quan hệ**: Hiểu cách các thành phần tương tác
- **Phát hiện mâu thuẫn**: Tìm xung đột, không đồng bộ, thiếu sót

### **KHÁI QUÁT HÓA**:
- **Đặt tên pattern**: Tạo tên gọi cho dạng vấn đề
- **Rút nguyên lý**: Tìm quy luật, nguyên tắc bị vi phạm
- **Mở rộng áp dụng**: Nghĩ đến các lĩnh vực khác có thể gặp

### **THỰC TẾ VÀ CỤ THỂ**:
- **Có ví dụ minh họa**: Dùng trường hợp cụ thể để giải thích
- **Có code/kỹ thuật**: Đưa ra giải pháp có thể triển khai
- **Có cách nhận biết**: Dấu hiệu để phát hiện vấn đề tương tự

## 📂 **QUY TRÌNH THỰC HIỆN**

### **BƯỚC 1: PHÂN TÍCH BẢN CHẤT**
Dùng framework lập luận ở trên để hiểu sâu vấn đề

### **BƯỚC 2: KHÁI QUÁT HÓA**
Tìm pattern chung, đặt tên, rút nguyên lý

### **BƯỚC 3: VIẾT KINH NGHIỆM MỞ**
Dùng template tổng quát, tập trung vào khả năng tái sử dụng

### **BƯỚC 4: LƯU VÀO 1kn.md**
- Ghi LÊN ĐẦU file (kinh nghiệm mới nhất trên cùng)
- Cách các kinh nghiệm bằng dấu `---`

### **BƯỚC 5: KIỂM TRA TÁI SỬ DỤNG**
- **Có áp dụng được cho vấn đề khác không?**
- **Có ai khác hiểu và dùng được không?**
- **Có thiếu thông tin để khái quát hóa không?**

## ✅ **HOÀN THÀNH**
Kinh nghiệm **MỞ** đã được lưu, có thể áp dụng cho nhiều tình huống tương tự!
