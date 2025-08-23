using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using AutoTrans.Presentation.ViewModels;
using AutoTrans.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Presentation.Views
{
    /// <summary>
    /// MainWindow - cửa sổ chính của ứng dụng AutoTrans
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _viewModel;
        private readonly ILogger<MainWindow> _logger;
        private readonly UIServiceIntegrator _uiServiceIntegrator;

        // 2old pattern: Simple state management for shortcut capture
        private bool _isCapturingTranslationShortcut = false;
        private bool _isCapturingReplaceShortcut = false;
        private string _originalTranslationShortcut = "Ctrl+Shift+T";
        private string _originalReplaceShortcut = "Ctrl+Shift+R";

        /// <summary>
        /// ViewModel property for focus management access
        /// </summary>
        public MainWindowViewModel ViewModel => _viewModel;

        public MainWindow(MainWindowViewModel viewModel, ILogger<MainWindow> logger, UIServiceIntegrator uiServiceIntegrator)
        {
            _viewModel = viewModel;
            _logger = logger;
            _uiServiceIntegrator = uiServiceIntegrator;

            InitializeComponent();

            // Set DataContext để enable data binding
            DataContext = _viewModel;

            // Subscribe to Fn display events (3old pattern)
            _viewModel.FnDisplayRequested += OnFnDisplayRequested;

            // Subscribe to PropertyChanged events for real-time shortcut updates
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;

            _logger.LogInformation("MainWindow initialized successfully");
        }

        /// <summary>
        /// Window loaded event
        /// </summary>
        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _logger.LogDebug("MainWindow loaded");

            // Initialize UIServiceIntegrator (3old pattern)
            try
            {
                var result = await _uiServiceIntegrator.InitializeAsync(this);
                if (!result.IsSuccess)
                {
                    _logger.LogError("Failed to initialize UI service integrator: {Error}", result.ErrorMessage);
                }
                else
                {
                    _logger.LogDebug("UI service integrator initialized successfully");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception during UI service integrator initialization");
            }
        }

        /// <summary>
        /// Window closing event
        /// </summary>
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _logger.LogInformation("MainWindow closing");

            // Dispose UIServiceIntegrator (3old pattern)
            try
            {
                _uiServiceIntegrator?.Dispose();
                _logger.LogInformation("✅ UI service integrator disposed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception during UI service integrator disposal");
            }
        }

        #region Event Handlers

        /// <summary>
        /// Auto translation checkbox changed
        /// </summary>
        private void AutoTranslationCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            try
            {
                var isEnabled = AutoTranslationCheckBox.IsChecked == true;
                _logger.LogInformation("🔄 AUTO TRANSLATION CHECKBOX: {Status}", isEnabled ? "ENABLED" : "DISABLED");

                // Update UIServiceIntegrator
                _uiServiceIntegrator?.SetAutoTranslationEnabled(isEnabled);

                _logger.LogInformation("✅ Auto translation service updated successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling auto translation checkbox change");
            }
        }

        #endregion

        #region Real-time Shortcut Updates

        /// <summary>
        /// Handle ViewModel property changes for real-time shortcut updates
        /// </summary>
        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            try
            {
                if (e.PropertyName == nameof(MainWindowViewModel.TranslationShortcut))
                {
                    // Update translation shortcut TextBox real-time
                    var newValue = ViewModel?.TranslationShortcut;
                    if (!string.IsNullOrEmpty(newValue) && newValue != "Nhấn phím tắt..." && _isCapturingTranslationShortcut)
                    {
                        TranslationShortcutTextBox.Text = newValue;
                        TranslationShortcutTextBox.Foreground = System.Windows.Media.Brushes.Black;
                        _logger.LogInformation("🎯 REAL-TIME: Translation shortcut updated to '{NewValue}'", newValue);
                    }
                }
                else if (e.PropertyName == nameof(MainWindowViewModel.ReplaceShortcut))
                {
                    // Update replace shortcut TextBox real-time
                    var newValue = ViewModel?.ReplaceShortcut;
                    if (!string.IsNullOrEmpty(newValue) && newValue != "Nhấn phím tắt..." && _isCapturingReplaceShortcut)
                    {
                        ReplaceShortcutTextBox.Text = newValue;
                        ReplaceShortcutTextBox.Foreground = System.Windows.Media.Brushes.Black;
                        _logger.LogInformation("🎯 REAL-TIME: Replace shortcut updated to '{NewValue}'", newValue);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling ViewModel property changed");
            }
        }

        #endregion

        #region 2old Pattern Shortcut Capture Methods

        /// <summary>
        /// Start translation shortcut capture (2old pattern)
        /// </summary>
        private void StartTranslationShortcutCapture()
        {
            try
            {
                _isCapturingTranslationShortcut = true;
                _originalTranslationShortcut = TranslationShortcutTextBox.Text;

                // Direct UI manipulation (2old pattern)
                TranslationShortcutTextBox.Text = "Nhấn phím tắt...";
                TranslationShortcutTextBox.Foreground = System.Windows.Media.Brushes.Gray;

                // Trigger ViewModel capture if available
                ViewModel?.CaptureTranslationShortcutCommand?.Execute(null);

                _logger.LogInformation("🎯 2OLD PATTERN: Started translation shortcut capture - Original: '{Original}'", _originalTranslationShortcut);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting translation shortcut capture");
                _isCapturingTranslationShortcut = false;
            }
        }

        /// <summary>
        /// Stop translation shortcut capture (2old pattern)
        /// </summary>
        private void StopTranslationShortcutCapture()
        {
            try
            {
                _isCapturingTranslationShortcut = false;

                // Check if ViewModel has new shortcut
                var newShortcut = ViewModel?.TranslationShortcut;
                if (!string.IsNullOrEmpty(newShortcut) && newShortcut != "Nhấn phím tắt...")
                {
                    // Use new shortcut from ViewModel
                    TranslationShortcutTextBox.Text = newShortcut;
                    _logger.LogInformation("🎯 2OLD PATTERN: Applied new translation shortcut: '{NewShortcut}'", newShortcut);
                }
                else
                {
                    // Restore original shortcut
                    TranslationShortcutTextBox.Text = _originalTranslationShortcut;
                    _logger.LogInformation("🎯 2OLD PATTERN: Restored original translation shortcut: '{Original}'", _originalTranslationShortcut);
                }

                TranslationShortcutTextBox.Foreground = System.Windows.Media.Brushes.Black;

                // Stop ViewModel capture if active
                if (ViewModel?.IsCapturingTranslationShortcut == true)
                {
                    ViewModel.CaptureTranslationShortcutCommand?.Execute(null);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping translation shortcut capture");
            }
        }

        /// <summary>
        /// Start replace shortcut capture (2old pattern)
        /// </summary>
        private void StartReplaceShortcutCapture()
        {
            try
            {
                _isCapturingReplaceShortcut = true;
                _originalReplaceShortcut = ReplaceShortcutTextBox.Text;

                // Direct UI manipulation (2old pattern)
                ReplaceShortcutTextBox.Text = "Nhấn phím tắt...";
                ReplaceShortcutTextBox.Foreground = System.Windows.Media.Brushes.Gray;

                // Trigger ViewModel capture if available
                ViewModel?.CaptureReplaceShortcutCommand?.Execute(null);

                _logger.LogInformation("🎯 2OLD PATTERN: Started replace shortcut capture - Original: '{Original}'", _originalReplaceShortcut);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting replace shortcut capture");
                _isCapturingReplaceShortcut = false;
            }
        }

        /// <summary>
        /// Stop replace shortcut capture (2old pattern)
        /// </summary>
        private void StopReplaceShortcutCapture()
        {
            try
            {
                _isCapturingReplaceShortcut = false;

                // Check if ViewModel has new shortcut
                var newShortcut = ViewModel?.ReplaceShortcut;
                if (!string.IsNullOrEmpty(newShortcut) && newShortcut != "Nhấn phím tắt...")
                {
                    // Use new shortcut from ViewModel
                    ReplaceShortcutTextBox.Text = newShortcut;
                    _logger.LogInformation("🎯 2OLD PATTERN: Applied new replace shortcut: '{NewShortcut}'", newShortcut);
                }
                else
                {
                    // Restore original shortcut
                    ReplaceShortcutTextBox.Text = _originalReplaceShortcut;
                    _logger.LogInformation("🎯 2OLD PATTERN: Restored original replace shortcut: '{Original}'", _originalReplaceShortcut);
                }

                ReplaceShortcutTextBox.Foreground = System.Windows.Media.Brushes.Black;

                // Stop ViewModel capture if active
                if (ViewModel?.IsCapturingReplaceShortcut == true)
                {
                    ViewModel.CaptureReplaceShortcutCommand?.Execute(null);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping replace shortcut capture");
            }
        }

        #endregion

        #region Focus Management System (3old pattern)

        /// <summary>
        /// Override mouse press event để handle click outside focus management (3old pattern)
        /// </summary>
        protected override void OnMouseDown(System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                // Handle click outside input fields (3old behavior)
                HandleClickOutsideFocusManagement(e.GetPosition(this));

                base.OnMouseDown(e);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling mouse down for focus management");
                base.OnMouseDown(e);
            }
        }

        /// <summary>
        /// Handle click outside focus management (3old pattern)
        /// </summary>
        private void HandleClickOutsideFocusManagement(System.Windows.Point clickPosition)
        {
            try
            {
                // Check if click is outside shortcut textboxes
                HandleShortcutTextBoxFocus(clickPosition);

                // Check if click is outside settings textboxes
                HandleSettingsTextBoxFocus(clickPosition);

                // Check if click is outside language dropdowns
                HandleLanguageDropdownFocus(clickPosition);

                // Check if click is outside other input elements
                HandleOtherInputElementsFocus(clickPosition);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling click outside focus management");
            }
        }

        /// <summary>
        /// Handle shortcut textbox focus management (3old pattern)
        /// </summary>
        private void HandleShortcutTextBoxFocus(System.Windows.Point clickPosition)
        {
            try
            {
                // Check translation shortcut textbox (focus OR capture state)
                if (TranslationShortcutTextBox.IsFocused || ViewModel?.IsCapturingTranslationShortcut == true)
                {
                    var textBoxBounds = new Rect(
                        TranslationShortcutTextBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(TranslationShortcutTextBox.ActualWidth, TranslationShortcutTextBox.ActualHeight));

                    if (!textBoxBounds.Contains(clickPosition))
                    {
                        _logger.LogDebug("🎯 FOCUS: Click outside translation shortcut - Current IsFocused={IsFocused}, IsCapturing={IsCapturing}",
                            TranslationShortcutTextBox.IsFocused, ViewModel?.IsCapturingTranslationShortcut);

                        // EXPLICIT FOCUS STATE RESET - Force clear WPF internal focus state
                        TranslationShortcutTextBox.Focusable = false;
                        Keyboard.ClearFocus();
                        TranslationShortcutTextBox.Focusable = true;

                        _logger.LogDebug("🔧 FOCUS: Explicit focus state reset completed for translation shortcut");

                        // Stop capture if active (restore original value)
                        if (ViewModel?.IsCapturingTranslationShortcut == true)
                        {
                            ViewModel.CaptureTranslationShortcutCommand?.Execute(null);
                            _logger.LogDebug("🔄 FOCUS: Stopped translation shortcut capture on click outside");
                        }

                        TriggerShortcutAutoSave("Translation");
                        _logger.LogDebug("🔍 FOCUS: Translation shortcut lost focus - auto-saved");
                    }
                }

                // Check replace shortcut textbox (focus OR capture state)
                if (ReplaceShortcutTextBox.IsFocused || ViewModel?.IsCapturingReplaceShortcut == true)
                {
                    var textBoxBounds = new Rect(
                        ReplaceShortcutTextBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(ReplaceShortcutTextBox.ActualWidth, ReplaceShortcutTextBox.ActualHeight));

                    if (!textBoxBounds.Contains(clickPosition))
                    {
                        _logger.LogDebug("🎯 FOCUS: Click outside replace shortcut - Current IsFocused={IsFocused}, IsCapturing={IsCapturing}",
                            ReplaceShortcutTextBox.IsFocused, ViewModel?.IsCapturingReplaceShortcut);

                        // EXPLICIT FOCUS STATE RESET - Force clear WPF internal focus state
                        ReplaceShortcutTextBox.Focusable = false;
                        Keyboard.ClearFocus();
                        ReplaceShortcutTextBox.Focusable = true;

                        _logger.LogDebug("🔧 FOCUS: Explicit focus state reset completed for replace shortcut");

                        // Stop capture if active (restore original value)
                        if (ViewModel?.IsCapturingReplaceShortcut == true)
                        {
                            ViewModel.CaptureReplaceShortcutCommand?.Execute(null);
                            _logger.LogDebug("🔄 FOCUS: Stopped replace shortcut capture on click outside");
                        }

                        TriggerShortcutAutoSave("Replace");
                        _logger.LogDebug("🔍 FOCUS: Replace shortcut lost focus - auto-saved");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling shortcut textbox focus");
            }
        }

        /// <summary>
        /// Handle settings textbox focus management (3old pattern)
        /// </summary>
        private void HandleSettingsTextBoxFocus(System.Windows.Point clickPosition)
        {
            try
            {
                // PHASE 2: PopupAutoClose now uses immediate PropertyChanged binding - no need for focus management auto-save
                if (PopupAutoCloseTextBox.IsFocused)
                {
                    var textBoxBounds = new Rect(
                        PopupAutoCloseTextBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(PopupAutoCloseTextBox.ActualWidth, PopupAutoCloseTextBox.ActualHeight));

                    if (!textBoxBounds.Contains(clickPosition))
                    {
                        // Click outside - just lose focus, no manual save needed (immediate binding handles it)
                        Keyboard.ClearFocus();
                        _logger.LogDebug("🔍 FOCUS: Popup auto-close setting lost focus - immediate binding already saved");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling settings textbox focus");
            }
        }

        /// <summary>
        /// Handle language dropdown focus management (3old pattern)
        /// </summary>
        private void HandleLanguageDropdownFocus(System.Windows.Point clickPosition)
        {
            try
            {
                // Check language 1 combobox
                if (Language1ComboBox.IsFocused || Language1ComboBox.IsDropDownOpen)
                {
                    var comboBoxBounds = new Rect(
                        Language1ComboBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(Language1ComboBox.ActualWidth, Language1ComboBox.ActualHeight));

                    if (!comboBoxBounds.Contains(clickPosition))
                    {
                        // Click outside - close dropdown and save (3old behavior)
                        Language1ComboBox.IsDropDownOpen = false;
                        Keyboard.ClearFocus();
                        TriggerLanguageAutoSave("Language1");
                        _logger.LogDebug("🔍 FOCUS: Language 1 dropdown lost focus - auto-saved");
                    }
                }

                // Check language 2 combobox
                if (Language2ComboBox.IsFocused || Language2ComboBox.IsDropDownOpen)
                {
                    var comboBoxBounds = new Rect(
                        Language2ComboBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(Language2ComboBox.ActualWidth, Language2ComboBox.ActualHeight));

                    if (!comboBoxBounds.Contains(clickPosition))
                    {
                        // Click outside - close dropdown and save (3old behavior)
                        Language2ComboBox.IsDropDownOpen = false;
                        Keyboard.ClearFocus();
                        TriggerLanguageAutoSave("Language2");
                        _logger.LogDebug("🔍 FOCUS: Language 2 dropdown lost focus - auto-saved");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling language dropdown focus");
            }
        }

        /// <summary>
        /// Handle other input elements focus management (3old pattern)
        /// </summary>
        private void HandleOtherInputElementsFocus(System.Windows.Point clickPosition)
        {
            try
            {
                // Check debug log textbox (if it becomes editable in future)
                if (DebugLogTextBox.IsFocused)
                {
                    var textBoxBounds = new Rect(
                        DebugLogTextBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(DebugLogTextBox.ActualWidth, DebugLogTextBox.ActualHeight));

                    if (!textBoxBounds.Contains(clickPosition))
                    {
                        // Click outside - lose focus (3old behavior)
                        Keyboard.ClearFocus();
                        _logger.LogDebug("🔍 FOCUS: Debug log lost focus");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling other input elements focus");
            }
        }

        #region Auto-Save Trigger Methods (3old pattern)

        /// <summary>
        /// Trigger shortcut auto-save (3old pattern)
        /// </summary>
        private void TriggerShortcutAutoSave(string shortcutType)
        {
            try
            {
                // Delegate to ViewModel for actual save logic
                ViewModel?.TriggerShortcutAutoSave(shortcutType);
                _logger.LogInformation("🔄 AUTO-SAVE: {ShortcutType} shortcut auto-saved", shortcutType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error triggering shortcut auto-save for {ShortcutType}", shortcutType);
            }
        }

        /// <summary>
        /// Trigger settings auto-save (3old pattern)
        /// </summary>
        private void TriggerSettingsAutoSave(string settingType)
        {
            try
            {
                // Delegate to ViewModel for actual save logic
                ViewModel?.TriggerSettingsAutoSave(settingType);
                _logger.LogInformation("🔄 AUTO-SAVE: {SettingType} setting auto-saved", settingType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error triggering settings auto-save for {SettingType}", settingType);
            }
        }

        /// <summary>
        /// Trigger language auto-save (3old pattern)
        /// </summary>
        private void TriggerLanguageAutoSave(string languageType)
        {
            try
            {
                // Delegate to ViewModel for actual save logic
                ViewModel?.TriggerLanguageAutoSave(languageType);
                _logger.LogInformation("🔄 AUTO-SAVE: {LanguageType} language auto-saved", languageType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error triggering language auto-save for {LanguageType}", languageType);
            }
        }

        #endregion

        #region Shortcut Capture Event Handlers (3old pattern)

        /// <summary>
        /// Translation shortcut textbox got focus - start capture (3old pattern)
        /// </summary>
        /// <summary>
        /// Translation shortcut textbox mouse down - start capture (2old pattern)
        /// </summary>
        private void TranslationShortcut_MouseDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                _logger.LogInformation("🎯 2OLD PATTERN: Translation shortcut mouse down - IsCapturing={IsCapturing}", _isCapturingTranslationShortcut);

                if (!_isCapturingTranslationShortcut)
                {
                    TranslationShortcutTextBox.Focus();
                    StartTranslationShortcutCapture();
                }
                else
                {
                    _logger.LogDebug("Already capturing translation shortcut - ignored");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling translation shortcut mouse down");
            }
        }

        /// <summary>
        /// Replace shortcut textbox mouse down - start capture (2old pattern)
        /// </summary>
        private void ReplaceShortcut_MouseDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                _logger.LogInformation("🎯 2OLD PATTERN: Replace shortcut mouse down - IsCapturing={IsCapturing}", _isCapturingReplaceShortcut);

                if (!_isCapturingReplaceShortcut)
                {
                    ReplaceShortcutTextBox.Focus();
                    StartReplaceShortcutCapture();
                }
                else
                {
                    _logger.LogDebug("Already capturing replace shortcut - ignored");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling replace shortcut mouse down");
            }
        }

        /// <summary>
        /// Replace shortcut textbox got focus - start capture (3old pattern)
        /// </summary>
        /// <summary>
        /// Window preview mouse down - handle click anywhere to lose focus (2old pattern)
        /// </summary>
        private void Window_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                _logger.LogDebug("🎯 2OLD PATTERN: Window preview mouse down");

                // Check if click is on capturing TextBox
                bool clickOnCapturingTextBox = false;

                if (_isCapturingTranslationShortcut && e.OriginalSource == TranslationShortcutTextBox)
                {
                    clickOnCapturingTextBox = true;
                }
                else if (_isCapturingReplaceShortcut && e.OriginalSource == ReplaceShortcutTextBox)
                {
                    clickOnCapturingTextBox = true;
                }

                // If click is NOT on capturing TextBox, stop capture
                if (!clickOnCapturingTextBox)
                {
                    if (_isCapturingTranslationShortcut)
                    {
                        _logger.LogInformation("🔄 2OLD PATTERN: Stopping translation capture due to click outside");
                        StopTranslationShortcutCapture();
                    }
                    else if (_isCapturingReplaceShortcut)
                    {
                        _logger.LogInformation("🔄 2OLD PATTERN: Stopping replace capture due to click outside");
                        StopReplaceShortcutCapture();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling window preview mouse down");
            }
        }

        /// <summary>
        /// Replace shortcut textbox lost focus - stop capture (3old pattern)
        /// </summary>
        private void ReplaceShortcutTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                _logger.LogDebug("🔍 FOCUS: Replace shortcut textbox lost focus");

                // Stop capture and restore original value if needed
                if (ViewModel?.IsCapturingReplaceShortcut == true)
                {
                    ViewModel.CaptureReplaceShortcutCommand?.Execute(null);
                    _logger.LogDebug("🔄 FOCUS: Stopped replace shortcut capture on focus lost");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling replace shortcut textbox lost focus");
            }
        }

        // REMOVED: PopupAutoCloseTextBox_LostFocus - now using immediate PropertyChanged binding

        #endregion

        #region Fn Display Handling (3old pattern)

        /// <summary>
        /// Handle Fn display request from ViewModel (3old pattern)
        /// </summary>
        private void OnFnDisplayRequested(object? sender, FnDisplayEventArgs e)
        {
            try
            {
                _logger.LogInformation("🎯 FN DISPLAY: Handling Fn display for {ShortcutType}: {Shortcut}",
                    e.ShortcutType, e.ShortcutString);

                // Apply direct textbox text override (3old pattern - line 796)
                if (e.ShortcutType == "Translation")
                {
                    // Direct text setting like 3old line 796
                    TranslationShortcutTextBox.Text = e.ShortcutString;
                    TranslationShortcutTextBox.Foreground = System.Windows.Media.Brushes.Black;

                    _logger.LogInformation("🎯 FN DISPLAY: Applied direct text override for Translation: {Text}",
                        e.ShortcutString);
                }
                else if (e.ShortcutType == "Replace")
                {
                    // Direct text setting like 3old line 796
                    ReplaceShortcutTextBox.Text = e.ShortcutString;
                    ReplaceShortcutTextBox.Foreground = System.Windows.Media.Brushes.Black;

                    _logger.LogInformation("🎯 FN DISPLAY: Applied direct text override for Replace: {Text}",
                        e.ShortcutString);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling Fn display request");
            }
        }

        #endregion

        #endregion
    }
}
