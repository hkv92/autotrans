using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using System;
using System.Runtime.InteropServices;
using System.Windows;
using AutoTrans.Infrastructure.DependencyInjection;
using AutoTrans.Infrastructure.Factories;
using AutoTrans.Infrastructure.Utils;
using AutoTrans.Presentation.ViewModels;
using AutoTrans.Presentation.Views;
using AutoTrans.Presentation.Services;

namespace AutoTrans
{
    /// <summary>
    /// Enterprise MVVM Application với Dependency Injection và Structured Logging
    /// </summary>
    public partial class App : System.Windows.Application
    {
        private IHost? _host;

        // Console allocation for debug output (ported from 3old)
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AllocConsole();

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FreeConsole();

        /// <summary>
        /// Application startup - khởi tạo DI container và services
        /// </summary>
        protected override async void OnStartup(StartupEventArgs e)
        {
            try
            {
                // Console allocation disabled for UI testing
                // AllocConsole();
                // Console.WriteLine("=== autoTrans Enterprise Debug Console ===");
                // Console.WriteLine($"Started at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                // Console.WriteLine("Translation service debugging enabled");
                // Console.WriteLine("==========================================");

                // HYBRID APPROACH: Simple logging thay thế Serilog (tiết kiệm 13MB)
                Console.WriteLine($"[INFO] {DateTime.Now:HH:mm:ss} autoTrans Hybrid Application starting...");

                // Tạo Host với Hybrid DI - chỉ Global Services
                _host = Host.CreateDefaultBuilder()
                    .ConfigureLogging(logging =>
                    {
                        // Minimal logging cho global services
                        logging.ClearProviders();
                        logging.AddConsole();
                        logging.SetMinimumLevel(LogLevel.Warning); // Chỉ log warnings và errors
                    })
                    .ConfigureServices((context, services) =>
                    {
                        // Chỉ đăng ký Global Services cần DI lifecycle
                        services.AddHybridAutoTransServices();
                    })
                    .Build();

                // Khởi động host
                await _host.StartAsync();

                // Test tất cả services trước khi tạo MainWindow
                TestAllServices();

                // Tạo MainWindow với Hybrid approach
                var mainWindow = CreateMainWindowHybrid();
                mainWindow.Show();

                base.OnStartup(e);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] {DateTime.Now:HH:mm:ss} Application failed to start: {ex.Message}");
                System.Windows.MessageBox.Show($"Ứng dụng không thể khởi động:\n{ex.Message}", "Lỗi khởi động",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Current.Shutdown();
            }
        }

        /// <summary>
        /// Tạo MainWindow với Hybrid approach - Factory + DI
        /// </summary>
        private MainWindow CreateMainWindowHybrid()
        {
            // Lấy Global Services từ DI
            var shortcutService = _host.Services.GetRequiredService<Core.Interfaces.IShortcutService>();
            var clipboardService = _host.Services.GetRequiredService<Core.Interfaces.IClipboardService>();
            var translationPopup = _host.Services.GetRequiredService<TranslationPopup>();

            // Lấy Business Services từ DI (đã được đăng ký qua Factory)
            var translationService = _host.Services.GetRequiredService<Core.Interfaces.ITranslationService>();
            var settingsManager = _host.Services.GetRequiredService<Core.Interfaces.ISettingsManager>();
            var languageService = _host.Services.GetRequiredService<Core.Interfaces.ILanguageService>();

            // Lấy UI Services từ DI
            var textSelectionManager = _host.Services.GetRequiredService<TextSelectionManager>();
            var uiServiceIntegrator = _host.Services.GetRequiredService<UIServiceIntegrator>();

            // Lấy loggers từ DI cho UI components
            var mainWindowLogger = _host.Services.GetRequiredService<ILogger<MainWindow>>();
            var mainViewModelLogger = _host.Services.GetRequiredService<ILogger<MainWindowViewModel>>();
            var loggerFactory = _host.Services.GetRequiredService<ILoggerFactory>();

            // Tạo MainWindowViewModel với correct constructor
            var mainWindowViewModel = new MainWindowViewModel(
                settingsManager,
                languageService,
                shortcutService,
                translationService,
                clipboardService,
                translationPopup,
                textSelectionManager,
                mainViewModelLogger);

            // Tạo MainWindow với correct constructor
            var mainWindow = new MainWindow(
                mainWindowViewModel,
                mainWindowLogger,
                uiServiceIntegrator,
                loggerFactory);

            return mainWindow;
        }

        /// <summary>
        /// Test tất cả services để đảm bảo DI hoạt động đúng
        /// </summary>
        private void TestAllServices()
        {
            try
            {
                Console.WriteLine($"[INFO] {DateTime.Now:HH:mm:ss} Testing all services...");

                // Test Global Services
                var shortcutService = _host.Services.GetRequiredService<Core.Interfaces.IShortcutService>();
                Console.WriteLine($"[INFO] ✅ IShortcutService: {shortcutService.GetType().Name}");

                var clipboardService = _host.Services.GetRequiredService<Core.Interfaces.IClipboardService>();
                Console.WriteLine($"[INFO] ✅ IClipboardService: {clipboardService.GetType().Name}");

                // Test Business Services (Factory created)
                var settingsManager = _host.Services.GetRequiredService<Core.Interfaces.ISettingsManager>();
                Console.WriteLine($"[INFO] ✅ ISettingsManager: {settingsManager.GetType().Name}");

                var translationService = _host.Services.GetRequiredService<Core.Interfaces.ITranslationService>();
                Console.WriteLine($"[INFO] ✅ ITranslationService: {translationService.GetType().Name}");

                var languageService = _host.Services.GetRequiredService<Core.Interfaces.ILanguageService>();
                Console.WriteLine($"[INFO] ✅ ILanguageService: {languageService.GetType().Name}");

                var historyService = _host.Services.GetRequiredService<Core.Interfaces.ITranslationHistoryService>();
                Console.WriteLine($"[INFO] ✅ ITranslationHistoryService: {historyService.GetType().Name}");

                var uiServiceIntegrator = _host.Services.GetRequiredService<AutoTrans.Presentation.Services.UIServiceIntegrator>();
                Console.WriteLine($"[INFO] ✅ UIServiceIntegrator: {uiServiceIntegrator.GetType().Name}");

                // Test UI Components
                var translationPopupViewModel = _host.Services.GetRequiredService<TranslationPopupViewModel>();
                Console.WriteLine($"[INFO] ✅ TranslationPopupViewModel: {translationPopupViewModel.GetType().Name}");

                var translationPopup = _host.Services.GetRequiredService<TranslationPopup>();
                Console.WriteLine($"[INFO] ✅ TranslationPopup: {translationPopup.GetType().Name}");

                // Test Transient Services
                var mainWindow = _host.Services.GetRequiredService<MainWindow>();
                Console.WriteLine($"[INFO] ✅ MainWindow: {mainWindow.GetType().Name}");

                var mainWindowViewModel = _host.Services.GetRequiredService<MainWindowViewModel>();
                Console.WriteLine($"[INFO] ✅ MainWindowViewModel: {mainWindowViewModel.GetType().Name}");

                Console.WriteLine($"[INFO] {DateTime.Now:HH:mm:ss} ✅ All services resolved successfully!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] {DateTime.Now:HH:mm:ss} Service resolution failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Application shutdown - cleanup resources
        /// </summary>
        protected override async void OnExit(ExitEventArgs e)
        {
            try
            {
                Console.WriteLine($"[INFO] {DateTime.Now:HH:mm:ss} autoTrans Hybrid Application shutting down...");

                // Cleanup ServiceFactory resources
                ServiceFactory.Cleanup();

                // Cleanup host
                if (_host != null)
                {
                    await _host.StopAsync();
                    _host.Dispose();
                }

                Console.WriteLine($"[INFO] {DateTime.Now:HH:mm:ss} Application shutdown completed");

                // Free console (ported from 3old)
                FreeConsole();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] {DateTime.Now:HH:mm:ss} Error during shutdown: {ex.Message}");
            }
            finally
            {
                base.OnExit(e);
            }
        }
    }
}
