using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AutoTrans.Infrastructure.DependencyInjection;

namespace AutoTrans.Infrastructure.Services
{
    /// <summary>
    /// Implementation của IConfigurationService để lưu trữ cấu hình ứng dụng
    /// </summary>
    public class ConfigurationService : IConfigurationService
    {
        private readonly string _configFilePath;
        private readonly Dictionary<string, object> _settings;
        private readonly object _fileLock = new object();

        public ConfigurationService()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var appFolder = Path.Combine(appDataPath, "AutoTrans");
            Directory.CreateDirectory(appFolder);
            _configFilePath = Path.Combine(appFolder, "app_settings.json");

            _settings = LoadSettings();
        }

        public T GetValue<T>(string key, T defaultValue = default!)
        {
            if (_settings.TryGetValue(key, out var value))
            {
                try
                {
                    if (value is JsonElement jsonElement)
                    {
                        return JsonSerializer.Deserialize<T>(jsonElement.GetRawText()) ?? defaultValue;
                    }
                    
                    if (value is T directValue)
                    {
                        return directValue;
                    }

                    // Thử convert type
                    return (T)Convert.ChangeType(value, typeof(T)) ?? defaultValue;
                }
                catch
                {
                    return defaultValue;
                }
            }

            return defaultValue;
        }

        public void SetValue<T>(string key, T value)
        {
            _settings[key] = value!;
        }

        public void Save()
        {
            try
            {
                var json = JsonSerializer.Serialize(_settings, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                lock (_fileLock)
                {
                    File.WriteAllText(_configFilePath, json);
                }
            }
            catch (Exception ex)
            {
                // TODO: Log error
                throw new InvalidOperationException($"Không thể lưu cấu hình: {ex.Message}", ex);
            }
        }

        private Dictionary<string, object> LoadSettings()
        {
            if (!File.Exists(_configFilePath))
            {
                return CreateDefaultSettings();
            }

            try
            {
                lock (_fileLock)
                {
                    var json = File.ReadAllText(_configFilePath);
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        return CreateDefaultSettings();
                    }

                    var settings = JsonSerializer.Deserialize<Dictionary<string, object>>(json);
                    return settings ?? CreateDefaultSettings();
                }
            }
            catch (Exception)
            {
                // File bị corrupt, tạo settings mặc định
                return CreateDefaultSettings();
            }
        }

        private Dictionary<string, object> CreateDefaultSettings()
        {
            var defaultSettings = new Dictionary<string, object>
            {
                { "DefaultSourceLanguage", "auto" },
                { "DefaultTargetLanguage", "vi" },
                { "PreferredEngine", "google" },
                { "AutoDetectLanguage", true },
                { "SaveHistory", true },
                { "MaxHistoryItems", 1000 },
                { "WindowWidth", 800.0 },
                { "WindowHeight", 600.0 },
                { "WindowLeft", 100.0 },
                { "WindowTop", 100.0 },
                { "Theme", "Light" },
                { "FontSize", 14.0 },
                { "AutoTranslate", false },
                { "AutoTranslateDelay", 1000 } // milliseconds
            };

            // Lưu settings mặc định
            try
            {
                Save();
            }
            catch
            {
                // Ignore save errors during initialization
            }

            return defaultSettings;
        }
    }
}
