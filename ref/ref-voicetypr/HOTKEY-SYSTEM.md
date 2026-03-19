# VoiceTypr - Hệ Thống Phím Tắt (Hotkey System)

## 🔑 Công nghệ sử dụng

VoiceTypr sử dụng **Tauri Plugin Global Shortcut** để tạo phím tắt toàn hệ thống.

### Dependencies chính:
```toml
# Cargo.toml (Rust backend)
tauri-plugin-global-shortcut = "2"

# package.json (Frontend)
"@tauri-apps/plugin-global-shortcut": "^2.3.0"
```

---

## 🏗️ Kiến trúc hệ thống

```
┌─────────────────────────────────────────────────────────────┐
│                    User Interface (React)                    │
│  - HotkeyInput Component: Capture keyboard input             │
│  - Settings Tab: Configure hotkeys                           │
│  - Onboarding: First-time setup                              │
└─────────────────┬───────────────────────────────────────────┘
                  │ Tauri invoke()
                  ↓
┌─────────────────────────────────────────────────────────────┐
│               Rust Backend (src-tauri)                       │
│  ┌──────────────────────────────────────────────────────┐   │
│  │  commands/settings.rs                                │   │
│  │  - set_global_shortcut() - Register hotkey          │   │
│  │  - Validate & normalize key combination             │   │
│  │  - Handle errors & conflicts                         │   │
│  └──────────────┬───────────────────────────────────────┘   │
│                 │                                            │
│                 ↓                                            │
│  ┌──────────────────────────────────────────────────────┐   │
│  │  Tauri Plugin Global Shortcut                        │   │
│  │  - Register shortcut with OS                         │   │
│  │  - Listen for hotkey events                          │   │
│  │  - Handle conflicts & errors                         │   │
│  └──────────────┬───────────────────────────────────────┘   │
└─────────────────┼───────────────────────────────────────────┘
                  │
                  ↓
┌─────────────────────────────────────────────────────────────┐
│              Operating System Hotkey API                     │
│  - Windows: RegisterHotKey()                                 │
│  - macOS: Carbon API / EventKit                              │
│  - Linux: X11 / Wayland                                      │
└─────────────────────────────────────────────────────────────┘
```

---

## 📝 Flow đăng ký phím tắt

### 1. Frontend - User Input (HotkeyInput.tsx)
```typescript
// components/HotkeyInput.tsx
export const HotkeyInput = ({ value, onChange }) => {
  const [pendingHotkey, setPendingHotkey] = useState("");
  
  // Listen keyboard events
  const handleKeyDown = (e: React.KeyboardEvent) => {
    e.preventDefault();
    
    // Capture modifiers + key
    const keys = [];
    if (e.metaKey) keys.push("Command");
    if (e.ctrlKey) keys.push("Control");
    if (e.shiftKey) keys.push("Shift");
    if (e.altKey) keys.push("Alt");
    
    // Add main key (not modifier)
    if (e.key !== "Meta" && e.key !== "Control" && ...) {
      keys.push(e.key);
    }
    
    const shortcut = keys.join("+");
    
    // Validate shortcut
    const validation = validateKeyCombo(shortcut);
    if (validation.valid) {
      setPendingHotkey(shortcut);
    }
  };
  
  const handleSave = async () => {
    // Send to Rust backend
    await invoke("set_global_shortcut", { 
      shortcut: pendingHotkey 
    });
    onChange(pendingHotkey);
  };
};
```

### 2. Normalization (lib/keyboard-normalizer.ts)
```typescript
// Normalize cross-platform shortcuts
export function normalizeShortcutKeys(shortcut: string): string {
  let normalized = shortcut;
  
  // Windows/Linux: Ctrl → CommandOrControl
  // macOS: Cmd → CommandOrControl
  normalized = normalized
    .replace(/\b(Ctrl|Control)\b/gi, "CommandOrControl")
    .replace(/\b(Cmd|Command)\b/gi, "CommandOrControl");
  
  // Standardize modifier order: CommandOrControl+Shift+Alt+Key
  const parts = normalized.split("+");
  const modifiers = [];
  let mainKey = null;
  
  for (const part of parts) {
    if (isModifier(part)) {
      modifiers.push(part);
    } else {
      mainKey = part;
    }
  }
  
  // Order: CommandOrControl → Shift → Alt → Key
  return [...modifiers.sort(), mainKey].join("+");
}
```

### 3. Validation (lib/keyboard-normalizer.ts)
```typescript
export function validateKeyCombo(shortcut: string) {
  // Rule 1: Must have at least 1 modifier
  const hasModifier = /CommandOrControl|Shift|Alt/i.test(shortcut);
  if (!hasModifier) {
    return { 
      valid: false, 
      error: "Must include at least one modifier key" 
    };
  }
  
  // Rule 2: Must have at least 1 non-modifier key
  const parts = shortcut.split("+");
  const hasMainKey = parts.some(p => !isModifier(p));
  if (!hasMainKey) {
    return { 
      valid: false, 
      error: "Must include at least one non-modifier key" 
    };
  }
  
  // Rule 3: Check for system conflicts
  const conflict = checkForSystemConflict(shortcut);
  if (conflict && conflict.severity === "error") {
    return { 
      valid: false, 
      error: conflict.description 
    };
  }
  
  return { valid: true };
}
```

### 4. System Conflict Detection (lib/hotkey-conflicts.ts)
```typescript
// Known system hotkeys that may conflict
const SYSTEM_HOTKEYS = {
  windows: [
    { hotkey: 'Win+Space', description: 'Language switcher', severity: 'error' },
    { hotkey: 'Win+Tab', description: 'Task View', severity: 'error' },
    { hotkey: 'Alt+Tab', description: 'App Switcher', severity: 'error' },
    { hotkey: 'Ctrl+Alt+Delete', severity: 'error' },
  ],
  macos: [
    { hotkey: 'CommandOrControl+Space', description: 'Spotlight', severity: 'error' },
    { hotkey: 'CommandOrControl+Tab', description: 'App Switcher', severity: 'error' },
    { hotkey: 'Control+CommandOrControl+Space', description: 'Emoji Picker', severity: 'warning' },
  ]
};

export function checkForSystemConflict(hotkey: string) {
  const platform = detectPlatform();
  const conflicts = SYSTEM_HOTKEYS[platform];
  
  return conflicts.find(c => 
    c.hotkey.toLowerCase() === hotkey.toLowerCase()
  );
}
```

### 5. Backend Registration (src-tauri/src/commands/settings.rs)
```rust
use tauri_plugin_global_shortcut::{GlobalShortcutExt, Shortcut};

#[tauri::command]
pub async fn set_global_shortcut(
    app: AppHandle, 
    shortcut: String
) -> Result<(), String> {
    log::info!("Updating global shortcut to: {}", shortcut);
    
    // 1. Validate format
    if shortcut.is_empty() || shortcut.len() > 100 {
        return Err("Invalid shortcut format".to_string());
    }
    
    // 2. Validate key combination
    if let Err(e) = validate_key_combination(&shortcut) {
        return Err(format!("Invalid key combination: {}", e));
    }
    
    // 3. Normalize keys
    let normalized = normalize_shortcut_keys(&shortcut);
    log::debug!("Normalized: {} -> {}", shortcut, normalized);
    
    // 4. Parse to Shortcut struct
    let new_shortcut: Shortcut = normalized
        .parse()
        .map_err(|e| "Invalid shortcut format".to_string())?;
    
    // 5. Unregister old shortcut
    let shortcuts = app.global_shortcut();
    let app_state = app.state::<AppState>();
    
    if let Some(old) = app_state.recording_shortcut.lock()?.clone() {
        log::debug!("Unregistering old: {:?}", old);
        let _ = shortcuts.unregister(old);
    }
    
    // 6. Register new shortcut with OS
    match shortcuts.register(new_shortcut.clone()) {
        Ok(_) => {
            log::info!("Successfully registered: {}", normalized);
            
            // Update state
            *app_state.recording_shortcut.lock()? = Some(new_shortcut);
            
            // Save to store
            let store = app.store("settings")?;
            store.set("hotkey", json!(shortcut));
            store.save()?;
            
            Ok(())
        }
        Err(e) => {
            log::error!("Failed to register: {}", e);
            
            // Provide helpful error based on error type
            let error_msg = if e.to_string().contains("already registered") {
                "Hotkey is already in use by another application"
            } else {
                "Failed to register hotkey"
            };
            
            Err(error_msg.to_string())
        }
    }
}
```

---

## 🎯 Features đặc biệt

### 1. **Cross-platform normalization**
```rust
// lib.rs - During app setup
fn normalize_shortcut_keys(shortcut: &str) -> String {
    // Convert platform-specific keys to universal format
    shortcut
        .replace("Ctrl", "CommandOrControl")
        .replace("Cmd", "CommandOrControl")
        .replace("Meta", "CommandOrControl")
        // Windows: Ctrl → CommandOrControl
        // macOS: Cmd → CommandOrControl
        // Result works on both platforms!
}
```

### 2. **Push-to-Talk (PTT) Mode**
```rust
// Support 2 recording modes
pub enum RecordingMode {
    Toggle,      // Press once to start, press again to stop
    PushToTalk,  // Hold key to record, release to stop
}

// Can use different hotkey for PTT
pub struct Settings {
    pub hotkey: String,              // Main toggle hotkey
    pub recording_mode: String,       // "toggle" or "push_to_talk"
    pub use_different_ptt_key: bool,  // Use separate PTT key?
    pub ptt_hotkey: Option<String>,   // PTT-specific hotkey
}
```

### 3. **ESC to Cancel Recording**
```rust
// audio.rs - Temporary hotkey during recording
pub async fn start_recording_internal(app: &AppHandle) {
    // Register ESC shortcut during recording only
    let escape_shortcut = "Escape".parse::<Shortcut>()?;
    
    match app.global_shortcut().register(escape_shortcut.clone()) {
        Ok(_) => log::info!("ESC shortcut registered"),
        Err(e) => log::warn!("Failed to register ESC: {}", e)
    }
    
    // Store ESC shortcut to unregister later
    *app_state.escape_shortcut.lock()? = Some(escape_shortcut);
}

pub async fn stop_recording_internal(app: &AppHandle) {
    // Unregister ESC when recording stops
    if let Some(escape) = app_state.escape_shortcut.lock()?.take() {
        let _ = app.global_shortcut().unregister(escape);
        log::info!("ESC shortcut unregistered");
    }
}
```

### 4. **Conflict Detection UI**
```tsx
// HotkeyInput.tsx - Show warning for potential conflicts
const conflict = checkForSystemConflict(pendingHotkey);

if (conflict) {
  return (
    <Alert variant={conflict.severity === 'error' ? 'destructive' : 'warning'}>
      <AlertTriangle className="h-4 w-4" />
      <AlertTitle>Hotkey Conflict</AlertTitle>
      <AlertDescription>
        {conflict.description}
        {conflict.severity === 'error' && ' This hotkey is reserved by the system.'}
        {conflict.severity === 'warning' && ' This may not work reliably.'}
      </AlertDescription>
    </Alert>
  );
}
```

---

## 🔧 Cách Tauri Plugin Global Shortcut hoạt động

### Windows
```rust
// Uses Win32 API
RegisterHotKey(
    hwnd,           // Window handle
    id,             // Hotkey ID
    modifiers,      // MOD_CONTROL | MOD_SHIFT | MOD_ALT
    virtual_key     // VK_SPACE, VK_F1, etc.
)

// Listen for WM_HOTKEY messages
```

### macOS
```rust
// Uses Carbon API / EventKit
RegisterEventHotKey(
    key_code,       // kVK_Space
    modifiers,      // cmdKey | shiftKey
    hotkey_id,
    event_target,
    options
)

// Install Carbon event handler
```

### Linux
```rust
// Uses X11 or Wayland
XGrabKey(
    display,
    keycode,
    modifiers,      // ControlMask | ShiftMask
    window,
    owner_events,
    pointer_mode,
    keyboard_mode
)

// Listen for KeyPress events
```

---

## 📊 State Management

```rust
// lib.rs - Global app state
pub struct AppState {
    // Main recording hotkey (user-configured)
    pub recording_shortcut: Arc<Mutex<Option<Shortcut>>>,
    
    // Push-to-talk hotkey (optional, different from recording_shortcut)
    pub ptt_shortcut: Arc<Mutex<Option<Shortcut>>>,
    
    // ESC to cancel (temporary, only during recording)
    pub escape_shortcut: Arc<Mutex<Option<Shortcut>>>,
    
    // Current recording mode
    pub recording_mode: Arc<Mutex<RecordingMode>>,
}
```

---

## 🎨 UI Components

### HotkeyInput Component
```tsx
<HotkeyInput 
  value="CommandOrControl+Shift+Space"
  onChange={(hotkey) => {
    // Validate and save
    await invoke("set_global_shortcut", { shortcut: hotkey });
  }}
  placeholder="Press keys to set hotkey"
  label="Recording Hotkey"
/>
```

**Features:**
- ✅ Real-time keyboard capture
- ✅ Visual key display (⌘⇧Space on Mac, Ctrl+Shift+Space on Windows)
- ✅ Validation with error messages
- ✅ Conflict detection warnings
- ✅ Edit/Save/Cancel controls

---

## 🔍 Error Handling

```rust
// Detailed error messages based on failure type
match shortcuts.register(new_shortcut) {
    Ok(_) => {
        // Success - hotkey is functional
    }
    Err(e) => {
        let error_lower = e.to_string().to_lowercase();
        
        if error_lower.contains("already registered") {
            return Err("Hotkey is already in use by another application. 
                       Please choose a different combination.");
        }
        
        if error_lower.contains("invalid") {
            return Err("Invalid hotkey combination. 
                       Please use a valid key combination.");
        }
        
        return Err(format!("Failed to register hotkey: {}", e));
    }
}
```

---

## 💡 Tổng kết

VoiceTypr sử dụng **Tauri Plugin Global Shortcut** để:

1. ✅ **Cross-platform**: Một API cho Windows, macOS, Linux
2. ✅ **OS-level hooks**: Phím tắt hoạt động toàn hệ thống
3. ✅ **Validation**: Kiểm tra conflicts và invalid combinations
4. ✅ **Normalization**: Chuyển đổi giữa Ctrl/Cmd → CommandOrControl
5. ✅ **Multiple modes**: Toggle và Push-to-Talk
6. ✅ **Dynamic registration**: Thay đổi hotkey runtime không cần restart
7. ✅ **Temporary shortcuts**: ESC chỉ active khi đang recording

**Plugin xử lý tất cả low-level OS APIs** → Developer chỉ cần gọi:
```rust
app.global_shortcut().register(shortcut)
```

Rất đơn giản và powerful! 🚀
