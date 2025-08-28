using System;
using System.Diagnostics;
using System.Threading.Tasks;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Core.Services
{
    /// <summary>
    /// Settings Manager - Enterprise Architecture Business Logic Layer
    /// ORCHESTRATES: Repository + Cache + Business Logic + Validation
    /// PUBLIC API for ViewModels and UI components
    /// </summary>
    public class SettingsManager : ISettingsManager
    {
        private readonly ISettingsRepository _repository;
        private readonly ISettingsCacheService _cache;
        private readonly ILogger<SettingsManager> _logger;

        // Performance monitoring
        private bool _lastOperationWasCacheHit = false;
        private TimeSpan _lastOperationDuration = TimeSpan.Zero;

        // Cache key constant
        private const string SETTINGS_CACHE_KEY = "user_settings";

        // Default cache expiry
        private static readonly TimeSpan CacheExpiry = TimeSpan.FromHours(24);

        public SettingsManager(
            ISettingsRepository repository,
            ISettingsCacheService cache,
            ILogger<SettingsManager> logger)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            _logger.LogDebug("🎯 MANAGER INIT: SettingsManager initialized with Repository + Cache");
        }

        /// <summary>
        /// Get settings with Cache-First strategy - Main public API
        /// </summary>
        public async Task<UserSettings> GetSettingsAsync()
        {
            var stopwatch = Stopwatch.StartNew();

            try
            {
                _logger.LogDebug("🎯 MANAGER GET: Starting settings retrieval");

                // Step 1: Try cache first (Cache-Aside Pattern)
                var cachedSettings = await _cache.GetAsync(SETTINGS_CACHE_KEY);
                if (cachedSettings != null)
                {
                    _lastOperationWasCacheHit = true;
                    _lastOperationDuration = stopwatch.Elapsed;

                    var ramUsage = GC.GetTotalMemory(false) / 1024 / 1024; // MB
                    _logger.LogDebug("🎯 MANAGER GET SUCCESS (CACHE): Retrieved from cache in {Duration}ms (RAM: {RamUsage}MB)",
                        stopwatch.ElapsedMilliseconds, ramUsage);
                    return cachedSettings;
                }

                // Step 2: Cache miss - load from repository
                _logger.LogDebug("🎯 CACHE MISS: Loading from repository");
                _lastOperationWasCacheHit = false;

                UserSettings settings;

                // Check if file exists
                if (await _repository.ExistsAsync())
                {
                    // Load from file
                    settings = await _repository.LoadAsync();
                    _logger.LogDebug("🎯 LOADED FROM FILE: Settings retrieved from repository");
                }
                else
                {
                    // Create default settings
                    settings = GetDefaultSettings();
                    _logger.LogDebug("🎯 CREATED DEFAULT: Using default settings");

                    // Save defaults to file for next time
                    await _repository.SaveAsync(settings);
                    _logger.LogDebug("🎯 SAVED DEFAULT: Default settings saved to file");
                }

                // Step 3: Validate and fix settings
                if (!ValidateSettings(settings))
                {
                    _logger.LogWarning("🎯 VALIDATION FAILED: Settings invalid, applying fixes");
                    settings = ApplyValidationFixes(settings);

                    // Save corrected settings
                    await _repository.SaveAsync(settings);
                    _logger.LogDebug("🎯 VALIDATION FIXED: Corrected settings saved");
                }

                // Step 4: Cache the settings for next time
                await _cache.SetAsync(SETTINGS_CACHE_KEY, settings, CacheExpiry);
                _logger.LogDebug("🎯 CACHED: Settings stored in cache");

                _lastOperationDuration = stopwatch.Elapsed;
                _logger.LogDebug("🎯 MANAGER GET SUCCESS (REPO): Retrieved from repository in {Duration}ms",
                    stopwatch.ElapsedMilliseconds);

                return settings;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ MANAGER GET ERROR: Failed to retrieve settings");

                // Fallback to defaults
                var defaultSettings = GetDefaultSettings();
                _lastOperationDuration = stopwatch.Elapsed;
                _lastOperationWasCacheHit = false;

                return defaultSettings;
            }
        }

        /// <summary>
        /// Save settings with Write-Through cache strategy
        /// </summary>
        public async Task SaveSettingsAsync(UserSettings settings)
        {
            var stopwatch = Stopwatch.StartNew();

            try
            {
                _logger.LogDebug("🎯 MANAGER SAVE: Starting settings save");

                // Step 1: Validate settings before save
                if (!ValidateSettings(settings))
                {
                    _logger.LogWarning("🎯 SAVE VALIDATION FAILED: Applying fixes before save");
                    settings = ApplyValidationFixes(settings);
                }

                // Step 2: Save to repository first (Write-Through pattern)
                await _repository.SaveAsync(settings);
                _logger.LogDebug("🎯 SAVED TO REPO: Settings saved to file");

                // Step 3: Update cache (Write-Through pattern)
                await _cache.SetAsync(SETTINGS_CACHE_KEY, settings, CacheExpiry);
                _logger.LogDebug("🎯 UPDATED CACHE: Settings updated in cache");

                _lastOperationDuration = stopwatch.Elapsed;
                _lastOperationWasCacheHit = false; // This was a write operation

                var ramUsage = GC.GetTotalMemory(false) / 1024 / 1024; // MB
                _logger.LogDebug("🎯 MANAGER SAVE SUCCESS: Completed in {Duration}ms (RAM: {RamUsage}MB)",
                    stopwatch.ElapsedMilliseconds, ramUsage);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ MANAGER SAVE ERROR: Failed to save settings");

                // Invalidate cache on save failure to ensure consistency
                await _cache.RemoveAsync(SETTINGS_CACHE_KEY);
                _logger.LogDebug("🎯 CACHE INVALIDATED: Removed from cache due to save failure");

                throw; // Re-throw to let caller handle
            }
        }



        /// <summary>
        /// Get languages tuple for backward compatibility
        /// </summary>
        public (string Language1, string Language2) GetLanguages()
        {
            try
            {
                // This is a synchronous method for backward compatibility
                // We'll use GetAwaiter().GetResult() carefully here
                var settings = GetSettingsAsync().GetAwaiter().GetResult();
                return (settings.Language1, settings.Language2);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ MANAGER GET LANGUAGES ERROR");
                return ("vi", "en"); // Safe defaults
            }
        }

        /// <summary>
        /// Set languages asynchronously
        /// </summary>
        public async Task SetLanguagesAsync(string language1, string language2)
        {
            try
            {
                _logger.LogDebug("🎯 MANAGER SET LANGUAGES: {Lang1} -> {Lang2}", language1, language2);

                var settings = await GetSettingsAsync();
                settings.Language1 = language1 ?? "vi";
                settings.Language2 = language2 ?? "en";

                await SaveSettingsAsync(settings);

                _logger.LogDebug("🎯 MANAGER SET LANGUAGES SUCCESS");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ MANAGER SET LANGUAGES ERROR");
                throw;
            }
        }

        /// <summary>
        /// Refresh cache by invalidating and reloading
        /// </summary>
        public async Task RefreshCacheAsync()
        {
            try
            {
                _logger.LogDebug("🎯 MANAGER REFRESH CACHE: Invalidating cache");

                await _cache.RemoveAsync(SETTINGS_CACHE_KEY);

                // Trigger reload which will repopulate cache
                await GetSettingsAsync();

                _logger.LogDebug("🎯 MANAGER REFRESH CACHE SUCCESS");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ MANAGER REFRESH CACHE ERROR");
                throw;
            }
        }

        /// <summary>
        /// Invalidate cache manually
        /// </summary>
        public void InvalidateCache()
        {
            try
            {
                _cache.RemoveAsync(SETTINGS_CACHE_KEY).GetAwaiter().GetResult();
                _logger.LogDebug("🎯 MANAGER INVALIDATE CACHE SUCCESS");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ MANAGER INVALIDATE CACHE ERROR");
            }
        }

        /// <summary>
        /// Performance monitoring - was last operation a cache hit?
        /// </summary>
        public bool IsCacheHit => _lastOperationWasCacheHit;

        /// <summary>
        /// Performance monitoring - duration of last operation
        /// </summary>
        public TimeSpan LastOperationDuration => _lastOperationDuration;

        /// <summary>
        /// Get default settings - business logic
        /// </summary>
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
                PopupLeft = -1, // -1 means center
                PopupTop = -1,  // -1 means center
                PopupIsPinned = false,
                PopupIsLocked = true,
                PopupWidth = 400
            };
        }

        /// <summary>
        /// Reset settings to default values
        /// </summary>
        public async Task ResetToDefaultAsync()
        {
            try
            {
                _logger.LogDebug("🎯 MANAGER RESET: Resetting to default settings");

                var defaultSettings = GetDefaultSettings();
                await SaveSettingsAsync(defaultSettings);

                _logger.LogDebug("🎯 MANAGER RESET SUCCESS");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ MANAGER RESET ERROR");
                throw;
            }
        }

        /// <summary>
        /// Validate settings - business rules
        /// </summary>
        public bool ValidateSettings(UserSettings settings)
        {
            if (settings == null) return false;

            // Use the validation method from UserSettings
            return settings.IsValid();
        }

        /// <summary>
        /// Apply validation fixes to invalid settings
        /// </summary>
        private UserSettings ApplyValidationFixes(UserSettings settings)
        {
            if (settings == null)
                return GetDefaultSettings();

            // Fix popup auto-close seconds
            if (settings.PopupAutoCloseSeconds < 0 || settings.PopupAutoCloseSeconds > 300)
            {
                settings.PopupAutoCloseSeconds = 10;
                _logger.LogDebug("🔧 VALIDATION FIX: PopupAutoCloseSeconds reset to 10");
            }

            // Fix languages
            if (string.IsNullOrWhiteSpace(settings.Language1))
            {
                settings.Language1 = "vi";
                _logger.LogDebug("🔧 VALIDATION FIX: Language1 reset to 'vi'");
            }
            if (string.IsNullOrWhiteSpace(settings.Language2))
            {
                settings.Language2 = "en";
                _logger.LogDebug("🔧 VALIDATION FIX: Language2 reset to 'en'");
            }

            // Allow empty shortcuts - don't auto-fix
            // Users can explicitly set empty shortcuts to disable them
            if (settings.TranslationShortcut == null)
            {
                settings.TranslationShortcut = string.Empty;
                _logger.LogDebug("🔧 VALIDATION FIX: TranslationShortcut null -> empty string");
            }
            if (settings.ReplaceShortcut == null)
            {
                settings.ReplaceShortcut = string.Empty;
                _logger.LogDebug("🔧 VALIDATION FIX: ReplaceShortcut null -> empty string");
            }

            // Fix popup width
            if (settings.PopupWidth < 200 || settings.PopupWidth > 1000)
            {
                settings.PopupWidth = 400;
                _logger.LogDebug("🔧 VALIDATION FIX: PopupWidth reset to 400");
            }

            return settings;
        }
    }
}
