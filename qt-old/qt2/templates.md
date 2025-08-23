# 📝 TEMPLATES & FORMATS REPOSITORY

## 📍 NAVIGATION
← Quay lại: ../0.md (Master Workflow)

## 🎯 MỤC TIÊU
Chứa tất cả templates, formats, và examples chuẩn cho tất cả workflows.

## 📋 TASK TEMPLATES

### **📋 Task Chuẩn cho 1t.md:**
```markdown
### ❌ [Tên task cụ thể] - HH:MM-DD/MM/YYYY (GMT+7)
**Mô tả**: [Mô tả chi tiết task]
**Chi tiết**:
- ❌ [Sub-task 1]
- ❌ [Sub-task 2]
- ❌ [Sub-task 3]
**Mục tiêu**: [Kết quả mong đợi]
```

### **📋 Implementation Plan:**
```
BƯỚC 1: [Hành động] - [File] - [Method/Section]
BƯỚC 2: [Hành động] - [File] - [Method/Section]
BƯỚC 3: [Hành động] - [File] - [Method/Section]
BUILD: .\2-auto-build.bat
VERIFY: [Cách kiểm tra]
```

### **📋 Context Setting (cho Refactor):**
```
Tôi cần tái cấu trúc [COMPONENT/FEATURE] để [MỤC TIÊU].

TÌNH HUỐNG:
- Vấn đề hiện tại: [VẤN ĐỀ CỤ THỂ]
- Ảnh hưởng user: [USER EXPERIENCE ISSUES]
- Giới hạn kỹ thuật: [TECHNICAL LIMITATIONS]

YÊU CẦU:
- [YÊU CẦU 1]
- [YÊU CẦU 2]
```

### **📋 Task Status Icons:**
- ✅ **Completed** - Task hoàn thành
- 🔄 **In Progress** - Đang thực hiện
- ⏳ **Pending** - Chờ thực hiện
- ❌ **Cancelled** - Đã hủy
- 🚧 **Blocked** - Bị chặn

## 📊 ANALYSIS TEMPLATES

### **📊 1d.md Deep Analysis Format:**
```markdown
## 🔍 [FEATURE NAME] - DEEP ANALYSIS - [DD/MM/YYYY HH:MM GMT+7] (LATEST)

### 📊 DEEP ANALYSIS QUICK REFERENCE
- **Deep Analysis Score**: [Score]/100
- **Code Complexity Score**: [Score]/100
- **Deep Understanding Level**: [Surface/Moderate/Deep/Complete]
- **Risk Level**: [Low/Medium/High/Critical]
- **Deep Optimization Priority**: [Low/Medium/High]
- **Estimated Deep Refactor Effort**: [Hours/Days]
- **Status**: [Deep Analysis/Planning/Implementation/Complete]
```

## 🔧 CODE TEMPLATES

### **🔧 Method Documentation Template:**
```csharp
/// <summary>
/// [Brief description of what method does]
/// </summary>
/// <param name="paramName">[Parameter description]</param>
/// <returns>[Return value description]</returns>
/// <exception cref="ExceptionType">[When this exception is thrown]</exception>
```

### **🔧 Class Documentation Template:**
```csharp
/// <summary>
/// [Class purpose and responsibility]
/// </summary>
/// <remarks>
/// [Additional details, usage notes, patterns used]
/// </remarks>
```

## 📝 DOCUMENTATION TEMPLATES

### **📝 MD File Header Template:**
```markdown
# 🎯 [TITLE] - [PURPOSE]

## 🎯 MỤC TIÊU FILE NÀY
[Brief description of file purpose]

## 📋 NỘI DUNG CHÍNH
- [Main section 1]
- [Main section 2]
- [Main section 3]
```

### **📝 Section Template:**
```markdown
## 🔍 [SECTION NAME]

### **🎯 Mục tiêu:** [What this section achieves]

#### **📋 CHECKLIST BẮT BUỘC:**
- [ ] [Required step 1]
- [ ] [Required step 2]
- [ ] [Required step 3]

#### **✅ COMPLETION CRITERIA:**
- [Success indicator 1]
- [Success indicator 2]
```

## 🚨 VALIDATION TEMPLATES

### **🚨 Red Flags - Dừng ngay:**
```markdown
## 🚨 DỪNG NGAY NẾU:
- [Điều kiện nguy hiểm]
- [Vấn đề nghiêm trọng]
- [Thiếu thông tin quan trọng]
```

### **✅ Green Light - Được phép tiếp tục:**
```markdown
## ✅ CHỈ TIẾP TỤC KHI:
- [Điều kiện an toàn]
- [Thông tin đầy đủ]
- [Sẵn sàng thực hiện]
```

### **🔧 Error Prevention:**
```markdown
## 🔧 TRÁNH LỖI:
- [Kiểm tra trước khi làm]
- [Backup quan trọng]
- [Test từng bước]
```

## 🛡️ COMMON CODE PRACTICES

### **🔒 Safety Protocol - Dùng cho TẤT CẢ quy trình sửa code:**

#### **GIT OPERATIONS:**
> **📍 Reference**: Follow **qt/git.md** cho tất cả git backup và rollback procedures

#### **FILE BACKUP - KHI CẦN THIẾT:**
```bash
# 1. Tạo thư mục backup nếu chưa có
mkdir -p backup

# 2. Backup files sẽ sửa với timestamp
cp [file-cần-sửa] backup/[file-name]_$(date +%Y%m%d_%H%M%S).bak
```

#### **SAU KHI SỬA CODE:**
```bash
# 1. Build bắt buộc
.\2-auto-build.bat

# 2. Test cơ bản
# [Test steps cụ thể theo tính năng]

# 3. Verify không phá tính năng khác
# [Verification steps]
```

### **🚨 Red Flags Chung - DỪNG NGAY NẾU:**
- Không hiểu rõ code hiện tại
- Không có plan cụ thể từng bước
- Thay đổi quá nhiều files cùng lúc
- Không biết cách test kết quả
- Không có backup

### **✅ Green Light Chung - CHỈ TIẾP TỤC KHI:**
- Hiểu 100% code cần sửa
- Plan từng bước rõ ràng
- Đã backup files quan trọng
- Có cách test và verify
- Sẵn sàng rollback nếu cần

### **🔄 Rollback Protocol:**
> **📍 Git Rollback**: Follow **qt/git.md** rollback procedures

**File Rollback (nếu cần):**
```bash
# Khôi phục file từ backup
cp backup/[file-name]_[timestamp].bak [file-gốc]
```

## 📊 REPORTING TEMPLATES

### **📊 Progress Report Template:**
```markdown
## 📊 PROGRESS REPORT - [DATE]

### ✅ COMPLETED:
- [Completed item 1]
- [Completed item 2]

### 🔄 IN PROGRESS:
- [Current item 1] - [Progress %]
- [Current item 2] - [Progress %]

### ⏳ NEXT STEPS:
- [Next item 1]
- [Next item 2]

### 🚧 BLOCKERS:
- [Blocker 1] - [Resolution plan]
```

## 🚨 MANDATORY READING CHECKLIST - TRƯỚC MỌI FILE EDITING

### ⚠️ CRITICAL - AI AGENT PHẢI COMPLETE CHECKLIST NÀY TRƯỚC KHI EDIT BẤT KỲ FILE NÀO

#### 📋 **PRE-EDITING VERIFICATION CHECKLIST:**
```
□ 1. ĐÃ ĐỌC KỸ section "PHÂN BIỆT CRITICAL"
□ 2. ĐÃ HIỂU RÕ phân biệt Content App vs Workflow Process
□ 3. ĐÃ ĐỌC section "CONTENT VALIDATION FRAMEWORK"
□ 4. ĐÃ KIỂM TRA file đích thuộc loại nào (Content/Workflow/Guidance)
□ 5. ĐÃ ÁP DỤNG validation criteria cho file type tương ứng
□ 6. ĐÃ VERIFY content chỉ liên quan BUILD APP (nếu là Content file)
□ 7. ĐÃ LOẠI BỎ workflow/file management content (nếu là Content file)
```

#### 🔴 **VIOLATION PROTOCOL:**
**NẾU SKIP BẤT KỲ BƯỚC NÀO → DỪNG NGAY → ĐỌC LẠI CHECKLIST**

## 🚨 PHÂN BIỆT CRITICAL - LUÔN NHỚ

### **📱 CONTENT APP FILES - CÓ THỂ CẬP NHẬT:**

#### **🔧 Core Files (Luôn đọc):**
- **1t.md**: Task management, nhiệm vụ theo thời gian
- **0st.md**: Sở thích user, preferences để apply

#### **📋 Conditional Files (Chỉ đọc khi cần):**
- **1c.md**: Code patterns library cho reference
- **1map.md**: App flow documentation, database schema
- **1doc.md**: Feature matrix, business logic interactions
- **1chat.md**: Conversation summaries với app requirements

#### **📝 Đặc điểm chung:**
- Chứa nội dung trực tiếp liên quan BUILD APP
- Có thể cập nhật khi user nói "cập nhật file md theo quy trình"
- Sử dụng tiếng Việt cho tất cả descriptions
- **CHỈ chứa app development content, KHÔNG workflow**

### **⚙️ WORKFLOW PROCESS FILES - CHỈ ĐỌC:**
**0.md + qt/*.md:**
- Quy trình làm việc với AI, rules, guidelines
- CHỈ update khi user nói "cập nhật quy trình"
- KHÔNG tự động cập nhật

## 🛡️ ERROR PREVENTION PROTOCOLS - STEP-BY-STEP VERIFICATION

### 🚨 CRITICAL - MANDATORY PROTOCOLS TRƯỚC KHI EDIT BẤT KỲ FILE NÀO

#### 📋 **PROTOCOL 1: FILE TYPE IDENTIFICATION**
```
STEP 1: Identify target file
STEP 2: Check file classification:
  - Content App Files: 1t.md, 0st.md, 1c.md, 1map.md, 1doc.md, 1chat.md
  - Workflow Process: 0.md, qt/*.md
STEP 3: Apply appropriate validation framework
```

#### 📋 **PROTOCOL 2: CONTENT VERIFICATION (For Content App Files)**
```
STEP 1: List all items muốn ghi vào file
STEP 2: For each item, ask validation questions:
  Q1: Có phải app development content không?
  Q2: User có thể see/use trong app không?
  Q3: Có affect app behavior/functionality không?
STEP 3: LOẠI BỎ items có bất kỳ answer "KHÔNG"
STEP 4: CHỈ GHI items có tất cả answers "CÓ"
```

#### 📋 **PROTOCOL 3: COMMON MISTAKE PREVENTION**
```
BEFORE WRITING, CHECK:
❌ Có mention "workflow", "file management", "AI agent" không?
❌ Có mention "0.md", "template", "conversation management" không?
❌ Có mention "reading rules", "detection logic" không?
❌ Có mention "documentation structure" không?

NẾU CÓ BẤT KỲ ITEM NÀO → REVIEW LẠI → LOẠI BỎ
```

## 🚨 VALIDATION QUESTIONS - PHẢI TRẢ LỜI TRƯỚC KHI GHI

**Cho mỗi item muốn ghi vào Content file:**
1. ❓ **Có phải app feature/functionality không?**
2. ❓ **User có thể thấy/sử dụng trong app không?**
3. ❓ **Có ảnh hưởng đến app behavior không?**
4. ❓ **Có liên quan đến code implementation không?**

**NẾU BẤT KỲ CÂU TRẢ LỜI NÀO LÀ "KHÔNG" → LOẠI BỎ KHỎI CONTENT FILE**

## 📝 LANGUAGE GUIDELINES

### 🇻🇳 **NGÔN NGỮ CHO MD FILES:**
- **Tiếng Việt ngôn ngữ nói**: Tự nhiên, dễ hiểu
- **Không formal**: Tránh ngôn ngữ văn phòng
- **Dễ đọc**: User Việt Nam đọc không cần dịch
- **Consistent**: Cùng style trong toàn bộ file

---

*📝 File này chứa tất cả templates chuẩn. Luôn sử dụng templates này để đảm bảo consistency.*
