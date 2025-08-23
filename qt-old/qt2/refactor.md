# 🏗️ WORKFLOW: REFACTORING & RESTRUCTURING

## 📍 NAVIGATION
← Quay lại: ../0.md (Master Workflow)
🛡️ Safety practices: templates.md (Common Code Practices)
🔗 Related: code.md, simplify.md (cùng sửa code)
📊 Deep analysis: analyze.md (phân tích trước refactor)
🔍 Deep analysis: analyze.md

## 🎯 KHI NÀO DÙNG
- Tái cấu trúc code
- Migration patterns
- Complete refactoring
- Architecture redesign
- Code cleanup

## 🚨🚨🚨 NGUYÊN TẮC TUYỆT ĐỐI - KHÔNG BAO GIỜ VI PHẠM 🚨🚨🚨

### **⚠️ LUẬT TUYỆT ĐỐI:**
**KHÔNG BAO GIỜ XÓA MÀ KHÔNG BIẾT AI ĐANG DÙNG**

### **🎯 MỤC ĐÍCH REFACTORING:**
- **An toàn** - Không làm crash system
- **Có kiểm soát** - Mỗi bước đều có thể rollback
- **Đơn giản hóa** - Code mới dễ maintain hơn
- **Ổn định** - Ít bugs hơn version cũ
- **Toàn diện** - Giải quyết root cause, không chỉ symptoms

## 📋 FRAMEWORK APPROACHES

### **🤖 APPROACH 1: STRUCTURED REFACTORING (Incremental)**
**🎯 Khi nào dùng:** Refactoring từng phần, giữ nguyên architecture tổng thể

#### **6 BƯỚC FRAMEWORK:**

**BƯỚC 1: THIẾT LẬP BỐI CẢNH (Context Setting)**
- **Mục tiêu:** Cung cấp đầy đủ thông tin để hiểu tình huống
- **Dùng template** "Context Setting" từ **qt/templates.md**
- **Bao gồm:** Vấn đề hiện tại, ảnh hưởng user, giới hạn kỹ thuật

**BƯỚC 2: PHÂN TÍCH SÂU VẤN ĐỀ (Deep Problem Analysis)**
- **Mục tiêu:** Hiểu sâu root cause và toàn bộ complexity
- **Checklist:**
  - [ ] Identify root cause vs symptoms
  - [ ] Map current architecture
  - [ ] Analyze performance bottlenecks
  - [ ] Document technical debt

**BƯỚC 3: THIẾT KẾ GIẢI PHÁP (Solution Design)**
- **Mục tiêu:** Tạo architecture mới tối ưu
- **Deliverables:**
  - New architecture diagram
  - Migration strategy
  - Risk assessment
  - Success metrics

**BƯỚC 4: LẬP KẾ HOẠCH TRIỂN KHAI (Implementation Planning)**
- **Mục tiêu:** Plan chi tiết từng bước thực hiện
- **Components:**
  - Step-by-step migration plan
  - Rollback strategies
  - Testing checkpoints
  - Timeline với milestones

**BƯỚC 5: VALIDATION & TESTING**
- **Mục tiêu:** Đảm bảo chất lượng và an toàn
- **Activities:**
  - Code review protocols
  - Testing strategies
  - Performance validation
  - User acceptance criteria

**BƯỚC 6: DOCUMENTATION & HANDOVER**
- **Mục tiêu:** Hoàn thiện documentation
- **Outputs:**
  - Updated architecture docs
  - Migration lessons learned
  - Maintenance guidelines
  - Training materials

### **🗑️ APPROACH 2: COMPLETE REFACTORING (Clean Slate)**
**🎯 Khi nào dùng:** Khi cần xóa và tái tạo hoàn toàn component

#### **4 BƯỚC CỐT LÕI:**

**BƯỚC 1: ĐIỀU TRA DEPENDENCIES → Tìm tất cả người dùng**
**BƯỚC 2: CHUẨN BỊ BACKUP & ROLLBACK → Đảm bảo có đường lui**
**BƯỚC 3: XÓA TỪNG BƯỚC NHỎ → Không xóa hết một lúc**
**BƯỚC 4: TÁI TẠO ĐƠN GIẢN → Chỉ làm cái cần thiết**

## 🔍 DEPENDENCIES INVESTIGATION (CHI TIẾT BƯỚC 1 - COMPLETE REFACTORING)

### **🎯 Mục tiêu:**
Tìm ra ai đang sử dụng component cần xóa - **KHÔNG BỎ SÓT AI**

### **📋 CHECKLIST ĐIỀU TRA BẮT BUỘC:**

#### **🔍 1. TÌM KIẾM TOÀN DIỆN:**
- [ ] **Search tên component** trong toàn bộ codebase
- [ ] **Tìm tất cả imports/using** statements
- [ ] **Liệt kê files có reference** đến component
- [ ] **Kiểm tra DI container** registrations

#### **🔗 2. MAP DEPENDENCIES:**
- [ ] **Ai gọi component này?** - Direct callers
- [ ] **Ai depend vào kết quả?** - Indirect dependencies
- [ ] **Service nào inject nó?** - DI dependencies
- [ ] **UI nào hiển thị data?** - View dependencies

#### **📊 3. PHÂN LOẠI MỨC ĐỘ:**
- [ ] **Critical dependencies** - Không thể thiếu
- [ ] **Optional dependencies** - Có thể bỏ qua
- [ ] **Test dependencies** - Chỉ trong test code
- [ ] **Legacy dependencies** - Code cũ không dùng

#### **🗺️ 4. VẼ SƠ ĐỒ KẾT NỐI:**
- [ ] **Component chính** ở giữa
- [ ] **Dependencies** xung quanh
- [ ] **Mũi tên** chỉ hướng kết nối
- [ ] **Màu sắc** phân biệt mức độ quan trọng

### **📋 KẾT QUẢ CẦN CÓ:**
- **Danh sách đầy đủ** tất cả dependencies
- **Thứ tự xóa an toàn** (từ lá cây vào thân cây)
- **Mức độ rủi ro** cho từng bước xóa
- **Plan xử lý** từng dependency

## 🛡️ SAFETY PROTOCOLS

### **🚨 RED FLAGS - DỪNG NGAY NẾU:**
- Tìm thấy **quá nhiều dependencies** phức tạp
- Có **circular dependencies** không giải quyết được
- **Critical system components** depend vào
- Không hiểu rõ **impact** của việc xóa
- **High risk với low benefit**
- Nhiều breaking changes không có mitigation

### **✅ GREEN LIGHT - CHỈ PROCEED KHI:**
- **Đã map đầy đủ** tất cả dependencies
- **Có thứ tự xóa rõ ràng** từ ngoài vào trong
- **Hiểu rõ impact** của từng bước
- **Có plan xử lý** mọi dependency
- **Risk được identify và có mitigation**
- **Benefit outweigh costs**

## 📋 BACKUP & ROLLBACK STRATEGIES

### **🛡️ GIT OPERATIONS - FOLLOW QT/GIT.MD:**
> **📍 Reference**: Follow **qt/git.md** cho tất cả git backup và rollback procedures

### **🔄 BACKUP PROTOCOL:**
- [ ] **Git backup**: Follow qt/git.md backup workflow
- [ ] **File backup**: Follow qt/templates.md safety protocol
- [ ] **Documentation backup** cho current state

### **📊 CHECKPOINT SYSTEM:**
- [ ] **Git checkpoints** theo qt/git.md approach
- [ ] **Testing** tại mỗi checkpoint
- [ ] **Performance benchmarks** để so sánh

## ✅ VALIDATION & TESTING

### **📋 TESTING STRATEGY:**
- [ ] **Unit tests** cho components mới
- [ ] **Integration tests** cho interactions
- [ ] **Performance tests** để verify improvements
- [ ] **User acceptance tests** cho business requirements

### **🛡️ SAFETY & VALIDATION:**
- [ ] **Áp dụng Common Code Practices** từ **qt/templates.md**
- [ ] **Backup toàn bộ project** trước khi refactor (thay đổi lớn)
- [ ] **Functionality preserved** - Tất cả features hoạt động
- [ ] **Performance improved** - Metrics tốt hơn baseline
- [ ] **No regressions** - Không có bugs mới
- [ ] **User experience maintained** - UX không bị ảnh hưởng
- [ ] **Build thành công**: `.\2-auto-build.bat`
- [ ] **Rollback plan** sẵn sàng

---

*📝 Workflow này gom cả structured refactoring và complete refactoring approaches. Chọn approach phù hợp với tình huống.*
