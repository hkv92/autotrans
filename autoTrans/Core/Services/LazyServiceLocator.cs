using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using AutoTrans.Infrastructure.Services;

namespace AutoTrans.Core.Services
{
    /// <summary>
    /// Simple Service Locator with Lazy Loading for RAM optimization
    /// Services are only created when first accessed
    /// </summary>
    public class LazyServiceLocator
    {
        private static LazyServiceLocator? _instance;
        private readonly Dictionary<Type, Lazy<object>> _services;
        private readonly ILoggerFactory _loggerFactory;

        public static LazyServiceLocator Instance => _instance ??= new LazyServiceLocator();

        private LazyServiceLocator()
        {
            _loggerFactory = NullLoggerFactory.Instance;
            _services = new Dictionary<Type, Lazy<object>>();
            RegisterServices();
        }

        private void RegisterServices()
        {
            // Lazy registration - services created only when accessed
            _services[typeof(ISettingsManager)] = new Lazy<object>(() => 
                new SimpleSettingsManager(_loggerFactory.CreateLogger<SimpleSettingsManager>()));

            _services[typeof(ILanguageService)] = new Lazy<object>(() => 
                new LanguageService(_loggerFactory.CreateLogger<LanguageService>()));

            _services[typeof(IShortcutService)] = new Lazy<object>(() => 
                new ShortcutService(_loggerFactory.CreateLogger<ShortcutService>()));

            _services[typeof(ITranslationService)] = new Lazy<object>(() => 
                new MockTranslationService());

            _services[typeof(IClipboardService)] = new Lazy<object>(() => 
                new ClipboardService(_loggerFactory.CreateLogger<ClipboardService>()));
        }

        public T GetService<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out var lazyService))
            {
                return (T)lazyService.Value;
            }
            
            throw new InvalidOperationException($"Service {typeof(T).Name} not registered");
        }

        public bool IsServiceCreated<T>()
        {
            return _services.TryGetValue(typeof(T), out var lazyService) && lazyService.IsValueCreated;
        }

        public void Reset()
        {
            _services.Clear();
            RegisterServices();
        }
    }

    /// <summary>
    /// Simple Settings Manager - replaces 3-layer enterprise architecture
    /// Direct file access with minimal overhead
    /// </summary>
    public class SimpleSettingsManager : ISettingsManager
    {
        private readonly ILogger<SimpleSettingsManager> _logger;
        private readonly string _settingsFile;
        private UserSettings? _cachedSettings;
        private bool _lastOperationWasCacheHit = false;
        private TimeSpan _lastOperationDuration = TimeSpan.Zero;

        public SimpleSettingsManager(ILogger<SimpleSettingsManager> logger)
        {
            _logger = logger;
            _settingsFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");
        }

        // ISettingsManager implementation - simplified versions
        public async Task<UserSettings> GetSettingsAsync()
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            if (_cachedSettings != null)
            {
                _lastOperationWasCacheHit = true;
                _lastOperationDuration = stopwatch.Elapsed;
                return _cachedSettings;
            }

            _lastOperationWasCacheHit = false;

            if (File.Exists(_settingsFile))
            {
                try
                {
                    var json = await File.ReadAllTextAsync(_settingsFile);
                    _cachedSettings = System.Text.Json.JsonSerializer.Deserialize<UserSettings>(json) ?? GetDefaultSettings();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to load settings, using defaults");
                    _cachedSettings = GetDefaultSettings();
                }
            }
            else
            {
                _cachedSettings = GetDefaultSettings();
            }

            _lastOperationDuration = stopwatch.Elapsed;
            return _cachedSettings;
        }

        public async Task SaveSettingsAsync(UserSettings settings)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                var json = System.Text.Json.JsonSerializer.Serialize(settings, new System.Text.Json.JsonSerializerOptions
                {
                    WriteIndented = true
                });
                await File.WriteAllTextAsync(_settingsFile, json);
                _cachedSettings = settings;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save settings");
            }

            _lastOperationDuration = stopwatch.Elapsed;
        }

        public (string Language1, string Language2) GetLanguages()
        {
            var settings = _cachedSettings ?? GetDefaultSettings();
            return (settings.Language1, settings.Language2);
        }

        public async Task SetLanguagesAsync(string language1, string language2)
        {
            var settings = await GetSettingsAsync();
            settings.Language1 = language1;
            settings.Language2 = language2;
            await SaveSettingsAsync(settings);
        }

        public async Task RefreshCacheAsync()
        {
            _cachedSettings = null;
            await GetSettingsAsync();
        }

        public void InvalidateCache()
        {
            _cachedSettings = null;
        }

        public bool IsCacheHit => _lastOperationWasCacheHit;
        public TimeSpan LastOperationDuration => _lastOperationDuration;

        public UserSettings GetDefaultSettings()
        {
            return new UserSettings
            {
                IsRememberPositionEnabled = false,
                Language1 = "vi",
                Language2 = "en",
                TranslationShortcut = "Ctrl+Shift+T",
                ReplaceShortcut = "Ctrl+Shift+R",
                PopupAutoCloseSeconds = 10,
                PopupLeft = -1,
                PopupTop = -1,
                PopupIsPinned = false,
                PopupIsLocked = true,
                PopupWidth = 400
            };
        }

        public async Task ResetToDefaultAsync()
        {
            await SaveSettingsAsync(GetDefaultSettings());
        }

        public bool ValidateSettings(UserSettings settings)
        {
            return settings != null &&
                   !string.IsNullOrEmpty(settings.Language1) &&
                   !string.IsNullOrEmpty(settings.Language2);
        }
    }
}
