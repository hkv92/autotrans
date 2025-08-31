using System;
using System.Runtime.InteropServices;
using System.Windows;
using AutoTrans.Presentation.ViewModels;
using AutoTrans.Presentation.Views;
using AutoTrans.Infrastructure.Services;
using AutoTrans.Core.Services;
using AutoTrans.Presentation.Services;
using autoTrans.Presentation.Services;
using AutoTrans.Infrastructure.Repositories;
using AutoTrans.Infrastructure.Cache;
using AutoTrans.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AutoTrans
{
    /// <summary>
    /// Simple MVVM Application without DI Container - Optimized for RAM usage
    /// </summary>
    public partial class App : System.Windows.Application
    {
        // No more DI Host - manual object creation for RAM optimization

        // Console allocation for debug output (ported from 3old)
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AllocConsole();

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FreeConsole();

        /// <summary>
        /// Application startup - tạo objects thủ công để tối ưu RAM
        /// </summary>
        protected override void OnStartup(StartupEventArgs e)
        {
            try
            {
                // Console allocation disabled for UI testing
                // AllocConsole();
                // Console.WriteLine("=== autoTrans Simple Application ===");
                // Console.WriteLine($"Started at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                // Console.WriteLine("Manual object creation for RAM optimization");
                // Console.WriteLine("==========================================");

                // Simple logging - no Serilog overhead
                var loggerFactory = NullLoggerFactory.Instance;
                var logger = loggerFactory.CreateLogger<App>();

                // Tạo services thủ công - no DI overhead
                // Tạo Repository và Cache layers thủ công
                var settingsRepository = new FileSettingsRepository(loggerFactory.CreateLogger<FileSettingsRepository>());
                var settingsCache = new InMemorySettingsCacheService(loggerFactory.CreateLogger<InMemorySettingsCacheService>());
                var settingsManager = new SettingsManager(settingsRepository, settingsCache, loggerFactory.CreateLogger<SettingsManager>());

                var languageService = new LanguageService();
                var shortcutService = new ShortcutService(loggerFactory.CreateLogger<ShortcutService>());

                // Tạo TranslationPopupViewModel và TranslationPopup
                var translationPopupViewModel = new TranslationPopupViewModel(
                    settingsManager,
                    loggerFactory.CreateLogger<TranslationPopupViewModel>());

                var translationPopup = new TranslationPopup(
                    translationPopupViewModel,
                    loggerFactory.CreateLogger<TranslationPopup>());

                // Tạo ViewModels
                var mainWindowViewModel = new MainWindowViewModel(
                    settingsManager,
                    languageService,
                    shortcutService,
                    null, // translationService - will be null for now
                    translationPopup,
                    loggerFactory.CreateLogger<MainWindowViewModel>());

                var uiServiceIntegrator = new UIServiceIntegrator();

                // Tạo và hiển thị MainWindow thủ công
                var mainWindow = new MainWindow(
                    mainWindowViewModel,
                    loggerFactory.CreateLogger<MainWindow>(),
                    uiServiceIntegrator,
                    loggerFactory);

                mainWindow.Show();

                base.OnStartup(e);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ứng dụng không thể khởi động:\n{ex.Message}", "Lỗi khởi động",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Current.Shutdown();
            }
        }

        /// <summary>
        /// Application shutdown - simple cleanup
        /// </summary>
        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                Console.WriteLine("==========================================");
                Console.WriteLine("autoTrans Simple Application shutting down...");
                Console.WriteLine($"Stopped at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                Console.WriteLine("==========================================");

                // Simple cleanup - no DI host to dispose
                // Free console (ported from 3old)
                FreeConsole();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR during shutdown: {ex.Message}");
            }
            finally
            {
                base.OnExit(e);
            }
        }
    }
}
