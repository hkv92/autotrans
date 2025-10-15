using System.Windows;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Services;

/// <summary>
/// Lightweight clipboard service
/// </summary>
public class ClipboardService
{
    private readonly ILogger<ClipboardService> _logger;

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
    }

    public async Task<string> GetTextAsync()
    {
        try
        {
            return await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    if (Clipboard.ContainsText())
                    {
                        var text = Clipboard.GetText();
                        _logger.LogDebug("Got clipboard text: {Length} characters", text?.Length ?? 0);
                        return text ?? string.Empty;
                    }
                    return string.Empty;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error getting clipboard text");
                    return string.Empty;
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error accessing clipboard");
            return string.Empty;
        }
    }

    public async Task SetTextAsync(string text)
    {
        try
        {
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    Clipboard.SetText(text);
                    _logger.LogDebug("Set clipboard text: {Length} characters", text?.Length ?? 0);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error setting clipboard text");
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error accessing clipboard");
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
}
