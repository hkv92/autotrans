# 📚 WORKFLOW: LEARNING FROM OTHER SOURCES

## 📍 NAVIGATION
← Quay lại: ../0.md (Master Workflow)
📋 Update tasks: ../1t.md

## 🎯 KHI NÀO DÙNG
- Học hỏi từ app khác
- Port features từ source khác
- Adaptation patterns
- Reference implementations
- Best practices research

## 🚨🚨🚨 WORKFLOW MANDATORY - AI AGENT PHẢI TUÂN THỦ 🚨🚨🚨

### **⚠️ LUẬT TUYỆT ĐỐI - KHÔNG BAO GIỜ BỎ QUA**

**🔴 AI AGENT PHẢI THỰC HIỆN ĐÚNG THỨ TỰ 6 BƯỚC SAU:**

```
BƯỚC 1: FRAMEWORK HỌC HỎI → Thực hiện 6 bước học hỏi có cấu trúc
BƯỚC 2: TẠO YÊU CẦU → Comprehensive Analysis + Requirements Synthesis
BƯỚC 3: TẠO TASK LIST → Add tasks vào 1t.md theo format chuẩn
BƯỚC 4: KIỂM TRA APP HIỆN TẠI → ĐỌC CODE THỰC TẾ (CRITICAL!)
BƯỚC 5: CONSISTENCY CHECK → Cross-reference tất cả artifacts
BƯỚC 6: IMPLEMENTATION → Chỉ code sau khi hoàn thành 5 bước trên
```

### **🔴 LUẬT TUYỆT ĐỐI:**

#### **LUẬT #1: LUÔN ĐỌC CODE THỰC TẾ**
**⚠️ KHÔNG BAO GIỜ DỰA VÀO BỘ NHỚ HAY ASSUMPTIONS**

- **✅ LUÔN LUÔN**: Đọc actual code từ source project
- **✅ LUÔN LUÔN**: Đọc actual code từ target project
- **✅ LUÔN LUÔN**: Verify current state trước khi analyze
- **❌ TUYỆT ĐỐI KHÔNG**: Assume patterns từ memory
- **❌ TUYỆT ĐỐI KHÔNG**: Skip reading actual implementation
- **❌ TUYỆT ĐỐI KHÔNG**: Rely on previous understanding

#### **LUẬT #2: SIDE-BY-SIDE COMPARISON**
**⚠️ LUÔN SO SÁNH SOURCE VS TARGET CODE THỰC TẾ**

- **✅ LUÔN LUÔN**: Read source implementation line-by-line
- **✅ LUÔN LUÔN**: Read target implementation line-by-line
- **✅ LUÔN LUÔN**: Identify exact differences
- **❌ TUYỆT ĐỐI KHÔNG**: Assume similarities without verification
- **❌ TUYỆT ĐỐI KHÔNG**: Skip detailed code comparison

#### **LUẬT #3: VERIFY BEFORE PROCEED**
**⚠️ VALIDATE MỌI ASSUMPTION VỚI ACTUAL CODE**

- **✅ LUÔN LUÔN**: Test understanding với actual code
- **✅ LUÔN LUÔN**: Confirm patterns exist in reality
- **✅ LUÔN LUÔN**: Check current vs expected state
- **❌ TUYỆT ĐỐI KHÔNG**: Proceed based on assumptions
- **❌ TUYỆT ĐỐI KHÔNG**: Skip verification steps

## 📋 6 BƯỚC LEARNING WORKFLOW

### **BƯỚC 1: FRAMEWORK HỌC HỎI (6 Sub-steps)**

#### **🧠 TRIẾT LÝ TƯ DUY:**
**"Đồng nhất trải nghiệm người dùng - Tối ưu triển khai cho bối cảnh hiện tại"**

#### **1.1 THIẾT LẬP BỐI CẢNH (Context Setting)**
**🔍 Hướng tư duy:**
```
"Hãy nghĩ về learning request như một cuộc phỏng vấn bản thân:

ĐỊNH NGHĨA SCOPE:
- Tôi đang muốn học cái gì cụ thể?
- Tại sao tôi chọn học từ source này?
- Boundary của learning session này ở đâu?
- Success sẽ trông như thế nào?

HIỂU CONTEXT GAP:
- Source app khác gì với app hiện tại?
- Constraints nào sẽ force tôi phải adapt?
- Assumptions nào tôi đang make về compatibility?
- Risk factors nào có thể surprise tôi?"
```

#### **1.2 PHÂN TÍCH NGUỒN (Source Analysis)**
- **Đọc actual code** từ source project
- **Hiểu architecture** và design patterns
- **Identify key components** và dependencies
- **Document current implementation** details

#### **1.3 PHÂN TÍCH ĐỐI TƯỢNG (Target Analysis)**
- **Đọc actual code** từ target project
- **Hiểu current state** và existing patterns
- **Identify gaps** và missing components
- **Document integration points**

#### **1.4 SO SÁNH VÀ PHÂN TÍCH (Comparison Analysis)**
- **Side-by-side comparison** source vs target
- **Identify differences** và similarities
- **Gap analysis** chi tiết
- **Compatibility assessment**

#### **1.5 THIẾT KẾ ADAPTATION (Adaptation Design)**
- **Design adaptation strategy** cho target context
- **Plan integration approach** với existing code
- **Risk mitigation** strategies
- **Success metrics** definition

#### **1.6 VALIDATION & VERIFICATION**
- **Verify understanding** với actual code
- **Test assumptions** với concrete evidence
- **Confirm feasibility** của adaptation plan
- **Final validation** trước proceed

### **BƯỚC 2: TẠO YÊU CẦU → Comprehensive Analysis + Requirements Synthesis**

#### **📋 COMPREHENSIVE ANALYSIS:**
- **Feature breakdown** chi tiết từ source
- **Technical requirements** cho target
- **Integration requirements** với existing system
- **Performance requirements** và constraints

#### **📋 REQUIREMENTS SYNTHESIS:**
- **Functional requirements** cụ thể
- **Non-functional requirements** (performance, security, etc.)
- **Integration requirements** với existing components
- **Testing requirements** và acceptance criteria

### **BƯỚC 3: TẠO TASK LIST → Add tasks vào 1t.md theo format chuẩn**

#### **📋 TASK CREATION:**
- **Dùng template chuẩn** từ **qt/templates.md**
- **Task mới nhất lên đầu** trong 1t.md
- **Tiếng Việt** cho tất cả mô tả
- **Status icons**: ❌ (chưa làm), 🔄 (đang làm), ✅ (xong)
- **Timestamp**: GMT+7 format

### **BƯỚC 4: KIỂM TRA APP HIỆN TẠI → ĐỌC CODE THỰC TẾ (CRITICAL!)**

#### **📋 CRITICAL VERIFICATION:**
- [ ] **Đọc 100% current code** thực tế
- [ ] **Đọc 100% reference code** thực tế
- [ ] **Exact comparison** và gap analysis
- [ ] **Specific plan** cho exact changes

#### **📋 PRE-EDIT PROTOCOL:**
- [ ] **View entire file** cần edit
- [ ] **Search existing implementations**
- [ ] **Identify exact modification points**
- [ ] **Verify no conflicts**

### **BƯỚC 5: CONSISTENCY CHECK → Cross-reference tất cả artifacts**

#### **📋 CROSS-REFERENCE CHECKLIST:**
- [ ] **Requirements vs Analysis** consistency
- [ ] **Tasks vs Requirements** alignment
- [ ] **Code plan vs Current state** compatibility
- [ ] **All assumptions** validated với actual code

### **BƯỚC 6: IMPLEMENTATION → Chỉ code sau khi hoàn thành 5 bước trên**

#### **📋 IMPLEMENTATION PROTOCOL:**
- [ ] **Tất cả 5 bước trước** đã PASS
- [ ] **Git operations**: Follow **qt/git.md** cho backup và rollback
- [ ] **Impact hiểu rõ** của mọi changes
- [ ] **No conflicts** với existing implementations

## 🧭 FRAMEWORK LẬP LUẬN HỌC HỎI

### **🎯 Nguyên tắc học hỏi thông minh:**
- **Hiểu trước khi copy** - Đọc code để hiểu logic
- **Adapt chứ không copy nguyên xi** - Chỉnh cho phù hợp context
- **Test sau khi implement** - Đảm bảo hoạt động đúng
- **Document những gì học được** - Ghi lại để sau này reference

### **📋 Quy trình học hỏi:**
1. **Phân tích source** - Hiểu cách hoạt động
2. **Identify patterns** - Tìm patterns có thể áp dụng
3. **Plan adaptation** - Lên kế hoạch chỉnh sửa cho phù hợp
4. **Implement incrementally** - Làm từng bước nhỏ
5. **Verify results** - Test và so sánh với mong đợi

## 🚨 CHECKPOINT SYSTEM

### **🔍 Checkpoints bắt buộc:**
- [ ] **Đã hiểu source code 100%** - Không còn phần nào mơ hồ
- [ ] **Plan adaptation rõ ràng** - Biết sẽ thay đổi gì
- [ ] **Git backup ready** - Follow **qt/git.md** procedures
- [ ] **Test plan ready** - Biết cách verify kết quả

### **🚨 Red flags - Dừng ngay nếu:**
- Không hiểu source code
- Copy nguyên xi không suy nghĩ
- Không có test plan
- Thay đổi quá nhiều cùng lúc

## 📚 SPECIALIZED TECHNIQUES

### **🔧 Code Learning:**
- **Read method by method** - Hiểu từng function
- **Trace data flow** - Follow data từ input đến output
- **Understand dependencies** - Biết cần gì để hoạt động

### **🏗️ Architecture Learning:**
- **Map components** - Hiểu cấu trúc tổng thể
- **Identify patterns** - Design patterns được dùng
- **Understand interactions** - Components tương tác như thế nào

### **📊 Performance Learning:**
- **Benchmark current** - Đo performance hiện tại
- **Identify bottlenecks** - Tìm chỗ chậm
- **Apply optimizations** - Áp dụng techniques học được

---

*📝 Workflow này cho tất cả learning tasks. Luôn đọc actual code và follow đúng 6 bước.*
