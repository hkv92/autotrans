using System;
using System.Windows;
using System.Windows.Input;
using AutoTrans.Core.Models;
using AutoTrans.Presentation.ViewModels;
using Microsoft.Extensions.Logging;

// Explicit aliases để tránh ambiguous references
using WpfPoint = System.Windows.Point;
using WpfMouseEventArgs = System.Windows.Input.MouseEventArgs;

namespace AutoTrans.Presentation.Views
{
    /// <summary>
    /// TranslationPopup - Popup hiển thị kết quả dịch thuật với design từ 2old
    /// </summary>
    public partial class TranslationPopup : Window
    {
        private readonly TranslationPopupViewModel _viewModel;
        private readonly ILogger<TranslationPopup> _logger;

        // Drag and resize state
        private bool _isDragging = false;

        // 1old pattern: Remember position state
        private bool _rememberPosition = false;
        private bool _isResizing = false;
        private WpfPoint _dragStartPoint;
        private double _resizeStartWidth;

        public TranslationPopup(TranslationPopupViewModel viewModel, ILogger<TranslationPopup> logger)
        {
            _viewModel = viewModel;
            _logger = logger;

            InitializeComponent();
            
            // Set DataContext để enable data binding
            DataContext = _viewModel;

            // Subscribe to ViewModel events
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;

            // Window event handlers
            Loaded += OnWindowLoaded;
            Closing += OnWindowClosing;
            LocationChanged += OnWindowLocationChanged;
            SizeChanged += OnWindowSizeChanged;

            // Focus event handlers cho clipboard filtering
            Activated += OnWindowActivated;
            Deactivated += OnWindowDeactivated;

            // Text area focus events
            TranslationTextBox.GotFocus += OnTextAreaGotFocus;
            TranslationTextBox.LostFocus += OnTextAreaLostFocus;

            _logger.LogInformation("TranslationPopup initialized with focus tracking");
        }

        #region Event Handlers

        private void OnWindowActivated(object sender, EventArgs e)
        {
            try
            {
                // Popup gained focus - notify clipboard service
                _viewModel.OnPopupFocused();
                _logger.LogDebug("TranslationPopup activated (focused)");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during window activation");
            }
        }

        private void OnWindowDeactivated(object sender, EventArgs e)
        {
            try
            {
                // Popup lost focus - notify clipboard service
                _viewModel.OnPopupUnfocused();

                // Reset text area focus state (apply shortcut textbox pattern)
                _viewModel.OnTextAreaUnfocused();

                _logger.LogDebug("TranslationPopup deactivated - popup and text area focus reset");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during window deactivation");
            }
        }

        private void OnTextAreaGotFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                _viewModel.OnTextAreaFocused();
                _logger.LogDebug("Text area got focus");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during text area focus");
            }
        }

        private void OnTextAreaLostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                _viewModel.OnTextAreaUnfocused();
                _logger.LogDebug("Text area lost focus");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during text area unfocus");
            }
        }

        /// <summary>
        /// Set remember position preference (1old pattern)
        /// </summary>
        public void SetRememberPosition(bool remember)
        {
            _rememberPosition = remember;
            _logger.LogInformation("🔍 REMEMBER POSITION: Set to {Remember}", remember);
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _logger.LogInformation("🔍 POPUP LOAD: Window loaded - Position already set before show to avoid jump");
                _logger.LogInformation("🔍 POPUP LOAD: Current position ({Left}, {Top}), RememberPosition={Remember}",
                    Left, Top, _rememberPosition);

                // REMOVED: Position setting logic - now handled before show to avoid jump animation
                // Position is already set correctly in UIServiceIntegrator before Show() call

                _logger.LogDebug("TranslationPopup loaded");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during window load");
            }
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                // Hide instead of close để có thể reuse
                e.Cancel = true;
                _viewModel.HidePopup();
                
                _logger.LogDebug("TranslationPopup closing cancelled, hidden instead");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during window closing");
            }
        }

        private void OnWindowLocationChanged(object sender, EventArgs e)
        {
            try
            {
                if (!_isDragging && IsLoaded)
                {
                    _viewModel.WindowLeft = Left;
                    _viewModel.WindowTop = Top;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during location change");
            }
        }

        private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
        {
            try
            {
                if (!_isResizing && IsLoaded)
                {
                    _viewModel.WindowWidth = Width;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during size change");
            }
        }

        private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            try
            {
                switch (e.PropertyName)
                {
                    case nameof(TranslationPopupViewModel.IsVisible):
                        if (_viewModel.IsVisible)
                        {
                            Show();
                            Activate();
                        }
                        else
                        {
                            Hide();
                        }
                        break;

                    case nameof(TranslationPopupViewModel.IsPinned):
                        Topmost = _viewModel.IsPinned;
                        break;

                    case nameof(TranslationPopupViewModel.WindowLeft):
                    case nameof(TranslationPopupViewModel.WindowTop):
                        // BUG 3 FIX: Sync ViewModel position changes to actual window (if valid)
                        if (_viewModel.WindowLeft >= 0 && _viewModel.WindowTop >= 0 && IsLoaded)
                        {
                            Left = _viewModel.WindowLeft;
                            Top = _viewModel.WindowTop;
                            _logger.LogDebug("🔍 POSITION SYNC: Updated window position to ({Left}, {Top})", Left, Top);
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error handling property change: {e.PropertyName}");
            }
        }

        #endregion

        #region Drag and Drop Handlers

        private void OnTitleBarMouseDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    // Check if click is on a button (exclude from drag)
                    var hitElement = e.OriginalSource as FrameworkElement;
                    if (IsClickOnButton(hitElement))
                    {
                        _logger.LogDebug("Click on button - drag ignored");
                        return;
                    }

                    _isDragging = true;
                    _viewModel.IsUserInteracting = true;

                    DragMove();

                    _isDragging = false;
                    _viewModel.IsUserInteracting = false;

                    _logger.LogDebug("Title bar drag completed");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during title bar drag");
                _isDragging = false;
                _viewModel.IsUserInteracting = false;
            }
        }

        private void OnDragOverlayMouseDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                // Chỉ cho phép drag content area khi locked
                if (_viewModel.IsLocked && e.LeftButton == MouseButtonState.Pressed)
                {
                    _isDragging = true;
                    _viewModel.IsUserInteracting = true;

                    DragMove();

                    _isDragging = false;
                    _viewModel.IsUserInteracting = false;

                    _logger.LogDebug("Content area drag completed (locked mode)");
                }
                else if (!_viewModel.IsLocked)
                {
                    _logger.LogDebug("Content drag ignored - text selection mode enabled");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during content area drag");
                _isDragging = false;
                _viewModel.IsUserInteracting = false;
            }
        }

        private void OnResizeGripMouseDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    _isResizing = true;
                    _resizeStartWidth = Width;
                    _viewModel.IsUserInteracting = true;

                    Mouse.Capture((UIElement)sender);
                    MouseMove += OnResizeMouseMove;
                    MouseLeftButtonUp += OnResizeMouseUp;

                    _logger.LogDebug($"Resize started - initial width: {Width}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting resize");
            }
        }

        private void OnResizeMouseMove(object sender, WpfMouseEventArgs e)
        {
            try
            {
                if (_isResizing && e.LeftButton == MouseButtonState.Pressed)
                {
                    var currentPosition = e.GetPosition(this);
                    var newWidth = Math.Max(MinWidth, Math.Min(MaxWidth, currentPosition.X));
                    
                    Width = newWidth;
                    _viewModel.WindowWidth = newWidth;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during resize");
            }
        }

        private void OnResizeMouseUp(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (_isResizing)
                {
                    _isResizing = false;
                    _viewModel.IsUserInteracting = false;

                    Mouse.Capture(null);
                    MouseMove -= OnResizeMouseMove;
                    MouseLeftButtonUp -= OnResizeMouseUp;

                    _logger.LogDebug($"Resize completed - final width: {Width}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error ending resize");
            }
        }

        #endregion

        #region Mouse Interaction Handlers

        private void OnContentMouseEnter(object sender, WpfMouseEventArgs e)
        {
            try
            {
                _viewModel.IsUserInteracting = true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error on content mouse enter");
            }
        }

        private void OnContentMouseLeave(object sender, WpfMouseEventArgs e)
        {
            try
            {
                // Delay để tránh flicker khi di chuyển giữa các elements
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (!IsMouseOver)
                    {
                        _viewModel.IsUserInteracting = false;
                    }
                }), System.Windows.Threading.DispatcherPriority.Background);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error on content mouse leave");
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Show popup với translation data (Fixed timing issue)
        /// </summary>
        /// <param name="translationModel">Translation data</param>
        public async Task ShowWithTranslationAsync(TranslationModel translationModel)
        {
            try
            {
                // Fix timing: Đợi data được set xong trước khi show
                await _viewModel.SetTranslationDataAsync(translationModel);

                // Small delay để UI initialization hoàn tất
                await Task.Delay(50);

                _viewModel.ShowPopup();

                _logger.LogInformation($"Popup shown with translation: {translationModel.SourceText}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to show popup with translation");
            }
        }

        /// <summary>
        /// Legacy sync method for backward compatibility
        /// </summary>
        public void ShowWithTranslation(TranslationModel translationModel)
        {
            _ = ShowWithTranslationAsync(translationModel);
        }

        /// <summary>
        /// Check if click is on a button (to exclude from drag)
        /// </summary>
        private bool IsClickOnButton(FrameworkElement? element)
        {
            // Walk up the visual tree to check for buttons
            while (element != null)
            {
                if (element is Button ||
                    element.Name == "CopyButton" ||
                    element.Name == "LockButton" ||
                    element.Name == "PinButton" ||
                    element.Name == "CloseButton")
                {
                    return true;
                }
                element = element.Parent as FrameworkElement;
            }
            return false;
        }

        #endregion

        #region Cleanup

        protected override void OnClosed(EventArgs e)
        {
            try
            {
                // Cleanup event subscriptions
                if (_viewModel != null)
                {
                    _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
                }

                // Cleanup mouse events
                MouseMove -= OnResizeMouseMove;
                MouseLeftButtonUp -= OnResizeMouseUp;

                base.OnClosed(e);
                
                _logger.LogInformation("TranslationPopup cleaned up");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during cleanup");
                base.OnClosed(e);
            }
        }

        #endregion
    }
}
