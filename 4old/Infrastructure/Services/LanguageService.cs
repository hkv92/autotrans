using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Infrastructure.Services
{
    /// <summary>
    /// Implementation của ILanguageService - tương thích với 3old format
    /// </summary>
    public class LanguageService : ILanguageService
    {
        private readonly ILogger<LanguageService> _logger;
        private readonly List<LanguageItem> _supportedLanguages;

        public LanguageService(ILogger<LanguageService> logger)
        {
            _logger = logger;
            _supportedLanguages = InitializeSupportedLanguages();
        }

        public async Task<List<LanguageItem>> GetSupportedLanguagesAsync()
        {
            await Task.Delay(10); // Simulate async operation
            return new List<LanguageItem>(_supportedLanguages);
        }

        public async Task<LanguageItem?> GetLanguageByCodeAsync(string languageCode)
        {
            await Task.Delay(10);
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
            await Task.Delay(10);
            
            // Return top 10 most popular languages
            var popularCodes = new[] { "vi", "en", "zh-CN", "ja", "ko", "fr", "de", "es", "ru", "th" };
            return _supportedLanguages.Where(l => popularCodes.Contains(l.Code)).ToList();
        }

        public async Task<List<LanguageItem>> SearchLanguagesAsync(string searchTerm)
        {
            await Task.Delay(10);
            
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
                
                // Map some common system languages to our supported codes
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
                    _ => "en" // Default to English
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to get system default language, using English");
                return "en";
            }
        }

        public bool ValidateLanguageCode(string languageCode)
        {
            if (string.IsNullOrWhiteSpace(languageCode))
                return false;

            // Basic validation - should be 2-5 characters, alphanumeric with optional dash
            return languageCode.Length >= 2 && languageCode.Length <= 5 && 
                   languageCode.All(c => char.IsLetterOrDigit(c) || c == '-');
        }

        /// <summary>
        /// Initialize supported languages list - tương thích với 3old format
        /// </summary>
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
                new() { Code = "de", Name = "Đức", NativeName = "Deutsch", IsSupported = true },
                new() { Code = "fr", Name = "Pháp", NativeName = "Français", IsSupported = true },
                new() { Code = "hi", Name = "Hindi", NativeName = "हिन्दी", IsSupported = true },
                new() { Code = "lo", Name = "Lào", NativeName = "ລາວ", IsSupported = true },
                new() { Code = "km", Name = "Campuchia", NativeName = "ខ្មែរ", IsSupported = true },
                new() { Code = "th", Name = "Thái Lan", NativeName = "ไทย", IsSupported = true },
                new() { Code = "ru", Name = "Nga", NativeName = "Русский", IsSupported = true },
                new() { Code = "ar", Name = "Ả Rập", NativeName = "العربية", IsSupported = true },
                new() { Code = "es", Name = "Tây Ban Nha", NativeName = "Español", IsSupported = true },
                new() { Code = "pt", Name = "Bồ Đào Nha", NativeName = "Português", IsSupported = true },
                new() { Code = "it", Name = "Ý", NativeName = "Italiano", IsSupported = true },
                new() { Code = "nl", Name = "Hà Lan", NativeName = "Nederlands", IsSupported = true },
                new() { Code = "sv", Name = "Thụy Điển", NativeName = "Svenska", IsSupported = true },
                new() { Code = "no", Name = "Na Uy", NativeName = "Norsk", IsSupported = true },
                new() { Code = "da", Name = "Đan Mạch", NativeName = "Dansk", IsSupported = true },
                new() { Code = "fi", Name = "Phần Lan", NativeName = "Suomi", IsSupported = true },
                new() { Code = "pl", Name = "Ba Lan", NativeName = "Polski", IsSupported = true },
                new() { Code = "cs", Name = "Séc", NativeName = "Čeština", IsSupported = true },
                new() { Code = "sk", Name = "Slovakia", NativeName = "Slovenčina", IsSupported = true },
                new() { Code = "hu", Name = "Hungary", NativeName = "Magyar", IsSupported = true },
                new() { Code = "ro", Name = "Romania", NativeName = "Română", IsSupported = true },
                new() { Code = "bg", Name = "Bulgaria", NativeName = "Български", IsSupported = true },
                new() { Code = "hr", Name = "Croatia", NativeName = "Hrvatski", IsSupported = true }
            };
        }
    }
}
