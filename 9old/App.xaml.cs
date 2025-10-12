using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using cutV.Models;
using cutV.Services;
using cutV.Services.Interfaces;
using cutV.Services.MCP;
using cutV.ViewModels;
using Serilog;
using Serilog.Extensions.Logging;

namespace cutV
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private ServiceProvider? _serviceProvider;

        /// <summary>
        /// Cấu hình dependency injection khi app khởi động
        /// </summary>
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            try
            {
#if DEBUG_FULL_LOGGING
                // DEBUG: Cấu hình Serilog - ghi vào logs/ ở root project (cùng chỗ với build.log)
                var projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory)?.Parent?.Parent?.Parent?.FullName;
                var logsDir = Path.Combine(projectRoot ?? AppDomain.CurrentDomain.BaseDirectory, "logs");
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
                Log.Information("🚀 APP STARTUP: cutV đang khởi động với Serilog logging");
#else
                // RELEASE: Tắt hoàn toàn logging để tối ưu performance
                Log.Logger = new LoggerConfiguration()
                    .MinimumLevel.Fatal() // Chỉ log Fatal errors
                    .CreateLogger();
#endif

                // Cấu hình services
                var services = new ServiceCollection();

                // Thêm logging với Serilog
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

                ConfigureServices(services);
                _serviceProvider = services.BuildServiceProvider();

                // Load settings EARLY trước khi tạo bất kỳ ViewModel nào
                var settingsService = _serviceProvider.GetRequiredService<SettingsService>();
                Task.Run(async () => await settingsService.LoadAsync()).GetAwaiter().GetResult();

                // Initialize Global GPU Configuration Service
                Log.Information("🔧 APP: Initializing Global GPU Configuration Service...");
                var gpuDetectionService = new GpuDetectionService();
                GpuConfigurationService.Initialize(settingsService, gpuDetectionService);
                Task.Run(async () => await GpuConfigurationService.Instance.LoadAvailableOptionsAsync()).GetAwaiter().GetResult();
                Log.Information("✅ APP: Global GPU Configuration Service initialized");

                // Tạo và hiển thị MainWindow
                Log.Information("🏗️ APP: Tạo MainWindow...");
                var mainWindow = new MainWindow();

                Log.Information("🏗️ APP: Tạo MainViewModel...");
                var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();

                Log.Information("🏗️ APP: Set DataContext...");
                mainWindow.DataContext = mainViewModel;

                Log.Information("🎬 MAIN WINDOW: Hiển thị cửa sổ chính cutV");
                mainWindow.Show();
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Startup failed: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
        }

        /// <summary>
        /// Cấu hình các services cho dependency injection
        /// </summary>
        /// <param name="services">Service collection</param>
        private void ConfigureServices(ServiceCollection services)
        {
            // Đăng ký Serilog Logger
            services.AddSingleton<Serilog.ILogger>(Serilog.Log.Logger);

            // Đăng ký Microsoft.Extensions.Logging
            services.AddLogging(builder =>
            {
                builder.ClearProviders();
                builder.AddSerilog();
            });

            // Đăng ký services
            services.AddSingleton<SrtParser>();
            services.AddSingleton<SrtSplitter>();
            services.AddSingleton<FileService>();
            services.AddSingleton<SettingsService>();
            services.AddSingleton<IOpenRouterService, OpenRouterService>();
            services.AddSingleton<IAiRouter, AiRouterService>(); // AI Router for provider routing

            // HttpClient với timeout tăng lên cho translation tasks (file SRT dài)
            services.AddSingleton<HttpClient>(sp => new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(300) // Tăng từ 100s (default) lên 300s (5 phút)
            });

            // Đăng ký video processor
            services.AddSingleton<IVideoProcessor, FFmpegService>();

            // Đăng ký MCP services
            services.AddSingleton<IMcpService, McpService>();
            services.AddSingleton<IMcpWorkspaceService, McpWorkspaceService>();

            // Đăng ký Official MCP Service (sử dụng Official SDK)
            services.AddSingleton<OfficialMcpService>();

            // Đăng ký Content Chunking Service (chia file dài thành chunks)
            services.AddSingleton<ContentChunkingService>();

            // Đăng ký CapCut Project Service (tạo dự án CapCut từ video/audio/srt)
            services.AddSingleton<CapCutProjectService>();

            // Đăng ký Web Automation Service
            // Sử dụng UndetectedChromeDriver để bypass bot detection
            services.AddSingleton<IWebAutoService, ChromeWebAutoService>(); // ← ChromeWebAutoService (UndetectedChrome)
            // services.AddSingleton<IWebAutoService, GeminiService>(); // ← GeminiService (Playwright - backup)

            // Đăng ký MCP Orchestrator
            services.AddSingleton<McpOrchestrator>();

            // Đăng ký UndetectedChrome Service (để test bypass Cloudflare - SẼ XÓA SAU)
            services.AddSingleton<UndetectedChromeService>();

            // Đăng ký ViewModels (Singleton để share state giữa các tabs)
            services.AddSingleton<MainViewModel>();
            services.AddSingleton<NamingTabViewModel>();
            services.AddSingleton<McpSettingsViewModel>();
            services.AddSingleton<SrtTabViewModel>();
        }

        /// <summary>
        /// Cleanup khi app tắt
        /// </summary>
        protected override void OnExit(ExitEventArgs e)
        {
            _serviceProvider?.Dispose();
            Log.CloseAndFlush();
            base.OnExit(e);
        }
    }


}

