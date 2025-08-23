using System;

namespace AutoTrans.Core.Models
{
    /// <summary>
    /// Cache Entry Model for Settings Cache - Enterprise Architecture
    /// Manages cache metadata and expiration for in-memory settings cache
    /// </summary>
    public class SettingsCacheEntry
    {
        public string Key { get; set; } = string.Empty;
        public UserSettings Settings { get; set; } = new UserSettings();
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ExpiresAt { get; set; } = null;
        public DateTime LastAccessedAt { get; set; } = DateTime.UtcNow;
        public int AccessCount { get; set; } = 0;
        public bool IsDirty { get; set; } = false; // Needs to be saved to file

        /// <summary>
        /// Check if cache entry is expired
        /// </summary>
        public bool IsExpired => ExpiresAt.HasValue && DateTime.UtcNow > ExpiresAt.Value;

        /// <summary>
        /// Update access statistics
        /// </summary>
        public void RecordAccess()
        {
            LastAccessedAt = DateTime.UtcNow;
            AccessCount++;
        }

        /// <summary>
        /// Mark entry as dirty (needs file save)
        /// </summary>
        public void MarkDirty()
        {
            IsDirty = true;
        }

        /// <summary>
        /// Mark entry as clean (saved to file)
        /// </summary>
        public void MarkClean()
        {
            IsDirty = false;
        }

        /// <summary>
        /// Set expiration time
        /// </summary>
        public void SetExpiration(TimeSpan expiry)
        {
            ExpiresAt = DateTime.UtcNow.Add(expiry);
        }

        /// <summary>
        /// Create cache entry with settings
        /// </summary>
        public static SettingsCacheEntry Create(string key, UserSettings settings, TimeSpan? expiry = null)
        {
            var entry = new SettingsCacheEntry
            {
                Key = key,
                Settings = settings.Clone(),
                CreatedAt = DateTime.UtcNow,
                LastAccessedAt = DateTime.UtcNow,
                AccessCount = 1
            };

            if (expiry.HasValue)
                entry.SetExpiration(expiry.Value);

            return entry;
        }
    }
}
