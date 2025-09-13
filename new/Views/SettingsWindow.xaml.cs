using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using Microsoft.Extensions.DependencyInjection;
using AutoTrans.Services;

namespace AutoTrans.Views
{
    public sealed partial class SettingsWindow : Window
    {
        private readonly SettingsService? _settingsService;

        public SettingsWindow()
        {
            this.InitializeComponent();
            _settingsService = App.ServiceProvider?.GetService<SettingsService>();
            LoadSettingsToUI();
        }

        private void LoadSettingsToUI()
        {
            try
            {
                var s = _settingsService?.Current;
                if (s == null) return;

                PrimaryLanguageTextBox.Text = s.PrimaryLanguage;
                SecondaryLanguageTextBox.Text = s.SecondaryLanguage;
                TranslateShortcutTextBox.Text = s.TranslateShortcut;
                ReplaceShortcutTextBox.Text = s.ReplaceShortcut;
                AutoCloseSecondsTextBox.Text = s.AutoCloseSeconds.ToString();
                RememberPositionCheckBox.IsChecked = s.RememberPosition;
                PinnedCheckBox.IsChecked = s.Pinned;
                LockedCheckBox.IsChecked = s.Locked;
            }
            catch (Exception)
            {
                // ignore for now
            }
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_settingsService?.Current == null) return;
                var s = _settingsService.Current;

                s.PrimaryLanguage = PrimaryLanguageTextBox.Text?.Trim() ?? s.PrimaryLanguage;
                s.SecondaryLanguage = SecondaryLanguageTextBox.Text?.Trim() ?? s.SecondaryLanguage;
                s.TranslateShortcut = TranslateShortcutTextBox.Text?.Trim() ?? s.TranslateShortcut;
                s.ReplaceShortcut = ReplaceShortcutTextBox.Text?.Trim() ?? s.ReplaceShortcut;
                if (int.TryParse(AutoCloseSecondsTextBox.Text?.Trim(), out var secs)) s.AutoCloseSeconds = secs;
                s.RememberPosition = RememberPositionCheckBox.IsChecked == true;
                s.Pinned = PinnedCheckBox.IsChecked == true;
                s.Locked = LockedCheckBox.IsChecked == true;

                await _settingsService.SaveAsync();
                this.Close();
            }
            catch (Exception)
            {
                // ignore for now
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}

