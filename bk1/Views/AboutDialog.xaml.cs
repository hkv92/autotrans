using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Views
{
    public partial class AboutDialog : Window
    {
        private readonly ILogger<AboutDialog>? _logger;

        public AboutDialog()
        {
            InitializeComponent();
            LoadVersionInfo();
        }

        public AboutDialog(ILogger<AboutDialog> logger) : this()
        {
            _logger = logger;
        }

        private void LoadVersionInfo()
        {
            try
            {
                // Lấy version từ Assembly
                var assembly = Assembly.GetExecutingAssembly();
                var version = assembly.GetName().Version;
                
                if (version != null)
                {
                    VersionText.Text = $"Phiên bản {version.Major}.{version.Minor}.{version.Build}";
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Failed to load version info");
                VersionText.Text = "Phiên bản 0.1.0";
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void DocsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Mở BUILD.md hoặc GitHub docs
                var buildMdPath = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "..", "..", "..", "..", "..", // Navigate to project root
                    "BUILD.md"
                );

                if (System.IO.File.Exists(buildMdPath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = buildMdPath,
                        UseShellExecute = true
                    });
                    _logger?.LogInformation("Opened BUILD.md documentation");
                }
                else
                {
                    // Fallback: mở GitHub (thay YOUR_REPO bằng repo thực tế)
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "https://github.com/yourusername/autotrans",
                        UseShellExecute = true
                    });
                    _logger?.LogInformation("Opened GitHub documentation");
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to open documentation");
                MessageBox.Show("Không thể mở tài liệu. Vui lòng xem BUILD.md trong thư mục dự án.",
                    "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void FeedbackButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Mở GitHub issues (thay YOUR_REPO bằng repo thực tế)
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://github.com/yourusername/autotrans/issues",
                    UseShellExecute = true
                });
                _logger?.LogInformation("Opened GitHub issues for feedback");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to open feedback page");
                MessageBox.Show("Không thể mở trang phản hồi.",
                    "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
