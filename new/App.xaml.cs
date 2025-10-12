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
            // Tìm project root bằng cách tìm file .csproj
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var projectRoot = baseDir;
            
            // Tìm folder chứa file .csproj (project root)
            var currentDir = new DirectoryInfo(baseDir);
            while (currentDir != null)
            {
                if (currentDir.GetFiles("*.csproj").Length > 0)
                {
                    projectRoot = currentDir.FullName;
                    break;
                }
                currentDir = currentDir.Parent;
            }
            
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

            // Test log ngay lập tức
            Log.Information("🚀 APP STARTUP: AutoTrans đang khởi động với Serilog logging");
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
            
            // ViewModels and Views
            services.AddTransient<MainViewModel>();
            services.AddTransient<MainWindow>();
            services.AddTransient<TranslationPopupWindow>();
            
            _serviceProvider = services.BuildServiceProvider();
            
            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            var systemTrayService = _serviceProvider.GetRequiredService<SystemTrayService>();
            var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();

            // ĐƠN GIẢN HÓA: App luôn khởi động trong system tray
            // Chỉ hiển thị cửa sổ chính khi user click vào system tray icon
            Log.Information("🔄 APP STARTUP: App khởi động trong system tray - click icon để hiển thị cửa sổ chính");

            // Initialize System Tray ngay khi startup (không cần đợi MainWindow load)
            systemTrayService.Initialize(mainWindow);

            // CRITICAL FIX: Low-level keyboard hook CẦN message pump từ window
            // Phải show window (có thể ẩn) để message pump hoạt động
            Log.Information("🔧 APP STARTUP: Creating hidden window for message pump...");
            mainWindow.Show();
            mainWindow.Hide(); // Ẩn ngay để không hiện UI
            Log.Information("✅ APP STARTUP: Hidden window created for keyboard hook message pump");

            // FIX: Initialize hotkeys NGAY khi startup (không đợi MainWindow.Loaded)
            // Đây là nguyên nhân hotkey không hoạt động khi app chạy nền
            Log.Information("🔧 APP STARTUP: Initializing hotkeys for background operation...");
            Task.Run(async () =>
            {
                try
                {
                    await mainViewModel.InitializeHotkeysAsync();
                    Log.Information("✅ APP STARTUP: Hotkeys initialized successfully for background mode");
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "❌ APP STARTUP: Failed to initialize hotkeys");
                }
            });
            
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
