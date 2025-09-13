using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using System;
using System.IO;
using AutoTrans.Views;
using AutoTrans.Services;
using AutoTrans.Infrastructure;

namespace AutoTrans
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : Application
    {
        private Views.MainWindow? _mainWindow;
        public static ServiceProvider? ServiceProvider { get; private set; }

        /// <summary>
        /// Initializes the singleton application object.  This is the first line of authored code
        /// executed, and as such is the logical equivalent of main() or WinMain().
        /// </summary>
        public App()
        {
            this.InitializeComponent();
            ConfigureDependencyInjection();
        }

        /// <summary>
        /// Configure Dependency Injection for WinUI 3 - Test AutoTrans WPF patterns
        /// </summary>
        private void ConfigureDependencyInjection()
        {
            try
            {
                // Configure Serilog (same as AutoTrans WPF)
                var projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory)?.Parent?.Parent?.Parent?.FullName;
                var logsDir = Path.Combine(projectRoot ?? AppDomain.CurrentDomain.BaseDirectory, "logs");
                if (!Directory.Exists(logsDir))
                    Directory.CreateDirectory(logsDir);

                Log.Logger = new LoggerConfiguration()
                    .MinimumLevel.Information()
                    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                    .WriteTo.File(Path.Combine(logsDir, "winui3-test.log"),
                        outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] {Message:lj}{NewLine}{Exception}",
                        rollingInterval: Serilog.RollingInterval.Infinite,
                        retainedFileCountLimit: null,
                        flushToDiskInterval: TimeSpan.FromSeconds(1))
                    .CreateLogger();

                Log.Information("🚀 WINUI3 DI TEST: Starting Dependency Injection configuration");

                var services = new ServiceCollection();

                // Serilog logging (same as AutoTrans WPF)
                services.AddLogging(builder =>
                {
                    builder.ClearProviders();
                    builder.AddSerilog();
                });

                // HTTP Client (same as AutoTrans WPF)
                services.AddHttpClient();

                // Core services
                services.AddSingleton<SettingsService>();
                services.AddSingleton<GlobalKeyboardHook>();
                services.AddSingleton<SmartPureHotkeyService>();
                services.AddSingleton<SystemTrayService>();

                // Build ServiceProvider
                ServiceProvider = services.BuildServiceProvider();

                Log.Information("✅ WINUI3 DI TEST: Dependency Injection configured successfully");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "❌ WINUI3 DI TEST: Failed to configure Dependency Injection");
            }
        }

        /// <summary>
        /// Invoked when the application is launched normally by the end user.  Other entry points
        /// will be used such as when the application is launched to open a specific file.
        /// </summary>
        /// <param name="e">Details about the launch request and process.</param>
        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            try
            {
                Log.Information("🚀 AutoTrans WinUI 3 launching...");

                // Create and show MainWindow
                _mainWindow = new Views.MainWindow();
                _mainWindow.Activate();

                // Initialize system tray with DI
                var tray = ServiceProvider?.GetService<SystemTrayService>();
                tray?.Initialize(_mainWindow);

                // Start smart hotkey service (fire-and-forget)
                var smartHotkeys = ServiceProvider?.GetService<SmartPureHotkeyService>();
                _ = smartHotkeys?.InitializeAsync();

                Log.Information("✅ AutoTrans WinUI 3 launched successfully");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "❌ Failed to launch AutoTrans WinUI 3");
                throw;
            }
        }


    }
}
