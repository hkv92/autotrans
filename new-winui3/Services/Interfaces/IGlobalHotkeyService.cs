using System;
using System.Threading.Tasks;

namespace AutoTrans.Services
{
    /// <summary>
    /// Interface for global hotkey service
    /// </summary>
    public interface IGlobalHotkeyService
    {
        /// <summary>
        /// Initialize the hotkey service
        /// </summary>
        Task InitializeAsync();

        /// <summary>
        /// Cleanup the hotkey service
        /// </summary>
        Task CleanupAsync();

        /// <summary>
        /// Update translation shortcut
        /// </summary>
        void UpdateTranslationShortcut(string shortcut);

        /// <summary>
        /// Update replace shortcut
        /// </summary>
        void UpdateReplaceShortcut(string shortcut);

        /// <summary>
        /// Event fired when hotkey is pressed
        /// </summary>
        event EventHandler<HotkeyPressedEventArgs> HotkeyPressed;
    }

    /// <summary>
    /// Event args for hotkey pressed
    /// </summary>
    public class HotkeyPressedEventArgs : EventArgs
    {
        public string Shortcut { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}
