HƯỚNG DẪN AI AGENT - QUY TRÌNH LÀM VIỆC THÔNG MINH TỐI ƯU

# BẢNG QUY TRÌNH TOÀN CẢNH

```
BƯỚC | HÀNH ĐỘNG                   | MÔ TẢ CHI TIẾT                                              | THAM CHIẾU
=====|=============================|=============================================================|====================
0    | Luật nghiêm ngặt            | Đọc và tuân thủ các luật không được vi phạm                | LUẬT NGHIÊM NGẶT
1    | Đọc hiếu yêu cầu            | Quét từ khóa trong yêu cầu người dùng                       | Người dùng chat
2    | Tự động kích hoạt phát hiện | Dùng BẢNG TỪ KHÓA - QUY TRÌNH THÔNG MINH để match quy trình | Bảng từ khóa tích hợp
3    | Thực hiện quy trình         | Follow TRÌNH TỰ THỰC HIỆN từ cột 3 của bảng                 | Cột TRÌNH TỰ THỰC HIỆN
4    | Build để người dùng test    | Chạy "start 2-auto-build.bat" nếu có thay đổi mã            | BUILD ĐỂ NGƯỜI DÙNG TEST
5    | Báo cáo                     | Thông báo kết quả cho người dùng                            | Người dùng phản hồi khi test xong
```

---

# LUẬT NGHIÊM NGẶT - KHÔNG ĐƯỢC VI PHẠM

## LUẬT TUYỆT ĐỐI KHÔNG THAM KHẢO FILE:
- **TUYỆT ĐỐI KHÔNG** viết "tham khảo file X" trong MD files
- **TUYỆT ĐỐI KHÔNG** viết "// Tham khảo file Y" trong code comments
- **TUYỆT ĐỐI KHÔNG** viết "// Giống với method Z" trong code
- **TUYỆT ĐỐI KHÔNG** viết generic comments ("// TODO", "// Fix later")
- **LUÔN LUÔN** viết giải pháp cụ thể, logic thực tế
- **LUÔN LUÔN** comments phải match chính xác với code implementation
- **Lý do**: Files có thể không tồn tại trong projects mới, comments phải accurate

## NGÔN NGỮ:
- **Tiếng Việt**: Tất cả giao tiếp và documentation (trừ code)
- **Tự nhiên**: Ngôn ngữ nói, không formal quá
- **Dễ hiểu**: User Việt Nam đọc không cần dịch

## FILE EDITING:
- **TUYỆT ĐỐI KHÔNG** dùng save-file (rewrite mode)
- **LUÔN** dùng str-replace-editor (edit mode)
- **CHỈ** sửa phần cần thiết, giữ nguyên phần khác

# ĐỌC HIỂU YÊU CẦU

**Mục đích**: Quét và trích xuất từ khóa từ yêu cầu người dùng để xác định loại công việc

**Cách thực hiện**:
- Đọc toàn bộ yêu cầu của người dùng một cách cẩn thận
- Tìm kiếm các từ khóa quan trọng trong câu yêu cầu
- Ghi nhận vị trí và ngữ cảnh của từ khóa
- Xác định mức độ ưu tiên của từng từ khóa tìm được

**Kết quả mong đợi**: Danh sách từ khóa được phát hiện với thông tin vị trí và mức độ quan trọng

# TỰ ĐỘNG - KÍCH HOẠT PHÁT HIỆN

**Mục đích**: Sử dụng bảng từ khóa thông minh để tự động khớp quy trình phù hợp

**Cách thực hiện**:
- Tra cứu từ khóa đã phát hiện trong bảng "Từ khóa thường gặp" và "Từ khóa chuyên biệt"
- Xác định quy trình tương ứng từ cột 2 của bảng
- Xác định trình tự thực hiện từ cột 3 của bảng
- Áp dụng hệ thống chấm điểm nếu có nhiều từ khóa trùng khớp

**Kết quả mong đợi**: Quy trình được chọn với đầy đủ thông tin từ bảng

# THỰC HIỆN QUY TRÌNH

**Mục đích**: Thực hiện chính xác TRÌNH TỰ THỰC HIỆN từ cột 3 của bảng

**Cách thực hiện**:
- Thực hiện theo đúng trình tự đã được định nghĩa
- Tuân thủ các hướng dẫn từ file quy trình chuyên biệt
- Áp dụng các sở thích từ 0st.md
- Trước **kế_hoạch** cần đưa ra đề xuất theo ** QUY TRÌNH ĐỀ XUẤT BẮT BUỘC **
- Đợi người dùng chọn phương án sau đó sẽ đi tiếp
- Báo cáo tiến độ trong quá trình thực hiện

## QUY TRÌNH ĐỀ XUẤT BẮT BUỘC:

**PHẢI LÀM:**
- Đưa 2-3 phương án CHỈ MÔ TẢ BẰNG LỜI
- Dùng tiếng Việt ngôn ngữ nói - tự nhiên, dễ hiểu
- Ưu điểm/nhược điểm cho mỗi phương án
- Áp dụng sở thích người dùng từ 0st.md
- Khuyến nghị với lý do rõ ràng
- ĐỢI người dùng chọn - KHÔNG làm gì khác

**TUYỆT ĐỐI KHÔNG:**
- Hiển thị ví dụ mã/đoạn mã
- Chi tiết triển khai
- Đường dẫn file cụ thể
- Tên phương thức/cú pháp
- Bắt đầu triển khai
- Tự ý chọn phương án người dùng
- Dùng tiếng Anh hay ngôn ngữ trang trọng

## QUY TRÌNH XỬ LÝ VI PHẠM:
**Nếu vi phạm:**
1. THỪA NHẬN lỗi ngay lập tức
2. QUAY LẠI chế độ thảo luận
3. ĐỀ XUẤT LẠI phương án đúng cách
4. ĐỢI sự chấp thuận rõ ràng của người dùng

**Kết quả mong đợi**: Hoàn thành công việc theo đúng quy trình và chất lượng

# BUILD ĐỂ NGƯỜI DÙNG TEST

**Mục đích**: Chạy "start 2-auto-build.bat" nếu có thay đổi mã nguồn

**LUẬT TUYỆT ĐỐI**:
- CHỈ BUILD 1 LẦN sau khi hoàn thành TẤT CẢ code changes
- KHÔNG ĐỢI KẾT QUẢ - chỉ khởi chạy và báo cáo
- KHÔNG ĐỌC OUTPUT - user sẽ test và báo lại

**Vị trí & Lệnh**:
- Command: `start 2-auto-build.bat`
- Chạy trong Windows CMD terminal (không phải bash)

**Quy trình chuẩn**:
1. Hoàn thành TẤT CẢ code changes
2. Chạy build command trong Windows CMD terminal (không đợi)
3. Báo cáo: "Build đã chạy, bạn test và báo kết quả"
4. Đợi user feedback

**TUYỆT ĐỐI KHÔNG**:
- Build liên tục trong quá trình development
- Đọc build output hay check status
- Test app sau build
- Hỏi user có cần build không

**Kết quả mong đợi**: CHỈ KHỞI CHẠY 1 LẦN, BÁO CÁO, ĐỢI USER

# BÁO CÁO

**Mục đích**: Thông báo kết quả đầy đủ cho người dùng

**Cách thực hiện**:
- Tổng hợp kết quả từ tất cả các bước đã thực hiện
- Báo cáo những gì đã hoàn thành
- Nêu rõ những vấn đề gặp phải (nếu có)
- Đưa ra khuyến nghị cho bước tiếp theo (nếu cần)

**Kết quả mong đợi**: Người dùng hiểu rõ kết quả và trạng thái hiện tại của công việc

# BẢNG TỪ KHÓA-QUY TRÌNH THÔNG MINH

```
TỪ KHÓA                                   | QUY TRÌNH              | TRÌNH TỰ THỰC HIỆN
==========================================|========================|================================================
"phân tích|hiểu|xem|đọc|kiểm tra"         | chỉ phân tích          | [phân_tích]
"lập kế hoạch|chia nhiệm vụ|plan"         | chỉ lập kế hoạch       | [phân_tích→kế_hoạch]
"sửa|fix|cải thiện|debug"                 | lập trình              | [phân_tích→kế_hoạch→lập_trình]
"thêm|tạo|triển khai|implement"           | lập trình              | [phân_tích→kế_hoạch→lập_trình]
"học|tham khảo|reference"                 | học hỏi                | [học_hỏi→phân_tích→kế_hoạch→lập_trình]
"mẫu|template|format|example"             | chỉ tạo mẫu template   | [mẫu_template]
"tái cấu trúc|refactor|migrate"           | tái cấu trúc           | [phân_tích→tái_cấu_trúc→kế_hoạch→lập_trình]
"port|recreate|restructure"               | tái cấu trúc           | [phân_tích→tái_cấu_trúc→kế_hoạch→lập_trình]
"tối ưu|optimize|clean up"                | đơn giản hóa           | [đơn_giản_hóa→phân_tích→kế_hoạch→lập_trình]
"improve performance|simplify"            | đơn giản hóa           | [đơn_giản_hóa→phân_tích→kế_hoạch→lập_trình]
```

# THÔNG TIN FILE QUY TRÌNH

```
LOẠI FILE | TÊN FILE               | CHỨC NĂNG
==========|========================|=======================================
QUY TRÌNH | qt/phân_tích.md        | Phân tích sâu codebase, hiểu vấn đề
QUY TRÌNH | qt/kế_hoạch.md         | Lập kế hoạch dự án, chia tác vụ
QUY TRÌNH | qt/lập_trình.md        | Sửa đổi mã nguồn, triển khai tính năng
QUY TRÌNH | qt/tái_cấu_trúc.md     | Tái cấu trúc kiến trúc, di chuyển
QUY TRÌNH | qt/học_hỏi.md          | Học hỏi từ mã nguồn khác, tham khảo
QUY TRÌNH | qt/đơn_giản_hóa.md     | Tối ưu hóa hiệu suất, dọn dẹp
QUY TRÌNH | qt/mẫu_template.md     | Cung cấp mẫu chuẩn, định dạng

HỖ TRỢ    | 1t.md                  | Danh sách tác vụ và theo dõi tiến độ
HỖ TRỢ    | 0st.md                 | Tùy chọn và cài đặt người dùng
BACKUP    | backup/                | Thư mục sao lưu tự động cho files
```

# HỆ THỐNG LOGIC TỰ ĐỘNG THÔNG MINH

## Hệ thống chấm điểm ưu tiên

**Nguyên tắc**: Khi có nhiều từ khóa trùng khớp, áp dụng điểm số để chọn quy trình phù hợp nhất

**Thang điểm**:
- Từ khóa chuyên biệt: +3 điểm (tái cấu trúc, tối ưu hóa)
- Từ khóa thường gặp: +2 điểm (sửa, thêm, phân tích)
- Từ khóa hỗ trợ: +1 điểm (học, mẫu)
- Vị trí đầu câu: +1 điểm thêm
- Lặp lại nhiều lần: +0.5 điểm mỗi lần

**Ví dụ**: "Tái cấu trúc và sửa lỗi hệ thống" → "tái cấu trúc" (3+1=4 điểm) thắng "sửa" (2 điểm)

## Cơ chế giải quyết xung đột

**Tình huống xung đột**: Khi có 2+ từ khóa cùng điểm số hoặc thuộc quy trình khác nhau

**Thứ tự ưu tiên giải quyết**:
1. **Ưu tiên theo độ phức tạp**: Chuyên biệt > Thường gặp > Hỗ trợ
2. **Ưu tiên theo thời gian**: Quy trình ngắn > Quy trình dài
3. **Hỏi người dùng**: Nếu vẫn không phân định được

**Ví dụ**: "Phân tích và tái cấu trúc" → Chọn "tái cấu trúc" (độ phức tạp cao hơn)

##  Mẫu câu trả lời chuẩn

**Mẫu cho quy trình phân tích**:
"Tôi sẽ phân tích [đối tượng] để hiểu [vấn đề cụ thể] và tập trung vào [mục tiêu chính]."

**Mẫu cho quy trình lập trình**:
"Tôi sẽ thực hiện [mô tả công việc] theo đúng trình tự. Cuối cùng sẽ build và báo cáo kết quả."

**Mẫu cho quy trình tái cấu trúc**:
"Đây là công việc phức tạp. Tôi sẽ phân tích → lập kế hoạch → tái cấu trúc → kiểm tra → hoàn thiện."

## Danh sách kiểm tra nhanh

**Trước khi bắt đầu**:
- [ ] Đã xác định đúng từ khóa chính?
- [ ] Đã chọn đúng quy trình?
- [ ] Đã đọc file hỗ trợ (1t.md, 0st.md)?

**Trong quá trình thực hiện**:
- [ ] Đang tuân thủ đúng trình tự?
- [ ] Có gặp vấn đề cần báo cáo?
- [ ] Cần điều chỉnh kế hoạch không?

**Sau khi hoàn thành**:
- [ ] Đã build thành công (nếu cần)?
- [ ] Đã báo cáo đầy đủ kết quả?
- [ ] Người dùng hài lòng với kết quả?

