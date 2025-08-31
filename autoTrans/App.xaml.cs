using System;
using System.Runtime.InteropServices;
using System.Windows;
using AutoTrans.Presentation.ViewModels;
using AutoTrans.Presentation.Views;
using AutoTrans.Core.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AutoTrans
{
    /// <summary>
    /// Lightweight MVVM Application with Lazy Loading - RAM Optimized
    /// </summary>
    public partial class App : System.Windows.Application
    {
        // Lazy Service Locator for RAM optimization

        // Console allocation for debug output (ported from 3old)
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AllocConsole();

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FreeConsole();

        /// <summary>
        /// Application startup - Lazy Loading Architecture for RAM optimization
        /// </summary>
        protected override void OnStartup(StartupEventArgs e)
        {
            try
            {
                // Console allocation disabled for UI testing
                // AllocConsole();
                // Console.WriteLine("=== autoTrans Lightweight Application ===");
                // Console.WriteLine($"Started at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                // Console.WriteLine("Lazy loading services for RAM optimization");
                // Console.WriteLine("==========================================");

                // SIMPLE APPROACH: Use original MainWindow but with lazy services
                var mainWindow = new MainWindow();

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
        /// Application shutdown - lightweight cleanup
        /// </summary>
        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                Console.WriteLine("==========================================");
                Console.WriteLine("autoTrans Lightweight Application shutting down...");
                Console.WriteLine($"Stopped at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                Console.WriteLine("==========================================");

                // Reset service locator for clean shutdown
                LazyServiceLocator.Instance.Reset();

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
