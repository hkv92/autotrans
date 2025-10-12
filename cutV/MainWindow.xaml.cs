using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using cutV.Services;
using cutV.ViewModels;
using Serilog;

namespace cutV
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // GPU/CPU configuration được quản lý bởi GpuConfigurationService (Global)
            Loaded += OnWindowLoaded;

            // ✅ Tắt Chrome khi đóng app
            Closing += OnWindowClosing;
        }

        /// <summary>
        /// Window loaded event
        /// </summary>
        private async void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            // Tắt auto-focus vào TextBox đầu tiên
            MainTabControl.Focus();

            // NOTE: EncodingMethodComboBox đã được di chuyển vào Settings Dialog
            // GPU/CPU configuration giờ được quản lý bởi GpuConfigurationService (Global)
            // Không cần load GPU options ở đây nữa
        }



        /// <summary>
        /// Xử lý khi file được drop vào window
        /// </summary>
        private void Window_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (DataContext is MainViewModel viewModel)
                {
                    viewModel.HandleDroppedFiles(files);
                }
            }
        }

        /// <summary>
        /// Xử lý khi drag over window
        /// </summary>
        private void Window_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                var hasValidFile = files.Any(file =>
                {
                    var ext = System.IO.Path.GetExtension(file).ToLower();
                    return ext == ".mp4" || ext == ".avi" || ext == ".mkv" ||
                           ext == ".mov" || ext == ".srt";
                });

                e.Effects = hasValidFile ? DragDropEffects.Copy : DragDropEffects.None;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }

            e.Handled = true;
        }

        /// <summary>
        /// Xử lý khi slider thay đổi - tự động lưu settings
        /// </summary>
        private void OnSliderValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.SaveSettingsCommand?.Execute(null);
            }
        }

        /// <summary>
        /// Xử lý khi checkbox thay đổi - tự động lưu settings
        /// </summary>
        private void OnCheckBoxChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.SaveSettingsCommand?.Execute(null);
            }
        }

        /// <summary>
        /// Tự động select all text khi TextBox được focus
        /// </summary>
        private void TextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox textBox && !string.IsNullOrEmpty(textBox.Text))
            {
                textBox.SelectAll();
            }
        }

        /// <summary>
        /// Tự động select all text khi double-click TextBox
        /// </summary>
        private void TextBox_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is TextBox textBox && !string.IsNullOrEmpty(textBox.Text))
            {
                textBox.SelectAll();
            }
        }

        #region TextBox Input Validation

        /// <summary>
        /// Chỉ cho phép nhập số thập phân (cho threshold)
        /// </summary>
        private void OnNumericTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            // Cho phép số, dấu chấm và dấu phẩy
            if (!char.IsDigit(e.Text, 0) && e.Text != "." && e.Text != ",")
            {
                e.Handled = true;
            }
        }

        /// <summary>
        /// Chỉ cho phép nhập số nguyên (cho frames và quality)
        /// </summary>
        private void OnIntegerTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            // Chỉ cho phép số
            if (!char.IsDigit(e.Text, 0))
            {
                e.Handled = true;
            }
        }

        /// <summary>
        /// Validate threshold khi mất focus
        /// </summary>
        private void OnThresholdTextBoxLostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox textBox && DataContext is MainViewModel viewModel)
            {
                if (double.TryParse(textBox.Text.Replace(',', '.'), out double value))
                {
                    // Giới hạn trong khoảng 0.0-1.0 (official FFmpeg range)
                    value = Math.Max(0.0, Math.Min(1.0, value));
                    // Fix floating point precision: round to 2 decimal places
                    value = Math.Round(value, 2);
                    viewModel.ProcessingConfiguration.SceneThreshold = value;
                    viewModel.SaveSettingsCommand?.Execute(null);
                }
                else
                {
                    // Reset về giá trị hiện tại nếu không hợp lệ
                    textBox.Text = viewModel.ProcessingConfiguration.SceneThreshold.ToString("F2");
                }
            }
        }

        /// <summary>
        /// Validate min duration khi mất focus - đơn giản như 2old
        /// </summary>
        private void OnMinDurationTextBoxLostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox textBox && DataContext is MainViewModel viewModel)
            {
                if (double.TryParse(textBox.Text, out double value))
                {
                    // Giới hạn trong khoảng 0-30 giây (0 = không loại bỏ)
                    value = Math.Max(0.0, Math.Min(30.0, value));
                    viewModel.ProcessingConfiguration.MinSceneDuration = value;
                    viewModel.SaveSettingsCommand?.Execute(null);
                }
                else
                {
                    // Reset về giá trị hiện tại nếu không hợp lệ
                    textBox.Text = viewModel.ProcessingConfiguration.MinSceneDuration.ToString("F0");
                }
            }
        }

        /// <summary>
        /// Validate output quality khi mất focus
        /// </summary>
        private void OnOutputQualityTextBoxLostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox textBox && DataContext is MainViewModel viewModel)
            {
                if (int.TryParse(textBox.Text, out int value))
                {
                    // Giới hạn trong khoảng CRF 0-51 (0=lossless, 23=default, 51=worst)
                    value = Math.Max(0, Math.Min(51, value));
                    viewModel.ProcessingConfiguration.OutputQuality = value;
                    viewModel.SaveSettingsCommand?.Execute(null);
                }
                else
                {
                    // Reset về giá trị hiện tại nếu không hợp lệ
                    textBox.Text = viewModel.ProcessingConfiguration.OutputQuality.ToString();
                }
            }
        }

        #endregion

        #region SpinBox Button Handlers

        /// <summary>
        /// Tăng ngưỡng phát hiện cảnh
        /// </summary>
        private void OnThresholdUpClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                var current = viewModel.ProcessingConfiguration.SceneThreshold;
                var newValue = Math.Min(1.0, current + 0.05);
                // Fix floating point precision: round to 2 decimal places
                newValue = Math.Round(newValue, 2);
                viewModel.ProcessingConfiguration.SceneThreshold = newValue;
                viewModel.SaveSettingsCommand?.Execute(null);
            }
        }

        /// <summary>
        /// Giảm ngưỡng phát hiện cảnh
        /// </summary>
        private void OnThresholdDownClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                var current = viewModel.ProcessingConfiguration.SceneThreshold;
                var newValue = Math.Max(0.0, current - 0.05);
                // Fix floating point precision: round to 2 decimal places
                newValue = Math.Round(newValue, 2);
                viewModel.ProcessingConfiguration.SceneThreshold = newValue;
                viewModel.SaveSettingsCommand?.Execute(null);
            }
        }

        /// <summary>
        /// Tăng độ dài tối thiểu cảnh - Đơn giản như 2old: 1s step (1→30)
        /// </summary>
        private void OnMinDurationUpClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                var current = viewModel.ProcessingConfiguration.MinSceneDuration;
                var newValue = Math.Min(30.0, current + 1.0); // Step 1s, max 30s

                viewModel.ProcessingConfiguration.MinSceneDuration = newValue;
                viewModel.SaveSettingsCommand?.Execute(null);
            }
        }

        /// <summary>
        /// Giảm độ dài tối thiểu cảnh - Đơn giản như 2old: 1s step (30→1)
        /// </summary>
        private void OnMinDurationDownClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                var current = viewModel.ProcessingConfiguration.MinSceneDuration;
                var newValue = Math.Max(0.0, current - 1.0); // Step 1s, min 0s (0 = không loại bỏ)

                viewModel.ProcessingConfiguration.MinSceneDuration = newValue;
                viewModel.SaveSettingsCommand?.Execute(null);
            }
        }

        /// <summary>
        /// NumericUpDown ValueChanged event for Threshold
        /// </summary>
        private void OnThresholdValueChanged(object sender, EventArgs e)
        {
            if (DataContext is MainViewModel viewModel && sender is HandyControl.Controls.NumericUpDown numericUpDown)
            {
                var newValue = Math.Round(numericUpDown.Value, 2); // Round to 2 decimal places
                viewModel.ProcessingConfiguration.SceneThreshold = newValue;
                viewModel.SaveSettingsCommand?.Execute(null);
            }
        }

        /// <summary>
        /// NumericUpDown ValueChanged event for MinDuration
        /// </summary>
        private void OnMinDurationValueChanged(object sender, EventArgs e)
        {
            if (DataContext is MainViewModel viewModel && sender is HandyControl.Controls.NumericUpDown numericUpDown)
            {
                var newValue = numericUpDown.Value;
                viewModel.ProcessingConfiguration.MinSceneDuration = newValue;
                viewModel.SaveSettingsCommand?.Execute(null);
            }
        }

        /// <summary>
        /// NumericUpDown ValueChanged event for OutputQuality
        /// </summary>
        private void OnOutputQualityValueChanged(object sender, EventArgs e)
        {
            if (DataContext is MainViewModel viewModel && sender is HandyControl.Controls.NumericUpDown numericUpDown)
            {
                var newValue = (int)Math.Round(numericUpDown.Value);
                viewModel.ProcessingConfiguration.OutputQuality = newValue;
                viewModel.SaveSettingsCommand?.Execute(null);
            }
        }

        /// <summary>
        /// Tăng CRF (chất lượng thấp hơn, file nhỏ hơn)
        /// </summary>
        private void OnOutputQualityUpClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                var current = viewModel.ProcessingConfiguration.OutputQuality;
                var newValue = Math.Min(51, current + 1); // Nút ▲ = CRF tăng = số tăng (trực quan)
                viewModel.ProcessingConfiguration.OutputQuality = newValue;
                viewModel.SaveSettingsCommand?.Execute(null);
            }
        }

        /// <summary>
        /// Giảm CRF (chất lượng cao hơn, file lớn hơn)
        /// </summary>
        private void OnOutputQualityDownClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                var current = viewModel.ProcessingConfiguration.OutputQuality;
                var newValue = Math.Max(0, current - 1); // Nút ▼ = CRF giảm = số giảm (trực quan)
                viewModel.ProcessingConfiguration.OutputQuality = newValue;
                viewModel.SaveSettingsCommand?.Execute(null);
            }
        }



        #endregion

        #region Credit Display and Settings

        /// <summary>
        /// Settings button click handler - Open settings dialog
        /// </summary>
        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var settingsDialog = new Views.SettingsDialog
                {
                    Owner = this
                };
                settingsDialog.ShowDialog();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "❌ MAIN WINDOW: Error opening settings dialog");
                MessageBox.Show($"Lỗi khi mở cấu hình:\n{ex.Message}",
                              "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Refresh credit balance button click handler
        /// </summary>
        private async void RefreshCreditButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (DataContext is MainViewModel viewModel)
                {
                    // Disable button during refresh
                    RefreshCreditButton.IsEnabled = false;
                    RefreshCreditButton.Content = "⟳"; // Spinning icon

                    // Refresh credit balance
                    await viewModel.RefreshCreditBalanceAsync();

                    // Reset button
                    RefreshCreditButton.Content = "⟲";
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "❌ MAIN WINDOW: Error refreshing credit balance");
                MessageBox.Show($"Lỗi khi làm mới credit balance:\n{ex.Message}",
                              "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                RefreshCreditButton.IsEnabled = true;
                RefreshCreditButton.Content = "⟲";
            }
        }

        #endregion

        /// <summary>
        /// Xử lý khi đóng app - Tắt Chrome
        /// </summary>
        private async void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                Log.Information("🚪 APP CLOSING: Bắt đầu dọn dẹp...");

                if (DataContext is MainViewModel viewModel)
                {
                    // Tắt Chrome nếu đang chạy
                    if (viewModel.SrtTabViewModel != null)
                    {
                        Log.Information("🌐 APP CLOSING: Disposing SrtTabViewModel (closing Chrome)...");
                        await viewModel.SrtTabViewModel.DisposeAsync();
                    }

                    Log.Information("✅ APP CLOSING: Cleanup completed");
                }

                Log.Information("✅ APP CLOSING: Hoàn thành dọn dẹp");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "❌ APP CLOSING: Lỗi khi dọn dẹp");
            }
        }

    }
}