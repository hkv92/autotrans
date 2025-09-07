using System;
using System.IO;
using System.Windows;

namespace TextReplaceTester
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            try
            {
                // Setup simple file logging like new project
                var projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory)?.Parent?.Parent?.Parent?.FullName;
                var logsDir = Path.Combine(projectRoot ?? AppDomain.CurrentDomain.BaseDirectory, "logs");
                if (!Directory.Exists(logsDir))
                    Directory.CreateDirectory(logsDir);

                // Initialize simple file logger
                SimpleLogger.Initialize(Path.Combine(logsDir, "test.log"));
                SimpleLogger.Log("🚀 APP STARTUP: TextReplaceTester starting with file logging");

                base.OnStartup(e);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Startup failed: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SimpleLogger.Log("🛑 APP SHUTDOWN: TextReplaceTester closing");
            SimpleLogger.Close();
            base.OnExit(e);
        }
    }

    /// <summary>
    /// Simple file logger similar to Serilog functionality
    /// </summary>
    public static class SimpleLogger
    {
        private static StreamWriter? _logWriter;
        private static readonly object _lock = new object();

        public static void Initialize(string logFilePath)
        {
            lock (_lock)
            {
                _logWriter = new StreamWriter(logFilePath, append: true)
                {
                    AutoFlush = true
                };
            }
        }

        public static void Log(string message)
        {
            lock (_lock)
            {
                if (_logWriter != null)
                {
                    string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    _logWriter.WriteLine($"[{timestamp} INF] {message}");
                }

                // Also output to console for debugging
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
            }
        }

        public static void Close()
        {
            lock (_lock)
            {
                _logWriter?.Close();
                _logWriter = null;
            }
        }
    }
}
