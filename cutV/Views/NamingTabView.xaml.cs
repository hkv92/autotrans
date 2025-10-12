using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using cutV.ViewModels;
using cutV.Models;
using Microsoft.Win32;

namespace cutV.Views
{
    /// <summary>
    /// Interaction logic for NamingTabView.xaml
    /// </summary>
    public partial class NamingTabView : UserControl
    {
        private System.Windows.Threading.DispatcherTimer? _updateTimer;

        public NamingTabView()
        {
            InitializeComponent();

            // Setup ComboBox để hiển thị placeholder khi trống
            Loaded += OnNamingTabViewLoaded;

            // Initialize timer để debounce ComboBox updates
            _updateTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100) // 100ms debounce
            };
            _updateTimer.Tick += OnUpdateTimerTick;
        }

        /// <summary>
        /// SystemPrompt TextBox got focus - Auto-select all text
        /// </summary>
        private void SystemPromptTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox textBox && !string.IsNullOrEmpty(textBox.Text))
            {
                textBox.SelectAll();
            }
        }

        /// <summary>
        /// SystemPrompt TextBox double-click - Auto-select all text
        /// </summary>
        private void SystemPromptTextBox_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is TextBox textBox && !string.IsNullOrEmpty(textBox.Text))
            {
                textBox.SelectAll();
            }
        }

        /// <summary>
        /// Handle mouse wheel scroll trên model ComboBox để chuyển đổi model nhanh
        /// </summary>
        private void OnModelComboBoxMouseWheel(object sender, MouseWheelEventArgs e)
        {
            try
            {
                if (DataContext is not NamingTabViewModel viewModel)
                    return;

                var comboBox = sender as ComboBox;
                if (comboBox?.ItemsSource == null)
                    return;

                var models = viewModel.AiConfig.AvailableModels;
                if (models.Count == 0)
                    return;

                var currentModel = viewModel.AiConfig.SelectedModel;
                var currentIndex = models.IndexOf(currentModel);

                // Nếu không tìm thấy model hiện tại, không làm gì
                if (currentIndex == -1)
                    return;

                int newIndex;
                if (e.Delta > 0) // Scroll lên → model trước đó
                {
                    newIndex = currentIndex - 1;
                    if (newIndex < 0)
                        newIndex = models.Count - 1; // Wrap to last model
                }
                else // Scroll xuống → model tiếp theo
                {
                    newIndex = currentIndex + 1;
                    if (newIndex >= models.Count)
                        newIndex = 0; // Wrap to first model
                }

                // Chuyển đổi model
                var newModel = models[newIndex];
                viewModel.AiConfig.SelectedModel = newModel;

                // Mark event as handled để không scroll container
                e.Handled = true;

                Serilog.Log.Information("🖱️ MOUSE WHEEL: Changed model from '{OldModel}' to '{NewModel}' (Index: {OldIndex} → {NewIndex})",
                                       currentModel, newModel, currentIndex, newIndex);
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "❌ MOUSE WHEEL: Failed to handle model selection");
            }
        }

        /// <summary>
        /// Setup ComboBox handling khi view loaded
        /// ENHANCED: Added ComboBox selection event logging
        /// </summary>
        private void OnNamingTabViewLoaded(object sender, RoutedEventArgs e)
        {
            // Monitor DataContext changes để update ComboBox state
            if (DataContext is NamingTabViewModel viewModel)
            {
                // Subscribe to AvailableModels collection changes
                viewModel.AiConfig.AvailableModels.CollectionChanged += OnAvailableModelsChanged;
                // 🔴 Also subscribe to ConnectionStatus changes to update ComboBox when status changes
                viewModel.AiConfig.PropertyChanged += OnAiConfigPropertyChanged;

                // 🔍 DEBUG: ModelSelectionComboBox moved to McpSettingsView - no longer available here
                // ModelSelectionComboBox.SelectionChanged += OnComboBoxSelectionChanged;
                // ModelSelectionComboBox.DropDownOpened += OnComboBoxDropDownOpened;
                // ModelSelectionComboBox.DropDownClosed += OnComboBoxDropDownClosed;

                UpdateComboBoxState(viewModel);
            }
        }

        /// <summary>
        /// 🔍 DEBUG: Log ComboBox selection changes để trace UI interactions
        /// </summary>
        private void OnComboBoxSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var stackTrace = new System.Diagnostics.StackTrace(1, true);
            var callerFrame = stackTrace.GetFrame(0);
            var callerMethod = callerFrame?.GetMethod()?.Name ?? "Unknown";
            var callerLine = callerFrame?.GetFileLineNumber() ?? 0;

            var oldValue = e.RemovedItems.Count > 0 ? e.RemovedItems[0]?.ToString() : "null";
            var newValue = e.AddedItems.Count > 0 ? e.AddedItems[0]?.ToString() : "null";

            Serilog.Log.Warning("🔍 COMBOBOX SELECTION: Changed from '{OldValue}' to '{NewValue}' | Caller: {Method}:{Line} | Thread: {Thread}",
                oldValue, newValue, callerMethod, callerLine, System.Threading.Thread.CurrentThread.ManagedThreadId);

            // 🔍 Log stack trace khi selection thành null
            if (string.IsNullOrEmpty(newValue) || newValue == "null")
            {
                Serilog.Log.Error("💥 COMBOBOX NULL SELECTION: ComboBox selection changed to null! Full stack trace:\n{StackTrace}",
                    stackTrace.ToString());
            }
        }

        /// <summary>
        /// 🔍 DEBUG: Log ComboBox dropdown events
        /// </summary>
        private void OnComboBoxDropDownOpened(object sender, EventArgs e)
        {
            Serilog.Log.Information("🔍 COMBOBOX DEBUG: DropDown opened");
        }

        /// <summary>
        /// 🔍 DEBUG: Log ComboBox dropdown events
        /// </summary>
        private void OnComboBoxDropDownClosed(object sender, EventArgs e)
        {
            Serilog.Log.Information("🔍 COMBOBOX DEBUG: DropDown closed");
        }
        
        /// <summary>
        /// Handle ConnectionStatus changes to update ComboBox appropriately
        /// </summary>
        private void OnAiConfigPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AiNamingTestConfig.ConnectionStatus))
            {
                // 🔴 MUST dispatch to UI thread since this can be called from background thread
                // Check if we're already on UI thread to avoid unnecessary dispatching
                if (Dispatcher.CheckAccess())
                {
                    // Already on UI thread, execute directly
                    if (DataContext is NamingTabViewModel viewModel)
                    {
                        Serilog.Log.Information("📋 DEBUG COMBOBOX: ConnectionStatus changed to {Status}, updating ComboBox (UI thread)", viewModel.AiConfig.ConnectionStatus);
                        UpdateComboBoxState(viewModel);
                    }
                }
                else
                {
                    // Not on UI thread, dispatch to UI thread
                    Dispatcher.BeginInvoke(() =>
                    {
                        if (DataContext is NamingTabViewModel viewModel)
                        {
                            Serilog.Log.Information("📋 DEBUG COMBOBOX: ConnectionStatus changed to {Status}, updating ComboBox (dispatched)", viewModel.AiConfig.ConnectionStatus);
                            UpdateComboBoxState(viewModel);
                        }
                    });
                }
            }
        }
        
        /// <summary>
        /// Xử lý khi AvailableModels collection thay đổi
        /// FIXED: Debounce updates để tránh spam khi add multiple models
        /// </summary>
        private void OnAvailableModelsChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if (DataContext is NamingTabViewModel viewModel)
            {
                if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset)
                {
                    // Collection was cleared - disable ComboBox immediately
                    Serilog.Log.Information("📋 DEBUG COMBOBOX: Collection was cleared, disabling ComboBox");
                    UpdateComboBoxState(viewModel);
                }
                else if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Add)
                {
                    // 🔧 FIXED: Debounce updates để tránh spam khi add 10 models
                    // Reset timer mỗi lần có Add operation
                    _updateTimer?.Stop();
                    _updateTimer?.Start();

                    Serilog.Log.Information("📋 DEBUG COMBOBOX: Model added, debouncing update - Count: {Count}",
                        viewModel.AiConfig.AvailableModels.Count);
                }
            }
        }

        /// <summary>
        /// Timer tick để update ComboBox sau khi tất cả Add operations hoàn thành
        /// </summary>
        private void OnUpdateTimerTick(object? sender, EventArgs e)
        {
            _updateTimer?.Stop();

            if (DataContext is NamingTabViewModel viewModel)
            {
                Serilog.Log.Information("📋 DEBUG COMBOBOX: Debounced update triggered - Count: {Count}",
                    viewModel.AiConfig.AvailableModels.Count);
                UpdateComboBoxState(viewModel);
            }
        }
        
        /// <summary>
        /// Update ComboBox state dựa trên số lượng models
        /// FIXED: Không clear ItemsSource để tránh WPF binding race condition
        /// </summary>
        private void UpdateComboBoxState(NamingTabViewModel viewModel)
        {
            try
            {
                var hasModels = viewModel.AiConfig.AvailableModels.Any();
                Serilog.Log.Information("📋 DEBUG COMBOBOX: UpdateComboBoxState called - HasModels: {HasModels}, Count: {Count}, ConnectionStatus: {Status}",
                    hasModels, viewModel.AiConfig.AvailableModels.Count, viewModel.AiConfig.ConnectionStatus);

                if (!hasModels)
                {
                    // 🔧 ModelSelectionComboBox moved to McpSettingsView - no longer available here
                    // ModelSelectionComboBox.IsEnabled = false;
                    // ModelSelectionComboBox.Text = "Đang tải models...";
                    Serilog.Log.Information("🔄 NAMING TAB VIEW: ComboBox disabled - ItemsSource preserved, placeholder set");
                }
                else
                {
                    // 🔧 ModelSelectionComboBox moved to McpSettingsView - no longer available here
                    // ModelSelectionComboBox.IsEnabled = true;

                    // 🚫 REMOVED: Không set Text = "" vì sẽ trigger SelectedItem = null
                    // 🚫 REMOVED: Không cần restore binding vì ItemsSource không bị clear
                    // ItemsSource binding từ XAML vẫn hoạt động bình thường

                    Serilog.Log.Information("✅ NAMING TAB VIEW: ComboBox enabled - {Count} models available", viewModel.AiConfig.AvailableModels.Count);
                }
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "❌ NAMING TAB VIEW: Error updating ComboBox state");
            }
        }



        /// <summary>
        /// Xử lý drag over cho SRT file
        /// </summary>
        private void OnSrtFileDragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length == 1 && 
                    Path.GetExtension(files[0]).Equals(".srt", StringComparison.OrdinalIgnoreCase))
                {
                    e.Effects = DragDropEffects.Copy;
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                }
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            
            e.Handled = true;
        }

        /// <summary>
        /// Xử lý drop SRT file
        /// </summary>
        private void OnSrtFileDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length == 1)
                {
                    var filePath = files[0];
                    if (Path.GetExtension(filePath).Equals(".srt", StringComparison.OrdinalIgnoreCase))
                    {
                        if (DataContext is NamingTabViewModel viewModel)
                        {
                            viewModel.AiConfig.TestSrtPath = filePath;
                            viewModel.OnSrtFileSelected(filePath);
                        }
                    }
                    else
                    {
                        MessageBox.Show(
                            "Chỉ chấp nhận file SRT (.srt)",
                            "File không hợp lệ",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                    }
                }
            }
        }

        /// <summary>
        /// Xử lý drag over cho System Prompt file
        /// </summary>
        private void OnSystemPromptFileDragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length == 1 &&
                    Path.GetExtension(files[0]).Equals(".md", StringComparison.OrdinalIgnoreCase))
                {
                    e.Effects = DragDropEffects.Copy;
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                }
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }

            e.Handled = true;
        }

        /// <summary>
        /// Xử lý drop System Prompt file
        /// </summary>
        private void OnSystemPromptFileDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length == 1)
                {
                    var filePath = files[0];
                    if (Path.GetExtension(filePath).Equals(".md", StringComparison.OrdinalIgnoreCase))
                    {
                        if (DataContext is NamingTabViewModel viewModel)
                        {
                            viewModel.AiConfig.SystemPromptFilePath = filePath;
                            viewModel.OnSystemPromptFileSelected(filePath);
                        }
                    }
                    else
                    {
                        MessageBox.Show(
                            "Chỉ chấp nhận file Markdown (.md)",
                            "File không hợp lệ",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                    }
                }
            }
        }

        /// <summary>
        /// Mở dialog chọn file SRT
        /// </summary>
        private void SelectSrtFile(NamingTabViewModel viewModel)
        {
            var openFileDialog = new OpenFileDialog
            {
                Title = "Chọn file SRT",
                Filter = "SRT Files (*.srt)|*.srt|All Files (*.*)|*.*",
                FilterIndex = 1,
                CheckFileExists = true,
                CheckPathExists = true
            };

            // Set initial directory từ file SRT trước đó nếu có
            if (!string.IsNullOrEmpty(viewModel.AiConfig.TestSrtPath))
            {
                var directory = Path.GetDirectoryName(viewModel.AiConfig.TestSrtPath);
                if (Directory.Exists(directory))
                {
                    openFileDialog.InitialDirectory = directory;
                }
            }

            if (openFileDialog.ShowDialog() == true)
            {
                viewModel.AiConfig.TestSrtPath = openFileDialog.FileName;
                viewModel.OnSrtFileSelected(openFileDialog.FileName);
            }
        }

        #region TextBox Events (học hỏi từ Tab 1)

        /// <summary>
        /// Tự động select all text khi TextBox được focus (giống Tab 1)
        /// </summary>
        private void SrtTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox textBox && !string.IsNullOrEmpty(textBox.Text))
            {
                textBox.SelectAll();
            }
        }

        /// <summary>
        /// Tự động select all text khi double-click TextBox
        /// </summary>
        private void SrtTextBox_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is TextBox textBox && !string.IsNullOrEmpty(textBox.Text))
            {
                textBox.SelectAll();
            }
        }

        /// <summary>
        /// Tự động select all text khi TextBox output được focus
        /// </summary>
        private void OutputTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox textBox && !string.IsNullOrEmpty(textBox.Text))
            {
                textBox.SelectAll();
            }
        }

        /// <summary>
        /// Tự động select all text khi double-click TextBox output
        /// </summary>
        private void OutputTextBox_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is TextBox textBox && !string.IsNullOrEmpty(textBox.Text))
            {
                textBox.SelectAll();
            }
        }

        #endregion
    }
}
