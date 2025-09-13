using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.ObjectModel;
using Microsoft.UI.Dispatching;
using System.Linq;
using AutoTrans.Models;
using Microsoft.Extensions.DependencyInjection;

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
        public ObservableCollection<Models.LanguageModel> AvailableLanguages { get; } = new();
        #endregion

        #region Constructor & Initialization
        public MainWindow()
        {
            this.InitializeComponent();

            _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

            InitializeAsync();
        }

        private void InitializeAsync()
        {
            try
            {
                // Load available languages
                LoadAvailableLanguages();

                // Set default language selections
                SetDefaultLanguageSelections();
            }
            catch (Exception)
            {
                // Handle initialization errors silently in compact mode
            }
        }



        private void LoadAvailableLanguages()
        {
            try
            {
                // Load all Google Translate supported languages
                var languages = Models.LanguageModel.GetAllLanguages();

                AvailableLanguages.Clear();
                foreach (var lang in languages)
                {
                    AvailableLanguages.Add(lang);
                }

                // Set ComboBox ItemsSource
                Language1ComboBox.ItemsSource = AvailableLanguages;
                Language2ComboBox.ItemsSource = AvailableLanguages;

                // Set display member path
                Language1ComboBox.DisplayMemberPath = "DisplayName";
                Language2ComboBox.DisplayMemberPath = "DisplayName";

                // Languages loaded successfully
            }
            catch (Exception)
            {
                // Failed to load languages
            }
        }

        /// <summary>
        /// Set default language selections
        /// </summary>
        private void SetDefaultLanguageSelections()
        {
            try
            {
                // Set default: Vietnamese (vi) and English (en)
                var vietnameseLanguage = AvailableLanguages.FirstOrDefault(l => l.Code == "vi");
                var englishLanguage = AvailableLanguages.FirstOrDefault(l => l.Code == "en");

                if (vietnameseLanguage != null)
                {
                    Language1ComboBox.SelectedItem = vietnameseLanguage;
                }

                if (englishLanguage != null)
                {
                    Language2ComboBox.SelectedItem = englishLanguage;
                }
            }
            catch (Exception)
            {
                // Failed to set default selections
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

        private void OpenTranslatePopup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var popup = new TranslationPopupWindow();

                // Test với dữ liệu mẫu để kiểm tra icon
                popup.SetTestData(
                    "Xin chào! Đây là test popup với emoji icon: 📋🔓📌❌",
                    "en → vi • Google Translate"
                );

                popup.Activate();
            }
            catch (Exception ex)
            {
                // Log error để debug
                System.Diagnostics.Debug.WriteLine($"Error opening popup: {ex.Message}");
            }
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
