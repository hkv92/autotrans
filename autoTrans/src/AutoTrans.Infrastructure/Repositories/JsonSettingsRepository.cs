using System.Text.Json;
using AutoTrans.Domain.Entities;
using AutoTrans.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Infrastructure.Repositories;

/// <summary>
/// JSON-based settings repository
/// Lightweight alternative to complex database solutions
/// </summary>
public class JsonSettingsRepository : ISettingsRepository
{
    private readonly string _filePath;
    private readonly ILogger<JsonSettingsRepository> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    
    public JsonSettingsRepository(ILogger<JsonSettingsRepository> logger, string? customPath = null)
    {
        _logger = logger;
        _filePath = customPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AutoTrans",
            "settings.json");
        
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        
        // Ensure directory exists
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
    
    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                _logger.LogInformation("Settings file not found, creating default settings");
                var defaultSettings = AppSettings.CreateDefault();
                await SaveAsync(defaultSettings, cancellationToken);
                return defaultSettings;
            }
            
            var json = await File.ReadAllTextAsync(_filePath, cancellationToken);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions);
            
            if (settings == null || !settings.IsValid())
            {
                _logger.LogWarning("Invalid settings found, using defaults");
                return AppSettings.CreateDefault();
            }
            
            _logger.LogDebug("Settings loaded successfully from {FilePath}", _filePath);
            return settings;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load settings from {FilePath}", _filePath);
            return AppSettings.CreateDefault();
        }
    }
    
    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!settings.IsValid())
            {
                throw new ArgumentException("Invalid settings provided", nameof(settings));
            }
            
            var json = JsonSerializer.Serialize(settings, _jsonOptions);
            await File.WriteAllTextAsync(_filePath, json, cancellationToken);
            
            _logger.LogDebug("Settings saved successfully to {FilePath}", _filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings to {FilePath}", _filePath);
            throw;
        }
    }
    
    public Task<bool> ExistsAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(File.Exists(_filePath));
    }
    
    public async Task DeleteAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (File.Exists(_filePath))
            {
                File.Delete(_filePath);
                _logger.LogInformation("Settings file deleted: {FilePath}", _filePath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete settings file: {FilePath}", _filePath);
            throw;
        }
    }
}
