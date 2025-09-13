using System;
using System.Threading.Tasks;

namespace AutoTrans.Services
{
    /// <summary>
    /// Interface for clipboard service
    /// </summary>
    public interface IClipboardService
    {
        /// <summary>
        /// Start monitoring clipboard changes
        /// </summary>
        Task StartMonitoringAsync();

        /// <summary>
        /// Stop monitoring clipboard changes
        /// </summary>
        Task StopMonitoringAsync();

        /// <summary>
        /// Get current clipboard text
        /// </summary>
        Task<string> GetTextAsync();

        /// <summary>
        /// Set clipboard text
        /// </summary>
        Task SetTextAsync(string text);

        /// <summary>
        /// Event fired when clipboard content changes
        /// </summary>
        event EventHandler<ClipboardChangedEventArgs> ClipboardChanged;
    }

    /// <summary>
    /// Event args for clipboard changed
    /// </summary>
    public class ClipboardChangedEventArgs : EventArgs
    {
        public string Text { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}
