using System.Windows;
using System.Windows.Controls;
using cutV.Services;
using Serilog;

namespace cutV.Views
{
    public partial class SettingsDialog : Window
    {
        public SettingsDialog()
        {
            InitializeComponent();

            // Set DataContext in Loaded event to ensure Owner is set
            Loaded += async (s, e) =>
            {
                if (Owner != null)
                {
                    DataContext = Owner.DataContext;
                    Log.Information("✅ SETTINGS DIALOG: DataContext set from Owner. DataContext type: {Type}",
                        DataContext?.GetType().Name ?? "null");
                }
                else
                {
                    Log.Warning("⚠️ SETTINGS DIALOG: Owner is null!");
                }

                // Load GPU/CPU options
                await LoadGpuOptionsAsync();
            };

            // Handle selection changed
            GlobalEncodingMethodComboBox.SelectionChanged += OnGlobalEncodingMethodChanged;
        }

        /// <summary>
        /// Load GPU/CPU options from Global Configuration Service
        /// </summary>
        private async System.Threading.Tasks.Task LoadGpuOptionsAsync()
        {
            try
            {
                Log.Information("🔧 SETTINGS DIALOG: Loading GPU/CPU options...");

                var gpuConfig = GpuConfigurationService.Instance;
                var options = gpuConfig.GetAvailableOptions();

                GlobalEncodingMethodComboBox.ItemsSource = options;

                // Select preferred option
                var preferredOption = gpuConfig.GetPreferredOption();
                if (preferredOption != null)
                {
                    GlobalEncodingMethodComboBox.SelectedItem = preferredOption;
                    Log.Information("✅ SETTINGS DIALOG: Selected preferred option: {Option}", preferredOption.DisplayName);
                }

                Log.Information("✅ SETTINGS DIALOG: Loaded {Count} GPU/CPU options", options.Count);
            }
            catch (System.Exception ex)
            {
                Log.Error(ex, "❌ SETTINGS DIALOG: Error loading GPU/CPU options");
            }
        }

        /// <summary>
        /// Handle encoding method selection changed
        /// </summary>
        private async void OnGlobalEncodingMethodChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (GlobalEncodingMethodComboBox.SelectedItem is EncodingOption selectedOption)
                {
                    Log.Information("🔧 SETTINGS DIALOG: Encoding method changed to: {Option}", selectedOption.DisplayName);

                    var gpuConfig = GpuConfigurationService.Instance;
                    await gpuConfig.SetPreferredOptionAsync(selectedOption);

                    Log.Information("✅ SETTINGS DIALOG: Preferred option saved: {Option}", selectedOption.DisplayName);
                }
            }
            catch (System.Exception ex)
            {
                Log.Error(ex, "❌ SETTINGS DIALOG: Error changing encoding method");
            }
        }
    }
}

