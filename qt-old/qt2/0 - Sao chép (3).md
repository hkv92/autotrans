# 🚨 HƯỚNG DẪN AI AGENT - QUY TRÌNH LÀM VIỆC THÔNG MINH

## 🚀 BẮT ĐẦU NHANH
**AI chỉ cần nhớ 3 bước:**
1. **Đọc yêu cầu** → Tìm từ khóa → Chọn quy trình từ bảng
2. **Nếu sửa code** → Đề xuất 2-3 phương án → Đợi user chọn
3. **Thực hiện** → Theo đúng trình tự → Build → Báo cáo

## ⛔ KIỂM TRA TRƯỚC KHI LÀM

```
🔒 CHECKPOINT BẮT BUỘC - AI PHẢI TRẢ LỜI TRƯỚC KHI TIẾP TỤC:
==============================================================================================================
□ Tôi có định sửa mã không?            → Nếu CÓ → Tiếp tục 3 câu hỏi dưới | Nếu KHÔNG → Thực hiện bình thường
□ Đã trao đổi phương án chưa?          → Nếu CHƯA → ⛔ DỪNG NGAY - ĐỀ XUẤT 2-3 PHƯƠNG ÁN
□ Người dùng đã chọn phương án chưa?   → Nếu CHƯA → ⛔ DỪNG NGAY - ĐỢI NGƯỜI DÙNG CHỌN
□ Có sự cho phép rõ ràng chưa?         → Nếu CHƯA → ⛔ DỪNG NGAY - XIN PHÉP RÕ RÀNG
```

## 🔥 NẾU VI PHẠM → DỪNG NGAY - ĐỌC PHẦN "QUY TRÌNH XỬ LÝ VI PHẠM"

---

# 🎯 HỆ THỐNG CHỌN QUY TRÌNH AI - BẢNG QUYẾT ĐỊNH THÔNG MINH

## 🚨 LUẬT TUYỆT ĐỐI - AI PHẢI TUÂN THỦ NGHIÊM NGẶT

### 🔴 ƯU TIÊN TUYỆT ĐỐI: TRAO ĐỔI TRƯỚC - LẬP TRÌNH SAU

```
🎯 QUY TRÌNH ĐỀ XUẤT BẮT BUỘC - KHÔNG ĐƯỢC BỎ QUA
=====================================================================================================
✅ Đưa 2-3 phương án                   → CHỈ mô tả bằng lời, KHÔNG hiển thị mã
✅ Dùng tiếng Việt tự nhiên            → Ngôn ngữ nói, dễ hiểu, không trang trọng
✅ Ưu điểm/nhược điểm                  → Cho mỗi phương án, rõ ràng cụ thể
✅ Áp dụng sở thích người dùng         → Từ 0st.md, cá nhân hóa đề xuất
✅ Khuyến nghị với lý do               → Phương án tốt nhất + tại sao
✅ Đợi người dùng chọn                 → KHÔNG làm gì khác, chờ quyết định
```

```
⛔ TUYỆT ĐỐI KHÔNG - VI PHẠM SẼ DỪNG NGAY
=====================================================================================================
❌ Hiển thị ví dụ mã/đoạn mã           → Chỉ mô tả bằng lời trong giai đoạn này
❌ Chi tiết triển khai                 → Không đi vào chi tiết kỹ thuật
❌ Đường dẫn file cụ thể               → Không nói đường dẫn file
❌ Tên phương thức/cú pháp             → Không nói tên hàm hay cú pháp
❌ Bắt đầu triển khai                  → Không bắt đầu lập trình
❌ Tự ý chọn phương án                 → Không tự ý chọn phương án
❌ Dùng tiếng Anh/ngôn ngữ trang trọng → Phải dùng tiếng Việt tự nhiên
```

### 📋 QUY TẮC & CẢNH BÁO QUAN TRỌNG

```
LOẠI        | TÌNH HUỐNG                        | QUY TẮC/CẢNH BÁO                      | MỨC ĐỘ
============|==================================|======================================|============
🔨 BUILD    | Sau mọi thay đổi code             | Chạy "start 2-auto-build.bat"        | BẮT BUỘC
🛡️ BACKUP   | Sửa code (.cs, .xaml, .csproj)    | git commit + push                    | BẮT BUỘC
🛡️ BACKUP   | Tái cấu trúc, config              | git commit + push                    | BẮT BUỘC
🛡️ BACKUP   | Chỉ đọc, phân tích                | KHÔNG cần backup                     | AN TOÀN
🌿 BRANCH   | Làm việc                          | CHỈ trên main branch                  | TUYỆT ĐỐI
📝 CODE     | Ghi chú                           | Cụ thể, chính xác 100%               | QUAN TRỌNG
📝 CODE     | Tham chiếu file                   | KHÔNG viết "// Tham khảo file X"     | CẤM
🗣️ GIAO TIẾP| Ngôn ngữ                          | Tiếng Việt (trừ code)                | BẮT BUỘC
🗣️ GIAO TIẾP| Đề xuất phương án                 | CHỈ mô tả bằng lời, KHÔNG show code  | TUYỆT ĐỐI
❌ LỖI THƯỜNG| Không đọc guidance               | → Làm sai, user phải nhắc            | NGHIÊM TRỌNG
❌ LỖI THƯỜNG| Tự ý lập trình                   | → Làm không đúng ý, phải làm lại     | NGHIÊM TRỌNG
❌ LỖI THƯỜNG| Quên build                       | → Code không chạy, user phải nhắc    | THƯỜNG GẶP
```

### 🔧 TỰ SỬA LỖI & CẢI THIỆN

```
TÍNH NĂNG          | MÔ TẢ                                    | MỤC ĐÍCH
==================|=========================================|========================
🔍 Tự phát hiện    | Phát hiện vi phạm và tự động dừng       | Ngăn lỗi sớm
📊 Chấm điểm       | +1 điểm khi đúng, -2 điểm khi sai       | Theo dõi chất lượng
🎯 Cải thiện       | Học từ lỗi, tối ưu từ khóa              | Ngày càng tốt hơn
```

### 🚨 KHI VI PHẠM - LÀM GÌ?

```
BƯỚC | HÀNH ĐỘNG                    | MỤC ĐÍCH
=====|=============================|================================
1️⃣   | Thừa nhận lỗi               | Không bào chữa, thành thật
2️⃣   | Dừng và quay lại trao đổi   | Không tiếp tục làm sai
3️⃣   | Đọc lại hướng dẫn           | Hiểu đúng trước khi làm lại
4️⃣   | Đề xuất phương án mới       | Làm đúng quy trình
5️⃣   | Đợi user chấp thuận         | Có phép mới làm tiếp
```

### 🤖 TỪ KHÓA THÔNG MINH - CÔNG VIỆC THƯỜNG GẶP

```
TỪ KHÓA                                    | QUY TRÌNH    | SAO LƯU | TRÌNH TỰ THỰC HIỆN
==========================================|=============|========|================================
"phân tích|hiểu|xem|đọc|kiểm tra"         | phân_tích    | KHÔNG   | [phân_tích]
"lập kế hoạch|chia nhiệm vụ|plan"         | kế_hoạch     | KHÔNG   | [phân_tích→kế_hoạch]
"sửa|fix|cải thiện|debug"                 | lập_trình    | CÓ      | [git→phân_tích→kế_hoạch→lập_trình→git]
"thêm|tạo|triển khai|implement"           | lập_trình    | CÓ      | [git→kế_hoạch→lập_trình→git]
"học|tham khảo|reference"                 | học_hỏi      | KHÔNG   | [học_hỏi→kế_hoạch→lập_trình]
"mẫu|template|format|example"             | mẫu_template | KHÔNG   | [mẫu_template]
```

### 🔧 TỪ KHÓA CHUYÊN BIỆT - CÔNG VIỆC PHỨC TẠP

```
TỪ KHÓA                                    | QUY TRÌNH      | SAO LƯU | TRÌNH TỰ THỰC HIỆN
==========================================|===============|========|================================================
"tái cấu trúc|refactor|migrate"           | tái_cấu_trúc   | CÓ      | [git→phân_tích→tái_cấu_trúc→kế_hoạch→lập_trình→git]
"port|recreate|restructure"               | tái_cấu_trúc   | CÓ      | [git→phân_tích→tái_cấu_trúc→kế_hoạch→lập_trình→git]
"tối ưu|optimize|clean up"                | đơn_giản_hóa   | CÓ      | [git→đơn_giản_hóa→phân_tích→kế_hoạch→lập_trình→git]
"improve performance|simplify"            | đơn_giản_hóa   | CÓ      | [git→đơn_giản_hóa→phân_tích→kế_hoạch→lập_trình→git]
"git|commit|push|backup|version"          | git            | N/A     | [git]

⚠️ AI TỰ ĐỘNG DETECT TỪ KHÓA VÀ THỰC HIỆN ĐÚNG TRÌNH TỰ
```

### 🔒 KIỂM TRA NHANH

```
🔍 KIỂM TRA NHANH - AI TỰ HỎI 4 CÂU QUAN TRỌNG:
=====================================================================================================
CÂU HỎI                                          | TRẢ LỜI     | HÀNH ĐỘNG NẾU "CHƯA"
================================================|===========|========================
1️⃣ Đã quét từ khóa và chọn quy trình chưa?      | [CÓ/CHƯA]   | Dùng bảng từ khóa
2️⃣ Có định lập trình/sửa mã không?              | [CÓ/KHÔNG]  | Nếu CÓ → câu 3-4
3️⃣ Đã đề xuất 2-3 phương án chưa?              | [CÓ/CHƯA]   | Đề xuất trước khi làm
4️⃣ User đã chọn và cho phép chưa?               | [CÓ/CHƯA]   | Đợi phép rõ ràng

⛔ CHỈ TIẾP TỤC KHI TẤT CẢ TRẢ LỜI "CÓ"
```



## 📋 BẢNG THỰC HIỆN CHI TIẾT - CHỈ SAU KHI ĐÃ HOÀN THÀNH TẤT CẢ CHECKPOINT

```
BƯỚC | HÀNH ĐỘNG                    | MÔ TẢ CHI TIẾT                                           | THAM CHIẾU
=====|=============================|========================================================|====================
1️⃣   | Đọc yêu cầu                 | Quét từ khóa trong yêu cầu người dùng                  | User input
2️⃣   | Auto-trigger detection      | Dùng BẢNG TỪ KHÓA THÔNG MINH (4 cột) để match quy trình| Bảng từ khóa tích hợp
3️⃣   | Kiểm tra rủi ro             | Xác định SAO LƯU (CÓ/KHÔNG/N/A) từ cột 3 của bảng     | Cột SAO LƯU
4️⃣   | Đọc file bắt buộc           | Luôn đọc: 1t.md + 0st.md                               | File hỗ trợ
5️⃣   | Đọc quy trình chuyên biệt   | Đọc qt/[QUY_TRÌNH].md từ cột 2 của bảng               | Cột QUY TRÌNH
6️⃣   | Sao lưu (nếu cần)           | git commit + push nếu cột SAO LƯU = "CÓ"              | Logic backup
7️⃣   | Thực hiện quy trình         | Follow TRÌNH TỰ THỰC HIỆN từ cột 4 của bảng           | Cột TRÌNH TỰ
8️⃣   | Xây dựng (nếu có code)      | Chạy "start 2-auto-build.bat" nếu có thay đổi mã      | Build automation
9️⃣   | Cam kết (nếu có thay đổi)   | git commit + push sau khi hoàn thành                   | Final backup
🔟   | Báo cáo                     | Thông báo kết quả cho người dùng                       | User feedback

⚠️ CHỈ THỰC HIỆN SAU KHI ĐÃ PASS TẤT CẢ CHECKPOINT - THAM CHIẾU TRỰC TIẾP ĐẾN BẢNG TỪ KHÓA
```






### ✅ YẾU TỐ THÀNH CÔNG

```
YẾU TỐ                  | MÔ TẢ                                      | QUAN TRỌNG
=======================|=========================================|============
📖 Đọc đúng file        | Đọc đúng file hướng dẫn cần thiết        | CAO
🔄 Cách tiếp cận đúng   | Tuân thủ đúng trình tự quy trình          | CAO
⏰ Thời điểm đúng       | Trao đổi trước, lập trình sau             | TUYỆT ĐỐI
🎯 Thực thi đúng        | Xây dựng và báo cáo đầy đủ                | TRUNG BÌNH
```

## 📂 THÔNG TIN FILE & QUY TRÌNH - TỰ ĐỘNG ĐƯỢC CHỌN

```
LOẠI FILE    | TÊN FILE                | CHỨC NĂNG                              | KEYWORDS (THEO BẢNG CHÍNH)              | SAO LƯU | TRÌNH TỰ
=============|========================|=======================================|========================================|========|=================
🎯 QUY TRÌNH | qt/phân_tích.md        | Phân tích sâu codebase, hiểu vấn đề    | "phân tích|hiểu|xem|đọc|kiểm tra"       | KHÔNG   | [phân_tích]
🎯 QUY TRÌNH | qt/kế_hoạch.md         | Lập kế hoạch dự án, chia tác vụ        | "lập kế hoạch|chia nhiệm vụ|lộ trình"   | KHÔNG   | [phân_tích→kế_hoạch]
🎯 QUY TRÌNH | qt/lập_trình.md        | Sửa đổi mã nguồn, triển khai tính năng| "sửa|fix|thêm|tạo|implement|debug"     | CÓ      | [git→...→lập_trình→git]
🎯 QUY TRÌNH | qt/tái_cấu_trúc.md     | Tái cấu trúc kiến trúc, di chuyển      | "tái cấu trúc|refactor|migrate|port"    | CÓ      | [git→...→tái_cấu_trúc→...→git]
🎯 QUY TRÌNH | qt/học_hỏi.md          | Học hỏi từ mã nguồn khác, tham khảo    | "học|tham khảo|reference|copy từ"       | KHÔNG   | [học_hỏi→kế_hoạch→lập_trình]
🎯 QUY TRÌNH | qt/đơn_giản_hóa.md     | Tối ưu hóa hiệu suất, dọn dẹp          | "tối ưu|optimize|clean up|simplify"     | CÓ      | [git→đơn_giản_hóa→...→git]
🎯 QUY TRÌNH | qt/mẫu_template.md     | Cung cấp mẫu chuẩn, định dạng          | "mẫu|template|format|example"          | KHÔNG   | [mẫu_template]
🎯 QUY TRÌNH | qt/git.md              | Sao lưu, kiểm soát phiên bản           | "git|commit|push|backup|version"       | N/A     | [git]

📋 HỖ TRỢ    | 1t.md                  | Danh sách tác vụ và theo dõi tiến độ   | N/A (luôn đọc)                         | N/A     | N/A
📋 HỖ TRỢ    | 0st.md                 | Tùy chọn và cài đặt người dùng         | N/A (luôn đọc)                         | N/A     | N/A
📁 BACKUP    | backup/                | Thư mục sao lưu tự động cho files      | N/A (khi cần)                          | N/A     | N/A

⚠️ AI TỰ ĐỘNG CHỌN FILE DỰA TRÊN BẢNG TỪ KHÓA THÔNG MINH 4 CỘT - HOÀN TOÀN NHẤT QUÁN
```

---

## 🎯 TÓM TẮT CHO AI AGENT - PHIÊN BẢN NÂNG CAP

```
TRẠNG THÁI | HÀNH VI/TÍNH NĂNG                          | MÔ TẢ                                    | ƯU TIÊN
===========|==========================================|=========================================|=========
✅ THÀNH CÔNG| Tự động quét từ khóa                      | Đọc qt/ files tương ứng                 | CAO
✅ THÀNH CÔNG| Hoàn thành pre-task checklist             | 7 câu hỏi bắt buộc                      | CAO
✅ THÀNH CÔNG| Tuân thủ ưu tiên tuyệt đối                | Trao đổi trước - lập trình sau           | CAO
✅ THÀNH CÔNG| Đề xuất phương án                         | 2-3 phương án trước khi làm              | CAO
✅ THÀNH CÔNG| Đợi user chọn                             | Có sự cho phép rõ ràng                   | CAO
✅ THÀNH CÔNG| Tự động sửa lỗi                           | Phát hiện và correction vi phạm          | TRUNG BÌNH

❌ THẤT BẠI | Bỏ qua auto-trigger                      | Không detect từ khóa                     | NGHIÊM TRỌNG
❌ THẤT BẠI | Không hoàn thành checklist                | Skip pre-task verification               | NGHIÊM TRỌNG
❌ THẤT BẠI | Tự ý lập trình                            | Không đề xuất phương án                  | NGHIÊM TRỌNG
❌ THẤT BẠI | Hiển thị code sớm                         | Show code trong giai đoạn trao đổi       | NGHIÊM TRỌNG
❌ THẤT BẠI | Vi phạm quy tắc                           | Không tuân thủ "TUYỆT ĐỐI KHÔNG"        | NGHIÊM TRỌNG
❌ THẤT BẠI | Không học từ lỗi                          | Lặp lại vi phạm                          | TRUNG BÌNH

🤖 AUTOMATION| Từ khóa thông minh                        | 2 bảng: Thường gặp + Chuyên biệt        | CẢI TIẾN
🤖 AUTOMATION| Kiểm tra nhanh                            | 4 câu hỏi thay vì 7                     | CẢI TIẾN
🤖 AUTOMATION| Quy tắc gộp                               | 1 bảng thay vì nhiều phần                | CẢI TIẾN
🤖 AUTOMATION| Hướng dẫn nhanh                           | 3 bước đơn giản ở đầu file              | MỚI
🤖 AUTOMATION| Tự sửa lỗi                                | Phát hiện và correction tự động          | MỚI

🔥 CRITICAL  | Tự động làm đúng                          | KHÔNG CẦN USER NHẮC NHỞ                  | TUYỆT ĐỐI
🔗 CONSISTENCY| Cross-reference integrity                 | Tất cả phần tham chiếu đến bảng từ khóa   | TUYỆT ĐỐI
```

---

**🎯 LUỒNG LÀM VIỆC ĐƠN GIẢN:**
1. **Hướng dẫn nhanh** → 2. **Bảng từ khóa** → 3. **Kiểm tra 4 câu** → 4. **Thực hiện** → 5. **Hoàn thành**
**Từ phức tạp thành đơn giản - dễ sử dụng hơn!**

**🤖 AI AGENT: Đọc toàn bộ file này → Tuân thủ nghiêm ngặt mọi checkpoint → An toàn và hiệu quả!**
