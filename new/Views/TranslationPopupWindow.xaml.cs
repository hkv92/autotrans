using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Media;
using System;
using AutoTrans.Services;
using Microsoft.Extensions.DependencyInjection;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;

namespace AutoTrans.Views
{
    public sealed partial class TranslationPopupWindow : Window
    {
        private readonly ITranslationService? _translationService;
        private readonly SettingsService? _settingsService;
        private bool _isPinned;
        private bool _isLocked;
        private AppWindow? _appWindow;

        public TranslationPopupWindow()
        {
            this.InitializeComponent();

            _translationService = App.ServiceProvider?.GetService<ITranslationService>();
            _settingsService = App.ServiceProvider?.GetService<SettingsService>();

            // Setup custom title bar (only for popup)
            SetupCustomTitleBar();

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

        private void SetupCustomTitleBar()
        {
            try
            {
                // Get AppWindow for this Window
                _appWindow = this.AppWindow;

                // Hide default title bar and extend content into title bar area
                ExtendsContentIntoTitleBar = true;
                // Mark drag region
                this.SetTitleBar(TitleBarGrid);
                // Mark our custom grid as the draggable title bar region
                this.SetTitleBar(TitleBarGrid);

                // Make caption buttons transparent (cannot hide completely in WinUI 3)
                if (_appWindow?.TitleBar != null)
                {
                    var titleBar = _appWindow.TitleBar;
                    // Ensure content extends into title bar on AppWindow too
                    titleBar.ExtendsContentIntoTitleBar = true;

                    // Make all system caption buttons visually invisible
                    titleBar.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;
                    titleBar.ButtonForegroundColor = Microsoft.UI.Colors.Transparent;
                    titleBar.ButtonHoverBackgroundColor = Microsoft.UI.Colors.Transparent;
                    titleBar.ButtonHoverForegroundColor = Microsoft.UI.Colors.Transparent;
                    titleBar.ButtonPressedBackgroundColor = Microsoft.UI.Colors.Transparent;
                    titleBar.ButtonPressedForegroundColor = Microsoft.UI.Colors.Transparent;
                    titleBar.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;
                    titleBar.ButtonInactiveForegroundColor = Microsoft.UI.Colors.Transparent;
                }

                // Setup event handlers for title bar
                TitleBarGrid.Loaded += TitleBarGrid_Loaded;
                TitleBarGrid.SizeChanged += TitleBarGrid_SizeChanged;
            }
            catch { }
        }

        private void TitleBarGrid_Loaded(object sender, RoutedEventArgs e)
        {
            if (ExtendsContentIntoTitleBar && _appWindow != null)
            {
                SetRegionsForCustomTitleBar();
            }
        }

        private void TitleBarGrid_SizeChanged(object sender, Microsoft.UI.Xaml.SizeChangedEventArgs e)
        {
            if (ExtendsContentIntoTitleBar && _appWindow != null)
            {
                SetRegionsForCustomTitleBar();
            }
        }

        private void SetRegionsForCustomTitleBar()
        {
            try
            {
                if (_appWindow?.TitleBar == null || TitleBarGrid == null) return;

                double scaleAdjustment = TitleBarGrid.XamlRoot.RasterizationScale;

                // We want to overlay our custom buttons into original area: no extra padding
                RightPaddingColumn.Width = new Microsoft.UI.Xaml.GridLength(0);
                LeftPaddingColumn.Width = new Microsoft.UI.Xaml.GridLength(0);

                // Get rectangles for interactive buttons
                var interactiveRects = new System.Collections.Generic.List<Windows.Graphics.RectInt32>();

                // Copy button
                var copyTransform = CopyButton.TransformToVisual(null);
                var copyBounds = copyTransform.TransformBounds(new Rect(0, 0, CopyButton.ActualWidth, CopyButton.ActualHeight));
                interactiveRects.Add(GetRect(copyBounds, scaleAdjustment));

                // Lock button
                var lockTransform = LockButton.TransformToVisual(null);
                var lockBounds = lockTransform.TransformBounds(new Rect(0, 0, LockButton.ActualWidth, LockButton.ActualHeight));
                interactiveRects.Add(GetRect(lockBounds, scaleAdjustment));

                // Pin button
                var pinTransform = PinButton.TransformToVisual(null);
                var pinBounds = pinTransform.TransformBounds(new Rect(0, 0, PinButton.ActualWidth, PinButton.ActualHeight));
                interactiveRects.Add(GetRect(pinBounds, scaleAdjustment));

                // Close button
                var closeTransform = CloseButton.TransformToVisual(null);
                var closeBounds = closeTransform.TransformBounds(new Rect(0, 0, CloseButton.ActualWidth, CloseButton.ActualHeight));
                interactiveRects.Add(GetRect(closeBounds, scaleAdjustment));

                // Set interactive regions
                var nonClientInputSrc = InputNonClientPointerSource.GetForWindowId(_appWindow.Id);
                nonClientInputSrc.SetRegionRects(NonClientRegionKind.Passthrough, interactiveRects.ToArray());

                // Define explicit caption (drag) region = DragRegion bounds
                var dragTransform = DragRegion.TransformToVisual(null);
                var dragBounds = dragTransform.TransformBounds(new Rect(0, 0, DragRegion.ActualWidth, DragRegion.ActualHeight));
                var captionRects = new[] { GetRect(dragBounds, scaleAdjustment) };
                nonClientInputSrc.SetRegionRects(NonClientRegionKind.Caption, captionRects);
            }
            catch { }
        }

        private Windows.Graphics.RectInt32 GetRect(Rect bounds, double scale)
        {
            return new Windows.Graphics.RectInt32(
                _X: (int)Math.Round(bounds.X * scale),
                _Y: (int)Math.Round(bounds.Y * scale),
                _Width: (int)Math.Round(bounds.Width * scale),
                _Height: (int)Math.Round(bounds.Height * scale)
            );
        }

        private void UpdateIcons()
        {
            try
            {
                // Sử dụng Segoe Fluent Icons Unicode glyphs
                LockIcon.Glyph = _isLocked ? "\uE72E" : "\uE785"; // Lock : Unlock
                PinIcon.Glyph = _isPinned ? "\uE77A" : "\uE718";  // Unpin : Pin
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
