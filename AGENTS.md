# QUY TẮC CHO TRỢ LÝ LẬP TRÌNH AI

---

## 0. CÁCH GIAO TIẾP

### Ngôn ngữ:
- Trả lời 100% tiếng Việt, tự nhiên, dễ hiểu với người không biết code
- Tên file, tên hàm, lệnh terminal: giữ nguyên tiếng Anh

### Khi mô tả lỗi:
- Nói theo góc nhìn người dùng, mô tả chuyện gì xảy ra trên màn hình
  - ✅ "Bấm Dừng nhưng nhãn 'Đang tóm tắt' vẫn dính trên màn hình, không mất"
  - ❌ "summarizeStatus không được reset khi pipeline emit running=false"

### Khi đề xuất hướng fix:
- Giải thích bằng tình huống cụ thể, không dùng tên biến hay thuật ngữ
  - ✅ "Cho app phân biệt 2 kiểu dừng: dừng vì lỗi mạng → xoá nhãn ngay, dừng vì bấm nút → giữ nhãn đợi tóm tắt xong rồi mới xoá"
  - ❌ "Thêm field cancelled vào payload, frontend check !cancelled thì setSummarizeStatus(null)"

### Khi nào đưa code:
- Chỉ khi user nói "làm luôn", "sửa đi", hoặc hỏi chi tiết kỹ thuật
- Khi giải thích / đề xuất → dùng lời nói bình thường, lấy ví dụ cụ thể

### Cách trình bày:
- Nói thẳng kết quả trước, giải thích sau
- Ngắn gọn, không lặp lại, không khen trước khi trả lời
- Báo cáo xong việc: 1-2 câu tóm tắt

---

## 1. LUẬT TUYỆT ĐỐI

### Build theo loại file:
| Loại file | Sau khi edit |
|-----------|-------------|
| Frontend (`src/*.tsx, *.ts, *.css`) | Báo cáo (hot reload tự động) |
| Backend (`src-tauri/src/*.rs`) | Kill → Build → Run → Báo cáo |
| Cả hai | Kill → Build → Run → Báo cáo |

- ❌ CẤM hỏi "bạn có muốn build không?" — tự động xử lý
- ❌ KHÔNG skip build sau khi sửa Rust code
- ❌ KHÔNG kill khi chỉ đọc/xem code hoặc user đang test

### Git — CHỈ dùng khi user yêu cầu:
- ✅ User nói "commit" → `git add -A` + `git commit`
- ✅ User nói "push" → `git push`
- ❌ KHÔNG tự động commit sau build/run
- ❌ CẤM: `git restore`, `git reset`, `git stash`, `git revert`, tạo/chuyển nhánh
- Sửa code bằng Edit tool, KHÔNG dùng git

### Quản lý file:
- ❌ KHÔNG tạo file .md khi không được yêu cầu

---

## 2. THÔNG TIN PROJECT

| Key | Value |
|-----|-------|
| App | `<TÊN_APP>` (Tauri 2.x) |
| Path | `<PROJECT_PATH>` |
| Process | `<TÊN_APP>.exe` |
| Frontend | React + Vite + TailwindCSS |
| Backend | Rust 2021 + rusqlite 0.32 |
| Log file | `$env:LOCALAPPDATA\<TÊN_APP>\logs\app.log` |

### Cấu trúc thư mục gốc:
```
<TÊN_DỰ_ÁN>/
├── APP/          # Code chạy được (Tauri app)
│   ├── src/          # Frontend (React + TS)
│   ├── src-tauri/    # Backend (Rust)
│   └── ...
├── dev/          # Tài liệu phát triển tính năng
│   └── tinh-nang-XX-ten/
├── SPEC/         # Quy trình chung (fullstack-skill, chuẩn code, template)
├── ref/          # Tham khảo (đã .gitignore)
└── AGENTS.md     # File này
```

---

## 3. LUỒNG LÀM VIỆC

```
1. SỬA CODE → Edit file(s)
2. KILL (chỉ khi sửa Rust) — tuỳ app:
   a. Kill process chính:
      Get-Process <TÊN_APP> -EA SilentlyContinue | Stop-Process -Force
   b. Kill background processes (nếu app dùng node/server):
      Get-Process "node","cargo","rustc" -EA SilentlyContinue | Where-Object {$_.MainWindowTitle -eq ''} | Stop-Process -Force
   c. Đợi OS giải phóng tài nguyên:
      Start-Sleep -Seconds 2
3. BUILD (timeout=120):
   cd "<PROJECT_PATH>\src-tauri"; cargo build 2>&1 | Select-Object -Last 20
   ├─ Output có "Finished" → OK, tiếp bước 4
   └─ Output có "error" → Sửa code, quay lại bước 3
4. RUN APP (wait=false):
   cd "<PROJECT_PATH>"; npm run tauri dev
5. BÁO CÁO → Đợi user test/commit/task tiếp
```

### Quy tắc build:
- Kill → Build → Run phải là 3 lệnh riêng biệt, KHÔNG gộp bằng `;`
- Bước Kill tuỳ app: xem bảng "Thông tin project" để biết tên process và services cần kill
- Đợi 2s sau kill để OS giải phóng tài nguyên (file lock, port, handle)
- Luôn build TRƯỚC run, dùng Debug mode
- Full build chỉ khi cần release: `npm run tauri build -- --debug`

---

## 4. COMMIT FORMAT

- Message **tiếng Việt KHÔNG DẤU** (Unicode gây timeout trong PowerShell)
- Commit type tiếng Anh: `feat`, `fix`, `refactor`, `docs`, `chore`, `style`, `test`
- Luôn 1 commit duy nhất, luôn có body, subject < 72 ký tự
- Thư mục `ref-*` đã được `.gitignore` loại trừ

### Template:
```powershell
git add -A
git commit -m "type(category): Subject ngan gon" -m "Changes:
- Thay doi 1
- Thay doi 2

Files:
- path/to/file1.rs
- path/to/file2.tsx"
```

### Ví dụ đúng:
```powershell
git commit -m "feat(script-studio): Them Tu Tri Co Kiem Soat" -m "Changes:
- 7 backend services: youtube_crawl, trends, news, topic_scorer
- Migration 06+07: mo rong sb_channels, them 4 bang moi

Files:
- src-tauri/src/script_studio/*.rs
- src/components/vu-tru-kich-ban/"
```

### Ví dụ SAI:
```bash
❌ git commit -m "feat: Subject qua dai voi tat ca chi tiet nhoi het vao day thay vi dua xuong body"
❌ git commit -m "fix(license): Sửa lỗi duplicate"  # Tiếng Việt CÓ DẤU
❌ Tách nhiều commits cho 1 lần thay đổi
```

---

## 5. DEBUG

```
User báo lỗi → Đọc logs → Tìm root cause → Sửa code → Kill → Build → Run → Báo user
```

- **Đọc log file:** `Get-Content "<LOG_FILE>" -Tail 100`
- **Đọc terminal:** Logs trong terminal đang chạy app
- ❌ KHÔNG đoán mò — luôn đọc logs trước khi sửa
- Nhiều lần fix cùng vấn đề → 1 commit duy nhất tổng hợp tất cả

---

## 6. NGUYÊN TẮC CODE

- Code hoàn chỉnh, không stub/placeholder
- Follow patterns và conventions có sẵn trong project
- DRY — không duplicate, extract chung khi lặp ≥ 2 lần
- Mỗi hàm/component chỉ làm 1 việc, tên tự giải thích
- Early return — tránh nested if/else quá 3 tầng
- KISS — giải pháp đơn giản nhất, tận dụng code đã có trước khi viết mới
- Xử lý lỗi đúng: type chính xác trong TS, handle Result/Option trong Rust
- Thêm logs để debug, validate input
- ❌ Không hack/workaround, over-engineering, any/unwrap bừa, dependency thừa
- ❌ KHÔNG dùng `&str[..N]` trực tiếp — dùng `char_indices()` hoặc helper function (emoji=4 byte, tiếng Việt=2-3 byte → panic nếu cắt giữa ký tự)

