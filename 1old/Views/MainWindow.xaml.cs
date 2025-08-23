using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using AutoTrans.POC.Services;
using AutoTrans.POC.Utils;

namespace AutoTrans.POC.Views
{
    /// <summary>
    /// Production AutoTrans MainWindow
    /// Intelligent Translation Tool with Smart Language Detection
    /// </summary>
    public partial class MainWindow : Window
    {
        // Simple console allocation
        [DllImport("kernel32.dll")]
        static extern bool AllocConsole();



        // Core services
        private GlobalKeyboardService? _keyboardService;
        private TranslationService? _translationService;
        private ClipboardMonitorService? _clipboardMonitor;
        private Models.AppSettings _appSettings = Models.AppSettings.Instance;
        
        // App state
        private AppMode _currentMode = AppMode.TRANSLATION_MODE;
        private bool _isHookActive = false;
        private bool _isAutoTranslationEnabled = false;
        private bool _rememberPopupPosition = false;
        private bool _isCapturingTranslationShortcut = false;
        private bool _isCapturingReplaceShortcut = false;
        
        // Key tracking
        private HashSet<int> _pressedKeys = new HashSet<int>();
        private HashSet<int> _translationCaptureKeys = new HashSet<int>();
        private HashSet<int> _replaceCaptureKeys = new HashSet<int>();
        private HashSet<int> _translationShortcutKeys = new HashSet<int> { 0xA2, 0xA0, 0x54 }; // Default: RCtrl+LShift+T
        private HashSet<int> _replaceShortcutKeys = new HashSet<int> { 0xA2, 0xA0, 0x52 }; // Default: RCtrl+LShift+R
        
        // Fn key learning
        private int? _learnedFnKey = null;
        private bool _fnKeyLearned = false;
        private bool _isFnKeyLearning = false;

        // QUICK FIX: Prevent event cascade during initialization
        private bool _isLoadingSettings = false;

        // FN KEY FIX: Immediate Fn key detection
        private DateTime _lastCaptureTime = DateTime.MinValue;
        private bool _fnKeyDetectedInCapture = false;
        private DispatcherTimer? _fnKeyTimer = null;
        private HashSet<int> _keysBeforeFn = new HashSet<int>();
        private bool _fnKeyPressedAlone = false;
        private DateTime _fnKeyPressTime = DateTime.MinValue;
        
        // Language settings
        private string _language1 = "en"; // English
        private string _language2 = "vi"; // Vietnamese

        // Popup management - single instance
        private TranslationPopup? _currentPopup = null;
        
        // Supported languages
        private readonly Dictionary<string, string> _supportedLanguages = new Dictionary<string, string>
        {
            ["auto"] = "Tự động nhận diện",
            ["en"] = "Tiếng Anh",
            ["vi"] = "Tiếng Việt",
            ["zh"] = "Tiếng Trung",
            ["ja"] = "Tiếng Nhật",
            ["ko"] = "Tiếng Hàn",
            ["fr"] = "Tiếng Pháp",
            ["de"] = "Tiếng Đức",
            ["es"] = "Tiếng Tây Ban Nha",
            ["it"] = "Tiếng Ý",
            ["pt"] = "Tiếng Bồ Đào Nha",
            ["ru"] = "Tiếng Nga",
            ["ar"] = "Tiếng Ả Rập",
            ["th"] = "Tiếng Thái"
        };

        public MainWindow()
        {
            // Simple console allocation
            AllocConsole();
            Console.Title = "AutoTrans Debug Console";

            // Set flag BEFORE InitializeComponent to prevent XAML events
            _isLoadingSettings = true;

            InitializeComponent();
            LoadSettings();
            InitializeServices();
            InitializeLanguageComboBoxes();
            UpdateModeDisplay();
        }

        /// <summary>
        /// Initialize core services
        /// </summary>
        private void InitializeServices()
        {
            try
            {
                // Initialize keyboard service
                _keyboardService = new GlobalKeyboardService();
                
                // Initialize translation service
                _translationService = new TranslationService();

                // Initialize clipboard monitor
                _clipboardMonitor = new ClipboardMonitorService();

                // Subscribe to events
                _keyboardService.FnKeyDetected += OnFnKeyDetected;
                _keyboardService.KeyPressed += OnKeyPressed;
                _clipboardMonitor.TextCopied += OnTextCopied;


                // Auto-start hook in TRANSLATION_MODE
                StartHook();
            }
            catch (Exception ex)
            {
                // Silent error handling - no status bar
            }
        }

        /// <summary>
        /// Initialize language combo boxes
        /// </summary>
        private void InitializeLanguageComboBoxes()
        {
            // Populate language combo boxes (exclude auto-detect for target languages)
            var languages = _supportedLanguages.Where(kvp => kvp.Key != "auto").ToList();

            Language1ComboBox.ItemsSource = languages;
            Language1ComboBox.DisplayMemberPath = "Value";
            Language1ComboBox.SelectedValuePath = "Key";
            Language1ComboBox.SelectedValue = _language1;

            Language2ComboBox.ItemsSource = languages;
            Language2ComboBox.DisplayMemberPath = "Value";
            Language2ComboBox.SelectedValuePath = "Key";
            Language2ComboBox.SelectedValue = _language2;


        }

        /// <summary>
        /// Start keyboard hook
        /// </summary>
        private void StartHook()
        {
            try
            {
                if (_keyboardService != null && !_isHookActive)
                {
                    bool success = _keyboardService.StartHook();
                    Console.WriteLine($"StartHook result: {success}");
                    if (success)
                    {
                        _isHookActive = true;
                        Console.WriteLine("Hook is now active");
                    }
                    else
                    {
                        Console.WriteLine("Failed to start hook");
                    }
                }
            }
            catch (Exception ex)
            {
                // Silent error handling
            }
        }

        /// <summary>
        /// Handle key presses - unified handler for all modes
        /// </summary>
        private void OnKeyPressed(GlobalKeyboardHook.KeyPressInfo keyInfo)
        {
            Console.WriteLine($"OnKeyPressed: VK={keyInfo.VirtualKeyCode}, IsKeyDown={keyInfo.IsKeyDown}");

            // Track pressed keys
            if (keyInfo.IsKeyDown)
            {
                _pressedKeys.Add(keyInfo.VirtualKeyCode);
            }
            else
            {
                _pressedKeys.Remove(keyInfo.VirtualKeyCode);
            }

            // Handle based on current state
            if (_isFnKeyLearning)
            {
                // Fn key learning mode - only detect Fn key
                return; // Fn detection handled by OnFnKeyDetected
            }
            else if (_isCapturingTranslationShortcut)
            {
                Console.WriteLine("Calling HandleTranslationShortcutCapture");
                HandleTranslationShortcutCapture(keyInfo);
            }
            else if (_isCapturingReplaceShortcut)
            {
                HandleReplaceShortcutCapture(keyInfo);
            }
            else if (keyInfo.IsKeyDown)
            {
                // Normal operation - check for shortcuts
                CheckShortcuts();
            }
        }

        /// <summary>
        /// Handle Fn key detection
        /// </summary>
        private void OnFnKeyDetected(GlobalKeyboardHook.FnKeyInfo fnInfo)
        {
            Dispatcher.Invoke(() =>
            {
                if (_isFnKeyLearning)
                {
                    // Save learned Fn key
                    _learnedFnKey = fnInfo.VirtualKeyCode;
                    _fnKeyLearned = true;
                    _isFnKeyLearning = false;

                    // Save to settings immediately
                    var settings = Models.AppSettings.Instance;
                    settings.FnKeyLearned = _fnKeyLearned;
                    settings.LearnedFnKey = _learnedFnKey ?? 0;
                    settings.Save();

                    LearnFnKeyButton.Content = "Học phím Fn thành công";
                    LearnFnKeyButton.Foreground = System.Windows.Media.Brushes.Black;
                    LearnFnKeyButton.IsEnabled = true;
                }
            });
        }

        /// <summary>
        /// Check for translation and replace shortcuts
        /// </summary>
        private void CheckShortcuts()
        {
            // Check for single Fn key press (if learned)
            if (_fnKeyLearned && _learnedFnKey.HasValue && 
                _pressedKeys.Count == 1 && _pressedKeys.Contains(_learnedFnKey.Value))
            {
                _ = TranslateClipboardAsync();
                return;
            }

            // Check for translation shortcut
            if (IsShortcutPressed(_translationShortcutKeys))
            {
                _ = TranslateClipboardAsync();
                return;
            }

            // Check for replace shortcut
            if (IsShortcutPressed(_replaceShortcutKeys))
            {
                _ = ReplaceSelectedTextAsync();
                return;
            }
        }

        /// <summary>
        /// Check if specific shortcut is pressed
        /// </summary>
        private bool IsShortcutPressed(HashSet<int> shortcutKeys)
        {
            // Must have all keys from shortcut pressed
            foreach (var key in shortcutKeys)
            {
                if (!_pressedKeys.Contains(key))
                    return false;
            }
            
            // Must not have extra keys (to avoid false positives)
            return _pressedKeys.Count == shortcutKeys.Count;
        }

        /// <summary>
        /// Update mode display in status bar
        /// </summary>
        private void UpdateModeDisplay()
        {
            // Mode text removed from UI - no longer needed
        }

        /// <summary>
        /// Translate clipboard text
        /// </summary>
        private async Task TranslateClipboardAsync()
        {
            try
            {
                if (_translationService == null) return;

                var clipboardText = await _translationService.GetClipboardTextAsync();
                
                if (string.IsNullOrWhiteSpace(clipboardText))
                {
                    return;
                }

                // Use smart translation with automatic language detection
                var result = await _translationService.TranslateSmartAsync(clipboardText, _language1, _language2);

                if (result.IsSuccess)
                {
                    ShowTranslationPopup(result.OriginalText, result.TranslatedText, result.SmartRouting);
                }
            }
            catch (Exception ex)
            {
                // Silent error handling
            }
        }

        /// <summary>
        /// Replace selected text with translation
        /// </summary>
        private async Task ReplaceSelectedTextAsync()
        {
            try
            {
                // This will be implemented to replace selected text in other apps
            }
            catch (Exception ex)
            {
                // Silent error handling
            }
        }

        /// <summary>
        /// Determine target language using smart logic (now handled by service)
        /// </summary>
        private string DetermineTargetLanguage(string text)
        {
            // This is now handled by LanguageDetectionService in TranslateSmartAsync
            // Keeping for backward compatibility
            return _language1;
        }

        /// <summary>
        /// Show translation popup with smart routing info - SINGLE INSTANCE MANAGEMENT
        /// </summary>
        private void ShowTranslationPopup(string originalText, string translatedText, string smartRouting = "")
        {
            try
            {
                // POPUP FIX: Close existing popup before showing new one
                if (_currentPopup != null)
                {
                    try
                    {
                        _currentPopup.Close();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Warning: Failed to close existing popup: {ex.Message}");
                    }
                    finally
                    {
                        _currentPopup = null;
                    }
                }

                // Create new popup
                _currentPopup = new TranslationPopup();
                _currentPopup.SetTranslationText(originalText, translatedText);

                // Add smart routing info if available
                if (!string.IsNullOrEmpty(smartRouting))
                {
                    _currentPopup.SetSmartRoutingInfo(smartRouting);
                }

                // Set remember position preference and saved position/width
                var settings = Models.AppSettings.Instance;
                _currentPopup.SetRememberPosition(_rememberPopupPosition, settings.PopupPositionX, settings.PopupPositionY, settings.PopupWidth);

                // Subscribe to position and width changed events (like 1old)
                _currentPopup.PositionChanged += OnPopupPositionChanged;
                _currentPopup.WidthChanged += OnPopupWidthChanged;

                // Subscribe to popup closed event to clear reference
                _currentPopup.Closed += (sender, e) =>
                {
                    _currentPopup = null;
                };

                // Show popup with configurable timeout
                _currentPopup.ShowWithTimer(_appSettings.PopupAutoCloseSeconds);
            }
            catch (Exception ex)
            {
                _currentPopup = null;
            }
        }

        /// <summary>
        /// Handle popup position changed event
        /// </summary>
        private void OnPopupPositionChanged(double left, double top)
        {
            if (_rememberPopupPosition)
            {
                var settings = Models.AppSettings.Instance;
                settings.PopupPositionX = left;
                settings.PopupPositionY = top;
                settings.Save();
            }
        }

        /// <summary>
        /// Handle popup width changed event (1old approach)
        /// </summary>
        private void OnPopupWidthChanged(double width)
        {
            if (_rememberPopupPosition)
            {
                var settings = Models.AppSettings.Instance;
                settings.PopupWidth = width;
                settings.Save();
            }
        }

        /// <summary>
        /// Handle popup auto-close setting changed
        /// </summary>
        private void PopupAutoClose_Changed(object sender, RoutedEventArgs e)
        {
            // Skip during settings load
            if (_isLoadingSettings)
                return;

            try
            {
                string text = PopupAutoCloseTextBox.Text.Trim();

                if (int.TryParse(text, out int seconds) && seconds >= 0 && seconds <= 600)
                {
                    var settings = Models.AppSettings.Instance;
                    settings.PopupAutoCloseSeconds = seconds;
                    settings.Save();
                }
                else
                {
                    // Invalid input - reset to current setting
                    PopupAutoCloseTextBox.Text = _appSettings.PopupAutoCloseSeconds.ToString();
                }
            }
            catch (Exception ex)
            {
                // Silent error handling
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            // Save settings before closing
            SaveSettings();

            // Cleanup
            if (_keyboardService != null)
            {
                _keyboardService.StopHook();
                _keyboardService.Dispose();
            }

            if (_translationService != null)
            {
                _translationService.Dispose();
            }

            if (_clipboardMonitor != null)
            {
                _clipboardMonitor.StopMonitoring();
                _clipboardMonitor.Dispose();
            }

            // POPUP FIX: Close any open popup
            if (_currentPopup != null)
            {
                try
                {
                    _currentPopup.Close();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Warning: Failed to close popup during shutdown: {ex.Message}");
                }
                finally
                {
                    _currentPopup = null;
                }
            }

            base.OnClosed(e);
        }

        #region Event Handlers

        /// <summary>
        /// Auto translation checkbox changed
        /// </summary>
        private void AutoTranslation_Changed(object sender, RoutedEventArgs e)
        {
            // Skip during settings load
            if (_isLoadingSettings)
                return;

            _isAutoTranslationEnabled = AutoTranslationCheckBox.IsChecked == true;
            UpdateModeDisplay();

            // Update settings and save immediately
            var settings = Models.AppSettings.Instance;
            settings.IsAutoTranslationEnabled = _isAutoTranslationEnabled;
            settings.Save();

            if (_isAutoTranslationEnabled)
            {
                // Start clipboard monitoring
                if (_clipboardMonitor != null && !_clipboardMonitor.IsMonitoring)
                {
                    _clipboardMonitor.StartMonitoring(this);
                }
            }
            else
            {
                // Stop clipboard monitoring
                if (_clipboardMonitor != null && _clipboardMonitor.IsMonitoring)
                {
                    _clipboardMonitor.StopMonitoring();
                }
            }
        }

        /// <summary>
        /// Remember position checkbox changed
        /// </summary>
        private void RememberPosition_Changed(object sender, RoutedEventArgs e)
        {
            // Skip during settings load
            if (_isLoadingSettings)
                return;

            _rememberPopupPosition = RememberPositionCheckBox.IsChecked == true;

            // Update settings
            var settings = Models.AppSettings.Instance;
            settings.RememberPopupPosition = _rememberPopupPosition;

            // If remember position is disabled, reset saved position to center
            if (!_rememberPopupPosition)
            {
                settings.PopupPositionX = -1;
                settings.PopupPositionY = -1;
            }

            // Save settings immediately
            settings.Save();
        }

        /// <summary>
        /// Load settings from file
        /// </summary>
        private void LoadSettings()
        {
            _appSettings = Models.AppSettings.Instance;

            var settings = Models.AppSettings.Instance;

            // Apply loaded settings to UI (events will be ignored due to flag)
            AutoTranslationCheckBox.IsChecked = settings.IsAutoTranslationEnabled;
            RememberPositionCheckBox.IsChecked = settings.RememberPopupPosition;
            TranslationShortcutTextBox.Text = settings.TranslationShortcut;
            ReplaceShortcutTextBox.Text = settings.ReplaceShortcut;

            // Apply to variables
            _isAutoTranslationEnabled = settings.IsAutoTranslationEnabled;
            _rememberPopupPosition = settings.RememberPopupPosition;
            _fnKeyLearned = settings.FnKeyLearned;
            _learnedFnKey = settings.LearnedFnKey;
            _language1 = settings.Language1;
            _language2 = settings.Language2;

            // Apply popup auto-close setting to UI
            PopupAutoCloseTextBox.Text = settings.PopupAutoCloseSeconds.ToString();

            // Re-enable events after UI initialization
            _isLoadingSettings = false;

            // Update Fn button if learned
            if (_fnKeyLearned)
            {
                LearnFnKeyButton.Content = "Học phím Fn thành công";
                LearnFnKeyButton.Foreground = System.Windows.Media.Brushes.Black;
            }

            // Parse and update shortcut keys from loaded settings
            UpdateShortcutKeysFromText();

            // Auto-start clipboard monitoring if auto translation is enabled
            if (_isAutoTranslationEnabled && _clipboardMonitor != null && !_clipboardMonitor.IsMonitoring)
            {
                _clipboardMonitor.StartMonitoring(this);
            }
        }

        /// <summary>
        /// Save settings to file
        /// </summary>
        private void SaveSettings()
        {
            var settings = Models.AppSettings.Instance;

            // Update settings from current state
            settings.IsAutoTranslationEnabled = _isAutoTranslationEnabled;
            settings.RememberPopupPosition = _rememberPopupPosition;
            settings.Language1 = Language1ComboBox.SelectedValue?.ToString() ?? "en";
            settings.Language2 = Language2ComboBox.SelectedValue?.ToString() ?? "vi";
            settings.TranslationShortcut = TranslationShortcutTextBox.Text;
            settings.ReplaceShortcut = ReplaceShortcutTextBox.Text;
            settings.FnKeyLearned = _fnKeyLearned;
            settings.LearnedFnKey = _learnedFnKey ?? 0;

            // ✅ Popup pin/lock settings are preserved automatically (singleton)

            settings.Save();
        }

        /// <summary>
        /// Update shortcut keys from current text in TextBoxes
        /// </summary>
        private void UpdateShortcutKeysFromText()
        {
            // Parse translation shortcut
            var translationKeys = ParseShortcutText(TranslationShortcutTextBox.Text);
            if (translationKeys.Count > 0)
            {
                _translationShortcutKeys.Clear();
                _translationShortcutKeys.UnionWith(translationKeys);

            }

            // Parse replace shortcut
            var replaceKeys = ParseShortcutText(ReplaceShortcutTextBox.Text);
            if (replaceKeys.Count > 0)
            {
                _replaceShortcutKeys.Clear();
                _replaceShortcutKeys.UnionWith(replaceKeys);

            }
        }

        /// <summary>
        /// Parse shortcut text to VK codes
        /// </summary>
        private HashSet<int> ParseShortcutText(string shortcutText)
        {
            var keys = new HashSet<int>();
            if (string.IsNullOrEmpty(shortcutText)) return keys;

            var parts = shortcutText.Split('+');
            foreach (var part in parts)
            {
                var trimmed = part.Trim();
                switch (trimmed.ToLower())
                {
                    case "ctrl": keys.Add(0xA2); break; // Right Ctrl
                    case "shift": keys.Add(0xA0); break; // Left Shift
                    case "alt": keys.Add(0xA4); break; // Left Alt
                    case "fn":
                        if (_learnedFnKey.HasValue) keys.Add(_learnedFnKey.Value);
                        break;
                    default:
                        // Try to parse single character
                        if (trimmed.Length == 1)
                        {
                            var vk = char.ToUpper(trimmed[0]);
                            if (vk >= 'A' && vk <= 'Z')
                            {
                                keys.Add(vk);
                            }
                        }
                        break;
                }
            }
            return keys;
        }

        /// <summary>
        /// Language selection changed
        /// </summary>
        private void Language_Changed(object sender, SelectionChangedEventArgs e)
        {
            // Skip during settings load
            if (_isLoadingSettings)
                return;

            if (Language1ComboBox.SelectedValue != null)
                _language1 = Language1ComboBox.SelectedValue.ToString() ?? "en";

            if (Language2ComboBox.SelectedValue != null)
                _language2 = Language2ComboBox.SelectedValue.ToString() ?? "vi";

            // Update settings and save immediately
            var settings = Models.AppSettings.Instance;
            settings.Language1 = _language1;
            settings.Language2 = _language2;
            settings.Save();

            UpdateModeDisplay();
        }

        // Translation shortcut GotFocus removed - now using MouseDown

        private void TranslationShortcut_LostFocus(object sender, RoutedEventArgs e)
        {
            Console.WriteLine("TranslationShortcut_LostFocus called");
            if (_isCapturingTranslationShortcut)
            {
                Console.WriteLine("Stopping capture due to lost focus");
                StopTranslationShortcutCapture();
            }
            else
            {
                Console.WriteLine("Not capturing - LostFocus ignored");
            }
        }

        // Replace shortcut GotFocus removed - now using MouseDown

        private void ReplaceShortcut_LostFocus(object sender, RoutedEventArgs e)
        {
            Console.WriteLine("ReplaceShortcut_LostFocus called");
            if (_isCapturingReplaceShortcut)
            {
                Console.WriteLine("Stopping capture due to lost focus");
                StopReplaceShortcutCapture();
            }
            else
            {
                Console.WriteLine("Not capturing - LostFocus ignored");
            }
        }

        /// <summary>
        /// Translation shortcut textbox mouse down - start capture
        /// </summary>
        private void TranslationShortcut_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Console.WriteLine("TranslationShortcut_MouseDown called");
            if (!_isCapturingTranslationShortcut)
            {
                TranslationShortcutTextBox.Focus();
                StartTranslationShortcutCapture();
            }
            else
            {
                Console.WriteLine("Already capturing - ignored");
            }
        }

        /// <summary>
        /// Replace shortcut textbox mouse down - start capture
        /// </summary>
        private void ReplaceShortcut_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!_isCapturingReplaceShortcut)
            {
                ReplaceShortcutTextBox.Focus();
                StartReplaceShortcutCapture();
            }
        }

        /// <summary>
        /// Window preview mouse down - handle click anywhere to lose focus
        /// </summary>
        private void Window_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            Console.WriteLine("Window_PreviewMouseDown called");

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
                    Console.WriteLine("Stopping translation capture due to click outside");
                    StopTranslationShortcutCapture();
                }
                else if (_isCapturingReplaceShortcut)
                {
                    Console.WriteLine("Stopping replace capture due to click outside");
                    StopReplaceShortcutCapture();
                }
            }
        }

        /// <summary>
        /// Learn Fn key button
        /// </summary>
        private void LearnFnKey_Click(object sender, RoutedEventArgs e)
        {
            if (!_isFnKeyLearning)
            {
                // Reset to initial state if already learned
                if (_fnKeyLearned)
                {
                    _fnKeyLearned = false;
                    _learnedFnKey = 0;

                    // Save to settings immediately
                    var settings = Models.AppSettings.Instance;
                    settings.FnKeyLearned = _fnKeyLearned;
                    settings.LearnedFnKey = 0;
                    settings.Save();
                    Console.WriteLine("[FN_KEY] Reset Fn key learning, settings saved");

                    LearnFnKeyButton.Content = "Học phím Fn";
                    LearnFnKeyButton.Foreground = System.Windows.Media.Brushes.Black;
                }

                StartFnKeyLearning();
            }
        }

        /// <summary>
        /// Handle text copied to clipboard (auto translation)
        /// </summary>
        private void OnTextCopied(string copiedText)
        {
            // Only process if auto translation is enabled
            if (!_isAutoTranslationEnabled)
                return;

            Dispatcher.Invoke(async () =>
            {
                try
                {
                    // Use smart translation
                    var result = await _translationService.TranslateSmartAsync(copiedText, _language1, _language2);

                    if (result.IsSuccess)
                    {
                        ShowTranslationPopup(result.OriginalText, result.TranslatedText, result.SmartRouting);
                    }
                }
                catch (Exception ex)
                {
                    // Silent error handling for production
                }
            });
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Start translation shortcut capture
        /// </summary>
        private void StartTranslationShortcutCapture()
        {
            _isCapturingTranslationShortcut = true;
            _translationCaptureKeys.Clear();
            _lastCaptureTime = DateTime.MinValue;

            TranslationShortcutTextBox.Text = "Nhấn phím...";
            TranslationShortcutTextBox.Foreground = System.Windows.Media.Brushes.Gray;

            // Debug
            Console.WriteLine("Started translation shortcut capture");
        }

        /// <summary>
        /// Stop translation shortcut capture and save if valid
        /// </summary>
        private void StopTranslationShortcutCapture()
        {
            Console.WriteLine("StopTranslationShortcutCapture called");
            _isCapturingTranslationShortcut = false;

            // Auto-save if we have captured keys
            if (_translationCaptureKeys.Count > 0)
            {
                var shortcutText = GetKeyNames(_translationCaptureKeys).Count > 0 ?
                    string.Join("+", GetKeyNames(_translationCaptureKeys)) : "Ctrl+Shift+T";
                TranslationShortcutTextBox.Text = shortcutText;
                TranslationShortcutTextBox.Foreground = System.Windows.Media.Brushes.Black;

                // UPDATE SHORTCUT KEYS - This is the fix!
                _translationShortcutKeys.Clear();
                _translationShortcutKeys.UnionWith(_translationCaptureKeys);

                // Save to settings immediately
                var settings = Models.AppSettings.Instance;
                settings.TranslationShortcut = shortcutText;
                settings.Save();

                Console.WriteLine($"Saved shortcut: {shortcutText}");
                Console.WriteLine($"Updated _translationShortcutKeys: [{string.Join(", ", _translationShortcutKeys)}]");
                Console.WriteLine("[SHORTCUT] Translation shortcut saved to settings");
            }
            else
            {
                TranslationShortcutTextBox.Text = "Ctrl+Shift+T"; // Default
                TranslationShortcutTextBox.Foreground = System.Windows.Media.Brushes.Black;

                // Reset to default shortcut keys
                _translationShortcutKeys.Clear();
                _translationShortcutKeys.UnionWith(new int[] { 0xA2, 0xA0, 0x54 }); // RCtrl+LShift+T

                // Save to settings immediately
                var settings = Models.AppSettings.Instance;
                settings.TranslationShortcut = "Ctrl+Shift+T";
                settings.Save();

                Console.WriteLine("No keys captured, using default");
                Console.WriteLine("[SHORTCUT] Default translation shortcut saved to settings");
            }

            _translationCaptureKeys.Clear();
            Console.WriteLine("Capture stopped, background reset to gray");
        }

        /// <summary>
        /// Start replace shortcut capture
        /// </summary>
        private void StartReplaceShortcutCapture()
        {
            _isCapturingReplaceShortcut = true;
            _replaceCaptureKeys.Clear();

            // FN KEY ADVANCED FIX: Reset all capture state
            _fnKeyDetectedInCapture = false;
            _lastCaptureTime = DateTime.MinValue;
            _keysBeforeFn.Clear();
            _fnKeyTimer?.Stop();
            _fnKeyTimer = null;

            ReplaceShortcutTextBox.Text = "Nhấn phím...";
            ReplaceShortcutTextBox.Foreground = System.Windows.Media.Brushes.Gray;
        }

        /// <summary>
        /// Stop replace shortcut capture and save if valid
        /// </summary>
        private void StopReplaceShortcutCapture()
        {
            _isCapturingReplaceShortcut = false;

            // Auto-save if we have captured keys
            if (_replaceCaptureKeys.Count > 0)
            {
                var shortcutText = GetKeyNames(_replaceCaptureKeys).Count > 0 ?
                    string.Join("+", GetKeyNames(_replaceCaptureKeys)) : "Ctrl+Shift+R";
                ReplaceShortcutTextBox.Text = shortcutText;
                ReplaceShortcutTextBox.Foreground = System.Windows.Media.Brushes.Black;

                // UPDATE SHORTCUT KEYS - This is the fix!
                _replaceShortcutKeys.Clear();
                _replaceShortcutKeys.UnionWith(_replaceCaptureKeys);

                // Save to settings immediately
                var settings = Models.AppSettings.Instance;
                settings.ReplaceShortcut = shortcutText;
                settings.Save();

                Console.WriteLine($"Saved replace shortcut: {shortcutText}");
                Console.WriteLine($"Updated _replaceShortcutKeys: [{string.Join(", ", _replaceShortcutKeys)}]");
                Console.WriteLine("[SHORTCUT] Replace shortcut saved to settings");
            }
            else
            {
                ReplaceShortcutTextBox.Text = "Ctrl+Shift+R"; // Default
                ReplaceShortcutTextBox.Foreground = System.Windows.Media.Brushes.Black;

                // Reset to default shortcut keys
                _replaceShortcutKeys.Clear();
                _replaceShortcutKeys.UnionWith(new int[] { 0xA2, 0xA0, 0x52 }); // RCtrl+LShift+R

                // Save to settings immediately
                var settings = Models.AppSettings.Instance;
                settings.ReplaceShortcut = "Ctrl+Shift+R";
                settings.Save();
                Console.WriteLine("[SHORTCUT] Default replace shortcut saved to settings");
            }

            _replaceCaptureKeys.Clear();
        }

        /// <summary>
        /// Start Fn key learning
        /// </summary>
        private void StartFnKeyLearning()
        {
            _isFnKeyLearning = true;
            _currentMode = AppMode.LEARNING_MODE;

            LearnFnKeyButton.Content = "Hãy nhấn phím Fn...";
            LearnFnKeyButton.Foreground = System.Windows.Media.Brushes.Gray;
            LearnFnKeyButton.IsEnabled = false;
        }

        /// <summary>
        /// Handle translation shortcut capture - SIMPLIFIED FN VK CODE FIX
        /// </summary>
        private void HandleTranslationShortcutCapture(GlobalKeyboardHook.KeyPressInfo keyInfo)
        {
            if (keyInfo.IsKeyDown)
            {
                // DEBUG: Log VK codes to understand what's being captured
                Console.WriteLine($"Captured VK: {keyInfo.VirtualKeyCode} (Learned Fn: {_learnedFnKey})");

                // SIMPLIFIED: Just capture all keys, let GetKeyNames handle Fn display logic
                _translationCaptureKeys.Add(keyInfo.VirtualKeyCode);
                _lastCaptureTime = DateTime.Now;

                // Update display - GetKeyNames will handle Fn key specially
                UpdateTranslationShortcutDisplay();
            }
            else
            {
                // Key released - finalize after short delay
                if (_translationCaptureKeys.Count >= 1)
                {
                    var timeSinceLastCapture = (DateTime.Now - _lastCaptureTime).TotalMilliseconds;
                    if (timeSinceLastCapture > 200)
                    {
                        FinalizeTranslationShortcutCapture();
                    }
                }
            }
        }

        /// <summary>
        /// Handle replace shortcut capture - SIMPLIFIED FN VK CODE FIX
        /// </summary>
        private void HandleReplaceShortcutCapture(GlobalKeyboardHook.KeyPressInfo keyInfo)
        {
            if (keyInfo.IsKeyDown)
            {
                // SIMPLIFIED: Just capture all keys, let GetKeyNames handle Fn display logic
                _replaceCaptureKeys.Add(keyInfo.VirtualKeyCode);
                _lastCaptureTime = DateTime.Now;

                // Update display - GetKeyNames will handle Fn key specially
                UpdateReplaceShortcutDisplay();
            }
            else
            {
                // Key released - finalize after short delay
                if (_replaceCaptureKeys.Count >= 1)
                {
                    var timeSinceLastCapture = (DateTime.Now - _lastCaptureTime).TotalMilliseconds;
                    if (timeSinceLastCapture > 200)
                    {
                        FinalizeReplaceShortcutCapture();
                    }
                }
            }
        }

        /// <summary>
        /// Update translation shortcut display
        /// </summary>
        private void UpdateTranslationShortcutDisplay()
        {
            var keyNames = GetKeyNames(_translationCaptureKeys);
            TranslationShortcutTextBox.Text = string.Join("+", keyNames);
        }

        /// <summary>
        /// Update replace shortcut display
        /// </summary>
        private void UpdateReplaceShortcutDisplay()
        {
            var keyNames = GetKeyNames(_replaceCaptureKeys);
            ReplaceShortcutTextBox.Text = string.Join("+", keyNames);
        }

        /// <summary>
        /// Get human-readable key names - FN VK CODE ISOLATION FIX
        /// </summary>
        private List<string> GetKeyNames(HashSet<int> keys)
        {
            var keyNames = new List<string>();

            // DEBUG: Log what keys we're processing
            System.Diagnostics.Debug.WriteLine($"GetKeyNames processing: [{string.Join(", ", keys)}]");
            System.Diagnostics.Debug.WriteLine($"Learned Fn VK: {_learnedFnKey}, Fn Learned: {_fnKeyLearned}");

            // FN VK CODE ISOLATION: If learned Fn key VK is present, ONLY show "Fn"
            if (_fnKeyLearned && _learnedFnKey.HasValue && keys.Contains(_learnedFnKey.Value))
            {
                // ISOLATION: When Fn VK code is detected, ignore ALL other keys
                // This prevents system artifacts from appearing in the display
                System.Diagnostics.Debug.WriteLine($"FN VK CODE DETECTED: {_learnedFnKey.Value} - showing only 'Fn'");
                keyNames.Add("Fn");
                return keyNames;
            }

            // Normal key processing (no Fn key VK code involved)
            // Add modifiers
            if (keys.Contains(0x11) || keys.Contains(0xA2) || keys.Contains(0xA3))
                keyNames.Add("Ctrl");
            if (keys.Contains(0x10) || keys.Contains(0xA0) || keys.Contains(0xA1))
                keyNames.Add("Shift");
            if (keys.Contains(0x12) || keys.Contains(0xA4) || keys.Contains(0xA5))
                keyNames.Add("Alt");
            if (keys.Contains(0x5B) || keys.Contains(0x5C))
                keyNames.Add("Win");

            // Add regular keys
            foreach (var key in keys)
            {
                // Skip modifier keys (already processed above)
                if (IsModifierKey(key))
                    continue;

                if (key >= 0x41 && key <= 0x5A) // A-Z
                    keyNames.Add(((char)key).ToString());
                else if (key >= 0x30 && key <= 0x39) // 0-9
                    keyNames.Add(((char)key).ToString());
                else if (key >= 0x70 && key <= 0x87) // F1-F24
                    keyNames.Add($"F{key - 0x6F}");
            }

            return keyNames;
        }

        /// <summary>
        /// Check if key is a system-generated key that appears with Fn
        /// </summary>
        private bool IsSystemGeneratedKey(int virtualKeyCode)
        {
            // Common system keys that get triggered with Fn key
            return virtualKeyCode switch
            {
                0x11 or 0xA2 or 0xA3 => true, // Ctrl keys
                0x10 or 0xA0 or 0xA1 => true, // Shift keys
                0x12 or 0xA4 or 0xA5 => true, // Alt keys
                0x5B or 0x5C => true,         // Win keys
                0x14 => true,                 // Caps Lock
                0x90 => true,                 // Num Lock
                0x91 => true,                 // Scroll Lock
                0x2C => true,                 // Print Screen
                0x13 => true,                 // Pause
                0x21 or 0x22 => true,         // Page Up/Down
                0x23 or 0x24 => true,         // End/Home
                0x25 or 0x26 or 0x27 or 0x28 => true, // Arrow keys
                0x2D or 0x2E => true,         // Insert/Delete
                _ => false
            };
        }

        /// <summary>
        /// Check if key is a modifier key
        /// </summary>
        private bool IsModifierKey(int virtualKeyCode)
        {
            return virtualKeyCode switch
            {
                0x11 or 0xA2 or 0xA3 => true, // Ctrl
                0x10 or 0xA0 or 0xA1 => true, // Shift
                0x12 or 0xA4 or 0xA5 => true, // Alt
                0x5B or 0x5C => true,         // Win
                _ => false
            };
        }

        /// <summary>
        /// Check if key is an intentional key that user might press with Fn
        /// </summary>
        private bool IsIntentionalKey(int virtualKeyCode)
        {
            return virtualKeyCode switch
            {
                // Letters A-Z
                >= 0x41 and <= 0x5A => true,
                // Numbers 0-9
                >= 0x30 and <= 0x39 => true,
                // Function keys F1-F24
                >= 0x70 and <= 0x87 => true,
                // Common intentional keys
                0x20 => true, // Space
                0x0D => true, // Enter
                0x1B => true, // Escape
                0x09 => true, // Tab
                0x08 => true, // Backspace
                // Arrow keys (might be intentional)
                0x25 or 0x26 or 0x27 or 0x28 => true,
                // Modifier keys (intentional combinations)
                0x11 or 0xA2 or 0xA3 => true, // Ctrl
                0x10 or 0xA0 or 0xA1 => true, // Shift
                0x12 or 0xA4 or 0xA5 => true, // Alt
                _ => false
            };
        }

        /// <summary>
        /// Check if key is DEFINITELY intentional (very strict filter for Fn combinations)
        /// </summary>
        private bool IsDefinitelyIntentionalKey(int virtualKeyCode)
        {
            return virtualKeyCode switch
            {
                // Only letters and numbers - most likely intentional
                >= 0x41 and <= 0x5A => true, // A-Z
                >= 0x30 and <= 0x39 => true, // 0-9
                // Function keys - very likely intentional with Fn
                >= 0x70 and <= 0x87 => true, // F1-F24
                // Exclude everything else to avoid system artifacts
                _ => false
            };
        }

        /// <summary>
        /// Finalize translation shortcut capture
        /// </summary>
        private void FinalizeTranslationShortcutCapture()
        {
            if (_translationCaptureKeys.Count >= 1)
            {
                _translationShortcutKeys.Clear();
                _translationShortcutKeys.UnionWith(_translationCaptureKeys);

                StopTranslationShortcutCapture();
            }
        }

        /// <summary>
        /// Finalize replace shortcut capture
        /// </summary>
        private void FinalizeReplaceShortcutCapture()
        {
            if (_replaceCaptureKeys.Count >= 1)
            {
                _replaceShortcutKeys.Clear();
                _replaceShortcutKeys.UnionWith(_replaceCaptureKeys);

                StopReplaceShortcutCapture();
            }
        }

        #endregion
    }

    /// <summary>
    /// App modes for keyboard hook behavior
    /// </summary>
    public enum AppMode
    {
        TRANSLATION_MODE,  // Default: translation shortcuts active
        LEARNING_MODE      // Fn key learning mode
    }
}
