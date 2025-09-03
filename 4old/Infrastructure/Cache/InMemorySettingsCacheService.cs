using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Infrastructure.Cache
{
    /// <summary>
    /// In-Memory Settings Cache Service - Enterprise Architecture
    /// SINGLE RESPONSIBILITY: Only handles RAM cache operations
    /// Thread-safe, smart invalidation, performance optimized
    /// </summary>
    public class InMemorySettingsCacheService : ISettingsCacheService
    {
        private readonly ILogger<InMemorySettingsCacheService> _logger;
        private readonly ConcurrentDictionary<string, SettingsCacheEntry> _cache;
        private readonly object _statsLock = new object();

        // Performance statistics
        private int _hitCount = 0;
        private int _missCount = 0;
        private DateTime _lastCleanup = DateTime.UtcNow;

        // Cache configuration
        private static readonly TimeSpan DefaultExpiry = TimeSpan.FromHours(24);
        private static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(30);

        public InMemorySettingsCacheService(ILogger<InMemorySettingsCacheService> logger)
        {
            _logger = logger;
            _cache = new ConcurrentDictionary<string, SettingsCacheEntry>();

            _logger.LogDebug("🧠 CACHE INIT: InMemorySettingsCacheService initialized");
        }

        /// <summary>
        /// Get settings from cache - Cache-Aside Pattern
        /// </summary>
        public async Task<UserSettings?> GetAsync(string key)
        {
            try
            {
                // Cleanup expired entries periodically
                await CleanupExpiredEntriesIfNeeded();

                if (_cache.TryGetValue(key, out var entry))
                {
                    // Check if entry is expired
                    if (entry.IsExpired)
                    {
                        _cache.TryRemove(key, out _);
                        RecordMiss();
                        _logger.LogDebug("🧠 CACHE MISS (EXPIRED): {Key}", key);
                        return null;
                    }

                    // Update access statistics
                    entry.RecordAccess();
                    RecordHit();

                    // Log RAM usage info
                    var ramUsage = GC.GetTotalMemory(false) / 1024 / 1024; // MB
                    _logger.LogDebug("🧠 CACHE HIT: {Key} (Access #{Count}, RAM: {RamUsage}MB)", key, entry.AccessCount, ramUsage);
                    return entry.Settings.Clone(); // Return deep copy for safety
                }

                RecordMiss();
                _logger.LogDebug("🧠 CACHE MISS: {Key}", key);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ CACHE GET ERROR: {Key}", key);
                return null;
            }
        }

        /// <summary>
        /// Set settings in cache with optional expiry
        /// </summary>
        public async Task SetAsync(string key, UserSettings settings, TimeSpan? expiry = null)
        {
            try
            {
                var cacheEntry = SettingsCacheEntry.Create(key, settings, expiry ?? DefaultExpiry);

                _cache.AddOrUpdate(key, cacheEntry, (k, existing) =>
                {
                    // Update existing entry
                    existing.Settings = settings.Clone();
                    existing.MarkDirty();
                    existing.RecordAccess();
                    if (expiry.HasValue)
                        existing.SetExpiration(expiry.Value);
                    return existing;
                });

                // Log cache metrics
                var cacheSize = _cache.Count;
                var ramUsage = GC.GetTotalMemory(false) / 1024 / 1024; // MB
                _logger.LogDebug("🧠 CACHE SET: {Key} (Expires: {Expiry}, Cache entries: {CacheSize}, RAM: {RamUsage}MB)",
                    key, cacheEntry.ExpiresAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "Never", cacheSize, ramUsage);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ CACHE SET ERROR: {Key}", key);
            }
        }

        /// <summary>
        /// Remove specific key from cache
        /// </summary>
        public async Task RemoveAsync(string key)
        {
            try
            {
                if (_cache.TryRemove(key, out var removed))
                {
                    _logger.LogDebug("🧠 CACHE REMOVE: {Key} (Was accessed {Count} times)", key, removed.AccessCount);
                }
                else
                {
                    _logger.LogDebug("🧠 CACHE REMOVE: {Key} (Not found)", key);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ CACHE REMOVE ERROR: {Key}", key);
            }
        }

        /// <summary>
        /// Clear all cache entries
        /// </summary>
        public async Task ClearAsync()
        {
            try
            {
                var count = _cache.Count;
                _cache.Clear();

                lock (_statsLock)
                {
                    _hitCount = 0;
                    _missCount = 0;
                }

                _logger.LogDebug("🧠 CACHE CLEAR: Removed {Count} entries", count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ CACHE CLEAR ERROR");
            }
        }

        /// <summary>
        /// Check if cache contains specific key
        /// </summary>
        public bool ContainsKey(string key)
        {
            if (_cache.TryGetValue(key, out var entry))
            {
                return !entry.IsExpired;
            }
            return false;
        }

        /// <summary>
        /// Get current cache entry count
        /// </summary>
        public int Count => _cache.Count;

        /// <summary>
        /// Record cache hit for statistics
        /// </summary>
        private void RecordHit()
        {
            lock (_statsLock)
            {
                _hitCount++;
            }
        }

        /// <summary>
        /// Record cache miss for statistics
        /// </summary>
        private void RecordMiss()
        {
            lock (_statsLock)
            {
                _missCount++;
            }
        }

        /// <summary>
        /// Get cache hit ratio for monitoring
        /// </summary>
        public double GetHitRatio()
        {
            lock (_statsLock)
            {
                var total = _hitCount + _missCount;
                return total == 0 ? 0.0 : (double)_hitCount / total;
            }
        }

        /// <summary>
        /// Cleanup expired entries if needed (performance optimization)
        /// </summary>
        private async Task CleanupExpiredEntriesIfNeeded()
        {
            if (DateTime.UtcNow - _lastCleanup < CleanupInterval)
                return;

            try
            {
                var expiredKeys = new List<string>();

                foreach (var kvp in _cache)
                {
                    if (kvp.Value.IsExpired)
                    {
                        expiredKeys.Add(kvp.Key);
                    }
                }

                foreach (var key in expiredKeys)
                {
                    _cache.TryRemove(key, out _);
                }

                _lastCleanup = DateTime.UtcNow;

                if (expiredKeys.Count > 0)
                {
                    _logger.LogDebug("🧠 CACHE CLEANUP: Removed {Count} expired entries", expiredKeys.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ CACHE CLEANUP ERROR");
            }
        }

        /// <summary>
        /// Get cache statistics for monitoring
        /// </summary>
        public (int Hits, int Misses, double HitRatio, int Count) GetStatistics()
        {
            lock (_statsLock)
            {
                return (_hitCount, _missCount, GetHitRatio(), Count);
            }
        }
    }
}
