using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using cutV.Models;
using cutV.Utils;

namespace cutV.Services
{
    /// <summary>
    /// Global GPU/CPU Configuration Service - Singleton pattern
    /// Quản lý cấu hình GPU/CPU cho toàn bộ app với auto fallback logic
    /// </summary>
    public class GpuConfigurationService : INotifyPropertyChanged
    {
        private static GpuConfigurationService? _instance;
        private static readonly object _lock = new object();

        private readonly SettingsService _settingsService;
        private readonly GpuDetectionService _gpuDetectionService;

        private List<EncodingOption> _availableOptions = new();
        private EncodingOption? _preferredOption;
        private EncodingOption? _fallbackOption;

        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Singleton instance
        /// </summary>
        public static GpuConfigurationService Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            throw new InvalidOperationException("GpuConfigurationService chưa được khởi tạo. Gọi Initialize() trước.");
                        }
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// Initialize singleton instance
        /// </summary>
        public static void Initialize(SettingsService settingsService, GpuDetectionService gpuDetectionService)
        {
            if (_instance == null)
            {
                lock (_lock)
                {
                    if (_instance == null)
                    {
                        _instance = new GpuConfigurationService(settingsService, gpuDetectionService);
                    }
                }
            }
        }

        private GpuConfigurationService(SettingsService settingsService, GpuDetectionService gpuDetectionService)
        {
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _gpuDetectionService = gpuDetectionService ?? throw new ArgumentNullException(nameof(gpuDetectionService));

            Logger.Info("🔧 GPU CONFIG SERVICE: Initializing...");
        }

        /// <summary>
        /// Load available GPU/CPU options và restore saved preference
        /// </summary>
        public async Task LoadAvailableOptionsAsync()
        {
            try
            {
                Logger.Info("🔍 GPU CONFIG SERVICE: Detecting available encoding options...");

                // Detect available options
                _availableOptions = await _gpuDetectionService.DetectAvailableEncodingOptionsAsync();

                Logger.Info("✅ GPU CONFIG SERVICE: Detected {Count} encoding options", _availableOptions.Count);

                // Restore saved preference
                RestorePreferredOption();

                // Setup fallback option
                SetupFallbackOption();

                Logger.Info("✅ GPU CONFIG SERVICE: Preferred = {Preferred}, Fallback = {Fallback}",
                    _preferredOption?.DisplayName ?? "None",
                    _fallbackOption?.DisplayName ?? "None");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ GPU CONFIG SERVICE: Error loading options");

                // Fallback: CPU only
                _availableOptions = new List<EncodingOption>
                {
                    new EncodingOption
                    {
                        Type = EncodingType.CPU,
                        Name = "CPU",
                        DisplayName = "CPU(libx264)",
                        Codec = "libx264",
                        IsAvailable = true
                    }
                };

                _preferredOption = _availableOptions[0];
                _fallbackOption = null;
            }
        }

        /// <summary>
        /// Restore preferred option từ settings
        /// </summary>
        private void RestorePreferredOption()
        {
            var settings = _settingsService.Current;
            var savedMethod = settings.SelectedEncodingMethod;
            var savedCodec = settings.SelectedCodec;

            Logger.Info("🔄 GPU CONFIG SERVICE: Restoring preference - Method: {Method}, Codec: {Codec}",
                savedMethod, savedCodec);

            // Tìm option khớp với saved settings
            _preferredOption = _availableOptions.FirstOrDefault(o =>
                o.DisplayName == savedMethod && o.Codec == savedCodec);

            if (_preferredOption == null)
            {
                // Fallback: Ưu tiên GPU nếu có, không thì dùng CPU
                _preferredOption = _availableOptions.FirstOrDefault(o => o.Type != EncodingType.CPU && o.IsAvailable)
                    ?? _availableOptions.FirstOrDefault(o => o.Type == EncodingType.CPU);

                if (_preferredOption == null && _availableOptions.Count > 0)
                {
                    _preferredOption = _availableOptions[0];
                }

                Logger.Warning("⚠️ GPU CONFIG SERVICE: Could not restore saved preference, using fallback: {Fallback}",
                    _preferredOption?.DisplayName ?? "None");
            }
            else
            {
                Logger.Info("✅ GPU CONFIG SERVICE: Restored preferred option: {Option}", _preferredOption.DisplayName);
            }
        }

        /// <summary>
        /// Setup fallback option (ngược lại với preferred)
        /// </summary>
        private void SetupFallbackOption()
        {
            if (_preferredOption == null)
            {
                _fallbackOption = null;
                return;
            }

            // Nếu preferred là GPU → fallback là CPU
            if (_preferredOption.Type != EncodingType.CPU)
            {
                _fallbackOption = _availableOptions.FirstOrDefault(o => o.Type == EncodingType.CPU);
                Logger.Info("🔄 GPU CONFIG SERVICE: Preferred is GPU, fallback to CPU: {Fallback}",
                    _fallbackOption?.DisplayName ?? "None");
            }
            // Nếu preferred là CPU → fallback là GPU (nếu có)
            else
            {
                _fallbackOption = _availableOptions.FirstOrDefault(o => o.Type != EncodingType.CPU && o.IsAvailable);
                Logger.Info("🔄 GPU CONFIG SERVICE: Preferred is CPU, fallback to GPU: {Fallback}",
                    _fallbackOption?.DisplayName ?? "None");
            }
        }

        /// <summary>
        /// Get preferred device type
        /// </summary>
        public string GetPreferredDevice()
        {
            return _preferredOption?.Type == EncodingType.CPU ? "CPU" : "GPU";
        }

        /// <summary>
        /// Get fallback device type
        /// </summary>
        public string GetFallbackDevice()
        {
            return _fallbackOption?.Type == EncodingType.CPU ? "CPU" : "GPU";
        }

        /// <summary>
        /// Get preferred codec
        /// </summary>
        public string GetPreferredCodec()
        {
            return _preferredOption?.Codec ?? "libx264";
        }

        /// <summary>
        /// Get fallback codec
        /// </summary>
        public string GetFallbackCodec()
        {
            return _fallbackOption?.Codec ?? "libx264";
        }

        /// <summary>
        /// Get preferred option
        /// </summary>
        public EncodingOption? GetPreferredOption()
        {
            return _preferredOption;
        }

        /// <summary>
        /// Get fallback option
        /// </summary>
        public EncodingOption? GetFallbackOption()
        {
            return _fallbackOption;
        }

        /// <summary>
        /// Get all available options
        /// </summary>
        public List<EncodingOption> GetAvailableOptions()
        {
            return _availableOptions;
        }

        /// <summary>
        /// Set preferred option và save to settings
        /// </summary>
        public async Task SetPreferredOptionAsync(EncodingOption option)
        {
            if (option == null)
            {
                Logger.Warning("⚠️ GPU CONFIG SERVICE: Cannot set null option");
                return;
            }

            _preferredOption = option;
            SetupFallbackOption();

            // Save to settings
            var settings = _settingsService.Current;
            settings.SelectedEncodingMethod = option.DisplayName;
            settings.SelectedCodec = option.Codec;
            await _settingsService.SaveAsync();

            Logger.Info("✅ GPU CONFIG SERVICE: Preferred option changed to: {Option}", option.DisplayName);

            OnPropertyChanged(nameof(GetPreferredOption));
            OnPropertyChanged(nameof(GetFallbackOption));
        }

        /// <summary>
        /// Check if GPU is available
        /// </summary>
        public bool IsGpuAvailable()
        {
            return _availableOptions.Any(o => o.Type != EncodingType.CPU && o.IsAvailable);
        }

        /// <summary>
        /// Check if preferred option is GPU
        /// </summary>
        public bool IsPreferredGpu()
        {
            return _preferredOption?.Type != EncodingType.CPU;
        }

        /// <summary>
        /// Check if preferred option is CPU
        /// </summary>
        public bool IsPreferredCpu()
        {
            return _preferredOption?.Type == EncodingType.CPU;
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

