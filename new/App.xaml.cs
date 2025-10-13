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
            
            // License System Services
            services.AddSingleton<AutoTrans.Services.License.HardwareIdService>();
            services.AddSingleton<AutoTrans.Services.License.TrialManager>();
            services.AddSingleton<AutoTrans.Services.License.LicenseService>();
            services.AddSingleton<AutoTrans.Services.License.RegistryService>();
            services.AddSingleton<AutoTrans.Services.License.GoogleSheetsService>();
            
            // ViewModels and Views
            services.AddSingleton<MainViewModel>(); // Singleton để tránh duplicate event subscription
            services.AddTransient<MainWindow>();
            services.AddTransient<TranslationPopupWindow>();
            services.AddTransient<AutoTrans.Views.License.TrialExpiredWindow>();
            
            _serviceProvider = services.BuildServiceProvider();
            
            // === LICENSE CHECK - START ===
            var licenseService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.LicenseService>();
            var trialManager = _serviceProvider.GetRequiredService<AutoTrans.Services.License.TrialManager>();
            var registryService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.RegistryService>();
            var hardwareService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.HardwareIdService>();
            var sheetsService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.GoogleSheetsService>();
            
            Log.Information("🔐 LICENSE: Checking license status...");
            
            // Track if user just activated from expired state
            bool justActivatedFromExpired = false;
            bool isActivatedPro = false;
            
            // 1. Check đã activate chưa
            if (licenseService.IsActivated())
            {
                Log.Information("✅ LICENSE: App is activated (PRO)");
                isActivatedPro = true;
                // Continue normal startup
            }
            // 2. Check trial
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
                
                // Chỉ check ActivatedSuccessfully, không check DialogResult (vì dialog đã Hidden nên DialogResult = null)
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
                    isActivatedPro = true; // Set flag sau khi verify
                    Log.Information("🔧 LICENSE: Set isActivatedPro=true after verification");
                }
                else
                {
                    Log.Warning("⚠️ LICENSE: Activation reported successful but IsActivated() returns false!");
                }
                
                Log.Information("✅ LICENSE: User activated successfully - Continuing to main window (isActivatedPro={IsActivated})", isActivatedPro);
            }
            // 4. First install
            else if (!trialManager.HasTrialFile())
            {
                Log.Information("🎉 LICENSE: First install - Starting trial");
                
                // Start trial
                trialManager.StartTrial();
                
                // Save to Registry
                var hwId = hardwareService.GetHardwareId();
                registryService.SaveInstallDate(DateTime.UtcNow, hwId);
                
                // Ghi trial vào Sheets (async, không cần đợi)
                _ = sheetsService.WriteTrialDataAsync("trial@autotrans", hwId);
                
                Log.Information("✅ LICENSE: Trial started successfully");
            }
            else
            {
                // Edge case: Có trial file nhưng không active/expired - có thể là anti-piracy
                Log.Warning("⚠️ LICENSE: Trial file exists but not active - Checking reinstall...");
                
                var trialData = trialManager.GetTrialInfo();
                if (trialData != null)
                {
                    var isReinstall = registryService.DetectReinstall(trialData.StartDate);
                    if (isReinstall)
                    {
                        Log.Warning("⚠️ ANTI-PIRACY: Reinstall detected - Blocking trial");
                        
                        // Show TrialExpiredDialog (BLOCKING)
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
                            Log.Information("❌ LICENSE: User declined activation after reinstall - Exiting");
                            Shutdown();
                            return;
                        }
                    }
                }
            }
            
            // === LICENSE CHECK - END ===
            
            Log.Information("🚀 APP STARTUP: Creating MainWindow...");
            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            Log.Information("✅ APP STARTUP: MainWindow created");
            
            // Set MainWindow để app không tự thoát khi dialogs đóng
            Application.Current.MainWindow = mainWindow;
            Log.Information("✅ APP STARTUP: Set Application.MainWindow");
            
            var systemTrayService = _serviceProvider.GetRequiredService<SystemTrayService>();
            var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();

            // Quyết định show/hide MainWindow dựa trên license status
            Log.Information("🔍 APP STARTUP: Deciding MainWindow visibility - justActivatedFromExpired={JustActivated}, isActivatedPro={IsActivatedPro}",
                justActivatedFromExpired, isActivatedPro);
                
            if (justActivatedFromExpired || isActivatedPro)
            {
                // App đã kích hoạt PRO hoặc vừa activate → Hiện MainWindow
                if (justActivatedFromExpired)
                {
                    Log.Information("🎉 APP STARTUP: Just activated from expired - Showing MainWindow");
                }
                else
                {
                    Log.Information("✅ APP STARTUP: PRO activated - Showing MainWindow");
                }
                
                Log.Information("💻 APP STARTUP: Initializing system tray...");
                systemTrayService.Initialize(mainWindow);
                Log.Information("👀 APP STARTUP: Calling mainWindow.Show()...");
                mainWindow.Show();
                Log.Information("✅ APP STARTUP: MainWindow.Show() completed");
            }
            else
            {
                // App đang dùng thử → Ẩn vào system tray
                Log.Information("⏰ APP STARTUP: Trial mode - App khởi động trong system tray");
                systemTrayService.Initialize(mainWindow);
                
                // Show window để trigger Loaded event (hotkey init), sau đó hide
                Log.Information("🔧 APP STARTUP: Showing window to initialize hotkeys (will auto-hide)...");
                mainWindow.Show();
                
                // Auto-hide sau khi Loaded + hotkey init hoàn tất
                System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() =>
                {
                    mainWindow.Hide();
                    Log.Information("✅ APP STARTUP: Window auto-hidden, app running in system tray");
                }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            }
            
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
