# Kế Hoạch Tối Ưu AutoTrans Application

**Ngày tạo:** 2025-11-28  
**Trạng thái:** Planning → Implementation  
**Tổng thời gian ước tính:** ~13 giờ

---

## 🎯 MỤC TIÊU

Tối ưu hóa cấu trúc và logic ứng dụng để:
- ✅ Cải thiện performance (giảm file I/O, logging overhead)
- ✅ Tăng reliability (event-driven thay vì timing-based)
- ✅ Dễ maintain (code sạch hơn, constants, error handling)
- ✅ Tốt hơn cho production (conditional logging)

---

## 📋 DANH SÁCH TỐI ƯU (Theo thứ tự ưu tiên)

### **Phase 1: Foundation & Quick Wins** (2.5 giờ)
1. Logger System
2. Constants File
3. Settings Event System

### **Phase 2: Reliability & Error Handling** (4 giờ)
4. Event-Driven Timing
5. Error Handling & Recovery

### **Phase 3: Major Refactor** (4 giờ)
6. React Popup Window
7. Auto-Detect Hotkey Mode

### **Phase 4: Testing (Optional)** (3 giờ)
8. Unit Tests cho Services

---

# 📝 CHI TIẾT TỪNG BƯỚC

---

## 1️⃣ LOGGER SYSTEM (1 giờ)

### **Vấn đề:**
- 100+ console.log trong mọi file
- Production build vẫn log hết → Performance issue
- Khó đọc, khó filter logs

### **Giải pháp:**

**File mới:** `new/src/lib/logger.ts`

```typescript
const IS_DEV = import.meta.env.DEV;

type LogLevel = 'debug' | 'info' | 'warn' | 'error';

interface LogData {
  [key: string]: any;
}

class Logger {
  private enabled: boolean;
  private level: LogLevel;
  
  constructor(level: LogLevel = IS_DEV ? 'debug' : 'error') {
    this.enabled = IS_DEV;
    this.level = level;
  }
  
  debug(message: string, data?: LogData) {
    if (!this.enabled || this.level !== 'debug') return;
    console.log(`🔍 [DEBUG] ${message}`, data || '');
  }
  
  info(message: string, data?: LogData) {
    if (!this.enabled) return;
    console.log(`ℹ️  [INFO] ${message}`, data || '');
  }
  
  warn(message: string, data?: LogData) {
    if (!this.enabled) return;
    console.warn(`⚠️  [WARN] ${message}`, data || '');
  }
  
  error(message: string, error?: any) {
    // Always log errors, even in production
    console.error(`❌ [ERROR] ${message}`, error || '');
  }
  
  // Group logs for better readability
  group(title: string, fn: () => void) {
    if (!this.enabled) return fn();
    console.group(`📦 ${title}`);
    fn();
    console.groupEnd();
  }
  
  // Timer utility
  time(label: string): () => void {
    if (!this.enabled) return () => {};
    const start = Date.now();
    return () => {
      const duration = Date.now() - start;
      this.debug(`⏱️  ${label} took ${duration}ms`);
    };
  }
}

export const logger = new Logger();
export const createLogger = (level?: LogLevel) => new Logger(level);
```

### **Thay đổi files:**

**1. `new/src/lib/window.ts`:**
```typescript
// TRƯỚC
console.log("═══════════════════════════════════════════");
console.log("🪟 [Window] OPENING POPUP WINDOW");
console.log("═══════════════════════════════════════════");
console.log("Translation result to send:", result);

// SAU
import { logger } from './logger';

logger.group('Window: Opening Popup', () => {
  logger.debug('Translation result', {
    text: result.translated_text,
    from: result.source_language,
    to: result.target_language,
    duration: result.duration_ms
  });
});

const endTimer = logger.time('Popup open flow');
// ... code
endTimer();
```

**2. `new/public/popup-simple.html`:**

Tạo mini logger cho vanilla JS:

```javascript
// Add at top of script
const IS_DEV = true; // or read from config
const logger = {
  debug: (msg, data) => IS_DEV && console.log(`🔍 ${msg}`, data || ''),
  info: (msg, data) => IS_DEV && console.log(`ℹ️  ${msg}`, data || ''),
  error: (msg, err) => console.error(`❌ ${msg}`, err || ''),
  group: (title, fn) => {
    if (!IS_DEV) return fn();
    console.group(`📦 ${title}`);
    fn();
    console.groupEnd();
  }
};

// TRƯỚC
console.log('═══════════════════════════════════════════');
console.log('⏰ [Popup] START AUTO-CLOSE TIMER');
console.log('═══════════════════════════════════════════');
console.log(`   autoCloseSeconds: ${autoCloseSeconds}`);

// SAU
logger.group('Timer: Starting', () => {
  logger.debug('Auto-close timer', { seconds: autoCloseSeconds });
});
```

**3. `new/src/hooks/useSettings.ts`:**
```typescript
import { logger } from '@/lib/logger';

// Replace all console.log with logger.debug
logger.debug('Settings loaded', settings);
logger.debug('Auto-saving to backend...', newSettings);
logger.error('Auto-save failed', error);
```

### **Kết quả:**
- ✅ Production: Chỉ log errors
- ✅ Development: Full logs với format đẹp
- ✅ Performance tốt hơn (no-op trong production)

---

## 2️⃣ CONSTANTS FILE (30 phút)

### **Vấn đề:**
- Magic numbers khắp nơi: `50`, `100`, `150`, `500`
- Không biết ý nghĩa từng số
- Khó thay đổi khi cần tune performance

### **Giải pháp:**

**File mới:** `new/src/lib/constants.ts`

```typescript
/**
 * Timing constants for popup window operations
 * All values in milliseconds
 */
export const TIMING = {
  /** Time to wait for popup HTML/JS initialization */
  POPUP_INIT_DELAY: 50,
  
  /** Time to wait for popup reset after hide */
  POPUP_RESET_DELAY: 150,
  
  /** Debounce delay for settings auto-save */
  SETTINGS_SAVE_DEBOUNCE: 500,
  
  /** Time to wait for event processing */
  EVENT_PROCESSING: 50,
  
  /** Timeout for popup-ready event */
  POPUP_READY_TIMEOUT: 3000,
} as const;

/**
 * Popup window configuration
 */
export const POPUP = {
  DEFAULT_WIDTH: 500,
  DEFAULT_HEIGHT: 400,
  MIN_WIDTH: 300,
  MIN_HEIGHT: 200,
  MAX_WIDTH: 800,
  MAX_HEIGHT: 600,
  
  /** Auto-close timer limits (seconds) */
  MIN_AUTO_CLOSE: 0,
  MAX_AUTO_CLOSE: 999,
} as const;

/**
 * Logging configuration
 */
export const LOGGING = {
  ENABLED: import.meta.env.DEV,
  LEVEL: import.meta.env.DEV ? 'debug' as const : 'error' as const,
} as const;

/**
 * Translation API configuration
 */
export const TRANSLATION = {
  DEFAULT_ENDPOINT: 'https://translate.googleapis.com/translate_a/single',
  DEFAULT_TIMEOUT_MS: 30000,
} as const;

/**
 * Hotkey configuration
 */
export const HOTKEYS = {
  DEFAULT_TRANSLATE: 'Ctrl+Shift+T',
  DEFAULT_REPLACE: 'Ctrl+Shift+R',
} as const;
```

### **Thay đổi files:**

**1. Replace magic numbers:**
```typescript
// window.ts
await new Promise(resolve => setTimeout(resolve, TIMING.POPUP_INIT_DELAY));

// useSettings.ts
saveTimer = setTimeout(async () => { ... }, TIMING.SETTINGS_SAVE_DEBOUNCE);

// popup-simple.html
setTimeout(() => { ... }, ${TIMING.POPUP_INIT_DELAY});
```

### **Kết quả:**
- ✅ Code tự document (biết rõ ý nghĩa từng số)
- ✅ Dễ tune performance (thay đổi 1 chỗ)
- ✅ Type-safe với `as const`

---

## 3️⃣ SETTINGS EVENT SYSTEM (1 giờ)

### **Vấn đề:**
- Popup reload settings **MỖI TRANSLATION** (đọc file không cần thiết)
- User dịch 100 lần = 100 lần đọc file
- Không real-time sync khi settings thay đổi

### **Giải pháp:**

**Rust Backend - Emit event khi settings change:**

```rust
// new/src-tauri/src/services/settings.rs
use tauri::Manager;

impl SettingsService {
    pub fn save_settings(&self, settings: Settings) -> Result<()> {
        // Save to file
        let json = serde_json::to_string_pretty(&settings)?;
        std::fs::write(&self.settings_path, json)?;
        
        log::info!("Settings saved, emitting settings-changed event");
        
        // Emit event to ALL windows (main + popup)
        self.app_handle
            .emit_all("settings-changed", &settings)
            .map_err(|e| anyhow::anyhow!("Failed to emit settings-changed: {}", e))?;
        
        Ok(())
    }
}
```

**Popup HTML - Listen for changes:**

```javascript
// new/public/popup-simple.html

// State
let autoCloseSeconds = 0;
let isLocked = true;
let isPinned = false;

async function initPopup() {
  // Load settings ONCE on init
  await loadSettings();
  
  // Listen for settings changes (real-time sync)
  await listen('settings-changed', (event) => {
    logger.debug('Settings updated from backend', event.payload);
    
    const newSettings = event.payload;
    autoCloseSeconds = newSettings.auto_close_seconds || 0;
    isLocked = newSettings.locked !== undefined ? newSettings.locked : true;
    isPinned = newSettings.pinned !== undefined ? newSettings.pinned : false;
    
    // Apply UI changes if needed
    updateLockUI();
    updatePinUI();
  });
  
  // Listen for translation - NO RELOAD!
  await listen('translation-result', async (event) => {
    // Just use current settings - no reload!
    updateUI(event.payload);
    startAutoCloseTimer(); // Uses autoCloseSeconds already in memory
  });
}
```

### **Kết quả:**
- ✅ Giảm từ **N lần đọc file → 1 lần duy nhất**
- ✅ Real-time sync: Thay đổi settings → Popup update ngay
- ✅ Performance boost đáng kể

---

## 4️⃣ EVENT-DRIVEN TIMING (2 giờ)

### **Vấn đề:**
- Phụ thuộc vào `sleep(50ms)` - không reliable
- Máy chậm: 50ms không đủ → Popup trống
- Máy nhanh: 50ms thừa → Chậm không cần thiết

### **Giải pháp:**

**Popup emit "ready" khi sẵn sàng:**

```javascript
// new/public/popup-simple.html
async function initPopup() {
  logger.debug('Initializing popup...');
  
  // Setup all listeners first
  await setupTranslationListener();
  await setupHideListener();
  await setupSettingsListener();
  
  // NOW emit ready signal
  logger.info('Popup ready, emitting popup-ready event');
  await currentWindow.emit('popup-ready');
}
```

**Main window wait for ready:**

```typescript
// new/src/lib/window.ts
import { TIMING } from './constants';

async function waitForPopupReady(popup: WebviewWindow): Promise<void> {
  return new Promise((resolve) => {
    let resolved = false;
    
    // Listen for popup-ready
    const unlisten = listen('popup-ready', () => {
      if (resolved) return;
      resolved = true;
      logger.debug('Popup ready signal received');
      unlisten.then(fn => fn());
      resolve();
    });
    
    // Timeout fallback
    setTimeout(() => {
      if (resolved) return;
      resolved = true;
      logger.warn('Popup ready timeout, proceeding anyway');
      unlisten.then(fn => fn());
      resolve();
    }, TIMING.POPUP_READY_TIMEOUT);
  });
}

export async function openPopupWindow(result: TranslationResult) {
  const popup = await WebviewWindow.getByLabel("popup");
  
  const endTimer = logger.time('Open popup window');
  
  // Show popup
  await popup.show();
  await popup.setFocus();
  
  // Wait for ready signal (or timeout)
  await waitForPopupReady(popup);
  
  // NOW emit result
  await popup.emit("translation-result", result);
  
  endTimer();
}
```

### **Kết quả:**
- ✅ Không phụ thuộc timing
- ✅ Hoạt động mọi máy (chậm/nhanh)
- ✅ Reliable hơn nhiều

---

## 5️⃣ ERROR HANDLING & RECOVERY (2 giờ)

### **Vấn đề:**
- Nhiều `await` không có try-catch
- Nếu fail → Silent fail, user không biết
- Không có fallback cho critical operations

### **Giải pháp:**

**Error utilities:**

```typescript
// new/src/lib/error-handler.ts
import { logger } from './logger';
import { invoke } from '@tauri-apps/api/core';

export class AppError extends Error {
  constructor(
    message: string,
    public code: string,
    public context?: any
  ) {
    super(message);
    this.name = 'AppError';
  }
}

export async function safeInvoke<T>(
  command: string,
  args?: any,
  fallback?: T
): Promise<T> {
  try {
    return await invoke<T>(command, args);
  } catch (error) {
    logger.error(`Command failed: ${command}`, { error, args });
    
    if (fallback !== undefined) {
      logger.debug(`Using fallback for ${command}`, fallback);
      return fallback;
    }
    
    throw new AppError(
      `Failed to execute ${command}`,
      'INVOKE_ERROR',
      { command, args, error }
    );
  }
}

export async function safeEmit(
  window: any,
  event: string,
  payload?: any
): Promise<boolean> {
  try {
    await window.emit(event, payload);
    logger.debug(`Event emitted: ${event}`);
    return true;
  } catch (error) {
    logger.error(`Failed to emit event: ${event}`, error);
    return false;
  }
}
```

**Apply error handling:**

```typescript
// new/src/hooks/useSettings.ts
import { safeInvoke } from '@/lib/error-handler';
import { DEFAULT_SETTINGS } from '@/lib/constants';

loadSettings: async () => {
  set({ loading: true, error: null });
  
  const settings = await safeInvoke<Settings>(
    'get_settings',
    undefined,
    DEFAULT_SETTINGS // Fallback to defaults
  );
  
  set({ settings, loading: false });
}
```

```typescript
// new/src/lib/window.ts
import { safeEmit } from '@/lib/error-handler';

const success = await safeEmit(popup, "translation-result", result);

if (!success) {
  // Fallback: Show notification
  await showErrorNotification('Không thể hiển thị kết quả dịch');
}
```

**Popup error handling:**

```javascript
// new/public/popup-simple.html
async function loadSettings() {
  try {
    const settings = await invoke('get_settings');
    autoCloseSeconds = settings.auto_close_seconds || 0;
    isLocked = settings.locked !== undefined ? settings.locked : true;
    isPinned = settings.pinned !== undefined ? settings.pinned : false;
    
    updateLockUI();
    updatePinUI();
    
    logger.debug('Settings loaded', settings);
  } catch (error) {
    logger.error('Failed to load settings, using defaults', error);
    
    // Use defaults
    autoCloseSeconds = 0;
    isLocked = true;
    isPinned = false;
    
    // Show error to user
    showNotification('Không thể tải cài đặt, sử dụng mặc định');
  }
}
```

### **Kết quả:**
- ✅ Graceful degradation
- ✅ User được thông báo lỗi
- ✅ App không crash khi có lỗi

---

## 6️⃣ REACT POPUP WINDOW (4 giờ) - BIG REFACTOR

### **Vấn đề:**
- `popup-simple.html` - 580+ dòng vanilla JS
- State management thủ công
- Khó maintain, khó thêm features
- Không có TypeScript type safety

### **Giải pháp:**

**Tạo separate React app cho popup:**

**1. Cấu trúc mới:**
```
new/
├── src-popup/              # NEW: Separate React app for popup
│   ├── App.tsx            # Popup root component
│   ├── main.tsx           # Entry point
│   ├── hooks/
│   │   └── usePopupState.ts
│   └── components/
│       └── PopupContent.tsx
├── popup.html              # NEW: Entry HTML for popup
└── vite.config.popup.ts   # NEW: Separate Vite config
```

**2. Popup React App:**

```tsx
// new/src-popup/App.tsx
import { useState, useEffect } from 'react';
import { getCurrentWindow } from '@tauri-apps/api/webviewWindow';
import { listen } from '@tauri-apps/api/event';
import { logger } from '../src/lib/logger';
import { TIMING } from '../src/lib/constants';
import type { TranslationResult } from '../src/types/translation';

export function PopupApp() {
  const [result, setResult] = useState<TranslationResult | null>(null);
  const [settings, setSettings] = useState({ 
    autoCloseSeconds: 0,
    locked: true,
    pinned: false
  });
  
  const currentWindow = getCurrentWindow();
  
  // Load settings on mount
  useEffect(() => {
    loadInitialSettings();
  }, []);
  
  // Listen for settings changes (real-time sync)
  useEffect(() => {
    const unlisten = listen('settings-changed', (event) => {
      logger.debug('Settings updated', event.payload);
      setSettings(event.payload as any);
    });
    
    return () => { unlisten.then(fn => fn()); };
  }, []);
  
  // Listen for translation results
  useEffect(() => {
    const unlisten = listen('translation-result', (event) => {
      logger.debug('Translation received', event.payload);
      setResult(event.payload as TranslationResult);
    });
    
    // Emit ready signal
    currentWindow.emit('popup-ready');
    logger.info('Popup ready');
    
    return () => { unlisten.then(fn => fn()); };
  }, []);
  
  // Auto-close timer
  useEffect(() => {
    if (!result || settings.autoCloseSeconds === 0) return;
    
    logger.group('Timer: Starting', () => {
      logger.debug('Auto-close', { seconds: settings.autoCloseSeconds });
    });
    
    const timer = setTimeout(() => {
      logger.debug('Timer expired, hiding popup');
      currentWindow.hide();
    }, settings.autoCloseSeconds * 1000);
    
    return () => {
      clearTimeout(timer);
      logger.debug('Timer cleared');
    };
  }, [result, settings.autoCloseSeconds]);
  
  // Reset on hide
  useEffect(() => {
    const unlisten = listen('tauri://window-hide', () => {
      logger.debug('Window hidden, resetting state');
      setResult(null);
    });
    
    return () => { unlisten.then(fn => fn()); };
  }, []);
  
  return (
    <div 
      className="popup-container"
      onMouseEnter={() => logger.debug('Mouse enter - pause timer')}
      onMouseLeave={() => logger.debug('Mouse leave - resume timer')}
    >
      <div className="popup-header">
        <span className="language-info">
          {result?.source_language || 'Auto'} → {result?.target_language || 'Vi'}
        </span>
        <div className="popup-controls">
          <button onClick={handleCopy}>Copy</button>
          <button onClick={handleLock}>
            {settings.locked ? 'Unlock' : 'Lock'}
          </button>
          <button onClick={handlePin}>
            {settings.pinned ? 'Unpin' : 'Pin'}
          </button>
          <button onClick={() => currentWindow.hide()}>Close</button>
        </div>
      </div>
      
      <textarea
        value={result?.translated_text || ''}
        readOnly={settings.locked}
        className="popup-textarea"
      />
    </div>
  );
}
```

**3. Build config:**

```typescript
// new/vite.config.popup.ts
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  build: {
    outDir: 'dist-popup',
    rollupOptions: {
      input: 'popup.html'
    }
  }
});
```

**4. Update tauri.conf.json:**

```json
{
  "windows": [
    {
      "label": "popup",
      "title": "AutoTrans",
      "url": "popup.html",  // Points to React app
      "width": 500,
      "height": 400
    }
  ]
}
```

### **Kết quả:**
- ✅ Giảm từ **580 dòng → ~150 dòng**
- ✅ TypeScript type-safe
- ✅ React hooks → State management tự động
- ✅ Dễ thêm features (settings panel, history, etc)
- ✅ Hot reload trong dev mode

---

## 7️⃣ AUTO-DETECT HOTKEY MODE (1 giờ)

### **Vấn đề:**
- User phải chọn "Plugin mode" vs "Win32 mode"
- Không biết mode nào tốt hơn
- Confusing UX

### **Giải pháp:**

```typescript
// new/src/services/hotkey-manager.ts
type HotkeyMode = 'plugin' | 'win32';

class HotkeyManager {
  private mode: HotkeyMode | null = null;
  
  async init() {
    logger.info('Initializing hotkey manager...');
    
    // Try plugin mode first (recommended)
    const pluginSuccess = await this.tryPluginMode();
    
    if (pluginSuccess) {
      this.mode = 'plugin';
      logger.info('✅ Using plugin mode');
      return true;
    }
    
    // Fallback to Win32 mode
    logger.warn('Plugin mode unavailable, trying Win32...');
    const win32Success = await this.tryWin32Mode();
    
    if (win32Success) {
      this.mode = 'win32';
      logger.info('✅ Using Win32 mode');
      return true;
    }
    
    logger.error('❌ Both hotkey modes failed');
    return false;
  }
  
  private async tryPluginMode(): Promise<boolean> {
    try {
      await invoke('register_plugin_hotkey', { 
        shortcut: 'Ctrl+Shift+T' 
      });
      return true;
    } catch (error) {
      logger.debug('Plugin mode failed', error);
      return false;
    }
  }
  
  private async tryWin32Mode(): Promise<boolean> {
    try {
      await invoke('register_win32_hotkey', { 
        shortcut: 'Ctrl+Shift+T' 
      });
      return true;
    } catch (error) {
      logger.debug('Win32 mode failed', error);
      return false;
    }
  }
}
```

**Remove UI selector:**

```tsx
// new/src/components/SettingsWindow.tsx
// DELETE THIS:
<div className="flex items-center justify-between gap-4">
  <Label className="min-w-fit text-xs">Chế độ phím tắt</Label>
  <Select value={settings.use_win32_hotkeys ? "win32" : "plugin"}>
    ...
  </Select>
</div>

// ADD INFO ONLY:
<div className="flex items-center justify-between gap-4">
  <Label className="min-w-fit text-xs">Chế độ phím tắt</Label>
  <span className="text-xs text-muted-foreground">
    {hotkeyMode === 'plugin' ? '🔌 Plugin' : '🪟 Win32'} (Tự động)
  </span>
</div>
```

### **Kết quả:**
- ✅ User không cần chọn gì
- ✅ Tự động dùng mode tốt nhất
- ✅ Fallback nếu mode chính fail

---

## 8️⃣ UNIT TESTS (3 giờ) - OPTIONAL

### **Test cho services:**

```typescript
// new/src/lib/__tests__/logger.test.ts
import { describe, it, expect, vi } from 'vitest';
import { createLogger } from '../logger';

describe('Logger', () => {
  it('should log debug in dev mode', () => {
    const consoleSpy = vi.spyOn(console, 'log');
    const logger = createLogger('debug');
    
    logger.debug('test message', { foo: 'bar' });
    
    expect(consoleSpy).toHaveBeenCalled();
  });
  
  it('should not log debug in prod mode', () => {
    const consoleSpy = vi.spyOn(console, 'log');
    const logger = createLogger('error');
    
    logger.debug('test message');
    
    expect(consoleSpy).not.toHaveBeenCalled();
  });
});
```

---

# 📊 TIMELINE & PRIORITIES

## **Phase 1: Foundation (2.5 giờ) - START HERE** ✅

| Task | Time | Priority | Risk |
|------|------|----------|------|
| Logger System | 1h | 🔴 Critical | 🟢 Low |
| Constants File | 0.5h | 🔴 Critical | 🟢 Low |
| Settings Event | 1h | 🔴 Critical | 🟢 Low |

**Why start here:**
- Quick wins
- Foundation cho các bước sau
- Low risk, high impact

---

## **Phase 2: Reliability (4 giờ)** ✅

| Task | Time | Priority | Risk |
|------|------|----------|------|
| Event-Driven Timing | 2h | 🟡 High | 🟡 Medium |
| Error Handling | 2h | 🟡 High | 🟡 Medium |

**Why Phase 2:**
- Tăng reliability đáng kể
- Foundation tốt từ Phase 1

---

## **Phase 3: Major Refactor (4 giờ)** 🔄

| Task | Time | Priority | Risk |
|------|------|----------|------|
| React Popup | 4h | 🟢 Medium | 🔴 High |
| Auto-Detect Hotkey | 1h | 🟢 Low | 🟢 Low |

**Why Phase 3:**
- Có thể skip nếu không cần thiết
- React Popup là big change
- Nên làm sau khi Phase 1+2 stable

---

## **Phase 4: Testing (3 giờ)** 🔵 OPTIONAL

| Task | Time | Priority | Risk |
|------|------|----------|------|
| Unit Tests | 3h | 🔵 Optional | 🟢 Low |

---

# ✅ CHECKLIST HOÀN THÀNH

## Phase 1:
- [ ] Logger System implemented
- [ ] Constants File created
- [ ] Settings Event System working
- [ ] Production build test
- [ ] Commit: "feat: add logging system and constants"

## Phase 2:
- [ ] Event-driven timing working
- [ ] Error handling added
- [ ] Popup reliable on all machines
- [ ] Commit: "feat: improve reliability with event-driven flow"

## Phase 3:
- [ ] React Popup working
- [ ] Auto-detect hotkey working
- [ ] UI updated
- [ ] Commit: "refactor: migrate popup to React"

## Phase 4:
- [ ] Unit tests written
- [ ] All tests passing
- [ ] Commit: "test: add unit tests for services"

---

# 🎯 SUCCESS METRICS

## Performance:
- ⏱️ Popup open time: < 150ms (hiện tại ~500ms)
- 📁 File I/O: Giảm 90% (settings reload)
- 📊 Production logs: Giảm 95% (chỉ errors)

## Reliability:
- ✅ Popup hiện đúng 100% (không timing-dependent)
- ✅ Error recovery: Graceful degradation
- ✅ Cross-machine compatibility

## Code Quality:
- 📉 Popup code: Giảm từ 580 dòng → 150 dòng
- 📝 Magic numbers: 0 (tất cả trong constants)
- 🔍 Logs: Organized, filterable

---

# 🚀 TRIỂN KHAI

**Bắt đầu với Phase 1:**

```bash
# Commit điểm backup trước
git add -A
git commit -m "docs: add optimization plan"

# Tạo branch mới
git checkout -b optimize/phase-1-foundation

# Bắt đầu implement
# Step 1: Logger System
# Step 2: Constants File
# Step 3: Settings Event System

# Test
pnpm tauri dev

# Commit Phase 1
git commit -m "feat: implement logging system, constants, and settings events"
```

---

**Ngày bắt đầu:** 2025-11-28  
**Người thực hiện:** factory-droid  
**Status:** Ready to implement
