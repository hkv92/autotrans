using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AutoTrans.Presentation.ViewModels;
using AutoTrans.Presentation.Services;
using autoTrans.Presentation.Services;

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

        // New shortcut capture system
        private ShortcutCaptureManager _translationShortcutCapture;
        private ShortcutCaptureManager _replaceShortcutCapture;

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



            // Subscribe to PropertyChanged events for real-time shortcut updates
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;

            // Subscribe to Window events for focus management
            this.Deactivated += MainWindow_Deactivated;
            this.Activated += MainWindow_Activated;

            _logger.LogInformation("MainWindow initialized successfully");
        }

        /// <summary>
        /// Window loaded event
        /// </summary>
        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _logger.LogDebug("MainWindow loaded");

            // Update UI with loaded shortcut values
            UpdateShortcutDisplayFromViewModel();

            // Initialize new shortcut capture system
            InitializeShortcutCaptureSystem();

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

            // Dispose shortcut capture system
            try
            {
                _translationShortcutCapture?.Dispose();
                _replaceShortcutCapture?.Dispose();
                _logger.LogInformation("✅ Shortcut capture system disposed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception during shortcut capture system disposal");
            }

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

        // REMOVED: AutoTranslationCheckBox_Changed - now using explicit Save/Cancel pattern

        #endregion

        #region NEW: Smart Key Detection for Shortcut TextBoxes

        /// <summary>
        /// Handle key detection for shortcut TextBoxes - real-time capture
        /// </summary>
        private void ShortcutTextBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            try
            {
                var textBox = sender as TextBox;
                if (textBox == null) return;

                // Prevent default text input behavior
                e.Handled = true;

                // Get modifier keys
                var modifiers = System.Windows.Input.Keyboard.Modifiers;
                var key = e.Key;

                // Exclude special keys that shouldn't be shortcuts
                var excludedKeys = new[]
                {
                    Key.Space, Key.Tab, Key.Enter, Key.Escape,
                    Key.Delete, Key.Back, Key.Insert, Key.Home, Key.End,
                    Key.PageUp, Key.PageDown, Key.Up, Key.Down, Key.Left, Key.Right
                };

                if (excludedKeys.Contains(key))
                {
                    _logger.LogDebug("🎹 KEY EXCLUDED: {Key} is not allowed as shortcut", key);
                    return;
                }

                // Build shortcut string
                var shortcutParts = new List<string>();

                // Add modifiers in specific order
                if (modifiers.HasFlag(ModifierKeys.Control))
                    shortcutParts.Add("Ctrl");
                if (modifiers.HasFlag(ModifierKeys.Shift))
                    shortcutParts.Add("Shift");
                if (modifiers.HasFlag(ModifierKeys.Alt))
                    shortcutParts.Add("Alt");

                // Add main key (if not a modifier)
                if (key != Key.LeftCtrl && key != Key.RightCtrl &&
                    key != Key.LeftShift && key != Key.RightShift &&
                    key != Key.LeftAlt && key != Key.RightAlt &&
                    key != Key.LWin && key != Key.RWin)
                {
                    shortcutParts.Add(key.ToString());
                }

                // Create shortcut string
                var shortcutString = string.Join("+", shortcutParts);

                // Update TextBox immediately (real-time display)
                if (!string.IsNullOrEmpty(shortcutString))
                {
                    textBox.Text = shortcutString;

                    // Update ViewModel property
                    if (textBox.Name == "TranslationShortcutTextBox")
                    {
                        ViewModel.TranslationShortcut = shortcutString;
                    }
                    else if (textBox.Name == "ReplaceShortcutTextBox")
                    {
                        ViewModel.ReplaceShortcut = shortcutString;
                    }

                    _logger.LogInformation("🎹 KEY CAPTURED: {Shortcut} for {TextBox}", shortcutString, textBox.Name);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling shortcut key detection");
            }
        }

        #endregion

        #region Real-time Shortcut Updates

        /// <summary>
        /// Handle ViewModel property changes for real-time shortcut updates
        /// FIXED: Always update UI when ViewModel changes, including placeholder text
        /// </summary>
        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            try
            {
                if (e.PropertyName == nameof(MainWindowViewModel.TranslationShortcut))
                {
                    // TRULY FIXED: ALWAYS update UI when ViewModel changes (including placeholder and empty)
                    var newValue = ViewModel?.TranslationShortcut ?? "";
                    TranslationShortcutTextBox.Text = newValue;
                    _logger.LogInformation("🎯 UI UPDATE: Translation shortcut updated to '{NewValue}' (Master-Slave sync - ALWAYS)", newValue);
                }
                else if (e.PropertyName == nameof(MainWindowViewModel.ReplaceShortcut))
                {
                    // TRULY FIXED: ALWAYS update UI when ViewModel changes (including placeholder and empty)
                    var newValue = ViewModel?.ReplaceShortcut ?? "";
                    ReplaceShortcutTextBox.Text = newValue;
                    _logger.LogInformation("🎯 UI UPDATE: Replace shortcut updated to '{NewValue}' (Master-Slave sync - ALWAYS)", newValue);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling ViewModel property changed");
            }
        }

        /// <summary>
        /// Update UI with loaded shortcut values (called after settings load)
        /// </summary>
        private void UpdateShortcutDisplayFromViewModel()
        {
            try
            {
                if (ViewModel != null)
                {
                    // Update translation shortcut display
                    if (!string.IsNullOrEmpty(ViewModel.TranslationShortcut))
                    {
                        TranslationShortcutTextBox.Text = ViewModel.TranslationShortcut;
                        _logger.LogInformation("🎯 INITIAL UI: Translation shortcut set to '{Value}'", ViewModel.TranslationShortcut);
                    }

                    // Update replace shortcut display
                    if (!string.IsNullOrEmpty(ViewModel.ReplaceShortcut))
                    {
                        ReplaceShortcutTextBox.Text = ViewModel.ReplaceShortcut;
                        _logger.LogInformation("🎯 INITIAL UI: Replace shortcut set to '{Value}'", ViewModel.ReplaceShortcut);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating shortcut display from ViewModel");
            }
        }

        /// <summary>
        /// Initialize the new shortcut capture system
        /// </summary>
        private void InitializeShortcutCaptureSystem()
        {
            try
            {
                // Create logger for ShortcutCaptureManager
                // Use a simple logger since we can't easily access DI container from here
                var loggerFactory = Microsoft.Extensions.Logging.LoggerFactory.Create(builder =>
                    builder.AddConsole().SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Debug));
                var captureLogger = loggerFactory?.CreateLogger<ShortcutCaptureManager>();

                // Initialize translation shortcut capture (Master-Slave pattern)
                _translationShortcutCapture = new ShortcutCaptureManager(
                    TranslationShortcutTextBox,
                    captureLogger,
                    () => ViewModel?.IsCapturingTranslationShortcut == true // Delegate to check ViewModel state
                );
                _translationShortcutCapture.ShortcutCompleted += OnTranslationShortcutCompleted;
                _translationShortcutCapture.ShortcutCancelled += OnTranslationShortcutCancelled;

                // Initialize replace shortcut capture (Master-Slave pattern)
                _replaceShortcutCapture = new ShortcutCaptureManager(
                    ReplaceShortcutTextBox,
                    captureLogger,
                    () => ViewModel?.IsCapturingReplaceShortcut == true // Delegate to check ViewModel state
                );
                _replaceShortcutCapture.ShortcutCompleted += OnReplaceShortcutCompleted;
                _replaceShortcutCapture.ShortcutCancelled += OnReplaceShortcutCancelled;

                // IMPORTANT: Connect textbox focus to ViewModel capture state
                TranslationShortcutTextBox.GotFocus += OnTranslationShortcutTextBoxGotFocus;
                ReplaceShortcutTextBox.GotFocus += OnReplaceShortcutTextBoxGotFocus;

                _logger.LogInformation("🎯 MASTER-SLAVE: Shortcut capture system initialized successfully with ViewModel state checking");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize shortcut capture system");
            }
        }

        /// <summary>
        /// Handle translation shortcut completion (Master-Slave pattern)
        /// </summary>
        private void OnTranslationShortcutCompleted(string shortcut)
        {
            try
            {
                _logger.LogInformation("🎯 MASTER-SLAVE: Translation shortcut completed: '{Shortcut}'", shortcut);

                // Update ViewModel and ensure state sync
                if (ViewModel != null)
                {
                    ViewModel.TranslationShortcut = shortcut;
                    // FIXED: Ensure ViewModel state is reset after completion
                    ViewModel.StopTranslationShortcutCapture();
                    _logger.LogInformation("🎯 MASTER-SLAVE: ViewModel updated and state reset after completion");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling translation shortcut completion");
            }
        }

        /// <summary>
        /// Handle translation shortcut cancellation
        /// </summary>
        private void OnTranslationShortcutCancelled()
        {
            try
            {
                _logger.LogInformation("🔄 TRANSLATION SHORTCUT CANCELLED");

                // IMPORTANT: Stop ViewModel capture state when cancelled
                if (ViewModel != null)
                {
                    ViewModel.StopTranslationShortcutCapture();
                    _logger.LogInformation("🔄 VIEWMODEL STOP: Translation shortcut capture stopped via cancelled event");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling translation shortcut cancelled");
            }
        }

        /// <summary>
        /// Handle replace shortcut completion (Master-Slave pattern)
        /// </summary>
        private void OnReplaceShortcutCompleted(string shortcut)
        {
            try
            {
                _logger.LogInformation("🎯 MASTER-SLAVE: Replace shortcut completed: '{Shortcut}'", shortcut);

                // Update ViewModel and ensure state sync
                if (ViewModel != null)
                {
                    ViewModel.ReplaceShortcut = shortcut;
                    // FIXED: Ensure ViewModel state is reset after completion
                    ViewModel.StopReplaceShortcutCapture();
                    _logger.LogInformation("🎯 MASTER-SLAVE: ViewModel updated and state reset after completion");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling replace shortcut completion");
            }
        }

        /// <summary>
        /// Handle replace shortcut cancellation
        /// </summary>
        private void OnReplaceShortcutCancelled()
        {
            try
            {
                _logger.LogInformation("🔄 REPLACE SHORTCUT CANCELLED");

                // IMPORTANT: Stop ViewModel capture state when cancelled
                if (ViewModel != null)
                {
                    ViewModel.StopReplaceShortcutCapture();
                    _logger.LogInformation("🔄 VIEWMODEL STOP: Replace shortcut capture stopped via cancelled event");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling replace shortcut cancelled");
            }
        }

        /// <summary>
        /// Handle translation shortcut textbox got focus - start ViewModel capture
        /// </summary>
        private async void OnTranslationShortcutTextBoxGotFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                _logger.LogInformation("🎯 TEXTBOX FOCUS: Translation shortcut textbox got focus - starting ViewModel capture");

                if (ViewModel != null)
                {
                    // Start ViewModel capture state
                    await ViewModel.CaptureTranslationShortcutAsync();
                    _logger.LogInformation("🔄 VIEWMODEL START: Translation shortcut capture started via focus event");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling translation shortcut textbox got focus");
            }
        }

        /// <summary>
        /// Handle replace shortcut textbox got focus - start ViewModel capture
        /// </summary>
        private async void OnReplaceShortcutTextBoxGotFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                _logger.LogInformation("🎯 TEXTBOX FOCUS: Replace shortcut textbox got focus - starting ViewModel capture");

                if (ViewModel != null)
                {
                    // Start ViewModel capture state
                    await ViewModel.CaptureReplaceShortcutAsync();
                    _logger.LogInformation("🔄 VIEWMODEL START: Replace shortcut capture started via focus event");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling replace shortcut textbox got focus");
            }
        }

        #endregion



        #region DELETED - Old Shortcut System Removed
        // Old shortcut capture methods removed - using new ShortcutCaptureManager system
        #endregion

        #region Window Focus Management

        /// <summary>
        /// Handle window deactivated - app lost focus with comprehensive focus reset
        /// </summary>
        private void MainWindow_Deactivated(object? sender, EventArgs e)
        {
            try
            {
                _logger.LogDebug("🔍 WINDOW DEACTIVATED: App lost focus - starting comprehensive focus reset");

                // Check and log focus state before reset
                bool translationFocused = TranslationShortcutTextBox.IsFocused;
                bool replaceFocused = ReplaceShortcutTextBox.IsFocused;
                bool anyShortcutFocused = translationFocused || replaceFocused;

                _logger.LogDebug("🔍 FOCUS STATE: Translation={TranslationFocused}, Replace={ReplaceFocused}",
                    translationFocused, replaceFocused);

                // IMMEDIATE RESTORE: Khôi phục ngay lập tức khi app mất focus
                if (ViewModel?.IsCapturingTranslationShortcut == true)
                {
                    ViewModel.StopTranslationShortcutCapture();
                    _logger.LogInformation("🔄 WINDOW DEACTIVATED: Translation shortcut capture stopped and restored");
                }

                if (ViewModel?.IsCapturingReplaceShortcut == true)
                {
                    ViewModel.StopReplaceShortcutCapture();
                    _logger.LogInformation("🔄 WINDOW DEACTIVATED: Replace shortcut capture stopped and restored");
                }

                if (anyShortcutFocused)
                {
                    _logger.LogInformation("🎯 APP DEACTIVATED: Applying comprehensive focus reset");

                    // COMPREHENSIVE FOCUS RESET - Multiple approaches for maximum effectiveness
                    ComprehensiveFocusReset();

                    // Log focus state after reset
                    LogFocusStateAfterReset();

                    _logger.LogDebug("🔧 APP DEACTIVATED: Comprehensive focus reset completed");
                }
                else
                {
                    _logger.LogDebug("🔍 APP DEACTIVATED: No shortcut inputs focused, skipping reset");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling window deactivated");
            }
        }

        /// <summary>
        /// Handle window activated - app gained focus
        /// </summary>
        private void MainWindow_Activated(object? sender, EventArgs e)
        {
            try
            {
                _logger.LogDebug("🔍 WINDOW ACTIVATED: App gained focus");
                // No special handling needed for activation
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling window activated");
            }
        }

        /// <summary>
        /// Comprehensive focus reset using multiple WPF focus clearing approaches
        /// Based on research: WPF has multiple focus layers that need different clearing methods
        /// </summary>
        private void ComprehensiveFocusReset()
        {
            try
            {
                _logger.LogDebug("🔧 COMPREHENSIVE RESET: Starting multi-layer focus reset");

                // APPROACH 1: FocusManager - Clear logical focus in focus scope
                ClearLogicalFocusInAllScopes();

                // Also clear focus in main window scope specifically
                var focusedElement = FocusManager.GetFocusedElement(this);
                if (focusedElement != null)
                {
                    _logger.LogDebug("🔧 FOCUS MANAGER: Found focused element: {ElementType}", focusedElement.GetType().Name);

                    // Cast IInputElement to DependencyObject for GetFocusScope
                    if (focusedElement is DependencyObject dependencyObject)
                    {
                        var scope = FocusManager.GetFocusScope(dependencyObject);
                        FocusManager.SetFocusedElement(scope, null);

                        _logger.LogDebug("🔧 FOCUS MANAGER: Cleared logical focus in main scope");
                    }
                    else
                    {
                        _logger.LogDebug("🔧 FOCUS MANAGER: Focused element is not DependencyObject, skipping scope clear");
                    }
                }

                // APPROACH 2: Keyboard Focus - Clear keyboard focus
                Keyboard.ClearFocus();
                _logger.LogDebug("🔧 KEYBOARD: Cleared keyboard focus");

                // APPROACH 3: Simple focus clear for TextBox controls
                ApplyFocusablePattern(TranslationShortcutTextBox);
                ApplyFocusablePattern(ReplaceShortcutTextBox);

                // Note: Visual state reset removed - using simple TextBox now

                _logger.LogInformation("🔧 COMPREHENSIVE RESET: All focus clearing approaches applied");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in comprehensive focus reset");
            }
        }

        /// <summary>
        /// Clear logical focus in all relevant focus scopes
        /// WPF can have multiple focus scopes, need to clear them all
        /// </summary>
        private void ClearLogicalFocusInAllScopes()
        {
            try
            {
                _logger.LogDebug("🔧 SCOPE CLEAR: Clearing logical focus in all scopes");

                // Clear focus in main window scope
                FocusManager.SetFocusedElement(this, null);

                // Clear focus in any child focus scopes (simple TextBox controls)
                var shortcutControls = new FrameworkElement[] { TranslationShortcutTextBox, ReplaceShortcutTextBox };

                foreach (var control in shortcutControls)
                {
                    if (control != null)
                    {
                        var controlScope = FocusManager.GetFocusScope(control);
                        if (controlScope != null && controlScope != this)
                        {
                            FocusManager.SetFocusedElement(controlScope, null);
                            _logger.LogDebug("🔧 SCOPE CLEAR: Cleared focus in {ControlName} scope",
                                control.Name ?? control.GetType().Name);
                        }
                    }
                }

                _logger.LogDebug("🔧 SCOPE CLEAR: All scopes processed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing logical focus in scopes");
            }
        }

        /// <summary>
        /// Apply proven Focusable pattern from Stack Overflow research
        /// Pattern: Focusable=false → ClearFocus → Focusable=true
        /// This forces WPF to reset all focus states including visual triggers
        /// </summary>
        private void ApplyFocusablePattern(FrameworkElement element)
        {
            try
            {
                if (element != null && element.IsFocused)
                {
                    _logger.LogDebug("🔧 FOCUSABLE PATTERN: Applying to {ElementName}", element.Name ?? element.GetType().Name);

                    // Store original focusable state
                    var originalFocusable = element.Focusable;

                    // Apply proven pattern: Focusable=false → ClearFocus → Focusable=true
                    element.Focusable = false;
                    Keyboard.ClearFocus();
                    element.Focusable = originalFocusable; // Restore original state

                    _logger.LogDebug("🔧 FOCUSABLE PATTERN: Pattern applied successfully");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error applying focusable pattern to {ElementName}",
                    element?.Name ?? "unknown element");
            }
        }

        /// <summary>
        /// Log focus state after reset for debugging and verification
        /// </summary>
        private void LogFocusStateAfterReset()
        {
            try
            {
                var translationFocused = TranslationShortcutTextBox.IsFocused;
                var replaceFocused = ReplaceShortcutTextBox.IsFocused;
                var keyboardFocused = Keyboard.FocusedElement;
                var logicalFocused = FocusManager.GetFocusedElement(this);

                _logger.LogInformation("📊 FOCUS STATE AFTER RESET:");
                _logger.LogInformation("   Translation IsFocused: {TranslationFocused}", translationFocused);
                _logger.LogInformation("   Replace IsFocused: {ReplaceFocused}", replaceFocused);
                _logger.LogInformation("   Keyboard Focus: {KeyboardFocus}",
                    keyboardFocused?.GetType().Name ?? "null");
                _logger.LogInformation("   Logical Focus: {LogicalFocus}",
                    logicalFocused?.GetType().Name ?? "null");

                // Verify reset was successful
                if (!translationFocused && !replaceFocused && keyboardFocused == null)
                {
                    _logger.LogInformation("✅ FOCUS RESET: Successfully cleared all focus states");
                }
                else
                {
                    _logger.LogWarning("⚠️ FOCUS RESET: Some focus states may still be active");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error logging focus state after reset");
            }
        }

        /// <summary>
        /// DELETED - Old visual state reset method removed
        /// </summary>

        #endregion

        #region Focus Management System (3old pattern)

        /// <summary>
        /// Override mouse press event để handle click outside focus management (3old pattern)
        /// </summary>
        protected override void OnMouseDown(System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                var clickPosition = e.GetPosition(this);
                _logger.LogDebug("🖱️ MAIN WINDOW CLICK: Position=({X}, {Y})", clickPosition.X, clickPosition.Y);

                // Check if click is on ShortcutInputBox
                LogClickTarget(clickPosition);

                // Handle click outside input fields (3old behavior)
                HandleClickOutsideFocusManagement(clickPosition);

                base.OnMouseDown(e);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling mouse down for focus management");
                base.OnMouseDown(e);
            }
        }

        /// <summary>
        /// Log what was clicked for debugging
        /// </summary>
        private void LogClickTarget(System.Windows.Point clickPosition)
        {
            try
            {
                // Check TranslationShortcutTextBox
                if (TranslationShortcutTextBox.IsVisible)
                {
                    var translationBounds = new Rect(
                        TranslationShortcutTextBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(TranslationShortcutTextBox.ActualWidth, TranslationShortcutTextBox.ActualHeight));

                    if (translationBounds.Contains(clickPosition))
                    {
                        _logger.LogInformation("🎯 CLICK TARGET: TranslationShortcutTextBox clicked");
                        _logger.LogDebug("🎯 CLICK TARGET: Translation bounds=({X}, {Y}, {Width}, {Height})",
                            translationBounds.X, translationBounds.Y, translationBounds.Width, translationBounds.Height);
                        return;
                    }
                }

                // Check ReplaceShortcutTextBox
                if (ReplaceShortcutTextBox.IsVisible)
                {
                    var replaceBounds = new Rect(
                        ReplaceShortcutTextBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(ReplaceShortcutTextBox.ActualWidth, ReplaceShortcutTextBox.ActualHeight));

                    if (replaceBounds.Contains(clickPosition))
                    {
                        _logger.LogInformation("🎯 CLICK TARGET: ReplaceShortcutTextBox clicked");
                        _logger.LogDebug("🎯 CLICK TARGET: Replace bounds=({X}, {Y}, {Width}, {Height})",
                            replaceBounds.X, replaceBounds.Y, replaceBounds.Width, replaceBounds.Height);
                        return;
                    }
                }

                _logger.LogDebug("🎯 CLICK TARGET: Background or other control clicked");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error logging click target");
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

                // FOCUS-BASED: Check if click is on background/empty area
                HandleBackgroundClickFocus(clickPosition);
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
                // Check translation shortcut textbox (FOCUS-BASED approach)
                if (TranslationShortcutTextBox.IsFocused || ViewModel?.IsCapturingTranslationShortcut == true)
                {
                    var textBoxBounds = new Rect(
                        TranslationShortcutTextBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(TranslationShortcutTextBox.ActualWidth, TranslationShortcutTextBox.ActualHeight));

                    _logger.LogDebug("🎯 TRANSLATION CHECK: Click=({X}, {Y}), Bounds=({BX}, {BY}, {BW}, {BH})",
                        clickPosition.X, clickPosition.Y, textBoxBounds.X, textBoxBounds.Y, textBoxBounds.Width, textBoxBounds.Height);

                    if (!textBoxBounds.Contains(clickPosition))
                    {
                        _logger.LogInformation("🎯 CLICK OUTSIDE: Translation shortcut - forcing immediate restore");

                        // IMMEDIATE RESTORE: Khôi phục ngay lập tức nếu đang capture mà click outside
                        if (ViewModel?.IsCapturingTranslationShortcut == true)
                        {
                            _logger.LogInformation("🔄 VIEWMODEL STOP: Calling ViewModel.StopTranslationShortcutCapture()");
                            ViewModel.StopTranslationShortcutCapture();
                            _logger.LogInformation("🔄 VIEWMODEL STOP: Translation shortcut capture stopped and restored");
                        }

                        // EXPLICIT FOCUS STATE RESET - Force clear WPF internal focus state
                        TranslationShortcutTextBox.Focusable = false;
                        Keyboard.ClearFocus();
                        TranslationShortcutTextBox.Focusable = true;

                        _logger.LogDebug("🔧 FOCUS-BASED: Explicit focus state reset completed for translation shortcut");

                        TriggerShortcutAutoSave("Translation");
                        _logger.LogDebug("🔍 FOCUS-BASED: Translation shortcut lost focus - auto-saved");
                    }
                }

                // Check replace shortcut textbox (FOCUS-BASED approach)
                if (ReplaceShortcutTextBox.IsFocused || ViewModel?.IsCapturingReplaceShortcut == true)
                {
                    var textBoxBounds = new Rect(
                        ReplaceShortcutTextBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(ReplaceShortcutTextBox.ActualWidth, ReplaceShortcutTextBox.ActualHeight));

                    _logger.LogDebug("🎯 REPLACE CHECK: Click=({X}, {Y}), Bounds=({BX}, {BY}, {BW}, {BH})",
                        clickPosition.X, clickPosition.Y, textBoxBounds.X, textBoxBounds.Y, textBoxBounds.Width, textBoxBounds.Height);

                    if (!textBoxBounds.Contains(clickPosition))
                    {
                        _logger.LogInformation("🎯 CLICK OUTSIDE: Replace shortcut - forcing immediate restore");

                        // IMMEDIATE RESTORE: Khôi phục ngay lập tức nếu đang capture mà click outside
                        if (ViewModel?.IsCapturingReplaceShortcut == true)
                        {
                            _logger.LogInformation("🔄 VIEWMODEL STOP: Calling ViewModel.StopReplaceShortcutCapture()");
                            ViewModel.StopReplaceShortcutCapture();
                            _logger.LogInformation("🔄 VIEWMODEL STOP: Replace shortcut capture stopped and restored");
                        }

                        // EXPLICIT FOCUS STATE RESET - Force clear WPF internal focus state
                        ReplaceShortcutTextBox.Focusable = false;
                        Keyboard.ClearFocus();
                        ReplaceShortcutTextBox.Focusable = true;

                        _logger.LogDebug("🔧 FOCUS-BASED: Explicit focus state reset completed for replace shortcut");

                        TriggerShortcutAutoSave("Replace");
                        _logger.LogDebug("🔍 FOCUS-BASED: Replace shortcut lost focus - auto-saved");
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

        /// <summary>
        /// Handle background click focus management - force focus loss on empty area clicks
        /// </summary>
        private void HandleBackgroundClickFocus(System.Windows.Point clickPosition)
        {
            try
            {
                // Check if any ShortcutTextBox is focused
                bool anyShortcutFocused = TranslationShortcutTextBox.IsFocused || ReplaceShortcutTextBox.IsFocused;

                if (anyShortcutFocused)
                {
                    // Get all interactive controls bounds
                    var allControlBounds = GetAllInteractiveControlBounds();

                    // Check if click is outside all controls (i.e., on background)
                    bool clickOnBackground = true;
                    foreach (var bounds in allControlBounds)
                    {
                        if (bounds.Contains(clickPosition))
                        {
                            clickOnBackground = false;
                            break;
                        }
                    }

                    if (clickOnBackground)
                    {
                        _logger.LogInformation("🎯 BACKGROUND CLICK: Click detected on background - forcing immediate restore");
                        _logger.LogInformation("🔍 CAPTURE STATE: Translation={TranslationCapturing}, Replace={ReplaceCapturing}",
                            ViewModel?.IsCapturingTranslationShortcut, ViewModel?.IsCapturingReplaceShortcut);

                        // IMMEDIATE RESTORE: Stop capture và restore shortcut cũ
                        if (ViewModel?.IsCapturingTranslationShortcut == true)
                        {
                            _logger.LogInformation("🔄 BACKGROUND VIEWMODEL STOP: Calling ViewModel.StopTranslationShortcutCapture()");
                            ViewModel.StopTranslationShortcutCapture();
                            _logger.LogInformation("🔄 BACKGROUND VIEWMODEL STOP: Translation shortcut capture stopped and restored");
                        }

                        if (ViewModel?.IsCapturingReplaceShortcut == true)
                        {
                            _logger.LogInformation("🔄 BACKGROUND VIEWMODEL STOP: Calling ViewModel.StopReplaceShortcutCapture()");
                            ViewModel.StopReplaceShortcutCapture();
                            _logger.LogInformation("🔄 BACKGROUND VIEWMODEL STOP: Replace shortcut capture stopped and restored");
                        }

                        // Force clear focus from all shortcut inputs
                        Keyboard.ClearFocus();

                        _logger.LogDebug("🔧 BACKGROUND CLICK: Focus cleared from all controls");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling background click focus");
            }
        }

        /// <summary>
        /// Get bounds of all interactive controls to detect background clicks
        /// </summary>
        private List<Rect> GetAllInteractiveControlBounds()
        {
            var bounds = new List<Rect>();

            try
            {
                // Add shortcut text boxes
                if (TranslationShortcutTextBox.IsVisible)
                {
                    bounds.Add(new Rect(
                        TranslationShortcutTextBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(TranslationShortcutTextBox.ActualWidth, TranslationShortcutTextBox.ActualHeight)));
                }

                if (ReplaceShortcutTextBox.IsVisible)
                {
                    bounds.Add(new Rect(
                        ReplaceShortcutTextBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(ReplaceShortcutTextBox.ActualWidth, ReplaceShortcutTextBox.ActualHeight)));
                }

                // Add other interactive controls
                if (PopupAutoCloseTextBox.IsVisible)
                {
                    bounds.Add(new Rect(
                        PopupAutoCloseTextBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(PopupAutoCloseTextBox.ActualWidth, PopupAutoCloseTextBox.ActualHeight)));
                }

                if (Language1ComboBox.IsVisible)
                {
                    bounds.Add(new Rect(
                        Language1ComboBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(Language1ComboBox.ActualWidth, Language1ComboBox.ActualHeight)));
                }

                if (Language2ComboBox.IsVisible)
                {
                    bounds.Add(new Rect(
                        Language2ComboBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(Language2ComboBox.ActualWidth, Language2ComboBox.ActualHeight)));
                }

                // Add buttons and other clickable elements
                if (AutoTranslationCheckBox.IsVisible)
                {
                    bounds.Add(new Rect(
                        AutoTranslationCheckBox.TranslatePoint(new System.Windows.Point(0, 0), this),
                        new System.Windows.Size(AutoTranslationCheckBox.ActualWidth, AutoTranslationCheckBox.ActualHeight)));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting interactive control bounds");
            }

            return bounds;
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
        /// DELETED - Old mouse down handlers removed
        /// New system uses ShortcutCaptureManager with automatic focus handling
        /// </summary>

        /// <summary>
        /// Replace shortcut textbox lost focus - stop capture (3old pattern)
        /// NOTE: This method is not used with ShortcutInputBox - kept for reference
        /// </summary>
        private void ReplaceShortcutInputBox_LostFocus(object sender, RoutedEventArgs e)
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



        #endregion

        #endregion
    }
}
