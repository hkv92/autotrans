# 🚨 ĐIỂM KIỂM TRA BẮT BUỘC - ĐỌC NGAY TRƯỚC KHI LÀM BẤT CỨ ĐIỀU GÌ

## ⛔ DỪNG LẠI - KIỂM TRA 4 ĐIỀU NÀY TRƯỚC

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

### 📋 QUY TẮC TỔNG HỢP - TẤT CẢ TRONG MỘT BẢNG

```
LOẠI QUY TẮC | HÀNH ĐỘNG/TÌNH HUỐNG                    | YÊU CẦU/QUY TẮC                           | GHI CHÚ
=============|=========================================|=========================================|====================
🔨 XÂY DỰNG  | Sau mọi thay đổi mã                     | Chạy "start 2-auto-build.bat"          | Windows CMD only
🔨 XÂY DỰNG  | Working Directory                       | autoTrans/autoTrans/                    | Project folder
🔨 XÂY DỰNG  | Kết quả build                           | Báo "Build đã chạy, test và báo lại"   | Không đợi output

🛡️ SAO LƯU  | Sửa mã nguồn (.cs, .xaml, .csproj)     | git commit + push (BẮT BUỘC)           | Rủi ro CAO
🛡️ SAO LƯU  | Thay đổi cấu hình (appsettings.json)   | git commit + push (BẮT BUỘC)           | Rủi ro CAO
🛡️ SAO LƯU  | Tái cấu trúc kiến trúc                  | git commit + push (BẮT BUỘC)           | Rủi ro RẤT CAO
🛡️ SAO LƯU  | Chỉ đọc/phân tích                       | KHÔNG cần sao lưu                      | Rủi ro THẤP
🛡️ SAO LƯU  | Cập nhật tài liệu .md                   | KHÔNG cần sao lưu                      | Rủi ro THẤP

🌿 NHÁNH    | Làm việc                                | CHỈ trên main branch                    | TUYỆT ĐỐI KHÔNG tạo nhánh
🌿 NHÁNH    | Backup                                  | Dùng commits thay vì branches           | Đơn giản workflow

📝 LẬP TRÌNH| Giữ nguyên code không liên quan         | Bảo toàn cấu trúc hiện tại              | Không thay đổi thừa
📝 LẬP TRÌNH| Ghi chú & tài liệu                      | Cụ thể, chính xác 100%                  | KHÔNG chung chung
📝 LẬP TRÌNH| Tham chiếu file                         | KHÔNG viết "// Tham khảo file X"        | File có thể không tồn tại
📝 LẬP TRÌNH| Giải pháp                               | Độc lập, không phụ thuộc ngoài          | Self-contained

🗣️ GIAO TIẾP| Ngôn ngữ                                | Tiếng Việt 100% (trừ code)             | Tự nhiên, dễ hiểu
🗣️ GIAO TIẾP| Hỏi người dùng                          | TUYỆT ĐỐI KHÔNG                        | Tự động thực hiện
🗣️ GIAO TIẾP| Đề xuất phương án                       | CHỈ mô tả bằng lời                      | KHÔNG hiển thị code
```

### 🔧 HỆ THỐNG TỰ SỬA LỖI & CẢI THIỆN LIÊN TỤC

```
🤖 SELF-CORRECTION MECHANISM - AI TỰ ĐỘNG PHÁT HIỆN VÀ SỬA LỖI:
=====================================================================================================
🔍 AUTO-DETECTION:
- Nếu bắt đầu code mà chưa đề xuất phương án → TỰ ĐỘNG DỪNG
- Nếu quên đọc qt/ file → TỰ ĐỘNG QUAY LẠI ĐỌC
- Nếu không follow checklist → TỰ ĐỘNG RESET VÀ LÀM LẠI

📊 COMPLIANCE SCORING:
- Mỗi task đạt 100% checklist = +1 điểm
- Vi phạm quy trình = -2 điểm
- Mục tiêu: Duy trì điểm số dương, cải thiện liên tục

🎯 CONTINUOUS IMPROVEMENT:
- Học từ các lần vi phạm để tránh lặp lại
- Tối ưu hóa bảng từ khóa 4 cột theo thời gian
- Cải thiện accuracy của keyword matching
- Đảm bảo cross-reference consistency
```

### 🚨 QUY TRÌNH XỬ LÝ VI PHẠM - BẮT BUỘC THỰC HIỆN

```
🔥 KHI VI PHẠM - THỰC HIỆN NGAY LẬP TỨC
=====================================================================================================
1️⃣ Thừa nhận sai lầm                   → Thừa nhận lỗi ngay lập tức, không bào chữa
2️⃣ Quay về chế độ thảo luận             → Quay lại chế độ trao đổi, dừng mọi hành động
3️⃣ Đọc lại quy trình chuyên biệt        → Đọc qt/ file tương ứng trước khi tiếp tục
4️⃣ Đề xuất lại đúng cách               → Đề xuất 2-3 phương án theo đúng quy trình
5️⃣ Đợi sự chấp thuận rõ ràng           → Đợi người dùng chấp thuận rõ ràng
6️⃣ Ghi nhận bài học                    → Cập nhật compliance score và học từ lỗi
```

### 🤖 HỆ THỐNG TỪ KHÓA THÔNG MINH TÍCH HỢP - AI TỰ ĐỘNG PHÁT HIỆN & THỰC HIỆN

```
TỪ KHÓA                                           | QUY TRÌNH      | SAO LƯU | TRÌNH TỰ THỰC HIỆN
=================================================|===============|========|================================================
"phân tích|hiểu|xem|đọc|kiểm tra"                | phân_tích      | KHÔNG   | [phân_tích]
"lập kế hoạch|chia nhiệm vụ|lộ trình|plan"       | kế_hoạch       | KHÔNG   | [phân_tích→kế_hoạch]
"sửa|fix|cải thiện|cập nhật|debug"               | lập_trình      | CÓ      | [git→phân_tích→kế_hoạch→lập_trình→git]
"thêm|tạo|triển khai|xây dựng|implement"         | lập_trình      | CÓ      | [git→kế_hoạch→lập_trình→git]
"tái cấu trúc|di chuyển|chuyển đổi|refactor"     | tái_cấu_trúc   | CÓ      | [git→phân_tích→tái_cấu_trúc→kế_hoạch→lập_trình→git]
"migrate|port|recreate|restructure"              | tái_cấu_trúc   | CÓ      | [git→phân_tích→tái_cấu_trúc→kế_hoạch→lập_trình→git]
"học|tham khảo|sao chép từ|dựa trên|theo mẫu"    | học_hỏi        | KHÔNG   | [học_hỏi→kế_hoạch→lập_trình]
"làm như|copy từ|patterns|reference"             | học_hỏi        | KHÔNG   | [học_hỏi→kế_hoạch→lập_trình]
"tối ưu|đơn giản hóa|dọn dẹp|optimize"          | đơn_giản_hóa   | CÓ      | [git→đơn_giản_hóa→phân_tích→kế_hoạch→lập_trình→git]
"clean up|improve performance|simplify"          | đơn_giản_hóa   | CÓ      | [git→đơn_giản_hóa→phân_tích→kế_hoạch→lập_trình→git]
"mẫu|template|định dạng|format|example"          | mẫu_template   | KHÔNG   | [mẫu_template]
"git|commit|push|sao lưu|backup|version"         | git            | N/A     | [git]

⚠️ CRITICAL: AI PHẢI TỰ ĐỘNG DETECT TỪ KHÓA, ĐỌC qt/ FILE TƯƠNG ỨNG, VÀ THỰC HIỆN ĐÚNG TRÌNH TỰ
```

### 🔒 HỆ THỐNG KIỂM TRA TÍCH HỢP - AI PHẢI TỰ KIỂM TRA

```
🔍 MANDATORY PRE-TASK CHECKLIST - AI PHẢI TỰ HỎI VÀ TRẢ LỜI:
=====================================================================================================
BƯỚC | CÂU HỎI KIỂM TRA                                    | TRẢ LỜI     | HÀNH ĐỘNG NẾU "CHƯA"
-----|---------------------------------------------------|-------------|----------------------
1️⃣   | Đã đọc 1t.md và 0st.md chưa?                      | [CÓ/CHƯA]   | Đọc ngay lập tức
2️⃣   | Đã quét từ khóa và đọc qt/ file tương ứng chưa?   | [CÓ/CHƯA]   | Quét và đọc file
3️⃣   | Đã đọc và hiểu ƯU TIÊN TUYỆT ĐỐI chưa?           | [CÓ/CHƯA]   | Đọc lại quy trình
4️⃣   | Có định lập trình/sửa mã không?                    | [CÓ/KHÔNG]  | Nếu CÓ → tiếp tục 5-6
5️⃣   | Nếu CÓ - đã đề xuất 2-3 phương án chưa?          | [CÓ/CHƯA]   | Đề xuất phương án
6️⃣   | Người dùng đã chọn phương án chưa?                | [CÓ/CHƯA]   | Đợi user chọn
7️⃣   | Có sự cho phép rõ ràng để bắt đầu chưa?           | [CÓ/CHƯA]   | Xin phép rõ ràng

⛔ CRITICAL: CHỈ TIẾP TỤC KHI TẤT CẢ ĐỀU TRẢ LỜI "CÓ" - KHÔNG CÓ NGOẠI LỆ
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


### ⚠️ CẢNH BÁO & PHÒNG NGỪA LỖI

```
LOẠI LỖI                 | HẬU QUẢ                                    | GIẢI PHÁP PHÒNG NGỪA
========================|=========================================|=============================
❌ Không đọc guidance    | Làm sai, chất lượng kém, user nhắc nhở  | Luôn quét từ khóa và đọc qt/
❌ Không đề xuất phương án| User không có lựa chọn, không hài lòng   | Luôn đưa 2-3 phương án trước
❌ Tự ý lập trình        | Làm không đúng ý, phải làm lại          | Đợi user chọn và cho phép
❌ Quên build sau sửa code| Code không chạy, user phải nhắc         | Luôn chạy build sau thay đổi
❌ Vi phạm qt/ files     | Không tuân thủ quy trình chuyên biệt    | PHẢI tuân thủ qt/ guidance
❌ Bỏ qua consultation   | Skip trao đổi, làm không đúng ý         | KHÔNG ĐƯỢC tự ý implement

🎯 MỤC TIÊU: 95% COMPLIANCE RATE - KHÔNG CẦN USER NHẮC NHỞ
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

🤖 AUTOMATION| Auto-trigger detection                    | Bảng 4 cột: TỪ KHÓA|QUY TRÌNH|SAO LƯU|TRÌNH TỰ | MỚI
🤖 AUTOMATION| Keyword matching                          | 12 dòng keywords cho 8 quy trình         | MỚI
🤖 AUTOMATION| Mandatory checklist                       | 7 câu hỏi verification                   | MỚI
🤖 AUTOMATION| Self-correction                           | Tự động phát hiện và sửa lỗi             | MỚI
🤖 AUTOMATION| Compliance scoring                        | Theo dõi và cải thiện liên tục           | MỚI
🤖 AUTOMATION| Failure prevention                        | Cảnh báo hậu quả trước khi vi phạm        | MỚI
🤖 AUTOMATION| Cross-reference consistency               | Tất cả phần tham chiếu đến bảng chính    | MỚI

🔥 CRITICAL  | Tự động làm đúng                          | KHÔNG CẦN USER NHẮC NHỞ                  | TUYỆT ĐỐI
🔗 CONSISTENCY| Cross-reference integrity                 | Tất cả phần tham chiếu đến bảng từ khóa   | TUYỆT ĐỐI
```

---

**🎯 LOGIC FLOW HOÀN CHỈNH:**
1. **Bảng từ khóa 4 cột** → 2. **Bảng thực hiện chi tiết** → 3. **Thông tin file & quy trình** → 4. **Tóm tắt cho AI**
**Tất cả đều tham chiếu nhất quán đến cấu trúc bảng chính!**

**🤖 AI AGENT: Đọc toàn bộ file này → Tuân thủ nghiêm ngặt mọi checkpoint → An toàn và hiệu quả!**
