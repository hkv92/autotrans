using System;
using System.Collections.Generic;

namespace AutoTrans.Models
{
    /// <summary>
    /// Model for application settings
    /// </summary>
    public class SettingsModel
    {
        /// <summary>
        /// Whether auto translation is enabled
        /// </summary>
        public bool IsAutoTranslationEnabled { get; set; } = false;

        /// <summary>
        /// Primary language (Language 1)
        /// </summary>
        public string? PrimaryLanguage { get; set; } = "vi";

        /// <summary>
        /// Secondary language (Language 2)
        /// </summary>
        public string? SecondaryLanguage { get; set; } = "en";

        /// <summary>
        /// Translation shortcut key combination
        /// </summary>
        public string? TranslationShortcut { get; set; } = "Ctrl+Shift+T";

        /// <summary>
        /// Replace shortcut key combination
        /// </summary>
        public string? ReplaceShortcut { get; set; } = "Ctrl+Shift+R";

        /// <summary>
        /// Window position X
        /// </summary>
        public int WindowX { get; set; } = 100;

        /// <summary>
        /// Window position Y
        /// </summary>
        public int WindowY { get; set; } = 100;

        /// <summary>
        /// Window width
        /// </summary>
        public int WindowWidth { get; set; } = 800;

        /// <summary>
        /// Window height
        /// </summary>
        public int WindowHeight { get; set; } = 600;

        /// <summary>
        /// Popup timeout in milliseconds
        /// </summary>
        public int PopupTimeout { get; set; } = 3000;

        /// <summary>
        /// Whether to remember window position
        /// </summary>
        public bool RememberWindowPosition { get; set; } = true;

        /// <summary>
        /// Whether to start with Windows
        /// </summary>
        public bool StartWithWindows { get; set; } = false;

        /// <summary>
        /// Whether to minimize to system tray
        /// </summary>
        public bool MinimizeToTray { get; set; } = true;

        /// <summary>
        /// Translation API provider
        /// </summary>
        public string? TranslationProvider { get; set; } = "Google";

        /// <summary>
        /// API key for translation service (if required)
        /// </summary>
        public string? ApiKey { get; set; }

        /// <summary>
        /// Whether to enable debug logging
        /// </summary>
        public bool EnableDebugLogging { get; set; } = true;

        /// <summary>
        /// Last updated timestamp
        /// </summary>
        public DateTime LastUpdated { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// Language model for ComboBox display
    /// </summary>
    public class LanguageModel
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DisplayName => Name;

        public LanguageModel() { }

        public LanguageModel(string code, string name)
        {
            Code = code;
            Name = name;
        }

        /// <summary>
        /// Get all supported Google Translate languages
        /// </summary>
        public static List<LanguageModel> GetAllLanguages()
        {
            return new List<LanguageModel>
            {
                new("vi", "Việt Nam"),
                new("en", "Anh"),
                new("zh", "Trung Quốc"),
                new("zh-cn", "Trung Quốc Giản thể"),
                new("zh-tw", "Trung Quốc Phồn thể"),
                new("ja", "Nhật Bản"),
                new("ko", "Hàn Quốc"),
                new("fr", "Pháp"),
                new("de", "Đức"),
                new("es", "Tây Ban Nha"),
                new("it", "Ý"),
                new("ru", "Nga"),
                new("pt", "Bồ Đào Nha"),
                new("ar", "Ả Rập"),
                new("hi", "Hindi"),
                new("th", "Thái Lan"),
                new("tr", "Thổ Nhĩ Kỳ"),
                new("pl", "Ba Lan"),
                new("nl", "Hà Lan"),
                new("sv", "Thụy Điển"),
                new("da", "Đan Mạch"),
                new("no", "Na Uy"),
                new("fi", "Phần Lan"),
                new("cs", "Séc"),
                new("hu", "Hungary"),
                new("ro", "Romania"),
                new("bg", "Bulgaria"),
                new("hr", "Croatia"),
                new("sk", "Slovakia"),
                new("sl", "Slovenia"),
                new("et", "Estonia"),
                new("lv", "Latvia"),
                new("lt", "Lithuania"),
                new("el", "Hy Lạp"),
                new("he", "Do Thái"),
                new("uk", "Ukraine"),
                new("be", "Belarus"),
                new("af", "Afrikaans"),
                new("sq", "Albania"),
                new("am", "Amharic"),
                new("hy", "Armenia"),
                new("az", "Azerbaijan"),
                new("eu", "Basque"),
                new("bn", "Bengali"),
                new("bs", "Bosnia"),
                new("ca", "Catalonia"),
                new("ceb", "Cebuano"),
                new("ny", "Chichewa"),
                new("co", "Corsica"),
                new("eo", "Esperanto"),
                new("tl", "Filipino"),
                new("fy", "Frisian"),
                new("gl", "Galicia"),
                new("ka", "Georgia"),
                new("gu", "Gujarati"),
                new("ht", "Haiti"),
                new("ha", "Hausa"),
                new("haw", "Hawaii"),
                new("hmn", "Hmong"),
                new("is", "Iceland"),
                new("ig", "Igbo"),
                new("id", "Indonesia"),
                new("ga", "Ireland"),
                new("jw", "Javanese"),
                new("kn", "Kannada"),
                new("kk", "Kazakhstan"),
                new("km", "Campuchia"),
                new("ku", "Kurdistan"),
                new("ky", "Kyrgyzstan"),
                new("lo", "Lào"),
                new("la", "Latin"),
                new("lb", "Luxembourg"),
                new("mk", "Macedonia"),
                new("mg", "Madagascar"),
                new("ms", "Malaysia"),
                new("ml", "Malayalam"),
                new("mt", "Malta"),
                new("mi", "Maori"),
                new("mr", "Marathi"),
                new("mn", "Mông Cổ"),
                new("my", "Myanmar"),
                new("ne", "Nepal"),
                new("or", "Odia"),
                new("ps", "Pashto"),
                new("fa", "Persian"),
                new("pa", "Punjabi"),
                new("sm", "Samoa"),
                new("gd", "Scots Gaelic"),
                new("sr", "Serbia"),
                new("st", "Sesotho"),
                new("sn", "Shona"),
                new("sd", "Sindhi"),
                new("si", "Sinhala"),
                new("so", "Somalia"),
                new("su", "Sundanese"),
                new("sw", "Swahili"),
                new("tg", "Tajikistan"),
                new("ta", "Tamil"),
                new("te", "Telugu"),
                new("ur", "Urdu"),
                new("ug", "Uyghur"),
                new("uz", "Uzbekistan"),
                new("cy", "Wales"),
                new("xh", "Xhosa"),
                new("yi", "Yiddish"),
                new("yo", "Yoruba"),
                new("zu", "Zulu")
            };
        }
    }
}
