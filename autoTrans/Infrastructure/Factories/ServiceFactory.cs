using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using AutoTrans.Infrastructure.Services;
using AutoTrans.Infrastructure.Repositories;
using AutoTrans.Infrastructure.Utils;
using AutoTrans.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Infrastructure.Factories
{
    /// <summary>
    /// Factory pattern để tạo business services - thay thế DI container
    /// Hybrid approach: Factory cho business services, DI cho global services
    /// </summary>
    public static class ServiceFactory
    {
        private static readonly object _lock = new object();
        private static HttpClient? _sharedHttpClient;
        private static SimpleLogger? _sharedLogger;
        private static ISettingsRepository? _settingsRepository;

        /// <summary>
        /// Simple logger thay thế Serilog - tiết kiệm 13MB RAM
        /// </summary>
        public static SimpleLogger GetLogger()
        {
            if (_sharedLogger == null)
            {
                lock (_lock)
                {
                    _sharedLogger ??= new SimpleLogger();
                }
            }
            return _sharedLogger;
        }

        /// <summary>
        /// Shared HttpClient instance - tiết kiệm 4MB RAM
        /// </summary>
        public static HttpClient GetHttpClient()
        {
            if (_sharedHttpClient == null)
            {
                lock (_lock)
                {
                    if (_sharedHttpClient == null)
                    {
                        _sharedHttpClient = new HttpClient();
                        _sharedHttpClient.DefaultRequestHeaders.Add("User-Agent",
                            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                    }
                }
            }
            return _sharedHttpClient;
        }

        /// <summary>
        /// Settings Repository - direct file I/O thay thế 3-layer cache
        /// </summary>
        public static ISettingsRepository GetSettingsRepository()
        {
            if (_settingsRepository == null)
            {
                lock (_lock)
                {
                    _settingsRepository ??= new FileSettingsRepository(GetLogger());
                }
            }
            return _settingsRepository;
        }

        /// <summary>
        /// Simple Settings Manager - thay thế Enterprise 3-layer architecture
        /// </summary>
        public static SimpleSettingsManager CreateSettingsManager()
        {
            return new SimpleSettingsManager(GetSettingsRepository(), GetLogger());
        }

        /// <summary>
        /// Translation Service với Google provider - Simple approach
        /// </summary>
        public static ITranslationService CreateTranslationService()
        {
            var httpClient = GetHttpClient();
            var logger = GetLogger();

            // Use GoogleTranslationService directly for simple approach
            return new GoogleTranslationService(httpClient);
        }

        /// <summary>
        /// Translation History Service - giảm từ 1000 → 100 items
        /// </summary>
        public static ITranslationHistoryService CreateTranslationHistoryService()
        {
            return new LocalTranslationHistoryService(GetLogger(), maxItems: 100);
        }

        /// <summary>
        /// Language Service - Simple approach
        /// </summary>
        public static ILanguageService CreateLanguageService()
        {
            return new SimpleLanguageService();
        }

        /// <summary>
        /// Text Selection Manager - Simple approach với SimpleLogger
        /// </summary>
        public static TextSelectionManager CreateTextSelectionManager()
        {
            var logger = GetLogger();
            // Tạo wrapper để convert SimpleLogger thành ILogger<TextSelectionManager>
            var typedLogger = new SimpleLoggerWrapper<TextSelectionManager>(logger);
            return new TextSelectionManager(typedLogger);
        }



        /// <summary>
        /// UI Service Integrator với simplified dependencies
        /// NOTE: UIServiceIntegrator vẫn cần ILogger từ DI vì nó là global service
        /// </summary>
        public static UIServiceIntegrator CreateUIServiceIntegrator(
            IShortcutService shortcutService,
            IClipboardService clipboardService,
            IServiceProvider serviceProvider)
        {
            // UIServiceIntegrator cần ILogger<UIServiceIntegrator> từ DI
            var logger = serviceProvider.GetRequiredService<ILogger<UIServiceIntegrator>>();
            var loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();

            var translationService = CreateTranslationService();
            var languageService = CreateLanguageService();
            var settingsManager = CreateSettingsManager();

            return new UIServiceIntegrator(
                logger,
                loggerFactory,
                translationService,
                shortcutService,
                clipboardService,
                languageService,
                settingsManager,
                serviceProvider);
        }

        /// <summary>
        /// Cleanup resources khi app shutdown
        /// </summary>
        public static void Cleanup()
        {
            lock (_lock)
            {
                _sharedHttpClient?.Dispose();
                _sharedHttpClient = null;
                _sharedLogger = null;
                _settingsRepository = null;
            }
        }
    }

    /// <summary>
    /// Simple Logger thay thế Serilog - tiết kiệm 13MB RAM
    /// </summary>
    public class SimpleLogger
    {
        public void LogInformation(string message, params object[] args)
        {
            Console.WriteLine($"[INFO] {DateTime.Now:HH:mm:ss} {string.Format(message, args)}");
        }

        public void LogDebug(string message, params object[] args)
        {
#if DEBUG
            Console.WriteLine($"[DEBUG] {DateTime.Now:HH:mm:ss} {string.Format(message, args)}");
#endif
        }

        public void LogWarning(string message, params object[] args)
        {
            Console.WriteLine($"[WARN] {DateTime.Now:HH:mm:ss} {string.Format(message, args)}");
        }

        public void LogError(string message, params object[] args)
        {
            Console.WriteLine($"[ERROR] {DateTime.Now:HH:mm:ss} {string.Format(message, args)}");
        }

        public void LogError(Exception ex, string message, params object[] args)
        {
            Console.WriteLine($"[ERROR] {DateTime.Now:HH:mm:ss} {string.Format(message, args)}");
            Console.WriteLine($"Exception: {ex.Message}");
        }
    }

    /// <summary>
    /// Simple Settings Manager - thay thế Enterprise 3-layer architecture
    /// Direct file I/O, không cache - tiết kiệm 9MB RAM
    /// </summary>
    public class SimpleSettingsManager : ISettingsManager
    {
        private readonly ISettingsRepository _repository;
        private readonly SimpleLogger _logger;
        private TimeSpan _lastOperationDuration = TimeSpan.Zero;

        public SimpleSettingsManager(ISettingsRepository repository, SimpleLogger logger)
        {
            _repository = repository;
            _logger = logger;
        }

        public async Task<UserSettings> GetSettingsAsync()
        {
            var stopwatch = Stopwatch.StartNew();
            try
            {
                if (await _repository.ExistsAsync())
                {
                    var settings = await _repository.LoadAsync();
                    _logger.LogDebug("Settings loaded from file");
                    return settings;
                }
                else
                {
                    var defaultSettings = GetDefaultSettings();
                    await _repository.SaveAsync(defaultSettings);
                    _logger.LogDebug("Created default settings");
                    return defaultSettings;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load settings, using defaults");
                return GetDefaultSettings();
            }
            finally
            {
                _lastOperationDuration = stopwatch.Elapsed;
            }
        }

        public async Task SaveSettingsAsync(UserSettings settings)
        {
            var stopwatch = Stopwatch.StartNew();
            try
            {
                await _repository.SaveAsync(settings);
                _logger.LogDebug("Settings saved to file");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save settings");
            }
            finally
            {
                _lastOperationDuration = stopwatch.Elapsed;
            }
        }

        public (string Language1, string Language2) GetLanguages()
        {
            // Synchronous version for quick access
            try
            {
                var task = GetSettingsAsync();
                task.Wait(1000); // 1 second timeout
                var settings = task.Result;
                return (settings.Language1, settings.Language2);
            }
            catch
            {
                return ("vi", "en"); // Default fallback
            }
        }

        public async Task SetLanguagesAsync(string language1, string language2)
        {
            var settings = await GetSettingsAsync();
            settings.Language1 = language1;
            settings.Language2 = language2;
            await SaveSettingsAsync(settings);
        }

        // ISettingsManager implementation - simplified versions
        public async Task RefreshCacheAsync()
        {
            // No cache in simple approach - no-op
            await Task.CompletedTask;
        }

        public void InvalidateCache()
        {
            // No cache in simple approach - no-op
        }

        public bool IsCacheHit => false; // Always false for simple approach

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
            var defaultSettings = GetDefaultSettings();
            await SaveSettingsAsync(defaultSettings);
        }

        public bool ValidateSettings(UserSettings settings)
        {
            return settings?.IsValid() ?? false;
        }
    }

    /// <summary>
    /// Simple Language Service - thay thế Enterprise LanguageService
    /// </summary>
    public class SimpleLanguageService : ILanguageService
    {
        private readonly List<LanguageItem> _supportedLanguages;

        public SimpleLanguageService()
        {
            _supportedLanguages = InitializeSupportedLanguages();
        }

        public async Task<List<LanguageItem>> GetSupportedLanguagesAsync()
        {
            await Task.Delay(1); // Minimal async
            return new List<LanguageItem>(_supportedLanguages);
        }

        public async Task<LanguageItem?> GetLanguageByCodeAsync(string languageCode)
        {
            await Task.Delay(1);
            return _supportedLanguages.FirstOrDefault(l => l.Code.Equals(languageCode, StringComparison.OrdinalIgnoreCase));
        }

        public string GetLanguageDisplayName(string languageCode)
        {
            var language = _supportedLanguages.FirstOrDefault(l => l.Code.Equals(languageCode, StringComparison.OrdinalIgnoreCase));
            return language?.Name ?? languageCode;
        }

        public bool IsLanguageSupported(string languageCode)
        {
            return _supportedLanguages.Any(l => l.Code.Equals(languageCode, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<List<LanguageItem>> GetPopularLanguagesAsync()
        {
            await Task.Delay(1);
            var popularCodes = new[] { "vi", "en", "zh-CN", "ja", "ko", "fr", "de", "es", "ru", "th" };
            return _supportedLanguages.Where(l => popularCodes.Contains(l.Code)).ToList();
        }

        public async Task<List<LanguageItem>> SearchLanguagesAsync(string searchTerm)
        {
            await Task.Delay(1);
            if (string.IsNullOrWhiteSpace(searchTerm))
                return new List<LanguageItem>(_supportedLanguages);

            var term = searchTerm.ToLowerInvariant();
            return _supportedLanguages.Where(l =>
                l.Name.ToLowerInvariant().Contains(term) ||
                l.Code.ToLowerInvariant().Contains(term) ||
                l.NativeName.ToLowerInvariant().Contains(term)
            ).ToList();
        }

        public string GetSystemDefaultLanguage()
        {
            try
            {
                var culture = System.Globalization.CultureInfo.CurrentCulture;
                var languageCode = culture.TwoLetterISOLanguageName;

                return languageCode switch
                {
                    "vi" => "vi",
                    "en" => "en",
                    "zh" => "zh-CN",
                    "ja" => "ja",
                    "ko" => "ko",
                    "fr" => "fr",
                    "de" => "de",
                    "es" => "es",
                    "ru" => "ru",
                    "th" => "th",
                    _ => "en"
                };
            }
            catch
            {
                return "en";
            }
        }

        public bool ValidateLanguageCode(string languageCode)
        {
            return !string.IsNullOrWhiteSpace(languageCode) && IsLanguageSupported(languageCode);
        }

        private List<LanguageItem> InitializeSupportedLanguages()
        {
            return new List<LanguageItem>
            {
                new() { Code = "vi", Name = "Tiếng Việt", NativeName = "Tiếng Việt", IsSupported = true },
                new() { Code = "en", Name = "Tiếng Anh", NativeName = "English", IsSupported = true },
                new() { Code = "zh-CN", Name = "Trung(Giản thể)", NativeName = "中文(简体)", IsSupported = true },
                new() { Code = "zh-TW", Name = "Trung(Phồn thể)", NativeName = "中文(繁體)", IsSupported = true },
                new() { Code = "ja", Name = "Nhật", NativeName = "日本語", IsSupported = true },
                new() { Code = "ko", Name = "Hàn Quốc", NativeName = "한국어", IsSupported = true },
                new() { Code = "fr", Name = "Pháp", NativeName = "Français", IsSupported = true },
                new() { Code = "de", Name = "Đức", NativeName = "Deutsch", IsSupported = true },
                new() { Code = "es", Name = "Tây Ban Nha", NativeName = "Español", IsSupported = true },
                new() { Code = "ru", Name = "Nga", NativeName = "Русский", IsSupported = true },
                new() { Code = "th", Name = "Thái", NativeName = "ไทย", IsSupported = true }
            };
        }
    }

    /// <summary>
    /// Wrapper để convert SimpleLogger thành ILogger<T> cho compatibility
    /// </summary>
    public class SimpleLoggerWrapper<T> : ILogger<T>
    {
        private readonly SimpleLogger _logger;

        public SimpleLoggerWrapper(SimpleLogger logger)
        {
            _logger = logger;
        }

        public IDisposable BeginScope<TState>(TState state) => null!;

        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;

        public void Log<TState>(Microsoft.Extensions.Logging.LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var message = formatter(state, exception);
            var level = logLevel switch
            {
                Microsoft.Extensions.Logging.LogLevel.Trace => "TRACE",
                Microsoft.Extensions.Logging.LogLevel.Debug => "DEBUG",
                Microsoft.Extensions.Logging.LogLevel.Information => "INFO",
                Microsoft.Extensions.Logging.LogLevel.Warning => "WARN",
                Microsoft.Extensions.Logging.LogLevel.Error => "ERROR",
                Microsoft.Extensions.Logging.LogLevel.Critical => "CRITICAL",
                _ => "INFO"
            };

            if (exception != null)
            {
                _logger.LogError($"[{level}] {message} - Exception: {exception}");
            }
            else
            {
                _logger.LogInformation($"[{level}] {message}");
            }
        }
    }
}
