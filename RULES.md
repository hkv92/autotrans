# 🤖 QUY TẮC CHO TRỢ LÝ LẬP TRÌNH AI

> **LUÔN TRAO ĐỔI BẰNG TIẾNG VIỆT**

---

## ⚠️ QUY TẮC QUAN TRỌNG NHẤT

**🚨 SAU KHI SỬA CODE → PHẢI BUILD APP NGAY LẬP TỨC 🚨**

Không được bỏ qua bước này! Build app để:
- ✅ Kiểm tra lỗi compile
- ✅ Đảm bảo code chạy được
- ✅ Phát hiện lỗi sớm

---

## 📋 QUY TRÌNH BUILD APP - 2 LỆNH

### **LỆNH 1: KILL + BUILD KIỂM TRA LỖI**
```powershell
taskkill /F /IM cutV.exe 2>$null; taskkill /F /IM dotnet.exe 2>$null; dotnet build
```
- **Cách chạy**: Execute tool với `timeout=60`
- **Working directory**: `C:\Users\hokha\Máy tính\cutV\new`
- **⚠️ LƯU Ý TIMEOUT**: Lệnh này mất 5-10 giây, **BẮT BUỘC dùng timeout=60** để tránh timeout
- **Kết quả**:
  - Return code = 0 và có `Build succeeded` → **Tiếp tục LỆNH 2**
  - Return code ≠ 0 hoặc có `error CS...` → **SỬA LỖI** (xem phần bên dưới)

### **LỆNH 2: CHẠY BUILD.LNK (CHỈ KHI LỆNH 1 THÀNH CÔNG)**
```powershell
Start-Process ".\build.lnk"
```
- **Cách chạy**: Execute tool (không cần timeout vì return ngay)
- **Working directory**: `C:\Users\hokha\Máy tính\cutV\new`
- **Lưu ý**: Trả về ngay lập tức, không cần đợi hay kiểm tra (vì LỆNH 1 đã kiểm tra)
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

- **Đường dẫn**: `C:\Users\hokha\Máy tính\cutV\new\logs\test.log`
- **Chức năng**: Ghi lại tất cả log khi user test app
- **Khi nào đọc**: Sau khi user báo "có lỗi" hoặc "test xong"

### **🔍 ĐỌC LOG KHI USER BÁO LỖI**

**BƯỚC 1: Đọc file log mới nhất**
```
Read tool: C:\Users\hokha\Máy tính\cutV\new\logs\test.log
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
1. Đọc log: `Read: C:\Users\hokha\Máy tính\cutV\new\logs\test.log (offset=-100)`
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
- **Lệnh build:** `cd "C:\Users\hokha\Máy tính\cutV\new"; taskkill /F /IM cutV.exe 2>$null; taskkill /F /IM dotnet.exe 2>$null; dotnet build`
- **⚠️ BẮT BUỘC dùng `timeout=60`** cho lệnh build (mất 5-10 giây)
- Kiểm tra: `Build succeeded` = OK, có `error CS...` = SỬA LỖI
- Nếu build thành công → Chạy app: `cd "C:\Users\hokha\Máy tính\cutV\new"; Start-Process ".\build.lnk"`

#### **BƯỚC 5: ĐỢI USER TEST** 🧪 (BẮT BUỘC)
- ✅ **Báo cáo**: "Build thành công! App đã chạy. Bạn test tính năng và báo kết quả."
- 🛑 **DỪNG LẠI**: Đợi user test và báo kết quả
- 📢 **Chờ phản hồi**: "test ok" / "test xong" / "có lỗi" / "không có lỗi"

**⚠️ QUAN TRỌNG:**
- **KHÔNG tự động commit** ngay sau build
- **PHẢI ĐỢI** user test xong
- **KHÔNG làm gì thêm** cho đến khi user báo kết quả

**🔑 QUY TẮC COMMIT NGẦM ĐỊNH (CRITICAL):**

Nếu ở **CHAT TIẾP THEO** user:
- ❌ **KHÔNG đề cập** đến kết quả test
- ❌ **KHÔNG nói** "có lỗi" / "không chạy" / "bị lỗi"
- ✅ **Hỏi về tính năng mới** hoặc yêu cầu task khác

**→ TỰ ĐỘNG HIỂU LÀ: TEST THÀNH CÔNG ✅**

**→ PHẢI COMMIT NGAY TRƯỚC KHI LÀM TASK MỚI!**

**Ví dụ thực tế:**

```
CHAT 1:
User: "Hãy xóa file thừa và tăng delay lên 5-7s"
AI:   - Xóa files
      - Tăng delay
      - Build thành công
      - "Bạn test và báo kết quả"
      - DỪNG ở đây ✅

CHAT 2:
User: "Cập nhật RULES.md toàn diện"
      ← KHÔNG NÓI GÌ VỀ TEST = TEST THÀNH CÔNG!
      
AI:   🚨 PHẢI COMMIT CHAT 1 TRƯỚC!
      - git add -A
      - git commit -m "..."
      - Báo: "Đã commit thay đổi chat trước"
      - Sau đó mới làm task mới (cập nhật RULES.md)
```

**Logic:**
- User chỉ báo lỗi khi **THỰC SỰ CÓ LỖI**
- User im lặng = **Không có vấn đề gì**
- User hỏi task mới = **Task cũ đã xong**

#### **BƯỚC 6: XỬ LÝ KẾT QUẢ TEST**

##### **✅ Nếu user báo "test ok" / "test xong" / "không có lỗi":**

**→ COMMIT NGAY LẬP TỨC** 💾

1. **Stage changes:**
   ```bash
   git add -A
   ```

2. **Commit với message HOÀN TOÀN BẰNG TIẾNG VIỆT CÓ DẤU ĐẦY ĐỦ:**
   ```bash
   git commit -m "type: Tóm tắt thay đổi
   
   - Chi tiết 1
   - Chi tiết 2
   - Chi tiết 3
   
   Testing: User đã test, không có lỗi
   
   Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>"
   ```

3. **Commit message format:**
   - **Title (dòng 1):** `type: Tóm tắt ngắn gọn BẰNG TIẾNG VIỆT CÓ DẤU` (< 72 ký tự)
   - **Body (dòng 3+):** Chi tiết thay đổi BẰNG TIẾNG VIỆT CÓ DẤU (bullet points)
   - **Testing note:** Ghi rõ "User đã test OK" / "User báo không lỗi" / "Chưa test"
   - **Co-author:** Luôn có dòng Co-authored-by
   - **⚠️ QUAN TRỌNG:** Tất cả text phải là TIẾNG VIỆT CÓ DẤU ĐẦY ĐỦ (ví dụ: "Sửa", "Thêm", "Đã", không viết "Sua", "Them", "Da")

4. **Commit types (giữ nguyên tiếng Anh):**
   - `feat:` - Thêm tính năng mới
   - `fix:` - Sửa bug
   - `refactor:` - Refactor code (không thay đổi chức năng)
   - `docs:` - Cập nhật documentation
   - `chore:` - Tasks khác (build, config, etc.)
   - `style:` - Format code, UI styling
   - `test:` - Thêm/sửa tests

5. **Ví dụ commit messages (HOÀN TOÀN TIẾNG VIỆT):**

   ```bash
   # Ví dụ 1: Thêm tính năng
   git commit -m "feat: Thêm nút tạo dự án CapCut tự động
   
   - Thêm lệnh tạo dự án trong SrtTabViewModel
   - Thêm nút trong giao diện SrtTabView
   - Tích hợp với service xử lý CapCut
   - Kiểm tra đầu vào (video, audio, phụ đề)
   
   Testing: User đã test, tạo dự án thành công
   
   Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>"
   ```

   ```bash
   # Ví dụ 2: Sửa bug
   git commit -m "fix: Sửa lỗi nút Sheet không cập nhật text
   
   - Sửa hàm cập nhật text không chờ kết quả
   - Thêm kiểm tra null cho tên sheet
   - Cập nhật text nút sau khi load sheet
   
   Testing: User test OK, text nút cập nhật đúng
   
   Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>"
   ```

   ```bash
   # Ví dụ 3: Refactor
   git commit -m "refactor: Tách logic tìm file SRT vào sub-ViewModel
   
   - Di chuyển logic tìm file từ ViewModel chính
   - Giảm ViewModel chính 67 dòng code
   - Tăng khả năng test của logic tìm file
   
   Testing: User test OK, tìm file hoạt động bình thường
   
   Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>"
   ```

   ```bash
   # Ví dụ 4: Xóa code thừa
   git commit -m "chore: Loại bỏ Ollama và thêm tự động kết nối MCP
   
   - Đổi tên enum trạng thái kết nối AI (16 chỗ)
   - Xóa logic fallback Ollama (15 dòng)
   - Xóa comments nhắc đến Ollama
   - Thêm hàm tự động kết nối MCP khi khởi động
   - Thêm cài đặt bật/tắt tự động kết nối
   
   Testing: Chưa test - đang chạy app
   
   Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>"
   ```

   ```bash
   # Ví dụ 5: Cập nhật tài liệu
   git commit -m "docs: Cập nhật quy tắc commit trong RULES.md
   
   - Yêu cầu commit hoàn toàn bằng tiếng Việt
   - Thêm 5 ví dụ mẫu tiếng Việt
   - Làm rõ format và yêu cầu bắt buộc
   
   Testing: Không cần test (chỉ cập nhật docs)
   
   Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>"
   ```

6. **Xác nhận commit:**
   - Chạy `git log -1` để xem commit vừa tạo
   - Báo user: "✅ Đã commit: [commit message title]. Có thể quay lại thời điểm này bằng git reset nếu cần."

##### **❌ Nếu user báo "có lỗi" / "lỗi X" / "không chạy":**

**→ ĐỌC LOG VÀ DEBUG** 🔍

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
   - Đợi user test lại (BƯỚC 5)

4. **Lặp lại** cho đến khi "test ok"

5. **KHÔNG COMMIT** khi còn lỗi!

#### **BƯỚC 7: Hoàn thành** ✅

- Báo cáo: "✅ Hoàn thành! Đã commit thay đổi. Bạn có thể tiếp tục công việc khác."
- Nếu có nhiều tasks: "Sang task tiếp theo?"

---

## 🔄 QUY TRÌNH COMMIT GIỮA CÁC CHAT (CRITICAL)

### **⚠️ VẤN ĐỀ THƯỜNG GẶP:**

```
CHAT 1:
AI: Build xong → "Bạn test và báo kết quả" → DỪNG
    (CHƯA COMMIT vì đang đợi test)

CHAT 2:
User: "Cập nhật RULES.md toàn diện"
      ← User KHÔNG đề cập test result!
      
AI: ❌ SAI: Làm ngay task mới (cập nhật RULES.md)
    ✅ ĐÚNG: Commit chat 1 trước, sau đó mới làm task mới
```

### **✅ QUY TRÌNH ĐÚNG:**

#### **Khi bắt đầu CHAT MỚI, LUÔN CHECK:**

1. **Có code thay đổi từ chat trước chưa commit không?**
   - Chạy `git status` để check
   - Nếu có: staged files hoặc modified files

2. **User có đề cập test result không?**
   - ✅ Nói "test ok" / "test xong" / "không lỗi"
   - ❌ Im lặng hoặc hỏi task mới

3. **Nếu CÓ code chưa commit + User KHÔNG báo lỗi:**
   - **→ COMMIT NGAY TRƯỚC KHI LÀM TASK MỚI!**

#### **Ví dụ thực tế:**

**CHAT 1:**
```
User: "Xóa file thừa"
AI:   - Xóa 5 files
      - Build OK
      - "Bạn test và báo kết quả"
      - DỪNG (chưa commit) ✅
```

**CHAT 2 - Scenario A (User báo kết quả):**
```
User: "Test ok, giờ tăng delay lên 5s"
AI:   - Commit ngay: "chore: Xóa file thừa"
      - Báo: "✅ Đã commit chat 1"
      - Tăng delay
      - Build
      - "Bạn test và báo kết quả"
```

**CHAT 2 - Scenario B (User im lặng):**
```
User: "Cập nhật RULES.md"
      ← KHÔNG đề cập test = TEST OK ngầm định!
      
AI:   - Chạy git status → Thấy 5 files deleted
      - NHẬN RA: Chat trước chưa commit!
      - Commit ngay: "chore: Xóa file thừa"
      - Báo: "✅ Đã commit thay đổi chat trước (test OK ngầm định)"
      - Sau đó mới cập nhật RULES.md
```

**CHAT 2 - Scenario C (User báo lỗi):**
```
User: "Bị lỗi khi mở web"
AI:   - KHÔNG commit!
      - Đọc log: test.log
      - Fix bug
      - Build lại
      - "Đã sửa lỗi, bạn test lại"
```

### **🎯 CHECKLIST TRƯỚC KHI LÀM TASK MỚI:**

- [ ] 1. Chạy `git status` kiểm tra changes
- [ ] 2. Có changes chưa commit?
  - Không → Làm task mới ngay
  - Có → Tiếp bước 3
- [ ] 3. User có báo lỗi test không?
  - Có → Fix bug, KHÔNG commit
  - Không → Commit ngay (test OK ngầm định)
- [ ] 4. Sau khi commit → Làm task mới

### **📝 COMMIT MESSAGE KHI COMMIT NGẦM ĐỊNH:**

```bash
git commit -m "type: Tóm tắt thay đổi

- Chi tiết thay đổi
- ...

Testing: User test OK (ngầm định - không báo lỗi ở chat tiếp theo)

Co-authored-by: factory-droid[bot] <138933559+factory-droid[bot]@users.noreply.github.com>"
```

### **🚨 LƯU Ý QUAN TRỌNG:**

1. **User chỉ báo lỗi khi CÓ LỖI**
   - Im lặng = Không có vấn đề
   - Hỏi task mới = Task cũ đã xong

2. **LUÔN commit trước khi làm task mới**
   - Tránh mix 2 tasks trong 1 commit
   - Dễ rollback nếu cần

3. **Báo cáo rõ ràng:**
   - "✅ Đã commit thay đổi chat trước (test OK ngầm định)"
   - "Giờ làm task mới: Cập nhật RULES.md"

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