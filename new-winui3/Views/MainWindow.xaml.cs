using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.ObjectModel;
using Microsoft.UI.Dispatching;
using System.Linq;

namespace AutoTrans.Views
{
    /// <summary>
    /// AutoTrans Main Window - WinUI 3 Migration
    /// Modern interface với NavigationView và Fluent Design
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        #region Services & Dependencies
        private readonly DispatcherQueue _dispatcherQueue;
        #endregion

        #region Properties
        public ObservableCollection<string> DebugLogs { get; } = new();
        public ObservableCollection<LanguageModel> AvailableLanguages { get; } = new();
        
        private bool _isAutoTranslationEnabled;
        public bool IsAutoTranslationEnabled
        {
            get => _isAutoTranslationEnabled;
            set
            {
                _isAutoTranslationEnabled = value;
                OnAutoTranslationToggled(value);
            }
        }

        private string _selectedTargetLanguage = "vi";
        public string SelectedTargetLanguage
        {
            get => _selectedTargetLanguage;
            set
            {
                _selectedTargetLanguage = value;
                OnTargetLanguageChanged(value);
            }
        }

        private string _translationShortcut = "Ctrl+Shift+T";
        public string TranslationShortcut
        {
            get => _translationShortcut;
            set
            {
                _translationShortcut = value;
                OnTranslationShortcutChanged(value);
            }
        }

        private string _replaceShortcut = "Ctrl+Shift+R";
        public string ReplaceShortcut
        {
            get => _replaceShortcut;
            set
            {
                _replaceShortcut = value;
                OnReplaceShortcutChanged(value);
            }
        }
        #endregion

        #region Constructor & Initialization
        public MainWindow()
        {
            this.InitializeComponent();

            _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

            InitializeAsync();
        }

        private async void InitializeAsync()
        {
            try
            {
                // Setup window properties
                SetupWindow();

                // Load available languages
                LoadAvailableLanguages();

                AddDebugLog("✅ MainWindow initialized successfully");
            }
            catch (Exception ex)
            {
                AddDebugLog($"❌ Initialization failed: {ex.Message}");
            }
        }

        private void SetupWindow()
        {
            // Set window title
            this.Title = "AutoTrans - WinUI 3";
            
            // Set window icon (if available)
            // this.SetIcon("Assets/autotrans.ico");
            
            // Set minimum size
            this.AppWindow.Resize(new Windows.Graphics.SizeInt32(800, 600));
            
            // Center window
            var displayArea = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(this.AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest);
            if (displayArea != null)
            {
                var centerX = (displayArea.WorkArea.Width - 800) / 2;
                var centerY = (displayArea.WorkArea.Height - 600) / 2;
                this.AppWindow.Move(new Windows.Graphics.PointInt32(centerX, centerY));
            }
        }



        private void LoadAvailableLanguages()
        {
            try
            {
                var languages = new List<LanguageModel>
                {
                    new() { Code = "vi", Name = "Tiếng Việt", Flag = "🇻🇳" },
                    new() { Code = "en", Name = "English", Flag = "🇺🇸" },
                    new() { Code = "ja", Name = "日本語", Flag = "🇯🇵" },
                    new() { Code = "ko", Name = "한국어", Flag = "🇰🇷" },
                    new() { Code = "zh", Name = "中文", Flag = "🇨🇳" },
                    new() { Code = "fr", Name = "Français", Flag = "🇫🇷" },
                    new() { Code = "de", Name = "Deutsch", Flag = "🇩🇪" },
                    new() { Code = "es", Name = "Español", Flag = "🇪🇸" },
                    new() { Code = "it", Name = "Italiano", Flag = "🇮🇹" },
                    new() { Code = "ru", Name = "Русский", Flag = "🇷🇺" }
                };
                
                AvailableLanguages.Clear();
                foreach (var lang in languages)
                {
                    AvailableLanguages.Add(lang);
                }
                
                AddDebugLog($"✅ Loaded {languages.Count} languages");
            }
            catch (Exception ex)
            {
                AddDebugLog($"❌ Failed to load languages: {ex.Message}");
            }
        }
        #endregion

        #region Event Handlers
        private void OnAutoTranslationToggled(bool enabled)
        {
            AddDebugLog($"🔄 Auto translation: {(enabled ? "Enabled" : "Disabled")}");
        }

        private void OnTargetLanguageChanged(string languageCode)
        {
            var language = AvailableLanguages.FirstOrDefault(l => l.Code == languageCode);
            AddDebugLog($"🌐 Target language: {language?.Name ?? languageCode}");
        }

        private void OnTranslationShortcutChanged(string shortcut)
        {
            AddDebugLog($"⌨️ Translation shortcut: {shortcut}");
        }

        private void OnReplaceShortcutChanged(string shortcut)
        {
            AddDebugLog($"⌨️ Replace shortcut: {shortcut}");
        }
        #endregion

        #region UI Event Handlers
        private void TestTranslationButton_Click(object sender, RoutedEventArgs e)
        {
            AddDebugLog("🧪 Testing translation... (Demo mode)");
            AddDebugLog($"✅ Test result: Xin chào thế giới");
        }

        private void ClearLogsButton_Click(object sender, RoutedEventArgs e)
        {
            DebugLogs.Clear();
            AddDebugLog("🧹 Debug logs cleared");
        }

        private void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            AddDebugLog("💾 Settings saved successfully (Demo mode)");
        }

        // Navigation event handlers
        private void NavigationView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            AddDebugLog($"🧭 Navigation: {args.SelectedItem}");
        }

        // Debug and test event handlers
        private void ClearDebugLog_Click(object sender, RoutedEventArgs e)
        {
            DebugLogs.Clear();
            AddDebugLog("🧹 Debug logs cleared");
        }

        private void TestDoublePress_Click(object sender, RoutedEventArgs e)
        {
            AddDebugLog("🧪 Testing double press functionality (Demo mode)");
        }

        private void CheckShortcuts_Click(object sender, RoutedEventArgs e)
        {
            AddDebugLog("⌨️ Checking shortcuts configuration (Demo mode)");
        }

        // Service control event handlers
        private void StartServices_Click(object sender, RoutedEventArgs e)
        {
            AddDebugLog("▶️ Starting all services (Demo mode)");
        }

        private void StopServices_Click(object sender, RoutedEventArgs e)
        {
            AddDebugLog("⏹️ Stopping all services (Demo mode)");
        }

        private void RestartServices_Click(object sender, RoutedEventArgs e)
        {
            AddDebugLog("🔄 Restarting all services (Demo mode)");
        }

        // Shortcut capture event handlers
        private void CaptureTranslationShortcut_Click(object sender, RoutedEventArgs e)
        {
            AddDebugLog("⌨️ Capturing translation shortcut (Demo mode)");
        }

        private void CaptureReplaceShortcut_Click(object sender, RoutedEventArgs e)
        {
            AddDebugLog("⌨️ Capturing replace shortcut (Demo mode)");
        }

        // Test function event handlers
        private void TestTranslationPopup_Click(object sender, RoutedEventArgs e)
        {
            AddDebugLog("🧪 Testing translation popup (Demo mode)");
        }

        private void TestEnterpriseTranslation_Click(object sender, RoutedEventArgs e)
        {
            AddDebugLog("🧪 Testing enterprise translation (Demo mode)");
        }

        // Toggle event handlers
        private void AutoTranslationToggle_Toggled(object sender, RoutedEventArgs e)
        {
            var toggle = sender as ToggleSwitch;
            IsAutoTranslationEnabled = toggle?.IsOn ?? false;
            OnAutoTranslationToggled(IsAutoTranslationEnabled);
        }

        // System tray event handlers
        private void ShowWindow_Click(object sender, RoutedEventArgs e)
        {
            this.Activate();
            AddDebugLog("🪟 Window activated");
        }

        private void ToggleAutoTranslation_Click(object sender, RoutedEventArgs e)
        {
            IsAutoTranslationEnabled = !IsAutoTranslationEnabled;
            AddDebugLog($"🔄 Auto translation toggled: {(IsAutoTranslationEnabled ? "ON" : "OFF")}");
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            AddDebugLog("👋 Exiting application");
            Application.Current.Exit();
        }
        #endregion

        #region Helper Methods
        private void AddDebugLog(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            var logEntry = $"[{timestamp}] {message}";
            
            _dispatcherQueue.TryEnqueue(() =>
            {
                DebugLogs.Add(logEntry);
                
                // Keep only last 100 entries
                while (DebugLogs.Count > 100)
                {
                    DebugLogs.RemoveAt(0);
                }
            });
        }
        #endregion
    }

    #region Helper Models
    public class LanguageModel
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Flag { get; set; } = string.Empty;
        public string DisplayName => $"{Flag} {Name}";
    }
    #endregion
}
