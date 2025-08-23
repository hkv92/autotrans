using System.Threading.Tasks;
using AutoTrans.Core.Models;

namespace AutoTrans.Core.Interfaces
{
    /// <summary>
    /// Interface cho service quản lý user settings
    /// </summary>
    public interface IUserSettingsService
    {
        /// <summary>
        /// Load user settings từ storage
        /// </summary>
        /// <returns>User settings object</returns>
        Task<UserSettings> LoadSettingsAsync();

        /// <summary>
        /// Save user settings vào storage
        /// </summary>
        /// <param name="settings">Settings cần lưu</param>
        Task SaveSettingsAsync(UserSettings settings);

        /// <summary>
        /// Get default settings
        /// </summary>
        /// <returns>Default user settings</returns>
        UserSettings GetDefaultSettings();

        /// <summary>
        /// Reset settings về default
        /// </summary>
        Task ResetToDefaultAsync();

        /// <summary>
        /// Validate settings trước khi save
        /// </summary>
        /// <param name="settings">Settings cần validate</param>
        /// <returns>True nếu valid</returns>
        bool ValidateSettings(UserSettings settings);

        /// <summary>
        /// Get settings file path
        /// </summary>
        /// <returns>Đường dẫn file settings</returns>
        string GetSettingsFilePath();

        /// <summary>
        /// Check xem settings file có tồn tại không
        /// </summary>
        /// <returns>True nếu file tồn tại</returns>
        bool SettingsFileExists();

        /// <summary>
        /// Backup current settings
        /// </summary>
        Task BackupSettingsAsync();

        /// <summary>
        /// Restore settings từ backup
        /// </summary>
        Task RestoreSettingsFromBackupAsync();

        /// <summary>
        /// Get current language settings (compatible với 3old pattern)
        /// </summary>
        /// <returns>Tuple of (Language1, Language2)</returns>
        (string Language1, string Language2) GetLanguages();

        /// <summary>
        /// Set language settings (compatible với 3old pattern)
        /// </summary>
        /// <param name="language1">Primary language code</param>
        /// <param name="language2">Secondary language code</param>
        Task SetLanguagesAsync(string language1, string language2);
    }
}
