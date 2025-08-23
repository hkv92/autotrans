# 🔧 WORKFLOW: CODE MODIFICATION

## 📍 NAVIGATION
← Quay lại: ../0.md (Master Workflow)
🏠 Root files: ../0st.md, ../1t.md, ../1d.md
🛡️ Safety practices: templates.md (Common Code Practices)
🔗 Related: refactor.md, simplify.md (cùng sửa code)

## 🎯 KHI NÀO DÙNG
- Sửa bug trong code
- Thêm tính năng mới
- Modify existing implementation
- Fix lỗi logic

## 🚨🚨🚨 LUẬT TUYỆT ĐỐI - AI AGENT PHẢI TUÂN THỦ 🚨🚨🚨

### **⚠️ KHÔNG BAO GIỜ SỬA CODE MÀ KHÔNG HOÀN THÀNH 5 BƯỚC NÀY**

**🔴 MANDATORY SEQUENCE - KHÔNG ĐƯỢC BỎ QUA:**
```
BƯỚC 1: HIỂU CHÍNH XÁC VẤN ĐỀ → Phân tích yêu cầu user
BƯỚC 2: TÌM HIỂU TOÀN CẢNH CODE → Deep analysis codebase
BƯỚC 3: PHÂN TÍCH TÁC ĐỘNG → Impact assessment
BƯỚC 4: LẬP KẾ HOẠCH CỤ THỂ → Plan + Update 1t.md
BƯỚC 5: KIỂM TRA AN TOÀN → Final verification + Execute
```

## 📋 5 BƯỚC BẮT BUỘC

### **🔍 BƯỚC 1: HIỂU CHÍNH XÁC VẤN ĐỀ**

#### **🎯 Mục tiêu:** Hiểu đúng 100% yêu cầu của user

#### **📋 CHECKLIST BẮT BUỘC:**
- [ ] **User muốn gì cụ thể?** - Không phải nghĩ user cần gì
- [ ] **Vấn đề hiện tại ở đâu?** - Xác định root cause
- [ ] **Kết quả mong đợi như thế nào?** - Expected behavior
- [ ] **Có ràng buộc gì không?** - Constraints và limitations
- [ ] **Scope bao gồm những gì?** - Ranh giới rõ ràng

#### **🚨 RED FLAGS - DỪNG NGAY NẾU:**
- Không hiểu rõ yêu cầu user
- Yêu cầu mơ hồ, không cụ thể
- Conflicting requirements
- Scope quá rộng hoặc không rõ ràng

#### **✅ GREEN LIGHT - CHỈ PROCEED KHI:**
- Hiểu rõ 100% yêu cầu user
- Có thể explain lại yêu cầu bằng từ ngữ khác
- Scope được define rõ ràng
- Không có ambiguity

### **🔍 BƯỚC 2: TÌM HIỂU TOÀN CẢNH CODE**

#### **🎯 Mục tiêu:** Hiểu đầy đủ current state và related code

#### **📋 CHECKLIST BẮT BUỘC:**
- [ ] **Code hiện tại đang làm gì?** - Current implementation
- [ ] **Tìm tất cả files liên quan** - Complete file mapping
- [ ] **Có dependencies nào không?** - Service dependencies
- [ ] **Có patterns tương tự đã implement?** - Existing patterns
- [ ] **Interface và implementation có match?** - Consistency check
- [ ] **Mock vs real implementations** - Implementation status

#### **🔧 TOOLS PHẢI SỬ DỤNG:**
- `codebase-retrieval` - Tìm related code
- `view` - Đọc actual files
- `search` - Tìm patterns và references
- [ ] **Mock vs real implementations** - Implementation status

#### **🔧 TOOLS PHẢI SỬ DỤNG:**
- `codebase-retrieval` - Tìm related code
- `view` - Đọc actual files
- `search` - Tìm patterns và references

#### **🚨 RED FLAGS - DỪNG NGAY NẾU:**
- Dựa vào memory thay vì đọc actual code
- Assume patterns mà không verify
- Không tìm được related files
- Phát hiện nhiều conflicts

#### **✅ GREEN LIGHT - CHỈ PROCEED KHI:**
- Đã đọc tất cả related code
- Hiểu rõ current implementation
- Map được tất cả dependencies
- Verified existing patterns

### **🔍 BƯỚC 3: PHÂN TÍCH TÁC ĐỘNG**

#### **🎯 Mục tiêu:** Đánh giá impact và risk của changes

#### **📋 CHECKLIST BẮT BUỘC:**
- [ ] **Sửa chỗ này ảnh hưởng đâu khác?** - Ripple effects
- [ ] **Có break tính năng nào không?** - Breaking changes
- [ ] **Có cách an toàn hơn không?** - Alternative approaches
- [ ] **Risk vs benefit như thế nào?** - Cost-benefit analysis
- [ ] **Thread safety có bị ảnh hưởng?** - Concurrency impact
- [ ] **Performance có thay đổi?** - Performance implications

#### **🧠 ANALYSIS FRAMEWORK:**
```
POSITIVE IMPACTS:
- Benefit 1: [Mô tả lợi ích]
- Benefit 2: [Mô tả lợi ích]

NEGATIVE IMPACTS:
- Risk 1: [Mô tả risk + mitigation]
- Risk 2: [Mô tả risk + mitigation]

ALTERNATIVES:
- Option 1: [Approach + pros/cons]
- Option 2: [Approach + pros/cons]
```
- [ ] **Thread safety có bị ảnh hưởng?** - Concurrency impact
- [ ] **Performance có thay đổi?** - Performance implications

#### **🧠 ANALYSIS FRAMEWORK:**
```
POSITIVE IMPACTS:
- Benefit 1: [Mô tả lợi ích]
- Benefit 2: [Mô tả lợi ích]

NEGATIVE IMPACTS:
- Risk 1: [Mô tả risk + mitigation]
- Risk 2: [Mô tả risk + mitigation]

ALTERNATIVES:
- Option 1: [Approach + pros/cons]
- Option 2: [Approach + pros/cons]
```

#### **🚨 RED FLAGS - DỪNG NGAY NẾU:**
- High risk với low benefit
- Nhiều breaking changes
- Không có mitigation strategy
- Impact không thể predict

#### **✅ GREEN LIGHT - CHỈ PROCEED KHI:**
- Risk được identify và có mitigation
- Benefit outweigh costs
- No critical breaking changes
- Impact được hiểu rõ

### **🔍 BƯỚC 4: LẬP KẾ HOẠCH CỤ THỂ**

#### **🎯 Mục tiêu:** Tạo implementation plan chi tiết

#### **📋 CHECKLIST BẮT BUỘC:**
- [ ] **Sửa ở đâu, như thế nào?** - Specific modification points
- [ ] **Thứ tự thực hiện ra sao?** - Step-by-step sequence
- [ ] **Plan B nếu có vấn đề?** - Rollback strategy
- [ ] **Testing checkpoints ở đâu?** - Verification points
- [ ] **Build strategy như thế nào?** - Build approach

#### **📝 CẬP NHẬT 1t.md BẮT BUỘC:**
> **Sử dụng template từ qt/templates.md**

#### **🔧 IMPLEMENTATION PLAN:**
- **Git operations**: Follow **qt/git.md** cho backup procedures
- **File backup**: Follow **qt/templates.md** safety protocol
- **Task format chuẩn** với timestamp GMT+7
- **Implementation plan** chi tiết từng bước
- **Bao gồm BUILD step** bắt buộc
- **Có verification** cho mỗi bước

#### **✅ GREEN LIGHT - CHỈ PROCEED KHI:**
- Plan chi tiết và executable
- 1t.md đã được update
- Rollback strategy sẵn sàng
- All steps có verification

### **🔍 BƯỚC 5: KIỂM TRA AN TOÀN & THỰC HIỆN**

#### **🎯 Mục tiêu:** Final verification và safe execution

#### **📋 FINAL CHECKLIST:**
- [ ] **Đã hiểu đủ chưa?** - Complete understanding
- [ ] **Có chắc chắn không?** - Confidence level
- [ ] **All 4 bước trước đã PASS?** - Previous steps verified
- [ ] **Ready for implementation?** - Go/no-go decision

#### **🔧 EXECUTION PROTOCOL:**
1. **Git backup**: Follow **qt/git.md** backup workflow
2. **Update 1t.md status**: ❌ → 🔄
3. **Execute plan step-by-step**
4. **🔥 BUILD MANDATORY**:
   - **CHỈ BUILD 1 LẦN** sau khi hoàn thành TẤT CẢ code changes
   - **Working Directory**: Current autoTrans directory
   - **Command**: `start 2-auto-build.bat` (Windows CMD terminal)
   - **KHÔNG ĐỢI KẾT QUẢ** - chỉ khởi chạy và báo cáo
   - **KHÔNG ĐỌC OUTPUT** - user sẽ test và báo lại
5. **Git completion**: Follow **qt/git.md** completion workflow
6. **Update 1t.md completion**: 🔄 → ✅
7. **Report results**: "Build đã chạy, test và báo kết quả"

#### **🔧 TẠI SAO DÙNG `start` COMMAND:**
- **`start 2-auto-build.bat`**: Mở independent window, giống double-click ✅
- **`cmd /c 2-auto-build.bat`**: Blocking execution, có thể timeout ❌
- **Simulate user behavior**: Exactly như user double-click file
- **No interference**: Independent process, không bị automation tool interference

#### **🚨 BUILD RULES:**
- ❌ **TUYỆT ĐỐI KHÔNG** build liên tục trong quá trình development
- ❌ **TUYỆT ĐỐI KHÔNG** đọc build output hay check status
- ❌ **TUYỆT ĐỐI KHÔNG** test app sau build
- ❌ **TUYỆT ĐỐI KHÔNG** hỏi user có cần build không
- ✅ **CHỈ KHỞI CHẠY 1 LẦN, BÁO CÁO, ĐỢI USER**
- ✅ **SỬ DỤNG WINDOWS CMD TERMINAL** (không phải bash)
- ✅ **COMMAND CHÍNH XÁC**: `start 2-auto-build.bat` (không dùng `cmd /c`)

#### **📝 POST-COMPLETION UPDATE 1t.md:**
> **Sử dụng completion template từ qt/templates.md**

#### **🚨 EMERGENCY STOP CONDITIONS:**
- Unexpected errors during implementation
- Build failures không thể resolve (nhưng vẫn báo "Build đã chạy, test và báo kết quả")
- Breaking changes phát hiện muộn
- User feedback negative

#### **✅ SUCCESS INDICATORS:**
- Code changes hoàn thành
- Build command executed (không cần check kết quả)
- 1t.md updated properly
- No breaking changes detected during implementation
- User requirements met theo plan

## 🛡️ SAFETY PROTOCOLS

### **🚨 VIOLATION DETECTION:**
**NẾU AI AGENT VI PHẠM BẤT KỲ BƯỚC NÀO:**
1. **STOP** implementation ngay lập tức
2. **ACKNOWLEDGE** violation
3. **RESTART** từ bước bị vi phạm
4. **COMPLETE** tất cả checkboxes trước khi proceed

### **🔄 RECOVERY PROTOCOL:**
**NẾU GẶP VẤN ĐỀ TRONG QUÁ TRÌNH:**
1. **STOP** current action
2. **ASSESS** situation
3. **APPLY** rollback strategy nếu cần
4. **RE-EVALUATE** từ BƯỚC 3 (Phân tích tác động)
5. **UPDATE** plan accordingly

## 📚 INTEGRATION VỚI CÁC QUY TRÌNH KHÁC

### **🔗 LIÊN KẾT VỚI CÁC FILES:**
- **0.md**: Quy trình cơ bản - đọc trước
- **qt/templates.md**: Templates cho 1t.md update - reference cho BƯỚC 4
- **0st.md**: User preferences - apply trong implementation
- **qt/refactor.md**: Khi có refactoring/migration tasks
- **qt/learn.md**: Khi cần học hỏi từ reference project

## 🎯 KHI NÀO SỬ DỤNG WORKFLOW NÀY

### **✅ SỬ DỤNG KHI:**
- **Mọi yêu cầu sửa code** từ user
- **Bug fixes** và improvements
- **Feature additions** và modifications
- **Refactoring** và optimization
- **Integration** tasks

### **❌ KHÔNG CẦN KHI:**
- **Chỉ đọc code** để hiểu
- **Explanation** requests
- **Documentation** updates only
- **Non-code** tasks

---

*📝 Workflow này dành cho tất cả code modification tasks. Luôn follow đúng 5 bước để đảm bảo an toàn.*
