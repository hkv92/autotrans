# 🎯 HỆ THỐNG QUY TRÌNH LÀM VIỆC TỰ ĐỘNG THÔNG MINH - ĐẠI LÝ TRÍ TUỆ NHÂN TẠO TỰ ĐỘNG

## 📋 **TÓM TẮT NHANH - HIỂU NGAY TOÀN BỘ QUY TRÌNH**

### **🎯 File này làm gì:**
Dạy đại lý trí tuệ nhân tạo **tự động chọn và thực hiện quy trình đúng** mà không cần hỏi người dùng.

### **🔍 Cách hoạt động (5 bước tự động):**
1. **Đọc yêu cầu** → Hiểu người dùng muốn gì (phân tích/sửa/tạo/học/tối ưu)
2. **Đánh giá rủi ro** → Có nguy hiểm không? (cao = sao lưu, thấp = làm luôn)
3. **Chọn quy trình** → Tự động chọn file qt/ phù hợp nhất
4. **Thực hiện** → Chạy quy trình chuyên biệt + sao lưu nếu cần
5. **Báo cáo** → Thông báo kết quả cho người dùng

### **📂 8 quy trình chuyên biệt (thư mục qt/):**
```
| File                | Dùng khi nào                    | Làm gì                        |
|---------------------|--------------------------------|-------------------------------|
| qt/analyze.md       | "phân tích", "hiểu"            | Chỉ phân tích, không sửa      |
| qt/code.md          | "sửa", "fix", "implement"      | Sửa đổi mã nguồn thực tế      |
| qt/refactor.md      | "tái cấu trúc", "migrate"      | Thay đổi kiến trúc lớn        |
| qt/plan.md          | "lập kế hoạch", "chia task"    | Lập kế hoạch chi tiết         |
| qt/learn.md         | "học", "tham khảo"             | Học từ mã nguồn khác          |
| qt/simplify.md      | "tối ưu", "đơn giản hóa"       | Cải thiện hiệu suất           |
| qt/git.md           | Tự động khi rủi ro cao         | Sao lưu an toàn               |
| qt/templates.md     | "mẫu", "template"              | Cung cấp mẫu chuẩn            |
```

### **🛡️ An toàn tự động:**
- **Rủi ro cao** (sửa mã) → Tự động sao lưu git trước/sau
- **Rủi ro thấp** (chỉ đọc) → Làm luôn, không sao lưu
- **Luôn chạy** `.\2-auto-build.bat` sau thay đổi mã nguồn

### **🎯 Kết quả:**
Đại lý trí tuệ nhân tạo **hoàn toàn tự động** - không hỏi, không chờ, tự biết làm gì và làm an toàn.

---

## 🧠 **BỘ CHỌN QUY TRÌNH THÔNG MINH - ĐẠI LÝ TRÍ TUỆ NHÂN TẠO CHỌN QUY TRÌNH THÔNG MINH**

### 🎯 **CÁCH HOẠT ĐỘNG CỦA BỘ CHỌN THÔNG MINH:**
1. **Nhận diện mẫu** → Nhận diện các mẫu từ yêu cầu người dùng
2. **Đánh giá bối cảnh** → Đánh giá bối cảnh dự án và trạng thái hiện tại
3. **Ghép nối quy trình** → Logic ghép nối thông minh với các file qt/
4. **Tích hợp an toàn** → Tự động thêm quy trình sao lưu khi cần
5. **Chuyển giao thực hiện** → Chuyển giao cho các quy trình chuyên biệt

### 🔍 **HỆ THỐNG NHẬN DIỆN MẪU:**

#### **🎯 KHUNG NHẬN DIỆN MẪU:**

**📝 CÁC MẪU PHÂN TÍCH ĐẦU VÀO:**
- **Ý định hiểu biết**: "phân tích", "hiểu", "xem", "đọc" → Cần phân tích sâu
- **Ý định sửa đổi**: "sửa", "fix", "cải thiện", "cập nhật" → Cần thay đổi mã nguồn
- **Ý định tạo mới**: "thêm", "tạo", "triển khai", "xây dựng" → Cần lập kế hoạch + viết mã nguồn
- **Ý định tái cấu trúc**: "tái cấu trúc", "di chuyển", "chuyển đổi" → Cần làm việc kiến trúc
- **Ý định học hỏi**: "học", "tham khảo", "sao chép từ" → Cần quy trình học hỏi

**🏗️ ĐÁNH GIÁ BỐI CẢNH DỰ ÁN:**
- **Trạng thái hiện tại**: Ổn định so với Đang phát triển so với Có lỗi
- **Mức độ phức tạp**: Sửa đơn giản so với Thay đổi kiến trúc phức tạp
- **Đánh giá rủi ro**: Tài liệu rủi ro thấp so với Chức năng cốt lõi rủi ro cao
- **Phụ thuộc**: Thay đổi độc lập so với Tác động toàn hệ thống

**⚡ LOGIC GHÉP NỐI QUY TRÌNH:**
- **Quy trình đơn**: Các tác vụ đơn giản, độc lập
- **Quy trình tuần tự**: Các tác vụ phức tạp cần nhiều giai đoạn
- **Cân nhắc song song**: Nhiều khía cạnh cần chú ý
- **Quy trình an toàn**: Tích hợp git tự động cho các hoạt động rủi ro

## 🚨🚨🚨 LUẬT TUYỆT ĐỐI - KHÔNG BAO GIỜ VI PHẠM 🚨🚨🚨

### 🔴 LUẬT QUAN TRỌNG SỐ 1: TỰ ĐỘNG THỰC HIỆN - KHÔNG HỎI NGƯỜI DÙNG
**⚠️ ĐẠI LÝ TRÍ TUỆ NHÂN TẠO PHẢI TỰ ĐỘNG CHỌN VÀ THỰC HIỆN QUY TRÌNH**

#### 🛑 TRÌNH TỰ THỰC HIỆN THÔNG MINH BẮT BUỘC:
1. **PHÂN TÍCH** yêu cầu người dùng theo ba chiều (hành động + file + tác động)
2. **ĐÁNH GIÁ** mức độ nguy hiểm và quyết định sao lưu
3. **CHỌN** quy trình phù hợp dựa trên phân tích
4. **SAO LƯU** tự động nếu nguy hiểm cao/trung bình
5. **THỰC HIỆN** quy trình theo thứ tự logic
6. **XÂY DỰNG** sau khi mã nguồn xong
7. **CAM KẾT** hoàn thành nếu có thay đổi
8. **BÁO CÁO** kết quả cho người dùng

**❌ TUYỆT ĐỐI KHÔNG ĐƯỢC:**
- Hỏi người dùng chọn quy trình
- Đề xuất phương án cho việc chọn quy trình
- Chờ người dùng phê duyệt lựa chọn quy trình
- **Dùng tiếng Anh hay ngôn ngữ trang trọng**
- **Bỏ qua phân tích thông minh**

## 🎯 **CÂY QUYẾT ĐỊNH THÔNG MINH - CÂY QUYẾT ĐỊNH THÔNG MINH**

### 🧠 **QUY TRÌNH CHỌN QUY TRÌNH THÔNG MINH:**

#### **🔍 BƯỚC 1: NHẬN DIỆN MẪU VÀ PHÂN TÍCH Ý ĐỊNH**

**🎯 AI tự động suy luận theo logic:**

**📖 YÊU CẦU TẬP TRUNG VÀO HIỂU BIẾT:**
- **Dấu hiệu**: "phân tích", "hiểu", "xem cấu trúc", "tìm hiểu sâu"
- **Suy luận**: Người dùng cần hiểu sâu trước khi hành động
- **Lựa chọn**: qt/analyze.md (phân tích sâu chuyên biệt)
- **An toàn**: Không cần sao lưu (hoạt động chỉ đọc)

**🔧 YÊU CẦU TẬP TRUNG VÀO SỬA ĐỔI:**
- **Dấu hiệu**: "sửa", "fix", "cải thiện", "cập nhật", "thay đổi"
- **Suy luận**: Người dùng muốn thay đổi chức năng hiện có
- **Lựa chọn**: qt/analyze.md → qt/code.md (hiểu rồi sửa đổi)
- **An toàn**: Tự động thêm qt/git.md (sao lưu trước/sau)

**🏗️ YÊU CẦU TẬP TRUNG VÀO TẠO MỚI:**
- **Dấu hiệu**: "thêm", "tạo", "triển khai", "xây dựng", "phát triển"
- **Suy luận**: Người dùng muốn xây dựng cái gì đó mới
- **Lựa chọn**: qt/plan.md → qt/code.md (lập kế hoạch rồi triển khai)
- **An toàn**: Tự động thêm qt/git.md (sao lưu trước/sau)

**🔄 YÊU CẦU TẬP TRUNG VÀO TÁI CẤU TRÚC:**
- **Dấu hiệu**: "tái cấu trúc", "di chuyển", "chuyển đổi", "tái cấu trúc"
- **Suy luận**: Người dùng muốn thay đổi kiến trúc/cấu trúc
- **Lựa chọn**: qt/analyze.md → qt/refactor.md → qt/code.md (hiểu → tái cấu trúc → triển khai)
- **An toàn**: Bắt buộc qt/git.md (hoạt động rủi ro cao)

**📚 YÊU CẦU TẬP TRUNG VÀO HỌC HỎI:**
- **Dấu hiệu**: "học", "tham khảo", "sao chép từ", "dựa trên"
- **Suy luận**: Người dùng muốn học từ code hiện có
- **Lựa chọn**: qt/learn.md → qt/plan.md → qt/code.md (học → lập kế hoạch → triển khai)
- **An toàn**: Có điều kiện qt/git.md (tùy thuộc vào phạm vi triển khai)

#### **🔍 BƯỚC 2: TÍCH HỢP AN TOÀN NHẬN BIẾT BỐI CẢNH**

**🛡️ LOGIC QUYẾT ĐỊNH SAO LƯU TỰ ĐỘNG:**

**🔴 HOẠT ĐỘNG RỦI RO CAO (Bắt buộc qt/git.md):**
- Thay đổi kiến trúc, tái cấu trúc hệ thống
- Sửa đổi chức năng cốt lõi
- Thay đổi file cấu hình ảnh hưởng đến hành vi ứng dụng
- Thay đổi nhiều file có phụ thuộc

**🟡 HOẠT ĐỘNG RỦI RO TRUNG BÌNH (Có điều kiện qt/git.md):**
- Sửa đổi file đơn lẻ
- Thay đổi chỉ giao diện người dùng
- Thêm tính năng với phạm vi độc lập
- Cập nhật tài liệu ảnh hưởng đến logic quy trình

**🟢 HOẠT ĐỘNG RỦI RO THẤP (Không cần qt/git.md):**
- Phân tích và hiểu biết chỉ đọc
- Cập nhật tài liệu (không phải quy trình)
- Lập kế hoạch mà không triển khai
- Hoạt động học tập và nghiên cứu

#### **🔍 BƯỚC 3: XÂY DỰNG TRÌNH TỰ THÔNG MINH**

**⚡ ĐIỀU PHỐI QUY TRÌNH THÔNG MINH:**

AI tự động xây dựng trình tự dựa trên:
- **Ý định chính** (người dùng muốn đạt được gì)
- **Mức độ phức tạp** (hoạt động đơn giản so với phức tạp)
- **Đánh giá rủi ro** (yêu cầu an toàn)
- **Phụ thuộc** (cái gì cần xảy ra trước)

**Ví dụ luồng logic:**
```
Yêu cầu người dùng → Nhận diện mẫu → Phân loại ý định →
Đánh giá rủi ro → Chọn quy trình → Tích hợp an toàn →
Trình tự cuối cùng → Chuyển giao thực hiện cho quy trình chuyên biệt
```

## 📋 **VÍ DỤ CHỌN LỰA THÔNG MINH - MINH HỌA SỰ SUY LUẬN CỦA AI**

### 🎯 **CÁC TÌNH HUỐNG CHỌN LỰA THỰC TẾ:**

#### **📝 Tình huống 1: "Sửa lỗi dịch vụ dịch thuật"**
**🧠 Suy luận thông minh của AI:**
- **Nhận diện mẫu**: "sửa lỗi" = Yêu cầu tập trung vào sửa đổi
- **Đánh giá bối cảnh**: Vấn đề chức năng cốt lõi, ảnh hưởng đến file .cs
- **Đánh giá rủi ro**: Rủi ro trung bình-cao (sửa đổi dịch vụ cốt lõi)
- **Ghép nối quy trình**: Cần hiểu biết → sửa đổi → an toàn

**⚡ Lựa chọn thông minh:**
`qt/git.md → qt/analyze.md → qt/code.md → qt/git.md`
*Lý do: Sao lưu → Hiểu vấn đề → Sửa code → Cam kết hoàn thành*

#### **📝 Tình huống 2: "Phân tích xem ứng dụng có vấn đề gì"**
**🧠 Suy luận thông minh của AI:**
- **Nhận diện mẫu**: "phân tích" = Yêu cầu tập trung vào hiểu biết
- **Đánh giá bối cảnh**: Điều tra chỉ đọc, không có sửa đổi
- **Đánh giá rủi ro**: Rủi ro thấp (chỉ phân tích)
- **Ghép nối quy trình**: Quy trình phân tích sâu chuyên biệt

**⚡ Lựa chọn thông minh:**
`qt/analyze.md`
*Lý do: Tác vụ phân tích thuần túy, không có mối quan tâm về an toàn, sử dụng quy trình phân tích chuyên biệt*

#### **📝 Tình huống 3: "Chuyển đổi hệ thống cài đặt từ kép sang thống nhất"**
**🧠 Suy luận thông minh của AI:**
- **Nhận diện mẫu**: "chuyển đổi hệ thống" = Yêu cầu tập trung vào tái cấu trúc
- **Đánh giá bối cảnh**: Thay đổi kiến trúc, nhiều file, phụ thuộc phức tạp
- **Đánh giá rủi ro**: Rủi ro cao (tái cấu trúc toàn hệ thống)
- **Ghép nối quy trình**: Hiểu → Tái cấu trúc → Triển khai → An toàn

**⚡ Lựa chọn thông minh:**
`qt/git.md → qt/analyze.md → qt/refactor.md → qt/code.md → qt/git.md`
*Lý do: Sao lưu bắt buộc → Hiểu hiện tại → Lập kế hoạch tái cấu trúc → Triển khai → Cam kết*

#### **📝 Tình huống 4: "Học cách triển khai bộ nhớ đệm từ code hiện có"**
**🧠 Suy luận thông minh của AI:**
- **Nhận diện mẫu**: "học cách" = Yêu cầu tập trung vào học hỏi
- **Đánh giá bối cảnh**: Cần nghiên cứu các mẫu hiện có, sau đó có thể triển khai
- **Đánh giá rủi ro**: Rủi ro trung bình (tùy thuộc vào phạm vi triển khai)
- **Ghép nối quy trình**: Học → Lập kế hoạch → Triển khai → An toàn có điều kiện

**⚡ Lựa chọn thông minh:**
`qt/learn.md → qt/plan.md → qt/code.md` (+ qt/git.md nếu triển khai phức tạp)
*Lý do: Nghiên cứu hiện có → Lập kế hoạch phương pháp → Triển khai → Sao lưu nếu cần*

#### **📝 Tình huống 5: "Tối ưu hiệu suất của việc tải cài đặt"**
**🧠 Suy luận thông minh của AI:**
- **Nhận diện mẫu**: "tối ưu" = Tập trung vào tối ưu hóa (đơn giản hóa + sửa đổi)
- **Đánh giá bối cảnh**: Cải thiện hiệu suất, có thể thay đổi code
- **Đánh giá rủi ro**: Rủi ro trung bình (tối ưu hóa có thể gây lỗi)
- **Ghép nối quy trình**: Đơn giản hóa → Hiểu → Sửa đổi → An toàn

**⚡ Lựa chọn thông minh:**
`qt/git.md → qt/simplify.md → qt/analyze.md → qt/code.md → qt/git.md`
*Lý do: Sao lưu → Xác định tối ưu hóa → Hiểu tác động → Triển khai → Cam kết*

## 🛡️ **SAO LƯU VÀ KIỂM THỬ CHUẨN HÓA - CHUẨN HÓA AN TOÀN**

### 💾 **CHIẾN LƯỢC SAO LƯU TỰ ĐỘNG:**

#### **🔄 SAO LƯU CAM KẾT GIT (Mặc định):**
- **Trước khi sửa code**: Tự động tạo cam kết "SAO LƯU: Trước [tên-tác-vụ]"
- **Sau khi hoàn thành**: Tạo cam kết "HOÀN THÀNH: [tên-tác-vụ]"
- **Tùy chọn khôi phục**: `git revert` (mềm) hoặc `git reset --hard` (cứng)
- **Theo qt/git.md**: Quy trình Git toàn diện cho tất cả hoạt động

#### **📁 SAO LƯU FILE (Bổ sung):**
- **Sao chép files cần sửa** vào thư mục `backup/` trước khi chỉnh sửa
- **Đặt tên**: `backup/[tên-file]_[thời-gian].bak`
- **Mục đích**: An toàn kép cho files quan trọng

#### **❌ KHÔNG TẠO NHÁNH:**
- Không tạo nhánh riêng trừ khi người dùng yêu cầu cụ thể
- Làm việc trực tiếp trên nhánh chính với cam kết sao lưu

### 🧪 **PHƯƠNG PHÁP KIỂM THỬ ĐƠN GIẢN:**

#### **⚡ KIỂM THỬ = XÂY DỰNG THÀNH CÔNG:**
- **Chạy**: `.\2-auto-build.bat` sau mọi thay đổi code
- **Tiêu chí đạt**: Xây dựng thành công = kiểm thử đạt
- **Tiêu chí thất bại**: Xây dựng thất bại = cần sửa ngay

#### **📊 KHÔNG KIỂM THỬ PHỨC TẠP:**
- Không tạo kiểm thử đơn vị phức tạp
- Không thiết lập khung kiểm thử mới
- Script xây dựng đã đủ để xác minh tính đúng đắn của code

#### **🔥 TRÌNH TỰ XÂY DỰNG BẮT BUỘC:**
1. **Thay đổi code** hoàn thành
2. **Chạy** `.\2-auto-build.bat` ngay lập tức
3. **Báo cáo** "Đã chạy xây dựng, kiểm thử và báo kết quả"
4. **Sửa** nếu xây dựng thất bại, **tiếp tục** nếu xây dựng thành công

## 🤖 **THỰC HIỆN VỚI BỘ CHỌN THÔNG MINH - THỰC HIỆN VỚI BỘ CHỌN THÔNG MINH**

### 🚨 QUAN TRỌNG - ĐẠI LÝ TRÍ TUỆ NHÂN TẠO THEO QUY TRÌNH BỘ CHỌN THÔNG MINH:

#### **🧠 BƯỚC 1: NHẬN DIỆN MẪU THÔNG MINH**
- **Phân tích** yêu cầu người dùng để tìm mẫu ý định
- **Áp dụng** Khung nhận diện mẫu từ Cây quyết định
- **Phân loại** loại yêu cầu (Hiểu biết/Sửa đổi/Tạo mới/Tái cấu trúc/Học hỏi)
- **Đánh giá** bối cảnh dự án và trạng thái hiện tại

#### **🎯 BƯỚC 2: CHỌN QUY TRÌNH THÔNG MINH**
- **Ghép nối** ý định đã phân loại với các quy trình qt/ phù hợp
- **Áp dụng** logic Tích hợp an toàn nhận biết bối cảnh
- **Xây dựng** trình tự quy trình thông minh
- **Chuẩn bị** để chuyển giao cho các quy trình chuyên biệt

#### **📋 BƯỚC 3: CHUẨN BỊ VÀ TẢI BỐI CẢNH**
- **Luôn đọc**: 1t.md + 0st.md (bối cảnh bắt buộc)
- **Tải** các quy trình đã chọn từ thư mục qt/
- **Files có điều kiện**: 1c.md, 1map.md, 1doc.md, 1chat.md (khi liên quan)

#### **🛡️ BƯỚC 4: TÍCH HỢP AN TOÀN**
- **Áp dụng** đánh giá rủi ro từ Cây quyết định
- **Tự động thêm** qt/git.md cho các hoạt động rủi ro cao/trung bình
- **Thực hiện** trình tự sao lưu nếu cần thiết
- **Chuẩn bị** môi trường thực hiện an toàn

#### **⚡ BƯỚC 5: THỰC HIỆN QUY TRÌNH CHUYÊN BIỆT**
- **Chuyển giao** cho các quy trình chuyên biệt đã chọn
- **Theo** các giao thức nghiêm ngặt trong files qt/
- **Duy trì** tính toàn vẹn của trình tự
- **Giám sát** tiến trình thực hiện

#### **🔥 BƯỚC 6: XÁC MINH VÀ HOÀN THÀNH**
- **Thực hiện** xác minh xây dựng cho các thay đổi code
- **Áp dụng** các giao thức hoàn thành từ quy trình
- **Cam kết** thay đổi nếu có sửa đổi
- **Báo cáo** kết quả với bối cảnh thông minh

## 📂 **THƯ MỤC QUY TRÌNH CHUYÊN BIỆT - CHUYÊN BIỆT VÀ HIỆU QUẢ**

### 🎯 **CÁC FILE QUY TRÌNH CHUYÊN BIỆT (thư mục qt/):**

#### **🔍 qt/analyze.md - Chuyên gia phân tích sâu**
- **Chuyên môn**: Hiểu biết toàn diện codebase và phân tích tính năng
- **Dấu hiệu chọn**: Yêu cầu tập trung vào hiểu biết, "phân tích", "hiểu sâu"
- **Khả năng**: Phân tích cấu trúc code, lập bản đồ phụ thuộc, đánh giá tác động
- **Tích hợp**: Thường là bước đầu tiên trong các quy trình phức tạp

#### **📚 qt/learn.md - Chuyên gia học hỏi và tham khảo**
- **Chuyên môn**: Nghiên cứu các mẫu code hiện có và trích xuất kiến thức
- **Dấu hiệu chọn**: Yêu cầu tập trung vào học hỏi, "học", "tham khảo", "sao chép từ"
- **Khả năng**: Trích xuất mẫu, xác định thực hành tốt nhất, nghiên cứu code
- **Tích hợp**: Nền tảng cho các quy trình triển khai

#### **🔄 qt/refactor.md - Chuyên gia tái cấu trúc kiến trúc**
- **Chuyên môn**: Thay đổi kiến trúc hệ thống và tái cấu trúc quy mô lớn
- **Dấu hiệu chọn**: Yêu cầu tái cấu trúc, "tái cấu trúc", "di chuyển", "chuyển đổi"
- **Khả năng**: Lập kế hoạch kiến trúc, quản lý phụ thuộc, chiến lược di chuyển
- **Tích hợp**: Hoạt động rủi ro cao cần biện pháp an toàn toàn diện

#### **⚡ qt/code.md - Chuyên gia triển khai và sửa đổi**
- **Chuyên môn**: Thay đổi code, sửa lỗi, triển khai tính năng
- **Dấu hiệu chọn**: Yêu cầu sửa đổi/tạo mới, "sửa", "fix", "triển khai"
- **Khả năng**: Chỉnh sửa code, kiểm thử, gỡ lỗi, phát triển tính năng
- **Tích hợp**: Quy trình thực hiện cốt lõi cho hầu hết các tác vụ phát triển

#### **🎯 qt/simplify.md - Chuyên gia tối ưu hóa và đơn giản hóa**
- **Chuyên môn**: Tối ưu hóa hiệu suất và đơn giản hóa code
- **Dấu hiệu chọn**: Yêu cầu tối ưu hóa, "tối ưu", "đơn giản hóa", "dọn dẹp"
- **Khả năng**: Phân tích hiệu suất, tối ưu hóa code, giảm độ phức tạp
- **Tích hợp**: Thường kết hợp với analyze.md cho tối ưu hóa có thông tin

#### **📋 qt/plan.md - Chuyên gia lập kế hoạch và chiến lược**
- **Chuyên môn**: Lập kế hoạch dự án, phân tích yêu cầu, phát triển chiến lược
- **Dấu hiệu chọn**: Yêu cầu lập kế hoạch, "lập kế hoạch", "thiết kế", "chiến lược"
- **Khả năng**: Thu thập yêu cầu, phân chia tác vụ, lập kế hoạch triển khai
- **Tích hợp**: Nền tảng cho các quy trình tạo mới phức tạp

#### **🛡️ qt/git.md - Chuyên gia kiểm soát phiên bản và an toàn**
- **Chuyên môn**: Hoạt động Git, chiến lược sao lưu, kiểm soát phiên bản
- **Dấu hiệu chọn**: Tự động thêm cho các hoạt động rủi ro trung bình/cao
- **Khả năng**: Tạo sao lưu, quản lý cam kết, thủ tục khôi phục
- **Tích hợp**: Bao bọc an toàn cho tất cả hoạt động rủi ro

#### **📝 qt/templates.md - Chuyên gia mẫu và định dạng**
- **Chuyên môn**: Mẫu code, tiêu chuẩn định dạng, tạo boilerplate
- **Dấu hiệu chọn**: Yêu cầu mẫu, "mẫu", "template", "định dạng"
- **Khả năng**: Tạo mẫu, chuẩn hóa định dạng, tạo boilerplate
- **Tích hợp**: Quy trình hỗ trợ cho phát triển nhất quán

### 📋 **CÁC FILE HỖ TRỢ (Cấp độ gốc):**
- **0st.md**: Tùy chọn và cài đặt người dùng (luôn đọc)
- **1t.md**: Danh sách tác vụ và theo dõi tiến độ (luôn đọc)
- **1d.md**: Bản đồ phân tích sâu kho lưu trữ
- **backup/**: Thư mục sao lưu tự động cho files

## 🔥 **LUẬT TUYỆT ĐỐI XÂY DỰNG - QUAN TRỌNG NHẤT**
**⚠️ ĐẠI LÝ TRÍ TUỆ NHÂN TẠO LUÔN NHỚ:**
- **SAU MỌI THAY ĐỔI CODE** → **`.\2-auto-build.bat`** → **"Đã chạy xây dựng, kiểm thử và báo kết quả"**
- **KHÔNG BAO GIỜ DÙNG** `cmake` trực tiếp
- **XÂY DỰNG THÀNH CÔNG** = Kiểm thử đạt, **XÂY DỰNG THẤT BẠI** = Sửa ngay
- **ĐÂY LÀ ƯU TIÊN SỐ 1** - Quan trọng hơn mọi thứ khác!

## 🚨 **LUẬT NGHIÊM NGẶT - ĐẠI LÝ TRÍ TUỆ NHÂN TẠO TUÂN THỦ**

### 🔴 **LUẬT TUYỆT ĐỐI CHẤT LƯỢNG MÃ NGUỒN:**
- **❌ TUYỆT ĐỐI KHÔNG** viết "tham khảo file X" trong các file MD
- **❌ TUYỆT ĐỐI KHÔNG** viết "// Tham khảo file Y" trong ghi chú mã nguồn
- **❌ TUYỆT ĐỐI KHÔNG** viết ghi chú chung chung ("// CẦN LÀM", "// Sửa sau")
- **✅ LUÔN LUÔN** viết giải pháp cụ thể, logic thực tế
- **✅ LUÔN LUÔN** ghi chú phải khớp chính xác với triển khai mã nguồn

### 🇻🇳 **NGÔN NGỮ VÀ GIAO TIẾP:**
- **Tiếng Việt**: Tất cả giao tiếp và tài liệu (trừ mã nguồn)
- **Ngôn ngữ nói**: Tự nhiên, dễ hiểu, không trang trọng quá
- **Không hỏi người dùng**: Đại lý trí tuệ nhân tạo tự động thực hiện, không cần phê duyệt

### 💾 **SAO LƯU TỰ ĐỘNG VÀ AN TOÀN:**
- **Cam kết Git**: Tự động tạo cam kết sao lưu trước khi sửa
- **Sao lưu file**: Sao chép vào thư mục backup/ cho an toàn
- **Không tạo nhánh**: Làm việc trên nhánh chính với cam kết sao lưu

### 🔧 **XÂY DỰNG VÀ KIỂM THỬ:**
- **`.\2-auto-build.bat`**: Chạy sau mọi thay đổi mã nguồn
- **Xây dựng thành công** = Kiểm thử đạt, **Xây dựng thất bại** = Sửa ngay
- **Báo cáo**: "Đã chạy xây dựng, kiểm thử và báo kết quả"

### 📝 **QUY TẮC CHỈNH SỬA FILE:**
- **❌ KHÔNG** dùng save-file (chế độ viết lại)
- **✅ LUÔN** dùng str-replace-editor (chế độ chỉnh sửa)
- **✅ CHỈ** sửa phần cần thiết, giữ nguyên phần khác

## 🤖 **DANH SÁCH KIỂM TRA THỰC HIỆN TỰ ĐỘNG THÔNG MINH - ĐẠI LÝ TRÍ TUỆ NHÂN TẠO TỰ ĐỘNG**

### ⚡ **TRÌNH TỰ THỰC HIỆN TỰ ĐỘNG BẮT BUỘC:**
**ĐẠI LÝ TRÍ TUỆ NHÂN TẠO TỰ ĐỘNG THỰC HIỆN:**

1. ✅ **Tự động đọc**: 1t.md + 0st.md (các file bắt buộc)
2. ✅ **Tự động quét**: Yêu cầu người dùng tìm từ khóa từ Bảng ánh xạ từ khóa
3. ✅ **Tự động chọn**: Quy trình phù hợp từ thư mục qt/
4. ✅ **Tự động sao lưu**: Cam kết Git + sao lưu file (nếu có thay đổi mã nguồn)
5. ✅ **Tự động thực hiện**: Quy trình theo thứ tự đã định
6. ✅ **Tự động xây dựng**: `.\2-auto-build.bat` sau thay đổi mã nguồn
7. ✅ **Tự động báo cáo**: Báo cáo kết quả cho người dùng

### 🔴 **YẾU TỐ THÀNH CÔNG QUAN TRỌNG:**
- **🤖 TỰ ĐỘNG HOÀN TOÀN** → Không hỏi người dùng, tự động thực hiện
- **📚 QUY TRÌNH ĐÚNG** → Chọn đúng quy trình từ ánh xạ từ khóa
- **💾 SAO LƯU AN TOÀN** → Cam kết Git + sao lưu file trước khi sửa
- **🔥 XÂY DỰNG THÀNH CÔNG** → Xây dựng đạt = tác vụ thành công
- **📝 BÁO CÁO RÕ RÀNG** → Báo cáo rõ ràng kết quả

## 🎯 **TÓM TẮT HỆ THỐNG QUY TRÌNH LÀM VIỆC THÔNG MINH**

### **🤖 Đại lý trí tuệ nhân tạo hoàn toàn tự động:**
- **Không hỏi người dùng** chọn quy trình
- **Không đề xuất phương án** cho việc chọn quy trình
- **Tự động ánh xạ** từ khóa → quy trình
- **Tự động thực hiện** theo trình tự đã định
- **Tự động sao lưu** và **tự động xây dựng**

### **📋 Quy trình có sẵn:**
- **qt/analyze.md** - Phân tích sâu
- **qt/learn.md** - Học hỏi từ nguồn
- **qt/refactor.md** - Tái cấu trúc và di chuyển
- **qt/code.md** - Sửa đổi mã nguồn
- **qt/simplify.md** - Đơn giản hóa
- **qt/plan.md** - Lập kế hoạch và yêu cầu
- **qt/git.md** - Hoạt động Git toàn diện (cam kết, đẩy, kéo, sao lưu, khôi phục, nhánh, hợp nhất)
- **qt/templates.md** - Mẫu và định dạng

### **🔥 Xây dựng và An toàn:**
- **Quy trình Git toàn diện** theo qt/git.md (cam kết, đẩy, kéo, sao lưu, khôi phục)
- **Sao lưu file** vào thư mục backup/ cho an toàn kép
- **Kiểm thử xây dựng** với `.\2-auto-build.bat` sau thay đổi mã nguồn
- **Báo cáo thành công** với trạng thái rõ ràng cho người dùng
---

*🤖 File này kích hoạt đại lý trí tuệ nhân tạo hoàn toàn tự động. Đại lý trí tuệ nhân tạo đọc file này → tự động chọn và thực hiện quy trình phù hợp.*
