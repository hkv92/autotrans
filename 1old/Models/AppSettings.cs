using System;
using System.IO;
using System.Text.Json;

namespace AutoTrans.POC.Models
{
    /// <summary>
    /// App settings model for saving/loading user preferences (Singleton Pattern)
    /// </summary>
    public class AppSettings
    {
        #region Singleton Pattern
        private static AppSettings? _instance;
        private static readonly object _lock = new object();

        /// <summary>
        /// Get singleton instance of AppSettings
        /// </summary>
        public static AppSettings Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            Console.WriteLine("[SINGLETON] 🔄 Creating AppSettings singleton instance...");
                            _instance = LoadFromFile();
                            Console.WriteLine($"[SINGLETON] ✅ Singleton created - AutoTranslation: {_instance.IsAutoTranslationEnabled}");
                            Console.WriteLine($"[SINGLETON] ✅ Singleton created - RememberPosition: {_instance.RememberPopupPosition}");
                            Console.WriteLine($"[SINGLETON] ✅ Singleton created - Language1: {_instance.Language1}, Language2: {_instance.Language2}");
                            Console.WriteLine($"[SINGLETON] ✅ Singleton created - PopupIsPinned: {_instance.PopupIsPinned}, PopupIsLocked: {_instance.PopupIsTextSelectionLocked}");
                        }
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// Private constructor for singleton pattern
        /// </summary>
        [System.Text.Json.Serialization.JsonConstructor]
        private AppSettings() { }
        #endregion

        #region Properties
        public bool IsAutoTranslationEnabled { get; set; } = false;
        public bool RememberPopupPosition { get; set; } = false;
        public string Language1 { get; set; } = "en";
        public string Language2 { get; set; } = "vi";
        public string TranslationShortcut { get; set; } = "Ctrl+Shift+T";
        public string ReplaceShortcut { get; set; } = "Ctrl+Shift+R";
        public bool FnKeyLearned { get; set; } = false;
        public int LearnedFnKey { get; set; } = 0;
        public double PopupPositionX { get; set; } = -1; // -1 means center
        public double PopupPositionY { get; set; } = -1; // -1 means center
        public double PopupWidth { get; set; } = 400; // Default width like 1old
        public int PopupAutoCloseSeconds { get; set; } = 10; // Default 10 seconds like current behavior

        // Popup pin/lock states (Phase 2)
        public bool PopupIsPinned { get; set; } = false; // Default unpinned
        public bool PopupIsTextSelectionLocked { get; set; } = true; // Default locked like 1old
        #endregion

        #region File Path
        private static readonly string SettingsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AutoTrans", "settings.json");
        #endregion

        #region Singleton Methods

        /// <summary>
        /// Load settings from file (Singleton internal method)
        /// </summary>
        private static AppSettings LoadFromFile()
        {
            try
            {
                Console.WriteLine($"[LOAD_FROM_FILE] 🔍 Checking settings file: {SettingsFilePath}");

                if (File.Exists(SettingsFilePath))
                {
                    Console.WriteLine("[LOAD_FROM_FILE] ✅ Settings file exists, reading...");
                    var json = File.ReadAllText(SettingsFilePath);
                    Console.WriteLine($"[LOAD_FROM_FILE] 📄 JSON length: {json.Length} chars");

                    var settings = JsonSerializer.Deserialize<AppSettings>(json);
                    if (settings != null)
                    {
                        Console.WriteLine("[LOAD_FROM_FILE] ✅ Deserialization successful");
                        Console.WriteLine($"[LOAD_FROM_FILE] 📋 Loaded - AutoTranslation: {settings.IsAutoTranslationEnabled}");
                        Console.WriteLine($"[LOAD_FROM_FILE] 📋 Loaded - RememberPosition: {settings.RememberPopupPosition}");
                        Console.WriteLine($"[LOAD_FROM_FILE] 📋 Loaded - Language1: {settings.Language1}, Language2: {settings.Language2}");
                        Console.WriteLine($"[LOAD_FROM_FILE] 📋 Loaded - PopupIsPinned: {settings.PopupIsPinned}, PopupIsLocked: {settings.PopupIsTextSelectionLocked}");
                        return settings;
                    }
                    else
                    {
                        Console.WriteLine("[LOAD_FROM_FILE] ❌ Deserialization returned null, using defaults");
                        return new AppSettings();
                    }
                }
                else
                {
                    Console.WriteLine("[LOAD_FROM_FILE] ⚠️ Settings file not found, creating defaults");
                    return new AppSettings();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LOAD_FROM_FILE] ❌ Exception: {ex.Message}");
                return new AppSettings();
            }
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// Save settings to file
        /// </summary>
        public void Save()
        {
            try
            {
                // Create directory if not exists
                var directory = Path.GetDirectoryName(SettingsFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Serialize and save with invariant culture for consistent number formatting
                var json = JsonSerializer.Serialize(this, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                });

                File.WriteAllText(SettingsFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SETTINGS_SAVE] ❌ Failed to save settings: {ex.Message}");
            }
        }

        /// <summary>
        /// Load settings from file
        /// </summary>
        public static AppSettings Load()
        {
            return Instance;
        }
        #endregion
    }
}
