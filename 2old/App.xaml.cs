using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using System;
using System.Runtime.InteropServices;
using System.Windows;
using AutoTrans.Infrastructure.DependencyInjection;
using AutoTrans.Presentation.ViewModels;
using AutoTrans.Presentation.Views;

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
                // Allocate console window for debug output (ported from 3old)
                AllocConsole();
                Console.WriteLine("=== autoTrans Enterprise Debug Console ===");
                Console.WriteLine($"Started at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                Console.WriteLine("Translation service debugging enabled");
                Console.WriteLine("==========================================");

                // Khởi tạo Serilog từ configuration
                var configuration = new ConfigurationBuilder()
                    .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                    .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production"}.json", optional: true)
                    .AddEnvironmentVariables()
                    .Build();

                Log.Logger = new LoggerConfiguration()
                    .ReadFrom.Configuration(configuration)
                    .CreateLogger();

                Log.Debug("autoTrans Enterprise MVVM Application starting...");

                // Tạo Host với DI container
                _host = Host.CreateDefaultBuilder()
                    .UseSerilog()
                    .ConfigureServices((context, services) =>
                    {
                        // Đăng ký tất cả services
                        services.AddAutoTransServices();
                    })
                    .Build();

                // Khởi động host
                await _host.StartAsync();

                // Tạo và hiển thị MainWindow với DI
                var mainWindow = _host.Services.GetRequiredService<MainWindow>();
                mainWindow.Show();

                base.OnStartup(e);
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "❌ Application failed to start");
                System.Windows.MessageBox.Show($"Ứng dụng không thể khởi động:\n{ex.Message}", "Lỗi khởi động",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Current.Shutdown();
            }
        }

        /// <summary>
        /// Application shutdown - cleanup resources
        /// </summary>
        protected override async void OnExit(ExitEventArgs e)
        {
            try
            {
                Console.WriteLine("==========================================");
                Console.WriteLine("autoTrans Enterprise shutting down...");
                Console.WriteLine($"Stopped at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                Console.WriteLine("==========================================");

                Log.Information("🔄 Application shutting down...");

                // Cleanup host
                if (_host != null)
                {
                    await _host.StopAsync();
                    _host.Dispose();
                }

                // Cleanup Serilog
                Log.Information("✅ Application shutdown completed");
                Log.CloseAndFlush();

                // Free console (ported from 3old)
                FreeConsole();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR during shutdown: {ex.Message}");
                Log.Fatal(ex, "❌ Error during application shutdown");
            }
            finally
            {
                base.OnExit(e);
            }
        }
    }
}
