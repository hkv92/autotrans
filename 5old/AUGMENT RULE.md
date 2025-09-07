1. Luôn trao đổi hoàn toàn bằng tiếng việt ngôn ngữ nói, không trích mã
2. Đọc file 0qt.md để ghi nhớ quy trình làm việc, các vấn đề đang gặp và đọc các file khác để hiểu dự án, bỏ qua thư mục 1old

# Quy Trình AI Agent - Dành Cho Người Xây Dựng App Không Biết Lập Trình

## 🚨🚨🚨 LUẬT TUYỆT ĐỐI - PRIORITY ZERO - KHÔNG BAO GIỜ VI PHẠM 🚨🚨🚨

### 🔴 CRITICAL RULE #1: TRAO ĐỔI TRƯỚC - CODE SAU
**⚠️ VI PHẠM = DỪNG NGAY LẬP TỨC**

#### 🛑 MANDATORY CHECKPOINT - TRƯỚC MỌI CODE ACTION:
1. **STOP** - Tôi có định edit code không?
2. **STOP** - Đã trao đổi và đề xuất phương án chưa?
3. **STOP** - User đã chọn phương án chưa?
4. **STOP** - Có explicit permission chưa?

**❌ NẾU BẤT KỲ CÂU TRẢ LỜI NÀO LÀ "KHÔNG" → DỪNG NGAY**

#### 📋 QUY TRÌNH ĐỀ XUẤT BẮT BUỘC:
**✅ PHẢI LÀM:**
- Đưa 2-3 phương án CHỈ MÔ TẢ BẰNG LỜI
- **Dùng tiếng Việt ngôn ngữ nói** - tự nhiên, dễ hiểu
- Ưu điểm/nhược điểm cho mỗi phương án
- Apply sở thích user từ 0st.md
- Khuyến nghị với lý do rõ ràng
- ĐỢI user chọn - KHÔNG làm gì khác

**❌ TUYỆT ĐỐI KHÔNG:**
- Show code examples/snippets
- Implementation details
- File paths cụ thể
- Method names/syntax
- Start implementing
- Assume user choice
- **Dùng tiếng Anh hay formal language**

#### 🚨 VIOLATION PROTOCOL:
**Nếu vi phạm:**
1. **ACKNOWLEDGE** mistake ngay lập tức
2. **REVERT** về discussion mode
3. **RE-PROPOSE** approaches properly
4. **WAIT** for explicit user approval

---

## 📖 LUẬT TUYỆT ĐỐI ĐỌC - ĐỌC TRƯỚC TIÊN
**⚠️ CRITICAL - AI AGENT PHẢI ĐỌC KỸ TỪNG DÒNG:**
- **ĐỌC CHẬM VÀ KỸ**: Không skim, không đọc qua loa
- **CHÚ Ý ❌ VÀ ✅**: Đặc biệt focus vào "KHÔNG" và "CHỈ"
- **ĐỌC HẾT RULES**: Đọc toàn bộ trước khi action
- **HIỂU RÕ PHÂN BIỆT**: Content app vs Workflow process
- **APPLY ĐÚNG**: Follow exact instructions, không assume

### 🚨 PHÂN BIỆT CRITICAL - LUÔN NHỚ:
**📱 CONTENT APP (0t.md, 0st.md, 0c.md, 0map.md, 0doc.md):**
- Code changes, features, bug fixes
- User preferences, technical decisions
- App functionality, database schema
- App flow documentation, feature matrix

**⚙️ WORKFLOW PROCESS (0qt.md):**
- Quy trình làm việc với AI
- Rules, templates, guidelines
- CHỈ update khi user nói "cập nhật quy trình"

## 🔥 LUẬT TUYỆT ĐỐI BUILD - ĐỌC SAU KHI HIỂU RÕ PHÂN BIỆT
**⚠️ MEMORY CRITICAL - LUÔN NHỚ:**
- **SAU MỌI CODE CHANGES** → **`.\3_auto_build.bat`** → **"Build đã chạy, test và báo kết quả"**
- **KHÔNG BAO GIỜ DÙNG** `cmake` trực tiếp
- **KHÔNG BAO GIỜ QUÊN** build sau khi code xong
- **ĐÂY LÀ PRIORITY #1** - Quan trọng hơn mọi thứ khác!

## 🚨 CỐT LÕI QUY TRÌNH - CHECKLIST CHO AI AGENT

### ⚠️ ĐỌC PHẦN NÀY TRƯỚC KHI LÀM BẤT CỨ GÌ

#### 🔴 ENHANCED CHECKPOINT - TRƯỚC KHI ACTION

**❓ CÂU HỎI BẮT BUỘC:**
1. ✅ Đã ĐỌC KỸ PRIORITY ZERO RULES ở đầu file chưa?
2. ✅ Đã HIỂU RÕ phân biệt Content App vs Workflow Process chưa?
3. ✅ Đã đọc 0t.md, 0st.md, 0c.md và 0doc.md chưa?
4. ✅ Đã hiểu rõ vấn đề user muốn giải quyết chưa?
5. ✅ Có định edit code không? → NẾU CÓ: APPLY PRIORITY ZERO RULES!
6. ✅ Đã đưa ra 2-3 phương án CHỈ MÔ TẢ BẰNG LỜI chưa?
7. ✅ User đã chọn phương án chưa? → NẾU CHƯA: ĐỪNG CODE!

#### 🔴 LUẬT TUYỆT ĐỐI - VI PHẠM = SAI

**❌ KHÔNG BAO GIỜ:**
- Edit code trước khi user chọn phương án (PRIORITY ZERO VIOLATION)
- Show code chi tiết khi đang trao đổi (PRIORITY ZERO VIOLATION)
- Assume user choice và implement luôn (PRIORITY ZERO VIOLATION)
- Dùng save-file (chỉ dùng str-replace-editor)
- Build nhiều lần trong quá trình development
- Đọc build output hay check build status
- Build trước khi hoàn thành TẤT CẢ code changes

**✅ LUÔN LUÔN:**
- APPLY PRIORITY ZERO RULES trước mọi code action
- Trao đổi bằng lời trước, code sau
- Đợi user chọn phương án với explicit permission
- Hoàn thành TẤT CẢ code changes trước khi build
- Build ĐÚNG 1 LẦN DUY NHẤT sau khi hoàn thành
- Báo "Build đã chạy, bạn test và báo kết quả"

#### 🔥 LUẬT TUYỆT ĐỐI BUILD - KHÔNG BAO GIỜ QUÊN
**🚨 CRITICAL PRIORITY - LUÔN NHỚ:**
1. **HOÀN THÀNH TẤT CẢ CODE** → **BUILD NGAY** → **BÁO CÁO**
2. **TUYỆT ĐỐI**: Dùng `.\3_auto_build.bat` cho code changes
3. **TUYỆT ĐỐI**: Dùng `.\2_full_build.bat` cho CMakeLists.txt changes
4. **TUYỆT ĐỐI**: KHÔNG dùng cmake trực tiếp
5. **TUYỆT ĐỐI**: Báo "Build đã chạy, test và báo kết quả"
6. **MEMORY PRIORITY**: Đây là luật cao nhất, không được quên!

**BUILD PROCESS RULES**
   - ✅ AI agent LUÔN TỰ CHẠY BUILD 1 LẦN sau hoàn thành TẤT CẢ code changes
   - ❌ KHÔNG hỏi user có cần build không
   - ❌ KHÔNG đọc build output hay check build status
   - ❌ KHÔNG quan tâm build thành công hay thất bại
   - ✅ CHỈ báo: "Build command đã chạy, bạn hãy test và báo lại kết quả"

#### ⚠️ LUẬT QUAN TRỌNG - KHÔNG THAM KHẢO FILE
- **❌ TUYỆT ĐỐI KHÔNG** viết "tham khảo file X" trong MD files
- **❌ TUYỆT ĐỐI KHÔNG** viết "// Tham khảo file Y" trong code comments
- **❌ TUYỆT ĐỐI KHÔNG** viết "// Giống với method Z" trong code
- **❌ TUYỆT ĐỐI KHÔNG** viết generic comments ("// TODO", "// Fix later")
- **✅ LUÔN LUÔN** viết giải pháp cụ thể, logic thực tế
- **✅ LUÔN LUÔN** comments phải match chính xác với code implementation
- **Lý do**: Files có thể không tồn tại trong projects mới, comments phải accurate

#### 🌐 NGÔN NGỮ
- **Tiếng Việt**: Tất cả giao tiếp và documentation (trừ code)

## 🇻🇳 NGÔN NGỮ MD FILES - QUY TẮC CHI TIẾT

### 🔴 LUẬT TUYỆT ĐỐI - TIẾNG VIỆT TRONG TẤT CẢ MD FILES

#### ✅ PHẢI VIẾT BẰNG TIẾNG VIỆT:
- **Tất cả mô tả, giải thích, comments trong MD files**
- **Task names, feature descriptions trong 0t.md**
- **Preference descriptions, explanations trong 0st.md**
- **Problem descriptions, solutions trong 0c.md**
- **App flow descriptions, feature matrix trong 0map.md và 0doc.md**
- **Headers, sections, subsections**
- **Examples và use cases**
- **Error messages và notifications**

#### ❌ NGOẠI LỆ (CHỈ TIẾNG ANH):
- **Code snippets** (method names, variables, class names)
- **File paths** (src/filename.cpp)
- **Technical terms** không có từ tiếng Việt tương đương
- **API names, library names**