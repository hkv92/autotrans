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

