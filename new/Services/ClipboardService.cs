using System.Windows;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Services;

/// <summary>
/// Lightweight clipboard service
/// </summary>
public class ClipboardService
{
    private readonly ILogger<ClipboardService> _logger;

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
}
