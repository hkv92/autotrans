using System;
using System.Threading.Tasks;
using AutoTrans.Models;

namespace AutoTrans.Services
{
    /// <summary>
    /// Interface for settings service
    /// </summary>
    public interface ISettingsService
    {
        /// <summary>
        /// Load settings from storage
        /// </summary>
        Task<SettingsModel> LoadSettingsAsync();

        /// <summary>
        /// Save settings to storage
        /// </summary>
        Task SaveSettingsAsync();

        /// <summary>
        /// Update a specific setting
        /// </summary>
        void UpdateSetting(string key, object value);

        /// <summary>
        /// Get a setting value
        /// </summary>
        T GetSetting<T>(string key, T defaultValue = default!) where T : notnull;

        /// <summary>
        /// Event fired when settings change
        /// </summary>
        event EventHandler<SettingsChangedEventArgs> SettingsChanged;
    }

    /// <summary>
    /// Event args for settings changed
    /// </summary>
    public class SettingsChangedEventArgs : EventArgs
    {
        public string Key { get; set; } = string.Empty;
        public object? OldValue { get; set; }
        public object? NewValue { get; set; }
    }
}
