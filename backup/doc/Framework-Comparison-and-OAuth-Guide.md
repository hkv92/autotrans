# So sánh Framework & Hướng dẫn OAuth

> **Tài liệu kỹ thuật cho AutoTrans Project**  
> Ngày tạo: 2025-11-29

---

## Mục lục

1. [So sánh React/Tauri/Rust vs WPF/C#](#1-so-sánh-reacttaurirust-vs-wpfc)
2. [Tại sao Rust xu hướng hơn C#?](#2-tại-sao-rust-xu-hướng-hơn-c)
3. [OAuth 2.0 vs Service Account](#3-oauth-20-vs-service-account)
4. [Khuyến nghị cho AutoTrans](#4-khuyến-nghị-cho-autotrans)

---

## 1. So sánh React/Tauri/Rust vs WPF/C#

### 1.1. WPF/C# - Ưu điểm

| Tiêu chí | Chi tiết |
|----------|----------|
| **Ecosystem trưởng thành** | NuGet packages phong phú, tài liệu đầy đủ, community lớn |
| **Tooling xuất sắc** | Visual Studio debugger mạnh, XAML designer WYSIWYG, IntelliSense thông minh |
| **Data binding mạnh** | XAML binding tự động, MVVM pattern rất tự nhiên, INotifyPropertyChanged |
| **Threading đơn giản** | async/await của C# trực quan, Task-based programming dễ hiểu |
| **Windows native** | Tích hợp sâu với Windows API, Registry, COM, P/Invoke đơn giản |
| **Build nhanh** | Compile C# nhanh (giây), hot reload trong Visual Studio |

### 1.2. WPF/C# - Nhược điểm

| Vấn đề | Tác động |
|--------|----------|
| **Chỉ Windows** | Không cross-platform, không chạy được trên Mac/Linux |
| **Runtime lớn** | Cần .NET Framework/Runtime (~50-200MB), user phải cài đặt |
| **UI lỗi thời** | XAML styling phức tạp, khó làm modern UI (Material Design, Glassmorphism) |
| **Memory footprint** | GC overhead, RAM usage cao hơn native apps |
| **Distribution khó** | .NET dependency, installer lớn, update phức tạp |

### 1.3. React/Tauri/Rust - Ưu điểm

| Tiêu chí | Chi tiết |
|----------|----------|
| **Cross-platform** | Windows/Mac/Linux từ 1 codebase duy nhất |
| **Modern UI** | React + Tailwind CSS → UI đẹp, responsive, component-based |
| **Binary nhỏ** | Tauri app ~3-5MB (vs WPF ~50MB+), không cần runtime |
| **Memory safety** | Rust compiler ngăn 70% lỗi memory/concurrency tại compile-time |
| **Performance** | Rust native speed, zero-cost abstractions, no GC pauses |
| **Web ecosystem** | npm packages vô tận, React components library phong phú |
| **Hot reload** | Dev experience tốt: sửa code → auto reload (frontend + backend) |
| **Distribution dễ** | Single .exe file, không cần cài đặt dependencies |

### 1.4. React/Tauri/Rust - Nhược điểm

| Vấn đề | Tác động |
|--------|----------|
| **Build chậm** | Rust compile lần đầu 5-10 phút (C# < 1 phút), incremental build ~30s |
| **Learning curve** | Rust borrow checker khó học, ownership concept mới, React hooks phức tạp |
| **Debugging khó** | Rust error messages dài dòng, stack trace khó đọc hơn C# |
| **Tooling chưa bằng** | VSCode + rust-analyzer không mạnh bằng Visual Studio |
| **Windows API khó** | Gọi Win32 từ Rust cần unsafe code, phức tạp hơn P/Invoke C# |
| **Ecosystem trẻ** | Tauri còn mới (v2 mới release), ít tài liệu, bugs nhiều hơn |

### 1.5. So sánh Performance

```
Startup time:
  Tauri:  ~200ms
  WPF:    ~1-2s (cold start với .NET JIT)

Memory usage (idle):
  Tauri:  30-50MB
  WPF:    80-150MB (CLR + GC)

Binary size:
  Tauri:  3-5MB (single exe)
  WPF:    50-200MB (với .NET runtime)

Build time (clean):
  Tauri:  5-10 minutes
  WPF:    10-30 seconds
```

---

## 2. Tại sao Rust xu hướng hơn C#?

### 2.1. Industry Adoption (Doanh nghiệp đầu tư)

| Công ty | Ứng dụng Rust |
|---------|---------------|
| **Microsoft** | Windows kernel components, Azure infrastructure |
| **Google** | Android OS system components, Fuchsia OS core |
| **Amazon** | AWS infrastructure tools (Firecracker, Bottlerocket) |
| **Meta** | Backend services optimization, data processing |
| **Discord** | Message routing service (C++ → Rust: 90% latency giảm) |
| **Linux Kernel** | Rust được chấp nhận làm ngôn ngữ thứ 2 (sau C) |
| **Cloudflare** | Edge workers, proxy servers |

### 2.2. Security-First Era

**Thống kê ngành:**
- **70% bugs** trong Chrome/Windows là **memory safety issues**
  - Use-after-free
  - Buffer overflow
  - Data races
  - Null pointer dereference

**Rust solution:**
```rust
// ❌ C/C++: Compile OK, runtime crash
char* ptr = malloc(100);
free(ptr);
*ptr = 'x'; // Use-after-free bug

// ✅ Rust: Compiler ERROR ngay
let s = String::from("hello");
drop(s);
println!("{}", s); // ERROR: value borrowed after move
```

**Tại sao quan trọng:**
- Crypto/blockchain: 1 lỗi memory = mất tiền
- Embedded/IoT: Không thể patch sau khi ship
- Infrastructure: 1 bug = hàng triệu servers ảnh hưởng

### 2.3. Performance + Safety (Best of both worlds)

```
┌─────────────────────────────────────────────────┐
│  Language Performance vs Safety Trade-off       │
├─────────────────────────────────────────────────┤
│                                                 │
│  C/C++:    ████████████ Fast                   │
│            ██ Unsafe (manual memory)            │
│                                                 │
│  C#/Java:  ██████ Moderate                     │
│            ████████████ Safe (GC, runtime)     │
│                                                 │
│  Rust:     ████████████ Fast                   │
│            ████████████ Safe (compile-time)    │
│                                                 │
└─────────────────────────────────────────────────┘
```

**Rust unique value proposition:**
- Zero-cost abstractions (như C++)
- Memory safety WITHOUT garbage collector (khác C#/Java)
- Concurrency WITHOUT data races (compiler guarantee)

### 2.4. Cloud/Infrastructure Trend

**Cost savings (Real-world data):**

| Metric | Java/C# | Rust | Savings |
|--------|---------|------|---------|
| RAM per instance | 2GB | 200MB | **90%** |
| CPU usage | 100% | 30% | **70%** |
| Container size | 200MB | 5MB | **97.5%** |
| Cold start time | 2-5s | 100ms | **95%** |

**Impact:**
```
Scenario: 1000 microservices, 100 instances each

C#/Java costs:
  RAM: 100,000 instances × 2GB × $0.01/GB/hour = $2,000/hour
  Total: $17.5M/year

Rust costs:
  RAM: 100,000 instances × 200MB × $0.01/GB/hour = $200/hour
  Total: $1.75M/year

Savings: $15.75M/year 🎉
```

**Energy efficiency:**
- Google research: Rust tiết kiệm **50% điện** so với Java
- Carbon footprint: 1 data center tiết kiệm hàng nghìn tấn CO2/năm

### 2.5. Developer Satisfaction

**Stack Overflow Survey (2023):**
- Rust: **Most admired language** 7 năm liên tiếp
- 87% developers dùng Rust muốn tiếp tục dùng

**Lý do yêu thích:**
1. **Cargo package manager** tốt hơn NuGet/npm:
   ```bash
   cargo new project     # Khởi tạo project
   cargo build           # Build
   cargo test            # Run tests
   cargo doc --open      # Generate docs
   cargo clippy          # Lint code
   cargo fmt             # Format code
   ```

2. **Error messages chất lượng:**
   ```rust
   error[E0382]: borrow of moved value: `s`
     --> src/main.rs:4:20
      |
   2  |     let s = String::from("hello");
      |         - move occurs because `s` has type `String`
   3  |     drop(s);
      |          - value moved here
   4  |     println!("{}", s);
      |                    ^ value borrowed here after move
      |
   help: consider cloning the value
      |
   3  |     drop(s.clone());
      |            ++++++++
   ```

3. **Modern tooling tích hợp sẵn:**
   - rustfmt: Code formatter
   - clippy: Linter với 500+ rules
   - cargo doc: Auto-generate documentation
   - cargo bench: Benchmarking built-in

### 2.6. Future-Proof Technologies

#### WebAssembly (WASM)
```
Rust là ngôn ngữ #1 cho WASM:
- Figma: Rust → WASM → Chạy trong browser nhanh như desktop app
- AutoCAD Web: C++ → Rust → WASM
- Adobe: Photoshop Web sử dụng Rust/WASM

C# có Blazor WASM nhưng:
- Binary size: 2MB (Rust) vs 10MB+ (Blazor)
- Startup time: Instant vs 3-5s
```

#### Embedded/IoT
```
Rust thay thế C++ trong embedded:
- No runtime overhead (unlike C#)
- Small binary size (KB, not MB)
- Memory safety critical (can't update IoT devices)

Examples:
- Espressif ESP32: Official Rust support
- ARM Cortex-M: Rust standard library
- RISC-V: Rust as first-class language
```

#### System Programming
```
Linux kernel drivers chuyển sang Rust:
- Android Binder driver: C → Rust
- Network drivers: Memory-safe rewrite
- File systems: bcachefs using Rust

Windows drivers:
- Microsoft investing in Rust for kernel
- Win32 API bindings: windows-rs crate
```

---

## 3. OAuth 2.0 vs Service Account

### 3.1. OAuth 2.0 - USER AUTHORIZATION

#### Cách hoạt động
```
┌──────┐         ┌────────┐         ┌──────────┐
│ User │────1───>│ Browser│────2───>│  Google  │
└──────┘         └────────┘         │  OAuth   │
   ^                  ^              └──────────┘
   │                  │                    │
   │                  └────────3───────────┘
   │                      (Authorization Code)
   │                                        
   └────────────4──────────────────────────┘
              (App gets Access Token)
```

**Flow chi tiết:**
1. User click "Login with Google"
2. Browser mở Google OAuth page
3. User login + authorize app
4. Google redirect về app với authorization code
5. App exchange code → access token + refresh token
6. App dùng access token để gọi Google Sheets API

#### Ưu điểm

| Tiêu chí | Chi tiết |
|----------|----------|
| **User owns data** | App chỉ access sheets mà **user có quyền**, không thể access sheets khác |
| **No sharing needed** | User không cần share sheet với email nào cả |
| **Secure** | Không embed credentials trong app binary, không có single point of failure |
| **Revocable** | User có thể revoke access bất kỳ lúc nào tại Google Account settings |
| **Audit trail** | Google Sheets logs theo user account, biết được ai làm gì |
| **Multi-user** | Mỗi user dùng sheets riêng của họ, tự nhiên multi-tenant |
| **Granular permissions** | User chọn scope: read-only, read-write, specific folders |

#### Nhược điểm

| Vấn đề | Workaround |
|--------|------------|
| **User friction** | Phải login lần đầu (browser popup) | One-time setup, remember token |
| **Token management** | Xử lý refresh token, expiry (1 hour) | Auto-refresh trong background |
| **Complex implementation** | OAuth flow phức tạp (callbacks, PKCE) | Dùng library (yup-oauth2, tauri-plugin-oauth) |
| **Network required** | Cần internet để refresh token | Cache data locally, offline mode |

#### Khi nào dùng

✅ **Phù hợp:**
- Desktop/mobile app cho end-users
- User làm việc với sheets **CÁ NHÂN** của họ
- Multi-tenant (nhiều user khác nhau)
- App distribute công khai (Google Play, App Store, website)
- Privacy-sensitive data (personal, financial, health)

❌ **KHÔNG phù hợp:**
- Backend service chạy 24/7 không có user interaction
- Batch job/cron job automation
- Single shared sheet do admin quản lý

### 3.2. Service Account - MACHINE AUTHORIZATION

#### Cách hoạt động
```
┌──────────┐         ┌──────────────┐
│   App    │────1───>│  credentials │
│          │         │     .json    │
└──────────┘         └──────────────┘
     │                        
     │                        
     └────────2──────────────────────┐
                                     │
                               ┌─────▼─────┐
                               │   Google  │
                               │  Sheets   │
                               │    API    │
                               └───────────┘
```

**Flow chi tiết:**
1. App load service account credentials từ file `.json`
2. App tự động generate JWT token
3. App gọi Google Sheets API với JWT token
4. **Yêu cầu:** User phải share sheet với service account email
   - Example: `autotrans@project-123.iam.gserviceaccount.com`

#### Ưu điểm

| Tiêu chí | Chi tiết |
|----------|----------|
| **No user login** | Không cần user authorize, chạy tự động |
| **Simple code** | Chỉ cần load credentials file, không cần OAuth flow |
| **Always works** | Không có token expiry, credentials không thay đổi |
| **Background jobs** | Perfect cho automation, cron jobs, server-side processing |

#### Nhược điểm (**QUAN TRỌNG**)

| Vấn đề | Tác động |
|--------|----------|
| **Must share sheet** | User phải **manually share** sheet với service account email (UX xấu) |
| **Security risk** | ⚠️ Credentials embedded trong app → **Ai decompile app đều lấy được** |
| **Single shared sheet** | Tất cả users dùng chung 1 sheet → Không scale, không privacy |
| **No audit trail** | Google Sheets logs theo service account, không biết user nào thao tác |
| **Hard to revoke** | Nếu leak credentials → Phải đổi credentials → Rebuild app → Redeploy toàn bộ users |
| **Credential rotation** | Google khuyến nghị rotate credentials định kỳ → Rebuild app mỗi lần |

#### Security Analysis (Desktop App)

**Scenario: Embed service account trong .exe**

```
Attacker steps:
1. Download AutoTrans.exe
2. Decompile với dnSpy (C#) hoặc strings (Rust)
3. Tìm credentials.json:
   {
     "private_key": "-----BEGIN PRIVATE KEY-----\nMIIE...",
     "client_email": "autotrans@project.iam.gserviceaccount.com"
   }
4. Dùng credentials này để:
   - Access TẤT CẢ sheets đã share với service account
   - Modify/delete data
   - Spam sheets với junk data
   - Phishing: Tạo fake sheets giống real

Impact: TẤT CẢ users bị ảnh hưởng, không thể revoke per-user
```

**Mitigation (Không đủ):**
- ❌ Obfuscation: Vẫn reverse engineering được
- ❌ Encryption: Key phải ở đâu đó trong app → Vẫn lấy được
- ✅ **ONLY solution**: Đừng embed credentials trong client app!

#### Khi nào dùng

✅ **Phù hợp:**
- Backend service/server-side chạy trên server BẠN kiểm soát
- App access 1 sheet CỐ ĐỊNH do admin quản lý
- Internal tool (không distribute công khai)
- Batch processing/scheduled jobs (không có UI)

❌ **KHÔNG phù hợp:**
- Desktop app distribute công khai
- Mobile app
- Browser extension
- Bất kỳ app nào mà attacker có thể decompile

### 3.3. So sánh trực tiếp

| Tiêu chí | OAuth 2.0 | Service Account | Winner |
|----------|-----------|-----------------|--------|
| **Security (Desktop app)** | ✅ Mỗi user riêng token, leak 1 không ảnh hưởng khác | ❌ Credentials chung, leak 1 = leak all | **OAuth 2.0** |
| **User Experience** | ⚠️ Login 1 lần (như Gmail login) | ❌ Phải copy email, share sheet manually | **OAuth 2.0** |
| **Multi-user** | ✅ Perfect, auto per-user isolation | ❌ Shared sheet, không privacy | **OAuth 2.0** |
| **Code complexity** | ⚠️ Phức tạp hơn (OAuth flow, token refresh) | ✅ Đơn giản (load file) | **Service** |
| **Maintenance** | ✅ User tự revoke, không cần rebuild app | ❌ Leak → Phải rebuild & redeploy | **OAuth 2.0** |
| **Desktop app** | ✅ Recommended by Google | ❌ Security risk cao | **OAuth 2.0** |
| **Backend service** | ⚠️ Overkill (không có user) | ✅ Perfect use case | **Service** |
| **Audit trail** | ✅ Logs theo user email | ❌ Logs theo service account | **OAuth 2.0** |
| **Scalability** | ✅ Tự động scale với số user | ❌ Single shared resource | **OAuth 2.0** |

---

## 4. Khuyến nghị cho AutoTrans

### 4.1. Framework Choice

**✅ Decision: Tauri + React + Rust (như hiện tại)**

**Lý do:**

1. **Modern UI requirements**
   - AutoTrans cần modern UI (Material Design, animations)
   - React + Tailwind CSS dễ làm UI đẹp hơn XAML rất nhiều
   - Component-based: Dễ maintain, dễ reuse

2. **Cross-platform potential**
   - Hiện tại: Windows only
   - Tương lai: Mac/Linux users (expats, language learners)
   - Tauri: Write once, deploy everywhere

3. **Distribution**
   - Single .exe file (5MB)
   - Không cần .NET Runtime
   - Auto-update dễ dàng (Tauri built-in)

4. **Performance**
   - Translation cần low latency
   - Rust backend nhanh
   - React frontend smooth animations

**Trade-offs (acceptable):**
- Build time 5-10 phút (vs WPF 30s) → OK vì build 1 lần, distribute nhiều lần
- Learning curve cao hơn → OK vì đã qua phase này rồi

### 4.2. Authentication Choice

**✅ Decision: OAuth 2.0 (như đang implement)**

**Lý do:**

#### Security
```
Scenario: 10,000 users download AutoTrans.exe

OAuth 2.0:
- Mỗi user có token riêng lưu tại %APPDATA%\com.hokha.autotrans\
- 1 user leak token → Chỉ ảnh hưởng user đó
- User revoke → Hết quyền ngay, không cần rebuild app
- Google có abuse detection per user

Service Account:
- 1 credentials file cho 10,000 users
- 1 người leak → 10,000 users bị ảnh hưởng
- Phải revoke toàn bộ → Rebuild → Redeploy 10,000 users
- Google không phát hiện được abuse (1 service account)
```

#### User Experience
```
OAuth 2.0 flow:
1. User: Click "Sign in with Google"
2. Browser: Google login page (familiar UI)
3. User: Click "Allow"
4. App: ✅ Done!

Service Account flow:
1. App: "Copy this email: autotrans@project.iam..."
2. User: Copy email (confusing)
3. User: Mở Google Sheets
4. User: Click Share button
5. User: Paste email
6. User: Click Send
7. App: ✅ Done! (7 steps vs 4 steps)
```

#### Multi-user & Privacy
```
OAuth 2.0:
- User A: Access "English-Vietnamese.sheet" (riêng tư)
- User B: Access "Japanese-English.sheet" (riêng tư)
- Privacy: ✅ Mỗi user data riêng

Service Account:
- User A: Write to "shared-translations.sheet"
- User B: Write to "shared-translations.sheet"
- Privacy: ❌ Tất cả user cùng sheet
- Risk: User A có thể xem/sửa data của User B
```

### 4.3. Hybrid Approach (Optional - Future)

Nếu cần shared resources trong tương lai:

```rust
// OAuth 2.0: User's personal data
pub struct UserSheetsService {
    oauth: OAuthManager,  // Current implementation
}

impl UserSheetsService {
    // User's translation history
    pub async fn save_translation(&self, src: &str, dst: &str) {
        // Write to user's personal sheet
    }
}

// Service Account: Shared dictionary (read-only)
pub struct SharedDictionaryService {
    service_account: ServiceAccountAuth,
}

impl SharedDictionaryService {
    // Shared dictionary (admin-curated, public)
    pub async fn lookup_word(&self, word: &str) -> Option<Translation> {
        // Read from shared dictionary sheet
        // Safe: Read-only, public data, admin-managed
    }
}

// Main app
pub struct TranslationApp {
    user_sheets: UserSheetsService,         // OAuth 2.0
    shared_dict: SharedDictionaryService,   // Service Account
}
```

**Khi nào dùng hybrid:**
- Có shared dictionary do bạn maintain (read-only)
- Dictionary này public, không nhạy cảm
- Service account chỉ có READ permission

### 4.4. Implementation Status

**✅ Completed (OAuth 2.0 flow):**
```
Files:
- new/src-tauri/src/services/license/oauth_new.rs    (OAuth manager)
- new/src-tauri/src/services/license/oauth_sheets.rs (Sheets API)
- new/src-tauri/src/commands/license.rs              (Commands)
- new/src/components/SettingsWindow.tsx              (UI)

Status: Working ✅
```

**🔧 Optimization needed:**
- [ ] Handle token refresh edge cases
- [ ] Offline mode (cache data locally)
- [ ] Better error messages cho user
- [ ] Retry logic cho network failures

**📋 Future enhancements:**
- [ ] Multiple Google accounts support
- [ ] Export/import settings
- [ ] Shared dictionary (optional, service account)

---

## 5. Tài liệu tham khảo

### Framework Resources

**Tauri:**
- Official Docs: https://tauri.app/
- GitHub: https://github.com/tauri-apps/tauri
- Discord: https://discord.com/invite/tauri

**Rust:**
- The Book: https://doc.rust-lang.org/book/
- Rust by Example: https://doc.rust-lang.org/rust-by-example/
- Cargo Book: https://doc.rust-lang.org/cargo/

**React:**
- Official Docs: https://react.dev/
- Tailwind CSS: https://tailwindcss.com/

### OAuth & Google Sheets

**OAuth 2.0:**
- Google OAuth Docs: https://developers.google.com/identity/protocols/oauth2
- RFC 6749 (OAuth 2.0): https://datatracker.ietf.org/doc/html/rfc6749
- PKCE Extension: https://oauth.net/2/pkce/

**Google Sheets API:**
- REST API: https://developers.google.com/sheets/api/reference/rest
- Rust client: https://docs.rs/google-sheets4/
- OAuth library: https://docs.rs/yup-oauth2/

**Security Best Practices:**
- OWASP OAuth Security: https://cheatsheetseries.owasp.org/cheatsheets/OAuth2_Security_Cheat_Sheet.html
- Google Security Guidelines: https://developers.google.com/identity/protocols/oauth2/security-best-practices

---

## 6. Decision Log

| Date | Decision | Reason |
|------|----------|--------|
| 2025-11-29 | Use Tauri/React/Rust | Cross-platform, modern UI, performance |
| 2025-11-29 | Use OAuth 2.0 (not Service Account) | Security, multi-user, UX |
| 2025-11-29 | Single Google account per user | Simplicity, most users have 1 account |
| 2025-11-29 | Store tokens in %APPDATA% | Windows standard, per-user isolation |

---

## 7. FAQs

### Q1: Tại sao không dùng Electron thay vì Tauri?

**A:** Electron (Chromium + Node.js) nặng hơn nhiều:
- Electron app: 100-200MB (bundle full Chromium)
- Tauri app: 3-5MB (dùng system WebView)
- Memory: Electron 200-500MB, Tauri 30-50MB

### Q2: Build Rust quá chậm, có cách nào tăng tốc?

**A:** Yes, nhiều cách:
```bash
# 1. Sử dụng lld linker (nhanh hơn 2-3x)
# Cargo.toml
[profile.dev]
linker = "lld"

# 2. Incremental compilation (default enabled)
# Chỉ compile phần thay đổi

# 3. Sccache (cache compilation across projects)
cargo install sccache
export RUSTC_WRAPPER=sccache

# 4. Parallel compilation (default: CPU cores)
# Có thể tăng nếu có RAM đủ:
export CARGO_BUILD_JOBS=16
```

### Q3: OAuth 2.0 có bảo mật hơn Service Account thật không?

**A:** Trong context của **desktop app PUBLIC**, YES tuyệt đối:

| Attack Vector | OAuth 2.0 | Service Account |
|---------------|-----------|-----------------|
| Decompile app | Không có credentials | ✅ Lấy được credentials |
| 1 user compromised | Chỉ ảnh hưởng user đó | ✅ Ảnh hưởng TẤT CẢ users |
| Credential rotation | Không cần (user revoke) | Phải rebuild app |
| Google abuse detection | Per-user tracking | Single account (khó detect) |

### Q4: Khi nào nên migrate từ WPF sang Tauri?

**A:** Migrate khi:
- ✅ Cần cross-platform
- ✅ UI hiện tại lỗi thời, khó maintain
- ✅ Binary size quan trọng (distribute qua web)
- ✅ Team có skills React/web
- ✅ Có thời gian đầu tư (3-6 tháng cho medium app)

KHÔNG migrate khi:
- ❌ App phức tạp, nhiều Win32 interop
- ❌ Team chỉ biết C#/XAML
- ❌ Build time critical (CI/CD chạy mỗi commit)
- ❌ Enterprise app tied to .NET ecosystem

### Q5: Có thể dùng C# backend thay vì Rust không?

**A:** Technically yes (Tauri CLI hỗ trợ), nhưng mất ưu điểm:
- ❌ Cần .NET Runtime → Binary lớn lại
- ❌ Mất performance advantage
- ❌ Cross-platform phức tạp hơn (.NET 6+ required)
- ✅ Nếu PHẢI dùng C#: Xem xét Electron.NET hoặc Avalonia UI

---

**Document maintained by: hokha**  
**Last updated: 2025-11-29**  
**Version: 1.0**
