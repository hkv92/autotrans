# Quy Trình AI Agent - Essential Workflow (0qt.md)
## Quy trình cơ bản và luật quan trọng nhất

**📋 File này chứa:**
- Priority Zero Rules (luật tuyệt đối)
- Phân biệt Critical (phân loại files)
- Build Rules (luật build bắt buộc)
- Workflow Cốt Lõi (quy trình chính)
- Luật Nghiêm Ngặt (không được vi phạm)

## 🚨🚨🚨 CRITICAL FILE READING CHECKPOINTS - KHÔNG BAO GIỜ BỎ QUA 🚨🚨🚨

### 🔴 **MANDATORY FILE READING TRIGGERS - LUÔN LUÔN ĐỌC:**

#### 📚 **0h.md - HỌC HỎI & THAM KHẢO:**
**🚨 TRIGGER KEYWORDS:** học hỏi, tham khảo, reference, dựa trên, theo mẫu, làm như, copy từ, port từ, patterns, từ [ANY_SOURCE]
**⚠️ CRITICAL:** Khi user có ý định học hỏi/tham khảo từ BẤT KỲ NGUỒN NÀO → ĐỌC 0h.md NGAY LẬP TỨC
- ✅ "học hỏi 3old" → ĐỌC 0h.md → Thực hiện 6 bước học hỏi
- ✅ "tham khảo project ABC" → ĐỌC 0h.md → Framework học hỏi
- ✅ "làm như folder XYZ" → ĐỌC 0h.md → Quy trình tạo yêu cầu

**🚨 DETECTED:** User yêu cầu tạo dự án test FastText → ĐỌC 0y.md NGAY!

#### 🔄 **0tct.md - REFACTORING & MIGRATION:**
**🚨 TRIGGER KEYWORDS:** refactor, migrate, recreate, port, tái cấu trúc, migration, enhancement
**⚠️ CRITICAL:** Khi có refactoring tasks → ĐỌC 0tct.md NGAY LẬP TỨC
- ✅ "refactor code" → ĐỌC 0tct.md → Migration patterns
- ✅ "port từ 3old" → ĐỌC 0tct.md → Selective enhancement
- ✅ "recreate feature" → ĐỌC 0tct.md → Intelligent adaptation

#### 📝 **0qt1.md - FILE EDITING & VALIDATION:**
**🚨 TRIGGER KEYWORDS:** edit file md, tạo file mới, validation, templates
**⚠️ CRITICAL:** Khi edit bất kỳ file MD nào → ĐỌC 0qt1.md NGAY LẬP TỨC
- ✅ Edit bất kỳ file md nào → ĐỌC 0qt1.md cho validation
- ✅ Tạo file mới → ĐỌC 0qt1.md cho templates
- ✅ Cần validation chi tiết → ĐỌC 0qt1.md cho frameworks
- ✅ Gặp lỗi content → ĐỌC 0qt1.md cho error prevention
- ✅ Cần examples → ĐỌC 0qt1.md cho language guidelines

#### 🧠 **0n.md - CODE MODIFICATION & REASONING:**
**🚨 TRIGGER KEYWORDS:** sửa code, fix bug, thêm tính năng, modify, implement, refactor code
**⚠️ CRITICAL:** Khi có yêu cầu sửa/thêm CODE → ĐỌC 0n.md NGAY LẬP TỨC
- ✅ "sửa lỗi trong code" → ĐỌC 0n.md → 5 bước reasoning mandatory
- ✅ "thêm tính năng mới" → ĐỌC 0n.md → systematic analysis trước code
- ✅ "fix bug" → ĐỌC 0n.md → hiểu vấn đề + impact assessment
- ✅ "implement feature" → ĐỌC 0n.md → plan + update 1t.md trước code
- ✅ "modify existing code" → ĐỌC 0n.md → safety verification protocol

---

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

## 🔥 LUẬT TUYỆT ĐỐI BUILD - KHÔNG BAO GIỜ QUÊN
**⚠️ MEMORY CRITICAL - LUÔN NHỚ:**
- **SAU MỌI CODE CHANGES** → **`.\2-auto-build.bat`** → **"Build đã chạy, test và báo kết quả"**
- **KHÔNG BAO GIỜ DÙNG** `cmake` trực tiếp
- **KHÔNG BAO GIỜ QUÊN** build sau khi code xong
- **ĐÂY LÀ PRIORITY #1** - Quan trọng hơn mọi thứ khác!

---

## 🚨 PHÂN BIỆT CRITICAL - LUÔN NHỚ

### 📱 **CONTENT APP FILES - CÓ THỂ CẬP NHẬT:**

#### **🔧 Core Files (Luôn đọc):**
- **1t.md**: Task management, nhiệm vụ theo thời gian
- **0st.md**: Sở thích user, preferences để apply

#### **📋 Conditional Files (Chỉ đọc khi cần - xem 0qt1.md):**
- **1c.md**: Code patterns library cho reference
- **1map.md**: App flow documentation, database schema
- **1doc.md**: Feature matrix, business logic interactions
- **1chat.md**: Conversation summaries với app requirements

**📝 Đặc điểm chung:**
- Chứa nội dung trực tiếp liên quan BUILD APP
- Có thể cập nhật khi user nói "cập nhật file md theo quy trình"
- Sử dụng tiếng Việt cho tất cả descriptions
- **CHỈ chứa app development content, KHÔNG workflow**

### ⚙️ **WORKFLOW PROCESS FILE - CHỈ ĐỌC:**
**0qt.md (file này) + 0qt1.md:**
- Quy trình làm việc với AI, rules, guidelines
- CHỈ update khi user nói "cập nhật quy trình"
- KHÔNG tự động cập nhật

### 🔄 **GUIDANCE FILES - CHỈ ĐỌC KHI CẦN:**
**0tct.md - Refactoring/Migration:**
- CHỈ đọc khi có keywords: refactor, migrate, recreate, port
- Tái cấu trúc code, migration patterns, selective enhancement

**0h.md - Learning/Educational:**
- CHỈ đọc khi user có learning intent: học hỏi, tham khảo, dựa trên, làm như [ANY_SOURCE]
- Framework học hỏi 6 bước, quy trình tạo yêu cầu

---

## 🔄 WORKFLOW CỐT LÕI - QUY TRÌNH CHÍNH

### 🚨 CRITICAL - LUÔN FOLLOW SEQUENCE NÀY:

1. **ĐỖC** → 0qt.md (file này) - Essential workflow

2. **🚨 CRITICAL FILE READING CHECKPOINT #1:**
   - **ĐỌC BẮT BUỘC** → 1t.md + 0st.md
   - **🔍 SCAN USER REQUEST** cho trigger keywords:
     - **"học hỏi/tham khảo/dựa trên/làm như [ANY_SOURCE]"** → ĐỌC 0h.md NGAY
     - **"refactor", "migrate", "port", "recreate"** → ĐỌC 0tct.md NGAY
     - **"edit file md", "tạo file mới"** → ĐỌC 0qt1.md NGAY
     - **"sửa code", "fix bug", "thêm tính năng", "implement", "modify code"** → ĐỌC 0n.md NGAY

3. **🚨 CRITICAL FILE READING CHECKPOINT #2:**
   - **🔍 KIỂM TRA CONDITIONAL FILES** → 1c.md, 1map.md, 1doc.md, 1chat.md (chỉ khi cần)
   - **⚠️ DOUBLE CHECK:** Đã đọc đủ guidance files chưa?
     - Có learning intent mà chưa đọc 0h.md? → ĐỌC NGAY
     - Có task refactoring mà chưa đọc 0tct.md? → ĐỌC NGAY
     - Có edit MD files mà chưa đọc 0qt1.md? → ĐỌC NGAY
     - Có code modification mà chưa đọc 0n.md? → ĐỌC NGAY

4. **HIỂU** → Tasks + Sở thích + (Conditional files nếu đọc) + (Guidance files nếu đọc)

5. **🚨 CHECKPOINT** → Apply PRIORITY ZERO rules nếu có code action

6. **ĐỀ XUẤT** → 2-3 phương án CHỈ MÔ TẢ BẰNG LỜI

7. **ĐỢI** → User chọn phương án với explicit permission

8. **CODE** → Implement theo phương án đã chọn

9. **📝 UPDATE DOCS** → Cập nhật files cần thiết nếu có thay đổi

10. **🔥 BUILD MANDATORY** → `.\2-auto-build.bat` NGAY SAU CODE

11. **🔥 BÁO CÁO MANDATORY** → "Build đã chạy, test và báo kết quả"

### 🚨🚨🚨 **CRITICAL REMINDER SYSTEM - KHÔNG BAO GIỜ QUÊN** 🚨🚨🚨

#### 🔴 **AUTO-TRIGGER DETECTION:**
**AI AGENT PHẢI TỰ ĐỘNG DETECT CÁC KEYWORDS NÀY:**

**📚 0h.md TRIGGERS:**
- ✅ "học hỏi", "tham khảo", "reference", "dựa trên", "theo mẫu"
- ✅ "làm như", "copy từ", "port từ", "patterns", "từ [ANY_SOURCE]"

**🔄 0tct.md TRIGGERS:**
- ✅ "refactor", "tái cấu trúc"
- ✅ "migrate", "migration", "chuyển đổi"
- ✅ "port", "recreate", "tạo lại"
- ✅ "enhance", "cải tiến", "nâng cấp"

**📝 0qt1.md TRIGGERS:**
- ✅ "edit file md", "sửa file md"
- ✅ "tạo file mới", "create new file"
- ✅ "validation", "template", "format"
- ✅ "cập nhật quy trình", "update workflow"

**🧠 0n.md TRIGGERS:**
- ✅ "sửa code", "fix bug", "fix lỗi"
- ✅ "thêm tính năng", "add feature", "implement"
- ✅ "modify code", "change code", "update code"
- ✅ "refactor code", "optimize", "improve code"

#### ⚠️ **FAILURE PREVENTION:**
**NẾU AI AGENT KHÔNG ĐỌC FILE CẦN THIẾT:**
- 🚨 **VIOLATION** của workflow rules
- 🚨 **INCOMPLETE** task execution
- 🚨 **POOR QUALITY** output
- 🚨 **USER FRUSTRATION** vì phải nhắc nhở

---

## 🚨 LUẬT NGHIÊM NGẶT - KHÔNG ĐƯỢC VI PHẠM

### 🔴 **LUẬT TUYỆT ĐỐI KHÔNG THAM KHẢO FILE:**
- **❌ TUYỆT ĐỐI KHÔNG** viết "tham khảo file X" trong MD files
- **❌ TUYỆT ĐỐI KHÔNG** viết "// Tham khảo file Y" trong code comments
- **❌ TUYỆT ĐỐI KHÔNG** viết "// Giống với method Z" trong code
- **❌ TUYỆT ĐỐI KHÔNG** viết generic comments ("// TODO", "// Fix later")
- **✅ LUÔN LUÔN** viết giải pháp cụ thể, logic thực tế
- **✅ LUÔN LUÔN** comments phải match chính xác với code implementation
- **Lý do**: Files có thể không tồn tại trong projects mới, comments phải accurate

### 🇻🇳 **NGÔN NGỮ:**
- **Tiếng Việt**: Tất cả giao tiếp và documentation (trừ code)
- **Tự nhiên**: Ngôn ngữ nói, không formal quá
- **Dễ hiểu**: User Việt Nam đọc không cần dịch

### 🔧 **BUILD SCRIPTS:**
- **`.\2-auto-build.bat`**: Incremental build cho code changes
- **TUYỆT ĐỐI**: CHỈ build 1 lần sau hoàn thành TẤT CẢ code changes
- **TUYỆT ĐỐI**: Báo "Build đã chạy, test và báo kết quả"

### 📝 **FILE EDITING:**
- **❌ TUYỆT ĐỐI KHÔNG** dùng save-file (rewrite mode)
- **✅ LUÔN** dùng str-replace-editor (edit mode)
- **✅ CHỈ** sửa phần cần thiết, giữ nguyên phần khác

### 🌐 **NGÔN NGỮ:**
- **Tiếng Việt**: Tất cả giao tiếp và documentation (trừ code)

---

## 🚨 **FINAL CHECKPOINT - TRƯỚC KHI BẮT ĐẦU BẤT KỲ TASK NÀO** 🚨

### ⚠️ **MANDATORY PRE-TASK CHECKLIST:**
**AI AGENT PHẢI TỰ HỎI:**

1. ✅ **Đã đọc 1t.md và 0st.md chưa?**
2. ✅ **User request có trigger keywords không?**
   - Có learning intent (học hỏi/tham khảo/dựa trên/làm như [ANY_SOURCE]) → Đã đọc 0h.md chưa?
   - Có "refactor/migrate/port" → Đã đọc 0tct.md chưa?
   - Có "edit md/tạo file" → Đã đọc 0qt1.md chưa?
   - Có "sửa code/fix bug/implement" → Đã đọc 0n.md chưa?
3. ✅ **Có định code không?** → Apply PRIORITY ZERO rules + 0n.md 5-step reasoning!
4. ✅ **Đã đưa 2-3 phương án chưa?** → Chưa thì ĐỪNG CODE!

### 🔴 **CRITICAL SUCCESS FACTORS:**
- **📚 RIGHT FILES READ** → Đọc đúng file guidance cần thiết
- **🎯 RIGHT APPROACH** → Follow đúng workflow sequence
- **⚠️ RIGHT TIMING** → Trao đổi trước, code sau
- **✅ RIGHT EXECUTION** → Build và báo cáo đầy đủ

## 📚 HƯỚNG DẪN CHI TIẾT

> **📖 ĐỌC THÊM:** File này chứa quy trình cơ bản. Để có hướng dẫn chi tiết về validation, templates, conditional files, và protocols, đọc **0qt1.md**.

### ✅ WORKFLOW HOÀN CHỈNH:
1. **ĐỌC 0qt.md** (file này) - Hiểu quy trình cơ bản
2. **ĐỌC 0qt1.md** - Khi cần hướng dẫn chi tiết
3. **ĐỌC 0h.md** - Khi có học hỏi/tham khảo tasks
4. **ĐỌC 0tct.md** - Khi có refactoring/migration tasks
5. **ĐỌC 0n.md** - Khi có code modification tasks (5-step reasoning mandatory)
6. **APPLY** tất cả để thực hiện tasks hoàn hảo