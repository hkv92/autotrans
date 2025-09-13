using System;
using System.Threading.Tasks;

namespace AutoTrans.Services
{
    /// <summary>
    /// Interface for system tray service
    /// </summary>
    public interface ISystemTrayService
    {
        /// <summary>
        /// Initialize the system tray
        /// </summary>
        Task InitializeAsync();

        /// <summary>
        /// Cleanup the system tray
        /// </summary>
        Task CleanupAsync();

        /// <summary>
        /// Show the system tray icon
        /// </summary>
        void Show();

        /// <summary>
        /// Hide the system tray icon
        /// </summary>
        void Hide();

        /// <summary>
        /// Update the tray icon tooltip
        /// </summary>
        void UpdateTooltip(string tooltip);

        /// <summary>
        /// Event fired when tray icon is clicked
        /// </summary>
        event EventHandler TrayIconClicked;
    }
}
