# 📘 TAURI V2 - CHUẨN CHÍNH THỨC

Source: https://v2.tauri.app/

---

## 1. DRAG REGION (Custom Titlebar)

### Chuẩn chính thức:

**HTML:**
```html
<div data-tauri-drag-region class="titlebar">
  <!-- Titlebar content -->
</div>
```

**Permissions (capabilities file):**
```json
{
  "permissions": [
    "core:window:default",
    "core:window:allow-start-dragging"
  ]
}
```

**Alternative - Manual drag:**
```javascript
import { getCurrentWindow } from '@tauri-apps/api/window';
const appWindow = getCurrentWindow();

document.getElementById('titlebar').addEventListener('mousedown', (e) => {
  if (e.buttons === 1) {
    appWindow.startDragging();
  }
});
```

---

## 2. EVENT SYSTEM

### Emit từ Rust → Frontend:

**Global event (tất cả windows):**
```rust
use tauri::{AppHandle, Emitter};

app.emit("event-name", payload).unwrap();
```

**Webview-specific event (1 window cụ thể):**
```rust
app.emit_to("window-label", "event-name", payload).unwrap();
```

### Listen từ Frontend:

**Global:**
```javascript
import { listen } from '@tauri-apps/api/event';
listen('event-name', (event) => {
  console.log(event.payload);
});
```

**Webview-specific:**
```javascript
import { getCurrentWebviewWindow } from '@tauri-apps/api/webviewWindow';
const webview = getCurrentWebviewWindow();
webview.listen('event-name', (event) => {
  console.log(event.payload);
});
```

---

## 3. WEBVIEW WINDOW

### Pre-created window (tauri.conf.json):

```json
{
  "app": {
    "windows": [
      {
        "label": "popup",
        "url": "popup.html",
        "visible": false,
        "decorations": false
      }
    ]
  }
}
```

**Quan trọng:**
- Window với `visible: false` vẫn được **created và load HTML/JS**
- Event listeners **đã sẵn sàng** ngay cả khi invisible
- Chỉ cần `show()` để hiển thị

### Get window và emit event:

```javascript
import { WebviewWindow } from '@tauri-apps/api/webviewWindow';

const popup = await WebviewWindow.getByLabel("popup");
await popup.emit("translation-result", data);
await popup.show();
await popup.setFocus();
```

---

## 4. PERMISSIONS (Capabilities)

File: `src-tauri/capabilities/default.json`

```json
{
  "$schema": "../gen/schemas/desktop-schema.json",
  "identifier": "default",
  "description": "Default permissions",
  "windows": ["main", "popup"],
  "permissions": [
    "core:default",
    "core:event:allow-listen",
    "core:event:allow-emit",
    "core:window:allow-start-dragging",
    "core:window:allow-show",
    "core:window:allow-hide",
    "core:window:allow-close",
    "core:window:allow-set-focus"
  ]
}
```

---

## 5. BUILD SYSTEM (Vite + Tauri)

### Vite config:

```javascript
build: {
  rollupOptions: {
    input: {
      main: resolve(__dirname, "index.html")
    }
  }
}
```

**Lưu ý:**
- Vite chỉ build `index.html` (main UI)
- Popup HTML độc lập phải copy thủ công vào `dist/`
- Static assets (JS, CSS, images) phải ở trong `public/` để được copy

### Plugin copy file:

```javascript
const copyPopupPlugin = () => ({
  name: 'copy-popup',
  closeBundle() {
    copyFileSync(
      resolve(__dirname, 'popup-simple.html'),
      resolve(__dirname, 'dist/popup-simple.html')
    );
  }
});
```

---

## 6. EXTERNAL LIBRARIES (Lucide Icons)

**Vấn đề phổ biến:**
- NPM package thường là ES Module
- Browser cần UMD/IIFE bundle

**Giải pháp:**
```html
<!-- Download UMD bundle từ CDN -->
<script src="./lucide.min.js"></script>
<!-- Source: https://unpkg.com/lucide@latest/dist/umd/lucide.min.js -->

<script>
  lucide.createIcons(); // Global object
</script>
```

---

## 7. WORKFLOW PATTERN

### Pattern 1: Emit → Wait → Show (Pre-created window)

```javascript
const popup = await WebviewWindow.getByLabel("popup");

// Step 1: Emit (listeners đã sẵn sàng)
await popup.emit("data-ready", data);

// Step 2: Wait (cho DOM update)
await new Promise(r => setTimeout(r, 50));

// Step 3: Show
await popup.show();
```

**Tại sao:**
- Window pre-created → listeners active
- Emit trước → data ready
- Show sau → UI đã render

### Pattern 2: Create → Listen → Emit (Dynamic window)

```javascript
// Step 1: Create
const popup = new WebviewWindow("popup", { url: "/popup" });

// Step 2: Wait ready
await new Promise(r => popup.once("tauri://created", r));

// Step 3: Listen
popup.listen("ready", () => {
  // Step 4: Emit
  popup.emit("data", data);
});
```

---

## ⚠️ COMMON MISTAKES (Tôi đã mắc phải)

1. ❌ Dùng ES Module thay vì UMD bundle
2. ❌ Show window trước, emit event sau (với pre-created window)
3. ❌ Dùng `-webkit-app-region: drag` thay vì `data-tauri-drag-region`
4. ❌ Thiếu permissions trong capabilities
5. ❌ Không copy static files vào dist/
6. ❌ Path tuyệt đối `/file.js` thay vì relative `./file.js`

---

## 📚 REFERENCES

- Main docs: https://v2.tauri.app/
- Window customization: https://v2.tauri.app/learn/window-customization/
- Calling frontend: https://v2.tauri.app/develop/calling-frontend/
- Event API: https://v2.tauri.app/reference/javascript/api/namespaceevent/
- Window API: https://v2.tauri.app/reference/javascript/api/namespacewindow/
