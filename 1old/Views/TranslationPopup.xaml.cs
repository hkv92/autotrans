using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Runtime.InteropServices;

namespace AutoTrans.POC.Views
{
    /// <summary>
    /// Translation Popup Window - Professional Complete (Phase 1: UI Foundation)
    /// Tái tạo hoàn toàn popup cũ với custom title bar, theme sync, và advanced features
    /// </summary>
    public partial class TranslationPopup : Window
    {
        #region Windows API for Rounded Corners
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;
        #endregion

        #region Private Fields
        private string _translatedText = string.Empty;
        private bool _rememberPosition = false;
        private double _savedLeft = -1;
        private double _savedTop = -1;
        private double _savedWidth = 400; // Default width like 1old

        // Theme system
        private bool _isDarkMode = false;

        // Settings reference for pin/lock persistence (Phase 2)
        private Models.AppSettings? _appSettings;

        // Pin functionality
        private bool _isPinned = false;

        // Lock functionality
        private bool _isTextSelectionLocked = true; // Default locked like 1old

        // Timer for position debouncing (like 1old)
        private System.Windows.Threading.DispatcherTimer _locationTimer;

        // Resize functionality like 1old
        private bool _isResizing = false;
        private double _resizeStartX = 0;
        private double _resizeStartWidth = 0;
        private const double RESIZE_MARGIN = 8; // 8px margin like 1old
        #endregion

        public TranslationPopup()
        {
            InitializeComponent();

            // Phase 1: Apply Windows rounded corners
            Loaded += (s, e) => ApplyRoundedCorners();

            // Phase 1: Setup theme system
            ApplyTheme();

            // Phase 1: Setup hover effects for title bar buttons
            SetupTitleBarHoverEffects();

            // Phase 2: Setup title bar drag (always enabled)
            SetupTitleBarDrag();

            // Phase 2: Load AppSettings and persistent states
            LoadAppSettings();
            LoadPinState();
            LoadLockState();

            // Apply initial lock state (affects drag behavior)
            ApplyTextSelectionMode();

            // SIMPLIFIED APPROACH: Use LocationChanged like Qt moveEvent
            LocationChanged += OnLocationChanged;

            // Add resize functionality like 1old
            MouseLeftButtonDown += OnMouseDown;
            MouseLeftButtonUp += OnMouseUp;
            MouseMove += OnMouseMove;
            SizeChanged += OnSizeChanged;

            // ALTERNATIVE: Use WPF built-in resize and track width changes
            Loaded += OnLoaded;

            // Set size constraints like 1old
            MinWidth = 100;
            MaxWidth = 1200;
            MinHeight = 20;
            MaxHeight = 600; // Reduced for better UX

            // Enable word wrap like 1old (TextBlock already has TextWrapping in XAML)
            // ScrollViewer is already configured in XAML

            Console.WriteLine("[POPUP_INIT] Phase 1: Professional Complete UI with custom title bar");
            Console.WriteLine("[POPUP_INIT] Size constraints: W(100-1200), H(20-600)");
            Console.WriteLine($"[POPUP_INIT] Initial size: W={Width}, H={Height}");

            // Debug: Show final loaded states
            Console.WriteLine($"[POPUP_INIT] ✅ Final states - Pin: {(_isPinned ? "PINNED" : "UNPINNED")}, Lock: {(_isTextSelectionLocked ? "LOCKED" : "UNLOCKED")}");
        }

        /// <summary>
        /// Set translation text to display (ULTRA-SIMPLIFIED)
        /// </summary>
        public void SetTranslationText(string originalText, string translatedText)
        {
            _translatedText = translatedText;
            TranslationText.Text = translatedText;

            Console.WriteLine($"[SET_TEXT] Text length: {translatedText.Length} chars");
            Console.WriteLine($"[SET_TEXT] SizeToContent=Height will auto-adjust window size");

            // WPF SizeToContent handles height automatically - minimal intervention needed
            Dispatcher.BeginInvoke(new Action(() => {
                AdjustHeightToContent();
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        /// <summary>
        /// Set smart routing information
        /// </summary>
        public void SetSmartRoutingInfo(string smartRouting)
        {
            // Add smart routing info to title or create a small info text
            if (!string.IsNullOrEmpty(smartRouting))
            {
                this.Title = $"AutoTrans - {smartRouting}";
            }
        }

        /// <summary>
        /// ULTRA-SIMPLIFIED: Let WPF SizeToContent handle everything
        /// </summary>
        private void AdjustHeightToContent()
        {
            try
            {
                Console.WriteLine($"[AUTO_HEIGHT] Text length: {_translatedText.Length} chars");
                Console.WriteLine($"[AUTO_HEIGHT] SizeToContent=Height will auto-expand up to MaxHeight={MaxHeight}");

                // WPF SizeToContent="Height" automatically adjusts height to content
                // Border MaxHeight="750" ensures scroll appears when needed
                // No manual calculation needed!

                // Just ensure constraints are applied
                if (Height > MaxHeight)
                {
                    Height = MaxHeight;
                    Console.WriteLine($"[AUTO_HEIGHT] ✅ Clamped to MaxHeight - ScrollViewer will show scroll");
                }
                else
                {
                    Console.WriteLine($"[AUTO_HEIGHT] ✅ Auto-sized to content - No scroll needed");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AUTO_HEIGHT] ❌ Error: {ex.Message}");
            }
        }

        // REMOVED: Complex test methods - keeping it simple

        /// <summary>
        /// Set remember position preference and saved position/width (1old approach)
        /// </summary>
        public void SetRememberPosition(bool remember, double savedLeft = -1, double savedTop = -1, double savedWidth = 400)
        {
            _rememberPosition = remember;
            _savedLeft = savedLeft;
            _savedTop = savedTop;
            _savedWidth = savedWidth;
            Console.WriteLine($"[POPUP_SETUP] SetRememberPosition: remember={remember}, savedLeft={savedLeft}, savedTop={savedTop}, savedWidth={savedWidth}");
            Console.WriteLine($"[POPUP_SETUP] Resize events will be {(remember ? "ACTIVE" : "INACTIVE")}");
        }

        /// <summary>
        /// Position popup based on remember position setting
        /// </summary>
        public void PositionPopup()
        {
            try
            {
                Console.WriteLine($"[POPUP_POSITION] Remember position: {_rememberPosition}");
                Console.WriteLine($"[POPUP_POSITION] Saved position: Left={_savedLeft}, Top={_savedTop}, Width={_savedWidth}");

                // Restore width first (like 1old)
                if (_rememberPosition && _savedWidth > 0)
                {
                    double newWidth = Math.Max(MinWidth, Math.Min(_savedWidth, MaxWidth));
                    Width = newWidth;
                    Console.WriteLine($"[POPUP_POSITION] ✅ Restored width: {_savedWidth} → {Width}");
                }
                else
                {
                    Console.WriteLine($"[POPUP_POSITION] ❌ Width not restored: remember={_rememberPosition}, savedWidth={_savedWidth}");
                }

                if (_rememberPosition && _savedLeft >= 0 && _savedTop >= 0)
                {
                    // Use saved position
                    Left = _savedLeft;
                    Top = _savedTop;
                    Console.WriteLine($"[POPUP_POSITION] ✅ Using saved location: Left={Left}, Top={Top}");
                }
                else
                {
                    // Center screen positioning
                    var screenWidth = SystemParameters.PrimaryScreenWidth;
                    var screenHeight = SystemParameters.PrimaryScreenHeight;

                    Left = (screenWidth - Width) / 2;
                    Top = (screenHeight - Height) / 2;
                    Console.WriteLine($"[POPUP_POSITION] ⭕ Using center position: Left={Left}, Top={Top}");
                    Console.WriteLine($"[POPUP_POSITION] Reason: remember={_rememberPosition}, savedLeft={_savedLeft}, savedTop={_savedTop}");
                }

                // Auto-adjust height based on content (like 1old)
                AdjustHeightToContent();

                Console.WriteLine($"[POPUP_POSITION] Final size after positioning: W={Width}, H={Height}");
            }
            catch
            {
                // Fallback to center screen
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
                Console.WriteLine("Fallback to WindowStartupLocation.CenterScreen");
            }
        }

        /// <summary>
        /// Handle location changed - equivalent to Qt moveEvent (1old approach)
        /// </summary>
        private void OnLocationChanged(object sender, EventArgs e)
        {
            if (!_rememberPosition) return;

            Console.WriteLine($"[LOCATION_CHANGED] Position changed to: Left={Left}, Top={Top}");

            // Simple debounce like 1old - save after position stabilizes
            if (_locationTimer != null)
            {
                _locationTimer.Stop();
            }

            _locationTimer = new System.Windows.Threading.DispatcherTimer();
            _locationTimer.Interval = TimeSpan.FromMilliseconds(300); // 300ms debounce
            _locationTimer.Tick += (s, args) =>
            {
                _locationTimer.Stop();

                Console.WriteLine($"[LOCATION_CHANGED] ✅ Position stabilized - SAVING (1old style)");
                Console.WriteLine($"[LOCATION_CHANGED] Final position: Left={Left}, Top={Top}");

                // DIRECT SAVE like 1old: settings->setValue() + sync()
                PositionChanged?.Invoke(Left, Top);

                Console.WriteLine($"[LOCATION_CHANGED] ✅ Position saved successfully");
            };
            _locationTimer.Start();
        }



        // REMOVED: All complex Preview and regular event handlers
        // Following 1old principle: Keep it simple with just MouseDown/MouseUp

        /// <summary>
        /// Event to notify when position changes (for saving to settings)
        /// </summary>
        public event Action<double, double> PositionChanged;

        /// <summary>
        /// Event to notify when width changes (for saving to settings like 1old)
        /// </summary>
        public event Action<double> WidthChanged;

        /// <summary>
        /// Test method to manually trigger position save (for debugging)
        /// </summary>
        public void TestPositionSave()
        {
            Console.WriteLine("[TEST] Manually triggering position save for testing");
            Console.WriteLine($"[TEST] Current position: Left={Left}, Top={Top}");
            Console.WriteLine($"[TEST] Remember position: {_rememberPosition}");

            if (_rememberPosition)
            {
                PositionChanged?.Invoke(Left, Top);
                Console.WriteLine("[TEST] PositionChanged event invoked");
            }
            else
            {
                Console.WriteLine("[TEST] Remember position disabled, not invoking event");
            }
        }

        /// <summary>
        /// Handle mouse down for resize detection (1old approach)
        /// </summary>
        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            var position = e.GetPosition(this);

            // Check if mouse is on right edge for resize (like 1old)
            if (IsOnRightEdge(position))
            {
                _isResizing = true;
                _resizeStartX = e.GetPosition(null).X;
                _resizeStartWidth = Width;
                CaptureMouse();
                Cursor = Cursors.SizeWE;

                Console.WriteLine($"[RESIZE] Started at X={_resizeStartX}, Width={_resizeStartWidth}");
                e.Handled = true;
            }
        }

        /// <summary>
        /// Handle mouse move for resize (1old approach)
        /// </summary>
        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (_isResizing)
            {
                // Perform resize like 1old
                double currentX = e.GetPosition(null).X;
                double deltaX = currentX - _resizeStartX;
                double newWidth = _resizeStartWidth + deltaX;

                // Clamp width like 1old
                newWidth = Math.Max(MinWidth, Math.Min(newWidth, MaxWidth));
                Width = newWidth;

                e.Handled = true;
            }
            else
            {
                // Update cursor when hovering (like 1old)
                var position = e.GetPosition(this);
                Cursor = IsOnRightEdge(position) ? Cursors.SizeWE : Cursors.Arrow;
            }
        }

        /// <summary>
        /// Handle mouse up for resize completion (1old approach)
        /// </summary>
        private void OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_isResizing)
            {
                _isResizing = false;
                ReleaseMouseCapture();
                Cursor = Cursors.Arrow;

                Console.WriteLine($"[RESIZE] Completed. New width: {Width}");

                // Save width immediately like 1old
                if (_rememberPosition)
                {
                    WidthChanged?.Invoke(Width);
                    Console.WriteLine($"[RESIZE] Width saved to settings: {Width}");
                }

                e.Handled = true;
            }
        }

        /// <summary>
        /// Check if mouse is on right edge for resize (1old approach)
        /// </summary>
        private bool IsOnRightEdge(Point position)
        {
            bool isOnEdge = position.X >= Width - RESIZE_MARGIN;
            if (isOnEdge)
            {
                Console.WriteLine($"[RESIZE_DETECT] Mouse on right edge: X={position.X}, Width={Width}, Margin={RESIZE_MARGIN}");
            }
            return isOnEdge;
        }

        /// <summary>
        /// Handle loaded event to setup width tracking
        /// </summary>
        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _lastWidth = Width;
            Console.WriteLine($"[LOADED] Initial width tracking: {_lastWidth}");
        }

        private double _lastWidth = 0;

        /// <summary>
        /// Handle size changed event (ULTRA-SIMPLIFIED)
        /// </summary>
        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            // Only handle width changes for saving - height is auto-managed by SizeToContent
            if (e.WidthChanged && !_isResizing && Math.Abs(e.NewSize.Width - _lastWidth) > 10)
            {
                Console.WriteLine($"[SIZE_CHANGED] Width: {e.PreviousSize.Width:F0} → {e.NewSize.Width:F0}");

                if (_rememberPosition)
                {
                    WidthChanged?.Invoke(e.NewSize.Width);
                    Console.WriteLine($"[SIZE_CHANGED] Width saved: {e.NewSize.Width:F0}");
                }
                _lastWidth = e.NewSize.Width;

                // SizeToContent=Height will automatically re-adjust height when width changes
                Console.WriteLine($"[SIZE_CHANGED] SizeToContent will auto-adjust height for new width");
            }
        }

        private System.Windows.Threading.DispatcherTimer _autoCloseTimer;

        /// <summary>
        /// Show popup with auto-close timer (ENHANCED)
        /// </summary>
        public void ShowWithTimer(int timeoutSeconds = 10)
        {
            PositionPopup();
            Show();

            Console.WriteLine($"[AUTO_CLOSE] Popup shown with timeout: {timeoutSeconds} seconds");

            // Auto-close timer (0 = no auto-close)
            if (timeoutSeconds > 0)
            {
                _autoCloseTimer = new System.Windows.Threading.DispatcherTimer();
                _autoCloseTimer.Interval = TimeSpan.FromSeconds(timeoutSeconds);
                _autoCloseTimer.Tick += (s, e) =>
                {
                    Console.WriteLine($"[AUTO_CLOSE] ✅ Timer expired - closing popup");
                    _autoCloseTimer.Stop();
                    Close();
                };
                _autoCloseTimer.Start();
                Console.WriteLine($"[AUTO_CLOSE] Timer started: {timeoutSeconds}s");
            }
            else
            {
                Console.WriteLine($"[AUTO_CLOSE] No timer - popup will stay open until manually closed");
            }
        }

        /// <summary>
        /// Stop auto-close timer if running
        /// </summary>
        private void StopAutoCloseTimer()
        {
            if (_autoCloseTimer != null)
            {
                _autoCloseTimer.Stop();
                _autoCloseTimer = null;
                Console.WriteLine($"[AUTO_CLOSE] Timer stopped");
            }
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(_translatedText))
                {
                    System.Windows.Clipboard.SetText(_translatedText);

                    // Enhanced feedback with animation (Phase 2)
                    ShowCopyFeedback();

                    Console.WriteLine($"[COPY] Text copied to clipboard: {_translatedText.Length} chars");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[COPY] Error: {ex.Message}");
                MessageBox.Show($"Failed to copy: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Show enhanced copy feedback with animation (Phase 2)
        /// </summary>
        private void ShowCopyFeedback()
        {
            try
            {
                // Find emoji TextBlock in copy button template
                var copyTextBlock = FindVisualChild<Emoji.Wpf.TextBlock>(CopyButton);
                if (copyTextBlock != null)
                {
                    var originalText = copyTextBlock.Text;

                    // Change to checkmark with animation
                    copyTextBlock.Text = "✅";

                    // Scale animation for feedback
                    var scaleTransform = new ScaleTransform(1.0, 1.0);
                    copyTextBlock.RenderTransform = scaleTransform;
                    copyTextBlock.RenderTransformOrigin = new Point(0.5, 0.5);

                    var scaleAnimation = new System.Windows.Media.Animation.DoubleAnimation
                    {
                        From = 1.0,
                        To = 1.3,
                        Duration = TimeSpan.FromMilliseconds(150),
                        AutoReverse = true
                    };

                    scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnimation);
                    scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnimation);

                    // Reset after animation
                    var timer = new System.Windows.Threading.DispatcherTimer();
                    timer.Interval = TimeSpan.FromMilliseconds(800);
                    timer.Tick += (s, args) =>
                    {
                        copyTextBlock.Text = originalText;
                        copyTextBlock.RenderTransform = null;
                        timer.Stop();
                    };
                    timer.Start();

                    Console.WriteLine("[COPY_FEEDBACK] Animation feedback shown");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[COPY_FEEDBACK] Error: {ex.Message}");
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Console.WriteLine("[CLOSE_BUTTON] User clicked close button");
            Close();
        }

        #region Phase 1: UI Foundation Methods

        /// <summary>
        /// Apply Windows rounded corners using DWM API (Phase 1)
        /// </summary>
        private void ApplyRoundedCorners()
        {
            try
            {
                var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    int cornerPreference = DWMWCP_ROUND;
                    DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPreference, sizeof(int));
                    Console.WriteLine("[ROUNDED_CORNERS] Applied Windows DWM rounded corners");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ROUNDED_CORNERS] Failed to apply: {ex.Message}");
            }
        }

        /// <summary>
        /// Apply theme colors - sync with MainWindow #e8e8e8 (Phase 1)
        /// </summary>
        private void ApplyTheme()
        {
            try
            {
                // Light theme colors (matching 1old ThemeManager)
                var bgColor = "#e8e8e8";
                var titleBarColor = "#d8d8d8";
                var textColor = "#333333";
                var borderColor = "#d0d0d0";

                // Apply to main elements
                MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgColor));
                MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(borderColor));

                CustomTitleBar.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(titleBarColor));
                CustomTitleBar.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(borderColor));

                ContentWidget.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgColor));

                TranslationText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(textColor));

                Console.WriteLine("[THEME] Applied light theme colors matching MainWindow");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[THEME] Failed to apply: {ex.Message}");
            }
        }

        /// <summary>
        /// Setup hover effects for title bar buttons - giống popup Qt/C++ với lift effect (Phase 1)
        /// </summary>
        private void SetupTitleBarHoverEffects()
        {
            try
            {
                // Close button có hover đỏ đặc biệt + lift effect 1px (reduced margins)
                CloseButton.MouseEnter += (s, e) => {
                    CloseButton.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#e81123"));
                    // Color white khi hover
                    var textBlock = FindVisualChild<TextBlock>(CloseButton);
                    if (textBlock != null) textBlock.Foreground = Brushes.White;
                    // Hover: nhích lên 1px từ top=0 thành top=-1
                    CloseButton.Margin = new Thickness(2, -1, 2, 2);
                };

                CloseButton.MouseLeave += (s, e) => {
                    CloseButton.Background = Brushes.Transparent;
                    // Color normal khi leave
                    var textBlock = FindVisualChild<TextBlock>(CloseButton);
                    if (textBlock != null) textBlock.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333"));
                    // Normal: margin-top=0px, margin-bottom=1px (vị trí bình thường)
                    CloseButton.Margin = new Thickness(2, 0, 2, 1);
                };

                // Các buttons khác có hover xám nhạt + lift effect 1px (reduced margins)
                var otherButtons = new[] { CopyButton, LockButton, PinButton };

                foreach (var button in otherButtons)
                {
                    button.MouseEnter += (s, e) => {
                        // Hover effect nhạt
                        button.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#e0e0e0"));
                        // Hover: nhích lên 1px từ top=0 thành top=-1
                        button.Margin = new Thickness(2, -1, 2, 2);
                    };

                    button.MouseLeave += (s, e) => {
                        button.Background = Brushes.Transparent;
                        // Normal: margin-top=0px, margin-bottom=1px (vị trí bình thường)
                        button.Margin = new Thickness(2, 0, 2, 1);
                    };
                }

                Console.WriteLine("[HOVER_EFFECTS] Setup Qt-style hover effects with 2px lift: Close=red, Others=light gray");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[HOVER_EFFECTS] Failed to setup: {ex.Message}");
            }
        }

        /// <summary>
        /// Lock Button Click Handler (Phase 2 - Full Implementation)
        /// </summary>
        private void LockButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Toggle lock state
                _isTextSelectionLocked = !_isTextSelectionLocked;

                // Update icon and tooltip
                UpdateLockIcon();

                // Apply text selection mode
                ApplyTextSelectionMode();

                // Save state for persistence
                SaveLockState();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LOCK_BUTTON] ❌ Error: {ex.GetType().Name} - {ex.Message}");
            }
        }

        /// <summary>
        /// Update lock icon based on current state (like 1old)
        /// </summary>
        private void UpdateLockIcon()
        {
            try
            {
                var template = LockButton.Template;
                if (template != null)
                {
                    LockButton.ApplyTemplate();
                    var lockTextBlock = template.FindName("LockIcon", LockButton) as Emoji.Wpf.TextBlock;
                    if (lockTextBlock != null)
                    {
                        if (_isTextSelectionLocked)
                        {
                            lockTextBlock.Text = "🔒";
                            LockButton.ToolTip = "Mở khóa để chọn text";
                        }
                        else
                        {
                            lockTextBlock.Text = "🔓";
                            LockButton.ToolTip = "Khóa để tránh chọn nhầm text";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LOCK_ICON] ❌ Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Apply text selection mode và drag behavior (like 1old)
        /// </summary>
        private void ApplyTextSelectionMode()
        {
            try
            {
                if (_isTextSelectionLocked)
                {
                    // LOCKED: Disable text selection, enable drag from content area
                    TranslationText.IsReadOnly = true;
                    TranslationText.Focusable = false;
                    TranslationText.Cursor = System.Windows.Input.Cursors.Arrow;

                    // Enable drag from content area
                    EnableContentDrag(true);
                }
                else
                {
                    // UNLOCKED: Enable text selection, disable drag from content area
                    TranslationText.IsReadOnly = true; // Still readonly but selectable
                    TranslationText.Focusable = true;
                    TranslationText.Cursor = System.Windows.Input.Cursors.IBeam;

                    // Disable drag from content area
                    EnableContentDrag(false);
                }
                Console.WriteLine($"[LOCK_MODE] Text selection: {(!_isTextSelectionLocked ? "ENABLED" : "DISABLED")}, Drag: {(_isTextSelectionLocked ? "ENABLED" : "DISABLED")}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LOCK_MODE] Error applying mode: {ex.Message}");
            }
        }

        /// <summary>
        /// Setup title bar drag (always enabled - Phase 2)
        /// </summary>
        private void SetupTitleBarDrag()
        {
            try
            {
                // Title bar always draggable (except buttons)
                CustomTitleBar.MouseLeftButtonDown += OnTitleBarMouseDown;
                Console.WriteLine("[TITLE_DRAG] Title bar drag enabled");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TITLE_DRAG] Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Handle title bar mouse down for dragging
        /// </summary>
        private void OnTitleBarMouseDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                // Check if click is on a button (exclude from drag)
                var hitElement = e.OriginalSource as FrameworkElement;
                if (IsClickOnButton(hitElement))
                {
                    Console.WriteLine("[TITLE_DRAG] Click on button - drag ignored");
                    return;
                }

                // Start drag
                this.DragMove();
                Console.WriteLine("[TITLE_DRAG] Popup dragged from title bar");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TITLE_DRAG] Error during drag: {ex.Message}");
            }
        }

        /// <summary>
        /// Enable/disable drag from content area (Phase 2)
        /// </summary>
        private void EnableContentDrag(bool enable)
        {
            try
            {
                if (enable)
                {
                    // Add drag handlers to content areas (not buttons)
                    ContentWidget.MouseLeftButtonDown += OnContentMouseDown;
                    TranslationText.MouseLeftButtonDown += OnContentMouseDown;
                }
                else
                {
                    // Remove drag handlers
                    ContentWidget.MouseLeftButtonDown -= OnContentMouseDown;
                    TranslationText.MouseLeftButtonDown -= OnContentMouseDown;
                }
                Console.WriteLine($"[CONTENT_DRAG] Content drag: {(enable ? "ENABLED" : "DISABLED")}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CONTENT_DRAG] Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Handle mouse down on content area for dragging (Phase 2)
        /// </summary>
        private void OnContentMouseDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                // Only drag when locked and not on buttons
                if (_isTextSelectionLocked && e.LeftButton == MouseButtonState.Pressed)
                {
                    // Check if click is on a button (exclude from drag)
                    var hitElement = e.OriginalSource as FrameworkElement;
                    if (IsClickOnButton(hitElement))
                    {
                        Console.WriteLine("[CONTENT_DRAG] Click on button - drag ignored");
                        return;
                    }

                    // Start drag
                    this.DragMove();
                    Console.WriteLine("[CONTENT_DRAG] Popup dragged from content area");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CONTENT_DRAG] Error during drag: {ex.Message}");
            }
        }

        /// <summary>
        /// Check if click is on a button (to exclude from drag)
        /// </summary>
        private bool IsClickOnButton(FrameworkElement element)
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

        /// <summary>
        /// Load AppSettings for pin/lock persistence (Phase 2)
        /// </summary>
        private void LoadAppSettings()
        {
            _appSettings = Models.AppSettings.Instance;
        }

        /// <summary>
        /// Save lock state to AppSettings.json (Phase 2)
        /// </summary>
        private void SaveLockState()
        {
            try
            {
                var settings = Models.AppSettings.Instance;
                settings.PopupIsTextSelectionLocked = _isTextSelectionLocked;
                settings.Save();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LOCK_SAVE] ❌ Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Load lock state from AppSettings.json (Phase 2)
        /// </summary>
        private void LoadLockState()
        {
            try
            {
                var settings = Models.AppSettings.Instance;
                _isTextSelectionLocked = settings.PopupIsTextSelectionLocked;
                UpdateLockIcon();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LOCK_LOAD] ❌ Error: {ex.Message}");
                _isTextSelectionLocked = true; // Fallback to default locked
                UpdateLockIcon();
            }
        }

        /// <summary>
        /// Pin Button Click Handler (Phase 2 - Full Implementation)
        /// </summary>
        private void PinButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Console.WriteLine($"[PIN_BUTTON] 🖱️ Button clicked! Current state: {_isPinned}");

                // Toggle pin state
                _isPinned = !_isPinned;
                Console.WriteLine($"[PIN_BUTTON] 🔄 State toggled to: {_isPinned}");

                // Update icon and tooltip
                UpdatePinIcon();

                // Apply window flags
                ApplyPinState();

                // Save state for persistence
                SavePinState();

                Console.WriteLine($"[PIN_BUTTON] ✅ Pin operation completed: {(_isPinned ? "PINNED" : "UNPINNED")}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PIN_BUTTON] ❌ Error: {ex.GetType().Name} - {ex.Message}");
            }
        }

        /// <summary>
        /// Update pin icon based on current state (like 1old)
        /// </summary>
        private void UpdatePinIcon()
        {
            try
            {
                Console.WriteLine($"[PIN_ICON] 🔄 BEFORE UPDATE - Logic: {_isPinned}");

                // Use direct template access with x:Name
                var template = PinButton.Template;
                if (template != null)
                {
                    // Apply template to get access to named elements
                    PinButton.ApplyTemplate();

                    // Find PinIcon by name
                    var pinTextBlock = template.FindName("PinIcon", PinButton) as Emoji.Wpf.TextBlock;
                    if (pinTextBlock != null)
                    {
                        if (_isPinned)
                        {
                            pinTextBlock.Text = "📍"; // Round pushpin - pinned
                            PinButton.ToolTip = "Bỏ ghim popup";
                        }
                        else
                        {
                            pinTextBlock.Text = "📌"; // Pin - unpinned
                            PinButton.ToolTip = "Ghim popup luôn hiển thị trên cùng";
                        }
                        Console.WriteLine($"[PIN_ICON] ✅ AFTER UPDATE - UI Icon: {pinTextBlock.Text}");
                    }
                    else
                    {
                        Console.WriteLine($"[PIN_ICON] ❌ PinIcon TextBlock not found in template");
                    }
                }
                else
                {
                    Console.WriteLine($"[PIN_ICON] ❌ Button template is null");
                }

                Console.WriteLine($"[PIN_ICON] ✅ Update completed: {(_isPinned ? "📍 (pinned)" : "📌 (unpinned)")}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PIN_ICON] ❌ Error updating icon: {ex.Message}");
            }
        }

        /// <summary>
        /// Apply pin state to window (always on top)
        /// </summary>
        private void ApplyPinState()
        {
            try
            {
                Topmost = _isPinned;
                Console.WriteLine($"[PIN_STATE] Topmost set to: {Topmost}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PIN_STATE] Error applying state: {ex.Message}");
            }
        }

        /// <summary>
        /// Save pin state to AppSettings.json (Phase 2)
        /// </summary>
        private void SavePinState()
        {
            try
            {
                var settings = Models.AppSettings.Instance;
                settings.PopupIsPinned = _isPinned;
                settings.Save();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PIN_SAVE] ❌ Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Load pin state from AppSettings.json (Phase 2)
        /// </summary>
        private void LoadPinState()
        {
            try
            {
                var settings = Models.AppSettings.Instance;
                _isPinned = settings.PopupIsPinned;
                UpdatePinIcon();
                ApplyPinState();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PIN_LOAD] ❌ Error: {ex.Message}");
                _isPinned = false; // Fallback to default
                UpdatePinIcon();
                ApplyPinState();
            }
        }

        /// <summary>
        /// Helper method để tìm child control trong visual tree
        /// </summary>
        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T result)
                    return result;

                var childOfChild = FindVisualChild<T>(child);
                if (childOfChild != null)
                    return childOfChild;
            }
            return null;
        }

        /// <summary>
        /// Clear all saved settings (for testing)
        /// </summary>
        public void ClearSavedSettings()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"SOFTWARE\AutoTranslate\Popup", true))
                {
                    if (key != null)
                    {
                        key.DeleteValue("IsPinned", false);
                        key.DeleteValue("IsTextSelectionLocked", false);
                        Console.WriteLine("[CLEAR_SETTINGS] ✅ All settings cleared");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CLEAR_SETTINGS] ❌ Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Show current settings status (for debugging)
        /// </summary>
        public void ShowCurrentSettings()
        {
            Console.WriteLine("=== CURRENT POPUP SETTINGS ===");
            Console.WriteLine($"Pin State: {(_isPinned ? "PINNED (📍)" : "UNPINNED (📌)")}");
            Console.WriteLine($"Lock State: {(_isTextSelectionLocked ? "LOCKED (🔒)" : "UNLOCKED (🔓)")}");
            Console.WriteLine($"Topmost: {Topmost}");
            Console.WriteLine($"Text Focusable: {TranslationText.Focusable}");
            Console.WriteLine($"Text Cursor: {TranslationText.Cursor}");
            Console.WriteLine("==============================");
        }

        #endregion

        /// <summary>
        /// Handle Escape key to close popup
        /// </summary>
        protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Escape)
            {
                Close();
            }
            base.OnKeyDown(e);
        }
    }
}
