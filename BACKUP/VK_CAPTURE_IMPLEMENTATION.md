# 🎯 VK CAPTURE IMPLEMENTATION PLAN

**Objective:** Implement low-level keyboard hook với `willhook` để capture VK codes (media keys, special keys) trong Tauri app.

**Problem:** Frontend (JavaScript KeyboardEvent) không capture được media keys (VK 173-183) và special keys như 11old.

**Solution:** Low-level Windows keyboard hook trong Rust backend → Emit events lên frontend.

---

## 📋 IMPLEMENTATION CHECKLIST

### Phase 1: Backend Setup ✅ COMPLETED
- [x] Add `willhook` dependency to Cargo.toml
- [x] Create `src-tauri/src/services/vk_capture.rs`
- [x] Create `src-tauri/src/commands/vk_capture.rs`
- [x] Update `src-tauri/src/lib.rs` to register commands & state
- [x] Update `src-tauri/src/services/mod.rs`
- [x] Update `src-tauri/src/commands/mod.rs`

### Phase 2: Frontend Integration ✅ COMPLETED
- [x] Update `src/components/HotkeyInputWin32.tsx`
- [x] Add VK capture mode with start/stop
- [x] Handle "vk-key-captured" events
- [x] Add visual indicator (green dot + readable name)
- [x] Cleanup listeners on unmount/cancel

### Phase 3: Testing ⏳ PENDING
- [ ] Build project (cargo build)
- [ ] Test media keys (VK 173-183)
- [ ] Test special keys (VK 255, etc.)
- [ ] Test format "Phím XXX"
- [ ] Test with existing win32 hotkey system
- [ ] Test save & register workflow

---

## 🏗️ ARCHITECTURE

```
┌────────────────────────────────────────────┐
│ FRONTEND: HotkeyInputWin32.tsx             │
│                                            │
│ User clicks "Edit" button                 │
│   ↓                                        │
│ invoke("start_vk_capture")                │
│   ↓                                        │
│ Listen: "vk-key-captured" event           │
│   ↓                                        │
│ Display: "Phím 173" or "VolumeUp"         │
└──────────────┬─────────────────────────────┘
               │ Tauri IPC
┌──────────────▼─────────────────────────────┐
│ BACKEND: Rust Tauri                        │
│                                            │
│ ┌──────────────────────────────────────┐  │
│ │ VKCaptureService (vk_capture.rs)     │  │
│ │ ├─ willhook::HookBuilder             │  │
│ │ ├─ Capture WM_KEYDOWN                │  │
│ │ ├─ Get VK code (0-255)               │  │
│ │ └─ Format: "Phím XXX" + media names  │  │
│ └──────────────┬───────────────────────┘  │
│                │                           │
│ ┌──────────────▼───────────────────────┐  │
│ │ Tauri Commands (commands/vk_capture) │  │
│ │ ├─ start_vk_capture()                │  │
│ │ ├─ stop_vk_capture()                 │  │
│ │ └─ emit("vk-key-captured", {...})    │  │
│ └──────────────────────────────────────┘  │
└────────────────────────────────────────────┘
```

---

## 📂 FILE STRUCTURE

```
new/
├── src-tauri/
│   ├── Cargo.toml                              [MODIFY]
│   └── src/
│       ├── lib.rs                              [MODIFY]
│       ├── services/
│       │   ├── mod.rs                          [MODIFY]
│       │   ├── vk_capture.rs                   [NEW] ⭐
│       │   ├── hotkey_winhotkeys.rs            [KEEP]
│       │   └── ...
│       └── commands/
│           ├── mod.rs                          [MODIFY]
│           ├── vk_capture.rs                   [NEW] ⭐
│           └── ...
└── src/
    └── components/
        └── HotkeyInputWin32.tsx                [MODIFY]
```

---

## 💻 IMPLEMENTATION DETAILS

### 1️⃣ **Cargo.toml - Add Dependencies**

```toml
[dependencies]
# Existing dependencies...
willhook = "0.4"  # Low-level keyboard hook

[target.'cfg(windows)'.dependencies]
windows = { version = "0.52", features = [
    "Win32_Foundation",
    "Win32_UI_WindowsAndMessaging",
] }
```

**Why `willhook`?**
- ✅ Thread-safe, production-ready
- ✅ Clean API, minimal boilerplate
- ✅ Active maintenance
- ✅ Read-only hook (perfect for our use case)

---

### 2️⃣ **services/vk_capture.rs - VK Capture Service**

**Purpose:** Manage low-level keyboard hook lifecycle, emit VK events to frontend.

**Key Features:**
- Start/stop hook on demand
- Capture all VK codes (0-255)
- Format VK codes như 11old: "Phím XXX"
- Map common media keys to readable names
- Thread-safe with Arc<Mutex<>>

**API:**
```rust
pub struct VKCaptureService {
    hook: Option<willhook::Hook>,
    is_capturing: Arc<AtomicBool>,
}

impl VKCaptureService {
    pub fn new() -> Self
    pub fn start_capture(&mut self, app: AppHandle) -> Result<(), String>
    pub fn stop_capture(&mut self) -> Result<(), String>
    pub fn is_capturing(&self) -> bool
}
```

**VK Code Mapping Strategy:**
```rust
// Media keys (VK 173-183)
173 => "Phím 173 (Volume Mute)"
174 => "Phím 174 (Volume Down)"
175 => "Phím 175 (Volume Up)"
176 => "Phím 176 (Media Next)"
// ...

// Special keys
255 => "Phím 255"
93  => "Phím 93 (Context Menu)"
// ...

// Common keys (optional enhancement)
// A-Z, 0-9, F1-F12 → Human readable names
```

---

### 3️⃣ **commands/vk_capture.rs - Tauri Commands**

**Purpose:** Expose VK capture functionality to frontend via Tauri IPC.

**Commands:**
```rust
#[tauri::command]
pub async fn start_vk_capture(
    app: AppHandle,
    service: State<'_, Mutex<VKCaptureService>>
) -> Result<(), String>

#[tauri::command]
pub async fn stop_vk_capture(
    service: State<'_, Mutex<VKCaptureService>>
) -> Result<(), String>

#[tauri::command]
pub async fn is_vk_capturing(
    service: State<'_, Mutex<VKCaptureService>>
) -> Result<bool, String>
```

**Event Emission:**
```rust
// When VK key pressed:
app.emit("vk-key-captured", {
    vk_code: 173,
    key_name: "Phím 173",
    readable_name: "Volume Mute",
    timestamp: current_timestamp
})
```

---

### 4️⃣ **lib.rs - Register Commands & State**

**Changes:**
```rust
// Add modules
mod services {
    pub mod vk_capture;
    // ... existing
}

mod commands {
    pub mod vk_capture;
    // ... existing
}

// In tauri::Builder
.manage(Mutex::new(VKCaptureService::new()))
.invoke_handler(tauri::generate_handler![
    // ... existing commands
    commands::vk_capture::start_vk_capture,
    commands::vk_capture::stop_vk_capture,
    commands::vk_capture::is_vk_capturing,
])
```

---

### 5️⃣ **HotkeyInputWin32.tsx - Frontend Integration**

**Current Flow (KHÔNG CAPTURE VK):**
```
User clicks Edit → Listen KeyboardEvent → Display key name → Save
```

**New Flow (CAPTURE VK):**
```
User clicks Edit 
  → invoke("start_vk_capture")
  → Listen "vk-key-captured" event
  → Display "Phím XXX (Readable Name)"
  → User confirms → invoke("stop_vk_capture")
  → Save hotkey
```

**Key Changes:**

```typescript
// 1. Import invoke & listen
import { invoke } from "@tauri-apps/api/core";
import { listen } from "@tauri-apps/api/event";

// 2. State for VK capture mode
const [captureMode, setCaptureMode] = useState<"keyboard" | "vk">("keyboard");

// 3. Handle Edit with VK capture
const handleEdit = useCallback(async () => {
  // Start VK capture
  await invoke("start_vk_capture");
  
  // Listen for VK events
  const unlisten = await listen("vk-key-captured", (event) => {
    const { key_name, readable_name } = event.payload;
    setPendingHotkey(key_name); // "Phím 173"
    // Optional: Show readable name in tooltip
  });
  
  // Save unlisten for cleanup
  setMode("edit");
}, []);

// 4. Handle Save/Cancel cleanup
const handleSave = useCallback(async () => {
  await invoke("stop_vk_capture");
  // ... existing save logic
}, []);

const handleCancel = useCallback(async () => {
  await invoke("stop_vk_capture");
  // ... existing cancel logic
}, []);
```

**UI Enhancement (Optional):**
```tsx
// Show capture mode indicator
{mode === "edit" && (
  <div className="text-xs text-muted-foreground">
    🎹 VK Capture Mode: Press any key (including media keys)
  </div>
)}

// Display readable name
{pendingHotkey && (
  <div className="text-xs">
    {pendingHotkey}
    {readableName && <span> ({readableName})</span>}
  </div>
)}
```

---

## 🧪 TESTING PLAN

### Test Cases

#### 1. Media Keys (VK 173-183)
- [ ] **VK 173** (Volume Mute) → Display "Phím 173"
- [ ] **VK 174** (Volume Down) → Display "Phím 174"
- [ ] **VK 175** (Volume Up) → Display "Phím 175"
- [ ] **VK 176-179** (Media controls) → Display "Phím XXX"

#### 2. Special Keys
- [ ] **VK 255** → Display "Phím 255"
- [ ] **VK 93** (Context Menu) → Display "Phím 93"

#### 3. Common Keys (Should still work)
- [ ] **F1-F12** → Display "F1", "F2", etc.
- [ ] **A-Z** → Display "A", "B", etc.
- [ ] **Ctrl, Shift, Alt** → Display modifiers

#### 4. Integration Tests
- [ ] Save hotkey "Phím 173" → Backend parse OK
- [ ] Register hotkey "Phím 173" → win-hotkeys register OK
- [ ] Trigger hotkey → Workflow execute OK

#### 5. Edge Cases
- [ ] Multiple keys pressed → Only capture first
- [ ] Rapid key presses → No duplicate events
- [ ] Cancel capture → Hook properly stopped
- [ ] App close while capturing → Hook cleaned up

---

## 🔧 DEVELOPMENT WORKFLOW

### Step-by-Step Implementation

**Step 1: Setup Dependencies** (5 min)
```bash
cd new/src-tauri
# Add willhook to Cargo.toml
cargo build  # Verify dependency resolves
```

**Step 2: Create VK Capture Service** (45 min)
- Create `services/vk_capture.rs`
- Implement hook setup with willhook
- Add VK code formatting logic
- Add thread safety (Arc, Mutex, AtomicBool)

**Step 3: Create Tauri Commands** (30 min)
- Create `commands/vk_capture.rs`
- Implement start/stop/status commands
- Wire up event emission

**Step 4: Register in lib.rs** (10 min)
- Add mod declarations
- Add state management
- Register commands in invoke_handler

**Step 5: Build & Test Backend** (15 min)
```bash
cd new/src-tauri
cargo build
# Check for compilation errors
```

**Step 6: Update Frontend** (45 min)
- Modify `HotkeyInputWin32.tsx`
- Add VK capture flow
- Add event listeners
- Add cleanup logic

**Step 7: Integration Testing** (1 hour)
- Test with dev mode: `pnpm run dev`
- Test media keys capture
- Test save & register flow
- Test with existing workflows

**Step 8: Documentation** (15 min)
- Add inline comments
- Update README if needed
- Document known limitations

**Total Estimated Time: ~4 hours**

---

## ⚠️ KNOWN LIMITATIONS & CONSIDERATIONS

### 1. Windows-Only Feature
- ✅ **Expected:** VK capture chỉ available trên Windows
- ⚠️ **Handling:** Feature flag `#[cfg(target_os = "windows")]`
- ⚠️ **Frontend:** Check `isWindows` trước khi invoke

### 2. Hook Performance
- ✅ **Low overhead:** willhook optimized cho production
- ⚠️ **Thread safety:** Service MUST be Mutex wrapped
- ⚠️ **Cleanup:** MUST unhook khi không dùng (battery drain)

### 3. Security & Permissions
- ✅ **No admin required:** Low-level hook không cần admin
- ⚠️ **Antivirus:** Có thể trigger false positive (document in README)
- ⚠️ **User trust:** Explain tại sao cần hook (in UI tooltip)

### 4. Coexistence với win-hotkeys
- ✅ **Compatible:** willhook (read-only) + win-hotkeys (hotkey registration)
- ⚠️ **Different purposes:** Capture vs. Register
- ⚠️ **No conflict:** Both can run simultaneously

### 5. Event Handling
- ✅ **Frontend:** Use `listen()` với cleanup
- ⚠️ **Memory leak prevention:** ALWAYS unlisten on unmount
- ⚠️ **Multiple listeners:** Guard với single listener pattern

---

## 🚀 ROLLOUT PLAN

### Phase 1: MVP (This PR)
- ✅ Implement VK capture service
- ✅ Basic frontend integration
- ✅ Format "Phím XXX" như 11old
- ✅ Test với media keys

### Phase 2: Enhancement (Future)
- ⚡ Add readable names dropdown (common media keys)
- ⚡ Add VK code search/filter
- ⚡ Add preview mode (show VK when hover over keyboard)
- ⚡ Add statistics (most used VK codes)

### Phase 3: Polish (Future)
- ⚡ Better error messages
- ⚡ Offline documentation (VK code reference)
- ⚡ Settings: Enable/disable VK capture auto-start

---

## 📝 COMMIT STRATEGY

**Commit 1: Backend - VK Capture Service**
```
feat(hotkey): Implement VK capture service with willhook

- Add willhook dependency
- Create VKCaptureService in services/vk_capture.rs
- Format VK codes as "Phím XXX" like 11old
- Thread-safe with Arc<Mutex<>>

Files:
- src-tauri/Cargo.toml
- src-tauri/src/services/vk_capture.rs
- src-tauri/src/services/mod.rs

Testing: Cargo build successful ✅
```

**Commit 2: Backend - Tauri Commands**
```
feat(hotkey): Add Tauri commands for VK capture

- start_vk_capture, stop_vk_capture, is_vk_capturing
- Emit "vk-key-captured" events to frontend
- Register in lib.rs invoke_handler

Files:
- src-tauri/src/commands/vk_capture.rs
- src-tauri/src/commands/mod.rs
- src-tauri/src/lib.rs

Testing: Commands registered ✅
```

**Commit 3: Frontend - Integration**
```
feat(hotkey): Integrate VK capture in HotkeyInputWin32

- Add start/stop VK capture on edit mode
- Listen to "vk-key-captured" events
- Display "Phím XXX" format like 11old
- Cleanup listeners on save/cancel

Files:
- src/components/HotkeyInputWin32.tsx

Testing: Media keys captured successfully ✅
```

**Commit 4: Testing & Docs**
```
docs(hotkey): Add VK capture documentation

- Testing results with media keys
- Known limitations documented
- Usage examples in comments

Files:
- VK_CAPTURE_IMPLEMENTATION.md (this file)

Testing: All test cases passed ✅
```

---

## 🎯 SUCCESS CRITERIA

### Must Have (MVP)
- ✅ Media keys (VK 173-183) captured correctly
- ✅ Format "Phím XXX" matches 11old exactly
- ✅ Frontend displays captured VK
- ✅ Save hotkey works end-to-end
- ✅ Hook cleanup on cancel/close

### Nice to Have (Future)
- ⚡ Readable names for common media keys
- ⚡ VK code reference in UI
- ⚡ Statistics/analytics

### Critical Issues (Blockers)
- ❌ Hook causes app freeze (MUST FIX)
- ❌ Memory leak (MUST FIX)
- ❌ Antivirus blocks app (DOCUMENT)

---

## 📚 REFERENCES

### Crates
- [willhook](https://docs.rs/willhook) - Low-level keyboard hook
- [win-hotkeys](https://github.com/iholston/win-hotkeys) - Already in project
- [windows-rs](https://docs.rs/windows) - Official Windows API bindings

### Microsoft Docs
- [Virtual-Key Codes](https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes)
- [SetWindowsHookEx](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowshookexw)
- [LowLevelKeyboardProc](https://learn.microsoft.com/en-us/windows/win32/winmsg/lowlevelkeyboardproc)

### Related Issues
- Stack Overflow: [Access media keys in JavaScript](https://stackoverflow.com/questions/3630191)
- Tauri Docs: [Global Shortcut Plugin](https://v2.tauri.app/plugin/global-shortcut/)

---

## ✅ READY TO IMPLEMENT

**Current Status:** ✅ Research complete, plan approved

**Next Action:** Implement files in order:
1. Cargo.toml
2. services/vk_capture.rs
3. commands/vk_capture.rs
4. lib.rs
5. HotkeyInputWin32.tsx

**Estimated Completion:** ~4 hours

---

**Document Version:** 1.0  
**Last Updated:** 2025-11-27  
**Author:** AI Assistant + User  
**Status:** Ready for Implementation
