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
- Có nguyên tắc nào thiếu cho [SPECIFIC_CONTEXT] không?

THREADING-SPECIFIC VALIDATION:
- Error handling và recovery mechanisms có được cover không?
- Memory management across threads có được address không?
- Signal safety và timing preservation có được đảm bảo không?
- Performance regression risks có được evaluate không?
- Object lifecycle trong threading environment có được plan không?
- Startup sequence với threading có được analyze không?
- Rollback và fallback strategies có comprehensive không?"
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
Tạo kế hoạch chi tiết với micro-planning approach, có thể triển khai ngay với minimal risk.

### **🔧 MICRO-PLANNING INTEGRATION:**
```markdown
⚠️ **QUAN TRỌNG - ĐỌC TRƯỚC KHI PLAN:**

Trong quá trình thiết kế kế hoạch, mỗi khi gặp bước phức tạp:

❓ "Bước này có phức tạp không?"
→ Estimate > 2 hours?
→ Multiple components involved?
→ High risk nếu làm sai?
→ Không chắc chắn về approach?

✅ **NẾU CÓ** → Áp dụng MICRO-PLANNING FRAMEWORK (xem 0ll-m.md)
- Chia bước phức tạp thành micro-tasks 20 phút
- Mỗi micro-task có success criteria rõ ràng
- Ensure rollback capability cho từng micro-task

❌ **NẾU KHÔNG** → Execute bước đó directly
- Plan high-level approach
- Proceed với implementation
```

### **🧠 MICRO-PLANNING REASONING FRAMEWORK:**

#### **💭 Logical Approach to Task Breakdown:**
```markdown
🎯 **REASONING PRINCIPLE:**
"Complex refactoring = Sum of simple, verifiable micro-tasks
→ Each micro-task should be completable in ~20 minutes
→ Each micro-task should have clear success criteria
→ Each micro-task should be independently verifiable"

🔍 **BREAKDOWN METHODOLOGY:**
1. "What is the smallest atomic change I can make?"
2. "How can I verify this change works correctly?"
3. "What could go wrong with this specific change?"
4. "How do I rollback if this change fails?"
```

### **📋 Template thiết kế kế hoạch:**
```
"Dựa trên [X] nguyên tắc đã thiết lập, hãy thiết kế kế hoạch refactoring:

⚠️ **LƯU Ý MICRO-PLANNING:**
Trong mỗi phase/step, nếu phức tạp → áp dụng micro-planning framework (0ll-m.md)
- Chia thành micro-tasks 20 phút
- Clear success criteria cho từng micro-task
- Rollback capability
- Independent execution khi possible

0. RISK MITIGATION PLANNING (CRITICAL - OFTEN MISSED):
   - Error handling strategies cho complex scenarios
   - Memory management và object lifecycle analysis
   - Signal safety và timing preservation
   - Performance baseline và regression prevention
   - Startup sequence và initialization dependencies
   - Testing gaps và validation blind spots
   - Rollback mechanisms và fallback strategies

1. CODEBASE ANALYSIS:
   - Đọc toàn bộ codebase để hiểu architecture hiện tại
   - Identify tất cả components cần refactor
   - Map dependencies và interactions
   - Assess current code quality
   - THREADING-SPECIFIC: Analyze cross-thread implications

2. PHASE-BY-PHASE BREAKDOWN:
   - Chia thành phases logic với clear boundaries
   - Timeline cụ thể cho mỗi phase (days/weeks)
   - Dependencies giữa các phases
   - Parallel vs sequential execution
   - INCLUDE: Risk mitigation phase trước technical phases

3. DETAILED IMPLEMENTATION:
   - Deliverables rõ ràng cho mỗi phase
   - Step-by-step instructions
   - Tools và commands cần thiết
   - Resource requirements
   - CRITICAL: Actual deployment strategy (not just technical architecture)

4. SUCCESS CRITERIA:
   - Measurable success criteria cho mỗi phase
   - Performance benchmarks
   - Quality gates
   - User acceptance criteria
   - THREADING-SPECIFIC: Signal preservation, memory safety, error handling

5. RISK MITIGATION:
   - Risk assessment cho mỗi phase
   - Mitigation strategies
   - Rollback procedures
   - Emergency protocols
   - ENHANCED: Comprehensive error scenarios và recovery

6. VALIDATION FRAMEWORK:
   - Testing strategies cho mỗi phase
   - Automated validation
   - Manual review processes
   - Continuous monitoring
   - CRITICAL: Stress testing, race condition detection, performance regression testing

7. DEPLOYMENT STRATEGY (OFTEN FORGOTTEN):
   - Actual integration vào production code
   - Replace existing calls systematically
   - Production testing với real components
   - Go-live strategy và monitoring"
```

### **🔍 Câu hỏi quality assurance:**
```
"PLAN VALIDATION:
- Kế hoạch này có realistic không?
- Timeline có feasible với resources available không?
- Có step nào có thể skip được không?
- Có dependencies ẩn nào chưa được xem xét không?
- Rollback procedures có practical không?

CRITICAL BLIND SPOTS CHECK:
- Error handling strategies có comprehensive không?
- Memory management across threads có được plan không?
- Signal safety và timing có được preserve không?
- Performance regression risks có được mitigate không?
- Object lifecycle trong threading có được handle không?
- Startup sequence dependencies có được analyze không?
- Testing coverage có include stress testing và race conditions không?
- Deployment strategy có actual integration steps không?
- Fallback mechanisms có automatic không?

THREADING-SPECIFIC VALIDATION:
- Worker thread crash recovery có được design không?
- Network timeout handling trong worker thread có được plan không?
- Qt::QueuedConnection timing implications có được assess không?
- Lambda connection thread safety có được ensure không?
- Resource cleanup khi worker thread destroyed có được handle không?
- Performance overhead của threading có được measure không?

APP REBUILD-SPECIFIC VALIDATION:
- Feature preservation matrix có complete không?
- UI/UX specifications có pixel-perfect không?
- Service layer architecture có clean separation không?
- AsyncServiceBase patterns có consistent không?
- Performance benchmarks có realistic targets không?
- User experience continuity có được ensure không?
- Migration strategy có seamless transition không?
- Testing coverage có include all user workflows không?
- Deployment plan có actual production steps không?
- Rollback mechanisms có comprehensive không?"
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
- Documentation có sufficient để onboard new team members không?

CRITICAL FINAL CHECKS:
- Có Phase 0.5 Risk Mitigation Planning không?
- Error handling strategy có comprehensive không?
- Memory management plan có detailed không?
- Signal safety analysis có thorough không?
- Performance baseline có accurate không?
- Testing strategy có include edge cases không?
- Deployment strategy có actual integration steps không?
- Rollback mechanisms có automatic và tested không?

THREADING-SPECIFIC FINAL VALIDATION:
- Worker thread health monitoring có được implement không?
- Network timeout recovery có được design không?
- Object lifecycle across threads có được plan không?
- Signal timing preservation có được ensure không?
- Performance regression detection có được setup không?
- Stress testing framework có được prepare không?
- Production integration strategy có concrete steps không?

APP REBUILD-SPECIFIC FINAL VALIDATION:
- Complete feature matrix có được validated không?
- UI/UX recreation có pixel-perfect accuracy không?
- Service architecture có clean và maintainable không?
- QtConcurrent implementation có follow best practices không?
- Performance improvements có measurable và significant không?
- User experience có identical với app cũ không?
- Migration plan có minimize user disruption không?
- Testing strategy có comprehensive coverage không?
- Production deployment có ready và tested không?
- Support documentation có complete và clear không?"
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
"Thiết kế kế hoạch:
- PHASE 0.5: Risk mitigation planning (CRITICAL - often missed)
- Codebase analysis với threading implications
- Phase breakdown với risk mitigation phase
- Implementation details với actual deployment strategy
- Success criteria với threading-specific metrics
- Comprehensive risk mitigation với error handling
- APP REBUILD: Feature preservation matrix validation
- APP REBUILD: Service architecture design với QtConcurrent
- APP REBUILD: UI/UX recreation specifications
- APP REBUILD: Performance benchmarking và targets

⚠️ MICRO-PLANNING REMINDER:
Mỗi phase phức tạp → Apply micro-planning framework (0ll-m.md)
- Break into 20-minute micro-tasks
- Verify each micro-task independently
- Ensure rollback capability"

## BƯỚC 5: DOCUMENTATION
"Tạo 2 files: [APP]_refactor_principles.md và [APP]_refactor_plan.md
Yêu cầu:
- Dễ hiểu, triển khai ngay được
- Include risk mitigation strategies
- Threading-specific guidelines
- Error handling procedures
- Deployment integration steps"

## BƯỚC 6: VALIDATION
"Review toàn diện:
- Completeness với blind spots check
- Consistency với threading requirements
- Practicality với actual deployment
- Risk evaluation với comprehensive scenarios
- Success probability với realistic assessment
- CRITICAL: Phase 0.5 risk mitigation validation"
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
- ✅ **Phân tích toàn diện** vấn đề với threading implications
- ✅ **Nguyên tắc solid** để guide refactoring với error handling
- ✅ **Kế hoạch practical** có thể execute với risk mitigation
- ✅ **Documentation complete** để reuse với threading guidelines
- ✅ **Quality assurance** cao với blind spots prevention

**ENHANCED với Threading-Specific Elements:**
- ✅ **Phase 0.5 Risk Mitigation** - Address critical blind spots
- ✅ **Error handling strategies** - Comprehensive recovery mechanisms
- ✅ **Memory management** - Object lifecycle across threads
- ✅ **Signal safety** - Timing preservation và thread safety
- ✅ **Performance baseline** - Regression prevention
- ✅ **Deployment strategy** - Actual production integration
- ✅ **Testing framework** - Stress testing và race condition detection

**ENHANCED với App Rebuild-Specific Elements:**
- ✅ **Complete Feature Preservation** - 100% functionality matrix validation
- ✅ **UI/UX Consistency** - Pixel-perfect recreation strategies
- ✅ **Service Architecture** - Clean separation of concerns
- ✅ **Async-First Design** - QtConcurrent patterns và best practices
- ✅ **Performance Targets** - Measurable improvement goals
- ✅ **Migration Strategy** - Seamless transition planning
- ✅ **User Experience Continuity** - Zero disruption approach

**Sử dụng enhanced framework này cho app rebuild sẽ đảm bảo thành công và tránh được các điểm mù nghiêm trọng!**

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
- [ ] **CRITICAL**: Ensure Phase 0.5 Risk Mitigation Planning
- [ ] **MICRO-PLANNING**: Check if complex steps need breakdown (0ll-m.md)
- [ ] **THREADING**: Validate error handling strategies
- [ ] **THREADING**: Check memory management plans
- [ ] **THREADING**: Verify signal safety analysis
- [ ] **THREADING**: Confirm deployment strategy includes actual integration

### **Post-Conversation:**
- [ ] Review deliverables quality
- [ ] Test instructions feasibility
- [ ] Validate completeness
- [ ] Document lessons learned
- [ ] **CRITICAL**: Verify Phase 0.5 Risk Mitigation included
- [ ] **THREADING**: Validate error handling completeness
- [ ] **THREADING**: Check memory management thoroughness
- [ ] **THREADING**: Verify deployment strategy concreteness
- [ ] **THREADING**: Confirm testing includes stress scenarios
- [ ] **APP REBUILD**: Validate feature preservation completeness
- [ ] **APP REBUILD**: Check UI/UX recreation accuracy
- [ ] **APP REBUILD**: Verify service architecture cleanliness
- [ ] **APP REBUILD**: Confirm performance improvement targets
- [ ] **APP REBUILD**: Validate user experience continuity

---

## 🔗 FILES LIÊN QUAN

### **Generated Files:**
- **[PROJECT]_refactor_principles.md** - Nguyên tắc tái cấu trúc
- **[PROJECT]_refactor_plan.md** - Kế hoạch chi tiết

### **Reference Files:**
- **0ll-m.md** - Micro-planning framework (for complex steps)
- **0ll-plane.md** - Single edit planning (for individual tasks)
- **0ll-c.md** - Cleanup reasoning (for code cleanup)
- **0qt.md** - Workflow process
- **1c.md** - Code patterns
- **1t.md** - Task tracking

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

---

## 🏗️ APP REBUILD-SPECIFIC PRINCIPLES

### **Core Rebuild Principles:**

#### 1. **FEATURE PRESERVATION PRINCIPLE**
**Nguyên tắc:** Không được mất bất kỳ tính năng nào của app cũ
**Validation:**
- Tạo complete feature matrix từ app cũ
- Map từng feature sang implementation mới
- Test từng feature individually
- User acceptance testing cho feature parity

#### 2. **UI/UX CONTINUITY PRINCIPLE**
**Nguyên tắc:** User experience phải identical với app cũ
**Validation:**
- Pixel-perfect UI recreation
- Identical user workflows
- Same keyboard shortcuts và interactions
- Preserve window sizes, positions, behaviors

#### 3. **PERFORMANCE IMPROVEMENT PRINCIPLE**
**Nguyên tắc:** App mới phải nhanh hơn app cũ significantly
**Validation:**
- Baseline performance measurements
- Target performance improvements (>50%)
- Continuous performance monitoring
- No performance regression tolerance

#### 4. **ARCHITECTURE MODERNIZATION PRINCIPLE**
**Nguyên tắc:** Clean, maintainable, extensible architecture
**Validation:**
- Service-oriented design
- Async-first implementation
- Clean separation of concerns
- Comprehensive testing coverage

#### 5. **ZERO DISRUPTION PRINCIPLE**
**Nguyên tắc:** Migration không được gián đoạn user workflow
**Validation:**
- Seamless data migration
- Settings preservation
- No learning curve for users
- Rollback capability if needed

### **App Rebuild Failure Modes:**

#### 1. **FEATURE LOSS FAILURE**
**Mô tả:** Missing features trong app mới
**Prevention:**
- Comprehensive feature audit
- Feature-by-feature validation
- User acceptance testing
- Rollback plan preparation

#### 2. **UX INCONSISTENCY FAILURE**
**Mô tả:** User experience khác biệt
**Prevention:**
- Detailed UX specifications
- Pixel-perfect recreation
- User journey testing
- A/B testing với app cũ

#### 3. **PERFORMANCE REGRESSION FAILURE**
**Mô tả:** App mới chậm hơn app cũ
**Prevention:**
- Performance benchmarking
- Continuous monitoring
- Load testing
- Memory profiling

#### 4. **ARCHITECTURE COMPLEXITY FAILURE**
**Mô tả:** Architecture quá phức tạp, khó maintain
**Prevention:**
- Clean design principles
- Service layer abstraction
- Comprehensive documentation
- Code review processes

#### 5. **MIGRATION DISRUPTION FAILURE**
**Mô tả:** User workflow bị gián đoạn
**Prevention:**
- Seamless migration strategy
- Data preservation
- Settings migration
- User communication plan

### **App Rebuild Validation Framework:**

#### 1. **FEATURE VALIDATION**
```
FEATURE MATRIX VALIDATION:
- [ ] All features from app cũ identified
- [ ] Each feature mapped to new implementation
- [ ] Feature testing completed
- [ ] User acceptance validated
- [ ] Edge cases covered
- [ ] Error scenarios tested
```

#### 2. **PERFORMANCE VALIDATION**
```
PERFORMANCE BENCHMARKING:
- [ ] Baseline measurements taken
- [ ] Target improvements defined
- [ ] Performance tests automated
- [ ] Memory usage optimized
- [ ] CPU usage minimized
- [ ] Startup time improved
```

#### 3. **UX VALIDATION**
```
USER EXPERIENCE TESTING:
- [ ] UI recreation pixel-perfect
- [ ] User workflows identical
- [ ] Keyboard shortcuts preserved
- [ ] Window behaviors consistent
- [ ] Theme system working
- [ ] Settings migration successful
```

#### 4. **ARCHITECTURE VALIDATION**
```
ARCHITECTURE QUALITY:
- [ ] Service layer clean
- [ ] Async patterns consistent
- [ ] Error handling comprehensive
- [ ] Testing coverage adequate
- [ ] Documentation complete
- [ ] Code maintainable
```

### **App Rebuild Success Criteria:**

#### 1. **FUNCTIONAL SUCCESS**
- ✅ 100% feature parity achieved
- ✅ All user workflows working
- ✅ No functionality regression
- ✅ Error handling robust

#### 2. **PERFORMANCE SUCCESS**
- ✅ >50% performance improvement
- ✅ Zero UI blocking operations
- ✅ <2s startup time
- ✅ <80MB memory usage

#### 3. **QUALITY SUCCESS**
- ✅ >90% test coverage
- ✅ <0.1% crash rate
- ✅ Clean architecture
- ✅ Maintainable codebase

#### 4. **USER SUCCESS**
- ✅ >95% user satisfaction
- ✅ Zero learning curve
- ✅ Seamless migration
- ✅ Improved experience

**App Rebuild với framework này sẽ đảm bảo thành công và tránh được tất cả failure modes!**
