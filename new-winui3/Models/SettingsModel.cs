using System;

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
        /// Target language for translation
        /// </summary>
        public string? TargetLanguage { get; set; } = "vi";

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
}
