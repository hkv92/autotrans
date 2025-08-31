using AutoTrans.Domain.Entities;

namespace AutoTrans.Domain.Interfaces;

/// <summary>
/// Domain interface for settings persistence
/// Simple contract for lightweight settings management
/// </summary>
public interface ISettingsRepository
{
    /// <summary>
    /// Loads settings from storage
    /// </summary>
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Saves settings to storage
    /// </summary>
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Checks if settings exist
    /// </summary>
    Task<bool> ExistsAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Deletes all settings
    /// </summary>
    Task DeleteAsync(CancellationToken cancellationToken = default);
}
