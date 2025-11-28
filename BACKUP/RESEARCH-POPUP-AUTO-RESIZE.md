# Research: Popup Auto-Resize theo Content Height

**Date:** 2025-11-28  
**Status:** Research Complete → Ready for Implementation

---

## 📊 Research Summary

### **Vấn đề:**
Popup window hiện tại có fixed height (400px), không tự động điều chỉnh theo nội dung bên trong.

**Yêu cầu:**
- Popup tự động mở rộng height khi có nhiều text
- Popup thu nhỏ khi có ít text
- Smooth transition, không flicker

---

## 🔍 Key Findings từ Research

### **1. Tauri KHÔNG có built-in API**

Từ [GitHub Issue #12420](https://github.com/tauri-apps/tauri/issues/12420):
> "there are no apis for this" - FabianLars (Tauri maintainer)

**Lý do:**
- WebView2 (Windows), WKWebView (macOS) không expose content size API
- Phải tự implement bằng JavaScript + ResizeObserver

---

### **2. Common Solution Pattern**

**Best practice từ successful projects:**

```javascript
// 1. Use ResizeObserver to monitor content changes
const observer = new ResizeObserver(() => {
  resizeWindow();
});

// 2. Calculate content size
function resizeWindow() {
  const rect = container.getBoundingClientRect();
  const factor = window.devicePixelRatio; // Important!
  const width = Math.ceil(rect.width * factor);
  const height = Math.ceil(rect.height * factor);
  
  // 3. Account for decorations
  const topPadding = isDecorated && isMacOS ? 55 : 0;
  
  // 4. Set window size
  window.setSize(new PhysicalSize(width, height + topPadding));
}
```

**Source:** Svelte AutoSize component từ GitHub Issue #12420

---

### **3. Critical Considerations**

#### **A. Device Pixel Ratio (DPI Scaling)**
```javascript
// ❌ WRONG: Sẽ sai trên high-DPI screens
const height = container.scrollHeight;

// ✅ CORRECT: Phải nhân với devicePixelRatio
const height = container.scrollHeight * window.devicePixelRatio;
```

#### **B. Platform Decorations**
```javascript
// macOS with decorations: +55px titlebar
// Windows/Linux: depends on theme
const decorationHeight = await window.isDecorated() ? 
  (isMacOS ? 55 : 0) : 0;
```

#### **C. Timing Issues**
```javascript
// Content chưa render xong → wrong size
// Solution: Wait for content to load
await tick(); // Svelte
// or
await new Promise(resolve => setTimeout(resolve, 0)); // Next tick
```

---

## 🎯 Recommended Solution for Our Project

### **Architecture:**

```
HTML Popup
  ↓
ResizeObserver monitors textarea content
  ↓
Calculate: scrollHeight * devicePixelRatio
  ↓
Add padding + decorations
  ↓
window.setSize(PhysicalSize)
  ↓
window.center() (optional)
```

---

## 💡 Implementation Plan

### **Phase 1: Basic Auto-Resize** ✅

```html
<script type="module">
  import { getCurrentWindow, PhysicalSize } from '@tauri-apps/api/webviewWindow';
  
  const currentWindow = getCurrentWindow();
  const resultEl = document.getElementById('result-text');
  const container = document.getElementById('container');
  
  async function resizeToContent() {
    // Wait for DOM to stabilize
    await new Promise(resolve => setTimeout(resolve, 0));
    
    // Get content height
    const contentHeight = container.scrollHeight;
    const contentWidth = container.scrollWidth;
    
    // Account for DPI
    const factor = window.devicePixelRatio;
    const width = Math.ceil(contentWidth * factor);
    const height = Math.ceil(contentHeight * factor);
    
    // Set constraints
    const minHeight = 200 * factor;
    const maxHeight = 600 * factor;
    const finalHeight = Math.max(minHeight, Math.min(height, maxHeight));
    
    // Update window size
    await currentWindow.setSize(new PhysicalSize(width, finalHeight));
  }
  
  // Watch for content changes
  const observer = new ResizeObserver(() => {
    resizeToContent();
  });
  
  observer.observe(container);
</script>
```

### **Phase 2: Platform-Specific Decorations** 🔄

```javascript
import { type as getOSType } from '@tauri-apps/plugin-os';

async function getDecorationHeight() {
  const isDecorated = await currentWindow.isDecorated();
  if (!isDecorated) return 0;
  
  const osType = await getOSType();
  return osType === 'macos' ? 55 : 0;
}
```

### **Phase 3: Smooth Transitions** ⏳

```css
/* Prevent visual glitches during resize */
#container {
  transition: none; /* Disable during resize */
}

/* Re-enable after resize complete */
```

---

## ⚠️ Known Issues & Limitations

### **1. Not Real-Time on Some Platforms**

**From GitHub Issue #12420:**
> "Only on some occasions (after .msi update on windows) my resize method does not work."

**Workaround:**
- Add retry logic
- Fallback to fixed size after timeout

### **2. Flicker on Windows**

**Problem:** Window briefly shows old size before resizing

**Solution:**
- Emit data → Wait for resize → Show window
- Or use opacity transition during resize

### **3. ResizeObserver Performance**

**Problem:** Can fire too frequently with lots of content changes

**Solution:**
- Debounce resize calls
```javascript
let resizeTimeout;
observer = new ResizeObserver(() => {
  clearTimeout(resizeTimeout);
  resizeTimeout = setTimeout(resizeWindow, 100);
});
```

---

## 📚 References

### **Official Documentation:**
1. [Tauri Window Customization](https://v2.tauri.app/learn/window-customization/)
2. [Tauri Window API](https://v2.tauri.app/reference/javascript/api/namespacewindow/)
3. [MDN ResizeObserver](https://developer.mozilla.org/en-US/docs/Web/API/ResizeObserver)

### **Community Resources:**
1. [GitHub Issue #12420 - Dynamic Resize](https://github.com/tauri-apps/tauri/issues/12420)
2. [GitHub Discussion #6274 - Auto Fit](https://github.com/tauri-apps/tauri/discussions/6274)
3. [YouTube: Tauri Window Resize Tutorial](https://www.youtube.com/watch?v=WSgmnXOyJtQ)

### **Successful Projects Using Auto-Resize:**
1. **Motion Minute** (Svelte) - AutoSize component with ResizeObserver
2. **Various React projects** - useEffect + ResizeObserver pattern

---

## 🎬 Next Steps

### **Immediate Actions:**
1. ✅ Research complete
2. 🔄 Implement basic ResizeObserver
3. ⏳ Test with various content sizes
4. ⏳ Add min/max height constraints
5. ⏳ Test cross-platform (Windows/macOS)
6. ⏳ Add debouncing for performance

### **Code Changes Needed:**
- `new/public/popup-simple.html` - Add ResizeObserver logic
- `new/src/lib/window.ts` - Update initial size logic
- `new/src-tauri/tauri.conf.json` - Update window config

---

## 🚀 Estimated Implementation Time

- **Basic auto-resize:** 1-2 hours
- **Platform decorations:** 30 minutes
- **Testing & polish:** 1 hour
- **Total:** ~3 hours

---

## ✅ Success Criteria

1. ✅ Popup height adjusts when text length changes
2. ✅ Smooth resize (no flicker)
3. ✅ Min height: 200px, Max height: 600px
4. ✅ Works on high-DPI displays
5. ✅ Handles decorations correctly

---

**Conclusion:** Implementation is feasible using ResizeObserver + window.setSize(). No blockers found.
