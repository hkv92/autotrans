# CONTEXT.md - cutv2 Project

## 1. Tổng quan
**cutv2** là Tauri 2.x desktop app: browser automation + workflow management.

| Layer | Technology |
|-------|------------|
| Framework | Tauri 2.x (Rust + React 19) |
| Frontend | TypeScript 5.8, Vite 7.x, TailwindCSS 3.4 |
| Canvas | @xyflow/react 12.x |
| Database | SQLite (rusqlite 0.32) |
| Scripts | Python 3.8+ subprocess |
| Browser | Camoufox (Firefox anti-detect) |

---

## 2. Project Structure

```
src-tauri/src/
├── lib.rs                   # Entry point
├── commands/                # Tauri command handlers
├── core/                    # Workflow engine
├── nodes/                   # 6 browser + 7 plugin nodes
├── matrix_edit/             # Vũ Trụ Edit domain
├── script_studio/           # Vũ Trụ Kịch Bản domain
│   ├── models.rs            # SbChannel, SbScript, SbBrainItem, SbStyleProfile, SbChannelTemplate...
│   ├── repository.rs        # SQLite CRUD (2475+ lines)
│   ├── services.rs          # run_ai_workspace(), slugify(), AI CLI runners
│   ├── workspace_manager.rs # Sync DB→files, build_*_instruction(), ensure_workspace()
│   ├── ideation_service.rs  # AI đề xuất ý tưởng
│   ├── outline_service.rs   # AI tạo dàn ý
│   ├── auto_script_service.rs # AI viết kịch bản
│   ├── review_service.rs    # AI review + chấm điểm
│   ├── metadata_service.rs  # AI tạo SEO metadata
│   ├── style_extract_service.rs # Bóc tách 27 loại brain items
│   ├── style_analyze_service.rs # Phân tích 25 yếu tố phong cách
│   ├── template_synthesis_service.rs # Tổng hợp channel template
│   ├── dedup_service.rs     # Chống trùng 3 lớp
│   ├── idle_service.rs      # Idle loop 3 tầng
│   ├── scheduler_service.rs # Auto pipeline per channel
│   ├── consolidation_service.rs # Tinh chế brain items
│   ├── auto_analyze_service.rs # Phân tích nguồn batch
│   └── ...                  # youtube_crawl, trends, news, topic_scorer
├── services/                # Business logic
└── utils/                   # Utilities (normalize.rs, app_settings.rs...)

src-tauri/scripts/           # Python subprocess scripts
├── camoufox/launcher.py     # Browser automation (JSON IPC)
├── video_crop.py            # Auto crop (YOLO + pixel analysis)
├── faster_whisper_wrapper.py # Audio→SRT
└── taxonomy/                # Taxonomy JSON data

src/
├── components/workflow/     # Workflow UI (browser/plugin forms, nodes, edges)
├── components/vu-tru-edit/  # Matrix Edit UI
├── components/vu-tru-kich-ban/ # Script Studio UI (4 tabs)
│   ├── VuTruKichBanPage.tsx # 4 tabs: Sản Xuất, Rảnh Rỗi, Kho Tài Sản, Template
│   ├── ProductionTab.tsx    # Bảng caro 6 cột pipeline
│   ├── IdleTab.tsx          # Idle loop controls + queue
│   ├── AssetsTab.tsx        # 27 loại brain items, 5 nhóm
│   ├── TemplateTab.tsx      # Channel template 25 yếu tố
│   ├── Expand*.tsx          # Expand panels (Setup, Research, Ideation, Outline, Script, Video)
│   └── ...                  # Dialogs, ModuleCell, PipelineStepper
├── lib/                     # tauri-api.ts, icons.ts, vu-tru-edit-api.ts, script-studio-api.ts
└── types/                   # TypeScript types
```

---

## 3. Build & Run

```powershell
# Kill + Build (1 lệnh, timeout=120)
Get-Process cutv2 -EA SilentlyContinue | Stop-Process -Force; cd "C:\Users\hokha\Desktop\cutV\new\src-tauri"; cargo build

# Run dev mode (hot reload frontend)
cd "C:\Users\hokha\Desktop\cutV\new"; npm run tauri dev
```

**Data locations** (`%LOCALAPPDATA%\cutv2\` hoặc `\EditTool\`):
- Database: `{app}.db`
- Profiles: `pf\`
- Logs: `logs\app.log`
- Python/FFmpeg: `python\`, `ffmpeg\` (isolated, NO fallback)

**Window**: Mặc định maximized (`"maximized": true` trong `tauri.conf.json`)

**Release**: `npm run tauri build -- -c src-tauri/tauri.release.conf.json` → `edittool.exe`

---

### Tauri API Wrappers
**⚠️ KHÔNG gọi `invoke()` trực tiếp** - Dùng wrappers từ `lib/tauri-api.ts`:
- `workflowAPI`, `profileAPI`, `settingsAPI`, `capcutAPI`, `matrixEditAPI`, `scriptStudioAPI`
- Re-exports: `listen`, `emit`, `open`, `save`, `message`, `confirm`, `openUrl`, `writeTextFile`

### Shared Constants (Single Source of Truth)
- Frontend: `plugin-constants.ts`, `browser-constants.ts`
- Backend: `utils/media_extensions.rs`
- Dialog + Panel đều import từ cùng 1 source

### Key Rules
- **Icons**: Import qua `lib/icons.ts`
- **Type Guards**: Dùng từ `types/workflow.ts` (`isBrowserNodeConfig()`, etc.)
- **Semantic Colors**: `bg-card`, `bg-muted`, `text-foreground` (KHÔNG dùng `bg-gray-*`)
- **SQLite Migration**: KHÔNG `DROP TABLE` mà không copy data trước
- **Rust**: KHÔNG `unwrap()`/`expect()` trong production, dùng `?`
- **TypeScript**: KHÔNG `: any`, dùng proper types hoặc `unknown`
- **CapCut**: CHỈ đọc/ghi `Timelines/{UUID}/draft_content.json`

---

## 5. Node Types & Workflow

### Browser Nodes (6)
`browser.launch`, `browser.click`, `browser.type`, `browser.open_url`, `browser.wait`, `browser.rotate_proxy`

### Plugin Nodes (7)
- `plugin.audio.trim_silence` - FFmpeg silence removal
- `plugin.srt.create` - Faster-Whisper transcription
- `plugin.sheets.google_sheets` - Google Sheets read/write
- `plugin.translate.translate` - SRT translation
- `plugin.capcut.create_project` - CapCut project (create/edit, split by reference, fit height, auto crop)
- `plugin.download.file` - Download via yt-dlp + gdown
- `plugin.ai.chat` - AI Chat (Auggie CLI mặc định, Gemini CLI)

### Workflow Execution
```
Frontend: handleExecute() → Backend: execute_workflow
→ WorkflowExecutor::execute() lặp nodes
→ emit NodeStarted → execute() → emit NodeCompleted/Failed
→ Frontend nhận events → cập nhật UI
```

**Cancellation**: `cancelExecution()` → `CancellationToken.cancel()` → nodes check → kill subprocess

**Plugin Standalone**: Chạy 1 node độc lập từ PluginNodePanel (nút Play), dùng `execute_plugin_node` command

---

## 6. Rust ↔ Python IPC

**Protocol 1** (one-shot): `python script.py --args` → JSON stdout
**Protocol 2** (long-running): stdin/stdout JSON IPC (camoufox)

**Rules**: Python ONLY dùng Embeddable, KHÔNG system Python. Windows: `Command::new()` PHẢI có `.creation_flags(0x08000000)`

---

## 7. Vũ Trụ Edit (Matrix Edit)

Quản lý footage từ CapCut projects: sync, crop, taxonomy tagging, AI auto-tag, matching.

**Architecture**: `VuTruEditPage.tsx` → `vu-tru-edit-api.ts` → `commands/matrix_edit.rs` → `matrix_edit/repo.rs` + `taxonomy.rs`

**Key Concepts**:
- **Raw Source**: File media gốc (video 1920x1080 hoặc ảnh)
- **Footage**: Đoạn cắt từ Raw Source (start_ms, end_ms) + crop
- **Taxonomy 2-tier**: `footage` (primary + attribute sub_types) và `script` tiers
- **Sync CapCut**: Parse `draft_content.json` → match segments (overlap ≥ 50%) → update time/crop
- **Auto Tag**: Gemini/Auggie CLI + template (auto-regenerated từ taxonomy)

**Data**: `raw_sources`, `footage`, `footage_tags`, `taxonomy_entries`, `tag_mapping`, `matching_session`, `matching_result`

---

## 8. Vũ Trụ Kịch Bản (Script Studio)

Nhà máy kịch bản YouTube tự động 100% — mọi nguyên liệu đều được dữ liệu hóa, cấu trúc hóa, AI lắp ráp.

**Architecture**: `VuTruKichBanPage.tsx` → `script-studio-api.ts` → `commands/script_studio.rs` → `script_studio/` (models, repository, services, workspace_manager)

**Workspace mode** (duy nhất): DB → sync files → AI CLI đọc workspace → result.json → parse vào DB. Chi tiết: xem `SPEC/ARCHITECTURE.md`

**4 tabs**: Sản Xuất | Rảnh Rỗi | Kho Tài Sản | Template

**3 cấp điều khiển**:
- **VIDEO**: thủ công từng video qua bảng caro 6 cột pipeline
- **KÊNH**: [▶️ Auto kênh] — auto full luồng cho 1 kênh
- **TOÀN BỘ**: [▶️ Auto tất cả] — auto cho mọi kênh active

**Pipeline 6 module**: Setup → Research → Ideation → Outline → Script → Review+Metadata

**3 nguồn dữ liệu tự động**:
- **YouTube channels nguồn**: yt-dlp crawl Top N video
- **Google Trends**: pytrends `gprop='youtube'`
- **Google News RSS**: Tin tức theo topics kênh

**Kho Tài Sản**: 27 loại brain items, 5 nhóm (Foundation, Craft, Identity, Packaging, Volatile)

**Chống trùng 3 lớp**: transcript hash → pre-filter (keyword overlap) → AI judge

**Channel Template**: 25 yếu tố phong cách (5 nhóm: Voice, Expression, Structure, Engagement, Boundaries) với confidence scores. Tích lũy từ Style Profiles per video → tổng hợp thành template kênh.

**Idle Loop 3 tầng**: Bóc Tách (27 loại + dedup) → Phân Tích Phong Cách (25 yếu tố) → Tổng Hợp Template (gộp profiles → channel template) + Tinh Chế (consolidation)

**Domain Models**: `SbChannel`, `SbBrainItem` (27 loại), `SbSource`, `SbScript`, `SbYoutubeSource`, `SbSchedulerLog`, `SbStyleProfile` (25 yếu tố), `SbChannelTemplate` (5 profile JSON groups)

**Data**: `sb_channels`, `sb_brain_items`, `sb_sources`, `sb_scripts`, `sb_youtube_sources`, `sb_crawl_history`, `sb_trend_data`, `sb_scheduler_log`, `sb_style_extractions`, `sb_style_profiles`, `sb_channel_templates`

**10 AI template stages**: nghien-cuu, boc-tach, tinh-che, y-tuong, dan-y, tao-kich-ban, review, metadata, phan-tich, tong-hop

**Template format**: File `.md` với markers `---CHỈ DẪN---` (instruction) / `---QUY TẮC---` (rules). Struct: `SsTemplate { rules, instruction }`. Auto-create từ hardcoded default khi file không tồn tại.

**3 lớp hướng dẫn AI**: AGENTS.md (chung) → Template Rules `--rules` (per stage) → Instruction File `--instruction-file` (per task)

**Template/DNA fallback**: Mỗi pipeline service load active channel template → nếu có dùng template, nếu chưa có fallback DNA kênh.

**Reset Mặc Định**: `sbResetAllTemplates()` xóa tất cả template files → lần sau mở tự tạo lại từ hardcoded defaults.

---

## 9. Dependencies

| Tool | Mục đích | Location |
|------|----------|----------|
| Python Embeddable | Camoufox, Whisper, gdown | `%LOCALAPPDATA%\cutv2\python\` |
| FFmpeg | Audio/video processing | `%LOCALAPPDATA%\cutv2\ffmpeg\` |
| Gemini CLI | AI Chat (Gemini provider) | `npm install -g @google/gemini-cli` |
| Auggie CLI | AI Chat (Auggie provider, mặc định) | `npm install -g @anthropic-ai/auggie` |
