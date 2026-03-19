using System;
using System.IO;
using System.Windows;

namespace TestSheetApp
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Bắt tất cả unhandled exceptions
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            DispatcherUnhandledException += OnDispatcherUnhandledException;
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception;
            LogError("UNHANDLED EXCEPTION", ex);
            MessageBox.Show(
                $"App gặp lỗi nghiêm trọng:\n\n{ex?.Message}\n\nApp sẽ đóng.",
                "Lỗi",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        private void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            LogError("DISPATCHER EXCEPTION", e.Exception);
            MessageBox.Show(
                $"App gặp lỗi:\n\n{e.Exception.Message}\n\nXem file error.log để biết chi tiết.",
                "Lỗi",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            e.Handled = true;
        }

        private void LogError(string type, Exception? ex)
        {
            try
            {
                var logMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {type}\n" +
                                $"Message: {ex?.Message}\n" +
                                $"StackTrace:\n{ex?.StackTrace}\n" +
                                $"InnerException: {ex?.InnerException?.Message}\n" +
                                $"========================================\n\n";
                File.AppendAllText("error.log", logMessage);
            }
            catch
            {
                // Ignore logging errors
            }
        }
    }
}

