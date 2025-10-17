using System;
using System.IO;
using System.Threading;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using AutoTrans.Views;
using AutoTrans.ViewModels;
using AutoTrans.Services;
using AutoTrans.Services.Hotkeys;
using AutoTrans.Infrastructure;
using Serilog;

namespace AutoTrans;

public partial class App : System.Windows.Application
{
    public ServiceProvider? _serviceProvider;
    private static Mutex? _mutex;
    private const string MutexName = "AutoTrans_SingleInstance_Mutex";
    
    // FileSystemWatcher cho runtime monitoring
    private FileSystemWatcher? _fileWatcher;
    private readonly System.Threading.SemaphoreSlim _recoveryLock = new(1, 1);
    
    protected override void OnStartup(StartupEventArgs e)
    {
        // Single Instance Check
        _mutex = new Mutex(true, MutexName, out bool createdNew);

        if (!createdNew)
        {
            // App đã chạy rồi - gửi signal để hiển thị cửa sổ
            try
            {
                BringExistingInstanceToFront();
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Cannot communicate with existing instance: {ex.Message}",
                    "AutoTrans", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            // Thoát instance mới
            Current.Shutdown();
            return;
        }

        // Call async startup
        OnStartupAsync(e).GetAwaiter().GetResult();
    }

    private async System.Threading.Tasks.Task OnStartupAsync(StartupEventArgs e)
    {
        try
        {
#if DEBUG_FULL_LOGGING
            // DEBUG: Cấu hình Serilog - ghi vào logs/ ở root project (cùng chỗ với build.log)
            // Leo lên 5 cấp từ win-x64/ -> win-x64 -> net8.0-windows -> Debug -> bin -> new (project root)
            // BaseDir có trailing slash nên GetParent trả về chính nó, cần 5 lần
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var parent1 = Directory.GetParent(baseDir);           // win-x64 (do trailing slash)
            var parent2 = parent1?.Parent;                          // net8.0-windows
            var parent3 = parent2?.Parent;                          // Debug
            var parent4 = parent3?.Parent;                          // bin
            var parent5 = parent4?.Parent;                          // new (PROJECT ROOT)
            var projectRoot = parent5?.FullName ?? baseDir;
            
            var logsDir = Path.Combine(projectRoot, "logs");
            if (!Directory.Exists(logsDir))
                Directory.CreateDirectory(logsDir);

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                .WriteTo.File(Path.Combine(logsDir, "test.log"),
                    outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] {Message:lj}{NewLine}{Exception}",
                    rollingInterval: RollingInterval.Infinite,
                    retainedFileCountLimit: null,
                    flushToDiskInterval: TimeSpan.FromSeconds(1))
                .CreateLogger();

            // Test log ngay lập tức - with debug info
            Log.Information("🚀 APP STARTUP: AutoTrans đang khởi động với Serilog logging");
            Log.Information("📁 LOG PATH: BaseDir={BaseDir}", baseDir);
            Log.Information("📁 LOG PATH: ProjectRoot={ProjectRoot}", projectRoot);
            Log.Information("📁 LOG PATH: LogsDir={LogsDir}", logsDir);
#else
            // RELEASE: Tắt hoàn toàn logging để tối ưu performance
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Fatal() // Chỉ log Fatal errors
                .CreateLogger();
#endif

            var services = new ServiceCollection();

            // Conditional logging based on build configuration
            services.AddLogging(builder =>
            {
                builder.ClearProviders();
#if DEBUG_FULL_LOGGING
                builder.AddSerilog(); // Full logging in Debug
#else
                // Minimal logging in Release - chỉ Fatal errors
                builder.AddSerilog();
                builder.SetMinimumLevel(LogLevel.Critical);
#endif
            });
            
            // HTTP Client
            services.AddHttpClient();
            
            // Services
            services.AddSingleton<TranslationService>();
            services.AddSingleton<SettingsService>();
            services.AddSingleton<GlobalHotkeyService>();
            services.AddSingleton<GlobalKeyboardHook>();  // Test integration
            services.AddSingleton<SmartPureHotkeyService>(); // Smart Pure Hook Service
            services.AddSingleton<ClipboardService>();
            services.AddSingleton<SystemTrayService>(); // System Tray Service - RE-ENABLED
            
            // License System Services (Offline 100% with encryption)
            services.AddSingleton<AutoTrans.Services.License.HardwareIdService>();
            services.AddSingleton<AutoTrans.Services.License.EncryptionService>();
            services.AddSingleton<AutoTrans.Services.License.TrialManager>();
            services.AddSingleton<AutoTrans.Services.License.LicenseService>();
            services.AddSingleton<AutoTrans.Services.License.GoogleSheetsService>(); // Giữ lại cho activation dialog
            // MigrationService REMOVED - Offline 100%, không cần migration
            
            // ViewModels and Views
            services.AddSingleton<MainViewModel>(); // Singleton để tránh duplicate event subscription
            services.AddTransient<MainWindow>();
            services.AddTransient<TranslationPopupWindow>();
            services.AddTransient<AutoTrans.Views.License.TrialExpiredWindow>();
            
            _serviceProvider = services.BuildServiceProvider();
            
            // === NEW LOCAL-FIRST LICENSE CHECK WITH SHEET BACKUP - START ===
            var licenseService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.LicenseService>();
            var trialManager = _serviceProvider.GetRequiredService<AutoTrans.Services.License.TrialManager>();
            var hardwareService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.HardwareIdService>();
            var sheetsService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.GoogleSheetsService>();
            var encryptionService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.EncryptionService>();
            
            Log.Information("🔐 LICENSE: Checking license status (LOCAL-FIRST)...");
            
            bool justActivatedFromExpired = false;
            bool isActivatedPro = false;
            
            // ═══════════════════════════════════════════════════════════════
            // STEP 1: CHECK LOCAL FILE FIRST (PRIORITY)
            // ═══════════════════════════════════════════════════════════════
            var localData = trialManager.LoadTrialData();
            
            if (localData != null)
            {
                // Verify file integrity
                var json = System.Text.Json.JsonSerializer.Serialize(localData);
                var encrypted = encryptionService.EncryptWithSignature(json);
                var (isValid, _) = encryptionService.DecryptAndVerify(encrypted);
                
                if (isValid)
                {
                    // ✅ FILE HỢP LỆ → CONTINUE NORMAL STARTUP
                    Log.Information("✅ STARTUP: Local file valid - Status: {Status}", localData.Status);
                    
                    // Check status và quyết định tiếp tục hay block
                    if (localData.Status == "Pro" && licenseService.IsActivated())
                    {
                        Log.Information("💎 STARTUP: PRO user");
                        isActivatedPro = true;
                    }
                    else if (localData.Status == "Trial" && DateTime.Now < localData.EndDate)
                    {
                        var remaining = localData.EndDate - DateTime.Now;
                        Log.Information("⏰ STARTUP: Trial active - Remaining: {Hours}h {Minutes}m", 
                            (int)remaining.TotalHours, remaining.Minutes);
                    }
                    else if (localData.Status == "Trial" && DateTime.Now >= localData.EndDate)
                    {
                        // Trial expired → Show dialog
                        Log.Warning("⛔ STARTUP: Trial expired - Showing activation dialog");
                        
                        var loggerFactory = _serviceProvider.GetRequiredService<ILoggerFactory>();
                        var expiredLogger = loggerFactory.CreateLogger<AutoTrans.Views.License.TrialExpiredDialog>();
                        
                        var expiredDialog = new AutoTrans.Views.License.TrialExpiredDialog(
                            expiredLogger,
                            hardwareService,
                            licenseService,
                            sheetsService,
                            trialManager);
                        
                        if (expiredDialog.ShowDialog() != true || !expiredDialog.ActivatedSuccessfully)
                        {
                            Log.Information("❌ STARTUP: User declined activation - Exiting");
                            Shutdown();
                            return;
                        }
                        
                        justActivatedFromExpired = true;
                        if (licenseService.IsActivated())
                        {
                            isActivatedPro = true;
                        }
                    }
                    
                    // Continue to main window creation...
                    goto CREATE_MAIN_WINDOW;
                }
                else
                {
                    // ❌ FILE CORRUPTED → NEED RECOVERY FROM SHEET
                    Log.Warning("⚠️ STARTUP: Local file corrupted - Need recovery from Sheet");
                }
            }
            else
            {
                // ❌ FILE NOT FOUND → FIRST INSTALL OR DELETED
                Log.Information("📂 STARTUP: No local file found - Need sync with Sheet");
            }
            
            // ═══════════════════════════════════════════════════════════════
            // STEP 2: SYNC WITH SHEET (ONLY WHEN LOCAL INVALID/MISSING)
            // ═══════════════════════════════════════════════════════════════
            Log.Information("🔍 STARTUP: Syncing with Google Sheets (retry 2 lần, 3s/lần)...");
            
            var syncSuccess = await CheckAndRecoverFromSheetAsync(
                "STARTUP",
                sheetsService,
                hardwareService,
                trialManager);
            
            if (!syncSuccess)
            {
                // ❌ TIMEOUT HOẶC ERROR SAU 2 LẦN THỬ → BLOCK APP
                Log.Error("❌ STARTUP: Sheet sync failed after 2 attempts - Blocking app");
                
                ShowFatalErrorDialog(
                    "App không thể kết nối máy chủ.\n\nVui lòng liên hệ Zalo: 0376838024",
                    "Không thể kết nối Google Sheets sau 2 lần thử (3s/lần)");
                
                Shutdown();
                return;
            }
            
            // ✅ SYNC SUCCESS → RE-LOAD LOCAL FILE VÀ TIẾP TỤC
            Log.Information("✅ STARTUP: Sheet sync success - Reloading local file...");
            localData = trialManager.LoadTrialData();
            
            if (localData == null)
            {
                Log.Error("❌ STARTUP: Failed to load recreated file");
                ShowFatalErrorDialog("Lỗi tạo file license.\n\nVui lòng liên hệ Zalo: 0376838024");
                Shutdown();
                return;
            }
            
            // Check status từ data mới
            if (localData.Status == "Pro")
            {
                Log.Information("💎 STARTUP: Recovered PRO status from Sheet");
                isActivatedPro = true;
            }
            else if (localData.Status == "Trial" && DateTime.Now < localData.EndDate)
            {
                var remaining = localData.EndDate - DateTime.Now;
                Log.Information("⏰ STARTUP: Recovered Trial from Sheet - Remaining: {Hours}h {Minutes}m", 
                    (int)remaining.TotalHours, remaining.Minutes);
            }
            else
            {
                // Trial expired từ Sheet → Show dialog
                Log.Warning("⛔ STARTUP: Trial expired (from Sheet) - Showing activation dialog");
                
                var loggerFactory = _serviceProvider.GetRequiredService<ILoggerFactory>();
                var expiredLogger = loggerFactory.CreateLogger<AutoTrans.Views.License.TrialExpiredDialog>();
                
                var expiredDialog = new AutoTrans.Views.License.TrialExpiredDialog(
                    expiredLogger,
                    hardwareService,
                    licenseService,
                    sheetsService,
                    trialManager);
                
                if (expiredDialog.ShowDialog() != true || !expiredDialog.ActivatedSuccessfully)
                {
                    Log.Information("❌ STARTUP: User declined activation - Exiting");
                    Shutdown();
                    return;
                }
                
                justActivatedFromExpired = true;
                if (licenseService.IsActivated())
                {
                    isActivatedPro = true;
                }
            }
            
            CREATE_MAIN_WINDOW:
            // === NEW LOCAL-FIRST LICENSE CHECK - END ===
            
            Log.Information("🚀 APP STARTUP: Creating MainWindow...");
            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            Log.Information("✅ APP STARTUP: MainWindow created");
            
            // Set MainWindow để app không tự thoát khi dialogs đóng
            Application.Current.MainWindow = mainWindow;
            Log.Information("✅ APP STARTUP: Set Application.MainWindow");
            
            var systemTrayService = _serviceProvider.GetRequiredService<SystemTrayService>();
            var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();

            // Quyết định show/hide MainWindow dựa trên license status (như 10old)
            Log.Information("🔍 APP STARTUP: Deciding MainWindow visibility - justActivatedFromExpired={JustActivated}, isActivatedPro={IsActivatedPro}",
                justActivatedFromExpired, isActivatedPro);
                
            if (justActivatedFromExpired || isActivatedPro)
            {
                // App đã kích hoạt PRO hoặc vừa activate → Hiện MainWindow
                Log.Information("💻 APP STARTUP: Initializing system tray...");
                systemTrayService.Initialize(mainWindow);
                Log.Information("👀 APP STARTUP: Showing MainWindow...");
                mainWindow.Show();
                Log.Information("✅ APP STARTUP: MainWindow shown");
                
                // ✅ NẾU VỪA ACTIVATION THÀNH CÔNG → UPDATE STATUS BUTTON + MỞ ProInfoDialog
                if (justActivatedFromExpired)
                {
                    Log.Information("🎉 APP STARTUP: Just activated! Updating status button...");
                    
                    // Đợi MainWindow render xong (100ms) rồi mới update status + mở ProInfoDialog
                    System.Threading.Tasks.Task.Delay(100).ContinueWith(_ =>
                    {
                        mainWindow.Dispatcher.Invoke(() =>
                        {
                            try
                            {
                                // ✅ UPDATE STATUS BUTTON → PRO
                                mainWindow.UpdateStatusButton();
                                Log.Information("✅ APP STARTUP: Status button updated to PRO");
                                
                                var loggerFactory = _serviceProvider.GetRequiredService<ILoggerFactory>();
                                var proLogger = loggerFactory.CreateLogger<AutoTrans.Views.License.ProInfoDialog>();
                                
                                var proDialog = new AutoTrans.Views.License.ProInfoDialog(
                                    proLogger,
                                    licenseService,
                                    trialManager)
                                {
                                    Owner = mainWindow
                                };
                                
                                Log.Information("✅ APP STARTUP: Showing ProInfoDialog...");
                                proDialog.ShowDialog();
                                Log.Information("✅ APP STARTUP: ProInfoDialog closed");
                            }
                            catch (Exception ex)
                            {
                                Log.Error(ex, "❌ APP STARTUP: Error showing ProInfoDialog");
                            }
                        });
                    });
                }
            }
            else
            {
                // App đang dùng thử → Ẩn vào system tray (như 10old)
                Log.Information("⏰ APP STARTUP: Trial mode - App khởi động trong system tray");
                systemTrayService.Initialize(mainWindow);
                
                // Show window để trigger Loaded event (hotkey init), sau đó hide
                mainWindow.Show();
                
                // Auto-hide sau khi Loaded
                System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() =>
                {
                    mainWindow.Hide();
                    Log.Information("✅ APP STARTUP: Window auto-hidden, app running in system tray");
                }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            }
            
            // ═══════════════════════════════════════════════════════════════
            // START FILE INTEGRITY MONITOR (FileSystemWatcher)
            // ═══════════════════════════════════════════════════════════════
            Log.Information("🔒 APP STARTUP: Starting file integrity monitor...");
            StartFileIntegrityMonitor(trialManager, encryptionService, sheetsService, hardwareService);
            
            base.OnStartup(e);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Startup failed: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
    
    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        _fileWatcher?.Dispose();
        _recoveryLock?.Dispose();
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        Log.CloseAndFlush();
        base.OnExit(e);
    }

    /// <summary>
    /// Check và recovery từ Sheet với retry 2 lần (3s mỗi lần)
    /// </summary>
    private async System.Threading.Tasks.Task<bool> CheckAndRecoverFromSheetAsync(
        string context,
        AutoTrans.Services.License.GoogleSheetsService sheetsService,
        AutoTrans.Services.License.HardwareIdService hardwareService,
        AutoTrans.Services.License.TrialManager trialManager)
    {
        var hwId = hardwareService.GetHardwareId();
        
        Log.Information("🔄 {Context}: Syncing with Sheet (retry 2 lần, 3s/lần)...", context);
        
        // ATTEMPT 1
        var syncResult = await sheetsService.SyncWithSheetAsync(hwId, timeoutSeconds: 3);
        
        if (!syncResult.Success)
        {
            Log.Warning("⚠️ {Context}: Attempt 1 failed - {Error}, retrying in 5s...", 
                context, syncResult.ErrorMessage);
            
            await System.Threading.Tasks.Task.Delay(5000);
            
            // ATTEMPT 2
            syncResult = await sheetsService.SyncWithSheetAsync(hwId, timeoutSeconds: 3);
            
            if (!syncResult.Success)
            {
                Log.Error("❌ {Context}: Attempt 2 failed - {Error}", context, syncResult.ErrorMessage);
                return false; // 2 lần fail → Return false
            }
        }
        
        // ✅ Success (attempt 1 hoặc 2) → Recreate local file
        Log.Information("✅ {Context}: Sheet sync success - Recreating local file...", context);
        trialManager.RecreateFromSheet(syncResult.Data!);
        
        return true;
    }

    /// <summary>
    /// Show fatal error dialog và block app
    /// </summary>
    private void ShowFatalErrorDialog(string errorMessage, string? technicalDetails = null)
    {
        try
        {
            var loggerFactory = _serviceProvider?.GetRequiredService<ILoggerFactory>();
            var logger = loggerFactory?.CreateLogger<AutoTrans.Views.License.FatalErrorDialog>();
            
            if (logger == null)
            {
                System.Windows.MessageBox.Show(errorMessage, "Lỗi nghiêm trọng", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            
            var dialog = new AutoTrans.Views.License.FatalErrorDialog(
                logger,
                errorMessage,
                technicalDetails);
            
            dialog.ShowDialog();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "❌ Failed to show FatalErrorDialog");
            System.Windows.MessageBox.Show(errorMessage, "Lỗi nghiêm trọng", 
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Start FileSystemWatcher để monitor file license.dat runtime
    /// </summary>
    private void StartFileIntegrityMonitor(
        AutoTrans.Services.License.TrialManager trialManager,
        AutoTrans.Services.License.EncryptionService encryptionService,
        AutoTrans.Services.License.GoogleSheetsService sheetsService,
        AutoTrans.Services.License.HardwareIdService hardwareService)
    {
        try
        {
            var licenseFilePath = trialManager.GetLicenseFilePath();
            var directory = Path.GetDirectoryName(licenseFilePath)!;
            var fileName = Path.GetFileName(licenseFilePath);
            
            _fileWatcher = new FileSystemWatcher(directory)
            {
                Filter = fileName,
                NotifyFilter = NotifyFilters.LastWrite 
                             | NotifyFilters.Size 
                             | NotifyFilters.FileName 
                             | NotifyFilters.CreationTime,
                EnableRaisingEvents = true
            };
            
            // FILE CHANGED EVENT
            _fileWatcher.Changed += async (s, e) =>
            {
                await HandleFileIntegrityCheckAsync(
                    "FILE CHANGED", 
                    trialManager, 
                    encryptionService, 
                    sheetsService, 
                    hardwareService);
            };
            
            // FILE DELETED EVENT
            _fileWatcher.Deleted += async (s, e) =>
            {
                Log.Warning("⚠️ FILE MONITOR: License file DELETED!");
                await HandleFileIntegrityCheckAsync(
                    "FILE DELETED", 
                    trialManager, 
                    encryptionService, 
                    sheetsService, 
                    hardwareService);
            };
            
            // FILE RENAMED EVENT
            _fileWatcher.Renamed += async (s, e) =>
            {
                Log.Warning("⚠️ FILE MONITOR: License file RENAMED!");
                await HandleFileIntegrityCheckAsync(
                    "FILE RENAMED", 
                    trialManager, 
                    encryptionService, 
                    sheetsService, 
                    hardwareService);
            };
            
            Log.Information("✅ FILE MONITOR: Started watching {Path}", licenseFilePath);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "❌ FILE MONITOR: Failed to start");
        }
    }

    /// <summary>
    /// Handle file integrity check khi FileSystemWatcher phát hiện thay đổi
    /// </summary>
    private async System.Threading.Tasks.Task HandleFileIntegrityCheckAsync(
        string reason,
        AutoTrans.Services.License.TrialManager trialManager,
        AutoTrans.Services.License.EncryptionService encryptionService,
        AutoTrans.Services.License.GoogleSheetsService sheetsService,
        AutoTrans.Services.License.HardwareIdService hardwareService)
    {
        // ⏸️ PAUSE nếu đang activation
        if (Views.MainWindow.IsActivationInProgress)
        {
            Log.Debug("⏸️ FILE MONITOR: Paused - Activation in progress");
            return;
        }
        
        // LOCK để tránh multiple concurrent recovery
        if (!await _recoveryLock.WaitAsync(0))
        {
            Log.Debug("⏸️ FILE MONITOR: Skipped - Recovery already running");
            return;
        }
        
        try
        {
            // Đợi 100ms để file system settle
            await System.Threading.Tasks.Task.Delay(100);
            
            Log.Information("🔍 FILE MONITOR: {Reason} - Checking integrity...", reason);
            
            var localData = trialManager.LoadTrialData();
            
            if (localData != null)
            {
                // Verify signature
                var json = System.Text.Json.JsonSerializer.Serialize(localData);
                var encrypted = encryptionService.EncryptWithSignature(json);
                var (isValid, _) = encryptionService.DecryptAndVerify(encrypted);
                
                if (isValid)
                {
                    Log.Information("✅ FILE MONITOR: File integrity OK");
                    return;
                }
            }
            
            // ❌ FILE CORRUPTED/MISSING → AUTO-RECOVERY
            Log.Error("❌ FILE MONITOR: File corrupted/missing - Starting recovery...");
            
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                var success = await CheckAndRecoverFromSheetAsync(
                    "RUNTIME-RECOVERY",
                    sheetsService,
                    hardwareService,
                    trialManager);
                
                if (!success)
                {
                    ShowFatalErrorDialog(
                        "App lỗi cập nhật thông tin.\n\nVui lòng liên hệ Zalo: 0376838024",
                        "Không thể kết nối Google Sheets sau 2 lần thử (3s/lần)");
                    
                    // Disable app
                    var mainWindow = Application.Current.MainWindow as MainWindow;
                    if (mainWindow != null)
                    {
                        mainWindow.IsEnabled = false;
                    }
                }
                else
                {
                    System.Windows.MessageBox.Show(
                        "✅ Đã khôi phục thông tin license thành công!",
                        "Khôi phục thành công",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            });
        }
        finally
        {
            _recoveryLock.Release();
        }
    }

    /// <summary>
    /// Gửi signal đến instance đang chạy để hiển thị cửa sổ
    /// </summary>
    private static void BringExistingInstanceToFront()
    {
        try
        {
            // Tạo file signal để thông báo cho instance đang chạy
            var signalFile = Path.Combine(Path.GetTempPath(), "AutoTrans_ShowWindow.signal");
            File.WriteAllText(signalFile, DateTime.Now.ToString());

            // Đợi một chút để instance đang chạy xử lý signal
            Thread.Sleep(500);

            // Xóa signal file
            if (File.Exists(signalFile))
                File.Delete(signalFile);
        }
        catch (Exception ex)
        {
            // Fallback: thử tìm process và hiển thị window
            var processes = System.Diagnostics.Process.GetProcessesByName("autoTrans");
            foreach (var process in processes)
            {
                if (process.Id != Environment.ProcessId)
                {
                    try
                    {
                        var mainWindowHandle = process.MainWindowHandle;
                        if (mainWindowHandle != IntPtr.Zero)
                        {
                            ShowWindow(mainWindowHandle, SW_RESTORE);
                            SetForegroundWindow(mainWindowHandle);
                            break;
                        }
                    }
                    catch
                    {
                        // Ignore individual process errors
                    }
                }
            }
        }
    }

    // Windows API declarations
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    private const int SW_RESTORE = 9;
}
