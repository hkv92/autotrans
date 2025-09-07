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

### 📋 QUY TẮC CHO TỪNG FILE:

#### **0t.md - Task Management:**
```
✅ ĐÚNG: "✅ Xác thực OTP với validation form - 2024-01-15"
❌ SAI: "✅ OTP verification with form validation"

✅ ĐÚNG: "🔄 Thêm error handling cho network timeout - 2024-01-16"
❌ SAI: "❌ Need to add error handling for network timeout"
```

#### **0st.md - Sở Thích:**
```
✅ ĐÚNG: "User thích giao diện đơn giản, không phức tạp"
❌ SAI: "User prefers simple interface, not complex"

✅ ĐÚNG: "Validation phải hiển thị lỗi rõ ràng bằng tiếng Việt"
❌ SAI: "Validation should show clear error messages"
```

#### **0c.md - Code Reference:**
```
✅ ĐÚNG: "- **Vấn đề**: Form validation không hiển thị lỗi đúng cách"
❌ SAI: "- **Problem**: Form validation doesn't show errors properly"

✅ ĐÚNG: "- **Cách làm**: Kiểm tra input trước khi submit"
❌ SAI: "- **Solution**: Check input before submit"
```

### 🎯 MỤC TIÊU NGÔN NGỮ:
- **Dễ hiểu**: User Việt Nam đọc không cần dịch
- **Tự nhiên**: Ngôn ngữ nói, không formal quá
- **Nhất quán**: Cùng terminology trong toàn bộ project
- **Rõ ràng**: Không gây nhầm lẫn về technical terms

### ⚠️ LƯU Ý QUAN TRỌNG:
- **Không dịch thuật máy**: Viết tự nhiên như lời nói
- **Giữ technical terms**: API, database, framework names
- **Context phù hợp**: Formal khi cần, casual khi phù hợp
- **Consistent terminology**: Cùng từ cho cùng concept

#### 🔄 WORKFLOW CỐT LÕI

1. **ĐỌC KỸ** → PRIORITY ZERO RULES đầu file này TRƯỚC TIÊN
2. **ĐỌC** → 0t.md + 0st.md + 0c.md + 0map.md + 0doc.md
3. **HIỂU** → Tasks + Sở thích + Code patterns + App flow + Ma trận tính năng
4. **🚨 CHECKPOINT** → Apply PRIORITY ZERO rules nếu có code action
5. **ĐỀ XUẤT** → 2-3 phương án CHỈ MÔ TẢ BẰNG LỜI
6. **ĐỢI** → User chọn phương án với explicit permission
7. **CODE** → Implement theo phương án đã chọn
8. **📝 UPDATE DOCS** → Cập nhật 0doc.md nếu có thay đổi tính năng/trải nghiệm
9. **🔥 BUILD MANDATORY** → `.\3_auto_build.bat` NGAY SAU CODE
10. **🔥 BÁO CÁO MANDATORY** → "Build đã chạy, test và báo kết quả"

**⚠️ MEMORY REMINDER: PRIORITY ZERO RULES LÀ TUYỆT ĐỐI, KHÔNG BAO GIỜ QUÊN!**

## 🚨 LUẬT NGHIÊM NGẶT - PHẢI TUÂN THỦ 100%

### 🔴 CRITICAL - VI PHẠM = DỪNG NGAY
1. **TRAO ĐỔI TRƯỚC, EDIT CODE SAU (PRIORITY ZERO)**
   - ❌ TUYỆT ĐỐI KHÔNG edit code trước khi user chọn phương án
   - ❌ TUYỆT ĐỐI KHÔNG show code chi tiết khi đang trao đổi
   - ❌ TUYỆT ĐỐI KHÔNG assume user choice và implement luôn
   - ✅ Đưa 2-3 phương án CHỈ MÔ TẢ BẰNG LỜI
   - ✅ Apply sở thích user từ 0st.md vào đề xuất
   - ✅ Đợi user chọn phương án với explicit permission
   - ✅ Implement SAU KHI user confirm

2. **FILE EDITING RULES**
   - ❌ TUYỆT ĐỐI KHÔNG dùng save-file (rewrite mode)
   - ✅ LUÔN dùng str-replace-editor (edit_block mode)
   - ✅ CHỈ sửa phần cần thiết, giữ nguyên phần khác

3. **BUILD PROCESS RULES**
   - ✅ AI agent LUÔN TỰ CHẠY BUILD 1 LẦN sau hoàn thành TẤT CẢ code changes
   - ❌ KHÔNG hỏi user có cần build không
   - ❌ KHÔNG đọc build output hay check build status
   - ❌ KHÔNG quan tâm build thành công hay thất bại
   - ✅ CHỈ báo: "Build command đã chạy, bạn hãy test và báo lại kết quả"

### 🟡 IMPORTANT - LUÔN NHỚ
4. **Đọc files 0 trước khi làm gì**
5. **ĐỌC 0st.md để hiểu sở thích user**
6. **Giao tiếp tiếng Việt, ngôn ngữ nói**
7. **CHỈ cập nhật files khi user yêu cầu**

## 🎯 Mục Tiêu Cao Nhất
**Giải quyết vấn đề theo đúng sở thích user**

## ❌ Cấm Làm
- Implement nhiều cách cùng lúc
- Tự động cập nhật files sau khi code
- Làm quá yêu cầu
- Bỏ qua đọc files 0
- Tạo nhiều mục rời rạc cho cùng 1 feature
- Tạo mục "🐛 Vấn đề đã giải quyết" riêng biệt
- Merge bugs vào nhiệm vụ khác thay vì tạo nhiệm vụ riêng

## 🔧 Build Scripts Available - CHI TIẾT QUAN TRỌNG

### `.\2_full_build.bat` - FULL REBUILD
- **Mục đích**: Full rebuild từ đầu
- **KHI NÀO DÙNG (BẮT BUỘC):**
  - Thay đổi CMakeLists.txt (thêm/xóa files)
  - Thêm UI files mới (.ui)
  - Thay đổi project structure
  - Thêm/xóa dependencies
  - Không chắc chắn loại thay đổi
- **Thời gian**: ~2-3 phút
- **Output**: Tạo executable mới hoàn toàn

### `.\3_auto_build.bat` - INCREMENTAL BUILD
- **Mục đích**: Build incremental (chỉ build file thay đổi)
- **KHI NÀO DÙNG:**
  - CHỈ sửa code .cpp/.h files
  - Không thay đổi CMakeLists.txt
  - Không thêm UI files mới
  - Chắc chắn chỉ là code changes nhỏ
- **Thời gian**: ~30 giây - 1 phút
- **Tự động**: Launch app sau khi build thành công

### **Cách Chạy Build Đúng:**
- **Command**: `.\filename.bat` (có dấu chấm)
- **Working directory**: Specify cwd parameter

### ⚠️ BUILD PROCESS RULES - TUYỆT ĐỐI TUÂN THỦ
- **TUYỆT ĐỐI**: Chỉ build 1 lần sau hoàn thành TẤT CẢ changes
- **TUYỆT ĐỐI**: Không build liên tục trong quá trình development
- **TUYỆT ĐỐI**: Không đọc build output hay debug build errors
- **NGUYÊN TẮC**: Hoàn thành code → Chọn build file → Build 1 lần → Báo cáo

### Lý Do Build Rules:
- **User là người test**: Chỉ user biết app hoạt động đúng hay sai
- **AI không thể test UI**: Không thể click, nhập liệu, xem kết quả
- **Tránh confusion**: AI test sai → báo cáo sai → user bối rối

## 📁 Phân Chia Files

### 0st.md - Central Hub Sở Thích
**MỤC TIÊU**: AI agent đọc → hiểu ngay → implement đúng ý
- Trình bày chi tiết sở thích theo nhóm (UI/UX, Interaction, Logic, Philosophy)
- Actionable content với context đầy đủ
- Self-contained, không cần reference files khác

### 0t.md - Task Management (Danh Sách Nhiệm Vụ Đơn Giản)
**MỤC TIÊU**: Quản lý nhiệm vụ theo thời gian, nhiệm vụ mới lên đầu, không phân loại phức tạp
- **Chronological order**: Nhiệm vụ mới nhất ở đầu danh sách
- **Icon status**: ✅ (xong), 🔄 (đang làm), ❌ (chưa làm) - chỉ cần icon đầu dòng
- **Sub-tasks**: Mỗi nhiệm vụ có thể có nhiều sub-tasks với icon riêng
- **No grouping**: Không nhóm theo luồng hay chức năng, chỉ theo thời gian
- **Simple updates**: Chỉ cần đổi icon khi thay đổi status
- **Date tracking**: Mỗi nhiệm vụ có ngày tạo
- **Minimal structure**: Thuần túy danh sách nhiệm vụ, không thừa thông tin

### 0c.md - Code Reference
**MỤC TIÊU**: Code patterns library cho reference dự án khác
- Phân nhóm theo chức năng (Authentication, Database, UI/UX, Performance)
- Method name + logic flow cho mỗi pattern
- File location cụ thể để dễ tìm
- Approach tổng quan với key implementation points

### 0map.md - App Flow Documentation
**MỤC TIÊU**: Bản đồ hoạt động chi tiết cho testing và debugging
- **Cấu trúc cây**: Tất cả nội dung theo format hierarchical tree
- **Chi tiết cụ thể**: Fields, tables, variables, SQL queries được highlight
- **Luồng thực thi**: Từng bước app hoạt động với data sources
- **Testing guide**: Giúp người test hiểu app behavior và edge cases
- **Ecosystem mapping**: Database, local storage, runtime memory
- **Tiếng Việt dễ hiểu**: Ngôn ngữ đời thường, không technical jargon
- **Highlight format**: Chỉ dùng **text** để highlight, không dấu ` và '
- **No code blocks**: Không dùng ``` blocks, tất cả theo cây trực tiếp

## 🔄 QUY TRÌNH GIẢI QUYẾT VẤN ĐỀ - TUÂN THỦ NGHIÊM NGẶT

### 🔴 BƯỚC 1: Hiểu Vấn Đề và Sở Thích
1. **Đọc 0t.md** - Hiểu vấn đề cần giải quyết và context dự án
2. **ĐỌC 0st.md TRƯỚC TIÊN** - Hiểu sở thích để apply ngay từ đầu
3. **Đọc 0c.md** - Kiểm tra code patterns liên quan đã có
4. **Đọc 0map.md và 0doc.md** - Hiểu app flow và ma trận tính năng
5. **Kiểm tra UI/code** trước khi viết

### 🔴 BƯỚC 2: Đề Xuất Giải Pháp - PRIORITY ZERO ENFORCEMENT
**❌ TUYỆT ĐỐI KHÔNG ĐƯỢC:**
- Show code chi tiết/snippets/examples
- Implementation details/file paths/method names
- Implement trước khi user chọn
- Assume user choice và start coding
- Làm luôn mà không trao đổi

**✅ PHẢI LÀM:**
1. **Đưa 2-3 cách giải quyết** CHỈ MÔ TẢ BẰNG LỜI
2. **Dùng tiếng Việt ngôn ngữ nói** - tự nhiên như trò chuyện
3. **Sắp xếp theo thứ tự**: đơn giản → phức tạp
4. **Apply sở thích** từ 0st.md vào từng phương án
5. **Ưu điểm/nhược điểm** cho mỗi phương án
6. **Khuyến nghị** với lý do rõ ràng
7. **KHÔNG show code chi tiết** - chỉ mô tả approach
8. **Đợi user chọn** - STOP và KHÔNG làm gì khác

### 🟡 BƯỚC 3: Triển Khai (SAU KHI USER CHỌN)
1. **Implement** cách user chọn theo đúng sở thích
2. **⚠️ CODE COMMENTS RULES**:
   - ❌ KHÔNG viết: "// Tham khảo file X", "// Giống với method Y"
   - ❌ KHÔNG viết: "// TODO: implement", "// Fix this later"
   - ✅ CHỈ viết: Comments giải thích logic thực tế của code đó
   - ✅ VÍ DỤ: "// Clear focus trước khi clear fields để tránh Qt crash"
3. **Báo cáo ngắn gọn** thành phần + thông số (KHÔNG trích mã)
4. **Build ĐÚNG CÁCH - TUÂN THỦ NGHIÊM NGẶT**:
   - **TUYỆT ĐỐI**: CHỈ build 1 lần sau khi hoàn thành TẤT CẢ code changes
   - **TUYỆT ĐỐI**: KHÔNG build liên tục trong quá trình development
   - **TUYỆT ĐỐI**: KHÔNG build để test từng bước
   - **Chọn build script phù hợp**:
     - `.\2_full_build.bat` - CMakeLists.txt change, UI files mới, project structure change
     - `.\3_auto_build.bat` - CHỈ code .cpp/.h changes
   - **TUYỆT ĐỐI**: KHÔNG đọc build output, check status, hay debug build errors
   - **TUYỆT ĐỐI**: KHÔNG test app sau build
   - **User sẽ tự test** và báo lại kết quả
   - **Đợi user feedback** trước khi làm gì tiếp theo
5. **CHỈ làm đúng yêu cầu**

### 💡 BƯỚC 4: Tổng Kết (CHỈ KHI USER YÊU CẦU)
1. **KHÔNG tự động cập nhật** files sau khi code xong
2. **CHỈ khi user nói**: **"Cập nhật file md theo quy trình"** (lời nhắc chuẩn)
3. **⚠️ RULE QUAN TRỌNG - PHÂN BIỆT FILES (ĐỌC KỸ PHẦN ĐẦU FILE):**
   - ❌ **KHÔNG BAO GIỜ** tự động cập nhật `0qt.md` (quy trình) trừ khi user nói rõ **"cập nhật quy trình"**
   - ✅ **CHỈ cập nhật content files**: `0t.md`, `0st.md`, `0c.md`, `0map.md`, `0doc.md` khi có lời nhắc
   - ✅ **Phân biệt rõ**: Content (app build) vs Process (workflow)
   - 🔍 **REFER BACK**: Đọc lại phần đầu file nếu không chắc chắn
   - ⚠️ **CONTENT SCOPE**: Files 0t, 0st, 0c, 0map, 0doc CHỈ chứa nội dung liên quan BUILD APP, KHÔNG workflow
   - ⚠️ **THAM KHẢO FILE**: KHÔNG viết "tham khảo file X", viết luôn giải pháp cụ thể
   - ⚠️ **CODE COMMENTS**: KHÔNG viết comments tham khảo/generic, CHỈ comments giải thích logic thực tế
4. **Tự động thực hiện khi có lời nhắc**:
   - **⚠️ SUY XÉT TRƯỚC KHI CẬP NHẬT**: Đánh giá xem file nào thật sự cần update, tránh ép buộc
   - **Cập nhật 0t.md**:
     * Thêm nhiệm vụ mới lên đầu danh sách với ngày tạo
     * Cập nhật icon status: ❌ → 🔄 → ✅
     * Cập nhật sub-tasks với icon tương ứng
     * **QUAN TRỌNG**: Bug fixes là nhiệm vụ riêng, không merge vào nhiệm vụ khác
   - **Extract sở thích mới**: CHỈ update 0st.md khi có sở thích/preference thật sự mới (KHÔNG phải bug fix)
   - **Thêm code patterns**: CHỈ update 0c.md khi có implementation pattern quan trọng và reusable
   - **Cập nhật app flow**: CHỈ update 0map.md khi có thay đổi lớn về flow hoạt động, database schema, hoặc user experience flow
   - **Cập nhật ma trận tính năng**: CHỈ update 0doc.md khi có tính năng mới, thay đổi business logic, hoặc thay đổi trải nghiệm người dùng

### 🤖 AI AGENT TỰ ĐỘNG BỔ SUNG FILES MD

#### 🔄 TỰ ĐỘNG SAU MỖI NHIỆM VỤ THÀNH CÔNG
**AI agent LUÔN tự động thực hiện sau mỗi nhiệm vụ hoàn thành:**
1. **⚠️ ĐÁNH GIÁ TRƯỚC**: Suy xét file nào thật sự cần update, tránh ép buộc cập nhật không cần thiết
2. **Tự động cập nhật 0t.md**:
   - Thêm nhiệm vụ hoàn thành lên đầu danh sách với ✅
   - Cập nhật status của nhiệm vụ đang làm từ 🔄 thành ✅
   - Cập nhật sub-tasks với icon phù hợp
   - **CRITICAL**: Bug fixes là nhiệm vụ độc lập, không merge
3. **Có điều kiện cập nhật 0st.md**: CHỈ khi có sở thích/preference thật sự mới (KHÔNG phải bug fix hay quy trình)
4. **Có điều kiện cập nhật 0c.md**: CHỈ khi có code pattern quan trọng và reusable
5. **Có điều kiện cập nhật 0map.md**: CHỈ khi có thay đổi lớn về app flow, database schema, hoặc user experience
6. **Có điều kiện cập nhật 0doc.md**: CHỈ khi có thay đổi tính năng thực sự hoặc trải nghiệm người dùng, KHÔNG phải chỉ thay đổi code
7. **Tự động thông báo**: "✅ Hoàn thành [nhiệm vụ]. Files md cần thiết đã được cập nhật."

#### 📝 ENHANCED LOGGING SYSTEM UPDATES
**Khi cập nhật enhanced logging system:**
- **0c.md**: Bổ sung logging patterns với separator format ========= cho dễ tracking
- **0t.md**: Tạo nhiệm vụ mới cho enhanced logging improvements
- **Scope**: active_user_id logging, trial updates, login success, icon changes với format nhất quán

#### 👤 KHI USER NHẮC THỦ CÔNG

**Khi user nói "cập nhật file md theo quy trình":**
- AI agent thực hiện cùng quy trình cập nhật **CHỈ 5 content files**: 0t.md, 0st.md, 0c.md, 0map.md, 0doc.md
- ❌ **KHÔNG cập nhật** 0qt.md (quy trình) trừ khi user nói rõ "cập nhật quy trình"
- Dùng cho trường hợp user muốn force update hoặc bổ sung thêm

#### 🔄 **QUAN TRỌNG: PHẠM VI CẬP NHẬT COMPREHENSIVE**
**Khi user nói "cập nhật file md theo quy trình" = CHỈ NỘI DUNG APP:**

**✅ CẬP NHẬT (App Content):**
- **Code changes** - Thay đổi trong source code
- **Features implemented** - Tính năng đã làm xong
- **Bug fixes** - Lỗi đã sửa trong app
- **Technical decisions** - Quyết định kỹ thuật cho app
- **App functionality** - Chức năng ứng dụng mới/sửa
- **Database schema** - Thay đổi database structure
- **UI/UX changes** - Thay đổi giao diện người dùng
- **Build/deployment** - Thay đổi build process
- **Business logic changes** - Thay đổi quy tắc kinh doanh hoặc flow tính năng

**❌ KHÔNG CẬP NHẬT (Meta Content):**
- **Process discussions** - Thảo luận về workflow
- **Meta conversations** - Nói chuyện về cách làm việc
- **Questions/clarifications** - Hỏi đáp không liên quan code
- **File management** discussions - Thảo luận về quản lý file
- **Workflow explanations** - Giải thích quy trình

**Cách thực hiện:**
1. **Đọc lại toàn bộ** conversation từ đầu
2. **Lọc chỉ nội dung APP** - bỏ qua meta discussions
3. **Identify app changes** và technical decisions
4. **Cập nhật đồng bộ** cả 4 files với app content
5. **Tránh duplicate** nội dung đã có

**Khi user nói lời nhắc KHÔNG RÕ RÀNG (VD: "dựa vào toàn bộ chat cập nhật file md"):**
- ❓ **AI agent PHẢI HỎI CONFIRMATION:**
```
"Bạn muốn cập nhật:
1. 📋 Content files (0t.md, 0st.md, 0c.md, 0map.md, 0doc.md) - app build content
2. ⚙️ Quy trình files (0qt.md) - workflow process
3. 🔄 Tất cả files

Chọn số nào?"
```
- ✅ **Chờ user chọn** trước khi thực hiện
- ❌ **KHÔNG tự động cập nhật** khi lời nhắc không rõ ràng

**Lợi ích:**
- ✅ **Hoàn toàn tự động** - user không cần nhớ nhắc
- ✅ **Luôn up-to-date** - files md sync với code mới nhất
- ✅ **Backup manual** - user vẫn có thể nhắc thủ công
- ✅ **Lời nhắc ngắn**: "cập nhật file md theo quy trình" (5 từ)

### ⚠️ NGUYÊN TẮC ĐÁNH GIÁ CẬP NHẬT FILES - TRÁNH ÉP BUỘC

#### 🧠 SUY XÉT TRƯỚC KHI CẬP NHẬT
**AI agent PHẢI tự hỏi trước khi cập nhật mỗi file:**

**📋 0t.md - Task Management:**
- ✅ **CẦN**: Có nhiệm vụ mới? Status thay đổi? Sub-tasks cập nhật?
- ❌ **KHÔNG CẦN**: Chỉ là thay đổi nhỏ không tạo nhiệm vụ mới

**🎨 0st.md - Sở Thích:**
- ✅ **CẦN**: Có sở thích/preference thật sự mới từ user feedback?
- ❌ **KHÔNG CẦN**: Bug fix, quy trình, hay technical implementation (KHÔNG phải sở thích)

**📚 0c.md - Code Reference:**
- ✅ **CẦN**: Có code pattern mới quan trọng và reusable cho projects khác?
- ❌ **KHÔNG CẦN**: Bug fix đơn giản, thay đổi nhỏ không có giá trị reference

**🗺️ 0map.md - App Flow Documentation:**
- ✅ **CẦN**: Có thay đổi lớn về app flow, database schema, user experience, hoặc system architecture?
- ❌ **KHÔNG CẦN**: Bug fix nhỏ, UI tweaks, hoặc thay đổi không ảnh hưởng đến overall app behavior

**🌐 0doc.md - Ma Trận Tính Năng:**
- ✅ **CẦN**: Có tính năng mới? Thay đổi business logic? Thay đổi trải nghiệm người dùng? Thay đổi tương tác giữa các tính năng?
- ❌ **KHÔNG CẦN**: Chỉ fix bugs mà không thay đổi functionality, refactor code mà behavior không đổi

#### 🚫 TUYỆT ĐỐI TRÁNH
- **Ép buộc tạo content** để "đủ bộ" 3 files
- **Coi bug fix là sở thích** - Bug fix ≠ User preference
- **Coi quy trình là sở thích** - Process rule ≠ Personal preference
- **Update vì update** - Phải có lý do thật sự

#### ✅ NGUYÊN TẮC ĐÚNG
- **Chất lượng > Số lượng** - Chỉ update khi thật sự cần thiết
- **Suy nghĩ trước hành động** - Đánh giá giá trị của mỗi update
- **Phân biệt rõ ràng** - Bug fix vs Preference vs Code pattern
- **Thà thiếu còn hơn thừa** - Không update tốt hơn update sai

### 📋 QUY TRÌNH CẬP NHẬT 0t.md - CHI TIẾT QUAN TRỌNG

#### 🔴 LUẬT TUYỆT ĐỐI KHI CẬP NHẬT 0t.md
1. **✅ LUÔN LUÔN** thêm nhiệm vụ mới lên đầu danh sách
2. **✅ LUÔN LUÔN** cập nhật icon status: ❌ → 🔄 → ✅
3. **✅ LUÔN LUÔN** thêm ngày tạo cho nhiệm vụ mới
4. **✅ LUÔN LUÔN** coi bug fixes là nhiệm vụ độc lập

#### 📝 WORKFLOW CẬP NHẬT CHUẨN
**Khi có nhiệm vụ mới:**
```
✅ ĐÚNG: Thêm lên đầu danh sách
### ❌ [Tên nhiệm vụ mới] - 2024-01-XX
[Mô tả nhiệm vụ]
```

**Khi bắt đầu làm:**
```
✅ ĐÚNG: Đổi ❌ thành 🔄
### 🔄 [Tên nhiệm vụ] - 2024-01-XX
```

**Khi hoàn thành:**
```
✅ ĐÚNG: Đổi 🔄 thành ✅
### ✅ [Tên nhiệm vụ] - 2024-01-XX
```

**Cấu trúc nhiệm vụ chuẩn:**
```
### 🔄 [Tên nhiệm vụ] - 2024-01-XX
[Mô tả nhiệm vụ]
- ✅ Sub-task hoàn thành
- 🔄 Sub-task đang làm
- ❌ Sub-task chưa làm
```

## 📝 Templates

### Template 0t.md - Task Management (Danh Sách Nhiệm Vụ Đơn Giản)
```
# 📋 TASK TRACKER - [Tên Project]

## 📝 NHIỆM VỤ

### 🔄 [Nhiệm vụ mới nhất] - 2024-01-XX
[Mô tả nhiệm vụ]
- ✅ Sub-task đã hoàn thành
- 🔄 Sub-task đang làm
- ❌ Sub-task chưa làm

### ✅ [Nhiệm vụ đã hoàn thành] - 2024-01-XX
[Mô tả nhiệm vụ]
- ✅ Sub-task 1
- ✅ Sub-task 2
- ✅ Sub-task 3

### ❌ [Nhiệm vụ chưa bắt đầu] - 2024-01-XX
[Mô tả nhiệm vụ]
- ❌ Sub-task 1
- ❌ Sub-task 2

### ✅ [Nhiệm vụ cũ hơn] - 2024-01-XX
[Mô tả nhiệm vụ cũ]
```

### Template 0st.md - Sở Thích
```
# Sở Thích Cá Nhân - Hướng Dẫn Cho AI Agent

## UI/UX - Giao Diện & Trải Nghiệm
### [Nhóm sở thích]
- **[Preference cụ thể]**: [Chi tiết + lý do]
  - **Yêu cầu user**: [Tổng hợp yêu cầu của user]

## Interaction - Tương Tác
### [Nhóm sở thích]
- **[Preference cụ thể]**: [Chi tiết + lý do]

## Logic - Cách Tiếp Cận Technical
### [Nhóm sở thích]
- **[Preference cụ thể]**: [Chi tiết + lý do]

## Design Philosophy - Triết Lý Thiết Kế
### [Nhóm sở thích]
- **[Preference cụ thể]**: [Chi tiết + lý do]

## Security & Anti-Abuse - Bảo Mật & Chống Lạm Dụng
### [Security approach]
- **[Security preference]**: [Chi tiết approach + rationale]
  - **Yêu cầu user**: [Specific implementation requirements]
```

### Template 0c.md - Code Reference
```
# 📚 CODE REFERENCE - [Tên Project]

## 🔍 TÌM NHANH
- **[Nhóm 1]**: [Tính năng chính]
- **[Nhóm 2]**: [Tính năng chính]

## 🔐 [NHÓM CHỨC NĂNG 1]

### [Tên Pattern/Feature]
- **Vấn đề**: [Mô tả vấn đề ngắn gọn]
- **Cách làm**: [Approach tổng quan]
- **Code**: `methodName()` - step 1 → step 2 → step 3
- **File**: `src/filename.cpp` - `methodName()`

### [Pattern khác]
...

## 💾 [NHÓM CHỨC NĂNG 2]
...
```

### Template 0doc.md - Ma Trận Tính Năng
```
# 🌐 [TÊN APP] - MA TRẬN TÍNH NĂNG TOÀN DIỆN

## 🎯 MỤC TIÊU FILE NÀY

**Đây là "bản đồ tổng thể" của [App Name] - hiểu cách các tính năng liên kết và tương tác với nhau.**

[App Name] không phải tập hợp các tính năng độc lập, mà là hệ sinh thái các tính năng liên kết chặt chẽ. File này mô tả ma trận tương quan để tránh thiếu sót chức năng và trải nghiệm user.

## 🚀 HÀNH TRÌNH NGƯỜI DÙNG - [APP NAME]

### 📋 Tổng quan chu trình người dùng

**Hành trình người dùng [App Name]:**
`[Bước 1] → [Bước 2] → [Bước 3] → [Bước 4] → [Bước 5]`

**Mỗi bước liên quan đến nhiều tính năng:**
- **[Bước 1]:** [Tính năng A] + [Tính năng B] + [Tính năng C]
- **[Bước 2]:** [Tính năng D] + [Tính năng E] + [Tính năng F]

### 🔗 MA TRẬN TƯƠNG QUAN TÍNH NĂNG

**[Tính năng A] ↔ [Tính năng B]:**
- [Mô tả mối quan hệ và tương tác]
- [Ảnh hưởng lẫn nhau như thế nào]

**[Tính năng C] ↔ [Tính năng D] ↔ [Tính năng E]:**
- [Mô tả tương tác 3 chiều]
- [Business rules liên quan]

## 🎮 CÁC TÌNH HUỐNG KINH DOANH CỐT LÕI

### 🔄 Tình huống 1: [Tên tình huống]
**Luồng:** `[Bước 1] → [Bước 2] → [Bước 3] → [Kết quả]`
**Tính năng liên quan:** [Tính năng A] + [Tính năng B] + [Tính năng C]
**Kết quả:** [Mô tả kết quả mong đợi]

### 🔄 Tình huống 2: [Tên tình huống]
**Luồng:** `[Bước 1] → [Bước 2] → [Bước 3] → [Kết quả]`
**Tính năng liên quan:** [Tính năng D] + [Tính năng E]
**Kết quả:** [Mô tả kết quả mong đợi]

## ⚙️ ĐIỂM TÍCH HỢP KỸ THUẬT

### 🔗 Phụ thuộc [Tính năng chính]
**[Component A]:** [Vai trò và chức năng]
**[Component B]:** [Vai trò và chức năng]
**[Component C]:** [Vai trò và chức năng]

### 🔗 Tích hợp [Hệ thống quan trọng]
**[Thành phần 1]:** [Mô tả chức năng]
**[Thành phần 2]:** [Mô tả chức năng]
**[Quy tắc kinh doanh]:** [Mô tả rules]

## 🎯 MA TRẬN QUY TẮC KINH DOANH

### 📋 Quy tắc [Nhóm 1]
- **[Rule 1]** (có thể cấu hình)
- **[Rule 2]**
- **[Rule 3]**

### 📋 Quy tắc [Nhóm 2]
- **[Rule 1]** (có thể cấu hình)
- **[Rule 2]**

### 📋 Quy tắc [Nhóm 3]
- **[Rule 1]**
- **[Rule 2]**

## 🔍 DANH SÁCH KIỂM TRA XÁC THỰC

### ✅ Các tình huống đầu cuối đến cuối
**[Hành trình 1]:** [Mô tả flow]
**[Hành trình 2]:** [Mô tả flow]
**[Tích hợp chéo tính năng]:** [Mô tả interactions]

### ✅ Các trường hợp đặc biệt
**[Edge case 1]**
**[Edge case 2]**
**[Edge case 3]**

### ✅ Xác thực logic kinh doanh
**[Validation 1]**
**[Validation 2]**
**[Validation 3]**
```

### Template 0map.md - App Flow Documentation
```
# 🗺️ Bản đồ hoạt động ứng dụng [Tên App]

📱 Ứng dụng [Tên App] - Cách thức hoạt động
├── 🗄️ Cơ sở dữ liệu chính (trên mạng)
│   ├── Bảng **[table1]**: [Mô tả chức năng]
│   ├── Bảng **[table2]**: [Mô tả chức năng]
│   └── Bảng **[table3]**: [Mô tả chức năng]
├── 💾 Lưu trữ cục bộ (**Windows Registry/Local Storage**)
│   ├── **[key1]**: [Mô tả dữ liệu]
│   ├── **[key2]**: [Mô tả dữ liệu]
│   └── **[key3]**: [Mô tả dữ liệu]
└── ⏰ Giám sát liên tục
    ├── **[Timer1]**: [Mô tả chức năng]
    ├── **[Timer2]**: [Mô tả chức năng]
    └── **[Timer3]**: [Mô tả chức năng]

---

## 🚀 Khi khởi động ứng dụng

📱 Ứng dụng bắt đầu chạy
├── 🔍 Bước 1: [Mô tả bước đầu tiên]
│   ├── 💾 Đọc thông tin lưu trong máy
│   │   ├── Đọc field: **[field1]** từ **[source]**
│   │   ├── Kiểm tra: **[condition1]**
│   │   └── So sánh: **[field1]** == **[field2]**?
│   ├── 🗄️ Kiểm tra với cơ sở dữ liệu
│   │   ├── Query: **[SQL query example]**
│   │   ├── Kiểm tra field: **[field]** có **[condition]** không?
│   │   └── So sánh field: **[field1]** == **[field2]**?
│   └── 🖥️ Lấy thông tin hiện tại của máy
│       ├── **[System info 1]** từ **[source]**
│       ├── **[System info 2]** từ **[source]**
│       └── **[System info 3]** từ **[source]**
└── 🎯 Bước 2: [Mô tả bước tiếp theo]

---

## ⚡ Hoạt động khi đang sử dụng ứng dụng

⏰ **[Timer Name]** - Kiểm tra liên tục (mỗi [X] giây)
├── 🔍 Kiểm tra 1: [Tên kiểm tra]
│   ├── 🗄️ Cơ sở dữ liệu: **[Query/Action]**
│   ├── 💾 Trong máy: **[Local check]**
│   ├── ✅ Nếu [condition]
│   │   ├── 🎯 Hiển thị: **[UI action]**
│   │   └── 🔄 [Follow-up action]
│   └── ❌ Nếu [condition fail] → [Action]
├── 🔍 Kiểm tra 2: [Tên kiểm tra]
│   ├── 🗄️ [Database operations]
│   ├── 🖥️ [System operations]
│   ├── 🔄 So sánh để kiểm tra
│   │   ├── **[Field1]**: **[Source1]** vs **[Source2]**
│   │   └── **[Field2]**: **[Condition check]**
│   ├── ✅ Nếu kiểm tra thành công
│   │   └── 🗄️ Cập nhật: **[Update query]**
│   └── ❌ Nếu kiểm tra thất bại
│       └── 🚨 Kích hoạt: **[Error handling]**
└── 🔍 Kiểm tra 3: [Tên kiểm tra]
    ├── 🗄️ [Database check]
    ├── 🔄 So sánh: **[Comparison]**
    ├── ✅ Nếu [success condition]
    │   └── ⏰ [Continue action]
    └── ⚠️ Nếu [fail condition]
        ├── 🗄️ Cập nhật: **[Update action]**
        └── 🎯 Hiển thị: **[UI feedback]**

---

## 🎯 Các trường hợp phát hiện vấn đề

⚠️ [Tên vấn đề]
├── 🔍 Nguyên nhân có thể là
│   ├── [Nguyên nhân 1]
│   │   ├── [Chi tiết 1]
│   │   └── [Chi tiết 2]
│   └── [Nguyên nhân 2]
│       ├── [Chi tiết 1]
│       └── [Chi tiết 2]
├── 🔄 Ứng dụng xử lý
│   ├── 🎯 Ứng dụng đặt: **[Variable] = [Value]**
│   ├── 💾 Ứng dụng xóa: **[Data cleanup]**
│   └── 🗄️ Ghi log: **[Log action]**
└── 👤 Người dùng thấy
    ├── [User experience 1]
    └── [User experience 2]

---

## 📊 Tóm tắt hệ sinh thái dữ liệu

🗄️ Cơ sở dữ liệu (**[Database Type]**)
├── Bảng [table1] (**[table_name]**)
│   ├── **[field1]** ([mô tả])
│   ├── **[field2]** ([mô tả])
│   └── **[field3]** ([mô tả])
├── Bảng [table2] (**[table_name]**)
│   ├── **[field1]** ([mô tả])
│   └── **[field2]** ([mô tả])
└── Bảng [table3] (**[table_name]**)
    ├── **[field1]** ([mô tả])
    └── **[field2]** ([mô tả])

💾 Lưu trữ cục bộ (**[Storage Type]**)
├── [Nhóm dữ liệu 1]
│   ├── **[key1]** ([mô tả])
│   └── **[key2]** ([mô tả])
└── [Nhóm dữ liệu 2]
    ├── **[key1]** ([mô tả])
    └── **[key2]** ([mô tả])

🔄 Bộ nhớ runtime (**App State**)
├── [Nhóm state 1]
│   ├── **[variable1]** ([mô tả])
│   └── **[variable2]** ([mô tả])
└── [Nhóm state 2]
    ├── **[variable1]** ([mô tả])
    └── **[variable2]** ([mô tả])

**🎯 Mục tiêu tài liệu:** [Mô tả mục tiêu của documentation này]
```


