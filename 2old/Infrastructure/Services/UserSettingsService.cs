using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Infrastructure.Services
{
    /// <summary>
    /// Implementation của IUserSettingsService để quản lý user settings
    /// </summary>
    public class UserSettingsService : IUserSettingsService
    {
        private readonly ILogger<UserSettingsService> _logger;
        private readonly string _settingsFilePath;
        private readonly object _fileLock = new object();

        public UserSettingsService(ILogger<UserSettingsService> logger)
        {
            _logger = logger;
            
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var appFolder = Path.Combine(appDataPath, "AutoTrans");
            Directory.CreateDirectory(appFolder);
            _settingsFilePath = Path.Combine(appFolder, "user_settings.json");
        }

        public async Task<UserSettings> LoadSettingsAsync()
        {
            try
            {
                if (!File.Exists(_settingsFilePath))
                {
                    _logger.LogInformation("Settings file not found, creating default settings");
                    var defaultSettings = GetDefaultSettings();
                    await SaveSettingsAsync(defaultSettings);
                    return defaultSettings;
                }

                lock (_fileLock)
                {
                    var json = File.ReadAllText(_settingsFilePath);
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        return GetDefaultSettings();
                    }

                    var settings = JsonSerializer.Deserialize<UserSettings>(json);
                    var result = settings ?? GetDefaultSettings();
                    return result;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load user settings");
                return GetDefaultSettings();
            }
        }

        public async Task SaveSettingsAsync(UserSettings settings)
        {
            try
            {
                _logger.LogInformation("💾 SERVICE SAVE: PopupAutoCloseSeconds={Seconds}", settings.PopupAutoCloseSeconds);

                // FIX BUG 2: Validate settings without overwriting entire object
                ValidateSettings(settings);
                _logger.LogInformation("💾 VALIDATION COMPLETE: PopupAutoCloseSeconds={Seconds} after validation", settings.PopupAutoCloseSeconds);

                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                lock (_fileLock)
                {
                    File.WriteAllText(_settingsFilePath, json);
                }

                _logger.LogInformation("💾 FILE WRITTEN: PopupAutoCloseSeconds={Seconds} saved to {Path}", settings.PopupAutoCloseSeconds, _settingsFilePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💾 SAVE FAILED: {Path}", _settingsFilePath);
                throw;
            }
        }

        public UserSettings GetDefaultSettings()
        {
            return new UserSettings
            {
                IsAutoTranslationEnabled = false,
                IsRememberPositionEnabled = false,
                Language1 = "vi",
                Language2 = "en",
                TranslationShortcut = "Ctrl+Shift+T",
                ReplaceShortcut = "Ctrl+Shift+R",
                PopupAutoCloseSeconds = 10,
                LearnedFnKey = null,
                IsFnKeyLearned = false,
                WindowLeft = 100,
                WindowTop = 100,
                PopupLeft = -1,
                PopupTop = -1,
                Theme = "Light",
                FontSize = 14.0,
                Version = "1.0.0"
            };
        }

        public async Task ResetToDefaultAsync()
        {
            try
            {
                var defaultSettings = GetDefaultSettings();
                await SaveSettingsAsync(defaultSettings);
                _logger.LogInformation("Settings reset to default values");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to reset settings to default");
                throw;
            }
        }

        public bool ValidateSettings(UserSettings settings)
        {
            if (settings == null) return false;
            
            // Validate popup auto close seconds (0 = disable auto-close)
            if (settings.PopupAutoCloseSeconds < 0 || settings.PopupAutoCloseSeconds > 300)
            {
                settings.PopupAutoCloseSeconds = 10;
            }

            // Validate font size
            if (settings.FontSize < 8 || settings.FontSize > 24)
            {
                settings.FontSize = 14.0;
            }

            // Validate language codes
            if (string.IsNullOrWhiteSpace(settings.Language1))
            {
                settings.Language1 = "vi";
            }
            if (string.IsNullOrWhiteSpace(settings.Language2))
            {
                settings.Language2 = "en";
            }

            return true;
        }

        public string GetSettingsFilePath()
        {
            return _settingsFilePath;
        }

        public bool SettingsFileExists()
        {
            return File.Exists(_settingsFilePath);
        }

        public async Task BackupSettingsAsync()
        {
            try
            {
                if (File.Exists(_settingsFilePath))
                {
                    var backupPath = _settingsFilePath + ".backup";
                    File.Copy(_settingsFilePath, backupPath, true);
                    _logger.LogInformation($"Settings backed up to {backupPath}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to backup settings");
                throw;
            }
        }

        public async Task RestoreSettingsFromBackupAsync()
        {
            try
            {
                var backupPath = _settingsFilePath + ".backup";
                if (File.Exists(backupPath))
                {
                    File.Copy(backupPath, _settingsFilePath, true);
                    _logger.LogInformation("Settings restored from backup");
                }
                else
                {
                    _logger.LogWarning("No backup file found");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to restore settings from backup");
                throw;
            }
        }

        /// <summary>
        /// Get current settings synchronously (helper method)
        /// </summary>
        /// <returns>Current user settings</returns>
        private UserSettings GetCurrentSettings()
        {
            try
            {
                // Try to load settings synchronously
                if (!File.Exists(_settingsFilePath))
                {
                    return GetDefaultSettings();
                }

                lock (_fileLock)
                {
                    var json = File.ReadAllText(_settingsFilePath);
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        return GetDefaultSettings();
                    }

                    var settings = JsonSerializer.Deserialize<UserSettings>(json);
                    return settings ?? GetDefaultSettings();
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to get current settings, using defaults");
                return GetDefaultSettings();
            }
        }

        /// <summary>
        /// Get current language settings (compatible với 3old pattern)
        /// </summary>
        /// <returns>Tuple of (Language1, Language2)</returns>
        public (string Language1, string Language2) GetLanguages()
        {
            try
            {
                var settings = GetCurrentSettings();
                var lang1 = settings.Language1 ?? "vi";
                var lang2 = settings.Language2 ?? "en";

                _logger.LogDebug("GetLanguages: {Lang1} ↔ {Lang2}", lang1, lang2);
                return (lang1, lang2);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to get languages from settings, using defaults");
                return ("vi", "en"); // Default fallback
            }
        }

        /// <summary>
        /// Set language settings (compatible với 3old pattern)
        /// </summary>
        /// <param name="language1">Primary language code</param>
        /// <param name="language2">Secondary language code</param>
        public async Task SetLanguagesAsync(string language1, string language2)
        {
            try
            {
                var settings = GetCurrentSettings();
                settings.Language1 = language1;
                settings.Language2 = language2;

                await SaveSettingsAsync(settings);
                _logger.LogInformation("Languages updated: {Lang1} ↔ {Lang2}", language1, language2);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set languages: {Lang1} ↔ {Lang2}", language1, language2);
                throw;
            }
        }
    }
}
