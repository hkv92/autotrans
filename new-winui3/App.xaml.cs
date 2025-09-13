using Microsoft.UI.Xaml.Navigation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using System;
using System.IO;

namespace autoTrans
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : Application
    {
        private Window window = Window.Current;
        public static Window? MainWindow { get; private set; }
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

                // AutoTrans Core Services (migrated from WPF)
                services.AddSingleton<Services.SettingsService>();
                services.AddSingleton<Services.TranslationService>();
                services.AddSingleton<Services.ClipboardService>();

                // AutoTrans Hotkey Services (migrated from WPF)
                services.AddSingleton<Infrastructure.GlobalKeyboardHook>();
                services.AddSingleton<Services.GlobalHotkeyService>();
                services.AddSingleton<Services.SmartPureHotkeyService>();
                services.AddSingleton<Services.HybridHotkeyService>();

                // AutoTrans System Tray Service (migrated from WPF)
                services.AddSingleton<Services.SystemTrayService>();

                // Test Services (mimic AutoTrans WPF patterns)
                services.AddSingleton<Services.GlobalHotkeyTestService>();
                services.AddSingleton<Services.DependencyInjectionTestService>();
                services.AddTransient<Services.DependencyInjectionTestService.TestService>();
                services.AddSingleton<Services.CoreServicesTestService>();
                services.AddSingleton<Services.HotkeyServicesTestService>();
                services.AddSingleton<Services.SystemTrayTestService>();
                services.AddSingleton<Services.DependencyInjectionSetupService>();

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
            window ??= new Window();
            MainWindow = window; // Store reference for global access

            if (window.Content is not Frame rootFrame)
            {
                rootFrame = new Frame();
                rootFrame.NavigationFailed += OnNavigationFailed;
                window.Content = rootFrame;
            }

            _ = rootFrame.Navigate(typeof(MainPage), e.Arguments);
            window.Activate();
        }

        /// <summary>
        /// Invoked when Navigation to a certain page fails
        /// </summary>
        /// <param name="sender">The Frame which failed navigation</param>
        /// <param name="e">Details about the navigation failure</param>
        void OnNavigationFailed(object sender, NavigationFailedEventArgs e)
        {
            throw new Exception("Failed to load Page " + e.SourcePageType.FullName);
        }
    }
}
