using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Serilog;

namespace cutV.Services
{
    /// <summary>
    /// Service để phát hiện GPU có sẵn và khả năng encoding - ULTRA FAST VERSION
    /// </summary>
    public class GpuDetectionService
    {
        private static readonly ILogger Logger = Log.ForContext<GpuDetectionService>();

        #region Windows API P/Invoke Structures

        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_INFO
        {
            public ushort processorArchitecture;
            public ushort reserved;
            public uint pageSize;
            public IntPtr minimumApplicationAddress;
            public IntPtr maximumApplicationAddress;
            public IntPtr activeProcessorMask;
            public uint numberOfProcessors;
            public uint processorType;
            public uint allocationGranularity;
            public ushort processorLevel;
            public ushort processorRevision;
        }

        [DllImport("kernel32.dll")]
        static extern void GetNativeSystemInfo(out SYSTEM_INFO lpSystemInfo);

        #endregion

        /// <summary>
        /// Phát hiện tất cả GPU encoding options có sẵn
        /// </summary>
        public async Task<List<EncodingOption>> DetectAvailableEncodingOptionsAsync()
        {
            var options = new List<EncodingOption>();
            
            Logger.Information("🔍 Bắt đầu phát hiện GPU encoding options...");

            // 1. CPU option (luôn có sẵn)
            options.Add(new EncodingOption
            {
                Type = EncodingType.CPU,
                Name = GetCpuName(),
                DisplayName = GetShortCpuName(), // Tên CPU ngắn gọn
                Codec = "libx264",
                IsAvailable = true,
                Priority = 1,
                Description = "CPU encoding - Chất lượng cao, tương thích tốt"
            });

            // 2. TRUE PARALLEL GPU Detection với detailed timing
            var totalStopwatch = Stopwatch.StartNew();
            Logger.Information("🚀 PARALLEL detecting ALL vendors...");

            // Start on ThreadPool to avoid any pre-await sync work blocking sequential startup
            var nvidiaTask = Task.Run(DetectNvidiaGpusUltraFastAsync);
            var intelTask = Task.Run(DetectIntelGpusUltraFastAsync);
            var amdTask = Task.Run(DetectAmdGpusUltraFastAsync);

            // Đợi TẤT CẢ vendors hoàn thành cùng lúc
            Logger.Information("⏳ Waiting for all vendors to complete (true parallel)...");
            var allResults = await Task.WhenAll(nvidiaTask, intelTask, amdTask);

            totalStopwatch.Stop();
            Logger.Information("⚡ PARALLEL TOTAL COMPLETED: {Time}ms", totalStopwatch.ElapsedMilliseconds);

            // Gộp kết quả với detailed logging
            Logger.Information("📊 NVIDIA results: {Count} options", allResults[0].Count);
            Logger.Information("📊 Intel results: {Count} options", allResults[1].Count);
            Logger.Information("📊 AMD results: {Count} options", allResults[2].Count);

            options.AddRange(allResults[0]); // NVIDIA
            options.AddRange(allResults[1]); // Intel
            options.AddRange(allResults[2]); // AMD

            // Sắp xếp theo priority (GPU trước, CPU sau)
            options = options.OrderBy(o => o.Priority).ToList();

            Logger.Information("✅ Phát hiện hoàn thành: {OptionCount} encoding options", options.Count);
            foreach (var option in options)
            {
                Logger.Information("📋 {DisplayName} - Available: {IsAvailable}",
                           option.DisplayName, option.IsAvailable);
            }

            return options;
        }

        /// <summary>
        /// ULTRA FAST NVIDIA Detection với timeout 1s
        /// </summary>
        private async Task<List<EncodingOption>> DetectNvidiaGpusUltraFastAsync()
        {
            var stopwatch = Stopwatch.StartNew();
            Logger.Information("🔍 NVIDIA UltraFast starting...");

            try
            {
                using var cts = new System.Threading.CancellationTokenSource(1000); // 1s timeout
                var gpus = await GetGpusByVendorUltraFastAsync("NVIDIA", cts.Token);

                stopwatch.Stop();
                Logger.Information("⚡ NVIDIA UltraFast: {Time}ms - {Count} GPUs",
                                 stopwatch.ElapsedMilliseconds, gpus.Count);

                return gpus.Select(gpu => new EncodingOption
                {
                    Type = EncodingType.NVIDIA,
                    Name = gpu,
                    DisplayName = GetShortGpuName(gpu),
                    Codec = "h264_nvenc",
                    IsAvailable = true,
                    Priority = 0,
                    Description = "NVIDIA GPU encoding - Nhanh nhất, tiết kiệm CPU"
                }).ToList();
            }
            catch (OperationCanceledException)
            {
                stopwatch.Stop();
                Logger.Warning("⏰ NVIDIA timeout after {Time}ms", stopwatch.ElapsedMilliseconds);
                return new List<EncodingOption>();
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                Logger.Warning(ex, "⚠️ NVIDIA failed after {Time}ms", stopwatch.ElapsedMilliseconds);
                return new List<EncodingOption>();
            }
        }

        /// <summary>
        /// Phát hiện NVIDIA GPU với NVENC support
        /// </summary>
        private async Task<List<EncodingOption>> DetectNvidiaGpusAsync()
        {
            var options = new List<EncodingOption>();
            
            try
            {
                Logger.Information("🔍 Fast detecting NVIDIA GPUs...");

                // Fast method: FFmpeg hwaccels + Registry
                var nvidiaGpus = await GetGpusByVendorFastAsync("NVIDIA");

                foreach (var gpu in nvidiaGpus)
                {
                    // Assume NVENC available if detected by hwaccels
                    var nvencAvailable = true;
                    
                    options.Add(new EncodingOption
                    {
                        Type = EncodingType.NVIDIA,
                        Name = gpu,
                        DisplayName = GetShortGpuName(gpu), // Chỉ tên GPU, không prefix
                        Codec = "h264_nvenc",
                        IsAvailable = nvencAvailable,
                        Priority = 0, // Highest priority
                        Description = nvencAvailable
                            ? "NVIDIA GPU encoding - Nhanh nhất, tiết kiệm CPU"
                            : "NVIDIA GPU detected nhưng NVENC không khả dụng"
                    });
                }
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "⚠️ Lỗi khi detect NVIDIA GPU");
            }

            return options;
        }

        /// <summary>
        /// ULTRA FAST Intel Detection với timeout 1s
        /// </summary>
        private async Task<List<EncodingOption>> DetectIntelGpusUltraFastAsync()
        {
            var stopwatch = Stopwatch.StartNew();
            Logger.Information("🔍 Intel UltraFast starting...");

            try
            {
                Logger.Information("🔍 Intel: Creating CancellationToken with 1s timeout...");
                using var cts = new System.Threading.CancellationTokenSource(1000); // 1s timeout

                Logger.Information("🔍 Intel: Calling GetGpusByVendorUltraFastAsync...");
                var gpus = await GetGpusByVendorUltraFastAsync("Intel", cts.Token);

                stopwatch.Stop();
                Logger.Information("⚡ Intel UltraFast COMPLETED: {Time}ms - {Count} GPUs",
                                 stopwatch.ElapsedMilliseconds, gpus.Count);

                var options = gpus.Select(gpu => new EncodingOption
                {
                    Type = EncodingType.Intel,
                    Name = gpu,
                    DisplayName = GetShortGpuName(gpu),
                    Codec = "h264_qsv",
                    IsAvailable = true,
                    Priority = 0,
                    Description = "Intel GPU encoding - Nhanh, tiết kiệm điện"
                }).ToList();

                Logger.Information("📋 Intel: Created {Count} encoding options", options.Count);
                return options;
            }
            catch (OperationCanceledException)
            {
                stopwatch.Stop();
                Logger.Warning("⏰ Intel TIMEOUT after {Time}ms", stopwatch.ElapsedMilliseconds);
                return new List<EncodingOption>();
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                Logger.Error(ex, "❌ Intel FAILED after {Time}ms", stopwatch.ElapsedMilliseconds);
                return new List<EncodingOption>();
            }
        }

        /// <summary>
        /// Phát hiện Intel GPU với QuickSync support
        /// </summary>
        private async Task<List<EncodingOption>> DetectIntelGpusAsync()
        {
            var options = new List<EncodingOption>();
            
            try
            {
                Logger.Information("🔍 Fast detecting Intel GPUs...");

                var intelGpus = await GetGpusByVendorFastAsync("Intel");
                
                foreach (var gpu in intelGpus)
                {
                    // Assume QuickSync available if detected by hwaccels
                    var qsvAvailable = true;
                    
                    options.Add(new EncodingOption
                    {
                        Type = EncodingType.Intel,
                        Name = gpu,
                        DisplayName = GetShortGpuName(gpu), // Chỉ tên GPU, không prefix
                        Codec = "h264_qsv",
                        IsAvailable = qsvAvailable,
                        Priority = 1,
                        Description = qsvAvailable
                            ? "Intel GPU encoding - Nhanh, tiết kiệm điện"
                            : "Intel GPU detected nhưng QuickSync không khả dụng"
                    });
                }
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "⚠️ Lỗi khi detect Intel GPU");
            }

            return options;
        }

        /// <summary>
        /// ULTRA FAST AMD Detection với timeout 1s
        /// </summary>
        private async Task<List<EncodingOption>> DetectAmdGpusUltraFastAsync()
        {
            var stopwatch = Stopwatch.StartNew();
            Logger.Information("🔍 AMD UltraFast starting...");

            try
            {
                using var cts = new System.Threading.CancellationTokenSource(1000); // 1s timeout
                var gpus = await GetGpusByVendorUltraFastAsync("AMD", cts.Token);

                stopwatch.Stop();
                Logger.Information("⚡ AMD UltraFast: {Time}ms - {Count} GPUs",
                                 stopwatch.ElapsedMilliseconds, gpus.Count);

                return gpus.Select(gpu => new EncodingOption
                {
                    Type = EncodingType.AMD,
                    Name = gpu,
                    DisplayName = GetShortGpuName(gpu),
                    Codec = "h264_amf",
                    IsAvailable = true,
                    Priority = 0,
                    Description = "AMD GPU encoding - Khá nhanh, ổn định"
                }).ToList();
            }
            catch (OperationCanceledException)
            {
                stopwatch.Stop();
                Logger.Warning("⏰ AMD timeout after {Time}ms", stopwatch.ElapsedMilliseconds);
                return new List<EncodingOption>();
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                Logger.Warning(ex, "⚠️ AMD failed after {Time}ms", stopwatch.ElapsedMilliseconds);
                return new List<EncodingOption>();
            }
        }

        /// <summary>
        /// Phát hiện AMD GPU với VCE support
        /// </summary>
        private async Task<List<EncodingOption>> DetectAmdGpusAsync()
        {
            var options = new List<EncodingOption>();
            
            try
            {
                Logger.Information("🔍 Fast detecting AMD GPUs...");

                var amdGpus = await GetGpusByVendorFastAsync("AMD", "Advanced Micro Devices");
                
                foreach (var gpu in amdGpus)
                {
                    // Assume VCE available if detected by hwaccels
                    var vceAvailable = true;
                    
                    options.Add(new EncodingOption
                    {
                        Type = EncodingType.AMD,
                        Name = gpu,
                        DisplayName = GetShortGpuName(gpu), // Chỉ tên GPU, không prefix
                        Codec = "h264_amf",
                        IsAvailable = vceAvailable,
                        Priority = 2,
                        Description = vceAvailable
                            ? "AMD GPU encoding - Khá nhanh, tương thích tốt"
                            : "AMD GPU detected nhưng VCE không khả dụng"
                    });
                }
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "⚠️ Lỗi khi detect AMD GPU");
            }

            return options;
        }

        /// <summary>
        /// ULTRA FAST Single Vendor GPU Detection với CancellationToken
        /// </summary>
        private async Task<List<string>> GetGpusByVendorUltraFastAsync(string vendor, CancellationToken cancellationToken = default)
        {
            var stopwatch = Stopwatch.StartNew();
            var gpus = new List<string>();

            // Yield once so caller can continue scheduling other vendor tasks (avoid sequential start)
            await Task.Yield();

            try
            {
                // Method 1: Registry ONLY (siêu nhanh - <10ms)
                var registryGpu = GetGpuFromRegistryFast(vendor);
                if (!string.IsNullOrEmpty(registryGpu))
                {
                    gpus.Add(registryGpu);
                    stopwatch.Stop();
                    Logger.Information("⚡ {Vendor} Registry: {Time}ms - {Gpu}",
                                     vendor, stopwatch.ElapsedMilliseconds, registryGpu);
                    return gpus;
                }

                // Method 2: FFmpeg hwaccels với timeout (fallback)
                try
                {
                    var hwaccelsTask = GetFFmpegHardwareAcceleratorsWithTimeoutAsync(500); // 500ms timeout
                    var hwaccels = await hwaccelsTask.WaitAsync(cancellationToken);

                    if (vendor.Equals("NVIDIA", StringComparison.OrdinalIgnoreCase) &&
                        (hwaccels.Contains("cuda") || hwaccels.Contains("nvenc")))
                    {
                        var nvidiaGpu = GetGpuFromRegistryFast("NVIDIA");
                        if (!string.IsNullOrEmpty(nvidiaGpu)) gpus.Add(nvidiaGpu);
                    }
                    else if (vendor.Equals("Intel", StringComparison.OrdinalIgnoreCase) &&
                             hwaccels.Contains("qsv"))
                    {
                        var intelGpu = GetGpuFromRegistryFast("Intel");
                        if (!string.IsNullOrEmpty(intelGpu)) gpus.Add(intelGpu);
                    }
                    else if (vendor.Equals("AMD", StringComparison.OrdinalIgnoreCase) &&
                             hwaccels.Contains("amf"))
                    {
                        var amdGpu = GetGpuFromRegistryFast("AMD");
                        if (!string.IsNullOrEmpty(amdGpu)) gpus.Add(amdGpu);
                    }
                }
                catch (OperationCanceledException)
                {
                    Logger.Debug("⏰ {Vendor} FFmpeg timeout", vendor);
                }

                stopwatch.Stop();
                Logger.Information("⚡ {Vendor} UltraFast: {Time}ms - {Count} GPUs",
                                 vendor, stopwatch.ElapsedMilliseconds, gpus.Count);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                Logger.Warning(ex, "⚠️ {Vendor} UltraFast failed after {Time}ms",
                             vendor, stopwatch.ElapsedMilliseconds);
            }

            return gpus;
        }

        /// <summary>
        /// ULTRA FAST GPU Detection với timeout và parallel processing
        /// </summary>
        private async Task<List<string>> GetGpusByVendorFastAsync(params string[] vendors)
        {
            var stopwatch = Stopwatch.StartNew();
            var gpus = new List<string>();

            try
            {
                // Method 1: FFmpeg hwaccels với timeout 2s
                var hwaccelsTask = GetFFmpegHardwareAcceleratorsWithTimeoutAsync(2000);
                var registryTask = Task.Run(() => GetGpusFromRegistryFast(vendors));

                // Chạy song song và lấy kết quả nhanh nhất
                var completedTask = await Task.WhenAny(hwaccelsTask, registryTask);

                List<string> hwaccels = new();
                if (completedTask == hwaccelsTask && hwaccelsTask.IsCompletedSuccessfully)
                {
                    hwaccels = await hwaccelsTask;
                    Logger.Debug("⚡ FFmpeg hwaccels completed first: {Hwaccels}", string.Join(", ", hwaccels));
                }
                else
                {
                    Logger.Debug("🔄 FFmpeg timeout, using Registry results");
                    var registryGpus = await registryTask;
                    stopwatch.Stop();
                    Logger.Information("⚡ ULTRA FAST GPU (Registry): {Time}ms - {Count} GPUs",
                                     stopwatch.ElapsedMilliseconds, registryGpus.Count);
                    return registryGpus;
                }

                // Parse hwaccels để tìm GPU
                foreach (var vendor in vendors)
                {
                    if (vendor.Equals("NVIDIA", StringComparison.OrdinalIgnoreCase) &&
                        (hwaccels.Contains("cuda") || hwaccels.Contains("nvenc")))
                    {
                        var nvidiaGpu = GetGpuFromRegistryFast("NVIDIA");
                        if (!string.IsNullOrEmpty(nvidiaGpu))
                        {
                            gpus.Add(nvidiaGpu);
                        }
                    }
                    else if (vendor.Equals("Intel", StringComparison.OrdinalIgnoreCase) &&
                             hwaccels.Contains("qsv"))
                    {
                        var intelGpu = GetGpuFromRegistryFast("Intel");
                        if (!string.IsNullOrEmpty(intelGpu))
                        {
                            gpus.Add(intelGpu);
                        }
                    }
                    else if (vendor.Equals("AMD", StringComparison.OrdinalIgnoreCase) &&
                             hwaccels.Contains("amf"))
                    {
                        var amdGpu = GetGpuFromRegistryFast("AMD");
                        if (!string.IsNullOrEmpty(amdGpu))
                        {
                            gpus.Add(amdGpu);
                        }
                    }
                }

                stopwatch.Stop();
                Logger.Information("⚡ ULTRA FAST GPU (FFmpeg): {Time}ms - {Count} GPUs",
                                 stopwatch.ElapsedMilliseconds, gpus.Count);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                Logger.Warning(ex, "⚠️ GPU detection failed after {Time}ms, fallback", stopwatch.ElapsedMilliseconds);
                return GetGpusFromRegistryFast(vendors);
            }

            return gpus;
        }

        /// <summary>
        /// FFmpeg hwaccels với timeout để tránh hang
        /// </summary>
        private async Task<List<string>> GetFFmpegHardwareAcceleratorsWithTimeoutAsync(int timeoutMs)
        {
            try
            {
                using var cts = new System.Threading.CancellationTokenSource(timeoutMs);

                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "ffmpeg",
                        Arguments = "-hwaccels",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    }
                };

                process.Start();

                var outputTask = process.StandardOutput.ReadToEndAsync();
                var waitTask = process.WaitForExitAsync(cts.Token);

                await Task.WhenAll(outputTask, waitTask);

                if (process.ExitCode == 0)
                {
                    var hwaccels = outputTask.Result.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                                        .Skip(1) // Skip header
                                        .Select(line => line.Trim())
                                        .Where(line => !string.IsNullOrEmpty(line))
                                        .ToList();

                    Logger.Debug("⚡ FFmpeg hwaccels ({Time}ms): {Hwaccels}",
                               timeoutMs, string.Join(", ", hwaccels));
                    return hwaccels;
                }
            }
            catch (OperationCanceledException)
            {
                Logger.Warning("⏰ FFmpeg hwaccels timeout after {Timeout}ms", timeoutMs);
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "⚠️ FFmpeg hwaccels error");
            }

            return new List<string>();
        }

        /// <summary>
        /// Registry GPU detection siêu nhanh
        /// </summary>
        private List<string> GetGpusFromRegistryFast(params string[] vendors)
        {
            var stopwatch = Stopwatch.StartNew();
            var gpus = new List<string>();

            try
            {
                // Sử dụng Registry thay vì WMI để nhanh hơn
                foreach (var vendor in vendors)
                {
                    var gpu = GetGpuFromRegistryFast(vendor);
                    if (!string.IsNullOrEmpty(gpu))
                    {
                        gpus.Add(gpu);
                    }
                }

                stopwatch.Stop();
                Logger.Debug("⚡ Registry GPU scan: {Time}ms - {Count} GPUs",
                           stopwatch.ElapsedMilliseconds, gpus.Count);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                Logger.Warning(ex, "⚠️ Registry GPU scan failed after {Time}ms", stopwatch.ElapsedMilliseconds);
            }

            return gpus;
        }

        /// <summary>
        /// Single GPU từ Registry siêu nhanh
        /// </summary>
        private string GetGpuFromRegistryFast(string vendor)
        {
            try
            {
                // Thử Registry trước (nhanh nhất)
                var registryPaths = new[]
                {
                    @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}",
                    @"SYSTEM\CurrentControlSet\Control\Video"
                };

                foreach (var path in registryPaths)
                {
                    try
                    {
                        using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(path);
                        if (key != null)
                        {
                            foreach (var subKeyName in key.GetSubKeyNames().Take(5)) // Limit to first 5
                            {
                                using var subKey = key.OpenSubKey(subKeyName);
                                var desc = subKey?.GetValue("DriverDesc")?.ToString() ??
                                          subKey?.GetValue("HardwareInformation.AdapterString")?.ToString();

                                if (!string.IsNullOrEmpty(desc) &&
                                    desc.Contains(vendor, StringComparison.OrdinalIgnoreCase) &&
                                    !IsIntegratedGpu(desc))
                                {
                                    return CleanGpuName(desc);
                                }
                            }
                        }
                    }
                    catch { /* Skip failed registry paths */ }
                }

                // UltraFast path: skip WMI fallback to avoid multi-second delays
                Logger.Debug("🟡 ULTRAFAST: skip WMI fallback for {Vendor} to keep detection under ~1s", vendor);
                return string.Empty;
            }
            catch (Exception ex)
            {
                Logger.Debug("⚠️ Fast GPU registry failed for {Vendor}: {Error}", vendor, ex.Message);
                return string.Empty;
            }
        }

        /// <summary>
        /// Fallback: Lấy GPU từ Registry
        /// </summary>
        private List<string> GetGpusFromRegistry(params string[] vendors)
        {
            var gpus = new List<string>();

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");
                using var collection = searcher.Get();

                foreach (ManagementObject obj in collection)
                {
                    var name = obj["Name"]?.ToString();
                    if (!string.IsNullOrEmpty(name))
                    {
                        // Bỏ qua integrated GPU
                        if (IsIntegratedGpu(name))
                        {
                            Logger.Debug("🚫 Skipping integrated GPU: {Name}", name);
                            continue;
                        }

                        foreach (var vendor in vendors)
                        {
                            if (name.Contains(vendor, StringComparison.OrdinalIgnoreCase))
                            {
                                gpus.Add(CleanGpuName(name));
                                break;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "⚠️ Lỗi khi query Registry cho GPU");
            }

            return gpus;
        }

        /// <summary>
        /// Lấy tên GPU cụ thể từ Registry theo vendor
        /// </summary>
        private string GetGpuFromRegistry(string vendor)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");
                using var collection = searcher.Get();

                foreach (ManagementObject obj in collection)
                {
                    var name = obj["Name"]?.ToString();
                    if (!string.IsNullOrEmpty(name) &&
                        name.Contains(vendor, StringComparison.OrdinalIgnoreCase) &&
                        !IsIntegratedGpu(name))
                    {
                        return CleanGpuName(name);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "⚠️ Lỗi khi get {Vendor} GPU từ Registry", vendor);
            }

            return string.Empty;
        }

        /// <summary>
        /// Kiểm tra xem có phải integrated GPU không
        /// </summary>
        private bool IsIntegratedGpu(string name)
        {
            var integratedKeywords = new[]
            {
                "Intel UHD", "Intel HD", "Intel Iris",
                "AMD Radeon Graphics", "AMD Radeon(TM) Graphics",
                "Microsoft Basic", "VGA Compatible",
                "Intel(R) UHD", "Intel(R) HD", "Intel(R) Iris"
            };

            return integratedKeywords.Any(keyword =>
                name.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Test NVENC availability bằng cách chạy FFmpeg
        /// </summary>
        private async Task<bool> TestNvencAvailabilityAsync()
        {
            try
            {
                Logger.Debug("🧪 Testing NVENC availability...");
                
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "ffmpeg",
                        Arguments = "-f lavfi -i testsrc=duration=1:size=320x240:rate=1 -c:v h264_nvenc -f null -",
                        UseShellExecute = false,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                var error = await process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();

                var available = process.ExitCode == 0;
                Logger.Debug("🧪 NVENC test result: {Available}", available);
                
                return available;
            }
            catch (Exception ex)
            {
                Logger.Debug(ex, "🧪 NVENC test failed");
                return false;
            }
        }

        /// <summary>
        /// Test Intel QuickSync availability
        /// </summary>
        private async Task<bool> TestQuickSyncAvailabilityAsync()
        {
            try
            {
                Logger.Debug("🧪 Testing QuickSync availability...");
                
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "ffmpeg",
                        Arguments = "-f lavfi -i testsrc=duration=1:size=320x240:rate=1 -c:v h264_qsv -f null -",
                        UseShellExecute = false,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                var error = await process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();

                var available = process.ExitCode == 0;
                Logger.Debug("🧪 QuickSync test result: {Available}", available);
                
                return available;
            }
            catch (Exception ex)
            {
                Logger.Debug(ex, "🧪 QuickSync test failed");
                return false;
            }
        }

        /// <summary>
        /// Test AMD VCE availability
        /// </summary>
        private async Task<bool> TestAmdVceAvailabilityAsync()
        {
            try
            {
                Logger.Debug("🧪 Testing AMD VCE availability...");
                
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "ffmpeg",
                        Arguments = "-f lavfi -i testsrc=duration=1:size=320x240:rate=1 -c:v h264_amf -f null -",
                        UseShellExecute = false,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                var error = await process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();

                var available = process.ExitCode == 0;
                Logger.Debug("🧪 AMD VCE test result: {Available}", available);
                
                return available;
            }
            catch (Exception ex)
            {
                Logger.Debug(ex, "🧪 AMD VCE test failed");
                return false;
            }
        }

        /// <summary>
        /// ULTRA FAST CPU Detection - <1ms using Windows API + Registry
        /// </summary>
        private string GetCpuName()
        {
            var stopwatch = Stopwatch.StartNew();

            try
            {
                // Method 1: Windows API (fastest - <1ms)
                try
                {
                    GetNativeSystemInfo(out SYSTEM_INFO sysInfo);
                    var coreCount = sysInfo.numberOfProcessors;
                    Logger.Debug("⚡ CPU cores from API: {Cores}", coreCount);
                }
                catch (Exception ex)
                {
                    Logger.Debug("⚠️ Windows API failed: {Error}", ex.Message);
                }

                // Method 2: Registry (fast - 1-5ms)
                const string cpuPath = @"HARDWARE\DESCRIPTION\System\CentralProcessor\0";

                using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(cpuPath);
                if (key != null)
                {
                    var name = key.GetValue("ProcessorNameString")?.ToString();
                    if (!string.IsNullOrEmpty(name))
                    {
                        stopwatch.Stop();
                        Logger.Information("⚡ ULTRA FAST CPU detection: {Time}ms - {Name}",
                                         stopwatch.ElapsedMilliseconds, name);
                        return CleanCpuName(name);
                    }
                }

                // Method 3: Environment fallback (instant)
                var fallback = $"CPU {Environment.ProcessorCount} cores";
                stopwatch.Stop();
                Logger.Information("⚡ CPU fallback: {Time}ms - {Name}",
                                 stopwatch.ElapsedMilliseconds, fallback);
                return fallback;
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                Logger.Warning(ex, "⚠️ CPU detection failed after {Time}ms", stopwatch.ElapsedMilliseconds);
                return $"CPU {Environment.ProcessorCount} cores";
            }
        }

        /// <summary>
        /// Làm sạch tên GPU (bỏ các từ thừa)
        /// </summary>
        private string CleanGpuName(string name)
        {
            return name
                .Replace("NVIDIA ", "")
                .Replace("AMD ", "")
                .Replace("Intel(R) ", "")
                .Replace("Graphics", "")
                .Trim();
        }

        /// <summary>
        /// Làm sạch tên CPU (bỏ các từ thừa)
        /// </summary>
        private string CleanCpuName(string name)
        {
            return name
                .Replace("Intel(R) ", "")
                .Replace("AMD ", "")
                .Replace("(R)", "")
                .Replace("(TM)", "")
                .Replace("CPU", "")
                .Replace("  ", " ")
                .Trim();
        }

        /// <summary>
        /// Tạo tên CPU ngắn gọn cho dropdown - Universal logic
        /// </summary>
        private string GetShortCpuName()
        {
            var fullName = GetCpuName();

            // Universal CPU name extraction
            // "Intel(R) Core(TM) i7-8850H CPU @ 2.60GHz" → "Core i7-8850H"
            // "AMD Ryzen 7 5800X 8-Core Processor" → "Ryzen 7 5800X"
            // "Intel Core i7-12700K" → "Core i7-12700K"

            var cleaned = fullName
                .Replace("Intel(R) ", "")
                .Replace("Intel ", "")
                .Replace("AMD ", "")
                .Replace("(R)", "")
                .Replace("(TM)", "")
                .Replace(" CPU", "")
                .Replace(" Processor", "")
                .Replace("-Core", "")
                .Replace("8-Core", "")
                .Replace("6-Core", "")
                .Replace("4-Core", "")
                .Replace("2-Core", "")
                .Trim();

            // Remove frequency info: "@ 2.60GHz", "@ 3.20GHz"
            var atIndex = cleaned.IndexOf(" @");
            if (atIndex > 0)
            {
                cleaned = cleaned.Substring(0, atIndex);
            }

            // Extract meaningful part
            var parts = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            // Intel: "Core i7-8850H" → take "Core i7-8850H"
            // AMD: "Ryzen 7 5800X" → take "Ryzen 7 5800X"
            if (parts.Length >= 2)
            {
                // Take first 2-3 meaningful parts
                var result = string.Join(" ", parts.Take(Math.Min(3, parts.Length)));
                return result.Length > 18 ? result.Substring(0, 18) : result;
            }

            // Fallback
            return cleaned.Length > 18 ? cleaned.Substring(0, 18) : cleaned;
        }

        /// <summary>
        /// Tạo tên GPU ngắn gọn cho dropdown - Universal logic
        /// </summary>
        private string GetShortGpuName(string fullName)
        {
            // Universal GPU name extraction
            // "NVIDIA Quadro P3200 with Max-Q Design" → "Quadro P3200"
            // "NVIDIA GeForce RTX 4070" → "RTX 4070"
            // "AMD Radeon RX 7800 XT" → "RX 7800 XT"
            // "Intel Arc A770 Graphics" → "Arc A770"

            var cleaned = fullName
                .Replace("NVIDIA ", "")
                .Replace("AMD ", "")
                .Replace("Intel ", "")
                .Replace("GeForce ", "")
                .Replace("Radeon ", "")
                .Replace(" Graphics", "")
                .Replace("(R)", "")
                .Replace("(TM)", "")
                .Trim();

            // Remove common suffixes
            var suffixesToRemove = new[]
            {
                " with Max-Q Design",
                " with Max-Q",
                " Max-Q Design",
                " Max-Q",
                " Mobile",
                " Laptop GPU",
                " Desktop",
                " Ti SUPER",
                " SUPER"
            };

            foreach (var suffix in suffixesToRemove)
            {
                if (cleaned.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    cleaned = cleaned.Substring(0, cleaned.Length - suffix.Length).Trim();
                    break;
                }
            }

            // Extract meaningful part - take first 2-3 words
            var parts = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length >= 2)
            {
                // For most GPUs, 2-3 words are enough: "Quadro P3200", "RTX 4070", "RX 7800"
                var result = string.Join(" ", parts.Take(Math.Min(3, parts.Length)));
                return result.Length > 18 ? result.Substring(0, 18) : result;
            }

            // Fallback: single word or cleaned string
            return cleaned.Length > 18 ? cleaned.Substring(0, 18) : cleaned;
        }
    }

    /// <summary>
    /// Thông tin về một encoding option
    /// </summary>
    public class EncodingOption
    {
        public EncodingType Type { get; set; }
        public string Name { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string Codec { get; set; } = "";
        public bool IsAvailable { get; set; }
        public int Priority { get; set; }
        public string Description { get; set; } = "";
    }

    /// <summary>
    /// Loại encoding
    /// </summary>
    public enum EncodingType
    {
        CPU,
        NVIDIA,
        Intel,
        AMD
    }
}
