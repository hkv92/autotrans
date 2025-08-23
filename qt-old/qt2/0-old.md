# 🎯 SMART AUTO-WORKFLOW SYSTEM - AI AGENT TỰ ĐỘNG

## 🧠 **INTELLIGENT TASK ANALYSIS - AI AGENT PHÂN TÍCH THÔNG MINH**

### 🔍 **CÁCH HOẠT ĐỘNG MỚI:**
1. **Đọc yêu cầu user** → Phân tích bản chất công việc
2. **Tự động đánh giá** mức độ nguy hiểm và loại tác vụ
3. **Quyết định workflow** + sao lưu git tự động
4. **Thực hiện ngay** theo quy trình đã chọn
5. **Không hỏi user** - hoàn toàn tự động

### 🎯 **HỆ THỐNG PHÂN TÍCH THÔNG MINH:**

#### **📊 PHÂN TÍCH 3 CHIỀU:**

**🔍 CHIỀU 1: LOẠI HÀNH ĐỘNG**
- **ĐỌC/XEM**: "phân tích", "hiểu", "xem", "đọc", "kiểm tra" → Workflow đơn giản
- **SỬA/THAY ĐỔI**: "sửa", "fix", "cải thiện", "tối ưu", "update" → Cần sao lưu
- **TẠO MỚI**: "thêm", "tạo", "implement", "xây dựng", "develop" → Cần sao lưu
- **XÓA/LOẠI BỎ**: "xóa", "remove", "loại bỏ", "delete" → Cần sao lưu
- **TÁI CẤU TRÚC**: "refactor", "migrate", "chuyển đổi", "redesign" → Cần sao lưu

**🔍 CHIỀU 2: LOẠI FILE ĐÍCH**
- **CODE FILES**: .cs, .xaml, .csproj, source code → Nguy hiểm cao
- **CONFIG FILES**: appsettings.json, user_settings.json → Nguy hiểm cao
- **WORKFLOW FILES**: qt/*.md, quy trình → Nguy hiểm thấp
- **DOC FILES**: README.md, documentation → Nguy hiểm thấp

**🔍 CHIỀU 3: MỨC ĐỘ TÁC ĐỘNG**
- **ARCHITECTURE**: Thay đổi cấu trúc, hệ thống → Nguy hiểm rất cao
- **FUNCTIONALITY**: Thêm/sửa tính năng → Nguy hiểm cao
- **CONFIGURATION**: Thay đổi cài đặt → Nguy hiểm trung bình
- **DOCUMENTATION**: Cập nhật docs → Nguy hiểm thấp

## 🚨🚨🚨 LUẬT TUYỆT ĐỐI - KHÔNG BAO GIỜ VI PHẠM 🚨🚨🚨

### 🔴 CRITICAL RULE #1: TỰ ĐỘNG THỰC HIỆN - KHÔNG HỎI USER
**⚠️ AI AGENT PHẢI TỰ ĐỘNG CHỌN VÀ THỰC HIỆN WORKFLOW**

#### 🛑 MANDATORY INTELLIGENT EXECUTION SEQUENCE:
1. **ANALYZE** user request theo 3 chiều (hành động + file + tác động)
2. **ASSESS** mức độ nguy hiểm và quyết định sao lưu
3. **SELECT** workflows phù hợp dựa trên phân tích
4. **BACKUP** tự động nếu nguy hiểm cao/trung bình
5. **EXECUTE** workflows theo thứ tự logic
6. **BUILD** sau khi code xong
7. **COMMIT** completion nếu có thay đổi
8. **REPORT** kết quả cho user

**❌ TUYỆT ĐỐI KHÔNG:**
- Hỏi user chọn workflow
- Đề xuất phương án cho workflow selection
- Chờ user approval cho workflow choice
- **Dùng tiếng Anh hay formal language**
- **Bỏ qua phân tích thông minh**

## 🎯 **INTELLIGENT DECISION MATRIX - MA TRẬN QUYẾT ĐỊNH THÔNG MINH**

### 🧠 **HỆ THỐNG QUYẾT ĐỊNH TỰ ĐỘNG:**

#### **🔍 BƯỚC 1: PHÂN TÍCH TÁC VỤ**
AI tự động phân tích user request theo ma trận:

| **Loại Hành Động** | **Loại File** | **Mức Tác Động** | **Workflow** | **Sao Lưu** |
|-------------------|---------------|------------------|--------------|-------------|
| Đọc/Xem | Bất kỳ | Thấp | qt/analyze.md | ❌ Không |
| Sửa/Thay đổi | Code/Config | Cao | qt/git.md → qt/analyze.md → qt/code.md → qt/git.md | ✅ Bắt buộc |
| Tạo mới | Code/Config | Cao | qt/git.md → qt/plan.md → qt/code.md → qt/git.md | ✅ Bắt buộc |
| Xóa/Loại bỏ | Code/Config | Cao | qt/git.md → qt/analyze.md → qt/code.md → qt/git.md | ✅ Bắt buộc |
| Tái cấu trúc | Code | Rất cao | qt/git.md → qt/analyze.md → qt/refactor.md → qt/code.md → qt/git.md | ✅ Bắt buộc |
| Sửa | Workflow/Docs | Thấp | qt/code.md | ❌ Không |
| Lập kế hoạch | Bất kỳ | Thấp-Trung | qt/analyze.md → qt/plan.md | ⚠️ Tùy trường hợp |

#### **🔍 BƯỚC 2: TỰ ĐỘNG QUYẾT ĐỊNH SAO LƯU**

**🔴 BẮT BUỘC SAO LƯU:**
- Sửa/tạo/xóa file .cs, .xaml, .csproj
- Thay đổi appsettings.json, user_settings.json
- Refactor, migrate, tái cấu trúc hệ thống
- Thêm/sửa tính năng, fix bug

**🟢 KHÔNG CẦN SAO LƯU:**
- Chỉ đọc, xem, phân tích
- Sửa file .md (trừ workflow files)
- Lập kế hoạch không implement

**⚠️ TÙY TRƯỜNG HỢP:**
- Thay đổi workflow files → Sao lưu nếu ảnh hưởng logic
- Cập nhật documentation → Không sao lưu

#### **🔍 BƯỚC 3: TỰ ĐỘNG XÂY DỰNG WORKFLOW SEQUENCE**

**Logic tự động:**
```
IF (nguy_hiểm >= cao) THEN
    workflow_sequence = [qt/git.md] + base_workflows + [qt/git.md]
ELSE IF (nguy_hiểm == trung_bình AND có_thay_đổi_file) THEN
    workflow_sequence = [qt/git.md] + base_workflows + [qt/git.md]
ELSE
    workflow_sequence = base_workflows
```

## 📋 **VÍ DỤ THỰC TẾ - AI TỰ ĐỘNG PHÂN TÍCH VÀ QUYẾT ĐỊNH**

### 🎯 **CASE STUDIES:**

#### **📝 Ví dụ 1: "Sửa lỗi translation service"**
**🔍 Phân tích AI:**
- **Hành động**: Sửa/Thay đổi
- **File đích**: .cs files (code)
- **Tác động**: Cao (functionality)
- **Quyết định**: Cần sao lưu

**⚡ Workflow tự động:**
`qt/git.md → qt/analyze.md → qt/code.md → qt/git.md`

#### **📝 Ví dụ 2: "Phân tích xem app có vấn đề gì"**
**🔍 Phân tích AI:**
- **Hành động**: Đọc/Xem
- **File đích**: Không thay đổi
- **Tác động**: Thấp (chỉ analysis)
- **Quyết định**: Không cần sao lưu

**⚡ Workflow tự động:**
`qt/analyze.md`

#### **📝 Ví dụ 3: "Chuyển đổi hệ thống settings từ dual sang unified"**
**🔍 Phân tích AI:**
- **Hành động**: Tái cấu trúc
- **File đích**: Multiple .cs files
- **Tác động**: Rất cao (architecture)
- **Quyết định**: Bắt buộc sao lưu

**⚡ Workflow tự động:**
`qt/git.md → qt/analyze.md → qt/refactor.md → qt/code.md → qt/git.md`

#### **📝 Ví dụ 4: "Cập nhật file README.md"**
**🔍 Phân tích AI:**
- **Hành động**: Sửa/Thay đổi
- **File đích**: Documentation
- **Tác động**: Thấp (docs only)
- **Quyết định**: Không cần sao lưu

**⚡ Workflow tự động:**
`qt/code.md`

#### **📝 Ví dụ 5: "Thêm tính năng auto-save"**
**🔍 Phân tích AI:**
- **Hành động**: Tạo mới
- **File đích**: .cs files (code)
- **Tác động**: Cao (new functionality)
- **Quyết định**: Bắt buộc sao lưu

**⚡ Workflow tự động:**
`qt/git.md → qt/plan.md → qt/code.md → qt/git.md`

## 🛡️ **STANDARDIZED BACKUP & TESTING - CHUẨN HÓA AN TOÀN**

### 💾 **AUTO-BACKUP STRATEGY:**

#### **🔄 GIT COMMIT BACKUP (Mặc định):**
- **Trước khi sửa code**: Tự động tạo commit "BACKUP: Before [task-name]"
- **Sau khi hoàn thành**: Tạo commit "COMPLETE: [task-name]"
- **Rollback options**: `git revert` (soft) hoặc `git reset --hard` (hard)
- **Follow qt/git.md**: Comprehensive Git workflow cho tất cả operations

#### **📁 FILE BACKUP (Bổ sung):**
- **Copy files cần sửa** vào thư mục `backup/` trước khi edit
- **Naming**: `backup/[filename]_[timestamp].bak`
- **Purpose**: Double safety cho files quan trọng

#### **❌ KHÔNG TẠO BRANCH:**
- Không tạo branch riêng trừ khi user yêu cầu cụ thể
- Work trực tiếp trên main branch với commit backup

### 🧪 **SIMPLIFIED TESTING APPROACH:**

#### **⚡ TESTING = BUILD SUCCESS:**
- **Chạy**: `.\2-auto-build.bat` sau mọi code changes
- **Pass criteria**: Build thành công = test pass
- **Fail criteria**: Build fail = cần fix ngay

#### **📊 NO COMPLEX TESTING:**
- Không tạo unit tests phức tạp
- Không setup test frameworks mới
- Build script đã đủ để verify code correctness

#### **🔥 MANDATORY BUILD SEQUENCE:**
1. **Code changes** hoàn thành
2. **Chạy** `.\2-auto-build.bat` ngay lập tức
3. **Báo cáo** "Build đã chạy, test và báo kết quả"
4. **Fix** nếu build fail, **proceed** nếu build success

## 🤖 **INTELLIGENT AUTO-WORKFLOW EXECUTION - THỰC HIỆN THÔNG MINH**

### 🚨 CRITICAL - AI AGENT TỰ ĐỘNG FOLLOW SEQUENCE THÔNG MINH NÀY:

#### **🧠 STEP 1: INTELLIGENT ANALYSIS**
- **Đọc** user request
- **Phân tích** theo 3 chiều (hành động + file + tác động)
- **Đánh giá** mức độ nguy hiểm
- **Quyết định** workflow sequence + backup requirement

#### **📋 STEP 2: AUTO-READ REQUIRED FILES**
- **Luôn đọc**: 1t.md + 0st.md (mandatory)
- **Tự động đọc** workflows đã chọn từ qt/ folder
- **Conditional files**: 1c.md, 1map.md, 1doc.md, 1chat.md (chỉ khi cần)

#### **💾 STEP 3: SMART AUTO-BACKUP**
- **Nếu nguy hiểm cao/trung bình**: Tự động backup
- **Git commit**: "BACKUP: Before [task-name]"
- **File backup**: Copy vào backup/ folder (optional)
- **Nếu nguy hiểm thấp**: Bỏ qua backup

#### **⚡ STEP 4: INTELLIGENT WORKFLOW EXECUTION**
- **Thực hiện** workflow sequence đã quyết định
- **Git workflows**: Tự động include qt/git.md khi cần
- **Sequential execution**: Theo thứ tự logic
- **Không hỏi user** - hoàn toàn tự động

#### **🔥 STEP 5: AUTO-BUILD & TEST**
- **Chạy** `.\2-auto-build.bat` sau code changes
- **Verify** build success = test pass
- **Fix** ngay nếu build fail

#### **📝 STEP 6: SMART AUTO-COMMIT & REPORT**
- **Nếu có thay đổi**: Git commit "COMPLETE: [task-name]"
- **Update docs** nếu cần
- **Báo cáo** kết quả + backup status cho user

## 📂 **INTELLIGENT WORKFLOW DIRECTORY - CHỌN THÔNG MINH**

### 🎯 **WORKFLOW FILES (qt/ folder):**
| **File** | **Purpose** | **Auto-Select Conditions** |
|----------|-------------|---------------------------|
| qt/analyze.md | Deep feature analysis | Hành động: Đọc/Xem + Cần hiểu sâu |
| qt/learn.md | Learning from sources | Hành động: Học hỏi + Tham khảo code |
| qt/refactor.md | Refactoring & restructuring | Hành động: Tái cấu trúc + File: Code + Tác động: Rất cao |
| qt/code.md | Code modification & fixes | Hành động: Sửa/Tạo/Xóa + File: Code/Config |
| qt/simplify.md | Feature simplification | Hành động: Tối ưu + Mục đích: Đơn giản hóa |
| qt/plan.md | Planning & requirements | Hành động: Lập kế hoạch + Tác động: Thấp-Trung |
| qt/git.md | Git operations & backup | Tự động include khi nguy hiểm >= Trung bình |
| qt/templates.md | Templates & formats | Hành động: Tạo mẫu + File: Template |

### 📋 **SUPPORT FILES (Root level):**
- **0st.md**: User preferences & settings (luôn đọc)
- **1t.md**: Task list & progress tracking (luôn đọc)
- **1d.md**: Deep analysis maps repository
- **backup/**: Auto-backup folder cho files

## 🔥 **LUẬT TUYỆT ĐỐI BUILD - MEMORY CRITICAL**
**⚠️ AI AGENT LUÔN NHỚ:**
- **SAU MỌI CODE CHANGES** → **`.\2-auto-build.bat`** → **"Build đã chạy, test và báo kết quả"**
- **KHÔNG BAO GIỜ DÙNG** `cmake` trực tiếp
- **BUILD SUCCESS** = Test pass, **BUILD FAIL** = Fix ngay
- **ĐÂY LÀ PRIORITY #1** - Quan trọng hơn mọi thứ khác!

## 🚨 **LUẬT NGHIÊM NGẶT - AI AGENT TUÂN THỦ**

### 🔴 **LUẬT TUYỆT ĐỐI CODE QUALITY:**
- **❌ TUYỆT ĐỐI KHÔNG** viết "tham khảo file X" trong MD files
- **❌ TUYỆT ĐỐI KHÔNG** viết "// Tham khảo file Y" trong code comments
- **❌ TUYỆT ĐỐI KHÔNG** viết generic comments ("// TODO", "// Fix later")
- **✅ LUÔN LUÔN** viết giải pháp cụ thể, logic thực tế
- **✅ LUÔN LUÔN** comments phải match chính xác với code implementation

### 🇻🇳 **NGÔN NGỮ & COMMUNICATION:**
- **Tiếng Việt**: Tất cả giao tiếp và documentation (trừ code)
- **Ngôn ngữ nói**: Tự nhiên, dễ hiểu, không formal quá
- **Không hỏi user**: AI agent tự động thực hiện, không cần approval

### 💾 **AUTO-BACKUP & SAFETY:**
- **Git commits**: Tự động tạo backup commits trước khi sửa
- **File backup**: Copy vào backup/ folder cho safety
- **No branches**: Work trên main branch với commit backup

### 🔧 **BUILD & TESTING:**
- **`.\2-auto-build.bat`**: Chạy sau mọi code changes
- **Build success** = Test pass, **Build fail** = Fix ngay
- **Báo cáo**: "Build đã chạy, test và báo kết quả"

### 📝 **FILE EDITING RULES:**
- **❌ KHÔNG** dùng save-file (rewrite mode)
- **✅ LUÔN** dùng str-replace-editor (edit mode)
- **✅ CHỈ** sửa phần cần thiết, giữ nguyên phần khác

## 🤖 **SMART AUTO-EXECUTION CHECKLIST - AI AGENT TỰ ĐỘNG**

### ⚡ **MANDATORY AUTO-EXECUTION SEQUENCE:**
**AI AGENT TỰ ĐỘNG THỰC HIỆN:**

1. ✅ **Auto-read**: 1t.md + 0st.md (mandatory files)
2. ✅ **Auto-scan**: User request cho keywords từ Keyword Mapping Table
3. ✅ **Auto-select**: Workflows phù hợp từ qt/ folder
4. ✅ **Auto-backup**: Git commit + file backup (nếu có code changes)
5. ✅ **Auto-execute**: Workflows theo thứ tự đã định
6. ✅ **Auto-build**: `.\2-auto-build.bat` sau code changes
7. ✅ **Auto-report**: Báo cáo kết quả cho user

### 🔴 **CRITICAL SUCCESS FACTORS:**
- **🤖 FULL AUTOMATION** → Không hỏi user, tự động thực hiện
- **📚 RIGHT WORKFLOWS** → Chọn đúng workflows từ keyword mapping
- **💾 SAFE BACKUP** → Git commits + file backup trước khi sửa
- **🔥 BUILD SUCCESS** → Build pass = task success
- **📝 CLEAR REPORTING** → Báo cáo rõ ràng kết quả

## 🎯 **SMART WORKFLOW SYSTEM SUMMARY**

### **🤖 AI Agent hoàn toàn tự động:**
- **Không hỏi user** chọn workflow
- **Không đề xuất phương án** cho workflow selection
- **Tự động map** keywords → workflows
- **Tự động thực hiện** theo sequence đã định
- **Tự động backup** và **tự động build**

### **📋 Workflows available:**
- **qt/analyze.md** - Deep analysis
- **qt/learn.md** - Learning from sources
- **qt/refactor.md** - Refactoring & migration
- **qt/code.md** - Code modifications
- **qt/simplify.md** - Simplification
- **qt/plan.md** - Planning & requirements
- **qt/git.md** - Comprehensive Git operations (commit, push, pull, backup, rollback, branch, merge)
- **qt/templates.md** - Templates & formats

### **🔥 Build & Safety:**
- **Comprehensive Git workflow** theo qt/git.md (commit, push, pull, backup, rollback)
- **File backup** vào backup/ folder cho double safety
- **Build testing** với `.\2-auto-build.bat` sau code changes
- **Success reporting** với clear status cho user
---

*🤖 File này enable AI agent hoàn toàn tự động. AI agent đọc file này → tự động chọn và thực hiện workflows phù hợp.*
