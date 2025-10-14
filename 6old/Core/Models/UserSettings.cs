using System;

namespace AutoTrans.Core.Models
{
    /// <summary>
    /// Domain Model for User Settings - Enterprise Architecture
    /// Clean separation from other models, focused on settings data only
    /// </summary>
    public class UserSettings
    {
        // Auto Translation Settings
        public bool IsAutoTranslationEnabled { get; set; } = false;

        // Popup Position Settings - for popup position management
        public bool IsRememberPositionEnabled { get; set; } = false;

        // Language Settings
        public string Language1 { get; set; } = "vi";
        public string Language2 { get; set; } = "en";

        // Keyboard Shortcuts
        public string TranslationShortcut { get; set; } = "Ctrl+Shift+T";
        public string ReplaceShortcut { get; set; } = "Ctrl+Shift+R";

        // Popup Settings
        public int PopupAutoCloseSeconds { get; set; } = 10;



        // Popup Position - for translation popup positioning
        public double PopupLeft { get; set; } = -1; // -1 means center
        public double PopupTop { get; set; } = -1; // -1 means center

        // Popup UI Settings - from 2old design
        public bool PopupIsPinned { get; set; } = false;
        public bool PopupIsLocked { get; set; } = true; // Default locked
        public double PopupWidth { get; set; } = 400;

        /// <summary>
        /// Create a deep copy of settings for cache operations
        /// </summary>
        public UserSettings Clone()
        {
            return new UserSettings
            {
                IsAutoTranslationEnabled = this.IsAutoTranslationEnabled,
                IsRememberPositionEnabled = this.IsRememberPositionEnabled,
                Language1 = this.Language1,
                Language2 = this.Language2,
                TranslationShortcut = this.TranslationShortcut,
                ReplaceShortcut = this.ReplaceShortcut,
                PopupAutoCloseSeconds = this.PopupAutoCloseSeconds,
                PopupLeft = this.PopupLeft,
                PopupTop = this.PopupTop,
                PopupIsPinned = this.PopupIsPinned,
                PopupIsLocked = this.PopupIsLocked,
                PopupWidth = this.PopupWidth
            };
        }

        /// <summary>
        /// Validate settings values for business rules
        /// </summary>
        public bool IsValid()
        {
            // Popup auto-close validation
            if (PopupAutoCloseSeconds < 0 || PopupAutoCloseSeconds > 300)
                return false;

            // Language validation
            if (string.IsNullOrWhiteSpace(Language1) || string.IsNullOrWhiteSpace(Language2))
                return false;

            // Shortcut validation
            if (string.IsNullOrWhiteSpace(TranslationShortcut) || string.IsNullOrWhiteSpace(ReplaceShortcut))
                return false;

            // Popup size validation
            if (PopupWidth < 200 || PopupWidth > 1000)
                return false;

            return true;
        }
    }
}
