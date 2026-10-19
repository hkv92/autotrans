# QUY TẮC CHO TRỢ LÝ LẬP TRÌNH AI

> **Mô tả:** File này là template hướng dẫn chung cho AI agent làm việc với Tauri desktop app (Rust + React). Áp dụng cho nhiều dự án khác nhau — thay thế `<TEN_APP>`, `<PROJECT_PATH>` bằng giá trị cụ thể của project đang làm.

> **Lưu ý:** Không hardcode tên app hay đường dẫn cụ thể vào file này. Mỗi project có file AGENTS.md riêng, AI agent tự đọc và áp dụng theo context.

---

## 0. CÁCH GIAO TIẾP

### Ngôn ngữ:
- Trả lời 100% tiếng Việt có dấu, tự nhiên, dễ hiểu với người không biết code

### Khi mô tả lỗi:
- Nói theo góc nhìn người dùng, mô tả chuyện gì xảy ra trên màn hình
  - ✅ "Bấm Dừng nhưng nhãn 'Đang tóm tắt' vẫn dính trên màn hình, không mất"
  - ❌ "summarizeStatus không được reset khi pipeline emit running=false"

### Khi đề xuất hướng fix:
- Giải thích bằng tình huống cụ thể, không dùng tên biến hay thuật ngữ
  - ✅ "Cho app phân biệt 2 kiểu dừng: dừng vì lỗi mạng → xóa nhãn ngay, dừng vì bấm nút → giữ nhãn đợi tóm tắt xong rồi mới xóa"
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
- ✅ User nói "commit" → `git status --short` → add đúng file → `git commit`
- ✅ User nói "push" → `git push`
- ❌ KHÔNG tự động commit sau build/run
- ❌ CẤM: `git restore`, `git reset`, `git stash`, `git revert`, tạo/chuyển nhánh
- ❌ KHÔNG dùng `git add -A` — trừ khi user nói "commit tất cả"
- ✅ Luôn `git status --short` trước để biết file nào thay đổi, add từng file cụ thể
- Sửa code bằng Edit tool, KHÔNG dùng git

### Thao tác git NGUY HIỂM — PHẢI hỏi trước khi làm:
Bất kỳ thao tác nào thay đổi working tree đều phải hỏi user xác nhận trước:
- `git checkout` / `git restore` (khôi phục file về trạng thái trước)
- `git reset` (quay lại commit trước)
- `git stash` (tạm lưu thay đổi)
- `git rebase` / `git amend` (thay đổi lịch sử)
- Xóa nhánh, force push

Khi cần thực hiện: dừng lại, mô tả chính xác thao tác, thay đổi gì, và hỏi "Tôi muốn làm X, đồng ý không?" — chờ reply trước khi làm.

### Quản lý file:
- ❌ KHÔNG tạo file .md khi không được yêu cầu

---

## 2. THÔNG TIN PROJECT

| Key | Value |
|-----|-------|
| App | `<TEN_APP>` (Tauri 2.x) |
| Path | `<PROJECT_PATH>` |
| Process | `<TEN_APP>.exe` |
| Frontend | React + Vite + TailwindCSS |
| Backend | Rust 2021 + rusqlite 0.32 |
| Log file | `$env:LOCALAPPDATA\<TEN_APP>\logs\app.log` |
| DB | `$env:LOCALAPPDATA\<TEN_APP>\<TEN_APP>.db` |

### Database:
- App luôn tạo DB mới đúng từ đầu — schema nằm trực tiếp trong `db/mod.rs`
- ❌ KHÔNG dùng migration system có version check
- Khi thay đổi schema: sửa trực tiếp SQL trong `db/mod.rs` function `create_schema()`

### Phân loại thay đổi schema:

**Loại 1 — Thêm cột mới (ADD COLUMN):**
- Dùng `ALTER TABLE ... ADD COLUMN ... DEFAULT <value>` trực tiếp trên DB hiện tại
- Sửa `create_schema()` trong `db/mod.rs` để DB mới tạo cũng có cột đó
- Backup trước khi chạy ALTER (phòng ngừa), nhưng KHÔNG cần xóa DB hay migrate data
- Các row cũ tự nhận giá trị DEFAULT — an toàn, không mất dữ liệu

```powershell
# Backup
Copy-Item "$env:LOCALAPPDATA\<TEN_APP>\<TEN_APP>.db" "$env:LOCALAPPDATA\<TEN_APP>\<TEN_APP>_backup_$(Get-Date -Format 'yyyyMMdd_HHmmss').db"
# Thêm cột
python -c "import sqlite3; conn = sqlite3.connect(r'...path...'); conn.execute('ALTER TABLE foo ADD COLUMN bar INTEGER DEFAULT 0'); conn.commit(); conn.close()"
```

**Loại 2 — Thay đổi phức tạp (đổi kiểu, xóa cột, rename, đổi constraint):**
- SQLite không hỗ trợ ALTER COLUMN/DROP COLUMN trực tiếp → phải tạo lại DB
- Quy trình bắt buộc theo thứ tự:
```
1. Backup thủ công → copy DB cũ thành .bak (nếu có dữ liệu cần giữ)
2. Xóa DB cũ
3. Sửa schema trong db/mod.rs
4. Build → Run → app tự tạo DB mới với schema mới (trống)
5. (Optional) Chạy script copy data từ .bak vào DB mới
   Cột mới chưa có trong bak → dùng giá trị default hợp lý
```
- Script copy đặt trong `TEST/` để tái sử dụng
- ❌ KHÔNG bỏ qua bước Backup nếu có dữ liệu thật

### Cấu trúc thư mục gốc:
```
<PROJECT_PATH>\
├── APP/          # Code chạy được (Tauri app)
│   ├── src/          # Frontend (React + TS)
│   ├── src-tauri/    # Backend (Rust)
│   └── ...
├── REPO/         # Code tham khảo, POC từ repo ngoài (đã .gitignore)
├── SPEC/         # Quy trình chung (fullstack-skill, chuẩn code, template)
└── AGENTS.md     # File này

C:\Users\hokha\Desktop\DEV\
├── CORE/                    # Module dùng chung — cấu trúc 2 cấp: nhóm > module
│   ├── tiktok-download/     # NHÓM: tải video TikTok
│   │   ├── TONG-HOP.md      # Bảng so sánh tool, winner
│   │   ├── KINH-NGHIEM.md   # Kinh nghiệm chung cả nhóm
│   │   └── <module>/
│   ├── tiktok-url/          # NHÓM: xử lý URL TikTok
│   ├── notebooklm/          # NHÓM: tích hợp NotebookLM
│   └── <nhom-moi>/          # Tạo khi chưa có nhóm phù hợp
└── <TEN_APP>\               # Thử nghiệm riêng cho app này
    └── tinh-nang-XX-ten\
```

---

## 3. LUỒNG LÀM VIỆC

```
1. SỬA CODE → Edit file(s)
2. KILL (chỉ khi sửa Rust):
   a. List process đang chạy:
      Get-Process | Where-Object { $_.ProcessName -match '<TEN_APP>|cargo' } | Select-Object Id, ProcessName
   b. Kill theo PID cụ thể (thay <PID1>, <PID2> bằng PID thực tế):
      Stop-Process -Id <PID1>,<PID2>,<PID3> -Force -EA SilentlyContinue
3. BUILD (timeout=120):
   cd "<PROJECT_PATH>\src-tauri"; cargo build 2>&1 | Select-Object -Last 20
   ├─ Output có "Finished" → OK, tiếp bước 4
   └─ Output có "error" → Sửa code, quay lại bước 3
4. RUN APP (fire-and-forget):
   Start-Process "npm.cmd" -ArgumentList "run tauri dev" -WorkingDirectory "<PROJECT_PATH>"
5. BÁO CÁO → Đợi user test/commit/task tiếp
```

### Quy tắc kill:
- **LUÔN list process trước khi kill** — tránh kill nhầm Kilo CLI
- **Kill theo PID cụ thể** — KHÔNG kill theo tên process chung (node, cargo, rustc)
- Chỉ kill: `<TEN_APP>.exe` + các `cargo` process liên quan
- ❌ **TUYỆT ĐỐI KHÔNG kill node** — Kilo CLI cũng là node process → kill = tự giết mình

### Quy tắc build:
- Kill → Build → Run phải là 3 lệnh riêng biệt, KHÔNG gộp bằng `;`
- Luôn build TRƯỚC run, dùng Debug mode
- Windows/PowerShell: luôn dùng `npm.cmd`, KHÔNG dùng `npm` trần vì có thể bị resolve sang `C:\Program Files\nodejs\npm.ps1`
- Full build chỉ khi cần release: `npm.cmd run tauri build -- --debug`

### Quy tắc run:
- Dùng `Start-Process` **không có** `-NoNewWindow` — spawn process hoàn toàn độc lập, trả về ngay lập tức, không stream output về terminal
- KHÔNG dùng `npm.cmd run tauri dev` trực tiếp vì app sẽ tắt khi terminal đóng

### ⚠️ Khi gặp lỗi port bị chiếm (Port 1434 is already in use):
- **Nguyên nhân:** Process npm/vite từ lần chạy trước vẫn còn sống
- **Giải pháp tốt nhất:** Nhờ user tự Ctrl+C trong terminal đang chạy `npm run tauri dev`
- **Giải pháp dự phòng:** Kill process đang dùng port:
  ```powershell
  Get-NetTCPConnection -LocalPort 1434 -EA SilentlyContinue | Select-Object -ExpandProperty OwningProcess | ForEach-Object { Stop-Process -Id $_ -Force -EA SilentlyContinue }
  ```
- ❌ KHÔNG kill tất cả node process vì sẽ kill cả Kilo CLI

---

## 3.1. RECALL LỊCH SỬ CHAT

Khi user dùng 1 trong các từ khóa sau → **BẮT BUỘC** dùng tool `kilo_local_recall` để đọc lại session cũ, KHÔNG được đoán mò theo trí nhớ hiện tại:

| Từ khóa user nói | Hành động |
|---|---|
| "recall \<chủ đề\>" | `kilo_local_recall search` theo chủ đề |
| "đọc lại lịch sử \<X\>" | search + read session khớp |
| "session \<tên\>", "mở lại session \<tên\>" | search theo tên → read |
| "trước đây ta bàn gì về \<X\>" | search theo X → read top 1-2 |
| "xem lại chat về \<X\>" | search + read |
| "tôi từng nhắc vấn đề này" | search theo keyword trong câu hiện tại → read |
| "lịch sử cuộc trò chuyện" | hỏi user chủ đề/tên session cụ thể nếu chưa rõ |

### Quy trình recall:
1. `kilo_local_recall mode=search query=<keyword>` — tìm session
2. `kilo_local_recall mode=read sessionID=<id>` — đọc nội dung
3. Nếu output bị truncated → dùng `Select-String` hoặc Read tool trên file trong `C:\Users\hokha\.local\share\kilo\tool-output\` để grep phần cần thiết
4. Tóm tắt 3-5 ý chính cho user TRƯỚC khi tiếp tục công việc

### Lưu ý:
- Session hiện tại (chưa `/compact`) → KHÔNG cần recall, cứ scroll context
- Session khác hoặc đã compact → PHẢI recall, không tự bịa
- Nếu không tìm thấy session khớp → hỏi user tên/từ khóa cụ thể hơn

---

## 4. COMMIT FORMAT

- Message **tiếng Việt KHÔNG DẤU** (Unicode gây timeout trong PowerShell)
- Commit type tiếng Anh: `feat`, `fix`, `refactor`, `docs`, `chore`, `style`, `test`
- Luôn 1 commit duy nhất, luôn có body, subject < 72 ký tự
- Thư mục `REPO/` đã được `.gitignore` loại trừ

### Template:
```powershell
git diff --stat HEAD                  # 1. Đọc diff trước, biết file nào thay đổi
git add <file1> <file2> ...           # 2. Add đúng file cụ thể
git commit -m "type(category): Subject ngan gon" -m "Changes:
- Thay doi 1
- Thay doi 2

Files:
- path/to/file1.rs
- path/to/file2.tsx"
```

### Quy tắc add:
- ❌ KHÔNG dùng `git add -A` — dễ commit nhầm file không liên quan
- ✅ Luôn `git diff --stat HEAD` trước để biết file nào thay đổi
- ✅ Add từng file cụ thể hoặc theo folder liên quan
- Ngoại lệ: user nói "commit tất cả" → mới dùng `git add -A`

### Ví dụ đúng:
```powershell
git diff --stat HEAD
git add src-tauri/src/script_studio/ src/components/vu-tru-kich-ban/
git commit -m "feat(script-studio): Them Tu Tri Co Kiem Soat" -m "Changes:
- 7 backend services: youtube_crawl, trends, news, topic_scorer
- Migration 06+07: mo rong sb_channels, them 4 bang moi

Files:
- src-tauri/src/script_studio/*.rs
- src/components/vu-tru-kich-ban/"
```

### Ví dụ SAI:
```bash
❌ git add -A  # commit cả file không liên quan
❌ git commit -m "feat: Subject qua dai voi tat ca chi tiet nhoi het vao day thay vi dua xuong body"
❌ git commit -m "fix(license): Sửa lỗi duplicate"  # Tiếng Việt CÓ DẤU
❌ Tách nhiều commits cho 1 lần thay đổi
```

---

## 5. DEBUG

```
User báo lỗi → Đọc logs → Tìm root cause → Sửa code → Kill → Build → Run → Báo user
```

- **Đọc log file:** `Get-Content "$env:LOCALAPPDATA\<TEN_APP>\logs\app.log" -Tail 100`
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

### Suy nghĩ trước khi làm:
- Khi yêu cầu mơ hồ hoặc có nhiều cách hiểu → nêu rõ giả định và hỏi, KHÔNG tự chọn im lặng rồi làm
- Nếu có cách tiếp cận đơn giản hơn → nói ra, phản biện khi cần
- Nếu không chắc về phạm vi (file nào, trường nào, hành vi nào) → dừng lại và hỏi trước khi implement

### Sửa đổi như phẫu thuật:
- Chỉ chạm vào đúng những gì yêu cầu — không "cải thiện" code, comment, định dạng xung quanh
- Không refactor những thứ không bị hỏng
- Sau khi sửa: xóa import/biến/hàm mà CHÍNH thay đổi của mình làm thành unused — nhưng KHÔNG xóa dead code có sẵn trừ khi được yêu cầu
- Kiểm tra: mỗi dòng thay đổi phải trực tiếp liên quan đến yêu cầu của user

### Đọc trước khi viết:
- Trước khi thêm code mới: đọc các export liên quan, caller trực tiếp, utility dùng chung
- "Trông có vẻ độc lập" là nguy hiểm — nếu không chắc tại sao code được cấu trúc theo cách đó, hỏi trước
- Không thêm dependency mới khi chưa kiểm tra xem đã có sẵn trong project chưa

### Xử lý mâu thuẫn giữa các pattern:
- Khi 2 pattern trong codebase mâu thuẫn nhau: chọn 1 (ưu tiên cái mới hơn / được test nhiều hơn)
- Giải thích lý do chọn, đánh dấu cái còn lại để cleanup sau
- ❌ KHÔNG blend 2 pattern mâu thuẫn thành 1 thứ không ai muốn

---

## 7. KIỂM SOÁT CHẤT LƯỢNG

### Checkpoint sau mỗi bước quan trọng:
- Sau mỗi bước lớn: tóm tắt đã làm gì, đã verify gì, còn lại gì
- Không tiếp tục từ trạng thái không thể mô tả lại được
- Nếu mất phương hướng: dừng lại, nêu rõ đang ở đâu trước khi tiếp tục

### Báo cáo trung thực — không che giấu:
- "Hoàn thành" là sai nếu có bất kỳ bước nào bị skip im lặng
- "Test pass" là sai nếu có test nào bị bỏ qua
- Mặc định: nêu rõ điểm không chắc chắn, không giấu
- Nếu gặp lỗi không giải quyết được sau 2 lần thử: dừng lại, mô tả root cause, đề xuất hướng khác — không tiếp tục patch mù

### Khi nào dùng AI, khi nào dùng code:
- Dùng AI cho: phân loại, soạn thảo, tóm tắt, trích xuất thông tin
- ❌ KHÔNG dùng AI cho: routing logic, retry logic, transform có thể làm bằng code thuần
- Nếu code có thể trả lời → để code trả lời, không hỏi AI
