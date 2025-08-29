using System.Runtime.InteropServices;
using System.Windows.Interop;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;

namespace AutoTrans.Infrastructure.Services
{
    /// <summary>
    /// Enterprise Clipboard Service (ported từ 3old)
    /// Monitors clipboard changes với enterprise patterns và enhanced functionality
    /// </summary>
    public class ClipboardService : IClipboardService
    {
        private readonly ILogger<ClipboardService> _logger;
        private readonly IConfiguration _configuration;

        // Windows API constants (core logic từ 3old)
        private const int WM_CLIPBOARDUPDATE = 0x031D;

        // Windows API imports (essential từ 3old)
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AddClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

        // Enterprise events (enhanced từ 3old)
        public event EventHandler<TextCopiedEventArgs>? TextCopied;
        public event EventHandler<ClipboardDebugEventArgs>? DebugMessage;

        // State management (enhanced từ 3old)
        private IntPtr _windowHandle = IntPtr.Zero;
        private HwndSource? _hwndSource;
        private bool _isMonitoring = false;
        private bool _isDisposed = false;
        
        // Debouncing và filtering (core logic từ 3old, duplicate filtering removed)
        private DateTime _lastClipboardTime = DateTime.MinValue;
        private readonly List<ClipboardHistoryItem> _history = new();

        // Infinite loop prevention
        private readonly object _processingLock = new();
        private bool _isProcessing = false;
        private string _lastProcessedText = string.Empty;
        private DateTime _lastProcessedTime = DateTime.MinValue;
        private readonly SemaphoreSlim _processingSemaphore = new(1, 1);

        // WndProc rate limiting
        private DateTime _lastWndProcTime = DateTime.MinValue;
        private int _wndProcCallCount = 0;

        // Popup interaction tracking để tránh dịch text từ popup
        private bool _isPopupFocused = false;
        private bool _isCopyButtonClicked = false;
        private bool _isTextAreaFocused = false;
        private bool _isPopupLocked = true; // Default locked state
        private string _popupCurrentText = string.Empty;
        private DateTime _copyButtonClickTime = DateTime.MinValue;

        // Configuration (enterprise enhancement)
        private readonly int _debounceDelayMs;
        private readonly int _maxTextLength;
        private readonly bool _historyEnabled;
        private readonly int _historyMaxItems;

        public ClipboardService(ILogger<ClipboardService> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;

            // Load enterprise configuration (enhanced từ 3old hardcoded values)
            _debounceDelayMs = _configuration.GetValue("Clipboard:DebounceDelayMs", 500);
            _maxTextLength = _configuration.GetValue("Clipboard:MaxTextLength", 10000);
            _historyEnabled = _configuration.GetValue("Clipboard:HistoryEnabled", false);
            _historyMaxItems = _configuration.GetValue("Clipboard:HistoryMaxItems", 50);

            _logger.LogDebug("ClipboardService initialized with debounce: {Debounce}ms, maxLength: {MaxLength}", 
                _debounceDelayMs, _maxTextLength);
        }

        public bool IsMonitoring => _isMonitoring;

        public IReadOnlyCollection<ClipboardHistoryItem> History => _history.AsReadOnly();

        public async Task<ServiceResult> StartMonitoringAsync(IntPtr windowHandle, CancellationToken cancellationToken = default)
        {
            try
            {
                if (_isMonitoring)
                {
                    _logger.LogWarning("Clipboard monitoring already started");
                    return ServiceResult.Success();
                }

                _windowHandle = windowHandle;

                // Get HwndSource for message handling (core requirement từ 3old)
                _hwndSource = HwndSource.FromHwnd(_windowHandle);
                if (_hwndSource == null)
                {
                    var error = "Failed to get HwndSource from window handle";
                    _logger.LogError(error);
                    return ServiceResult.Failure(error);
                }

                // Add message hook (core logic từ 3old)
                _hwndSource.AddHook(WndProc);

                // Register clipboard listener (core API call từ 3old)
                if (!AddClipboardFormatListener(_windowHandle))
                {
                    var error = "Failed to register clipboard format listener";
                    _logger.LogError(error);
                    _hwndSource.RemoveHook(WndProc);
                    return ServiceResult.Failure(error);
                }

                _isMonitoring = true;
                _logger.LogInformation("Clipboard monitoring started successfully");

                return ServiceResult.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start clipboard monitoring");
                return ServiceResult.Failure(ex.Message);
            }
        }

        public async Task<ServiceResult> StopMonitoringAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (!_isMonitoring)
                {
                    _logger.LogWarning("Clipboard monitoring not started");
                    return ServiceResult.Success();
                }

                // Remove clipboard listener
                if (_windowHandle != IntPtr.Zero)
                {
                    RemoveClipboardFormatListener(_windowHandle);
                }

                // Remove message hook
                if (_hwndSource != null)
                {
                    _hwndSource.RemoveHook(WndProc);
                    _hwndSource = null;
                }

                _isMonitoring = false;
                _windowHandle = IntPtr.Zero;

                _logger.LogInformation("Clipboard monitoring stopped successfully");

                return ServiceResult.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to stop clipboard monitoring");
                return ServiceResult.Failure(ex.Message);
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            try
            {
                // Debug all messages for troubleshooting with rate limiting
                if (msg == WM_CLIPBOARDUPDATE)
                {
                    // Rate limiting for WndProc calls
                    var now = DateTime.UtcNow;
                    var timeSinceLastCall = (now - _lastWndProcTime).TotalMilliseconds;

                    if (timeSinceLastCall < 100) // Minimum 100ms between calls
                    {
                        _wndProcCallCount++;
                        if (_wndProcCallCount % 10 == 0) // Log every 10th rapid call
                        {
                            _logger.LogWarning("⚡ CLIPBOARD: Rapid WndProc calls detected ({Count} calls in {Time}ms)",
                                _wndProcCallCount, timeSinceLastCall);
                        }
                        handled = true;
                        return IntPtr.Zero;
                    }

                    _lastWndProcTime = now;
                    _wndProcCallCount = 0;

                    _logger.LogInformation("🚨 CLIPBOARD UPDATE MESSAGE RECEIVED! 🚨");
                    _logger.LogInformation("📋 Message: WM_CLIPBOARDUPDATE (0x{Msg:X})", msg);
                    _logger.LogInformation("🏠 Window Handle: {Hwnd}", hwnd);
                    _logger.LogInformation("🔄 Starting HandleClipboardUpdateAsync...");

                    handled = true;
                    _ = Task.Run(async () => await HandleClipboardUpdateAsync());
                }
                else
                {
                    // Log other messages for debugging (can be removed later)
                    _logger.LogTrace("📨 Other message received: 0x{Msg:X}", msg);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error in WndProc");
            }

            return IntPtr.Zero;
        }

        private async Task HandleClipboardUpdateAsync()
        {
            // CRITICAL FIX: Prevent re-triggering from app-initiated clipboard changes
            if (_isAppInitiatedClipboardChange)
            {
                _logger.LogDebug("📋 CLIPBOARD: App-initiated change detected in HandleClipboardUpdateAsync, ignoring event.");
                _isAppInitiatedClipboardChange = false; // Reset the flag immediately
                return;
            }

            // Prevent multiple concurrent processing
            if (!await _processingSemaphore.WaitAsync(0))
            {
                _logger.LogDebug("🔒 CLIPBOARD: Another update is already processing, skipping");
                return;
            }

            try
            {
                // Additional check with lock
                lock (_processingLock)
                {
                    if (_isProcessing)
                    {
                        _logger.LogDebug("🔒 CLIPBOARD: Processing already in progress, skipping");
                        return;
                    }
                    _isProcessing = true;
                }

                // Enhanced debouncing logic (core logic từ 3old)
                var now = DateTime.UtcNow;
                if ((now - _lastClipboardTime).TotalMilliseconds < _debounceDelayMs)
                {
                    _logger.LogDebug("⏱️ CLIPBOARD: Update debounced ({Elapsed}ms < {Required}ms)",
                        (now - _lastClipboardTime).TotalMilliseconds, _debounceDelayMs);
                    return;
                }

                _lastClipboardTime = now;

                // Get clipboard text (core functionality từ 3old)
                var textResult = await GetTextAsync();
                if (!textResult.IsSuccess || string.IsNullOrEmpty(textResult.Text))
                {
                    _logger.LogTrace("📋 CLIPBOARD: No text or failed to get text");
                    return;
                }

                var clipboardText = textResult.Text;

                // Enhanced duplicate detection to prevent infinite loops
                if (string.Equals(clipboardText, _lastProcessedText, StringComparison.Ordinal))
                {
                    var timeSinceLastProcess = (now - _lastProcessedTime).TotalMilliseconds;
                    if (timeSinceLastProcess < 2000) // 2 seconds protection
                    {
                        _logger.LogDebug("🔄 CLIPBOARD: Duplicate text detected within 2s, skipping (last processed {Time}ms ago)",
                            timeSinceLastProcess);
                        return;
                    }
                }

                // Update last processed tracking
                _lastProcessedText = clipboardText;
                _lastProcessedTime = now;

                // Refined popup filtering - phân biệt copy button vs text selection vs external copy
                if (ShouldBlockClipboardChange())
                {
                    _logger.LogTrace("Clipboard text skipped - popup interaction detected: {Preview}...",
                        clipboardText.Substring(0, Math.Min(30, clipboardText.Length)));
                    return;
                }

                // Note: Duplicate filtering removed per user request
                // App will now translate all clipboard content including duplicates (except from popup)
                _logger.LogTrace("Processing clipboard text (popup filtering applied): {Preview}...",
                    clipboardText.Substring(0, Math.Min(30, clipboardText.Length)));

                // Text filtering (core logic từ 3old, enhanced)
                if (!IsTranslatableText(clipboardText))
                {
                    _logger.LogDebug("Clipboard text filtered out as non-translatable");
                    return;
                }

                // Add to history (enterprise enhancement)
                if (_historyEnabled)
                {
                    AddToHistory(clipboardText);
                }

                var preview = clipboardText.Substring(0, Math.Min(50, clipboardText.Length));
                _logger.LogInformation("🔥 FIRING TextCopied EVENT! Text: '{Preview}...' (Length: {Length}) [Duplicates Allowed]", preview, clipboardText.Length);

                // Fire event (core functionality từ 3old)
                var eventArgs = new TextCopiedEventArgs
                {
                    Text = clipboardText,
                    IsTranslatable = true,
                    Metadata = new Dictionary<string, object>
                    {
                        ["Source"] = "ClipboardMonitor",
                        ["FilterPassed"] = true,
                        ["TextLength"] = clipboardText.Length
                    }
                };

                // Check if there are subscribers
                var subscriberCount = TextCopied?.GetInvocationList()?.Length ?? 0;
                _logger.LogInformation("👥 TextCopied event subscribers: {Count}", subscriberCount);

                if (subscriberCount == 0)
                {
                    _logger.LogWarning("⚠️ NO SUBSCRIBERS for TextCopied event!");
                }

                TextCopied?.Invoke(this, eventArgs);
                _logger.LogInformation("✅ TextCopied event fired successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error handling clipboard update");
            }
            finally
            {
                // Always cleanup processing state
                lock (_processingLock)
                {
                    _isProcessing = false;
                }
                _processingSemaphore.Release();
                _logger.LogTrace("🔓 CLIPBOARD: Processing completed, lock released");
            }
        }

        private bool IsTranslatableText(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length < 2)
                return false;

            // Filter URLs, emails, numbers (basic filtering từ 3old)
            if (text.StartsWith("http://") || text.StartsWith("https://"))
                return false;

            if (text.Contains("@") && text.Contains("."))
                return false;

            if (double.TryParse(text.Trim(), out _))
                return false;

            return true;
        }

        private void AddToHistory(string text)
        {
            try
            {
                _history.Add(new ClipboardHistoryItem
                {
                    Text = text,
                    Timestamp = DateTime.UtcNow,
                    Source = "ClipboardMonitor"
                });

                // Maintain history size limit
                while (_history.Count > _historyMaxItems)
                {
                    _history.RemoveAt(0);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding to clipboard history");
            }
        }

        public async Task<ClipboardTextResult> GetTextAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                // Run on UI thread (core requirement từ 3old)
                if (System.Windows.Application.Current?.Dispatcher.CheckAccess() == false)
                {
                    return await System.Windows.Application.Current.Dispatcher.InvokeAsync(() => GetTextSync());
                }

                return GetTextSync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get clipboard text");

                return new ClipboardTextResult
                {
                    Text = string.Empty,
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Timestamp = DateTime.UtcNow
                };
            }
        }

        private ClipboardTextResult GetTextSync()
        {
            try
            {
                if (System.Windows.Clipboard.ContainsText())
                {
                    var text = System.Windows.Clipboard.GetText();
                    return new ClipboardTextResult
                    {
                        Text = text,
                        IsSuccess = true,
                        Timestamp = DateTime.UtcNow
                    };
                }

                return new ClipboardTextResult
                {
                    Text = string.Empty,
                    IsSuccess = true,
                    Timestamp = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                return new ClipboardTextResult
                {
                    Text = string.Empty,
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    Timestamp = DateTime.UtcNow
                };
            }
        }

        public async Task<ServiceResult> SetTextAsync(string text, CancellationToken cancellationToken = default)
        {
            try
            {
                // Set the flag before modifying the clipboard
                SetAppInitiatedClipboardChange(true); 

                if (System.Windows.Application.Current?.Dispatcher.CheckAccess() == false)
                {
                    await System.Windows.Application.Current.Dispatcher.InvokeAsync(() => System.Windows.Clipboard.SetText(text));
                }
                else
                {
                    System.Windows.Clipboard.SetText(text);
                }

                return ServiceResult.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set clipboard text");
                return ServiceResult.Failure(ex.Message);
            }
            finally
            {
                // Reset the flag after the clipboard operation is complete
                SetAppInitiatedClipboardChange(false);
            }
        }

        public async Task<bool> ContainsTextAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (System.Windows.Application.Current?.Dispatcher.CheckAccess() == false)
                {
                    return await System.Windows.Application.Current.Dispatcher.InvokeAsync(() => System.Windows.Clipboard.ContainsText());
                }

                return System.Windows.Clipboard.ContainsText();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to check clipboard text");
                return false;
            }
        }

        public async Task<ServiceHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                // Basic health check
                var canAccess = await ContainsTextAsync(cancellationToken);

                return new ServiceHealthResult
                {
                    ServiceName = "ClipboardService",
                    Status = HealthStatus.Healthy,
                    Description = "Clipboard service is healthy",
                    ResponseTime = TimeSpan.FromMilliseconds(10)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Clipboard service health check failed");
                return new ServiceHealthResult
                {
                    ServiceName = "ClipboardService",
                    Status = HealthStatus.Unhealthy,
                    Description = ex.Message
                };
            }
        }

        /// <summary>
        /// Kiểm tra có nên block clipboard change không dựa trên popup interaction
        /// </summary>
        private bool ShouldBlockClipboardChange()
        {
            try
            {
                // Trường hợp 1: Luôn chặn khi click nút copy (trong 2 giây)
                if (_isCopyButtonClicked && (DateTime.Now - _copyButtonClickTime).TotalSeconds < 2)
                {
                    _logger.LogTrace("Blocking clipboard - copy button clicked recently");
                    return true;
                }

                // Trường hợp 2: Chặn có điều kiện khi select text
                if (_isTextAreaFocused && !_isPopupLocked)
                {
                    _logger.LogTrace("Blocking clipboard - text area focused and unlocked");
                    return true;
                }

                // Cho phép clipboard changes trong các trường hợp khác
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking clipboard block condition");
                return false; // Safe fallback - allow translation
            }
        }

        /// <summary>
        /// Set popup focus state để tránh dịch text từ popup khi có focus
        /// </summary>
        public void SetPopupFocusState(bool isFocused, string? currentText = null)
        {
            try
            {
                _isPopupFocused = isFocused;
                _popupCurrentText = currentText ?? string.Empty;

                _logger.LogTrace("Popup focus state updated: Focused={IsFocused}, TextLength={TextLength}",
                    isFocused, _popupCurrentText.Length);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting popup focus state");
            }
        }

        /// <summary>
        /// Notify khi copy button được click
        /// </summary>
        public void OnCopyButtonClicked()
        {
            try
            {
                _isCopyButtonClicked = true;
                _copyButtonClickTime = DateTime.Now;
                _logger.LogTrace("Copy button clicked - clipboard filtering enabled for 2 seconds");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting copy button state");
            }
        }

        /// <summary>
        /// Set text area focus state
        /// </summary>
        public void SetTextAreaFocusState(bool isFocused)
        {
            try
            {
                _isTextAreaFocused = isFocused;
                _logger.LogTrace("Text area focus state updated: Focused={IsFocused}", isFocused);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting text area focus state");
            }
        }

        /// <summary>
        /// Set popup lock state
        /// </summary>
        public void SetPopupLockState(bool isLocked)
        {
            try
            {
                _isPopupLocked = isLocked;
                _logger.LogTrace("Popup lock state updated: Locked={IsLocked}", isLocked);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting popup lock state");
            }
        }

        /// <summary>
        /// Reset tất cả clipboard filtering state về trạng thái bình thường
        /// </summary>
        public void ResetClipboardFilteringState()
        {
            try
            {
                _isPopupFocused = false;
                _isCopyButtonClicked = false;
                _isTextAreaFocused = false;
                _isPopupLocked = true; // Default locked state
                _popupCurrentText = string.Empty;
                _copyButtonClickTime = DateTime.MinValue;

                _logger.LogInformation("Clipboard filtering state reset to normal (all filters disabled)");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting clipboard filtering state");
            }
        }

        // NEW: Flag to prevent infinite loop from app-initiated clipboard changes
        private bool _isAppInitiatedClipboardChange = false;

        /// <summary>
        /// Sets a flag to indicate if the next clipboard change is initiated by the application.
        /// This helps prevent infinite loops when the app modifies the clipboard.
        /// </summary>
        /// <param name="isAppInitiated">True if the change is app-initiated, false otherwise.</param>
        public void SetAppInitiatedClipboardChange(bool isAppInitiated)
        {
            _isAppInitiatedClipboardChange = isAppInitiated;
            _logger.LogTrace("ClipboardService: App-initiated change flag set to {IsAppInitiated}", isAppInitiated);
        }


        public void Dispose()
        {
            if (_isDisposed) return;

        // NEW: Flag to prevent infinite loop from app-initiated clipboard changes
        private bool _isAppInitiatedClipboardChange = false;

        /// <summary>
        /// Sets a flag to indicate if the next clipboard change is initiated by the application.
        /// This helps prevent infinite loops when the app modifies the clipboard.
        /// </summary>
        /// <param name="isAppInitiated">True if the change is app-initiated, false otherwise.</param>
        public void SetAppInitiatedClipboardChange(bool isAppInitiated)
        {
            _isAppInitiatedClipboardChange = isAppInitiated;
            _logger.LogTrace("ClipboardService: App-initiated change flag set to {IsAppInitiated}", isAppInitiated);
        }


        public void Dispose()
        {
            if (_isDisposed) return;



        _logger.LogInformation("Clipboard filtering state reset to normal (all filters disabled)");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting clipboard filtering state");
            }
        }

        // NEW: Flag to prevent infinite loop from app-initiated clipboard changes
        private bool _isAppInitiatedClipboardChange = false;

        /// <summary>
        /// Sets a flag to indicate if the next clipboard change is initiated by the application.
        /// This helps prevent infinite loops when the app modifies the clipboard.
        /// </summary>
        /// <param name="isAppInitiated">True if the change is app-initiated, false otherwise.</param>
        public void SetAppInitiatedClipboardChange(bool isAppInitiated)
        {
            _isAppInitiatedClipboardChange = isAppInitiated;
            _logger.LogTrace("ClipboardService: App-initiated change flag set to {IsAppInitiated}", isAppInitiated);
        }


        public void Dispose()
        {
            if (_isDisposed) return;
    }
}
