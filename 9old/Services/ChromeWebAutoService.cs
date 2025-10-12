using cutV.Models;
using cutV.Services.WebsiteStrategies;
using OpenQA.Selenium;
using SeleniumUndetectedChromeDriver;
using Serilog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace cutV.Services
{
    /// <summary>
    /// Service tự động hóa tương tác với các website AI bằng Selenium UndetectedChromeDriver
    /// Hỗ trợ nhiều website: Gemini, LMArena, ChatGPT, v.v.
    /// Sử dụng UndetectedChromeDriver để bypass bot detection (Cloudflare, reCAPTCHA)
    /// </summary>
    public class ChromeWebAutoService : IWebAutoService
    {
        private UndetectedChromeDriver? _driver;
        private ConnectionStatus _status = ConnectionStatus.Unknown;
        private readonly ILogger _logger;
        private const string GEMINI_URL = "https://gemini.google.com";
        private string? _initialUrl; // Lưu URL gốc khi khởi tạo (để quay lại khi dừng)

        /// <summary>
        /// Orchestrator để check MCP status (optional, set từ ViewModel)
        /// </summary>
        public McpOrchestrator? Orchestrator { get; set; }

        public bool IsInitialized => _driver != null && IsDriverAlive();

        public ChromeWebAutoService()
        {
            _logger = Log.ForContext<ChromeWebAutoService>();
        }

        /// <summary>
        /// Kiểm tra driver còn sống không (Browser còn chạy không)
        /// ⚠️ QUAN TRỌNG: Method này có synchronous call (_driver.Url)
        /// Chỉ nên gọi từ background thread hoặc async context
        /// </summary>
        private bool IsDriverAlive()
        {
            if (_driver == null) return false;

            try
            {
                // ⚠️ SYNCHRONOUS CALL: Có thể block thread
                // Thử truy cập một property đơn giản để check connection
                var _ = _driver.Url;
                return true;
            }
            catch
            {
                // Nếu lỗi → driver đã chết (Browser đã tắt)
                _logger.Warning("⚠️ Driver không còn hoạt động (Browser đã tắt)");
                return false;
            }
        }

        public async Task<bool> InitializeAsync(string browser, bool showBrowser, string? initialUrl = null, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.Information("🚀 Khởi tạo Web Auto Service - Browser: {Browser}, Show: {Show}, URL: {Url}", browser, showBrowser, initialUrl ?? "default");

                // 🔍 DEBUG: Log driver state TRƯỚC khi check
                _logger.Information("🔍 DEBUG INIT: _driver is null? {IsNull}", _driver == null);
                
                // ℹ️ LƯU Ý: UndetectedChromeDriver KHÔNG thể connect vào Chrome đã mở thủ công
                // Chỉ có thể reuse Chrome do APP TẠO RA từ lần chạy trước
                
                // ✅ KIỂM TRA DRIVER CŨ: Nếu còn sống thì REUSE, không cần tạo mới
                if (_driver != null)
                {
                    var isAlive = IsDriverAlive();
                    _logger.Information("🔍 DEBUG INIT: Driver not null, IsDriverAlive = {IsAlive}", isAlive);
                    
                    if (isAlive)
                    {
                        _logger.Information("♻️ Chrome đã chạy, reuse driver hiện tại (không tạo mới)");
                        _initialUrl = initialUrl; // Cập nhật URL mới
                        _status = ConnectionStatus.Connected;
                    
                        // Navigate đến URL mới nếu cần
                        if (!string.IsNullOrEmpty(initialUrl) && _driver.Url != initialUrl)
                        {
                            _logger.Information("🔄 Navigate đến URL mới: {Url}", initialUrl);
                            _driver.Navigate().GoToUrl(initialUrl);
                            await Task.Delay(1500, cancellationToken); // Đợi page load
                        }
                        
                        return true; // Reuse thành công
                    }
                    else
                    {
                        _logger.Information("⚠️ Driver not null nhưng đã chết, sẽ dọn dẹp và tạo mới");
                    }
                }

                // Dọn dẹp driver cũ nếu có (nhưng đã chết)
                if (_driver != null)
                {
                    _logger.Information("🧹 Dọn dẹp driver cũ (đã chết) trước khi khởi tạo mới");
                    try
                    {
                        _driver.Quit();
                        _driver.Dispose();
                    }
                    catch (Exception ex)
                    {
                        _logger.Warning(ex, "⚠️ Lỗi khi dọn dẹp driver cũ (bỏ qua)");
                    }
                    _driver = null;
                }

                _status = ConnectionStatus.Connecting;

                // QUAN TRỌNG: Dùng CHUNG 1 PROFILE cho tất cả website
                // Lý do: Gemini và LMArena có thể dùng chung profile, không cần tách riêng
                // Lưu profile vào %LOCALAPPDATA%\cutV\chrome-profile\
                var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var userDataDir = Path.Combine(
                    localAppData,
                    "cutV",
                    "chrome-profile",
                    "UndetectedProfile_Shared" // Profile chung cho tất cả website
                );

                _logger.Information("📁 Sử dụng profile chung: {Profile}", userDataDir);

                // Kiểm tra và tạo thư mục nếu chưa có
                try
                {
                    Directory.CreateDirectory(userDataDir);
                    _logger.Information("📁 Browser profile: {Profile}", userDataDir);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "❌ Không thể tạo thư mục browser profile");
                    throw;
                }

                // ========== KHỞI TẠO UNDETECTED CHROME DRIVER ==========
                _logger.Information("🔄 Đang khởi tạo UndetectedChromeDriver...");
                _logger.Information("(Lần đầu sẽ tải ChromeDriver, có thể mất vài giây)");

                // Auto download ChromeDriver nếu chưa có
                var driverExecutablePath = await new ChromeDriverInstaller().Auto();
                _logger.Information("ChromeDriver path: {Path}", driverExecutablePath);

                // ⚡ CRITICAL FIX: Chạy UndetectedChromeDriver.Create() trên background thread
                // để KHÔNG BLOCK UI thread (tránh app đơ khi khởi động Chrome)
                _logger.Information("⚡ Khởi tạo Chrome trên background thread để tránh block UI...");

                // ✅ HỖ TRỢ CANCELLATION: Wrap Task.Run với CancellationToken + Timeout
                var createTask = Task.Run(() =>
                {
                    // Tạo UndetectedChromeDriver với user-data-dir
                    // hideCommandPromptWindow: true - Ẩn cửa sổ console
                    // KHÔNG truyền options → Để Chrome tự quản lý window state qua profile
                    return UndetectedChromeDriver.Create(
                        driverExecutablePath: driverExecutablePath,
                        hideCommandPromptWindow: true,
                        userDataDir: userDataDir // Chỉ định thư mục profile
                    );
                }, cancellationToken);

                // ✅ TIMEOUT: Đợi tối đa 45 giây (hoặc bị cancel)
                using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(45));
                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

                try
                {
                    // Đợi task hoàn thành, bị cancel, hoặc timeout
                    _driver = await createTask.WaitAsync(linkedCts.Token);
                }
                catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
                {
                    // Timeout (không phải user cancel)
                    _logger.Error("❌ Timeout khi khởi tạo Chrome (quá 45 giây)");
                    throw new TimeoutException("Chrome initialization timed out after 45 seconds");
                }

                _logger.Information("✅ UndetectedChromeDriver khởi tạo thành công!");

                // ========== SET WINDOW SIZE ==========
                // ⚠️ UndetectedChromeDriver không tự lưu window state như ChromeDriver
                // → Phải set size cố định để tránh mở toàn màn hình
                // Sử dụng width tối thiểu x 720 để tiết kiệm không gian màn hình
                try
                {
                    if (!showBrowser)
                    {
                        // Nếu không hiển thị browser, minimize luôn
                        _driver.Manage().Window.Minimize();
                        _logger.Information("✅ Minimized window (showBrowser=false)");
                    }
                    else
                    {
                        // Set size nhỏ: width tối thiểu (500px) x 720px
                        _driver.Manage().Window.Size = new System.Drawing.Size(500, 720);
                        _logger.Information("✅ Set window size: 500x720 (compact size)");
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warning(ex, "⚠️ Không thể set window size (bỏ qua)");
                }

                // Set implicit wait
                _driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(2);

                // ========== STEALTH: OVERRIDE navigator.webdriver ==========
                // CRITICAL: Fake navigator.webdriver = undefined (thay vì true)
                try
                {
                    var jsExecutor = (IJavaScriptExecutor)_driver;
                    jsExecutor.ExecuteScript(@"
                        // Override navigator.webdriver
                        Object.defineProperty(navigator, 'webdriver', {
                            get: () => undefined
                        });

                        // Override navigator.plugins
                        Object.defineProperty(navigator, 'plugins', {
                            get: () => [
                                {name: 'Chrome PDF Plugin', filename: 'internal-pdf-viewer', description: 'Portable Document Format'},
                                {name: 'Chrome PDF Viewer', filename: 'mhjfbmdgcfjbbpaeojofohoefgiehjai', description: ''},
                                {name: 'Native Client', filename: 'internal-nacl-plugin', description: ''}
                            ]
                        });

                        // Override navigator.languages
                        Object.defineProperty(navigator, 'languages', {
                            get: () => ['vi-VN', 'vi', 'en-US', 'en']
                        });

                        // Override permissions
                        const originalQuery = window.navigator.permissions.query;
                        window.navigator.permissions.query = (parameters) => (
                            parameters.name === 'notifications' ?
                                Promise.resolve({ state: Notification.permission }) :
                                originalQuery(parameters)
                        );

                        // Fake chrome runtime
                        window.chrome = {
                            runtime: {}
                        };
                    ");
                    _logger.Information("✅ STEALTH: Injected anti-detection scripts");
                }
                catch (Exception ex)
                {
                    _logger.Warning(ex, "⚠️ Failed to inject anti-detection scripts");
                }

                // Nếu có initialUrl, mở luôn thay vì để about:blank
                if (!string.IsNullOrEmpty(initialUrl))
                {
                    _logger.Information("🌐 Mở trực tiếp tại URL: {Url}", initialUrl);
                    _driver.Navigate().GoToUrl(initialUrl);

                    // Lưu URL gốc để quay lại khi dừng (cho LMArena)
                    _initialUrl = initialUrl;

                    // CLOUDFLARE BYPASS: Wait for challenge (giảm từ 5s → 2s vì dùng UndetectedChrome)
                    _logger.Information("⏸️ Chờ page load...");
                    await Task.Delay(2000);

                    var title = _driver.Title;
                    _logger.Information("📄 Page title: {Title}", title);

                    if (title.Contains("Just a moment") || title.Contains("Cloudflare"))
                    {
                        _logger.Warning("⚠️ Phát hiện Cloudflare, chờ thêm 5s...");
                        await Task.Delay(5000);
                    }
                }

                _logger.Information("✅ Page khởi tạo thành công");

                _status = ConnectionStatus.Connected;
                _logger.Information("✅ Khởi tạo Web Auto Service thành công (UNDETECTED CHROME MODE)");

                return true;
            }
            catch (OperationCanceledException)
            {
                _logger.Warning("⚠️ Khởi tạo Chrome bị hủy bởi người dùng");
                _status = ConnectionStatus.Error;

                // Dọn dẹp driver nếu đã tạo một phần
                if (_driver != null)
                {
                    try
                    {
                        _driver.Quit();
                        _driver.Dispose();
                    }
                    catch { }
                    _driver = null;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi khởi tạo Chrome Service");
                _status = ConnectionStatus.Error;
                return false;
            }
        }

        public async Task<bool> OpenGeminiAsync(string? targetUrl = null)
        {
            try
            {
                if (_driver == null)
                {
                    _logger.Warning("⚠️ Driver chưa được khởi tạo");
                    return false;
                }

                var url = targetUrl ?? GEMINI_URL;
                _logger.Information("🌐 Mở trang: {Url}", url);

                // Navigate với GoToUrl
                _driver.Navigate().GoToUrl(url);

                // STEALTH: Random delay giống user thật (3-5 giây)
                var random = new Random();
                var delay = random.Next(3000, 5000);
                _logger.Information("⏸️ STEALTH: Đợi trang load ({Delay}ms)...", delay);
                await Task.Delay(delay);

                // STEALTH: Scroll ngẫu nhiên để giả lập user
                try
                {
                    var jsExecutor = (IJavaScriptExecutor)_driver;
                    var scrollAmount = random.Next(100, 300);
                    jsExecutor.ExecuteScript($"window.scrollBy(0, {scrollAmount});");
                    await Task.Delay(random.Next(500, 1000));
                    jsExecutor.ExecuteScript("window.scrollTo(0, 0);");
                    _logger.Information("✅ STEALTH: Simulated user scroll");
                }
                catch (Exception ex)
                {
                    _logger.Warning(ex, "⚠️ Failed to simulate scroll");
                }

                _logger.Information("✅ Đã mở trang");
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi mở trang");
                _status = ConnectionStatus.Error;
                return false;
            }
        }

        public string? GetCurrentUrl()
        {
            if (_driver == null) return null;
            try
            {
                return _driver.Url;
            }
            catch
            {
                return null;
            }
        }

        public async Task<string?> GetCurrentUrlAsync()
        {
            if (_driver == null) return null;
            try
            {
                return await Task.Run(() => _driver.Url);
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> SendPromptAsync(string prompt, CancellationToken cancellationToken = default)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_driver == null)
                {
                    _logger.Warning("⚠️ Driver chưa được khởi tạo");
                    return false;
                }

                // 🔍 LOG CHI TIẾT: Hiển thị prompt đang gửi
                var promptPreview = prompt.Length > 200 ? prompt.Substring(0, 200) + "..." : prompt;
                _logger.Information("🔍 SENDING PROMPT ({Length} chars): {Preview}", prompt.Length, promptPreview);

                // Tìm tên file trong prompt
                var fileMatch = System.Text.RegularExpressions.Regex.Match(prompt, @"Part\d+\.srt");
                if (fileMatch.Success)
                {
                    _logger.Information("🔍 DETECTED FILE IN PROMPT: {File}", fileMatch.Value);
                }

                if (string.IsNullOrWhiteSpace(prompt))
                {
                    _logger.Warning("⚠️ Prompt rỗng");
                    return false;
                }

                // ✅ CHẠY TẤT CẢ SELENIUM CALLS TRÊN BACKGROUND THREAD để tránh block UI
                return await Task.Run(async () =>
                {
                    var startTime = DateTime.Now;
                    _logger.Information("📤 Gửi prompt (độ dài: {Length})", prompt.Length);

                    // ✅ SỬ DỤNG STRATEGY PATTERN: Lấy selectors từ strategy
                    var currentUrl = _driver.Url;
                    var strategy = WebsiteStrategyFactory.GetStrategy(currentUrl);
                    _logger.Information("🌐 Website: {Website}", strategy.WebsiteName);

                // ========== BƯỚC 1: TÌM INPUT BOX ==========
                _logger.Information("🔍 [1/4] Tìm input box...");
                var findInputStart = DateTime.Now;

                IWebElement? inputBox = null;
                var inputSelectors = strategy.GetInputSelectors();
                string? successfulSelector = null;

                int selectorIndex = 0;
                foreach (var selector in inputSelectors)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    selectorIndex++;
                    var selectorStart = DateTime.Now;
                    try
                    {
                        _logger.Information("🔍 Thử selector #{Index}/{Total}: {Selector}",
                            selectorIndex, inputSelectors.Count, selector);
                        var elements = _driver.FindElements(selector);
                        _logger.Information("   📊 Tìm thấy {Count} elements với selector #{Index}", elements.Count, selectorIndex);

                        if (elements.Count > 0)
                        {
                            // Tìm element visible đầu tiên
                            int elementIndex = 0;
                            foreach (var element in elements)
                            {
                                elementIndex++;
                                try
                                {
                                    var tagName = element.TagName;
                                    var displayed = element.Displayed;
                                    var enabled = element.Enabled;
                                    var textLength = element.Text?.Length ?? 0;
                                    var text = element.Text?.Substring(0, Math.Min(50, textLength));

                                    // ✅ LOG CHI TIẾT: Thêm class, id, contenteditable
                                    var className = element.GetAttribute("class") ?? "";
                                    var id = element.GetAttribute("id") ?? "";
                                    var contentEditable = element.GetAttribute("contenteditable") ?? "";
                                    var role = element.GetAttribute("role") ?? "";

                                    _logger.Information("   🔍 Element #{ElemIndex}: Tag={Tag}, Class='{Class}', ID='{Id}', ContentEditable='{CE}', Role='{Role}', Displayed={Disp}, Enabled={Enab}, Text='{Text}'",
                                        elementIndex, tagName, className, id, contentEditable, role, displayed, enabled, text);

                                    if (displayed && enabled)
                                    {
                                        inputBox = element;
                                        successfulSelector = selector.ToString();
                                        _logger.Information("✅✅✅ THÀNH CÔNG: Tìm thấy input box với selector #{Index}/{Total}, element #{ElemIndex} (mất {Ms}ms)",
                                            selectorIndex, inputSelectors.Count, elementIndex, (DateTime.Now - selectorStart).TotalMilliseconds);
                                        _logger.Information("✅✅✅ SELECTOR THÀNH CÔNG: {Selector}", successfulSelector);
                                        _logger.Information("✅✅✅ ELEMENT INFO: Tag={Tag}, Class='{Class}', ID='{Id}', ContentEditable='{CE}', Role='{Role}'",
                                            tagName, className, id, contentEditable, role);
                                        break;
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _logger.Warning("   ⚠️ Lỗi khi kiểm tra element #{ElemIndex}: {Error}", elementIndex, ex.Message);
                                }
                            }

                            if (inputBox != null)
                                break;
                        }
                        else
                        {
                            _logger.Warning("   ❌ Selector #{Index} không tìm thấy element nào", selectorIndex);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.Warning("❌ Selector #{Index} fail: {Message}", selectorIndex, ex.Message);
                        continue;
                    }
                }

                if (inputBox == null)
                {
                    _logger.Error("❌❌❌ THẤT BẠI: Không tìm thấy input box sau khi thử {Count} selectors (mất {Ms}ms)",
                        inputSelectors.Count, (DateTime.Now - findInputStart).TotalMilliseconds);
                    return false;
                }

                // ========== BƯỚC 2: ĐIỀN PROMPT ==========
                _logger.Information("⌨️ [2/4] Nhập text...");
                var typeStart = DateTime.Now;

                // STEALTH: Focus vào input box trước
                try
                {
                    var js = (IJavaScriptExecutor)_driver;
                    js.ExecuteScript("arguments[0].focus();", inputBox);
                    await Task.Delay(new Random().Next(200, 500), cancellationToken);
                    _logger.Information("✅ STEALTH: Focused input box");
                }
                catch { }

                // Điền prompt - Dùng JavaScript để set value
                try
                {
                    var js = (IJavaScriptExecutor)_driver;
                    var tagName = inputBox.TagName.ToLower();
                    var className = inputBox.GetAttribute("class") ?? "";
                    var contentEditable = inputBox.GetAttribute("contenteditable") ?? "";

                    _logger.Information("📝 INPUT ELEMENT INFO:");
                    _logger.Information("   - TagName: {TagName}", tagName);
                    _logger.Information("   - Class: {Class}", className);
                    _logger.Information("   - ContentEditable: {CE}", contentEditable);

                    if (tagName == "textarea" || tagName == "input")
                    {
                        // Cho textarea/input: Dùng .value
                        _logger.Information("📝 ✅ PHƯƠNG PHÁP: {TagName} - Dùng .value", tagName);
                        js.ExecuteScript("arguments[0].value = arguments[1];", inputBox, prompt);
                    }
                    else
                    {
                        // Cho contenteditable div (Gemini): Dùng .textContent
                        _logger.Information("📝 ✅ PHƯƠNG PHÁP: {TagName} contenteditable - Dùng .textContent", tagName);
                        js.ExecuteScript("arguments[0].textContent = arguments[1];", inputBox, prompt);
                    }

                    // Trigger input event để website nhận biết
                    _logger.Information("📝 Triggering input/change events...");
                    js.ExecuteScript(@"
                        arguments[0].dispatchEvent(new Event('input', { bubbles: true }));
                        arguments[0].dispatchEvent(new Event('change', { bubbles: true }));
                    ", inputBox);

                    _logger.Information("✅✅✅ NHẬP TEXT THÀNH CÔNG bằng JavaScript (mất {Ms}ms)", (DateTime.Now - typeStart).TotalMilliseconds);
                }
                catch (Exception jsEx)
                {
                    // Fallback: Loại bỏ emoji và dùng SendKeys
                    _logger.Warning(jsEx, "⚠️⚠️⚠️ JavaScript input THẤT BẠI, falling back to SendKeys without emoji");
                    try
                    {
                        // Loại bỏ emoji (chỉ giữ ký tự BMP)
                        var cleanPrompt = System.Text.RegularExpressions.Regex.Replace(prompt, @"[^\u0000-\uFFFF]", "");
                        inputBox.Clear();
                        inputBox.SendKeys(cleanPrompt);
                        _logger.Information("✅ Nhập xong bằng SendKeys (đã loại bỏ emoji, mất {Ms}ms)", (DateTime.Now - typeStart).TotalMilliseconds);
                    }
                    catch (Exception sendKeysEx)
                    {
                        _logger.Error(sendKeysEx, "❌❌❌ SendKeys cũng THẤT BẠI");
                        throw;
                    }
                }

                // STEALTH: Random delay trước khi click Send
                var random = new Random();
                var delay = random.Next(500, 1000);
                _logger.Information("⏸️ STEALTH: Delay {Delay}ms trước khi click Send...", delay);
                await Task.Delay(delay, cancellationToken);

                // ========== BƯỚC 3: TÌM VÀ CLICK SEND BUTTON ==========
                _logger.Information("🔍 [3/4] Tìm nút Send...");
                var findButtonStart = DateTime.Now;

                IWebElement? sendButton = null;
                var buttonSelectors = strategy.GetSendButtonSelectors();
                string? successfulButtonSelector = null;

                int buttonIndex = 0;
                foreach (var selector in buttonSelectors)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    buttonIndex++;
                    var selectorStart = DateTime.Now;
                    try
                    {
                        _logger.Information("🔍 Thử button selector #{Index}/{Total}: {Selector}",
                            buttonIndex, buttonSelectors.Count, selector);
                        var elements = _driver.FindElements(selector);
                        _logger.Information("   📊 Tìm thấy {Count} button elements với selector #{Index}", elements.Count, buttonIndex);

                        if (elements.Count > 0)
                        {
                            // Tìm element visible và enabled đầu tiên
                            int elemIndex = 0;
                            foreach (var element in elements)
                            {
                                elemIndex++;
                                try
                                {
                                    var displayed = element.Displayed;
                                    var enabled = element.Enabled;
                                    var className = element.GetAttribute("class") ?? "";
                                    var ariaLabel = element.GetAttribute("aria-label") ?? "";
                                    var text = element.Text ?? "";

                                    _logger.Information("   🔍 Button #{ElemIndex}: Class='{Class}', AriaLabel='{Aria}', Text='{Text}', Displayed={Disp}, Enabled={Enab}",
                                        elemIndex, className, ariaLabel, text, displayed, enabled);

                                    if (displayed && enabled)
                                    {
                                        sendButton = element;
                                        successfulButtonSelector = selector.ToString();
                                        _logger.Information("✅✅✅ THÀNH CÔNG: Tìm thấy nút Send với selector #{Index}/{Total}, element #{ElemIndex} (mất {Ms}ms)",
                                            buttonIndex, buttonSelectors.Count, elemIndex, (DateTime.Now - selectorStart).TotalMilliseconds);
                                        _logger.Information("✅✅✅ BUTTON SELECTOR THÀNH CÔNG: {Selector}", successfulButtonSelector);
                                        _logger.Information("✅✅✅ BUTTON INFO: Class='{Class}', AriaLabel='{Aria}', Text='{Text}'",
                                            className, ariaLabel, text);
                                        break;
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _logger.Warning("   ⚠️ Lỗi khi kiểm tra button #{ElemIndex}: {Error}", elemIndex, ex.Message);
                                }
                            }

                            if (sendButton != null)
                                break;
                        }
                        else
                        {
                            _logger.Warning("   ❌ Button selector #{Index} không tìm thấy element nào", buttonIndex);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.Warning("❌ Button selector #{Index} fail: {Message}", buttonIndex, ex.Message);
                        continue;
                    }
                }

                if (sendButton == null)
                {
                    // Thử gửi bằng Enter
                    _logger.Warning("⚠️⚠️⚠️ Không tìm thấy Send button sau khi thử {Count} selectors, thử Enter", buttonSelectors.Count);
                    inputBox.SendKeys(Keys.Enter);
                    _logger.Information("✅ Đã gửi bằng Enter key");
                }
                else
                {
                    _logger.Information("🖱️ [4/4] Click nút Send...");
                    var clickStart = DateTime.Now;

                    try
                    {
                        // Thử click thông thường trước
                        _logger.Information("🖱️ Thử click thông thường...");
                        sendButton.Click();
                        _logger.Information("✅✅✅ CLICK THÀNH CÔNG (mất {Ms}ms)", (DateTime.Now - clickStart).TotalMilliseconds);
                    }
                    catch (ElementClickInterceptedException ex)
                    {
                        // Nếu bị che (quảng cáo, overlay), dùng JavaScript click
                        _logger.Warning("⚠️⚠️⚠️ Button bị che, thử JavaScript click: {Message}", ex.Message.Substring(0, Math.Min(100, ex.Message.Length)));
                        ((IJavaScriptExecutor)_driver).ExecuteScript("arguments[0].click();", sendButton);
                        _logger.Information("✅✅✅ JAVASCRIPT CLICK THÀNH CÔNG (mất {Ms}ms)", (DateTime.Now - clickStart).TotalMilliseconds);
                    }
                }

                    var totalTime = (DateTime.Now - startTime).TotalMilliseconds;
                    _logger.Information("✅ Đã gửi prompt (tổng: {Ms}ms)", totalTime);

                    return true;
                }, cancellationToken); // Đóng Task.Run()
            }
            catch (OperationCanceledException)
            {
                _logger.Information("ℹ️ Gửi prompt đã bị hủy bởi người dùng");
                throw;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi gửi prompt");
                return false;
            }
        }

        public async Task<string> GetResponseAsync(CancellationToken cancellationToken = default)
        {
            return await GetResponseAsync(null, cancellationToken);
        }

        public async Task<string> GetResponseAsync(string? originalPrompt, CancellationToken cancellationToken = default)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_driver == null)
                {
                    _logger.Warning("⚠️ Driver chưa được khởi tạo");
                    return string.Empty;
                }

                var overallStart = DateTime.Now;
                _logger.Information("⏳ Đợi response...");

                // ========== BIẾN TRACKING CHO RETRY LOGIC ==========
                int retryWithoutRefresh = 0;
                const int MAX_RETRY_WITHOUT_REFRESH = 2;
                _logger.Information("🔄 Retry logic: Tối đa {Max} lần gửi lại trước khi làm mới trang", MAX_RETRY_WITHOUT_REFRESH);

                // ✅ CHẠY TRÊN BACKGROUND THREAD để tránh block UI
                var (originalTimeout, strategy, oldResponseJson) = await Task.Run(() =>
                {
                    // Giảm ImplicitWait tạm thời để polling nhanh hơn
                    var origTimeout = _driver.Manage().Timeouts().ImplicitWait;
                    _driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromMilliseconds(500);

                    // ✅ SỬ DỤNG STRATEGY PATTERN: Lấy selectors từ strategy
                    var url = _driver.Url;
                    var strat = WebsiteStrategyFactory.GetStrategy(url);
                    _logger.Information("🌐 Website: {Website}", strat.WebsiteName);

                    // ========== BƯỚC 1: LẤY RESPONSE CŨ (NẾU CÓ) ==========
                    string oldJson = string.Empty;
                    try
                    {
                        var contentSelectors = strat.GetResponseContentSelectors();
                        _logger.Information("🔍 [RESPONSE CONTENT] Tìm response cũ với {Count} selectors...", contentSelectors.Count);

                        int selectorIndex = 0;
                        foreach (var selector in contentSelectors)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            selectorIndex++;
                            try
                            {
                                _logger.Information("🔍 [RESPONSE] Thử selector #{Index}/{Total}: {Selector}",
                                    selectorIndex, contentSelectors.Count, selector);
                                var elements = _driver.FindElements(selector);
                                _logger.Information("   📊 Tìm thấy {Count} response elements với selector #{Index}", elements.Count, selectorIndex);

                                if (elements.Count > 0)
                                {
                                    var lastElement = elements[elements.Count - 1];
                                    var oldResponse = lastElement.Text?.Trim() ?? string.Empty;
                                    if (!string.IsNullOrEmpty(oldResponse))
                                    {
                                        // Extract JSON từ oldResponse (bỏ qua thinking text)
                                        int jsonStart = oldResponse.IndexOf('{');
                                        if (jsonStart >= 0)
                                        {
                                            oldJson = oldResponse.Substring(jsonStart).Trim();
                                            _logger.Information("✅✅✅ [RESPONSE] SELECTOR THÀNH CÔNG: {Selector}", selector);
                                            _logger.Information("📌 Lưu JSON cũ: {Length} chars - Preview: {Preview}",
                                                oldJson.Length, oldJson.Length > 100 ? oldJson.Substring(0, 100) + "..." : oldJson);
                                        }
                                        break;
                                    }
                                }
                                else
                                {
                                    _logger.Information("   ❌ Selector #{Index} không tìm thấy elements", selectorIndex);
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.Warning("   ⚠️ Selector #{Index} lỗi: {Message}", selectorIndex, ex.Message);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.Warning("⚠️ Không lấy được response cũ: {Message}", ex.Message);
                    }

                    return (origTimeout, strat, oldJson);
                }, cancellationToken);

                // ========== BƯỚC 2: ĐỢI RESPONSE CŨ BIẾN MẤT ==========
                if (!string.IsNullOrEmpty(oldResponseJson))
                {
                    _logger.Information("⏸️ Đợi response cũ biến mất...");
                    int waitCount = 0;
                    while (waitCount < 10) // Tối đa 3s
                    {
                        await Task.Delay(300, cancellationToken);
                        waitCount++;

                        // ✅ CHẠY TRÊN BACKGROUND THREAD để tránh block UI
                        var oldResponseStillExists = await Task.Run(() =>
                        {
                            try
                            {
                                var contentSelectors = new List<By>
                                {
                                    By.CssSelector("code[data-test-id='code-content']"),
                                    By.CssSelector("code.code-container"),
                                    By.CssSelector("pre code"),
                                };

                                foreach (var selector in contentSelectors)
                                {
                                    try
                                    {
                                        var elements = _driver.FindElements(selector);
                                        if (elements.Count > 0)
                                        {
                                            var lastElement = elements[elements.Count - 1];
                                            var currentText = lastElement.Text?.Trim() ?? string.Empty;
                                            int jsonStart = currentText.IndexOf('{');
                                            if (jsonStart >= 0)
                                            {
                                                var currentJson = currentText.Substring(jsonStart).Trim();
                                                if (currentJson == oldResponseJson)
                                                {
                                                    return true; // Still exists
                                                }
                                            }
                                        }
                                    }
                                    catch { }
                                }

                                return false; // Not found
                            }
                            catch
                            {
                                return false;
                            }
                        }, cancellationToken);

                        if (!oldResponseStillExists)
                        {
                            _logger.Information("✅ Response cũ đã biến mất sau {Count} lần check ({Ms}ms)",
                                waitCount, waitCount * 300);
                            break;
                        }
                    }

                    if (waitCount >= 10)
                    {
                        _logger.Warning("⚠️ Response cũ vẫn còn sau 3s → Tiếp tục polling");
                    }
                }

                // Delay thêm để AI bắt đầu xử lý
                var initialDelay = TimeSpan.FromMilliseconds(500);
                _logger.Information("⏸️ Delay {Delay}ms để AI bắt đầu xử lý...", initialDelay.TotalMilliseconds);
                await Task.Delay(initialDelay, cancellationToken);
                _logger.Information("✅ Delay hoàn thành, bắt đầu polling...");

                // ========== BƯỚC 3: VÒNG LẶP VÔ TẬN - CHỈ DỪNG KHI THÀNH CÔNG ==========
                _logger.Information("♾️ Bắt đầu vòng lặp vô tận (chỉ dừng khi có JSON hợp lệ hoặc user Stop)");

                while (true) // ♾️ VÒNG LẶP VÔ TẬN
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    // ========== BƯỚC 3.1: POLLING ĐỢI NÚT STOP BIẾN MẤT ==========
                    _logger.Information("🔍 Bắt đầu polling đợi nút Stop biến mất (AI đã xong)...");

                    while (true)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        // Tìm nút Stop/Regenerate - Logic khác nhau cho từng website
                        var aiCompleted = await Task.Run(() =>
                        {
                            try
                            {
                                var currentUrl = _driver.Url;
                                var strategy = WebsiteStrategyFactory.GetStrategy(currentUrl);
                                var stopButtonSelectors = strategy.GetStopButtonSelectors();
                                var isLMArena = strategy.WebsiteName == "LMArena";

                                // Thử từng selector
                                int selectorIndex = 0;
                                foreach (var selector in stopButtonSelectors)
                                {
                                    selectorIndex++;
                                    try
                                    {
                                        var elements = _driver.FindElements(selector);
                                        if (elements.Count > 0)
                                        {
                                            if (isLMArena)
                                            {
                                                // LMArena: Tìm thấy Regenerate → AI đã xong
                                                _logger.Information("✅ [POLLING] Tìm thấy nút Regenerate với selector #{Index}/{Total}: {Selector} → AI đã hoàn thành",
                                                    selectorIndex, stopButtonSelectors.Count, selector);
                                                return true; // AI xong
                                            }
                                            else
                                            {
                                                // Gemini/ChatGPT: Tìm thấy Stop → AI đang generate
                                                _logger.Information("✅ [POLLING] Tìm thấy nút Stop với selector #{Index}/{Total}: {Selector} → AI đang generate",
                                                    selectorIndex, stopButtonSelectors.Count, selector);
                                                return false; // AI chưa xong
                                            }
                                        }
                                    }
                                    catch { }
                                }

                                if (isLMArena)
                                {
                                    // LMArena: Không tìm thấy Regenerate → AI vẫn đang chạy
                                    _logger.Information("🔍 [POLLING] Không tìm thấy nút Regenerate → AI đang generate");
                                    return false; // AI chưa xong
                                }
                                else
                                {
                                    // Gemini/ChatGPT: Không tìm thấy Stop → AI đã xong
                                    _logger.Information("🔍 [POLLING] Không tìm thấy nút Stop → AI đã hoàn thành");
                                    return true; // AI xong
                                }
                            }
                            catch
                            {
                                return false;
                            }
                        }, cancellationToken);

                        if (aiCompleted)
                        {
                            _logger.Information("✅ AI đã hoàn thành → Lấy response");
                            break; // Thoát khỏi polling
                        }

                        // Đợi 2 giây
                        await Task.Delay(2000, cancellationToken);
                    }

                    // ========== BƯỚC 3.2: LẤY RESPONSE ELEMENT ==========
                    var contentSelectors = strategy.GetResponseContentSelectors();
                    _logger.Information("🔍 [RESPONSE CONTENT] Lấy response element với {Count} selectors...", contentSelectors.Count);
                    var allResponseElements = new List<(IWebElement element, int position, string selectorInfo)>();

                    await Task.Run(() =>
                    {
                        int selectorIndex = 0;
                        foreach (var selector in contentSelectors)
                        {
                            selectorIndex++;
                            try
                            {
                                _logger.Information("🔍 [RESPONSE] Thử selector #{Index}/{Total}: {Selector}",
                                    selectorIndex, contentSelectors.Count, selector);
                                var elements = _driver.FindElements(selector);
                                _logger.Information("   📊 Tìm thấy {Count} elements với selector #{Index}", elements.Count, selectorIndex);

                                foreach (var element in elements)
                                {
                                    try
                                    {
                                        var location = element.Location;
                                        var text = element.Text?.Trim() ?? "";

                                        if (!string.IsNullOrWhiteSpace(text) && text.Length > 10)
                                        {
                                            allResponseElements.Add((element, location.Y, $"Selector #{selectorIndex}: {selector}"));
                                            _logger.Information("   ✅ Element hợp lệ: Y={Y}, Length={Length}", location.Y, text.Length);
                                        }
                                    }
                                    catch { }
                                }

                                if (elements.Count > 0)
                                {
                                    _logger.Information("✅✅✅ [RESPONSE] SELECTOR #{Index} THÀNH CÔNG: {Selector}", selectorIndex, selector);
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.Warning("   ⚠️ Selector #{Index} lỗi: {Message}", selectorIndex, ex.Message);
                            }
                        }
                    }, cancellationToken);

                    if (allResponseElements.Count == 0)
                    {
                        _logger.Warning("⚠️ Không tìm thấy response element");
                        await Task.Delay(2000, cancellationToken);
                        continue; // Quay lại vòng lặp chính
                    }

                    // ✅ IN LOG TẤT CẢ RESPONSE ELEMENTS
                    _logger.Information("🔍 Tìm thấy {Count} response elements:", allResponseElements.Count);
                    var sortedElements = allResponseElements.OrderByDescending(e => e.position).ToList();
                    for (int i = 0; i < sortedElements.Count; i++)
                    {
                        var elem = sortedElements[i];
                        var preview = elem.element.Text?.Trim() ?? "";
                        if (preview.Length > 100) preview = preview.Substring(0, 100) + "...";
                        _logger.Information("   Element #{Index} (Y={Y}, {Selector}): {Preview}",
                            i + 1, elem.position, elem.selectorInfo, preview);
                    }

                    // Lấy element mới nhất (Y lớn nhất)
                    var responseElement = sortedElements.First().element;

                    _logger.Information("📄 Chọn response element #1 (Y={Y}, {Selector}) - Element mới nhất",
                        sortedElements.First().position, sortedElements.First().selectorInfo);
                    _logger.Information("✅✅✅ [RESPONSE] SỬ DỤNG: {Selector}", sortedElements.First().selectorInfo);

                    // ========== BƯỚC 3.3: LẤY RAW RESPONSE ==========
                    var rawResponse = await Task.Run(() => responseElement.Text.Trim(), cancellationToken);
                    _logger.Information("📥 Raw response length: {Length}", rawResponse.Length);

                    // ✅ LUÔN IN FULL RESPONSE ĐỂ DEBUG
                    _logger.Information("📝 Full response: {Response}", rawResponse);

                    // ========== BƯỚC 3.4: EXTRACT JSON ==========
                    _logger.Information("🔍 Bắt đầu extract JSON từ response...");
                    var extractedJson = ExtractJsonFromResponse(rawResponse);
                    _logger.Information("🔍 Extracted JSON length: {Length}", extractedJson?.Length ?? 0);
                    if (!string.IsNullOrEmpty(extractedJson))
                    {
                        _logger.Information("📄 Extracted JSON: {Json}", extractedJson);
                    }

                    // ========== BƯỚC 3.5: KIỂM TRA JSON HỢP LỆ ==========
                    if (string.IsNullOrEmpty(extractedJson))
                    {
                        // JSON KHÔNG HỢP LỆ
                        _logger.Warning("⚠️ JSON không hợp lệ");

                        if (retryWithoutRefresh < MAX_RETRY_WITHOUT_REFRESH)
                        {
                            // Gửi lại prompt (KHÔNG làm mới trang)
                            retryWithoutRefresh++;
                            _logger.Warning("🔄 Gửi lại prompt (lần {Count}/{Max}, không làm mới trang)",
                                retryWithoutRefresh, MAX_RETRY_WITHOUT_REFRESH);

                            if (string.IsNullOrEmpty(originalPrompt))
                            {
                                _logger.Error("❌ Không có originalPrompt để gửi lại");
                                return string.Empty;
                            }

                            bool sendSuccess = await SendPromptAsync(originalPrompt, cancellationToken);
                            if (!sendSuccess)
                            {
                                _logger.Error("❌ Không thể gửi lại prompt");
                                return string.Empty;
                            }

                            continue; // Quay lại polling
                        }
                        else
                        {
                            // Đã 2 lần, làm mới trang
                            retryWithoutRefresh = 0; // Reset
                            _logger.Warning("🔄 JSON không hợp lệ sau {Max} lần, làm mới trang",
                                MAX_RETRY_WITHOUT_REFRESH);

                            if (string.IsNullOrEmpty(originalPrompt))
                            {
                                _logger.Error("❌ Không có originalPrompt để gửi lại");
                                return string.Empty;
                            }

                            bool refreshSuccess = await RefreshPageAndResendPromptAsync(
                                originalPrompt, cancellationToken);

                            if (!refreshSuccess)
                            {
                                _logger.Error("❌ Không thể làm mới trang");
                                return string.Empty;
                            }

                            continue; // Quay lại polling
                        }
                    }

                    // ========== BƯỚC 3.6: VALIDATE MCP FORMAT ==========
                    if (!IsValidMcpFormat(extractedJson))
                    {
                        // FORMAT SAI
                        _logger.Warning("⚠️ JSON không đúng MCP format");

                        if (retryWithoutRefresh < MAX_RETRY_WITHOUT_REFRESH)
                        {
                            // Gửi lại prompt (KHÔNG làm mới trang)
                            retryWithoutRefresh++;
                            _logger.Warning("🔄 Gửi lại prompt (lần {Count}/{Max}, không làm mới trang)",
                                retryWithoutRefresh, MAX_RETRY_WITHOUT_REFRESH);

                            if (string.IsNullOrEmpty(originalPrompt))
                            {
                                _logger.Error("❌ Không có originalPrompt để gửi lại");
                                return string.Empty;
                            }

                            bool sendSuccess = await SendPromptAsync(originalPrompt, cancellationToken);
                            if (!sendSuccess)
                            {
                                _logger.Error("❌ Không thể gửi lại prompt");
                                return string.Empty;
                            }

                            continue; // Quay lại polling
                        }
                        else
                        {
                            // Đã 2 lần, làm mới trang
                            retryWithoutRefresh = 0; // Reset
                            _logger.Warning("🔄 Format sai sau {Max} lần, làm mới trang",
                                MAX_RETRY_WITHOUT_REFRESH);

                            if (string.IsNullOrEmpty(originalPrompt))
                            {
                                _logger.Error("❌ Không có originalPrompt để gửi lại");
                                return string.Empty;
                            }

                            bool refreshSuccess = await RefreshPageAndResendPromptAsync(
                                originalPrompt, cancellationToken);

                            if (!refreshSuccess)
                            {
                                _logger.Error("❌ Không thể làm mới trang");
                                return string.Empty;
                            }

                            continue; // Quay lại polling
                        }
                    }

                    // ========== THÀNH CÔNG ==========
                    _logger.Information("✅ Nhận được JSON hợp lệ!");

                    // Khôi phục ImplicitWait
                    await Task.Run(() =>
                    {
                        _driver.Manage().Timeouts().ImplicitWait = originalTimeout;
                    }, cancellationToken);

                    var totalTime = (DateTime.Now - overallStart).TotalMilliseconds;
                    _logger.Information("✅ Lấy response thành công (mất {Ms}ms)", totalTime);

                    return extractedJson;
                } // Kết thúc vòng lặp vô tận
            }
            catch (OperationCanceledException)
            {
                _logger.Information("ℹ️ Lấy response đã bị hủy bởi người dùng");
                throw;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi lấy response");
                return string.Empty;
            }
        }

        // ========== HELPER METHODS ==========

        private string? ExtractJsonFromResponse(string response)
        {
            try
            {
                _logger.Information("🔍 ExtractJsonFromResponse: Input length = {Length}", response.Length);
                _logger.Information("🔍 ExtractJsonFromResponse: Input = {Response}", response);

                // Tìm { đầu tiên
                int jsonStart = response.IndexOf('{');
                if (jsonStart < 0)
                {
                    _logger.Warning("⚠️ Không tìm thấy {{ trong response");
                    _logger.Warning("⚠️ Response content: {Response}", response);
                    return null;
                }

                _logger.Information("🔍 Tìm thấy {{ tại vị trí {Pos}", jsonStart);

                // Tìm } cuối cùng matching với {
                int braceCount = 0;
                int jsonEnd = -1;

                for (int i = jsonStart; i < response.Length; i++)
                {
                    if (response[i] == '{') braceCount++;
                    if (response[i] == '}') braceCount--;

                    if (braceCount == 0)
                    {
                        jsonEnd = i;
                        break;
                    }
                }

                if (jsonEnd < 0)
                {
                    _logger.Warning("⚠️ Không tìm thấy }} matching");
                    return null;
                }

                _logger.Information("🔍 Tìm thấy }} matching tại vị trí {Pos}", jsonEnd);

                // Extract JSON
                string json = response.Substring(jsonStart, jsonEnd - jsonStart + 1);
                _logger.Information("🔍 Extracted JSON string (before fix): {Json}", json);

                // ✅ FIX: Escape single backslash trong path (C:\Users → C:\\Users)
                // Tìm tất cả "path": "C:\..." và thay thế \ thành \\
                json = System.Text.RegularExpressions.Regex.Replace(
                    json,
                    @"""path""\s*:\s*""([^""]+)""",
                    match =>
                    {
                        var originalPath = match.Groups[1].Value;
                        var escapedPath = originalPath.Replace("\\", "\\\\");
                        var result = $"\"path\": \"{escapedPath}\"";
                        _logger.Information("🔧 Fixed path: '{Original}' → '{Escaped}'", originalPath, escapedPath);
                        return result;
                    }
                );
                _logger.Information("🔍 Extracted JSON string (after fix): {Json}", json);

                // Validate JSON bằng cách thử parse
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(json);
                    _logger.Information("✅ JSON hợp lệ, length: {Length}", json.Length);
                    return json;
                }
                catch (System.Text.Json.JsonException ex)
                {
                    _logger.Warning("⚠️ JSON không parse được: {Error}", ex.Message);
                    _logger.Warning("⚠️ JSON content: {Json}", json);
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi extract JSON");
                return null;
            }
        }

        private bool IsValidMcpFormat(string json)
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                var root = doc.RootElement;

                // Kiểm tra có field "needsTools" hoặc "steps"
                bool hasNeedsTools = root.TryGetProperty("needsTools", out _);
                bool hasSteps = root.TryGetProperty("steps", out _);

                if (!hasNeedsTools && !hasSteps)
                {
                    _logger.Warning("⚠️ JSON không có field 'needsTools' hoặc 'steps'");
                    return false;
                }

                _logger.Information("✅ JSON đúng MCP format");
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi validate MCP format");
                return false;
            }
        }

        private async Task<bool> RefreshPageAndResendPromptAsync(string prompt, CancellationToken cancellationToken)
        {
            try
            {
                _logger.Warning("🔄 Làm mới trang và gửi lại prompt...");

                // Lấy URL hiện tại
                string targetUrl = _initialUrl ?? "https://lmarena.ai/";

                // Navigate to URL (tạo chat mới)
                await Task.Run(() =>
                {
                    _driver.Navigate().GoToUrl(targetUrl);
                }, cancellationToken);

                _logger.Information("🌐 Đã navigate đến: {Url}", targetUrl);

                // Đợi trang load
                await Task.Delay(3000, cancellationToken);

                // Gửi lại prompt
                bool sendSuccess = await SendPromptAsync(prompt, cancellationToken);

                if (!sendSuccess)
                {
                    _logger.Error("❌ Không thể gửi lại prompt sau khi làm mới trang");
                    return false;
                }

                _logger.Information("✅ Đã làm mới trang và gửi lại prompt thành công");
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi khi làm mới trang và gửi lại prompt");
                return false;
            }
        }

        public async Task TryAbortGenerationAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (_driver == null)
                {
                    _logger.Warning("⚠️ Driver chưa được khởi tạo");
                    return;
                }

                _logger.Information("🛑 Thử dừng AI generation...");

                // ✅ CHẠY TRÊN BACKGROUND THREAD để tránh block UI
                await Task.Run(() =>
                {
                    // ✅ SỬ DỤNG STRATEGY PATTERN: Lấy selectors từ strategy
                    var currentUrl = _driver.Url;
                    var strategy = WebsiteStrategyFactory.GetStrategy(currentUrl);

                    // Kiểm tra xem website có hỗ trợ nút Stop không
                    if (!strategy.SupportsStopButton())
                    {
                        // Website không có nút Stop (như LMArena) → Quay lại URL gốc
                        if (!string.IsNullOrEmpty(_initialUrl))
                        {
                            _logger.Information("🔄 Website không có nút Stop → Quay lại URL gốc: {Url}", _initialUrl);
                            _driver.Navigate().GoToUrl(_initialUrl);
                            _logger.Information("✅ Đã quay lại URL gốc");
                        }
                        else
                        {
                            _logger.Warning("⚠️ Không có URL gốc → Refresh page");
                            _driver.Navigate().Refresh();
                            _logger.Information("✅ Đã làm mới trang");
                        }
                        return;
                    }

                    // Tìm nút Stop/Abort
                    var stopButtonSelectors = strategy.GetStopButtonSelectors();
                    _logger.Information("🔍 [STOP BUTTON] Tìm nút Stop với {Count} selectors...", stopButtonSelectors.Count);

                    int selectorIndex = 0;
                    foreach (var selector in stopButtonSelectors)
                    {
                        selectorIndex++;
                        try
                        {
                            _logger.Information("🔍 [STOP] Thử selector #{Index}/{Total}: {Selector}",
                                selectorIndex, stopButtonSelectors.Count, selector);
                            var elements = _driver.FindElements(selector);
                            _logger.Information("   📊 Tìm thấy {Count} stop buttons với selector #{Index}", elements.Count, selectorIndex);

                            if (elements.Count > 0)
                            {
                                var stopButton = elements[0];
                                var className = stopButton.GetAttribute("class") ?? "";
                                var ariaLabel = stopButton.GetAttribute("aria-label") ?? "";
                                
                                // KHÔNG check Displayed vì Chrome thu nhỏ → nút bị ẩn nhưng vẫn click được
                                _logger.Information("   🔍 Button info: Class='{Class}', AriaLabel='{AriaLabel}', Enabled={Enabled}",
                                    className, ariaLabel, stopButton.Enabled);

                                if (stopButton.Enabled)
                                {
                                    _logger.Information("✅✅✅ [STOP] SELECTOR THÀNH CÔNG: {Selector}", selector);
                                    stopButton.Click();
                                    _logger.Information("✅ Đã click nút Stop");
                                    return;
                                }
                                else
                                {
                                    _logger.Information("   ⚠️ Button không Enabled");
                                }
                            }
                            else
                            {
                                _logger.Information("   ❌ Selector #{Index} không tìm thấy buttons", selectorIndex);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.Warning("   ⚠️ Selector #{Index} lỗi: {Message}", selectorIndex, ex.Message);
                        }
                    }

                    _logger.Warning("⚠️ Không tìm thấy nút Stop");
                }, cancellationToken);

                await Task.Delay(500, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi khi dừng AI generation");
            }
        }

        /// <summary>
        /// Chọn model trên website (chỉ hỗ trợ LMArena)
        /// </summary>
        public async Task<bool> SelectModelAsync(string modelName, CancellationToken cancellationToken = default)
        {
            try
            {
                if (_driver == null)
                {
                    _logger.Warning("⚠️ Driver chưa được khởi tạo");
                    return false;
                }

                if (string.IsNullOrEmpty(modelName))
                {
                    _logger.Information("ℹ️ Model name trống → Bỏ qua chọn model");
                    return true; // Không phải lỗi, chỉ là không chọn
                }

                _logger.Information("🎯 Thử chọn model: {Model}", modelName);

                // ✅ CHẠY TRÊN BACKGROUND THREAD để tránh block UI
                var result = await Task.Run(() =>
                {
                    // ✅ SỬ DỤNG STRATEGY PATTERN: Gọi strategy.SelectModel()
                    var currentUrl = _driver.Url;
                    _logger.Information("🌐 Current URL: {Url}", currentUrl);

                    var strategy = WebsiteStrategyFactory.GetStrategy(currentUrl);
                    _logger.Information("🎯 Strategy: {Strategy}", strategy.WebsiteName);

                    // Kiểm tra xem website có hỗ trợ chọn model không
                    if (!strategy.SupportsModelSelection())
                    {
                        _logger.Information("ℹ️ Website {Website} không hỗ trợ chọn model", strategy.WebsiteName);
                        return true; // Không phải lỗi
                    }

                    // ✅ GỌI STRATEGY.SELECTMODEL() - Mỗi website có logic riêng
                    _logger.Information("🔍 {Website}: Bắt đầu chọn model '{Model}'...", strategy.WebsiteName, modelName);
                    return strategy.SelectModel(_driver, modelName, _logger);
                }, cancellationToken);

                return result;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi khi chọn model");
                return false;
            }
        }

        public async Task CloseAsync()
        {
            try
            {
                if (_driver != null)
                {
                    _logger.Information("🔒 Đóng browser");

                    // ✅ CHẠY TRÊN BACKGROUND THREAD để tránh block UI
                    await Task.Run(() =>
                    {
                        _driver.Quit();
                        _driver.Dispose();
                    });

                    _driver = null;
                    _status = ConnectionStatus.Disconnected;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi đóng browser");
            }
        }

        public async Task DetachAsync()
        {
            try
            {
                if (_driver != null)
                {
                    _logger.Information("🔓 Detach browser (giữ browser chạy)");

                    // ✅ CHẠY TRÊN BACKGROUND THREAD để tránh block UI
                    await Task.Run(() =>
                    {
                        // Không gọi Quit() - chỉ dispose driver
                        _driver.Dispose();
                    });

                    _driver = null;
                    _status = ConnectionStatus.Disconnected;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi detach browser");
            }
        }

        public ConnectionStatus GetStatus()
        {
            return _status;
        }

        public async Task<bool> ConnectToExistingBrowserAsync()
        {
            // UndetectedChromeDriver không hỗ trợ connect vào browser đang chạy
            // Trả về false
            _logger.Warning("⚠️ UndetectedChromeDriver không hỗ trợ ConnectToExistingBrowser");
            await Task.CompletedTask;
            return false;
        }

        public async Task<bool> CheckAndRecoverPageAsync(string targetUrl = "https://gemini.google.com")
        {
            try
            {
                if (_driver == null)
                {
                    _logger.Warning("⚠️ Driver chưa được khởi tạo");
                    return false;
                }

                // Check xem page còn sống không
                if (!IsDriverAlive())
                {
                    _logger.Warning("⚠️ Page đã chết, không thể recover");
                    return false;
                }

                // Check xem có bị Cloudflare không
                var title = _driver.Title;
                if (title.Contains("Just a moment") || title.Contains("Cloudflare"))
                {
                    _logger.Warning("⚠️ Bị Cloudflare, đợi 10s...");
                    await Task.Delay(10000);

                    // Check lại
                    title = _driver.Title;
                    if (title.Contains("Just a moment") || title.Contains("Cloudflare"))
                    {
                        _logger.Error("❌ Vẫn bị Cloudflare sau 10s");
                        return false;
                    }
                }

                // Check xem có bị about:blank không
                var currentUrl = _driver.Url;
                if (string.IsNullOrEmpty(currentUrl) || currentUrl == "about:blank" || currentUrl == "data:,")
                {
                    _logger.Warning("⚠️ Page bị trống, navigate lại về {Url}", targetUrl);
                    _driver.Navigate().GoToUrl(targetUrl);
                    await Task.Delay(3000);
                }

                _logger.Information("✅ Page OK");
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi check and recover page");
                return false;
            }
        }

        public async Task RefreshPageAsync()
        {
            try
            {
                if (_driver == null)
                {
                    _logger.Warning("⚠️ Driver chưa được khởi tạo");
                    return;
                }

                _logger.Information("🔄 Refresh page...");
                _driver.Navigate().Refresh();

                // Đợi page load
                await Task.Delay(3000);

                _logger.Information("✅ Đã refresh page");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "❌ Lỗi refresh page");
            }
        }

        public void Dispose()
        {
            try
            {
                if (_driver != null)
                {
                    _driver.Quit();
                    _driver.Dispose();
                    _driver = null;
                }
            }
            catch { }
        }
    }
}

