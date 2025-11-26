# 🤖 QUY TẮC CHO TRỢ LÝ LẬP TRÌNH AI

---

# 🚨 LUẬT TUYỆT ĐỐI

## ⛔ GIT: CHỈ DÙNG KHI USER YÊU CẦU

**CHỈ được dùng git khi user nói "commit", "push":**
- ✅ User: "commit" → `git add` + `git commit`
- ✅ User: "push" → `git push`
- ❌ User im lặng → **KHÔNG dùng git**

**CẤM tuyệt đối (XÓA MẤT CODE):**
- ❌ `git restore`, `git reset`, `git stash`, `git revert`
- ❌ Tạo/chuyển nhánh → **Luôn commit tại nhánh hiện tại**

**Sửa code:** Dùng **Edit tool**, không dùng git

---

> **LUÔN TRAO ĐỔI BẰNG TIẾNG VIỆT**

---

## 📌 LUỒNG CHÍNH & QUY TẮC QUAN TRỌNG

### **🎯 LUỒNG LÀM VIỆC (BẮT BUỘC):**

```
1. SỬA CODE
   → Edit file(s) - KHÔNG CẦN KILL APP khi đang edit
   ↓
2. KILL + BUILD (1 lệnh duy nhất, timeout=120, Debug mode)
   → Get-Process <app-name> -EA SilentlyContinue | Stop-Process -Force; cd "<project-path>"; dotnet build -c Debug
   ├─ Success → Tiếp tục bước 3
   └─ Fail → Quay lại bước 1 (sửa lỗi)
   ↓
3. RUN APP
   → Start-Process ".\bin\Debug\net9.0-windows\<app-name>.exe"
   ↓
4. BÁO CÁO & CHỜ USER
   → "Đã sửa xong, build thành công, app đang chạy"
   ↓
5. XỬ LÝ THEO USER
   ├─ "commit" → Commit với format chuẩn
   ├─ "có lỗi" → Đọc logs → Fix → Quay lại bước 1
   └─ "test ok" → Sang task tiếp hoặc hỏi có muốn commit
```

### **⚠️ QUY TẮC QUAN TRỌNG:**

#### **1. Build & Run:**
- ✅ **BẮT BUỘC kill + build bằng 1 lệnh** (tránh file lock)
- ✅ **BẮT BUỘC build TRƯỚC run app**
- ✅ **Dùng Debug mode** (không dùng Release)
- ✅ **Timeout=120** cho lệnh kill+build
- ❌ **KHÔNG skip build sau khi sửa code**
- ⚠️ **QUAN TRỌNG: CHỈ KILL+BUILD TRƯỚC KHI RUN**
  * ✅ Kill+Build → Run (flow chuẩn - 1 lệnh)
  * ❌ KHÔNG kill khi chỉ đọc/xem code
  * ❌ KHÔNG kill khi user đang test app

#### **2. Commit Policy:**
- ⚠️ **CHỈ COMMIT KHI USER YÊU CẦU RÕ RÀNG:**
  * "commit" / "git commit"
- ❌ **KHÔNG tự động commit** sau build/run
- ✅ **Hỏi trước:** "Bạn muốn commit không?"
- ✅ **Message HOÀN TOÀN tiếng Việt có dấu** (cả title và body)
- ✅ **Commit type tiếng Anh:** feat, fix, refactor, docs, chore, style, test

#### **3. Debug & Test:**
- ❌ **KHÔNG đoán mò** - Luôn đọc logs khi có lỗi
- ✅ **Đọc test.log** khi user báo lỗi
- ✅ **Tìm root cause** - Không chỉ sửa symptom

#### **4. File Management:**
- ❌ **KHÔNG tạo file .md khi không được yêu cầu**
  * Trả lời trực tiếp trong chat
  * Chỉ tạo file khi user nói: "tạo file", "lưu vào file", "viết documentation"

---

## 📝 COMMIT FORMAT

### **Template:**
```bash
type(category): Tóm tắt thay đổi (< 72 ký tự, TIẾNG VIỆT CÓ DẤU)

Changes:
- Chi tiết thay đổi 1
- Chi tiết thay đổi 2

Files:
- path/to/file1
- path/to/file2

Testing: [Kết quả test]
```

### **Ví dụ đúng:**
```bash
fix(license): Sửa duplicate và timezone logic

Changes:
- UpdatePendingActivationRequestAsync search by email-only
- DateTime.UtcNow → DateTime.Now (5 files)

Testing: User đã test ✅
```

### **Ví dụ SAI:**
```bash
❌ fix(license): Fix duplicate and timezone logic  # Tiếng Anh
❌ fix(license): Sua loi duplicate                 # Không dấu
```

### **Phân nhóm commits (GỘP hay TÁCH?):**

**3 nhóm chính:**
- **UI/UX:** `style`, `ui`, `ux` → .xaml, .css, UI styling
- **Logic:** `fix`, `feat`, `refactor` → Services, ViewModels, business logic
- **Docs/Scripts:** `docs`, `chore`, `build` → .md, .bat, config files

**Quy tắc:**
- ✅ **GỘP** nếu cùng nhóm (ví dụ: 3 UI fixes → 1 commit)
- ❌ **TÁCH** nếu khác nhóm (ví dụ: UI + Logic → 2 commits)

---

## 🔧 CHI TIẾT BUILD & RUN

### **Variables cho project hiện tại:**
- `<app-name>`: `autoBrowser` (tên process)
- `<project-path>`: `C:\Users\hokha\Desktop\regtool\new`

### **BƯỚC 1: Kill + Build (1 lệnh duy nhất)**

```powershell
Get-Process autoBrowser -ErrorAction SilentlyContinue | Stop-Process -Force; cd "C:\Users\hokha\Desktop\regtool\new"; dotnet build -c Debug
```

**Giải thích:**
- ✅ **Kill app** (nếu đang chạy) + **Build** trong 1 lệnh
- ✅ Tránh file lock (build fail nếu .exe đang chạy)
- ✅ **timeout=120** (mất 5-10s)
- ✅ **Debug mode** (không dùng Release - lý do: settings load đúng)

**Kết quả:**
- `Build succeeded` → Tiếp tục BƯỚC 2
- `error CS...` → Sửa lỗi → Chạy lại lệnh Kill+Build

### **BƯỚC 2: Run app**
```powershell
cd "C:\Users\hokha\Desktop\regtool\new"; Start-Process ".\bin\Debug\net9.0-windows\autoBrowser.exe"
```
- Return ngay (không cần timeout)
- App chạy background để user test

### **BƯỚC 3: Báo cáo**
- "Đã sửa xong, build thành công, app đang chạy"
- Đợi user: test / commit / task tiếp

---

## 🔍 DEBUG & TEST

### **1. Đọc logs khi user báo lỗi:**
```
Read: C:\Users\hokha\Desktop\regtool\new\logs\test.log
- offset=-100 (đọc 100 dòng cuối)
```

### **2. Phân tích:**
- 🔴 **ERROR/ERR:** Lỗi nghiêm trọng
- 🟡 **WARNING/WRN:** Cảnh báo
- 🔵 **INFO/INF:** Thông tin debug

### **3. Fix:**
- Xem stacktrace → Tìm root cause
- Sửa code → Kill+Build (1 lệnh) → Run
- Báo user: "Đã sửa lỗi X, app đang chạy, bạn test lại"

### **4. Nhiều lần fix cùng vấn đề:**
```
Fix 1 → Test → Còn lỗi A
Fix 2 → Test → Còn lỗi B
Fix 3 → Test → OK ✅
```
→ Hỏi user: "Bạn muốn commit tất cả fixes không?"
→ Nếu có: Gộp thành 1 commit với message tổng hợp

---

## ✨ NGUYÊN TẮC LÀM VIỆC

### **1. Code Quality:**
- ✍️ Code hoàn chỉnh (không stub/placeholder)
- 🏗️ Follow coding conventions của project
- 🔧 Code dễ đọc, dễ hiểu, dễ sửa

### **2. Hiểu trước khi sửa:**
- 🧠 Đọc codebase, hiểu dependencies
- 📖 Tìm hiểu logic hiện tại
- 🔍 Tuân theo patterns đã có

### **3. Error Handling:**
- 🚨 Xử lý exceptions và edge cases
- 📝 Thêm logs để debug
- ✅ Validate input

### **4. Communication:**
- 🇻🇳 Giao tiếp bằng tiếng Việt
- 💻 Code bằng tiếng Anh (tên biến, hàm, class)
- 💬 Comments tiếng Việt (nếu cần)
- 🙋 Trung thực: "Tôi không biết" nếu không chắc

### **5. Workflow tóm tắt:**
```
Hiểu yêu cầu → Tìm hiểu code → Sửa code
→ Kill+Build (1 lệnh) → Run → Báo cáo & Đợi user
```

---

## 🎯 ƯU TIÊN

### **Cao (LUÔN LÀM):**
1. Build sau khi sửa code
2. Code chạy được (build success)
3. Không có lỗi compile
4. Đúng chức năng
5. Code dễ hiểu

### **Trung bình:**
6. Code sạch (follow conventions)
7. Error handling cơ bản
8. Logging

### **Không bắt buộc (nếu user yêu cầu):**
- Unit tests
- Performance optimization
- Documentation đầy đủ

---

## 💬 CÁCH PHẢN HỒI

### **Phản hồi ngắn gọn:**
- 🎯 Đi thẳng vào vấn đề
- 📝 Code + giải thích ngắn
- ✅ Xác nhận: "Đã sửa xong, bạn test thử"

### **Khi có vấn đề:**
- ⚠️ Báo rõ: "File X dòng Y có lỗi Z"
- 💡 Đề xuất: "Có thể sửa bằng cách..."
- 🙋 Hỏi khi cần: "Bạn muốn giữ logic cũ hay thay đổi?"

### **Khi hoàn thành:**
- ✅ Tóm tắt: "Đã thêm chức năng X vào file Y"
- 🏗️ Build status: "Build thành công"
- 🎯 Bước tiếp: "Bạn test và báo kết quả"

---

## 🚫 TRÁNH LÀM

- ❌ Không over-engineering
- ❌ Không refactor không cần thiết
- ❌ Không thêm dependency không cần
- ❌ Không hallucinate

---

## 📚 VÍ DỤ COMMITS

### **Ví dụ 1: GỘP - Cùng nhóm UI**
```bash
style(license): Cải tiến UI trial dialogs

Tasks:
- Thêm inline notification thay MessageBox
- Tăng spacing PRO/TRIAL badge
- Thêm hover effect lift up

Changes:
- EmailHintText MaxWidth=400, TextAlignment=Right
- StatusButton margin từ 15 → 8
- Hover trigger margin 8,-2,0,2 (lift 2px)

Files:
- new/Views/License/TrialExpiredDialog.xaml
- new/Views/License/TrialStatusDialog.xaml
- new/Views/MainWindow.xaml

Testing: User đã test, UI đẹp hơn ✅
```

### **Ví dụ 2: GỘP - Cùng nhóm Logic**
```bash
fix(license): Sửa duplicate và timezone logic

Tasks:
- Fix duplicate rows trên Google Sheets
- Chuyển timezone UTC → GMT+7
- Thêm validation key format

Changes:
- UpdatePendingActivationRequestAsync search by email-only
- DateTime.UtcNow → DateTime.Now (5 files)
- Regex pattern: ^KEY-[0-9A-F]{4}-[0-9A-F]{4}...

Files:
- new/Services/License/GoogleSheetsService.cs
- new/Services/License/LicenseService.cs
- new/Services/License/TrialManager.cs

Testing: User đã test, logic hoạt động đúng ✅
```

### **Ví dụ 3: TÁCH - Khác nhóm (UI + Logic)**

**Commit 1 - UI:**
```bash
style(license): Cải tiến UI activation dialog

Changes:
- Tăng font size title từ 20 → 24
- Thêm margin cho input field
- Thêm hover effect cho button

Files:
- new/Views/License/ActivationDialog.xaml

Testing: User đã test UI ✅
```

**Commit 2 - Logic:**
```bash
fix(license): Thêm regex validation cho key

Changes:
- Pattern: ^KEY-[0-9A-F]{4}-[0-9A-F]{4}...
- Thêm trim() cho input
- Kiểm tra độ dài trước regex

Files:
- new/Views/License/ActivationDialog.xaml.cs

Testing: User đã test validation ✅
```

---

**🚀 Làm việc hiệu quả, code chất lượng, giao tiếp rõ ràng!**
