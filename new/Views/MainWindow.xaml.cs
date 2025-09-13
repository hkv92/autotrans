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
        public ObservableCollection<LanguageModel> AvailableLanguages { get; } = new();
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
                // Load available languages
                LoadAvailableLanguages();
            }
            catch (Exception ex)
            {
                // Handle initialization errors silently in compact mode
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
                
                // Languages loaded successfully
            }
            catch (Exception ex)
            {
                // Failed to load languages
            }
        }
        #endregion



        #region UI Event Handlers
        // System tray event handlers
        private void ShowWindow_Click(object sender, RoutedEventArgs e)
        {
            this.Activate();
        }

        private void ToggleAutoTranslation_Click(object sender, RoutedEventArgs e)
        {
            // Toggle auto translation from system tray
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Exit();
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
