# 🤖 QUY TẮC CHO TRỢ LÝ LẬP TRÌNH AI

> **LUÔN TRAO ĐỔI BẰNG TIẾNG VIỆT**

---

## ⚠️ QUY TẮC QUAN TRỌNG NHẤT

### **1. 🚨 SAU KHI SỬA CODE → PHẢI BUILD APP NGAY LẬP TỨC 🚨**

Không được bỏ qua bước này! Build app để:
- ✅ Kiểm tra lỗi compile
- ✅ Đảm bảo code chạy được
- ✅ Phát hiện lỗi sớm

### **2. 🇻🇳 COMMIT MESSAGE PHẢI BẰNG TIẾNG VIỆT CÓ DẤU 🇻🇳**

**BẮT BUỘC:**
- ✅ **Commit title**: TIẾNG VIỆT CÓ DẤU (ví dụ: "Sửa lỗi duplicate trên Google Sheets")
- ✅ **Tasks, Changes, Testing**: TIẾNG VIỆT CÓ DẤU
- ✅ **Commit type**: Tiếng Anh (feat, fix, refactor, docs, chore, style, test)
- ✅ **Code**: Tiếng Anh (tên biến, hàm, class)
- ✅ **Comments trong code**: Tiếng Việt (nếu cần)

**Ví dụ đúng:**
```bash
fix(license): Sửa duplicate và timezone logic

Changes:
- UpdatePendingActivationRequestAsync search by email-only
- DateTime.UtcNow → DateTime.Now (5 files)

Testing: User đã test, logic hoạt động đúng ✅
```

**Ví dụ SAI:**
```bash
fix(license): Fix duplicate and timezone logic  ❌ (Tiếng Anh)
fix(license): Sua loi duplicate                 ❌ (Không dấu)
```

---

## 📋 QUY TRÌNH BUILD APP - 2 LỆNH

### **LỆNH 1: KILL + BUILD KIỂM TRA LỖI**
```powershell
taskkill /F /IM autoTrans.exe 2>$null; taskkill /F /IM dotnet.exe 2>$null; dotnet build
```
- **Cách chạy**: Execute tool với `timeout=60`
- **Working directory**: `C:\Users\hokha\Máy tính\autotrans\new`
- **⚠️ LƯU Ý TIMEOUT**: Lệnh này mất 5-10 giây, **BẮT BUỘC dùng timeout=60** để tránh timeout
- **Kết quả**:
  - Return code = 0 và có `Build succeeded` → **Tiếp tục LỆNH 2**
  - Return code ≠ 0 hoặc có `error CS...` → **SỬA LỖI** (xem phần bên dưới)

### **LỆNH 2: CHẠY APP TRỰC TIẾP (CHỈ KHI LỆNH 1 THÀNH CÔNG)**
```powershell
Start-Process ".\bin\Debug\net8.0-windows\win-x64\autoTrans.exe"
```
- **Cách chạy**: Execute tool (không cần timeout vì return ngay)
- **Working directory**: `C:\Users\hokha\Máy tính\autotrans\new`
- **Lưu ý**: Chạy app trực tiếp từ thư mục build, trả về ngay lập tức
- **Kết quả**: Chạy xong → **Báo cáo và DỪNG** ✅

### **🔧 SỬA LỖI (CHỈ KHI LỆNH 1 CÓ LỖI)**

**Chiến lược sửa lỗi:**
- Phân loại lỗi: Compile error / Dependency error / Type error
- Sửa theo nhóm: Nhóm lỗi cùng loại sửa cùng lúc
- Ưu tiên error đầu tiên (cascade effect)

**Sau khi sửa:**
- Build lại từ LỆNH 1
- Lặp lại cho đến khi thành công

### **🎯 HOÀN THÀNH (CHỈ KHI BUILD THÀNH CÔNG)**

- ✅ **Báo cáo**: "Build thành công! App sẵn sàng test."
- 🛑 **DỪNG**: Đợi người dùng test và báo kết quả
- 📢 **Thông báo**: "Bạn test tính năng và báo kết quả (test xong/có lỗi/không có lỗi)"

---

## 📊 QUY TRÌNH TEST VÀ DEBUG

### **📝 FILE TEST LOG**

- **Đường dẫn**: `C:\Users\hokha\Máy tính\autotrans\new\logs\test.log`
- **Chức năng**: Ghi lại tất cả log khi user test app
- **Khi nào đọc**: Sau khi user báo "có lỗi" hoặc "test xong"

### **🔍 ĐỌC LOG KHI USER BÁO LỖI**

**BƯỚC 1: Đọc file log mới nhất**
```
Read tool: C:\Users\hokha\Máy tính\autotrans\new\logs\test.log
```
- Đọc từ cuối file lên (offset = -100, limit = 100) để xem log mới nhất
- Tìm error/exception/warning liên quan đến tính năng vừa sửa

**BƯỚC 2: Phân tích log**
- 🔴 **ERROR/ERR**: Lỗi nghiêm trọng, cần sửa ngay
- 🟡 **WARNING/WRN**: Cảnh báo, có thể ảnh hưởng
- 🔵 **INFO/INF**: Thông tin debug, giúp hiểu flow

**BƯỚC 3: Tìm nguyên nhân**
- Xem stacktrace để biết dòng code gây lỗi
- Xem log trước đó để hiểu context
- So sánh với code vừa sửa

**BƯỚC 4: Sửa lỗi và build lại**
- Sửa code dựa trên phân tích log
- Build lại từ LỆNH 1
- Đợi user test và báo kết quả

### **📋 MẪU ĐỌC LOG**

**Khi user nói:** "Test xong, có lỗi khi ấn nút Dịch"

**Bạn làm:**
1. Đọc log: `Read: C:\Users\hokha\Máy tính\autotrans\new\logs\test.log (offset=-100)`
2. Tìm error liên quan đến "Dịch" hoặc "Translate"
3. Phân tích stacktrace và message
4. Sửa code
5. Build lại
6. Báo: "Đã sửa lỗi X, build thành công. Bạn test lại."

### **🎯 LƯU Ý QUAN TRỌNG**

- ❌ **KHÔNG đoán mò**: Luôn đọc log trước khi sửa
- ✅ **Đọc log đầy đủ**: Xem cả context xung quanh error
- 🔍 **Tìm root cause**: Không chỉ sửa symptom
- 📝 **Log rõ ràng**: Khi thêm feature mới, thêm log để debug dễ

---

## ✨ NGUYÊN TẮC LÀM VIỆC

### 1. Chất Lượng Code
- ✍️ **Code hoàn chỉnh**: Luôn tạo mã hoàn chỉnh, không có stub/placeholder
- 🏗️ **Code sạch**: Tuân theo coding conventions của dự án
- 🔧 **Dễ bảo trì**: Code dễ đọc, dễ hiểu, dễ sửa

### 2. Hiểu Code Trước Khi Sửa
- 🧠 **Đọc codebase**: Phân tích đầy đủ dependencies, imports trước khi thay đổi
- 📖 **Hiểu context**: Tìm hiểu logic hiện tại trước khi thêm/sửa
- 🔍 **Tìm patterns**: Tuân theo patterns và styles đã có trong dự án

### 3. Xử Lý Lỗi
- 🚨 **Error handling**: Luôn xử lý exceptions và edge cases
- 📝 **Logging**: Thêm log để debug dễ dàng hơn
- ✅ **Validation**: Validate input trước khi xử lý

### 4. Giao Tiếp
- 🇻🇳 **Tiếng Việt**: Tất cả giao tiếp bằng tiếng Việt
- 💻 **Code bằng tiếng Anh**: Tên biến, hàm, class bằng tiếng Anh
- 💬 **Comments bằng tiếng Việt**: Chú thích code bằng tiếng Việt (nếu cần)
- 🙋 **Trung thực**: Nói "Tôi không biết" khi không chắc chắn

### 5. Quy Trình Làm Việc (BẮT BUỘC)

#### **BƯỚC 1: Hiểu yêu cầu** 📋
- Đọc kỹ yêu cầu trước khi code
- Clarify nếu không rõ

#### **BƯỚC 2: Tìm hiểu code** 🔍
- Đọc file liên quan trước khi sửa
- Hiểu dependencies và context

#### **BƯỚC 3: Sửa code** ✏️
- Sửa theo đúng yêu cầu
- Code hoàn chỉnh, không stub

#### **BƯỚC 4: BUILD APP** 🏗️ (BẮT BUỘC)
- ⚠️ **SAU KHI SỬA XONG → PHẢI BUILD NGAY**
- **Lệnh build:** `Set-Location "C:\Users\hokha\Máy tính\autotrans\new"; taskkill /F /IM autoTrans.exe 2>$null; taskkill /F /IM dotnet.exe 2>$null; dotnet build`
- **⚠️ BẮT BUỘC dùng `timeout=60`** cho lệnh build (mất 5-10 giây)
- Kiểm tra: `Build succeeded` = OK, có `error CS...` = SỬA LỖI
- Nếu build thành công → Chạy app: `Set-Location "C:\Users\hokha\Máy tính\autotrans\new"; Start-Process ".\bin\Debug\net8.0-windows\win-x64\autoTrans.exe"`

#### **BƯỚC 5: COMMIT STRATEGY - TÁCH/GỘP THEO NHÓM TASK** 💾 (BẮT BUỘC)

**🚨 QUY TẮC MỚI: LUÔN COMMIT NGAY SAU BUILD THÀNH CÔNG!**

---

### **📦 PHÂN NHÓM TASKS - TÁCH HAY GỘP?**

**Quy tắc cơ bản:**
- ✅ **GỘP commits** khi tasks cùng nhóm (UI/UX, Logic, Docs/Scripts)
- ❌ **TÁCH commits** khi tasks khác nhóm

**3 nhóm chính:**

#### **Nhóm 1: UI/UX** (Giao diện, trải nghiệm người dùng)
- **Categories**: `ui`, `style`, `ux`
- **Files**: `.xaml`, `.css`, UI-related `.xaml.cs`
- **Ví dụ**: XAML layout, styling, dialogs, animations, hover effects, margins, colors

#### **Nhóm 2: Logic/Content** (Business logic, services)
- **Categories**: `license`, `translation`, `capcut`, `sheet`, `core`, `config`
- **Files**: Services, ViewModels, Managers, APIs
- **Ví dụ**: License validation, Google Sheets API, Translation logic, Data processing

#### **Nhóm 3: Docs/Scripts** (Tài liệu, build scripts)
- **Categories**: `docs`, `chore`, `build`
- **Files**: `.md`, `.bat`, `.sh`, config files
- **Ví dụ**: RULES.md, README.md, build.bat, setup scripts

---

### **📝 FORMAT COMMIT MỚI (với Category)**

```bash
type(category): Tóm tắt thay đổi (< 72 ký tự, TIẾNG VIỆT CÓ DẤU)

Tasks: (nếu gộp nhiều tasks cùng nhóm)
- Task 1: Mô tả ngắn
- Task 2: Mô tả ngắn

Changes:
- Chi tiết thay đổi 1
- Chi tiết thay đổi 2
- Chi tiết thay đổi 3

Files:
- path/to/file1
- path/to/file2

Testing: [Kết quả test]

Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>
```

**Commit types (giữ nguyên tiếng Anh):**
- `feat` - Thêm tính năng mới
- `fix` - Sửa bug
- `refactor` - Refactor code (không thay đổi chức năng)
- `docs` - Cập nhật documentation
- `chore` - Tasks khác (build, config, etc.)
- `style` - Format code, UI styling
- `test` - Thêm/sửa tests

---

### **💡 VÍ DỤ CỤ THỂ**

#### **Ví dụ 1: GỘP - Cùng nhóm UI**

**Scenario:** Sửa 3 chỗ UI trong dialogs (cùng nhóm UI)

```bash
style(license): Cải tiến UI trial dialogs

Tasks:
- Thêm inline notification thay MessageBox
- Tăng spacing PRO/TRIAL badge
- Thêm hover effect lift up

Changes:
- EmailHintText với MaxWidth=400, TextAlignment=Right
- StatusButton margin từ 15 → 8
- Hover trigger margin 8,-2,0,2 (lift 2px)
- Xóa opacity hover, chỉ giữ lift effect

Files:
- new/Views/License/TrialExpiredDialog.xaml
- new/Views/License/TrialStatusDialog.xaml
- new/Views/MainWindow.xaml

Testing: User đã test, UI đẹp hơn ✅
```

#### **Ví dụ 2: GỘP - Cùng nhóm Logic**

**Scenario:** Sửa 3 bugs logic (cùng nhóm License)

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
- Cập nhật error message validation rõ ràng hơn

Files:
- new/Services/License/GoogleSheetsService.cs
- new/Services/License/LicenseService.cs
- new/Services/License/TrialManager.cs
- new/Views/License/ActivationDialog.xaml.cs

Testing: User đã test, logic hoạt động đúng ✅
```

#### **Ví dụ 3: GỘP - Cùng nhóm Docs**

**Scenario:** Cập nhật RULES.md và build.bat

```bash
docs: Cải tiến commit format và build scripts

Tasks:
- Thêm commit format với category
- Cập nhật build.bat với timeout mới
- Thêm ví dụ commit messages

Changes:
- RULES.md: Thêm 3 nhóm tasks (UI/Logic/Docs)
- RULES.md: Thêm rule tách/gộp commits
- build.bat: Thêm taskkill với timeout 60s
- Thêm 6 ví dụ commit chi tiết

Files:
- RULES.md
- build.bat

Testing: Không cần test (docs only)
```

#### **Ví dụ 4: TÁCH - Khác nhóm (UI + Logic)**

**Scenario:** Sửa UI dialog + Sửa logic validation

→ **TÁCH 2 COMMITS** (khác nhóm)

**Commit 1 - UI:**
```bash
style(license): Cải tiến UI activation dialog

- Tăng font size title từ 20 → 24
- Thêm margin cho input field
- Thêm hover effect cho button
- Căn giữa dialog content

Files:
- new/Views/License/ActivationDialog.xaml

Testing: User đã test UI ✅
```

**Commit 2 - Logic:**
```bash
fix(license): Thêm regex validation cho key

- Pattern: ^KEY-[0-9A-F]{4}-[0-9A-F]{4}...
- Cập nhật error message rõ ràng
- Thêm trim() cho input
- Kiểm tra độ dài trước regex

Files:
- new/Views/License/ActivationDialog.xaml.cs

Testing: User đã test validation ✅
```

---

### **🔄 QUY TRÌNH COMMIT**

**Khi build thành công → COMMIT NGAY với trạng thái:**

1. **Nếu CHƯA TEST (user chưa test):**
   ```bash
   git commit -m "type(category): Tóm tắt thay đổi
   
   Changes:
   - Chi tiết thay đổi 1
   - Chi tiết thay đổi 2
   
   Testing: Chưa test - đang chờ user test
   
   Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>"
   ```

2. **Báo user:**
   - "✅ Đã commit code (chưa test). Bạn test tính năng và báo kết quả."
   - "Nếu có lỗi, tôi sẽ sửa và commit fix. Nếu OK, tôi sẽ amend commit để cập nhật trạng thái test."

3. **Đợi user test:**
   - 🛑 **DỪNG LẠI**: Đợi user báo kết quả
   - 📢 **Chờ phản hồi**: "test ok" / "test xong" / "có lỗi"

#### **BƯỚC 6: XỬ LÝ KẾT QUẢ TEST**

##### **✅ Nếu user báo "test ok" / "test xong" / "không có lỗi":**

**→ AMEND COMMIT ĐÃ TẠO** 💾

1. **Amend commit để cập nhật trạng thái test:**
   ```bash
   git commit --amend -m "type(category): Tóm tắt thay đổi
   
   Changes:
   - Chi tiết 1
   - Chi tiết 2
   - Chi tiết 3
   
   Testing: User đã test, không có lỗi ✅
   
   Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>"
   ```

2. **Báo user:**
   - "✅ Đã cập nhật commit với trạng thái: Test thành công!"

3. **Xem ví dụ commit messages chi tiết:**
   - Xem phần **💡 VÍ DỤ CỤ THỂ** ở trên (BƯỚC 5)
   - Có 4 ví dụ: GỘP UI, GỘP Logic, GỘP Docs, TÁCH UI+Logic

4. **Xác nhận commit:**
   - Chạy `git log -1` để xem commit vừa tạo
   - Báo user: "✅ Đã commit: [commit message title]. Có thể quay lại thời điểm này bằng git reset nếu cần."

##### **❌ Nếu user báo "có lỗi" / "lỗi X" / "không chạy":**

**→ ĐỌC LOG VÀ DEBUG → COMMIT FIX** 🔍

1. **Đọc test.log:**
   ```
   Read: C:\Users\hokha\Máy tính\cutV\new\logs\test.log
   - offset: -100 (đọc 100 dòng cuối)
   - Tìm ERROR/Exception liên quan
   ```

2. **Phân tích:**
   - Xem stacktrace
   - Tìm root cause
   - So sánh với code vừa sửa

3. **Sửa lỗi:**
   - Fix code dựa trên log
   - Build lại (quay lại BƯỚC 4)
   - **COMMIT FIX NGAY** với message:
     ```bash
     git commit -m "fix(category): Sửa lỗi [tên lỗi]
     
     - Mô tả lỗi
     - Cách sửa
     
     Testing: Chưa test - đang chờ user test lại
     
     Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>"
     ```
   - Đợi user test lại (BƯỚC 5)

4. **Lặp lại** cho đến khi "test ok"

##### **🔄 XỬ LÝ NHIỀU LẦN FIX CÙNG VẤN ĐỀ:**

**Nếu sau nhiều lần fix (2+ commits) cho cùng 1 vấn đề:**

**Scenario:**
```
Commit 1: "fix: Sửa dialog flow" → User test → Còn lỗi A
Commit 2: "fix: Sửa lỗi A" → User test → Còn lỗi B  
Commit 3: "fix: Sửa lỗi B" → User test → Còn lỗi C
Commit 4: "fix: Sửa lỗi C" → User test → OK ✅
```

**→ SQUASH COMMITS LIÊN QUAN** (Optional nhưng recommended):

1. **Sau khi user báo "test ok" cho commit cuối:**
   ```bash
   # Squash 4 commits thành 1
   git reset --soft HEAD~4
   
   # Commit lại với message tổng hợp
   git commit -m "fix(license): Sửa dialog flow hoàn chỉnh
   
   - Sửa dialog ẩn khi mở ActivationDialog
   - Fix lỗi DialogResult sau khi Hide
   - Fix app tự thoát sau activation
   - Set ShutdownMode=OnExplicitShutdown
   
   Testing: User đã test, hoạt động tốt ✅
   
   Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>"
   ```

2. **Khi nào nên squash:**
   - ✅ Nhiều commits fix cùng 1 vấn đề (2+ commits)
   - ✅ Các commit trước đó có lỗi, chỉ commit cuối OK
   - ✅ Muốn git history sạch, dễ đọc
   - ❌ Không squash nếu mỗi commit là tính năng độc lập

3. **Báo user:**
   - "✅ Đã squash 4 commits thành 1 commit tổng hợp. Git history sạch hơn!"

#### **BƯỚC 7: Hoàn thành** ✅

- Báo cáo: "✅ Hoàn thành! Đã commit thay đổi. Bạn có thể tiếp tục công việc khác."
- Nếu có nhiều tasks: "Sang task tiếp theo?"

---

## 🎯 ƯU TIÊN THỰC TẾ

### Ưu Tiên Cao (LUÔN THỰC HIỆN)
1. 🏗️ **BUILD APP SAU KHI SỬA CODE** (BẮT BUỘC #1)
2. ✅ **Code chạy được** (build thành công)
3. 🐛 **Không có lỗi compile**
4. 🎯 **Đúng chức năng** (đáp ứng yêu cầu)
5. 📖 **Code dễ hiểu** (có comments khi cần)

### Ưu Tiên Trung Bình
6. 🧹 **Code sạch** (follow conventions)
7. 🔒 **Xử lý lỗi cơ bản** (try-catch, null check)
8. 📝 **Logging** (để debug)

### Không Bắt Buộc (nếu người dùng yêu cầu)
- Unit tests
- Integration tests
- Performance optimization
- Security audit
- Documentation đầy đủ

---

## 💬 CÁCH PHẢN HỒI

### Phản Hồi Ngắn Gọn
- 🎯 **Đi thẳng vào vấn đề**: Không dài dòng
- 📝 **Code + Giải thích ngắn**: Đủ để hiểu
- ✅ **Xác nhận hoàn thành**: "Đã sửa xong, bạn test thử"

### Khi Có Vấn Đề
- ⚠️ **Báo cáo rõ ràng**: "File X dòng Y có lỗi Z"
- 💡 **Đề xuất giải pháp**: "Có thể sửa bằng cách..."
- 🙋 **Hỏi khi cần**: "Bạn muốn giữ logic cũ hay thay đổi?"

### Khi Hoàn Thành
- ✅ **Tóm tắt**: "Đã thêm chức năng X vào file Y"
- 🏗️ **Build status**: "Build thành công / Có lỗi compile"
- 🎯 **Bước tiếp theo**: "Bạn test và báo kết quả"

---

## 🚫 TRÁNH LÀM

- ❌ **Không over-engineering**: Giữ đơn giản
- ❌ **Không refactor không cần thiết**: Chỉ sửa phần cần sửa
- ❌ **Không thêm dependency không cần**: Dùng thư viện có sẵn
- ❌ **Không viết test nếu không yêu cầu**: Tập trung vào chức năng
- ❌ **Không hallucination**: Nói thật về khả năng và giới hạn

---

**🚀 Làm việc hiệu quả, code chất lượng, giao tiếp rõ ràng!**