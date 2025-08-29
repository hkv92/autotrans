using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using AutoTrans.Infrastructure.Services;
using AutoTrans.Presentation.Views;
using AutoTrans.Presentation.ViewModels;

namespace AutoTrans.Presentation.Services
{
    /// <summary>
    /// UI Service Integrator - Enterprise Architecture
    /// MIGRATED: Now uses ISettingsManager for better performance
    /// Connects UI components với enterprise services
    /// </summary>
    public class UIServiceIntegrator : IDisposable
    {
        private readonly ILogger<UIServiceIntegrator> _logger;
        private readonly ILoggerFactory _loggerFactory;
        private readonly ITranslationService _translationService;
        private readonly IShortcutService _shortcutService;
        private readonly IClipboardService _clipboardService;
        private readonly ILanguageService _languageService;

        // Enterprise Architecture Services
        private readonly ISettingsManager _settingsManager;

        private readonly IServiceProvider _serviceProvider;

        // UI References
        private MainWindow? _mainWindow;
        private TranslationPopup? _translationPopup;

        // State
        private bool _isAutoTranslationEnabled = false;
        private bool _isInitialized = false;
        private bool _isDisposed = false;
        private bool _isAppInitiatedClipboardChange = false; // NEW FIELD

        // Simple pause mechanism
        private bool _isShortcutProcessingPaused = false;

        public UIServiceIntegrator(
            ILogger<UIServiceIntegrator> logger,
            ILoggerFactory loggerFactory,
            ITranslationService translationService,
            IShortcutService shortcutService,
            IClipboardService clipboardService,
            ILanguageService languageService,
            ISettingsManager settingsManager,
            IServiceProvider serviceProvider)
        {
            _logger = logger;
            _loggerFactory = loggerFactory;
            _translationService = translationService;
            _shortcutService = shortcutService;
            _clipboardService = clipboardService;
            _languageService = languageService;

            // Enterprise Architecture
            _settingsManager = settingsManager ?? throw new ArgumentNullException(nameof(settingsManager));

            _serviceProvider = serviceProvider;
        }

        /// <summary>
        /// Initialize service integration
        /// </summary>
        public async Task<ServiceResult> InitializeAsync(MainWindow mainWindow)
        {
            try
            {
                if (_isInitialized)
                {
                    _logger.LogWarning("UI service integrator already initialized");
                    return ServiceResult.Success();
                }

                _logger.LogInformation("Initializing UI service integration...");
                _mainWindow = mainWindow;

                // Wire up service events
                WireUpServiceEvents();

                // Start enterprise services
                await StartServicesAsync();

                _isInitialized = true;

                return ServiceResult.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize UI service integration");
                return ServiceResult.Failure(ex.Message);
            }
        }

        /// <summary>
        /// Wire up service events
        /// </summary>
        private void WireUpServiceEvents()
        {
            try
            {
                // Clipboard service events
                _clipboardService.TextCopied += OnTextCopied;
                _clipboardService.DebugMessage += OnClipboardDebugMessage;

                // Shortcut service events (thay vì keyboard service)
                // _shortcutService có thể có events tương tự

                _logger.LogInformation("Service events wired up successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to wire up service events");
            }
        }

        /// <summary>
        /// Start enterprise services
        /// </summary>
        private async Task StartServicesAsync()
        {
            try
            {
                if (_mainWindow == null)
                {
                    throw new InvalidOperationException("MainWindow not set");
                }

                _logger.LogInformation("🔧 Starting enterprise services...");

                // Wait for window to be fully loaded (3old pattern)
                _logger.LogInformation("⏳ Waiting for window to be fully loaded...");
                await Task.Delay(100);

                // Get window handle with validation (3old pattern)
                var windowHandle = new System.Windows.Interop.WindowInteropHelper(_mainWindow).Handle;

                if (windowHandle == IntPtr.Zero)
                {
                    _logger.LogWarning("⚠️ Window handle is Zero - forcing creation...");

                    // Force window handle creation (3old pattern)
                    var source = System.Windows.PresentationSource.FromVisual(_mainWindow);
                    if (source != null)
                    {
                        windowHandle = new System.Windows.Interop.WindowInteropHelper(_mainWindow).Handle;
                        _logger.LogInformation("🔧 Forced window handle: {Handle}", windowHandle);
                    }
                    else
                    {
                        _logger.LogError("❌ Failed to get PresentationSource - cannot create window handle");
                        throw new InvalidOperationException("Cannot get window handle for clipboard monitoring");
                    }
                }

                // Start clipboard service with validated handle
                _logger.LogDebug("Starting clipboard monitoring...");
                var clipboardResult = await _clipboardService.StartMonitoringAsync(windowHandle);

                if (!clipboardResult.IsSuccess)
                {
                    _logger.LogError("❌ Failed to start clipboard service: {Error}", clipboardResult.ErrorMessage);
                }
                else
                {
                    _logger.LogDebug("Clipboard monitoring is now active - copy text to test");
                }

                // Load auto-translation setting từ config
                await LoadAutoTranslationSettingAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start services");
                throw;
            }
        }

        /// <summary>
        /// Load auto-translation setting từ MainWindow ViewModel
        /// </summary>
        private async Task LoadAutoTranslationSettingAsync()
        {
            try
            {
                _logger.LogDebug("Loading auto-translation setting...");

                // Load từ MainWindow ViewModel thay vì hardcode
                if (_mainWindow?.DataContext is MainWindowViewModel viewModel)
                {
                    _isAutoTranslationEnabled = viewModel.IsAutoTranslationEnabled;
                    _logger.LogInformation("✅ Auto-translation setting loaded from ViewModel: {Enabled}", _isAutoTranslationEnabled);
                }
                else
                {
                    // Fallback to default (disabled)
                    _isAutoTranslationEnabled = false;
                    _logger.LogWarning("⚠️ MainWindow ViewModel not available, defaulting to disabled");
                    _logger.LogInformation("💡 Setting source: DEFAULT (disabled)");
                }

                _logger.LogInformation("✅ Auto-translation setting loaded: {Status}", _isAutoTranslationEnabled ? "ENABLED" : "DISABLED");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to load auto-translation setting");
                _isAutoTranslationEnabled = false; // Safe default
                _logger.LogInformation("❌ Auto-translation setting failed, defaulted to disabled");
            }
        }

        /// <summary>
        /// Handle text copied event
        /// </summary>
        private async void OnTextCopied(object? sender, TextCopiedEventArgs e)
        {
            try
            {
                // CRITICAL FIX: Prevent re-triggering from app-initiated clipboard changes
                if (_isAppInitiatedClipboardChange)
                {
                    _logger.LogDebug("📋 CLIPBOARD: App-initiated change detected, ignoring OnTextCopied event.");
                    _isAppInitiatedClipboardChange = false; // Reset the flag
                    return;
                }

                var preview = e.Text.Substring(0, Math.Min(50, e.Text.Length));

                _logger.LogInformation("📋 Auto-translation triggered: {Preview}... (Length: {Length})", preview, e.Text.Length);

                if (!_isAutoTranslationEnabled)
                {
                    _logger.LogWarning("❌ AUTO TRANSLATION DISABLED - Ignoring copied text");
                    _logger.LogInformation("💡 To enable: Check app settings or configuration");

                    return;
                }

                _logger.LogInformation("✅ AUTO TRANSLATION ENABLED - Starting translation process");
                _logger.LogInformation("📍 Calculating center screen position for popup placement...");

                // Center screen positioning (user preference)
                var screenWidth = SystemParameters.PrimaryScreenWidth;
                var screenHeight = SystemParameters.PrimaryScreenHeight;
                var popupWidth = 400; // Estimated popup width
                var popupHeight = 200; // Estimated popup height

                var centerX = (screenWidth - popupWidth) / 2;
                var centerY = (screenHeight - popupHeight) / 2;
                var wpfPosition = new System.Windows.Point(centerX, centerY);

                _logger.LogInformation("📍 Center Position: Screen({ScreenW}x{ScreenH}) → Popup({X}, {Y})",
                    screenWidth, screenHeight, centerX, centerY);

                _logger.LogInformation("🔄 Calling ShowTranslationAsync with text: '{Preview}...'", preview);

                // Show translation
                await ShowTranslationAsync(e.Text, wpfPosition);

                _logger.LogInformation("✅ ShowTranslationAsync completed successfully");

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🚨 CRITICAL ERROR in OnTextCopied");
                _logger.LogError("🚨 Exception Type: {Type}", ex.GetType().Name);
                _logger.LogError("🚨 Exception Message: {Message}", ex.Message);
                _logger.LogError("🚨 Stack Trace: {StackTrace}", ex.StackTrace);

            }
        }

        /// <summary>
        /// Handle clipboard debug message
        /// </summary>
        private void OnClipboardDebugMessage(object? sender, ClipboardDebugEventArgs e)
        {
            try
            {
                _logger.LogDebug("📋 CLIPBOARD DEBUG: {Message}", e.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling clipboard debug message");
            }
        }

        /// <summary>
        /// Show translation popup
        /// </summary>
        public async Task ShowTranslationAsync(string text, System.Windows.Point? position = null)
        {
            try
            {


                if (string.IsNullOrWhiteSpace(text))
                {
                    _logger.LogWarning("❌ Cannot translate empty text");
                    _logger.LogInformation("🔄 === SHOW TRANSLATION ASYNC END (EMPTY TEXT) === 🔄");
                    return;
                }

                var preview = text.Substring(0, Math.Min(50, text.Length));
                _logger.LogInformation("📝 Starting translation: '{Preview}...' (Length: {Length}) at ({X}, {Y})",
                    preview, text.Length, position?.X ?? 0, position?.Y ?? 0);

                // Get current language settings từ SettingsManager
                string language1, language2;
                try
                {
                    // NEW: Use Enterprise Architecture SettingsManager
                    (language1, language2) = _settingsManager.GetLanguages();
                    _logger.LogInformation("🏠 Got languages from SettingsManager: {Lang1} ↔ {Lang2}", language1, language2);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "🏠 Failed to get languages from SettingsManager, using defaults");
                    language1 = "vi"; // Default primary language
                    language2 = "en"; // Default secondary language
                }

                _logger.LogInformation("🌐 LANGUAGE SELECTION: Language1={Lang1}, Language2={Lang2}", language1, language2);
                _logger.LogInformation("🔄 Calling TranslationService.TranslateSmartAsync...");

                // Use smart translation
                var smartResult = await _translationService.TranslateSmartAsync(text, language1, language2);

                _logger.LogInformation("📊 Translation result: Success={Success}, Error={Error}",
                    smartResult.IsSuccess, smartResult.ErrorMessage ?? "None");

                if (smartResult.IsSuccess)
                {
                    _logger.LogInformation("✅ Translation successful: {Routing} | '{Original}' → '{Translated}'",
                        smartResult.SmartRouting,
                        smartResult.OriginalText?.Substring(0, Math.Min(30, smartResult.OriginalText?.Length ?? 0)),
                        smartResult.TranslatedText?.Substring(0, Math.Min(30, smartResult.TranslatedText?.Length ?? 0)));

                    // Show popup
                    await ShowTranslationPopup(smartResult, position);
                    _logger.LogInformation("✅ ShowTranslationPopup completed");
                }
                else
                {
                    _logger.LogWarning("❌ Translation failed: {Error}", smartResult.ErrorMessage);
                    _logger.LogInformation("🔄 Showing error popup...");

                    // Show error popup
                    await ShowErrorPopup($"Translation failed: {smartResult.ErrorMessage}", position);
                    _logger.LogInformation("✅ ShowErrorPopup completed");
                }


            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to show translation");
                await ShowErrorPopup($"Translation error: {ex.Message}", position);
            }
        }

        /// <summary>
        /// Show translation popup với result
        /// </summary>
        private async Task ShowTranslationPopup(SmartTranslationResult result, System.Windows.Point? position = null)
        {
            try
            {
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
                {
                    try
                    {
                        // Single popup instance management - update in-place để tránh flicker
                        bool isUpdatingExistingPopup = _translationPopup != null &&
                            _translationPopup.DataContext is TranslationPopupViewModel vm && vm.IsVisible;

                        // DEBUG: Log detection details
                        if (_translationPopup != null)
                        {
                            var windowVisible = _translationPopup.IsVisible;
                            var viewModelVisible = _translationPopup.DataContext is TranslationPopupViewModel vmCheck ? vmCheck.IsVisible : false;
                            _logger.LogInformation("🔍 POPUP STATE: Window.IsVisible={WindowVisible}, ViewModel.IsVisible={ViewModelVisible}, isUpdating={IsUpdating}",
                                windowVisible, viewModelVisible, isUpdatingExistingPopup);
                        }
                        else
                        {
                            _logger.LogInformation("🔍 POPUP STATE: _translationPopup is null, creating new instance");
                        }

                        // Get singleton popup instance (Fixed DI lifecycle)
                        if (_translationPopup == null)
                        {
                            _translationPopup = _serviceProvider.GetRequiredService<TranslationPopup>();
                            // Wire up popup state tracking cho clipboard service
                            WireUpPopupStateTracking();
                        }

                        // 1OLD PATTERN: Set remember position state before showing
                        var mainViewModel = _serviceProvider.GetRequiredService<MainWindowViewModel>();
                        _translationPopup.SetRememberPosition(mainViewModel.IsRememberPositionEnabled);
                        _logger.LogInformation("🔍 REMEMBER POSITION: Set to {Remember} from MainViewModel", mainViewModel.IsRememberPositionEnabled);

                        // CRITICAL FIX: Set position BEFORE show để avoid jump animation
                        if (_translationPopup.DataContext is TranslationPopupViewModel positionViewModel)
                        {
                            if (mainViewModel.IsRememberPositionEnabled &&
                                positionViewModel.WindowLeft >= 0 && positionViewModel.WindowTop >= 0)
                            {
                                // Use saved position
                                _translationPopup.Left = positionViewModel.WindowLeft;
                                _translationPopup.Top = positionViewModel.WindowTop;
                                _logger.LogInformation("🔍 POSITION PRE-SET: Applied saved position ({Left}, {Top}) before show",
                                    positionViewModel.WindowLeft, positionViewModel.WindowTop);
                            }
                            else
                            {
                                // Center on screen
                                var screenWidth = SystemParameters.PrimaryScreenWidth;
                                var screenHeight = SystemParameters.PrimaryScreenHeight;
                                _translationPopup.Left = (screenWidth - 400) / 2;
                                _translationPopup.Top = (screenHeight - 200) / 2;
                                _logger.LogInformation("🔍 POSITION PRE-SET: Centered before show ({Left}, {Top})",
                                    _translationPopup.Left, _translationPopup.Top);
                            }
                        }

                        // Set translation result via ViewModel with correct property names
                        if (_translationPopup.DataContext is TranslationPopupViewModel translationViewModel)
                        {
                            translationViewModel.SourceText = result.OriginalText ?? "";
                            translationViewModel.TranslatedText = result.TranslatedText ?? "";
                            // Parse SmartRouting với clean logic (remove any confidence text)
                            var routingParts = result.SmartRouting?.Split('→') ?? new[] { "auto", "vi" };
                            translationViewModel.SourceLanguage = routingParts[0]?.Trim() ?? "auto";

                            // Clean target language (remove confidence text if any)
                            var targetPart = routingParts.Length > 1 ? routingParts[1]?.Trim() : "vi";
                            translationViewModel.TargetLanguage = targetPart?.Split('(')[0]?.Trim() ?? "vi";
                            translationViewModel.TranslationEngine = "Google Translate";

                            // Smart routing display (user preference: clean language info only)
                            var smartRoutingDisplay = $"{translationViewModel.SourceLanguage} → {translationViewModel.TargetLanguage}";

                            // Set popup title với clean language info
                            _translationPopup.Title = $"autoTrans - {smartRoutingDisplay}";


                        }
                        else
                        {
                            _logger.LogWarning("⚠️ TranslationPopup DataContext is not TranslationPopupViewModel");
                            _logger.LogWarning("   DataContext type: {Type}", _translationPopup.DataContext?.GetType().Name ?? "NULL");
                        }

                        // REMOVED: Duplicate position setting - now handled before show to avoid jump

                        // Note: Popup focus state sẽ được update qua focus events

                        // Apply proper topmost based on pin state (Fixed pin state sync)
                        if (_translationPopup.DataContext is TranslationPopupViewModel viewModel)
                        {
                            _translationPopup.Topmost = viewModel.IsPinned;
                            _logger.LogInformation("Topmost set based on pin state: {IsPinned}", viewModel.IsPinned);
                        }
                        else
                        {
                            _translationPopup.Topmost = false; // Default unpinned
                            _logger.LogWarning("Could not access ViewModel for pin state, defaulting to unpinned");
                        }

                        // Small delay để UI initialization hoàn tất
                        await Task.Delay(50);

                        // Show popup chỉ khi chưa visible, hoặc restart auto-close timer nếu đang update
                        if (_translationPopup.DataContext is TranslationPopupViewModel showViewModel)
                        {
                            if (!isUpdatingExistingPopup)
                            {
                                showViewModel.ShowPopup(); // This will set IsVisible = true and trigger PropertyChanged
                                _logger.LogInformation("🔍 POPUP: New popup shown");
                            }
                            else
                            {
                                // Restart auto-close timer cho content mới
                                showViewModel.RestartAutoCloseTimer();
                                _logger.LogInformation("🔍 POPUP: Content updated in-place");
                            }
                        }
                        else
                        {
                            if (!isUpdatingExistingPopup)
                            {
                                // Fallback to direct show if ViewModel not available
                                _translationPopup.Show();
                                _translationPopup.Activate();
                                _logger.LogWarning("Fallback to direct popup show - ViewModel not available");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error showing translation popup on UI thread");
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to show translation popup");
            }
        }

        /// <summary>
        /// Show error popup
        /// </summary>
        private async Task ShowErrorPopup(string errorMessage, System.Windows.Point? position = null)
        {
            try
            {
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    try
                    {
                        // TODO: Show error popup
                        _logger.LogError("Error popup: {Error}", errorMessage);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error showing error popup on UI thread");
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to show error popup");
            }
        }

        /// <summary>
        /// Enable/disable auto translation (called from MainWindow)
        /// </summary>
        public void SetAutoTranslationEnabled(bool enabled)
        {
            try
            {
                _isAutoTranslationEnabled = enabled;
                _logger.LogInformation("🔧 Auto-translation setting updated: {Enabled}", enabled);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update auto-translation setting");
            }
        }

        /// <summary>
        /// Wire up popup interaction tracking cho refined clipboard filtering
        /// </summary>
        private void WireUpPopupStateTracking()
        {
            try
            {
                if (_translationPopup?.DataContext is TranslationPopupViewModel viewModel)
                {
                    // Subscribe to popup focus changes
                    viewModel.PopupFocused += (sender, e) =>
                    {
                        _clipboardService.SetPopupFocusState(true, e.CurrentText);
                        _logger.LogTrace("Popup focused - clipboard filtering enabled");
                    };

                    viewModel.PopupUnfocused += (sender, e) =>
                    {
                        _clipboardService.SetPopupFocusState(false, null);
                        _logger.LogTrace("Popup unfocused - clipboard filtering disabled");
                    };

                    // Subscribe to copy button clicks
                    viewModel.CopyButtonClicked += (sender, e) =>
                    {
                        _clipboardService.OnCopyButtonClicked();
                        _logger.LogTrace("Copy button clicked - clipboard filtering enabled");
                    };

                    // Subscribe to text area focus changes
                    viewModel.TextAreaFocusChanged += (sender, e) =>
                    {
                        _clipboardService.SetTextAreaFocusState(e.IsFocused);
                        _logger.LogTrace("Text area focus changed: {IsFocused}", e.IsFocused);
                    };

                    // Subscribe to lock state changes
                    viewModel.LockStateChanged += (sender, e) =>
                    {
                        _clipboardService.SetPopupLockState(e.IsLocked);
                        _logger.LogTrace("Lock state changed: {IsLocked}", e.IsLocked);
                    };

                    // Subscribe to popup closed event
                    viewModel.PopupClosed += (sender, e) =>
                    {
                        _clipboardService.ResetClipboardFilteringState();
                        _logger.LogTrace("Popup closed - clipboard filtering state reset");
                    };

                    // Initialize lock state
                    _clipboardService.SetPopupLockState(viewModel.IsLocked);

                    _logger.LogInformation("✅ Popup interaction tracking wired up successfully");
                }
                else
                {
                    _logger.LogWarning("⚠️ Cannot wire popup state tracking - ViewModel not available");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to wire up popup state tracking");
            }
        }

        /// <summary>
        /// Dispose resources
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed) return;

            try
            {
                _logger.LogWarning("🔥 UIServiceIntegrator.Dispose() CALLED. Disposing all integrated services...");

                // Unsubscribe from events
                if (_clipboardService != null)
                {
                    _clipboardService.TextCopied -= OnTextCopied;
                    _clipboardService.DebugMessage -= OnClipboardDebugMessage;
                }

                // Stop services
                _clipboardService?.StopMonitoringAsync().Wait(1000);
                
                // CRITICAL FIX: Dispose ShortcutService to release the global keyboard hook
                _shortcutService?.Dispose();

                // Dispose popup
                _translationPopup?.Close();
                _translationPopup = null;

                _isDisposed = true;
                _logger.LogInformation("✅ UIServiceIntegrator disposed successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing UIServiceIntegrator");
            }
        }
    }
}
