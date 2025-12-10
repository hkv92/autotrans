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

        // Call SIMPLIFIED sync startup - NO BLOCKING
        InitializeApp();
        
        base.OnStartup(e);
    }

    /// <summary>
    /// SIMPLIFIED STARTUP: Using State Machine Pattern
    /// </summary>
    private async void InitializeApp()
    {
        try
        {
            Log.Information("╔═══════════════════════════════════════════════════════════════╗");
            Log.Information("║         🚀 FAST STARTUP - Show Window First!                 ║");
            Log.Information("╚═══════════════════════════════════════════════════════════════╝");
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
            
            // State Management - NEW
            services.AddSingleton<AutoTrans.Services.License.AppStateManager>();
            services.AddSingleton<AutoTrans.Services.License.LicenseStateResolver>();
            
            // ViewModels and Views
            services.AddSingleton<MainViewModel>(); // Singleton để tránh duplicate event subscription
            services.AddTransient<MainWindow>();
            services.AddTransient<TranslationPopupWindow>();
            services.AddTransient<AutoTrans.Views.License.TrialExpiredWindow>();
            
            _serviceProvider = services.BuildServiceProvider();
            
            // ═══════════════════════════════════════════════════════════════
            // STATE MACHINE PATTERN - QUYẾT ĐỊNH CHO DÙNG HAY CHẶN APP
            // ═══════════════════════════════════════════════════════════════
            
            var stateManager = _serviceProvider.GetRequiredService<AutoTrans.Services.License.AppStateManager>();
            var resolver = _serviceProvider.GetRequiredService<AutoTrans.Services.License.LicenseStateResolver>();
            
            // Listen state changes TRƯỚC KHI resolve
            stateManager.StateChanged += OnAppStateChanged;
            
            // Resolve initial state (async - có thể mất 3-6 giây nếu cần sync Sheet)
            Log.Information("🔍 STARTUP: Resolving license state...");
            var initialState = await resolver.ResolveStateAsync();
            
            // Transition to initial state → Trigger event handlers
            stateManager.TransitionTo(initialState, "Initial state resolved");
            
            Log.Information("✅ STARTUP: Initialization completed - State={State}", initialState);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "❌ STARTUP: Exception during initialization");
            System.Windows.MessageBox.Show(
                $"Lỗi khởi động:\n\n{ex.Message}", 
                "Lỗi",
                MessageBoxButton.OK, 
                MessageBoxImage.Error);
            Shutdown();
        }
    }

    /// <summary>
    /// Event handler khi AppState thay đổi
    /// ĐÂY LÀ NƠI DUY NHẤT quyết định Show Window hay Show Dialog
    /// </summary>
    private void OnAppStateChanged(object? sender, AutoTrans.Services.License.AppState newState)
    {
        Log.Information("🎯 STATE CHANGED HANDLER: Processing state={State}", newState);

        Dispatcher.Invoke(() =>
        {
            switch (newState)
            {
                case AutoTrans.Services.License.AppState.ALLOWED_PRO:
                case AutoTrans.Services.License.AppState.ALLOWED_TRIAL:
                    HandleAllowedState(newState);
                    break;

                case AutoTrans.Services.License.AppState.BLOCKED_EXPIRED:
                    HandleBlockedExpired();
                    break;

                case AutoTrans.Services.License.AppState.BLOCKED_NO_CONNECTION:
                    HandleBlockedNoConnection();
                    break;

                case AutoTrans.Services.License.AppState.BLOCKED_ERROR:
                    HandleBlockedError();
                    break;

                case AutoTrans.Services.License.AppState.INITIALIZING:
                    break;
            }
        });
    }

    private void HandleAllowedState(AutoTrans.Services.License.AppState state)
    {
        Log.Information("✅ ALLOWED: Creating and showing main window...");

        if (MainWindow == null)
        {
            var mainWindow = _serviceProvider!.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;

            var systemTrayService = _serviceProvider.GetRequiredService<SystemTrayService>();
            systemTrayService.Initialize(mainWindow);
        }

        MainWindow.Show();
        MainWindow.Activate();
        Log.Information("✅ ALLOWED: Main window visible - State={State}", state);
    }

    private void HandleBlockedExpired()
    {
        Log.Warning("⛔ BLOCKED: Trial expired - Showing activation dialog");

        var loggerFactory = _serviceProvider!.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger<AutoTrans.Views.License.TrialExpiredDialog>();
        var hardwareService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.HardwareIdService>();
        var licenseService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.LicenseService>();
        var sheetsService = _serviceProvider.GetRequiredService<AutoTrans.Services.License.GoogleSheetsService>();
        var trialManager = _serviceProvider.GetRequiredService<AutoTrans.Services.License.TrialManager>();

        var dialog = new AutoTrans.Views.License.TrialExpiredDialog(
            logger, hardwareService, licenseService, sheetsService, trialManager);

        var result = dialog.ShowDialog();

        if (result == true && dialog.ActivatedSuccessfully)
        {
            Log.Information("✅ BLOCKED: User activated - Transitioning to ALLOWED_PRO");
            var stateManager = _serviceProvider.GetRequiredService<AutoTrans.Services.License.AppStateManager>();
            stateManager.TransitionTo(AutoTrans.Services.License.AppState.ALLOWED_PRO, "Activated from dialog");
        }
        else
        {
            Log.Information("❌ BLOCKED: User declined - Shutting down");
            Shutdown();
        }
    }

    private void HandleBlockedNoConnection()
    {
        Log.Error("⛔ BLOCKED: No connection to server");

        var loggerFactory = _serviceProvider!.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger<AutoTrans.Views.License.FatalErrorDialog>();

        var dialog = new AutoTrans.Views.License.FatalErrorDialog(
            logger,
            "Không kết nối được máy chủ.\n\nVui lòng kiểm tra kết nối internet và thử lại.",
            "Đã thử kết nối 2 lần (3 giây/lần) nhưng đều thất bại.\n\n" +
            "Vui lòng kiểm tra:\n" +
            "- Kết nối internet của bạn\n" +
            "- Firewall có chặn app không\n" +
            "- Thử lại sau vài phút");

        dialog.ShowDialog();
        Shutdown();
    }

    private void HandleBlockedError()
    {
        Log.Error("⛔ BLOCKED: System error");

        var loggerFactory = _serviceProvider!.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger<AutoTrans.Views.License.FatalErrorDialog>();

        var dialog = new AutoTrans.Views.License.FatalErrorDialog(
            logger,
            "Lỗi hệ thống không xác định.\n\nVui lòng liên hệ Zalo: 0376838024",
            "App gặp lỗi không mong muốn trong quá trình khởi động.\n\n" +
            "Vui lòng gửi file log cho admin:\n" +
            "Đường dẫn: new/logs/test.log");

        dialog.ShowDialog();
        Shutdown();
    }

    // === REMOVED DEAD CODE ===
    // All old startup license checking code has been moved to MainWindow.Loaded
    
    // === OLD STARTUP CODE REMOVED ===
    // All license checking moved to MainWindow.Loaded event for fast startup
    
    /*  
     *  DEAD CODE DELETED - Was causing compilation errors
     *  All this logic moved to MainWindow.Loaded event
     */
     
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
        try
        {
            var hwId = hardwareService.GetHardwareId();
            
            Log.Information("🔄 {Context}: Syncing with Sheet (retry 2 lần, 3s/lần)...", context);
            
            // ATTEMPT 1
            Log.Information("🔄 {Context}: Attempt 1 starting...", context);
            var syncResult = await sheetsService.SyncWithSheetAsync(hwId, timeoutSeconds: 3);
            Log.Information("🔄 {Context}: Attempt 1 completed - Success={Success}", context, syncResult.Success);
            
            if (!syncResult.Success)
            {
                Log.Warning("⚠️ {Context}: Attempt 1 failed - {Error}, retrying in 5s...", 
                    context, syncResult.ErrorMessage);
                
                await System.Threading.Tasks.Task.Delay(5000);
                
                // ATTEMPT 2
                Log.Information("🔄 {Context}: Attempt 2 starting...", context);
                syncResult = await sheetsService.SyncWithSheetAsync(hwId, timeoutSeconds: 3);
                Log.Information("🔄 {Context}: Attempt 2 completed - Success={Success}", context, syncResult.Success);
                
                if (!syncResult.Success)
                {
                    Log.Error("❌ {Context}: Attempt 2 failed - {Error}", context, syncResult.ErrorMessage);
                    return false; // 2 lần fail → Return false
                }
            }
            
            // ✅ Success (attempt 1 hoặc 2) → Recreate local file
            Log.Information("✅ {Context}: Sheet sync success - Recreating local file...", context);
            Log.Information("📝 {Context}: syncResult.Data Status={Status}, IsNewMachine={IsNew}", 
                context, syncResult.Data?.Status ?? "NULL", syncResult.IsNewMachine);
            
            Log.Information("🔧 {Context}: Calling trialManager.RecreateFromSheet...", context);
            trialManager.RecreateFromSheet(syncResult.Data!);
            Log.Information("✅ {Context}: trialManager.RecreateFromSheet completed", context);
            
            Log.Information("✅ {Context}: Returning true", context);
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "❌ {Context}: EXCEPTION in CheckAndRecoverFromSheetAsync - {Message}", context, ex.Message);
            return false;
        }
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

