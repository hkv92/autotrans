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
            
            // === OFFLINE-ONLY LICENSE CHECK (Restored from 10old) - START ===
            var licenseService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.LicenseService>();
            var trialManager = _serviceProvider.GetRequiredService<AutoTrans.Services.License.TrialManager>();
            var hardwareService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.HardwareIdService>();
            var sheetsService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.GoogleSheetsService>();
            
            Log.Information("🔐 LICENSE: Checking license status (OFFLINE)...");
            
            bool justActivatedFromExpired = false;
            bool isActivatedPro = false;
            
            // 1. Check đã activate chưa (offline, check file local)
            if (licenseService.IsActivated())
            {
                Log.Information("✅ LICENSE: App is activated (PRO)");
                isActivatedPro = true;
                // Continue normal startup
            }
            // 2. Check trial (offline, check file local)
            else if (trialManager.IsTrialActive())
            {
                var remaining = trialManager.GetRemainingTime();
                Log.Information("⏰ LICENSE: Trial active - Remaining: {Hours}h {Minutes}m", 
                    (int)remaining.TotalHours, remaining.Minutes);
                // Continue normal startup với Trial badge
            }
            // 3. Trial expired - BLOCKING GATE (High Security)
            else if (trialManager.IsTrialExpired())
            {
                Log.Warning("❌ LICENSE: Trial expired - Showing activation dialog (BLOCKING)");
                
                // Show TrialExpiredDialog BEFORE MainWindow (blocking)
                var loggerFactory = _serviceProvider.GetRequiredService<ILoggerFactory>();
                var expiredLogger = loggerFactory.CreateLogger<AutoTrans.Views.License.TrialExpiredDialog>();
                
                var expiredDialog = new AutoTrans.Views.License.TrialExpiredDialog(
                    expiredLogger,
                    hardwareService,
                    licenseService,
                    sheetsService,
                    trialManager);
                
                var dialogResult = expiredDialog.ShowDialog();
                Log.Information("🔍 LICENSE: TrialExpiredDialog closed - DialogResult={DialogResult}, ActivatedSuccessfully={Activated}", 
                    dialogResult, expiredDialog.ActivatedSuccessfully);
                
                if (!expiredDialog.ActivatedSuccessfully)
                {
                    // User không activate → Thoát app
                    Log.Information("❌ LICENSE: User declined activation - Exiting");
                    Shutdown();
                    return;
                }
                
                // User activated → Continue và set flag
                justActivatedFromExpired = true;
                
                // Re-verify activation
                if (licenseService.IsActivated())
                {
                    Log.Information("✅ LICENSE: Activation verified - License is now active");
                    isActivatedPro = true;
                }
                
                Log.Information("✅ LICENSE: User activated successfully - Continuing to main window");
            }
            // 4. First install - TẠO .DAT OFFLINE ONLY (NO BLOCKING AWAIT)
            // Fix deadlock: OnStartup runs on UI thread, .Wait() blocks UI thread → deadlock
            else if (!trialManager.HasTrialFile())
            {
                Log.Information("🎉 LICENSE: First install - Creating trial offline");

                // Tạo trial.dat ngay lập tức (KHÔNG await Sheet)
                trialManager.StartTrial();
                Log.Information("✅ LICENSE: Trial created successfully (offline)");

                // Background task: GHI LÊN SHEET NGAY LẬP TỨC (không chờ GET)
                var hwId = hardwareService.GetHardwareId();
                _ = Task.Run(async () =>
                {
                    try
                    {
                        Log.Information("📝 BACKGROUND: Writing trial to Sheet immediately...");
                        var writeSuccess = await sheetsService.WriteAutoTrialAsync(hwId);
                        if (writeSuccess)
                        {
                            Log.Information("✅ BACKGROUND: Trial written to Sheet successfully");
                        }
                        else
                        {
                            Log.Warning("⚠️ BACKGROUND: Failed to write trial to Sheet (will remain offline)");
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "❌ BACKGROUND: Exception when writing trial to Sheet");
                    }
                });
            }

            else
            {
                // Edge case: Có trial file nhưng corrupt/invalid
                Log.Warning("⚠️ LICENSE: Trial file exists but corrupted - Showing expired dialog");
                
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
                    Log.Information("❌ LICENSE: User declined activation - Exiting");
                    Shutdown();
                    return;
                }
            }
            // === OFFLINE-ONLY LICENSE CHECK - END ===
            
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
            
            // ✅ BACKGROUND TASK REMOVED: Đã check Sheet SYNC trong first install (line 201-258)
            // Không cần background task nữa vì đã check trước khi tạo file
            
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
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        Log.CloseAndFlush();
        base.OnExit(e);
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
