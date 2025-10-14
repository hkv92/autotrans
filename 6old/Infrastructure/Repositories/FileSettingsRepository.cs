using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Infrastructure.Repositories
{
    /// <summary>
    /// File-based Settings Repository - Enterprise Architecture
    /// SINGLE RESPONSIBILITY: Only handles file I/O operations
    /// NO business logic, NO validation, NO caching
    /// </summary>
    public class FileSettingsRepository : ISettingsRepository
    {
        private readonly ILogger<FileSettingsRepository> _logger;
        private readonly string _settingsFilePath;
        private readonly string _backupFilePath;
        private readonly object _fileLock = new object();

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        public FileSettingsRepository(ILogger<FileSettingsRepository> logger)
        {
            _logger = logger;

            // Setup file paths
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var appFolder = Path.Combine(appDataPath, "AutoTrans");
            Directory.CreateDirectory(appFolder);

            _settingsFilePath = Path.Combine(appFolder, "user_settings.json");
            _backupFilePath = Path.Combine(appFolder, "user_settings.backup.json");
        }

        /// <summary>
        /// Load settings from file - Pure I/O operation
        /// </summary>
        public async Task<UserSettings> LoadAsync()
        {
            try
            {
                _logger.LogDebug("📁 REPO LOAD: Reading from {Path}", _settingsFilePath);

                if (!File.Exists(_settingsFilePath))
                {
                    _logger.LogDebug("📁 FILE NOT FOUND: {Path}", _settingsFilePath);
                    throw new FileNotFoundException($"Settings file not found: {_settingsFilePath}");
                }

                string json;
                lock (_fileLock)
                {
                    json = File.ReadAllText(_settingsFilePath);
                }

                if (string.IsNullOrWhiteSpace(json))
                {
                    _logger.LogWarning("📁 EMPTY FILE: {Path}", _settingsFilePath);
                    throw new InvalidDataException("Settings file is empty");
                }

                // Log JSON metrics
                var fileInfo = new FileInfo(_settingsFilePath);
                var jsonSize = json.Length;
                _logger.LogDebug("📊 JSON METRICS: Size={JsonSize} chars, File={FileSize} bytes", jsonSize, fileInfo.Length);

                var settings = JsonSerializer.Deserialize<UserSettings>(json, JsonOptions);
                if (settings == null)
                {
                    _logger.LogError("📁 DESERIALIZE FAILED: {Path}", _settingsFilePath);
                    throw new InvalidDataException("Failed to deserialize settings");
                }

                // Log settings properties count (basic count)
                _logger.LogDebug("📊 SETTINGS LOADED: Lang1={Lang1}, Lang2={Lang2}, PopupAutoClose={PopupAutoClose}s",
                    settings.Language1, settings.Language2, settings.PopupAutoCloseSeconds);

                _logger.LogDebug("✅ REPO LOAD SUCCESS: {Path}", _settingsFilePath);
                return settings;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ REPO LOAD ERROR: {Path}", _settingsFilePath);
                throw;
            }
        }

        /// <summary>
        /// Save settings to file - Pure I/O operation
        /// </summary>
        public async Task SaveAsync(UserSettings settings)
        {
            try
            {
                _logger.LogDebug("💾 REPO SAVE: Writing to {Path}", _settingsFilePath);

                // Serialize settings
                var json = JsonSerializer.Serialize(settings, JsonOptions);

                // Log JSON metrics before save
                var jsonSize = json.Length;
                _logger.LogDebug("📊 JSON SERIALIZE: Size={JsonSize} chars, Lang1={Lang1}, Lang2={Lang2}",
                    jsonSize, settings.Language1, settings.Language2);

                // Ensure directory exists
                var directory = Path.GetDirectoryName(_settingsFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Write to file with lock
                lock (_fileLock)
                {
                    File.WriteAllText(_settingsFilePath, json);
                }

                _logger.LogDebug("✅ REPO SAVE SUCCESS: {Path}", _settingsFilePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ REPO SAVE ERROR: {Path}", _settingsFilePath);
                throw;
            }
        }

        /// <summary>
        /// Check if settings file exists
        /// </summary>
        public async Task<bool> ExistsAsync()
        {
            return File.Exists(_settingsFilePath);
        }

        /// <summary>
        /// Create backup of current settings file
        /// </summary>
        public async Task BackupAsync()
        {
            try
            {
                if (File.Exists(_settingsFilePath))
                {
                    lock (_fileLock)
                    {
                        File.Copy(_settingsFilePath, _backupFilePath, overwrite: true);
                    }
                    _logger.LogDebug("✅ BACKUP SUCCESS: {Path}", _backupFilePath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ BACKUP ERROR: {Path}", _backupFilePath);
                throw;
            }
        }

        /// <summary>
        /// Restore settings from backup file
        /// </summary>
        public async Task RestoreFromBackupAsync()
        {
            try
            {
                if (File.Exists(_backupFilePath))
                {
                    lock (_fileLock)
                    {
                        File.Copy(_backupFilePath, _settingsFilePath, overwrite: true);
                    }
                    _logger.LogDebug("✅ RESTORE SUCCESS: {Path}", _settingsFilePath);
                }
                else
                {
                    throw new FileNotFoundException($"Backup file not found: {_backupFilePath}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ RESTORE ERROR: {Path}", _backupFilePath);
                throw;
            }
        }

        /// <summary>
        /// Get the full path to settings file
        /// </summary>
        public string GetFilePath()
        {
            return _settingsFilePath;
        }
    }
}
