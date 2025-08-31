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
        private readonly object _logger; // ILogger or SimpleLogger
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

            // Setup file paths in constructor
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var appFolder = Path.Combine(appDataPath, "AutoTrans");
            Directory.CreateDirectory(appFolder);

            _settingsFilePath = Path.Combine(appFolder, "user_settings.json");
            _backupFilePath = Path.Combine(appFolder, "user_settings.backup.json");
        }

        // Constructor cho SimpleLogger (Factory pattern)
        public FileSettingsRepository(object simpleLogger)
        {
            _logger = simpleLogger;

            // Setup file paths in constructor
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var appFolder = Path.Combine(appDataPath, "AutoTrans");
            Directory.CreateDirectory(appFolder);

            _settingsFilePath = Path.Combine(appFolder, "user_settings.json");
            _backupFilePath = Path.Combine(appFolder, "user_settings.backup.json");
        }

        // Helper methods để hỗ trợ cả ILogger và SimpleLogger
        private void LogDebug(string message)
        {
            if (_logger is ILogger<FileSettingsRepository> iLogger)
                iLogger.LogDebug(message);
            else if (_logger is AutoTrans.Infrastructure.Factories.SimpleLogger simpleLogger)
                simpleLogger.LogDebug(message);
        }

        private void LogWarning(string message)
        {
            if (_logger is ILogger<FileSettingsRepository> iLogger)
                iLogger.LogWarning(message);
            else if (_logger is AutoTrans.Infrastructure.Factories.SimpleLogger simpleLogger)
                simpleLogger.LogWarning(message);
        }

        private void LogError(string message)
        {
            if (_logger is ILogger<FileSettingsRepository> iLogger)
                iLogger.LogError(message);
            else if (_logger is AutoTrans.Infrastructure.Factories.SimpleLogger simpleLogger)
                simpleLogger.LogError(message);
        }

        private void LogError(Exception ex, string message)
        {
            if (_logger is ILogger<FileSettingsRepository> iLogger)
                iLogger.LogError(ex, message);
            else if (_logger is AutoTrans.Infrastructure.Factories.SimpleLogger simpleLogger)
                simpleLogger.LogError(ex, message);
        }

        /// <summary>
        /// Load settings from file - Pure I/O operation
        /// </summary>
        public async Task<UserSettings> LoadAsync()
        {
            try
            {
                LogDebug($"📁 REPO LOAD: Reading from {_settingsFilePath}");

                if (!File.Exists(_settingsFilePath))
                {
                    LogDebug($"📁 FILE NOT FOUND: {_settingsFilePath}");
                    throw new FileNotFoundException($"Settings file not found: {_settingsFilePath}");
                }

                string json;
                lock (_fileLock)
                {
                    json = File.ReadAllText(_settingsFilePath);
                }

                if (string.IsNullOrWhiteSpace(json))
                {
                    LogWarning($"📁 EMPTY FILE: {_settingsFilePath}");
                    throw new InvalidDataException("Settings file is empty");
                }

                // Log JSON metrics
                var fileInfo = new FileInfo(_settingsFilePath);
                var jsonSize = json.Length;
                LogDebug($"📊 JSON METRICS: Size={jsonSize} chars, File={fileInfo.Length} bytes");

                var settings = JsonSerializer.Deserialize<UserSettings>(json, JsonOptions);
                if (settings == null)
                {
                    LogError($"📁 DESERIALIZE FAILED: {_settingsFilePath}");
                    throw new InvalidDataException("Failed to deserialize settings");
                }

                // Log settings properties count (basic count)
                LogDebug($"📊 SETTINGS LOADED: Lang1={settings.Language1}, Lang2={settings.Language2}, PopupAutoClose={settings.PopupAutoCloseSeconds}s");

                LogDebug($"✅ REPO LOAD SUCCESS: {_settingsFilePath}");
                return settings;
            }
            catch (Exception ex)
            {
                LogError(ex, $"❌ REPO LOAD ERROR: {_settingsFilePath}");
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
                LogDebug($"💾 REPO SAVE: Writing to {_settingsFilePath}");

                // Serialize settings
                var json = JsonSerializer.Serialize(settings, JsonOptions);

                // Log JSON metrics before save
                var jsonSize = json.Length;
                LogDebug($"📊 JSON SERIALIZE: Size={jsonSize} chars, Lang1={settings.Language1}, Lang2={settings.Language2}");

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

                LogDebug($"✅ REPO SAVE SUCCESS: {_settingsFilePath}");
            }
            catch (Exception ex)
            {
                LogError(ex, $"❌ REPO SAVE ERROR: {_settingsFilePath}");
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
                    LogDebug($"✅ BACKUP SUCCESS: {_backupFilePath}");
                }
            }
            catch (Exception ex)
            {
                LogError(ex, $"❌ BACKUP ERROR: {_backupFilePath}");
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
                    LogDebug($"✅ RESTORE SUCCESS: {_settingsFilePath}");
                }
                else
                {
                    throw new FileNotFoundException($"Backup file not found: {_backupFilePath}");
                }
            }
            catch (Exception ex)
            {
                LogError(ex, $"❌ RESTORE ERROR: {_backupFilePath}");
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
