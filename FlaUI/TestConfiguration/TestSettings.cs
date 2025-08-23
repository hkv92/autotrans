using System.Configuration;
using System.IO;

namespace AutoTrans.UITests.TestConfiguration
{
    /// <summary>
    /// Centralized test configuration settings
    /// </summary>
    public static class TestSettings
    {
        #region Application Settings
        /// <summary>
        /// Path to the AutoTrans executable
        /// </summary>
        public static string ApplicationPath => 
            ConfigurationManager.AppSettings["ApplicationPath"] ?? 
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", 
                "autoTrans", "bin", "Debug", "net8.0-windows", "autoTrans.exe");

        /// <summary>
        /// Application startup timeout in seconds
        /// </summary>
        public static int ApplicationStartupTimeout => 
            int.Parse(ConfigurationManager.AppSettings["ApplicationStartupTimeout"] ?? "30");

        /// <summary>
        /// Application shutdown timeout in seconds
        /// </summary>
        public static int ApplicationShutdownTimeout => 
            int.Parse(ConfigurationManager.AppSettings["ApplicationShutdownTimeout"] ?? "10");
        #endregion

        #region Test Execution Settings
        /// <summary>
        /// Default element find timeout in seconds
        /// </summary>
        public static int DefaultElementTimeout => 
            int.Parse(ConfigurationManager.AppSettings["DefaultElementTimeout"] ?? "5");

        /// <summary>
        /// Default wait timeout for conditions in seconds
        /// </summary>
        public static int DefaultWaitTimeout => 
            int.Parse(ConfigurationManager.AppSettings["DefaultWaitTimeout"] ?? "10");

        /// <summary>
        /// Delay between key presses in milliseconds
        /// </summary>
        public static int KeyPressDelay => 
            int.Parse(ConfigurationManager.AppSettings["KeyPressDelay"] ?? "50");

        /// <summary>
        /// Delay after UI actions in milliseconds
        /// </summary>
        public static int UIActionDelay => 
            int.Parse(ConfigurationManager.AppSettings["UIActionDelay"] ?? "100");

        /// <summary>
        /// Whether to take screenshots on test failure
        /// </summary>
        public static bool TakeScreenshotsOnFailure => 
            bool.Parse(ConfigurationManager.AppSettings["TakeScreenshotsOnFailure"] ?? "true");

        /// <summary>
        /// Whether to take screenshots for all tests
        /// </summary>
        public static bool TakeScreenshotsAlways => 
            bool.Parse(ConfigurationManager.AppSettings["TakeScreenshotsAlways"] ?? "false");
        #endregion

        #region Logging Settings
        /// <summary>
        /// Log level (Debug, Information, Warning, Error)
        /// </summary>
        public static string LogLevel => 
            ConfigurationManager.AppSettings["LogLevel"] ?? "Information";

        /// <summary>
        /// Whether to log to console
        /// </summary>
        public static bool LogToConsole => 
            bool.Parse(ConfigurationManager.AppSettings["LogToConsole"] ?? "true");

        /// <summary>
        /// Whether to log to file
        /// </summary>
        public static bool LogToFile => 
            bool.Parse(ConfigurationManager.AppSettings["LogToFile"] ?? "true");

        /// <summary>
        /// Log file path
        /// </summary>
        public static string LogFilePath => 
            ConfigurationManager.AppSettings["LogFilePath"] ?? 
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs", "UITests.log");
        #endregion

        #region Test Data Settings
        /// <summary>
        /// Directory for test screenshots
        /// </summary>
        public static string ScreenshotDirectory => 
            ConfigurationManager.AppSettings["ScreenshotDirectory"] ?? 
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Screenshots");

        /// <summary>
        /// Directory for test results
        /// </summary>
        public static string TestResultsDirectory => 
            ConfigurationManager.AppSettings["TestResultsDirectory"] ?? 
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestResults");

        /// <summary>
        /// Directory for test logs
        /// </summary>
        public static string LogDirectory => 
            ConfigurationManager.AppSettings["LogDirectory"] ?? 
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
        #endregion

        #region Performance Settings
        /// <summary>
        /// Maximum test execution time in minutes
        /// </summary>
        public static int MaxTestExecutionTimeMinutes => 
            int.Parse(ConfigurationManager.AppSettings["MaxTestExecutionTimeMinutes"] ?? "5");

        /// <summary>
        /// Performance test iteration count
        /// </summary>
        public static int PerformanceTestIterations => 
            int.Parse(ConfigurationManager.AppSettings["PerformanceTestIterations"] ?? "10");

        /// <summary>
        /// Performance test timeout in milliseconds
        /// </summary>
        public static int PerformanceTestTimeoutMs => 
            int.Parse(ConfigurationManager.AppSettings["PerformanceTestTimeoutMs"] ?? "5000");
        #endregion

        #region Environment Settings
        /// <summary>
        /// Test environment (Development, Staging, Production)
        /// </summary>
        public static string TestEnvironment => 
            ConfigurationManager.AppSettings["TestEnvironment"] ?? "Development";

        /// <summary>
        /// Whether running in CI/CD environment
        /// </summary>
        public static bool IsCI => 
            bool.Parse(ConfigurationManager.AppSettings["IsCI"] ?? "false") ||
            !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI"));

        /// <summary>
        /// Whether to run in headless mode (if supported)
        /// </summary>
        public static bool HeadlessMode => 
            bool.Parse(ConfigurationManager.AppSettings["HeadlessMode"] ?? "false");
        #endregion

        #region Validation Methods
        /// <summary>
        /// Validate all test settings
        /// </summary>
        public static void ValidateSettings()
        {
            var errors = new List<string>();

            // Validate application path
            if (!File.Exists(ApplicationPath))
            {
                errors.Add($"Application not found at: {ApplicationPath}");
            }

            // Validate timeout values
            if (ApplicationStartupTimeout <= 0)
            {
                errors.Add("ApplicationStartupTimeout must be greater than 0");
            }

            if (DefaultElementTimeout <= 0)
            {
                errors.Add("DefaultElementTimeout must be greater than 0");
            }

            // Validate directories
            try
            {
                Directory.CreateDirectory(ScreenshotDirectory);
                Directory.CreateDirectory(TestResultsDirectory);
                Directory.CreateDirectory(LogDirectory);
            }
            catch (Exception ex)
            {
                errors.Add($"Failed to create test directories: {ex.Message}");
            }

            if (errors.Any())
            {
                throw new InvalidOperationException($"Test configuration validation failed:\n{string.Join("\n", errors)}");
            }
        }

        /// <summary>
        /// Get all settings as a dictionary for logging
        /// </summary>
        public static Dictionary<string, object> GetAllSettings()
        {
            return new Dictionary<string, object>
            {
                { nameof(ApplicationPath), ApplicationPath },
                { nameof(ApplicationStartupTimeout), ApplicationStartupTimeout },
                { nameof(ApplicationShutdownTimeout), ApplicationShutdownTimeout },
                { nameof(DefaultElementTimeout), DefaultElementTimeout },
                { nameof(DefaultWaitTimeout), DefaultWaitTimeout },
                { nameof(KeyPressDelay), KeyPressDelay },
                { nameof(UIActionDelay), UIActionDelay },
                { nameof(TakeScreenshotsOnFailure), TakeScreenshotsOnFailure },
                { nameof(TakeScreenshotsAlways), TakeScreenshotsAlways },
                { nameof(LogLevel), LogLevel },
                { nameof(LogToConsole), LogToConsole },
                { nameof(LogToFile), LogToFile },
                { nameof(LogFilePath), LogFilePath },
                { nameof(ScreenshotDirectory), ScreenshotDirectory },
                { nameof(TestResultsDirectory), TestResultsDirectory },
                { nameof(LogDirectory), LogDirectory },
                { nameof(MaxTestExecutionTimeMinutes), MaxTestExecutionTimeMinutes },
                { nameof(PerformanceTestIterations), PerformanceTestIterations },
                { nameof(PerformanceTestTimeoutMs), PerformanceTestTimeoutMs },
                { nameof(TestEnvironment), TestEnvironment },
                { nameof(IsCI), IsCI },
                { nameof(HeadlessMode), HeadlessMode }
            };
        }
        #endregion
    }
}
