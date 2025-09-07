# 🤖 FRAMEWORK ĐẶT CÂU HỎI CHO AI AGENT - TÁI CẤU TRÚC APP

## 🎯 MỤC TIÊU FILE NÀY

**Đây là "cẩm nang đặt câu hỏi" cho AI Agent để thực hiện tái cấu trúc app thành công.**

File này cung cấp framework 6 bước hoàn chỉnh để đặt câu hỏi hiệu quả, đảm bảo AI Agent hiểu đúng yêu cầu và đưa ra giải pháp toàn diện cho bất kỳ app nào.

---

## 🔍 TẠI SAO CẦN FRAMEWORK ĐẶT CÂU HỎI?

### **Vấn đề thường gặp khi không có framework:**
- **Câu hỏi mơ hồ** → AI Agent hiểu sai yêu cầu
- **Thiếu context** → Giải pháp không phù hợp
- **Không có validation** → Kế hoạch có lỗ hổng
- **Thiếu follow-up** → Kết quả không hoàn chỉnh

### **Lợi ích của framework có cấu trúc:**
- **Câu hỏi rõ ràng** → AI Agent hiểu chính xác
- **Context đầy đủ** → Giải pháp phù hợp
- **Validation kỹ lưỡng** → Kế hoạch chất lượng cao
- **Documentation hoàn chỉnh** → Có thể reuse

---

## 🏗️ FRAMEWORK 6 BƯỚC HOÀN CHỈNH

## **BƯỚC 1: THIẾT LẬP BỐI CẢNH (Context Setting)**

### **🎯 Mục tiêu:**
Cung cấp đầy đủ thông tin để AI Agent hiểu chính xác tình huống và yêu cầu.

### **📋 Template câu hỏi chuẩn:**
```
"Tôi cần tái cấu trúc [COMPONENT/FEATURE] của app [APP_NAME] để [MỤC TIÊU CỤ THỂ].

TÌNH HUỐNG HIỆN TẠI:
- App hiện tại có vấn đề: [VẤN ĐỀ CỤ THỂ]
- Impact lên user: [USER EXPERIENCE ISSUES]
- Technical constraints: [TECHNICAL LIMITATIONS]
- Business constraints: [TIMELINE/BUDGET/RESOURCES]

YÊU CẦU:
- Tôi muốn có bộ nguyên tắc và kế hoạch chi tiết
- Đảm bảo tái cấu trúc an toàn, không phá vỡ tính năng
- Có thể triển khai ngay lập tức"
```

### **📝 Ví dụ thực tế:**
```
"Tôi cần tái cấu trúc database operations của autoTrans app để giải quyết UI lag.

TÌNH HUỐNG HIỆN TẠI:
- App hiện tại có vấn đề: 11 blocking operations gây UI đơ khi thực hiện database queries
- Impact lên user: Giao diện giật lag, trải nghiệm kém
- Technical constraints: Qt/C++ app, không thể thay đổi database schema
- Business constraints: Không được gián đoạn service, phải maintain 100% tính năng

YÊU CẦU:
- Tôi muốn có bộ nguyên tắc và kế hoạch chi tiết để move sang threading
- Đảm bảo UI mượt mà 100% mà không ảnh hưởng tính năng
- Có thể triển khai từng bước với rollback capability"
```

### **✅ Checklist Context Setting:**
- [ ] Mô tả rõ component/feature cần refactor
- [ ] Nêu cụ thể vấn đề hiện tại
- [ ] Quantify impact lên users và system
- [ ] Liệt kê constraints (technical, business, timeline)
- [ ] Định nghĩa success criteria mong muốn

---

## **BƯỚC 2: PHÂN TÍCH SÂU VẤN ĐỀ (Deep Problem Analysis)**

### **🎯 Mục tiêu:**
Đảm bảo AI Agent hiểu sâu root cause và toàn bộ complexity của vấn đề.

### **📋 Template phân tích vấn đề:**
```
"Hãy phân tích toàn diện vấn đề [VẤN ĐỀ]:

1. ROOT CAUSE ANALYSIS:
   - Nguyên nhân gốc rễ của vấn đề
   - Tại sao vấn đề này xuất hiện?
   - Có factors nào góp phần vào vấn đề?

2. IMPACT ASSESSMENT:
   - Impact lên user experience (cụ thể)
   - Impact lên system performance (metrics)
   - Impact lên business operations
   - Impact lên development team

3. DEPENDENCY ANALYSIS:
   - Components nào bị ảnh hưởng?
   - Dependencies ẩn nào cần xem xét?
   - Side effects tiềm ẩn khi refactor?

4. RISK ASSESSMENT:
   - Rủi ro nếu không giải quyết
   - Rủi ro khi thực hiện refactor
   - Worst-case scenarios

5. COMPLEXITY EVALUATION:
   - Mức độ phức tạp của solution
   - Resources cần thiết
   - Timeline estimate"
```

### **🔍 Câu hỏi follow-up quan trọng:**
```
"VALIDATION QUESTIONS:
- Có điểm mù nào trong phân tích không?
- Có rủi ro tiềm ẩn nào chưa được xem xét?
- Có alternative approaches nào khác không?
- Phân tích này có realistic không?"
```

### **✅ Checklist Problem Analysis:**
- [ ] Root cause được identify chính xác
- [ ] Impact được quantify cụ thể
- [ ] Dependencies được map đầy đủ
- [ ] Risks được assess toàn diện
- [ ] Complexity được evaluate realistic

---

## **BƯỚC 3: XÂY DỰNG NGUYÊN TẮC (Principles Establishment)**

### **🎯 Mục tiêu:**
Thiết lập bộ nguyên tắc cốt lõi để guide toàn bộ quá trình refactoring.

### **📋 Template xây dựng nguyên tắc:**
```
"Hãy thiết lập nguyên tắc tái cấu trúc cho [PROJECT]:

1. FAILURE MODES IDENTIFICATION:
   - Liệt kê tất cả loại lỗi có thể xảy ra trong refactoring
   - Categorize theo mức độ nghiêm trọng
   - Ví dụ: duplicate code, breaking changes, performance regression, memory leaks

2. PRINCIPLES MAPPING:
   - Map mỗi loại lỗi với nguyên tắc bị vi phạm
   - Định nghĩa rõ ràng từng nguyên tắc
   - Giải thích tại sao nguyên tắc đó quan trọng

3. PREVENTION STRATEGIES:
   - Đưa ra prevention strategies cho từng nguyên tắc
   - Cách detect violations sớm
   - Tools và methods để enforce principles

4. VALIDATION METHODS:
   - Thiết kế validation methods để check compliance
   - Automated testing strategies
   - Manual review procedures

5. RECOVERY PROCEDURES:
   - Tạo recovery procedures cho mỗi loại vi phạm
   - Rollback strategies
   - Damage mitigation plans"
```

### **🔍 Câu hỏi validation nguyên tắc:**
```
"PRINCIPLES VALIDATION:
- Những nguyên tắc này có cover hết tất cả scenarios không?
- Có nguyên tắc nào conflict với nhau không?
- Có nguyên tắc nào quá lý thuyết, khó áp dụng thực tế không?
- Có nguyên tắc nào thiếu cho [SPECIFIC_CONTEXT] không?"
```

### **✅ Checklist Principles Establishment:**
- [ ] Tất cả failure modes được identify
- [ ] Principles được define rõ ràng
- [ ] Prevention strategies practical
- [ ] Validation methods measurable
- [ ] Recovery procedures actionable

---

## **BƯỚC 4: THIẾT KẾ KẾ HOẠCH (Comprehensive Planning)**

### **🎯 Mục tiêu:**
Tạo kế hoạch chi tiết, có thể triển khai ngay với minimal risk.

### **📋 Template thiết kế kế hoạch:**
```
"Dựa trên [X] nguyên tắc đã thiết lập, hãy thiết kế kế hoạch refactoring:

1. CODEBASE ANALYSIS:
   - Đọc toàn bộ codebase để hiểu architecture hiện tại
   - Identify tất cả components cần refactor
   - Map dependencies và interactions
   - Assess current code quality

2. PHASE-BY-PHASE BREAKDOWN:
   - Chia thành phases logic với clear boundaries
   - Timeline cụ thể cho mỗi phase (days/weeks)
   - Dependencies giữa các phases
   - Parallel vs sequential execution

3. DETAILED IMPLEMENTATION:
   - Deliverables rõ ràng cho mỗi phase
   - Step-by-step instructions
   - Tools và commands cần thiết
   - Resource requirements

4. SUCCESS CRITERIA:
   - Measurable success criteria cho mỗi phase
   - Performance benchmarks
   - Quality gates
   - User acceptance criteria

5. RISK MITIGATION:
   - Risk assessment cho mỗi phase
   - Mitigation strategies
   - Rollback procedures
   - Emergency protocols

6. VALIDATION FRAMEWORK:
   - Testing strategies cho mỗi phase
   - Automated validation
   - Manual review processes
   - Continuous monitoring"
```

### **🔍 Câu hỏi quality assurance:**
```
"PLAN VALIDATION:
- Kế hoạch này có realistic không?
- Timeline có feasible với resources available không?
- Có step nào có thể skip được không?
- Có dependencies ẩn nào chưa được xem xét không?
- Rollback procedures có practical không?"
```

### **✅ Checklist Plan Design:**
- [ ] Phases được breakdown logic
- [ ] Timeline realistic và achievable
- [ ] Deliverables clear và measurable
- [ ] Risks được mitigate adequately
- [ ] Validation comprehensive

---

## **BƯỚC 5: TẠO TÀI LIỆU CHUẨN (Actionable Documentation)**

### **🎯 Mục tiêu:**
Tạo documentation hoàn chỉnh để bất kỳ ai cũng có thể hiểu và triển khai.

### **📋 Template tạo documentation:**
```
"Tạo 2 files markdown hoàn chỉnh:

1. [PROJECT]_refactor_principles.md:
   REQUIREMENTS:
   - Giải thích nguyên tắc bằng ngôn ngữ dễ hiểu
   - Ví dụ thực tế cho người không lập trình
   - Prevention strategies và validation methods
   - Checklist áp dụng
   - Mapping violations → principles

2. [PROJECT]_refactor_plan.md:
   REQUIREMENTS:
   - Step-by-step implementation guide
   - Timeline và deliverables cụ thể
   - Tools và commands cần thiết
   - Quick start guide (30 phút)
   - Emergency rollback procedures
   - Success criteria measurable

QUALITY STANDARDS:
- Ai đọc cũng hiểu và triển khai được ngay
- Không cần background technical sâu
- Actionable instructions, không abstract
- Complete coverage, không thiếu steps"
```

### **🔍 Câu hỏi documentation quality:**
```
"DOCUMENTATION VALIDATION:
- Documentation có clear và complete không?
- Có thể follow instructions mà không cần clarification không?
- Có missing steps hoặc assumptions không?
- Quick start guide có realistic không?
- Emergency procedures có practical không?"
```

### **✅ Checklist Documentation:**
- [ ] Principles file dễ hiểu cho non-technical
- [ ] Plan file có step-by-step instructions
- [ ] Quick start guide practical
- [ ] Emergency procedures clear
- [ ] Complete coverage, no gaps

---

## **BƯỚC 6: QUALITY ASSURANCE VÀ VALIDATION**

### **🎯 Mục tiêu:**
Đảm bảo toàn bộ framework và deliverables chất lượng cao, ready for implementation.

### **📋 Template final validation:**
```
"Thực hiện comprehensive review:

1. COMPLETENESS CHECK:
   - Tất cả aspects của refactoring đã được cover?
   - Có gaps nào trong analysis hoặc planning không?
   - Documentation có complete không?

2. CONSISTENCY VALIDATION:
   - Principles có consistent với plan không?
   - Plan có align với original requirements không?
   - Documentation có consistent với nhau không?

3. PRACTICALITY ASSESSMENT:
   - Kế hoạch có realistic với resources available không?
   - Timeline có achievable không?
   - Instructions có actionable không?

4. RISK EVALUATION:
   - Tất cả major risks đã được identify và mitigate?
   - Rollback procedures có adequate không?
   - Emergency protocols có practical không?

5. STAKEHOLDER IMPACT:
   - Impact lên end users được minimize?
   - Development team có thể execute plan không?
   - Business operations không bị disrupt?

6. SUCCESS PROBABILITY:
   - Probability of success với plan này là bao nhiêu?
   - Major blockers hoặc challenges là gì?
   - Recommendations để increase success rate?"
```

### **🔍 Final validation questions:**
```
"FINAL VALIDATION:
- Nếu bạn là developer, bạn có confident execute plan này không?
- Có red flags nào cần address trước khi start không?
- Plan này có better than alternatives không?
- Documentation có sufficient để onboard new team members không?"
```

### **✅ Checklist Final Validation:**
- [ ] Completeness verified
- [ ] Consistency confirmed
- [ ] Practicality validated
- [ ] Risks adequately addressed
- [ ] Success probability high

---

## 📚 UNIVERSAL TEMPLATE CHO BẤT KỲ APP NÀO

### **🎯 Copy-Paste Template:**
```markdown
# REFACTORING REQUEST FOR [APP_NAME]

## BƯỚC 1: CONTEXT SETTING
"Tôi cần tái cấu trúc [COMPONENT] của [APP_NAME] để [GOAL].

TÌNH HUỐNG HIỆN TẠI:
- Vấn đề: [SPECIFIC_PROBLEMS]
- User impact: [UX_ISSUES]
- Technical constraints: [TECH_CONSTRAINTS]
- Business constraints: [BUSINESS_CONSTRAINTS]

YÊU CẦU: Bộ nguyên tắc và kế hoạch chi tiết, triển khai an toàn"

## BƯỚC 2: DEEP ANALYSIS
"Phân tích toàn diện: root cause, impact assessment, dependencies, 
risks, complexity evaluation. Có điểm mù nào không?"

## BƯỚC 3: PRINCIPLES
"Thiết lập nguyên tắc: failure modes, principles mapping, 
prevention strategies, validation methods, recovery procedures"

## BƯỚC 4: PLANNING
"Thiết kế kế hoạch: codebase analysis, phase breakdown, 
implementation details, success criteria, risk mitigation"

## BƯỚC 5: DOCUMENTATION
"Tạo 2 files: [APP]_refactor_principles.md và [APP]_refactor_plan.md
Yêu cầu: dễ hiểu, triển khai ngay được"

## BƯỚC 6: VALIDATION
"Review toàn diện: completeness, consistency, practicality, 
risk evaluation, success probability"
```

---

## 🎯 BEST PRACTICES

### **✅ DO's:**
- **Be specific** - Càng cụ thể càng tốt
- **Provide context** - Đầy đủ background information
- **Ask follow-ups** - Validate và clarify
- **Request examples** - Concrete illustrations
- **Demand actionable outputs** - Practical deliverables

### **❌ DON'Ts:**
- **Vague requests** - "Làm app nhanh hơn"
- **Missing context** - Không nói constraints
- **Skip validation** - Không check quality
- **Accept abstract answers** - Yêu cầu concrete
- **Forget documentation** - Phải có deliverables

---

## 🎯 KẾT LUẬN

**Framework 6 bước này đảm bảo:**
- ✅ **AI Agent hiểu chính xác** yêu cầu
- ✅ **Phân tích toàn diện** vấn đề
- ✅ **Nguyên tắc solid** để guide refactoring
- ✅ **Kế hoạch practical** có thể execute
- ✅ **Documentation complete** để reuse
- ✅ **Quality assurance** cao

**Sử dụng framework này cho bất kỳ refactoring nào sẽ đảm bảo thành công!**

---

## 📋 QUICK REFERENCE CHECKLIST

### **Pre-Question Preparation:**
- [ ] Đã đọc kỹ app documentation
- [ ] Đã identify specific problem
- [ ] Đã gather constraints information
- [ ] Đã define success criteria

### **During Conversation:**
- [ ] Follow 6 bước framework
- [ ] Ask follow-up questions
- [ ] Validate AI responses
- [ ] Request concrete examples
- [ ] Demand actionable outputs

### **Post-Conversation:**
- [ ] Review deliverables quality
- [ ] Test instructions feasibility
- [ ] Validate completeness
- [ ] Document lessons learned

---

## 🔗 FILES LIÊN QUAN

### **Generated Files:**
- **[PROJECT]_refactor_principles.md** - Nguyên tắc tái cấu trúc
- **[PROJECT]_refactor_plan.md** - Kế hoạch chi tiết

### **Reference Files:**
- **0qt.md** - Workflow process
- **0c.md** - Code patterns
- **0t.md** - Task tracking

---

## 💡 TIPS NÂNG CAO

### **Cho Complex Projects:**
- Chia nhỏ thành multiple refactoring sessions
- Prioritize theo business impact
- Consider phased rollout strategy

### **Cho Team Collaboration:**
- Share framework với team members
- Standardize question patterns
- Document team-specific adaptations

### **Cho Continuous Improvement:**
- Track success rate của framework
- Collect feedback và iterate
- Update template based on learnings

**Framework này là living document - cải thiện liên tục!**
