using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;

namespace AutoTrans.Infrastructure.Services
{
    /// <summary>
    /// Implementation của ITranslationHistoryService lưu trữ local file
    /// </summary>
    public class LocalTranslationHistoryService : ITranslationHistoryService
    {
        private readonly string _historyFilePath;
        private readonly object _fileLock = new object();
        private readonly object _logger; // SimpleLogger or ILogger
        private readonly int _maxItems;

        public LocalTranslationHistoryService()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var appFolder = Path.Combine(appDataPath, "AutoTrans");
            Directory.CreateDirectory(appFolder);
            _historyFilePath = Path.Combine(appFolder, "translation_history.json");
            _maxItems = 1000; // Default
        }

        public LocalTranslationHistoryService(object logger, int maxItems = 100)
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var appFolder = Path.Combine(appDataPath, "AutoTrans");
            Directory.CreateDirectory(appFolder);
            _historyFilePath = Path.Combine(appFolder, "translation_history.json");
            _logger = logger;
            _maxItems = maxItems;
        }

        public async Task SaveTranslationAsync(TranslationModel translation)
        {
            try
            {
                var history = await LoadHistoryFromFileAsync();
                
                // Thêm translation mới vào đầu danh sách
                history.Insert(0, translation);
                
                // Giới hạn số lượng items trong history (configurable)
                if (history.Count > _maxItems)
                {
                    history = history.Take(_maxItems).ToList();
                }

                await SaveHistoryToFileAsync(history);
            }
            catch (Exception ex)
            {
                // TODO: Log error
                throw new InvalidOperationException($"Không thể lưu lịch sử dịch thuật: {ex.Message}", ex);
            }
        }

        public async Task<List<TranslationModel>> GetHistoryAsync(int limit = 100)
        {
            try
            {
                var history = await LoadHistoryFromFileAsync();
                return history.Take(limit).ToList();
            }
            catch (Exception ex)
            {
                // TODO: Log error
                throw new InvalidOperationException($"Không thể tải lịch sử dịch thuật: {ex.Message}", ex);
            }
        }

        public async Task ClearHistoryAsync()
        {
            try
            {
                await SaveHistoryToFileAsync(new List<TranslationModel>());
            }
            catch (Exception ex)
            {
                // TODO: Log error
                throw new InvalidOperationException($"Không thể xóa lịch sử dịch thuật: {ex.Message}", ex);
            }
        }

        public async Task ToggleFavoriteAsync(int translationId, bool isFavorite)
        {
            try
            {
                var history = await LoadHistoryFromFileAsync();
                var translation = history.FirstOrDefault(t => t.Id == translationId);
                
                if (translation != null)
                {
                    translation.IsFavorite = isFavorite;
                    await SaveHistoryToFileAsync(history);
                }
            }
            catch (Exception ex)
            {
                // TODO: Log error
                throw new InvalidOperationException($"Không thể cập nhật trạng thái yêu thích: {ex.Message}", ex);
            }
        }

        private async Task<List<TranslationModel>> LoadHistoryFromFileAsync()
        {
            if (!File.Exists(_historyFilePath))
            {
                return new List<TranslationModel>();
            }

            lock (_fileLock)
            {
                try
                {
                    var json = File.ReadAllText(_historyFilePath);
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        return new List<TranslationModel>();
                    }

                    var history = JsonSerializer.Deserialize<List<TranslationModel>>(json);
                    return history ?? new List<TranslationModel>();
                }
                catch (JsonException)
                {
                    // File bị corrupt, tạo file mới
                    return new List<TranslationModel>();
                }
            }
        }

        private async Task SaveHistoryToFileAsync(List<TranslationModel> history)
        {
            var json = JsonSerializer.Serialize(history, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            lock (_fileLock)
            {
                File.WriteAllText(_historyFilePath, json);
            }
        }
    }

    /// <summary>
    /// Mock implementation cho testing
    /// </summary>
    public class MockTranslationHistoryService : ITranslationHistoryService
    {
        private readonly List<TranslationModel> _mockHistory = new();

        public async Task SaveTranslationAsync(TranslationModel translation)
        {
            await Task.Delay(10); // Simulate async operation
            _mockHistory.Insert(0, translation);
        }

        public async Task<List<TranslationModel>> GetHistoryAsync(int limit = 100)
        {
            await Task.Delay(10);
            return _mockHistory.Take(limit).ToList();
        }

        public async Task ClearHistoryAsync()
        {
            await Task.Delay(10);
            _mockHistory.Clear();
        }

        public async Task ToggleFavoriteAsync(int translationId, bool isFavorite)
        {
            await Task.Delay(10);
            var translation = _mockHistory.FirstOrDefault(t => t.Id == translationId);
            if (translation != null)
            {
                translation.IsFavorite = isFavorite;
            }
        }
    }
}
