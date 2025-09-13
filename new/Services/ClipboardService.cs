using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Windows.ApplicationModel.DataTransfer;

namespace AutoTrans.Services;

/// <summary>
/// WinUI 3 Clipboard service - migrated from WPF
/// </summary>
public class ClipboardService
{
    private readonly ILogger<ClipboardService> _logger;
    private readonly DispatcherQueue _dispatcherQueue;

    // Windows API for sending keystrokes
    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    // Virtual key codes
    private const int VK_CONTROL = 0x11;
    private const int VK_C = 0x43;
    private const int VK_V = 0x56;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    public ClipboardService(ILogger<ClipboardService> logger)
    {
        _logger = logger;
        // Get DispatcherQueue from current thread (UI thread)
        _dispatcherQueue = DispatcherQueue.GetForCurrentThread();
    }

    public async Task<string> GetTextAsync()
    {
        try
        {
            var tcs = new TaskCompletionSource<string>();
            
            _dispatcherQueue.TryEnqueue(() =>
            {
                try
                {
                    // WinUI 3 uses Windows.ApplicationModel.DataTransfer.Clipboard
                    var dataPackageView = Clipboard.GetContent();
                    
                    if (dataPackageView.Contains(StandardDataFormats.Text))
                    {
                        // Get text asynchronously
                        var textTask = dataPackageView.GetTextAsync().AsTask();
                        textTask.ContinueWith(task =>
                        {
                            if (task.IsCompletedSuccessfully)
                            {
                                var text = task.Result ?? string.Empty;
                                _logger.LogDebug("📋 CLIPBOARD: Got text ({Length} characters)", text.Length);
                                tcs.SetResult(text);
                            }
                            else
                            {
                                _logger.LogError("📋 CLIPBOARD: Failed to get text from clipboard");
                                tcs.SetResult(string.Empty);
                            }
                        });
                    }
                    else
                    {
                        _logger.LogDebug("📋 CLIPBOARD: No text content available");
                        tcs.SetResult(string.Empty);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "📋 CLIPBOARD: Error getting clipboard text");
                    tcs.SetResult(string.Empty);
                }
            });

            return await tcs.Task;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "📋 CLIPBOARD: Error accessing clipboard");
            return string.Empty;
        }
    }

    public async Task SetTextAsync(string text)
    {
        try
        {
            var tcs = new TaskCompletionSource<bool>();
            
            _dispatcherQueue.TryEnqueue(() =>
            {
                try
                {
                    // WinUI 3 clipboard API
                    var dataPackage = new DataPackage();
                    dataPackage.SetText(text);
                    Clipboard.SetContent(dataPackage);
                    
                    _logger.LogDebug("📋 CLIPBOARD: Set text ({Length} characters)", text?.Length ?? 0);
                    tcs.SetResult(true);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "📋 CLIPBOARD: Error setting clipboard text");
                    tcs.SetResult(false);
                }
            });

            await tcs.Task;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "📋 CLIPBOARD: Error accessing clipboard");
        }
    }

    /// <summary>
    /// Send Ctrl+C to copy selected text using Windows API
    /// </summary>
    public async Task SendCopyCommandAsync()
    {
        try
        {
            _logger.LogDebug("🔄 COPY: Sending Ctrl+C to copy selected text");

            await Task.Run(() =>
            {
                // Press Ctrl+C
                keybd_event(VK_CONTROL, 0, 0, UIntPtr.Zero);
                keybd_event(VK_C, 0, 0, UIntPtr.Zero);

                // Release C then Ctrl
                keybd_event(VK_C, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            });

            _logger.LogDebug("✅ COPY: Ctrl+C sent successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ COPY: Error sending Ctrl+C");
        }
    }

    /// <summary>
    /// Send Ctrl+V to paste clipboard content using Windows API
    /// </summary>
    public async Task SendPasteCommandAsync()
    {
        try
        {
            _logger.LogDebug("🔄 PASTE: Sending Ctrl+V to paste clipboard content");

            await Task.Run(() =>
            {
                // Press Ctrl+V
                keybd_event(VK_CONTROL, 0, 0, UIntPtr.Zero);
                keybd_event(VK_V, 0, 0, UIntPtr.Zero);

                // Release V then Ctrl
                keybd_event(VK_V, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            });

            _logger.LogDebug("✅ PASTE: Ctrl+V sent successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ PASTE: Error sending Ctrl+V");
        }
    }

    /// <summary>
    /// Wait for clipboard to contain text (with timeout)
    /// </summary>
    public async Task<string> WaitForClipboardTextAsync(int timeoutMs = 1000)
    {
        var startTime = DateTime.UtcNow;
        
        while ((DateTime.UtcNow - startTime).TotalMilliseconds < timeoutMs)
        {
            var text = await GetTextAsync();
            if (!string.IsNullOrEmpty(text))
            {
                _logger.LogDebug("📋 CLIPBOARD: Got text after {Duration}ms wait", 
                    (DateTime.UtcNow - startTime).TotalMilliseconds);
                return text;
            }
            
            await Task.Delay(50); // Check every 50ms
        }
        
        _logger.LogWarning("📋 CLIPBOARD: Timeout waiting for clipboard text ({TimeoutMs}ms)", timeoutMs);
        return string.Empty;
    }

    /// <summary>
    /// Copy selected text and return it
    /// </summary>
    public async Task<string> CopySelectedTextAsync()
    {
        try
        {
            _logger.LogDebug("🔄 COPY: Starting copy selected text operation");
            
            // Send Ctrl+C to copy selected text
            await SendCopyCommandAsync();
            
            // Wait a bit for clipboard to be populated
            await Task.Delay(100);
            
            // Get the copied text
            var text = await WaitForClipboardTextAsync(1000);
            
            if (!string.IsNullOrEmpty(text))
            {
                _logger.LogInformation("✅ COPY: Successfully copied selected text ({Length} characters)", text.Length);
            }
            else
            {
                _logger.LogWarning("⚠️ COPY: No text was copied (selection might be empty)");
            }
            
            return text;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ COPY: Error copying selected text");
            return string.Empty;
        }
    }
}
