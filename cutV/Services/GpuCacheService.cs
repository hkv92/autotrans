using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Serilog;

namespace cutV.Services
{
    /// <summary>
    /// Service để cache GPU detection results
    /// </summary>
    public class GpuCacheService
    {
        private static readonly ILogger Logger = Log.ForContext<GpuCacheService>();
        private const string CacheFileName = "cache.json";
        private const int CacheExpiryHours = 24 * 30; // 1 tháng
        private readonly string _cachePath;

        public GpuCacheService()
        {
            // Place cache at repo "new" folder like before: new/cache.json
            // BaseDirectory: .../new/bin/Debug/net8.0-windows/
            // Go up 3 levels to reach .../new
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var newDir = Directory.GetParent(baseDir)?.Parent?.Parent?.Parent?.FullName;

            if (string.IsNullOrEmpty(newDir) || !Directory.Exists(newDir))
            {
                // Fallback: current working directory (build.bat launches exe from new/)
                newDir = Directory.GetCurrentDirectory();
            }

            _cachePath = Path.Combine(newDir!, CacheFileName);
        }

        /// <summary>
        /// Load GPU options từ cache nếu còn valid
        /// </summary>
        public async Task<List<EncodingOption>?> LoadFromCacheAsync()
        {
            try
            {
                if (!File.Exists(_cachePath))
                {
                    Logger.Debug("📁 Cache file không tồn tại");
                    return null;
                }

                var json = await File.ReadAllTextAsync(_cachePath);
                var cacheData = JsonSerializer.Deserialize<GpuCacheData>(json);

                if (cacheData == null)
                {
                    Logger.Warning("⚠️ Cache data null");
                    return null;
                }

                // Check expiry
                var age = DateTime.Now - cacheData.LastDetected;
                if (age.TotalHours > CacheExpiryHours)
                {
                    Logger.Information("⏰ Cache expired ({Age:F1}h old), cần detect lại", age.TotalHours);
                    return null;
                }

                Logger.Information("✅ Cache valid ({Age:F1}h old), load {Count} options",
                                 age.TotalHours, cacheData.GpuOptions.Count);
                
                return cacheData.GpuOptions;
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "⚠️ Lỗi khi load cache");
                return null;
            }
        }

        /// <summary>
        /// Save GPU options vào cache
        /// </summary>
        public async Task SaveToCacheAsync(List<EncodingOption> options)
        {
            try
            {
                var cacheData = new GpuCacheData
                {
                    LastDetected = DateTime.Now,
                    ExpiryHours = CacheExpiryHours,
                    GpuOptions = options
                };

                var json = JsonSerializer.Serialize(cacheData, new JsonSerializerOptions 
                { 
                    WriteIndented = true 
                });

                await File.WriteAllTextAsync(_cachePath, json);
                
                Logger.Information("💾 Cache saved: {Count} options", options.Count);
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "⚠️ Lỗi khi save cache");
            }
        }

        /// <summary>
        /// Xóa cache (force refresh)
        /// </summary>
        public void ClearCache()
        {
            try
            {
                if (File.Exists(_cachePath))
                {
                    File.Delete(_cachePath);
                    Logger.Information("🗑️ Cache cleared");
                }
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "⚠️ Lỗi khi clear cache");
            }
        }
    }

    /// <summary>
    /// Data structure cho cache
    /// </summary>
    public class GpuCacheData
    {
        public DateTime LastDetected { get; set; }
        public int ExpiryHours { get; set; }
        public List<EncodingOption> GpuOptions { get; set; } = new();
    }
}
