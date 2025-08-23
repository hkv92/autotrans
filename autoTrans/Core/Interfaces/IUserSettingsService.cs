using System.Threading.Tasks;
using AutoTrans.Core.Models;

namespace AutoTrans.Core.Interfaces
{
    /// <summary>
    /// Public API for Settings Management - Enterprise Architecture
    /// Provides high-level operations for ViewModels and UI components
    /// </summary>
    public interface ISettingsManager
    {
        // High-level operations for ViewModels
        Task<UserSettings> GetSettingsAsync();
        Task SaveSettingsAsync(UserSettings settings);

        (string Language1, string Language2) GetLanguages();
        Task SetLanguagesAsync(string language1, string language2);

        // Cache management
        Task RefreshCacheAsync();
        void InvalidateCache();

        // Performance monitoring
        bool IsCacheHit { get; }
        TimeSpan LastOperationDuration { get; }

        // Utility methods
        UserSettings GetDefaultSettings();
        Task ResetToDefaultAsync();
        bool ValidateSettings(UserSettings settings);
    }

    /// <summary>
    /// Data Access Layer Interface - Repository Pattern
    /// Handles only file I/O operations, no business logic
    /// </summary>
    public interface ISettingsRepository
    {
        Task<UserSettings> LoadAsync();
        Task SaveAsync(UserSettings settings);
        Task<bool> ExistsAsync();
        Task BackupAsync();
        Task RestoreFromBackupAsync();
        string GetFilePath();
    }

    /// <summary>
    /// Cache Layer Interface - Cache-Aside Pattern
    /// Manages in-memory cache for settings with smart invalidation
    /// </summary>
    public interface ISettingsCacheService
    {
        Task<UserSettings?> GetAsync(string key);
        Task SetAsync(string key, UserSettings settings, TimeSpan? expiry = null);
        Task RemoveAsync(string key);
        Task ClearAsync();
        bool ContainsKey(string key);
        int Count { get; }
    }

    // Legacy interface removed - migration to ISettingsManager completed
}
