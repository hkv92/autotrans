using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using AutoTrans.Services;
using Microsoft.Extensions.DependencyInjection;
using Windows.ApplicationModel.DataTransfer;

namespace AutoTrans.Views
{
    public sealed partial class TranslationPopupWindow : Window
    {
        private readonly ITranslationService? _translationService;
        private readonly SettingsService? _settingsService;
        private bool _isPinned;
        private bool _isLocked;

        public TranslationPopupWindow()
        {
            this.InitializeComponent();

            _translationService = App.ServiceProvider?.GetService<ITranslationService>();
            _settingsService = App.ServiceProvider?.GetService<SettingsService>();

            LoadSettingsToUi();
            UpdateIcons();
        }

        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var pkg = new DataPackage();
                pkg.SetText(TranslatedTextBox.Text ?? string.Empty);
                Clipboard.SetContent(pkg);
            }
            catch { }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var s = _settingsService?.Current;
                if (s != null)
                {
                    s.Pinned = _isPinned;
                    s.Locked = _isLocked;
                    _ = _settingsService!.SaveAsync();
                }
            }
            catch { }

            this.Close();
        }

        private void LoadSettingsToUi()
        {
            try
            {
                var s = _settingsService?.Current;
                if (s == null) return;
                _isPinned = s.Pinned;
                _isLocked = s.Locked;
                LanguageInfoTextBlock.Text = $"{s.PrimaryLanguage} → {s.SecondaryLanguage}";
                SetLockedState(_isLocked);
            }
            catch { }
        }

        private void SetLockedState(bool locked)
        {
            // Kết quả luôn readonly; lock sẽ tắt tương tác (không chọn/copy trực tiếp)
            TranslatedTextBox.IsHitTestVisible = !locked;
        }

        private void UpdateIcons()
        {
            try
            {
                LockIcon.Source = new BitmapImage(new Uri(_isLocked ? "ms-appx:///icon/lock.png" : "ms-appx:///icon/unlock.png"));
                PinIcon.Source = new BitmapImage(new Uri(_isPinned ? "ms-appx:///icon/unpin.png" : "ms-appx:///icon/pin.png"));
            }
            catch { }
        }

        public void SetTestData(string translatedText, string languageInfo)
        {
            try
            {
                TranslatedTextBox.Text = translatedText;
                LanguageInfoTextBlock.Text = languageInfo;
            }
            catch { }
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e) => Copy_Click(sender, e);

        private void LockButton_Click(object sender, RoutedEventArgs e)
        {
            _isLocked = !_isLocked;
            SetLockedState(_isLocked);
            UpdateIcons();
        }

        private void PinButton_Click(object sender, RoutedEventArgs e)
        {
            _isPinned = !_isPinned;
            // TODO: áp dụng AlwaysOnTop khi cần (Windows App SDK AppWindow presenter)
            UpdateIcons();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close_Click(sender, e);
    }
}

