namespace AutoTrans.Domain.Interfaces;

/// <summary>
/// Domain interface for clipboard operations
/// Platform-agnostic contract
/// </summary>
public interface IClipboardService
{
    /// <summary>
    /// Gets text from clipboard
    /// </summary>
    Task<string> GetTextAsync();
    
    /// <summary>
    /// Sets text to clipboard
    /// </summary>
    Task SetTextAsync(string text);
    
    /// <summary>
    /// Checks if clipboard contains text
    /// </summary>
    Task<bool> ContainsTextAsync();
    
    /// <summary>
    /// Clears clipboard content
    /// </summary>
    Task ClearAsync();
}
