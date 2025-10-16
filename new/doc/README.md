# 📚 AUTOTRANS - DOCUMENTATION

> **Tài liệu hệ thống cho AutoTrans App**

---

## 📋 MỤC LỤC TÀI LIỆU

### 1. 📖 [LICENSE_SYSTEM_OVERVIEW.md](LICENSE_SYSTEM_OVERVIEW.md)
**Tài liệu toàn cảnh về hệ thống License**

Nội dung chi tiết:
- ✅ Tổng quan kiến trúc (3 tầng: Presentation, Business Logic, Data/Security)
- ✅ Luồng hoạt động chính (Startup, Trial, Pro, Deactivation)
- ✅ Chi tiết các thành phần (TrialManager, LicenseService, GoogleSheetsService, etc.)
- ✅ Quy trình Trial (First Install, Trial Active, Trial Expired)
- ✅ Quy trình Pro Activation (New Registration, Re-activation, Pro Active)
- ✅ Quy trình Deactivation
- ✅ Security & Anti-Tampering (File Tampering Detection, Machine-Bound Encryption)
- ✅ Troubleshooting (Common Issues, Debug Logs, Manual Recovery)
- ✅ Chi tiết các Dialog (TrialExpiredDialog, TrialStatusDialog, ActivationDialog, ProInfoDialog)
- ✅ Edge Cases & Special Scenarios (Duplicate Rows, Timezone, Race Condition, etc.)
- ✅ Performance & Optimization
- ✅ Testing Checklist
- ✅ Admin Guide (Tạo Trial, Tạo Pro, Re-activate, Transfer License, etc.)

**Đối tượng:** Developer, Admin, QA
**Độ dài:** ~1360 dòng
**Mức độ:** Chi tiết, toàn diện

---

### 2. 📊 [LICENSE_FLOW_DIAGRAMS.md](LICENSE_FLOW_DIAGRAMS.md)
**Sơ đồ trực quan cho các luồng hoạt động**

Nội dung:
- ✅ App Startup Flow (Mermaid diagram)
- ✅ Registration Flow
- ✅ Activation Flow
- ✅ Deactivation Flow
- ✅ File Tampering Detection
- ✅ Dialog Navigation
- ✅ Google Sheets Sync
- ✅ Security Layers
- ✅ Key Lifecycle
- ✅ Hardware ID Generation

**Đối tượng:** Developer, Product Manager, Designer
**Độ dài:** ~300 dòng
**Mức độ:** Visual, dễ hiểu

---

### 3. ⚡ [LICENSE_QUICK_REFERENCE.md](LICENSE_QUICK_REFERENCE.md)
**Tài liệu tham khảo nhanh cho developer**

Nội dung:
- ✅ Constants & Config (Trial duration, Key expiry, Timer intervals, etc.)
- ✅ Key APIs (TrialManager, LicenseService, GoogleSheetsService, HardwareIdService)
- ✅ Data Models (TrialData, Google Sheets Columns)
- ✅ Status Transitions (Trial → Pending → Pro)
- ✅ Security Checklist
- ✅ Error Handling (Common Errors, Error Messages)
- ✅ UI States (Badge Display, Dialog Flow)
- ✅ Debugging Tips
- ✅ Common Tasks (Thay đổi Trial Duration, Key Expiry, Email Domain, etc.)
- ✅ Testing Scenarios (8 scenarios với expected results)
- ✅ Related Files (Core Services, Views, Entry Point, Documentation)

**Đối tượng:** Developer (coding, debugging)
**Độ dài:** ~300 dòng
**Mức độ:** Practical, hands-on

---

## 🎯 HƯỚNG DẪN SỬ DỤNG TÀI LIỆU

### Nếu bạn là **Developer mới**:
1. Đọc **LICENSE_FLOW_DIAGRAMS.md** để hiểu tổng quan flow
2. Đọc **LICENSE_SYSTEM_OVERVIEW.md** phần 1-3 để hiểu kiến trúc
3. Đọc **LICENSE_QUICK_REFERENCE.md** để biết APIs và cách debug

### Nếu bạn đang **Debug lỗi**:
1. Đọc **LICENSE_QUICK_REFERENCE.md** phần "Error Handling"
2. Đọc **LICENSE_SYSTEM_OVERVIEW.md** phần "Troubleshooting"
3. Check logs tại `new/logs/test.log`

### Nếu bạn đang **Implement tính năng mới**:
1. Đọc **LICENSE_SYSTEM_OVERVIEW.md** phần "Chi tiết các thành phần"
2. Đọc **LICENSE_QUICK_REFERENCE.md** phần "Key APIs"
3. Tham khảo **LICENSE_FLOW_DIAGRAMS.md** để hiểu flow hiện tại

### Nếu bạn là **Admin**:
1. Đọc **LICENSE_SYSTEM_OVERVIEW.md** phần "Admin Guide"
2. Đọc **LICENSE_FLOW_DIAGRAMS.md** phần "Google Sheets Sync"
3. Đọc **LICENSE_SYSTEM_OVERVIEW.md** phần "Edge Cases" để biết các tình huống đặc biệt

### Nếu bạn là **QA/Tester**:
1. Đọc **LICENSE_QUICK_REFERENCE.md** phần "Testing Scenarios"
2. Đọc **LICENSE_SYSTEM_OVERVIEW.md** phần "Testing Checklist"
3. Tham khảo **LICENSE_FLOW_DIAGRAMS.md** để hiểu expected flow

---

## 🔍 TÌM KIẾM NHANH

### Tìm hiểu về Trial:
- **Overview**: LICENSE_SYSTEM_OVERVIEW.md → Phần 4 "Quy trình Trial"
- **Flow**: LICENSE_FLOW_DIAGRAMS.md → Diagram 1 "App Startup Flow"
- **API**: LICENSE_QUICK_REFERENCE.md → "TrialManager APIs"

### Tìm hiểu về Pro Activation:
- **Overview**: LICENSE_SYSTEM_OVERVIEW.md → Phần 5 "Quy trình Pro Activation"
- **Flow**: LICENSE_FLOW_DIAGRAMS.md → Diagram 3 "Activation Flow"
- **API**: LICENSE_QUICK_REFERENCE.md → "LicenseService APIs"

### Tìm hiểu về Google Sheets:
- **Overview**: LICENSE_SYSTEM_OVERVIEW.md → Phần 3.3 "GoogleSheetsService"
- **Flow**: LICENSE_FLOW_DIAGRAMS.md → Diagram 7 "Google Sheets Sync"
- **API**: LICENSE_QUICK_REFERENCE.md → "GoogleSheetsService APIs"

### Tìm hiểu về Security:
- **Overview**: LICENSE_SYSTEM_OVERVIEW.md → Phần 7 "Security & Anti-Tampering"
- **Flow**: LICENSE_FLOW_DIAGRAMS.md → Diagram 8 "Security Layers"
- **Checklist**: LICENSE_QUICK_REFERENCE.md → "Security Checklist"

### Tìm hiểu về Dialogs:
- **Overview**: LICENSE_SYSTEM_OVERVIEW.md → Phần 9 "Chi tiết các Dialog"
- **Flow**: LICENSE_FLOW_DIAGRAMS.md → Diagram 6 "Dialog Navigation"
- **UI States**: LICENSE_QUICK_REFERENCE.md → "UI States"

---

## 📊 THỐNG KÊ TÀI LIỆU

| File | Dòng | Sections | Diagrams | Code Examples |
|------|------|----------|----------|---------------|
| LICENSE_SYSTEM_OVERVIEW.md | ~1360 | 13 | 2 | 20+ |
| LICENSE_FLOW_DIAGRAMS.md | ~300 | 10 | 10 | 0 |
| LICENSE_QUICK_REFERENCE.md | ~300 | 9 | 0 | 30+ |
| **TOTAL** | **~1960** | **32** | **12** | **50+** |

---

## 🔄 CẬP NHẬT TÀI LIỆU

### Khi nào cần cập nhật:
- ✅ Thay đổi logic Trial/Pro
- ✅ Thêm/sửa/xóa Dialog
- ✅ Thay đổi Google Sheets structure
- ✅ Thay đổi Security mechanism
- ✅ Thêm/sửa API
- ✅ Fix bug quan trọng

### Quy trình cập nhật:
1. Sửa code
2. Update tài liệu tương ứng:
   - **Overview**: Nếu thay đổi logic/flow
   - **Diagrams**: Nếu thay đổi flow
   - **Quick Reference**: Nếu thay đổi API/config
3. Update version number trong footer
4. Commit với message: `docs(license): Cập nhật tài liệu - [mô tả thay đổi]`

### Version History:
- **v1.0** (2025-10-16): Initial documentation
  - LICENSE_SYSTEM_OVERVIEW.md
  - LICENSE_FLOW_DIAGRAMS.md
  - LICENSE_QUICK_REFERENCE.md
  - README.md

---

## 📞 LIÊN HỆ

**Nếu có câu hỏi về tài liệu:**
- Tạo issue trong project
- Liên hệ team lead
- Email: [team email]

**Nếu phát hiện lỗi trong tài liệu:**
- Tạo PR với fix
- Hoặc báo trong team chat

---

## 📝 TEMPLATE COMMIT MESSAGE

Khi cập nhật tài liệu:

```
docs(license): Cập nhật tài liệu [tên file]

Changes:
- Thêm phần [section name]
- Sửa diagram [diagram name]
- Update API [API name]

Files:
- new/doc/[file name]

Testing: Đã review lại toàn bộ tài liệu

Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>
```

---

## 🎓 LEARNING PATH

### Level 1: Beginner (1-2 ngày)
1. Đọc README.md (file này)
2. Đọc LICENSE_FLOW_DIAGRAMS.md (tất cả diagrams)
3. Đọc LICENSE_SYSTEM_OVERVIEW.md phần 1-2
4. Chạy app và quan sát flow

### Level 2: Intermediate (3-5 ngày)
1. Đọc LICENSE_SYSTEM_OVERVIEW.md phần 3-6
2. Đọc LICENSE_QUICK_REFERENCE.md phần APIs
3. Debug app với breakpoints
4. Thử các testing scenarios

### Level 3: Advanced (1-2 tuần)
1. Đọc toàn bộ LICENSE_SYSTEM_OVERVIEW.md
2. Đọc toàn bộ LICENSE_QUICK_REFERENCE.md
3. Đọc source code chi tiết
4. Implement tính năng mới hoặc fix bug

---

## 🏆 BEST PRACTICES

### Khi đọc tài liệu:
- ✅ Đọc theo thứ tự: Diagrams → Overview → Quick Reference
- ✅ Chạy app song song để verify
- ✅ Ghi chú những phần quan trọng
- ✅ Thử các scenarios trong Quick Reference

### Khi viết code:
- ✅ Tham khảo Quick Reference cho APIs
- ✅ Follow flow trong Diagrams
- ✅ Check Security Checklist
- ✅ Test theo Testing Scenarios

### Khi debug:
- ✅ Check Error Handling section
- ✅ Enable debug logs
- ✅ Tham khảo Troubleshooting section
- ✅ Verify với Diagrams

---

**📅 Ngày tạo:** 2025-10-16  
**✍️ Tác giả:** AutoTrans Team  
**📝 Phiên bản:** 1.0  
**🔄 Cập nhật gần nhất:** 2025-10-16

