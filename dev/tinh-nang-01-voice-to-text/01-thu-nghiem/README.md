# THỬ NGHIỆM: VOICE-TO-TEXT

> Prototype + test từng sub-module độc lập, sau đó ghép nối.

---

## DANH SÁCH MODULE

| # | Module | Thư mục | Số sub |
|---|--------|---------|--------|
| 01 | Audio Recording | `mod-01-audio-recording/` | 3 |
| 02 | Soniox Integration | `mod-02-soniox-integration/` | 3 |
| 03 | Workflow Integration | `mod-03-workflow-integration/` | 3 |
| 04 | Translation | `mod-04-translation/` | 2 |
| 05 | Settings UI | `mod-05-settings-ui/` | 3 |
| 06 | Pipeline & Error | `mod-06-pipeline-error/` | 3 |

---

## THỨ TỰ TEST

| TT | Module | Sub-module | Phụ thuộc | Loại |
|----|--------|-----------|-----------|------|
| 1 | mod-01 | list-devices | — | Backend |
| 2 | mod-01 | record-wav | TT 1 | Backend |
| 3 | mod-01 | start-stop | TT 2 | Backend |
| 4 | mod-02 | websocket-connect | — | Backend |
| 5 | mod-02 | stream-audio | TT 4 | Backend |
| 6 | mod-02 | receive-transcript | TT 5 | Backend |
| 7 | mod-03 | hotkey-trigger | — | Backend |
| 8 | mod-03 | recording-indicator | TT 7 | Frontend |
| 9 | mod-03 | paste-text | — | Backend |
| 10 | mod-04 | check-target-lang | — | Backend |
| 11 | mod-04 | translate-text | TT 10, TT 6 | Backend |
| 12 | mod-05 | voice-config-struct | — | Backend |
| 13 | mod-05 | settings-tab-ui | TT 12 | Frontend |
| 14 | mod-05 | mic-list-dropdown | TT 1 | Frontend |
| 15 | mod-06 | pipeline-orchestration | TT 3,6,9,11 | Backend |
| 16 | mod-06 | error-toast | — | Frontend |
| 17 | mod-06 | overlay-cleanup | TT 8 | Frontend |

---

## PHỤ THUỘC GIỮA CÁC MODULE

```
mod-01 (Audio) ──────┐
                      ├──→ mod-06/pipeline (TT 15)
mod-02 (Soniox) ─────┤
                      │
mod-03 (Workflow) ────┤
                      │
mod-04 (Translation) ─┘

mod-01/list-devices ──→ mod-05/mic-dropdown (TT 14)
mod-02/transcript ────→ mod-04/translate-text (TT 11)
mod-03/overlay ───────→ mod-06/overlay-cleanup (TT 17)
```

---

## CÁCH ĐỌC KẾT QUẢ

- Mỗi sub-module có file `XX-ten.test.ext` (code test) + `XX-ten.KET-QUA.md` (kết quả)
- Code đã pass lưu trong `_tham-khao/` để dùng lại ở Phase 5
- Thư mục `tich-hop/` chứa test ghép module với nhau

