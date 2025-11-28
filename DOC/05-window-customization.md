# Window Customization | Tauri

Tauri provides lots of options for customizing the look and feel of your app's window. You can create custom titlebars, have transparent windows, enforce size constraints, and more.

## Configuration

There are three ways to change the window configuration:

- [Through tauri.conf.json](https://v2.tauri.app/reference/config/#windowconfig)
- [Through the JavaScript API](https://v2.tauri.app/reference/javascript/api/namespacewindow/#window)
- [Through the Window in Rust](https://docs.rs/tauri/2.0.0/tauri/window/struct.Window.html)

## Creating a Custom Titlebar

A common use of these window features is creating a custom titlebar. This short tutorial will guide you through that process.

### tauri.conf.json

Set `decorations` to `false` in your `tauri.conf.json`:

```json
"tauri": {
  "windows": [
    {
      "decorations": false
    }
  ]
}
```

### Permissions

Add window permissions in capability file.

By default, all plugin commands are blocked and cannot be accessed. You must define a list of permissions in your `capabilities` configuration.

See the [Capabilities Overview](https://v2.tauri.app/security/capabilities/) for more information and the [step by step guide](https://v2.tauri.app/learn/security/using-plugin-permissions/) to use plugin permissions.

```json
{
  "$schema": "../gen/schemas/desktop-schema.json",
  "identifier": "main-capability",
  "description": "Capability for the main window",
  "windows": ["main"],
  "permissions": ["core:window:default", "core:window:allow-start-dragging"]
}
```

| Permission | Description |
| --- | --- |
| `core:window:default` | Default permissions for the plugin. Except `window:allow-start-dragging`. |
| `core:window:allow-close` | Enables the close command without any pre-configured scope. |
| `core:window:allow-minimize` | Enables the minimize command without any pre-configured scope. |
| `core:window:allow-start-dragging` | Enables the start\_dragging command without any pre-configured scope. |
| `core:window:allow-toggle-maximize` | Enables the toggle\_maximize command without any pre-configured scope. |
| `core:window:allow-internal-toggle-maximize` | Enables the internal\_toggle\_maximize command without any pre-configured scope. |

### CSS

Add this CSS sample to keep it at the top of the screen and style the buttons:

```css
.titlebar {
  height: 30px;
  background: #329ea3;
  user-select: none;
  display: grid;
  grid-template-columns: auto max-content;
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
}

.titlebar > .controls {
  display: flex;
}

.titlebar button {
  appearance: none;
  padding: 0;
  margin: 0;
  border: none;
  display: inline-flex;
  justify-content: center;
  align-items: center;
  width: 30px;
  background-color: transparent;
}

.titlebar button:hover {
  background: #5bbec3;
}
```

### HTML

Put this at the top of your `<body>` tag:

```html
<div class="titlebar">
  <div data-tauri-drag-region></div>
  <div class="controls">
    <button id="titlebar-minimize" title="minimize">
      <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
        <path fill="currentColor" d="M19 13H5v-2h14z" />
      </svg>
    </button>
    <button id="titlebar-maximize" title="maximize">
      <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
        <path fill="currentColor" d="M4 4h16v16H4zm2 4v10h12V8z" />
      </svg>
    </button>
    <button id="titlebar-close" title="close">
      <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
        <path
          fill="currentColor"
          d="M13.46 12L19 17.54V19h-1.46L12 13.46L6.46 19H5v-1.46L10.54 12L5 6.46V5h1.46L12 10.54L17.54 5H19v1.46z"
        />
      </svg>
    </button>
  </div>
</div>
```

Note that you may need to move the rest of your content down so that the titlebar doesn't cover it.

### JavaScript

Use this code snippet to make the buttons work:

```js
import { getCurrentWindow } from '@tauri-apps/api/window';

// when using `"withGlobalTauri": true`, you may use
// const { getCurrentWindow } = window.__TAURI__.window;

const appWindow = getCurrentWindow();

document
  .getElementById('titlebar-minimize')
  ?.addEventListener('click', () => appWindow.minimize());

document
  .getElementById('titlebar-maximize')
  ?.addEventListener('click', () => appWindow.toggleMaximize());

document
  .getElementById('titlebar-close')
  ?.addEventListener('click', () => appWindow.close());
```

Note that if you are using a Rust-based frontend, you can copy the code above into a `<script>` element in your `index.html` file.

### Manual Implementation of `data-tauri-drag-region`

For use cases where you customize the drag behavior, you can manually add an event listener with `window.startDragging` instead of using `data-tauri-drag-region`.

From the code in the previous section, we remove `data-tauri-drag-region` and add an `id`:

```html
<div id="titlebar" class="titlebar">
  <!-- ... -->
</div>
```

Add an event listener to the titlebar element:

```js
document.getElementById('titlebar')?.addEventListener('mousedown', (e) => {
  if (e.buttons === 1) {
    // Primary (left) button
    e.detail === 2
      ? appWindow.toggleMaximize() // Maximize on double click
      : appWindow.startDragging(); // Else start dragging
  }
});
```

## (macOS) Transparent Titlebar with Custom Window Background Color

We are going to create the main window and change its background color from the Rust side.

Remove the main window from the `tauri.conf.json` file and add `cocoa` crate to dependencies:

```toml
[target."cfg(target_os = \"macos\")".dependencies]
cocoa = "0.26"
```

Create the main window and change its background color:

```rust
use tauri::{TitleBarStyle, WebviewUrl, WebviewWindowBuilder};

pub fn run() {
  tauri::Builder::default()
    .setup(|app| {
      let win_builder =
        WebviewWindowBuilder::new(app, "main", WebviewUrl::default())
          .title("Transparent Titlebar Window")
          .inner_size(800.0, 600.0);

      // set transparent title bar only when building for macOS
      #[cfg(target_os = "macos")]
      let win_builder = win_builder.title_bar_style(TitleBarStyle::Transparent);

      let window = win_builder.build().unwrap();

      // set background color only when building for macOS
      #[cfg(target_os = "macos")]
      {
        use cocoa::appkit::{NSColor, NSWindow};
        use cocoa::base::{id, nil};

        let ns_window = window.ns_window().unwrap() as id;
        unsafe {
          let bg_color = NSColor::colorWithRed_green_blue_alpha_(
              nil,
              50.0 / 255.0,
              158.0 / 255.0,
              163.5 / 255.0,
              1.0,
          );
          ns_window.setBackgroundColor_(bg_color);
        }
      }

      Ok(())
    })
    .run(tauri::generate_context!())
    .expect("error while running tauri application");
}
```

## HTML Popup Window with Icons

When creating HTML-based popup windows in Tauri (not React-based), there are special considerations for loading icons and external JavaScript libraries.

### Problem: External JavaScript Libraries Don't Load

**Issue:** External JavaScript libraries (like Lucide Icons) loaded via `<script src="/library.js">` may not work properly in HTML popup windows due to:

1. **Asset Protocol Path Resolution:** Tauri uses a special asset protocol that requires proper configuration
2. **Content Security Policy (CSP):** May block external scripts
3. **Different Loading Context:** HTML windows have different loading behavior than the main React app

**Example of what DOESN'T work:**
```html
<script src="/lucide.min.js"></script>
<i data-lucide="copy"></i>
<script>
  lucide.createIcons(); // May fail silently
</script>
```

### Solution: Use Inline SVG Icons

The most reliable solution is to inline SVG icons directly in your HTML:

**✅ Working approach:**
```html
<button id="copy-btn">
  <svg width="14" height="14" viewBox="0 0 24 24" fill="none" 
       stroke="#4CAF50" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
    <rect x="9" y="9" width="13" height="13" rx="2" ry="2"></rect>
    <path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1"></path>
  </svg>
</button>
```

### Dynamic Icon Updates

When you need to change icons dynamically (e.g., lock/unlock state), use `innerHTML`:

```javascript
function updateLockUI() {
  if (isLocked) {
    lockBtn.innerHTML = '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="#F44336" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="11" width="18" height="11" rx="2" ry="2"></rect><path d="M7 11V7a5 5 0 0 1 10 0v4"></path></svg>';
  } else {
    lockBtn.innerHTML = '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="#FF9800" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="11" width="18" height="11" rx="2" ry="2"></rect><path d="M7 11V7a5 5 0 0 1 9.9-1"></path></svg>';
  }
}
```

### Benefits of Inline SVG

1. **No external dependencies:** No need to load 300KB+ icon libraries
2. **No CSP issues:** Inline SVG works with strict Content Security Policies
3. **Faster loading:** Icons render immediately with the HTML
4. **Full control:** Easy to customize colors, sizes, and animations
5. **No path resolution issues:** No need to configure asset protocol

### Alternative: Use Asset Protocol (if needed)

If you must load external files in HTML windows, use `convertFileSrc`:

```javascript
import { convertFileSrc } from '@tauri-apps/api/core';

// Convert local path to asset URL
const assetUrl = convertFileSrc('/path/to/resource.js');
```

**Required configuration in `tauri.conf.json`:**
```json
{
  "app": {
    "security": {
      "csp": "default-src 'self'; script-src 'self' 'unsafe-inline'",
      "assetProtocol": {
        "enable": true,
        "scope": ["**"]
      }
    }
  }
}
```

### Best Practices for HTML Popup Windows

1. **Prefer inline SVG** over external icon libraries
2. **Keep it simple:** Use vanilla JavaScript, avoid heavy frameworks
3. **Test thoroughly:** HTML windows behave differently than React components
4. **Use console.log:** Debug with browser DevTools (right-click → Inspect)
5. **CSP aware:** Avoid `eval()` and inline event handlers when possible

## HTML Popup Window - Displaying Data on Show

A common challenge when working with HTML popup windows is ensuring the popup displays the correct data immediately when shown, without flickering or showing old content.

### The Problem: Popup Shows Old Data First

**Common Issue:**
```javascript
// ❌ WRONG: This causes flickering
async function showPopupWithData(data) {
  await popup.show();           // User sees old data here!
  await wait(500);              // Arbitrary delay
  await popup.emit('update', data); // New data arrives late
}
```

**What happens:**
1. Popup becomes visible [50ms] → User sees old/empty content
2. Wait delay [550ms] → User still sees wrong content
3. Event emitted [560ms] → Content updates (flicker!)
4. **Total visible delay: 500ms+**

### Understanding HTML Window Lifecycle

**Critical insight:** HTML popup windows only initialize **ONCE**:

```javascript
// First time
popup.show()
  → HTML loads
  → <script> runs
  → Event listeners setup ✅
  → emit('popup-ready') fires once

// Second time (and all subsequent times)
popup.show()
  → Window unhides (HTML still loaded!)
  → <script> DOES NOT run again ❌
  → No 'popup-ready' event ❌
```

**Why "wait for ready" approach fails:**
```javascript
// ❌ This ONLY works the first time
await popup.show();
await waitForEvent('popup-ready'); // ← Timeouts on 2nd+ show!
await popup.emit('data', result);
```

### Solution: Emit BEFORE Show

**✅ CORRECT approach:**
```javascript
// TypeScript example (window.ts)
import { WebviewWindow } from "@tauri-apps/api/webviewWindow";

export async function openPopupWindow(data: MyData) {
  const popup = await WebviewWindow.getByLabel("popup");
  
  // 1. Hide first if already visible (clear old state)
  const isVisible = await popup.isVisible();
  if (isVisible) {
    await popup.hide();
    await new Promise(resolve => setTimeout(resolve, 50));
  }
  
  // 2. EMIT DATA FIRST (while popup is hidden!)
  await popup.emit("data-update", data);
  
  // 3. Small delay for event processing
  await new Promise(resolve => setTimeout(resolve, 50));
  
  // 4. NOW show popup (already has data!)
  await popup.show();
  await popup.setFocus();
}
```

**Popup HTML:**
```html
<script type="module">
  import { getCurrentWindow } from '@tauri-apps/api/webviewWindow';
  import { listen } from '@tauri-apps/api/event';
  
  const currentWindow = getCurrentWindow();
  const resultEl = document.getElementById('result');
  
  async function init() {
    // Setup listener ONCE (persists across show/hide)
    await listen('data-update', (event) => {
      console.log('Received data:', event.payload);
      
      // Update UI
      resultEl.textContent = event.payload.text;
      
      // Optional: Fade in animation
      document.getElementById('container').classList.add('visible');
    });
    
    // Reset on hide
    await listen('tauri://window-hide', () => {
      resultEl.textContent = '';
      document.getElementById('container').classList.remove('visible');
    });
  }
  
  // Initialize
  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
</script>

<style>
  #container {
    opacity: 0;
    transition: opacity 0.15s ease-in;
  }
  #container.visible {
    opacity: 1;
  }
</style>

<div id="container">
  <div id="result"></div>
</div>
```

### Why This Works

**Timeline:**
```
[0ms]   popup.emit('data-update')  ← Event sent to hidden window
[5ms]   Popup receives event       ← Listener processes immediately
[10ms]  Update UI, add 'visible' class
[50ms]  Event processing delay
[100ms] popup.show()                ← User sees popup WITH data!
[100-250ms] Fade-in animation completes
```

**Key advantages:**
1. ✅ **No flicker:** User never sees empty/old content
2. ✅ **No arbitrary delays:** No "wait 500ms and hope it works"
3. ✅ **No ready events:** Event listeners persist across show/hide
4. ✅ **Fast:** Total time ~100-150ms vs 500ms+
5. ✅ **Reliable:** Works every time, not just first show

### Common Mistakes to Avoid

**❌ Don't: Wait for popup-ready event every time**
```javascript
await popup.show();
await waitFor('popup-ready', 3000); // ← Only fires ONCE on init!
await popup.emit('data');
```

**❌ Don't: Use arbitrary fixed delays**
```javascript
await popup.show();
await sleep(500); // ← Too slow, still shows empty window
await popup.emit('data');
```

**❌ Don't: Try to reload HTML on every show**
```javascript
// This doesn't work - HTML persists!
await popup.show();
await popup.reload(); // ← Overkill and slow
```

**✅ Do: Emit → Wait briefly → Show**
```javascript
await popup.emit('data', payload); // Data first
await sleep(50);                   // Brief processing time
await popup.show();                // Show with data
```

### Advanced: Pre-initialize Popup

For the fastest response, create the popup at app startup:

```rust
// main.rs
use tauri::{Manager, WebviewWindowBuilder, WebviewUrl};

fn main() {
  tauri::Builder::default()
    .setup(|app| {
      // Pre-create hidden popup
      WebviewWindowBuilder::new(
        app,
        "popup",
        WebviewUrl::App("popup.html".into())
      )
      .title("Popup")
      .inner_size(400.0, 300.0)
      .visible(false) // Hidden by default
      .decorations(false)
      .build()?;
      
      Ok(())
    })
    .run(tauri::generate_context!())
    .expect("error while running tauri application");
}
```

**Benefits:**
- ✅ HTML loads once at startup
- ✅ Event listeners ready instantly
- ✅ No initialization delay on first show
- ✅ Emit → Show pattern works from first use

### Debugging Tips

**1. Check event timing:**
```javascript
// Main window
console.log('[Main] Emitting data...', Date.now());
await popup.emit('data', payload);
console.log('[Main] Data emitted', Date.now());
await popup.show();
console.log('[Main] Popup shown', Date.now());

// Popup window
await listen('data', (event) => {
  console.log('[Popup] Received data', Date.now(), event.payload);
});
```

**2. Verify listener setup:**
```javascript
async function init() {
  console.log('[Popup] Initializing...');
  await listen('data', handler);
  console.log('[Popup] Listener ready!');
}
```

**3. Test hide/show cycle:**
```javascript
// Test that data updates work on 2nd, 3rd show
await showPopup({ text: 'First' });
await popup.hide();
await showPopup({ text: 'Second' }); // Should show 'Second', not 'First'
```

### Summary

**Best practice for HTML popup data display:**
1. 📤 **Emit data** while popup is hidden
2. ⏱️ **Wait 50ms** for processing
3. 👁️ **Show popup** with data already loaded
4. ✨ **Optional fade-in** for polish

**Avoid:**
- ❌ Showing popup before data is ready
- ❌ Waiting for ready events on every show
- ❌ Using long arbitrary delays
- ❌ Trying to reinitialize HTML on show

---

© 2025 Tauri Contributors. CC-BY / MIT
