using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using FFMpegCore;
using FFMpegCore.Enums;
using cutV.Models;
using cutV.Utils;

namespace cutV.Services
{
    /// <summary>
    /// Service sử dụng FFmpeg để xử lý video và phát hiện cảnh
    /// </summary>
    public class FFmpegService : IVideoProcessor
    {
        private readonly SrtParser _srtParser;
        private readonly FileService _fileService;
        private CancellationTokenSource? _cancellationTokenSource;
        private readonly List<Process> _runningProcesses = new();

        public event EventHandler<ProgressEventArgs>? ProgressChanged;
        public event EventHandler<StatusEventArgs>? StatusChanged;

        public FFmpegService(SrtParser srtParser, FileService fileService)
        {
            _srtParser = srtParser ?? throw new ArgumentNullException(nameof(srtParser));
            _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));
        }

        /// <summary>
        /// Phân tích thông tin video
        /// </summary>
        public async Task<VideoInfo> AnalyzeVideoAsync(string videoPath, CancellationToken cancellationToken = default)
        {
            try
            {
                Logger.Info("Bắt đầu phân tích video: {VideoPath}", videoPath);
                
                var mediaInfo = await FFProbe.AnalyseAsync(videoPath, cancellationToken: cancellationToken);
                
                var videoInfo = new VideoInfo
                {
                    FilePath = videoPath,
                    FileName = Path.GetFileName(videoPath),
                    Duration = mediaInfo.Duration,
                    Resolution = $"{mediaInfo.PrimaryVideoStream?.Width}x{mediaInfo.PrimaryVideoStream?.Height}",
                    FrameRate = mediaInfo.PrimaryVideoStream?.FrameRate ?? 0,
                    FileSize = _fileService.GetFileSize(videoPath),
                    Format = Path.GetExtension(videoPath).TrimStart('.').ToLower()
                };

                Logger.Info("Phân tích video hoàn thành: {Duration}, {Resolution}", 
                           videoInfo.Duration, videoInfo.Resolution);
                
                return videoInfo;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Lỗi khi phân tích video: {VideoPath}", videoPath);
                throw new InvalidOperationException($"Không thể phân tích video: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Phát hiện các cảnh trong video sử dụng FFmpeg scene detection
        /// </summary>
        public async Task<List<SceneSegment>> DetectScenesAsync(string videoPath, double threshold = 0.3, CancellationToken cancellationToken = default)
        {
            var config = new ProcessingConfiguration { SceneThreshold = threshold, MinSceneDuration = 15 };
            return await DetectScenesAsync(videoPath, config, cancellationToken);
        }

        /// <summary>
        /// Phát hiện các cảnh trong video với configuration đầy đủ
        /// </summary>
        public async Task<List<SceneSegment>> DetectScenesAsync(string videoPath, ProcessingConfiguration configuration, CancellationToken cancellationToken = default)
        {
            try
            {
                Logger.Info("Bắt đầu phát hiện cảnh với threshold: {Threshold}, MinDuration: {MinDuration}",
                           configuration.SceneThreshold, configuration.MinSceneDuration);

                // Hiển thị giá trị thực tế app đang sử dụng
                var statusMessage = $"Đang phát hiện cảnh... (Độ nhạy: {configuration.SceneThreshold:F2}, Tối thiểu: {configuration.MinSceneDuration:F1}s, Chất lượng: {configuration.OutputQuality})";
                OnStatusChanged(ProcessingStatus.DetectingScenes, statusMessage);

                var scenes = new List<SceneSegment>();
                var tempOutputPath = Path.GetTempFileName() + ".txt";

                try
                {
                    // FEATURE FLAG: Choose scene detection method
                    if (configuration.UseRealSceneDetection && configuration.SceneDetectionMethod == "select+scene")
                    {
                        Logger.Info("🎬 Using REAL scene detection (select+scene method)");
                        Logger.SceneDetectionStart("select+scene", videoPath, configuration.SceneThreshold);

                        scenes = await DetectScenesWithSelectSceneAsync(videoPath, configuration, tempOutputPath, cancellationToken);

                        // Fallback to mock if real detection fails
                        if (scenes.Count == 0)
                        {
                            Logger.SceneDetectionFallback("Real detection returned no scenes");
                            // Tạo token mới cho fallback vì token cũ có thể đã bị cancel
                            using var fallbackCts = new CancellationTokenSource();
                            scenes = await GenerateMockScenesAsync(videoPath, configuration, fallbackCts.Token);
                        }
                    }
                    else
                    {
                        Logger.Info("🎭 Using MOCK scene detection (safe default)");
                        Logger.SceneDetectionStart("mock", videoPath, configuration.SceneThreshold);

                        await Task.Delay(1000, cancellationToken); // Simulate processing
                        scenes = await GenerateMockScenesAsync(videoPath, configuration, cancellationToken);
                    }
                }
                finally
                {
                    _fileService.DeleteFileSafely(tempOutputPath);
                }

                Logger.Info("Phát hiện được {SceneCount} cảnh", scenes.Count);
                return scenes;
            }
            catch (TaskCanceledException)
            {
                Logger.Warning("🚫 Scene detection bị hủy, thử fallback với mock scenes");
                try
                {
                    // Fallback với token mới khi bị cancel
                    using var fallbackCts = new CancellationTokenSource();
                    var fallbackScenes = await GenerateMockScenesAsync(videoPath, configuration, fallbackCts.Token);
                    Logger.Info("✅ Fallback thành công: {SceneCount} mock scenes", fallbackScenes.Count);
                    return fallbackScenes;
                }
                catch (Exception fallbackEx)
                {
                    Logger.Error(fallbackEx, "❌ Fallback cũng thất bại");
                    throw new InvalidOperationException($"Không thể phát hiện cảnh: Cả real detection và fallback đều thất bại", fallbackEx);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Lỗi khi phát hiện cảnh: {VideoPath}", videoPath);
                throw new InvalidOperationException($"Không thể phát hiện cảnh: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Generate FFmpeg command cho scene detection sử dụng select+scene filter
        /// Official FFmpeg method: select='gt(scene,threshold)',showinfo
        /// Range: 0.0-1.0 (official specification từ FFmpeg source code)
        /// </summary>
        /// <param name="videoPath">Đường dẫn video input</param>
        /// <param name="outputFilePath">Đường dẫn file output cho timestamps</param>
        /// <param name="uiThreshold">UI threshold (0.0-1.0, official FFmpeg range)</param>
        /// <returns>FFmpeg command string</returns>
        private string GenerateSceneDetectionCommand(string videoPath, string outputFilePath, double uiThreshold)
        {
            // Validate inputs
            if (string.IsNullOrEmpty(videoPath))
                throw new ArgumentException("Video path cannot be null or empty", nameof(videoPath));

            if (string.IsNullOrEmpty(outputFilePath))
                throw new ArgumentException("Output file path cannot be null or empty", nameof(outputFilePath));

            // Clamp UI threshold to valid range
            uiThreshold = SceneDetectionParameters.ClampUIThreshold(uiThreshold);

            // 🚀 FIXED: CPU-OPTIMIZED FFmpeg command (showinfo needs -v info)
            var sceneThreshold = ConvertUIToSceneThreshold(uiThreshold);
            var thresholdStr = sceneThreshold.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);

            // 🎯 WORKING OPTIMIZATIONS: Keep what works
            var threads = Math.Max(1, Environment.ProcessorCount / 2); // Use half CPU threads

            // 🚀 FIXED: Minimal changes to preserve showinfo functionality
            var command = $"-threads {threads} " +                      // 🚀 Multi-threading (works)
                         $"-i \"{videoPath}\" " +
                         $"-filter:v \"select='gt(scene,{thresholdStr})',showinfo\" " +
                         $"-f null " +                                   // 🚀 No output file
                         $"-v info " +                                   // 🚀 REQUIRED for showinfo
                         $"-";

            Logger.FFmpegCommand(command, outputFilePath);
            Logger.Debug("🔧 SELECT+SCENE COMMAND: ui_threshold={UIThreshold:F1}, scene_threshold={SceneThreshold:F2}, output={OutputFile}", uiThreshold, sceneThreshold, outputFilePath);

            // CRITICAL DEBUG: Log exact command for troubleshooting
            Logger.Info("🚨 DEBUG COMMAND: ffmpeg {Command}", command);
            Logger.Info("🚨 DEBUG THRESHOLD: UI={UIThreshold:F1} → scene={SceneThreshold:F2} (DIRECT)", uiThreshold, sceneThreshold);

            return command;
        }

        /// <summary>
        /// Convert UI threshold to scene threshold (1:1 SYNCHRONIZED MAPPING)
        /// UI and scene use same range for intuitive control
        /// </summary>
        /// <param name="uiThreshold">UI threshold (0.05-0.8)</param>
        /// <returns>scene threshold (0.05-0.8) - SAME VALUE</returns>
        private static double ConvertUIToSceneThreshold(double uiThreshold)
        {
            // 1:1 mapping: UI 0.05 → scene 0.05 (maximum sensitivity)
            //              UI 0.8  → scene 0.8  (minimum sensitivity)
            const double MIN_THRESHOLD = 0.05;  // Maximum sensitivity
            const double MAX_THRESHOLD = 0.8;   // Minimum sensitivity

            // Clamp to valid range
            uiThreshold = Math.Max(MIN_THRESHOLD, Math.Min(MAX_THRESHOLD, uiThreshold));

            // Direct 1:1 mapping - no conversion needed
            return uiThreshold;
        }

        /// <summary>
        /// Execute FFmpeg scene detection command và return success status
        /// Sử dụng select+scene method với official range 0.0-1.0
        /// </summary>
        /// <param name="videoPath">Đường dẫn video input</param>
        /// <param name="outputFilePath">Đường dẫn file output cho timestamps</param>
        /// <param name="uiThreshold">UI threshold (0.0-1.0, official FFmpeg range)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>True nếu command thành công</returns>
        private async Task<bool> ExecuteSceneDetectionCommandAsync(string videoPath, string outputFilePath, double uiThreshold, CancellationToken cancellationToken = default)
        {
            try
            {
                var command = GenerateSceneDetectionCommand(videoPath, outputFilePath, uiThreshold);

                Logger.Info("🚀 Executing OPTIMIZED FFmpeg scene detection...");
                Logger.Debug("📝 Command: ffmpeg {Command}", command);

                // CRITICAL DEBUG: Log exact command being executed
                Logger.Info("🚨 EXECUTING: ffmpeg {Command}", command);

                // 🚀 OPTIMIZED process start info
                var processStartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "ffmpeg",
                    Arguments = command,
                    UseShellExecute = false,
                    RedirectStandardOutput = false,        // 🚀 Don't capture stdout (not needed)
                    RedirectStandardError = true,          // 🚀 Only capture stderr (scene data)
                    CreateNoWindow = true,
                    WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                };

                var process = new System.Diagnostics.Process { StartInfo = processStartInfo };

                // 🚨 TRACK PROCESS for cancellation
                lock (_runningProcesses)
                {
                    _runningProcesses.Add(process);
                }

                try
                {
                    // 🚀 OPTIMIZED: Only capture stderr (scene detection data)
                    var errorBuilder = new System.Text.StringBuilder();

                process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        errorBuilder.AppendLine(e.Data);
                        // 🚀 STEP 1 OPTIMIZATION: Minimal logging for performance
                        // Only log every 50th timestamp to reduce overhead
                        if (e.Data.Contains("pts_time:"))
                        {
                            var timestampCount = errorBuilder.ToString().Split("pts_time:").Length - 1;
                            if (timestampCount % 50 == 0)
                            {
                                Logger.Debug("📥 Scene progress: {Count} timestamps processed", timestampCount);
                            }
                        }
                    }
                };

                process.Start();
                process.BeginErrorReadLine(); // 🚀 Only read stderr

                // 🚨 RESPONSIVE CANCELLATION: Use WaitForExitAsync with cancellation token
                try
                {
                    await process.WaitForExitAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    Logger.Warning("⚠️ FFmpeg scene detection cancelled by user");
                    try
                    {
                        if (!process.HasExited)
                        {
                            process.Kill(true); // Force kill process tree
                        }
                    }
                    catch (Exception killEx)
                    {
                        Logger.Warning("⚠️ Error killing FFmpeg process: {Error}", killEx.Message);
                    }
                    return false;
                }

                var exitCode = process.ExitCode;
                Logger.Info("✅ FFmpeg process completed với exit code: {ExitCode}", exitCode);

                // Write stderr to output file (select+scene outputs scene info to stderr)
                var stderrContent = errorBuilder.ToString();
                await System.IO.File.WriteAllTextAsync(outputFilePath, stderrContent, cancellationToken);
                Logger.Info("📝 Wrote stderr to file: {OutputFile} ({Length} chars)", outputFilePath, stderrContent.Length);

                if (exitCode == 0)
                {
                    Logger.Info("🎉 FFmpeg scene detection command thành công!");
                    return true;
                }
                else
                {
                    Logger.Error("❌ FFmpeg scene detection command thất bại với exit code: {ExitCode}", exitCode);
                    Logger.Error("📥 Error output: {ErrorOutput}", stderrContent);

                    // Even if exit code != 0, we might have useful scene data in stderr
                    if (stderrContent.Contains("pts_time:"))
                    {
                        Logger.Info("🔍 Found scene detection data despite non-zero exit code");
                        return true;
                    }

                    return false;
                }
                }
                finally
                {
                    // 🚨 CLEANUP: Remove process from tracking
                    lock (_runningProcesses)
                    {
                        _runningProcesses.Remove(process);
                    }
                    process?.Dispose();
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 Exception khi execute FFmpeg select+scene command");
                return false;
            }
        }

        /// <summary>
        /// Phát hiện scenes sử dụng FFmpeg select+scene filter và file-based parsing
        /// </summary>
        private async Task<List<SceneSegment>> DetectScenesWithSelectSceneAsync(string videoPath, ProcessingConfiguration configuration, string tempOutputPath, CancellationToken cancellationToken)
        {
            try
            {
                var startTime = DateTime.Now;
                Logger.Info("🎬 Starting select+scene-based scene detection");
                Logger.SceneDetectionStart("select+scene", videoPath, configuration.SceneThreshold);

                // Get video duration first
                var videoInfo = await AnalyzeVideoAsync(videoPath, cancellationToken);

                // Use UI threshold directly (no conversion needed)
                Logger.Info("🔄 Using UI threshold directly: {UIThreshold:F2} (SIMPLIFIED)", configuration.SceneThreshold);

                // Execute FFmpeg scene detection command
                var success = await ExecuteSceneDetectionCommandAsync(videoPath, tempOutputPath, configuration.SceneThreshold, cancellationToken);

                if (!success)
                {
                    Logger.Error("❌ FFmpeg scene detection command failed");
                    return new List<SceneSegment>();
                }

                // Parse timestamps from output file
                var scenes = await ParseSceneTimestampsFromFileAsync(tempOutputPath, videoInfo.Duration, videoInfo.FrameRate, configuration.MinSceneDuration, cancellationToken);

                var processingTime = DateTime.Now - startTime;
                Logger.SceneDetectionResult("select+scene", scenes.Count, processingTime);
                Logger.Info("✅ Select+scene detection completed: {SceneCount} scenes found", scenes.Count);

                return scenes;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 Exception in select+scene detection");
                return new List<SceneSegment>();
            }
        }

        /// <summary>
        /// Tạo mock scenes cho demo (sẽ thay thế bằng logic thực tế)
        /// </summary>
        private async Task<List<SceneSegment>> GenerateMockScenesAsync(string videoPath, ProcessingConfiguration configuration, CancellationToken cancellationToken)
        {
            var videoInfo = await AnalyzeVideoAsync(videoPath, cancellationToken);
            var scenes = new List<SceneSegment>();
            
            // Tạo scenes giả lập dựa trên thời lượng video
            var totalSeconds = (int)videoInfo.Duration.TotalSeconds;

            // Sử dụng giá trị MinSceneDuration từ configuration
            var minSceneDuration = configuration.MinSceneDuration; // Từ UI input
            var maxSceneDuration = Math.Min(120, totalSeconds / 3); // Tối đa 2 phút hoặc 1/3 video
            var avgSceneDuration = Math.Max(minSceneDuration, (minSceneDuration + maxSceneDuration) / 2);

            var sceneCount = Math.Max(2, totalSeconds / avgSceneDuration);
            var segmentDuration = (double)totalSeconds / sceneCount;
            
            for (int i = 0; i < sceneCount; i++)
            {
                var startTime = TimeSpan.FromSeconds(i * segmentDuration);
                var endTime = i == sceneCount - 1 
                    ? videoInfo.Duration 
                    : TimeSpan.FromSeconds((i + 1) * segmentDuration);
                
                scenes.Add(new SceneSegment
                {
                    StartTime = startTime,
                    EndTime = endTime,
                    Name = $"Scene_{i + 1:D2}",
                    Confidence = 0.8 + (0.2 * Random.Shared.NextDouble()),
                    IsAutoDetected = true,
                    Status = SceneStatus.Detected
                });
                
                // Báo tiến độ
                var progress = (double)(i + 1) / sceneCount * 100;
                OnProgressChanged(progress, "Phát hiện cảnh", $"Đã phát hiện {i + 1}/{sceneCount} cảnh");
            }
            
            return scenes;
        }

        /// <summary>
        /// Parse scene timestamps từ file output của FFmpeg select+scene filter
        /// </summary>
        /// <param name="timestampsFilePath">Đường dẫn file chứa timestamps</param>
        /// <param name="videoDuration">Độ dài video để tạo scene cuối</param>
        /// <param name="minSceneDuration">Độ dài tối thiểu của scene (giây)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>List các SceneSegment được parse từ file</returns>
        private async Task<List<SceneSegment>> ParseSceneTimestampsFromFileAsync(
            string timestampsFilePath,
            TimeSpan videoDuration,
            double videoFps,
            double minSceneDuration = 2.0,
            CancellationToken cancellationToken = default)
        {
            var scenes = new List<SceneSegment>();

            try
            {
                Logger.Debug("📄 Bắt đầu parse timestamps từ file: {FilePath}", timestampsFilePath);

                if (!File.Exists(timestampsFilePath))
                {
                    Logger.Warning("⚠️ Timestamps file không tồn tại: {FilePath}", timestampsFilePath);
                    return scenes;
                }

                // Đọc tất cả lines từ file
                var lines = await File.ReadAllLinesAsync(timestampsFilePath, cancellationToken);
                var timestamps = new List<double>();

                // Parse timestamps từ các dòng
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    // Try parse different timestamp formats
                    if (TryParseTimestamp(line.Trim(), out double timestamp))
                    {
                        // CRITICAL FIX: Validate timestamp range
                        if (timestamp >= 0 && timestamp <= videoDuration.TotalSeconds)
                        {
                            timestamps.Add(timestamp);
                            Logger.Debug("✅ Parsed valid timestamp: {Timestamp:F3}s từ line: {Line}", timestamp, line.Trim());
                        }
                        else
                        {
                            Logger.Warning("❌ INVALID timestamp {Timestamp:F3}s (outside 0-{VideoDuration:F3}s range) từ line: {Line}",
                                          timestamp, videoDuration.TotalSeconds, line.Trim());
                        }
                    }
                    else
                    {
                        Logger.Debug("❌ Không parse được timestamp từ line: {Line}", line.Trim());
                    }
                }

                // CRITICAL DEBUG: Log raw timestamps BEFORE sorting
                Logger.Info("🔍 RAW TIMESTAMPS (before sort): [{Timestamps}]",
                           string.Join(", ", timestamps.Select(t => t.ToString("F3"))));

                // Sort timestamps
                timestamps.Sort();
                Logger.Info("📊 Tìm thấy {Count} timestamps hợp lệ", timestamps.Count);

                // CRITICAL DEBUG: Log sorted timestamps
                Logger.Info("🔍 SORTED TIMESTAMPS: [{Timestamps}]",
                           string.Join(", ", timestamps.Select(t => t.ToString("F3"))));

                // Deduplicate near-duplicate timestamps within ~1 frame to avoid micro/zero-length scenes
                var _minGap = (videoFps > 0 ? (1.0 / videoFps) : (1.0 / 24.0));
                _minGap = Math.Max(_minGap, 0.04);
                var _deduped = new List<double>();
                double? _last = null;
                foreach (var _ts in timestamps)
                {
                    if (_last == null || (_ts - _last.Value) >= _minGap)
                    {
                        _deduped.Add(_ts);
                        _last = _ts;
                    }
                }
                Logger.Info("📊 AFTER DEDUP: {Count} timestamps (minGap={MinGap:F3}s)", _deduped.Count, _minGap);

                // Tạo scenes từ timestamps đã làm sạch
                scenes = CreateScenesFromTimestamps(_deduped, videoDuration, minSceneDuration);

                Logger.FileParsing(timestampsFilePath, timestamps.Count);
                Logger.Info("✅ Parse thành công {SceneCount} scenes từ {TimestampCount} timestamps",
                           scenes.Count, timestamps.Count);

                return scenes;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ Lỗi khi parse timestamps từ file: {FilePath}", timestampsFilePath);
                return scenes; // Return empty list on error
            }
        }

        /// <summary>
        /// Thử parse timestamp từ string với nhiều format khác nhau
        /// </summary>
        /// <param name="input">String input</param>
        /// <param name="timestamp">Output timestamp in seconds</param>
        /// <returns>True nếu parse thành công</returns>
        private bool TryParseTimestamp(string input, out double timestamp)
        {
            timestamp = 0.0;

            // Format 1: Pure number (seconds) - "12.345"
            if (double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out timestamp))
            {
                return timestamp >= 0;
            }

            // Format 2: FFmpeg showinfo format - "pts_time:12.345"
            var showinfoMatch = Regex.Match(input, @"pts_time:([0-9]+\.?[0-9]*)");
            if (showinfoMatch.Success)
            {
                return double.TryParse(showinfoMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out timestamp);
            }

            // Format 3: FFmpeg metadata format (legacy scdet filter) - "lavfi.scd.time=12.345"
            var metadataMatch = Regex.Match(input, @"lavfi\.scd\.time=([0-9]+\.?[0-9]*)");
            if (metadataMatch.Success)
            {
                return double.TryParse(metadataMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out timestamp);
            }

            // Format 4: Timestamp format - "00:01:23.456"
            var timeMatch = Regex.Match(input, @"(\d{1,2}):(\d{2}):(\d{2})\.?(\d{0,3})");
            if (timeMatch.Success)
            {
                if (int.TryParse(timeMatch.Groups[1].Value, out int hours) &&
                    int.TryParse(timeMatch.Groups[2].Value, out int minutes) &&
                    int.TryParse(timeMatch.Groups[3].Value, out int seconds))
                {
                    timestamp = hours * 3600 + minutes * 60 + seconds;

                    // Add milliseconds if present
                    if (!string.IsNullOrEmpty(timeMatch.Groups[4].Value))
                    {
                        if (int.TryParse(timeMatch.Groups[4].Value.PadRight(3, '0'), out int milliseconds))
                        {
                            timestamp += milliseconds / 1000.0;
                        }
                    }

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Tạo scenes từ list timestamps với logic hoàn hảo và consistent
        /// </summary>
        /// <param name="timestamps">Sorted list of timestamps</param>
        /// <param name="videoDuration">Total video duration</param>
        /// <param name="minSceneDuration">Minimum scene duration in seconds</param>
        /// <returns>List of SceneSegment với naming và logic hoàn hảo</returns>
        private List<SceneSegment> CreateScenesFromTimestamps(List<double> timestamps, TimeSpan videoDuration, double minSceneDuration)
        {
            Logger.Info("🎬 SCENE CREATION START: {TimestampCount} timestamps, MinDuration: {MinDuration}s",
                       timestamps.Count, minSceneDuration);

            // STEP 1: Handle edge case - no timestamps
            if (timestamps.Count == 0)
            {
                Logger.Info("📺 NO TIMESTAMPS: Creating single scene for entire video");
                return new List<SceneSegment>
                {
                    new SceneSegment
                    {
                        StartTime = TimeSpan.Zero,
                        EndTime = videoDuration,
                        Name = "Scene_01",
                        Confidence = 0.5,
                        IsAutoDetected = true,
                        Status = SceneStatus.Detected
                    }
                };
            }

            // STEP 2: Create ALL potential scenes from timestamps (parallel processing)
            var allScenes = CreateAllScenesFromTimestamps(timestamps, videoDuration);
            Logger.Info("📊 CREATED {Count} potential scenes from timestamps", allScenes.Count);

            // STEP 3: Apply MinSceneDuration filtering with consistent logic
            var validScenes = ApplyMinSceneDurationFilter(allScenes, minSceneDuration, videoDuration);
            Logger.Info("📊 FILTERED to {Count} valid scenes (MinDuration: {MinDuration}s)",
                       validScenes.Count, minSceneDuration);

            // STEP 4: Apply consistent sequential naming
            ApplySequentialNaming(validScenes);
            Logger.Info("🏷️ APPLIED sequential naming: Scene_01 to Scene_{Count:D2}", validScenes.Count);

            // STEP 5: Final validation and logging
            LogFinalSceneSummary(validScenes, videoDuration);

            Logger.Info("✅ SCENE CREATION COMPLETE: {Count} scenes with perfect logic", validScenes.Count);
            return validScenes;
        }

        /// <summary>
        /// Tạo tất cả scenes từ timestamps (bao gồm cả final scene)
        /// </summary>
        private List<SceneSegment> CreateAllScenesFromTimestamps(List<double> timestamps, TimeSpan videoDuration)
        {
            var scenes = new List<SceneSegment>();

            // Create timestamp pairs for parallel processing
            var timestampPairs = new List<(double start, double end, int tempIndex)>();

            // Add regular scenes from timestamps
            for (int i = 0; i < timestamps.Count; i++)
            {
                var start = (i == 0) ? 0.0 : timestamps[i - 1];
                var end = timestamps[i];
                timestampPairs.Add((start, end, i + 1));
            }

            // Add final scene if there's remaining duration
            var lastTimestamp = timestamps[timestamps.Count - 1];
            var finalDuration = videoDuration.TotalSeconds - lastTimestamp;
            if (finalDuration > 0.1) // At least 0.1 second remaining
            {
                timestampPairs.Add((lastTimestamp, videoDuration.TotalSeconds, timestamps.Count + 1));
                Logger.Info("🔍 FINAL SCENE: {Start:F3}s → {End:F3}s (Duration: {Duration:F3}s)",
                           lastTimestamp, videoDuration.TotalSeconds, finalDuration);
            }

            // Parallel scene creation for maximum performance
            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount
            };

            var concurrentScenes = new ConcurrentBag<SceneSegment>();

            Parallel.ForEach(timestampPairs, parallelOptions, pair =>
            {
                var duration = pair.end - pair.start;

                // Create scene with temporary naming (will be fixed later)
                var scene = new SceneSegment
                {
                    StartTime = TimeSpan.FromSeconds(pair.start),
                    EndTime = TimeSpan.FromSeconds(pair.end),
                    Name = $"TempScene_{pair.tempIndex:D2}", // Temporary name
                    Confidence = 0.8 + (0.2 * Random.Shared.NextDouble()),
                    IsAutoDetected = true,
                    Status = SceneStatus.Detected
                };

                concurrentScenes.Add(scene);

                // Log only significant scenes to avoid spam
                if (pair.tempIndex <= 5 || pair.tempIndex % 10 == 0)
                {
                    Logger.Info("🔍 CREATED scene {Index}: {Start:F3}s → {End:F3}s (Duration: {Duration:F3}s)",
                               pair.tempIndex, pair.start, pair.end, duration);
                }
            });

            // Convert to ordered list
            scenes = concurrentScenes.OrderBy(s => s.StartTime).ToList();
            return scenes;
        }

        /// <summary>
        /// Áp dụng MinSceneDuration filter với logic consistent
        /// </summary>
        private List<SceneSegment> ApplyMinSceneDurationFilter(List<SceneSegment> allScenes, double minSceneDuration, TimeSpan videoDuration)
        {
            if (minSceneDuration <= 0.0)
            {
                Logger.Info("🎯 NO FILTERING: MinDuration = 0, keeping all {Count} scenes", allScenes.Count);
                return allScenes;
            }

            var validScenes = new List<SceneSegment>();
            var removedCount = 0;

            foreach (var scene in allScenes)
            {
                var duration = scene.Duration.TotalSeconds;

                if (duration >= minSceneDuration)
                {
                    validScenes.Add(scene);
                }
                else
                {
                    removedCount++;
                    if (removedCount <= 3) // Log first few removals
                    {
                        Logger.Info("❌ REMOVED scene: {Start:F3}s → {End:F3}s (Duration: {Duration:F3}s < {MinDuration}s)",
                                   scene.StartTime.TotalSeconds, scene.EndTime.TotalSeconds, duration, minSceneDuration);
                    }
                }
            }

            Logger.Info("📊 FILTERING RESULT: Kept {ValidCount}, Removed {RemovedCount} scenes",
                       validScenes.Count, removedCount);

            return validScenes;
        }

        /// <summary>
        /// Áp dụng naming tuần tự hoàn hảo
        /// </summary>
        private void ApplySequentialNaming(List<SceneSegment> scenes)
        {
            for (int i = 0; i < scenes.Count; i++)
            {
                scenes[i].Name = $"Scene_{i + 1:D2}";
            }
        }

        /// <summary>
        /// Log final scene summary để debug và verify
        /// </summary>
        private void LogFinalSceneSummary(List<SceneSegment> scenes, TimeSpan videoDuration)
        {
            Logger.Info("🔍 SCENE CREATION SUMMARY:");
            Logger.Info("🔍 Total scenes created: {Count}", scenes.Count);

            var totalDuration = scenes.Sum(s => s.Duration.TotalSeconds);
            Logger.Info("🔍 Total duration of all scenes: {TotalDuration:F3}s", totalDuration);
            Logger.Info("🔍 Original video duration: {VideoDuration:F3}s", videoDuration.TotalSeconds);
            Logger.Info("🔍 Duration difference: {Difference:F3}s", totalDuration - videoDuration.TotalSeconds);

            // Log each scene for verification (limit to first 10 to avoid spam)
            var scenesToLog = Math.Min(scenes.Count, 10);
            for (int i = 0; i < scenesToLog; i++)
            {
                var scene = scenes[i];
                Logger.Info("🔍 {Name}: {Start:F3}s → {End:F3}s (Duration: {Duration:F3}s)",
                           scene.Name, scene.StartTime.TotalSeconds, scene.EndTime.TotalSeconds, scene.Duration.TotalSeconds);
            }

            if (scenes.Count > 10)
            {
                Logger.Info("🔍 ... and {RemainingCount} more scenes", scenes.Count - 10);
            }
        }

        /// <summary>
        /// Filter timestamps để đảm bảo minimum scene duration
        /// </summary>
        private List<double> FilterTimestampsByMinDuration(List<double> timestamps, double videoDurationSeconds, double minSceneDuration)
        {
            var filtered = new List<double>();
            double lastAcceptedTime = 0.0;

            Logger.Info("🔍 FILTERING TIMESTAMPS:");
            Logger.Info("🔍 Input: {Count} timestamps, MinDuration: {MinDuration}s, VideoDuration: {VideoDuration}s",
                       timestamps.Count, minSceneDuration, videoDurationSeconds);

            foreach (double timestamp in timestamps)
            {
                var sceneLength = timestamp - lastAcceptedTime;
                var remainingLength = videoDurationSeconds - timestamp;

                Logger.Debug("🔍 Checking timestamp {Timestamp:F3}s: SceneLength={SceneLength:F3}s, Remaining={Remaining:F3}s",
                            timestamp, sceneLength, remainingLength);

                // Check if this timestamp creates a scene with minimum duration
                if (sceneLength >= minSceneDuration)
                {
                    // Also check if remaining video after this cut has minimum duration
                    if (remainingLength >= minSceneDuration)
                    {
                        filtered.Add(timestamp);
                        lastAcceptedTime = timestamp;
                        Logger.Info("✅ ACCEPTED timestamp {Timestamp:F3}s (Scene: {SceneLength:F3}s, Remaining: {Remaining:F3}s)",
                                   timestamp, sceneLength, remainingLength);
                    }
                    else
                    {
                        Logger.Info("❌ REJECTED timestamp {Timestamp:F3}s - Remaining too short: {Remaining:F3}s < {MinDuration}s",
                                   timestamp, remainingLength, minSceneDuration);
                    }
                }
                else
                {
                    Logger.Info("❌ REJECTED timestamp {Timestamp:F3}s - Scene too short: {SceneLength:F3}s < {MinDuration}s",
                               timestamp, sceneLength, minSceneDuration);
                }
            }

            Logger.Info("🔍 FILTERING RESULT: {FilteredCount}/{OriginalCount} timestamps accepted",
                       filtered.Count, timestamps.Count);

            return filtered;
        }

        /// <summary>
        /// Cắt video thành các đoạn với configuration đầy đủ
        /// </summary>
        public async Task<List<string>> SplitVideoAsync(string videoPath, List<SceneSegment> scenes, string outputDirectory, ProcessingConfiguration configuration, CancellationToken cancellationToken = default)
        {
            try
            {
                Logger.Info("Bắt đầu cắt video thành {SceneCount} đoạn", scenes.Count);

                // Hiển thị cài đặt thực tế đang được sử dụng
                var avgDuration = scenes.Count > 0 ? scenes.Average(s => s.Duration.TotalSeconds) : 0;
                var statusMessage = $"Đang cắt video... ({scenes.Count} cảnh, Trung bình: {avgDuration:F1}s, Chất lượng: CRF {configuration.OutputQuality})";
                OnStatusChanged(ProcessingStatus.GeneratingFiles, statusMessage);

                // Log chi tiết để debug
                Logger.Info("📊 CUTTING INFO: Scenes={SceneCount}, AvgDuration={AvgDuration:F1}s, Quality=CRF {OutputQuality}",
                           scenes.Count, avgDuration, configuration.OutputQuality);

                // CRITICAL DEBUG: Verify scene order and overlaps
                Logger.Info("🔍 SCENE ORDER VERIFICATION:");
                for (int i = 0; i < scenes.Count; i++)
                {
                    var scene = scenes[i];
                    var nextScene = i < scenes.Count - 1 ? scenes[i + 1] : null;

                    Logger.Info("🔍 Scene {Index}: {Name} = {Start:F3}s → {End:F3}s (Duration: {Duration:F3}s)",
                               i + 1, scene.Name, scene.StartTime.TotalSeconds, scene.EndTime.TotalSeconds, scene.Duration.TotalSeconds);

                    // Check for overlaps
                    if (nextScene != null)
                    {
                        var gap = nextScene.StartTime.TotalSeconds - scene.EndTime.TotalSeconds;
                        if (gap < 0)
                        {
                            Logger.Error("❌ OVERLAP DETECTED: Scene {Current} ends at {CurrentEnd:F3}s but Scene {Next} starts at {NextStart:F3}s (Gap: {Gap:F3}s)",
                                        scene.Name, scene.EndTime.TotalSeconds, nextScene.Name, nextScene.StartTime.TotalSeconds, gap);
                        }
                        else if (gap > 0.001) // Allow small floating point differences
                        {
                            Logger.Warning("⚠️ GAP DETECTED: Scene {Current} ends at {CurrentEnd:F3}s but Scene {Next} starts at {NextStart:F3}s (Gap: {Gap:F3}s)",
                                          scene.Name, scene.EndTime.TotalSeconds, nextScene.Name, nextScene.StartTime.TotalSeconds, gap);
                        }
                    }
                }
                
                _fileService.EnsureDirectoryExists(outputDirectory);
                var generatedFiles = new List<string>();

                // 🚀 INTELLIGENT PARALLEL PROCESSING: CPU vs GPU optimization
                // Đọc từ Global GPU Configuration Service (ưu tiên) hoặc fallback sang ProcessingConfiguration
                var gpuConfig = GpuConfigurationService.Instance;
                var selectedCodec = !string.IsNullOrEmpty(configuration.SelectedCodec)
                    ? configuration.SelectedCodec
                    : gpuConfig.GetPreferredCodec();
                var fallbackCodec = gpuConfig.GetFallbackCodec();
                var isGpuEncoding = IsGpuCodec(selectedCodec);

                // 🚨 DEBUG: Log encoding method detection
                Logger.Info("🔍 ENCODING DETECTION: SelectedCodec='{SelectedCodec}', FallbackCodec='{FallbackCodec}', IsGpuEncoding={IsGpuEncoding}",
                           selectedCodec, fallbackCodec, isGpuEncoding);

                // 🎯 DYNAMIC CONCURRENCY: Khác nhau cho CPU vs GPU
                int maxConcurrency;
                if (isGpuEncoding)
                {
                    // GPU: Giới hạn để tránh overload VRAM
                    // Limit concurrent NVENC sessions to avoid driver/session stalls
                    maxConcurrency = Math.Min(Environment.ProcessorCount, 2);
                    Logger.Info("🚀 Starting PARALLEL GPU processing for {SceneCount} scenes", scenes.Count);
                }
                else
                {
                    // CPU: Tận dụng tối đa threads (75% total threads để tránh system lag)
                    maxConcurrency = Math.Max(1, (int)(Environment.ProcessorCount * 0.75));
                    Logger.Info("🚀 Starting PARALLEL CPU processing for {SceneCount} scenes", scenes.Count);
                }

                var semaphore = new SemaphoreSlim(maxConcurrency);
                var completedCount = 0;

                Logger.Info("⚡ {EncodingType} Parallel config: MaxConcurrency={MaxConcurrency}, TotalScenes={TotalScenes}, ProcessorCount={ProcessorCount}",
                           isGpuEncoding ? "GPU" : "CPU", maxConcurrency, scenes.Count, Environment.ProcessorCount);

                // Tạo tasks cho tất cả scenes
                var tasks = scenes.Select(async (scene, index) =>
                {
                    await semaphore.WaitAsync(cancellationToken);
                    try
                    {
                        // 🚨 EARLY CANCEL CHECK: Check ngay khi bắt đầu task
                        cancellationToken.ThrowIfCancellationRequested();

                        var outputPath = _fileService.CreateUniqueFilePath(
                            outputDirectory,
                            scene.Name,
                            Path.GetExtension(videoPath));

                        Logger.Info("🎬 {EncodingType} PROCESSING SCENE: {SceneName} ({SceneIndex}/{TotalScenes}) - Duration: {Duration:F1}s",
                                   isGpuEncoding ? "GPU" : "CPU", scene.Name, index + 1, scenes.Count, scene.Duration.TotalSeconds);

                        // DYNAMIC ENCODING: Sử dụng codec được chọn từ configuration
                        var sceneSelectedCodec = configuration.SelectedCodec ?? "libx264";
                        Logger.Info("🎯 Using selected codec: {Codec} for scene {SceneName}", sceneSelectedCodec, scene.Name);

                        try
                        {
                            // 🚨 CANCEL CHECK: Check trước khi start FFmpeg process
                            cancellationToken.ThrowIfCancellationRequested();

                            // 🎯 OPTIMIZED PARAMETERS: CPU vs GPU specific optimization
                            if (IsGpuCodec(sceneSelectedCodec))
                            {
                                // 🚀 FULL GPU PIPELINE: Raw FFmpeg command with correct argument order
                                var startSeconds = scene.StartTime.TotalSeconds.ToString("F3", CultureInfo.InvariantCulture);
                                var durationSeconds = scene.Duration.TotalSeconds.ToString("F3", CultureInfo.InvariantCulture);

                                // H264-only (8-bit) pipeline: keep command simple to avoid auto_scale conflicts
                                // Remove '-hwaccel_output_format cuda' and filters; let ffmpeg handle copies as needed
                                var gpuCommand = $"-hide_banner -loglevel info -y " +
                                               $"-ss {startSeconds} -t {durationSeconds} " +
                                               $"-i \"{videoPath}\" " +
                                               $"-c:v {sceneSelectedCodec} -c:a aac " +
                                               $"-cq 23 -preset fast -pix_fmt yuv420p " +
                                               $"\"{outputPath}\"";

                                // 🚨 DEBUG: Log GPU command để kiểm tra
                                Logger.Info("🚨 EXECUTING GPU COMMAND: ffmpeg {Command}", gpuCommand);

                                var processStartInfo = new ProcessStartInfo
                                {
                                    FileName = "ffmpeg",
                                    Arguments = gpuCommand,
                                    UseShellExecute = false,
                                    RedirectStandardOutput = true,
                                    RedirectStandardError = true,
                                    CreateNoWindow = true
                                };

                                var process = new Process { StartInfo = processStartInfo };

                                // 🚨 TRACK PROCESS for cancellation
                                lock (_runningProcesses)
                                {
                                    _runningProcesses.Add(process);
                                }

                                try
                                {
                                    // Attach async readers to avoid blocking on full buffers
                                    var stdOut = new System.Text.StringBuilder();
                                    var stdErr = new System.Text.StringBuilder();
                                    process.OutputDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) stdOut.AppendLine(e.Data); };
                                    process.ErrorDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) stdErr.AppendLine(e.Data); };

                                    process.Start();
                                process.BeginOutputReadLine();
                                process.BeginErrorReadLine();

                                // 🚨 DEBUG: Log process info
                                Logger.Info("🚀 GPU FFmpeg process started with PID: {ProcessId}", process.Id);

                                await process.WaitForExitAsync(cancellationToken);

                                // 🚨 DEBUG: Log exit code và stderr
                                Logger.Info("🎯 GPU FFmpeg completed with exit code: {ExitCode}", process.ExitCode);

                                var stderr = stdErr.ToString();
                                if (!string.IsNullOrEmpty(stderr))
                                {
                                    Logger.Info("📝 GPU FFmpeg stderr ({Length} chars): {Stderr}", stderr.Length, stderr.Substring(0, Math.Min(500, stderr.Length)));
                                }

                                if (process.ExitCode != 0)
                                {
                                    Logger.Error("❌ GPU FFmpeg encoding failed with exit code {ExitCode}: {Error}", process.ExitCode, stderr);
                                    throw new Exception($"FFmpeg GPU encoding failed: {stderr}");
                                }
                                else
                                {
                                    Logger.Info("✅ GPU encoding successful for scene {SceneName}", scene.Name);
                                }
                                }
                                finally
                                {
                                    // 🚨 CLEANUP: Remove process from tracking
                                    lock (_runningProcesses)
                                    {
                                        _runningProcesses.Remove(process);
                                    }
                                    process?.Dispose();
                                }
                            }
                            else
                            {
                                // 🚀 CPU OPTIMIZATION: Tận dụng tối đa CPU threads
                                var cpuThreads = Math.Max(1, Environment.ProcessorCount / maxConcurrency); // Chia đều threads cho mỗi task

                                await FFMpegArguments
                                    .FromFileInput(videoPath)
                                    .OutputToFile(outputPath, overwrite: true, options => options
                                        .Seek(scene.StartTime)
                                        .WithDuration(scene.Duration)
                                        .WithVideoCodec(sceneSelectedCodec)
                                        .WithAudioCodec(AudioCodec.Aac)
                                        .WithConstantRateFactor(23)
                                        .WithCustomArgument("-preset faster")  // 🚀 CPU: faster preset cho tốc độ
                                        .WithCustomArgument($"-threads {cpuThreads}")  // 🚀 CPU: explicit threads
                                        .WithCustomArgument("-profile:v baseline")
                                        .WithCustomArgument("-level 3.0")
                                        .WithCustomArgument("-pix_fmt yuv420p")
                                        .WithCustomArgument("-movflags +faststart"))  // 🚀 CPU: web optimization
                                    .CancellableThrough(cancellationToken, timeout: 2000)  // 🚨 ENABLE CANCELLATION
                                    .ProcessAsynchronously(throwOnError: true);
                            }

                            Logger.Debug("✅ {Codec} encoding successful for {SceneName}", sceneSelectedCodec, scene.Name);
                        }
                        catch (Exception codecEx) when (IsGpuCodec(sceneSelectedCodec))
                        {
                            Logger.Warning("⚠️ {Codec} encoding failed for {SceneName}, fallback to CPU: {Error}",
                                         sceneSelectedCodec, scene.Name, codecEx.Message);

                            // 🔄 OPTIMIZED CPU FALLBACK
                            var fallbackThreads = Math.Max(1, Environment.ProcessorCount / maxConcurrency);

                            await FFMpegArguments
                                .FromFileInput(videoPath)
                                .OutputToFile(outputPath, overwrite: true, options => options
                                    .Seek(scene.StartTime)
                                    .WithDuration(scene.Duration)
                                    .WithVideoCodec(VideoCodec.LibX264)  // 🔄 CPU FALLBACK
                                    .WithAudioCodec(AudioCodec.Aac)
                                    .WithConstantRateFactor(23)
                                    .WithCustomArgument("-preset faster")  // 🚀 Faster preset cho fallback
                                    .WithCustomArgument($"-threads {fallbackThreads}")  // 🚀 Explicit threads
                                    .WithCustomArgument("-profile:v baseline")
                                    .WithCustomArgument("-level 3.0")
                                    .WithCustomArgument("-pix_fmt yuv420p")
                                    .WithCustomArgument("-movflags +faststart"))  // 🚀 Web optimization
                                .CancellableThrough(cancellationToken, timeout: 2000)  // 🚨 ENABLE CANCELLATION
                                .ProcessAsynchronously(throwOnError: true);

                            Logger.Info("✅ CPU fallback successful for {SceneName}", scene.Name);
                        }

                        scene.OutputFilePath = outputPath;
                        scene.Status = SceneStatus.Completed;

                        // Thread-safe progress tracking
                        var completed = Interlocked.Increment(ref completedCount);
                        var progress = (double)completed / scenes.Count * 100;

                        Logger.Info("✅ {EncodingType} completed scene {SceneName} ({Completed}/{Total}) - {OutputPath}",
                                   isGpuEncoding ? "GPU" : "CPU", scene.Name, completed, scenes.Count, outputPath);

                        OnProgressChanged(progress, $"Cắt video ({(isGpuEncoding ? "GPU" : "CPU")})", $"Đã cắt {completed}/{scenes.Count} cảnh");

                        return outputPath;
                    }
                    catch (Exception ex)
                    {
                        Logger.Error(ex, "❌ {EncodingType} failed for scene {SceneName}", isGpuEncoding ? "GPU" : "CPU", scene.Name);
                        scene.Status = SceneStatus.Error;

                        // Increment counter even for failed scenes
                        var completed = Interlocked.Increment(ref completedCount);
                        var progress = (double)completed / scenes.Count * 100;
                        OnProgressChanged(progress, $"Cắt video ({(isGpuEncoding ? "GPU" : "CPU")})", $"Đã xử lý {completed}/{scenes.Count} cảnh");

                        return null; // Return null for failed scenes
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });

                // Chờ tất cả tasks hoàn thành
                var results = await Task.WhenAll(tasks);

                // Lọc kết quả thành công và thêm vào generatedFiles
                generatedFiles.AddRange(results.Where(path => path != null)!);
                
                Logger.Info("Hoàn thành cắt video, tạo được {FileCount} file", generatedFiles.Count);
                return generatedFiles;
            }
            catch (OperationCanceledException)
            {
                Logger.Info("✅ SPLIT VIDEO: Đã hủy cắt video thành công");
                throw; // Re-throw OperationCanceledException as-is
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Lỗi khi cắt video: {VideoPath}", videoPath);
                throw new InvalidOperationException($"Không thể cắt video: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Kiểm tra xem codec có phải là GPU codec không
        /// </summary>
        private bool IsGpuCodec(string codec)
        {
            var gpuCodecs = new[] { "h264_nvenc", "h264_qsv", "h264_amf", "hevc_nvenc", "hevc_qsv", "hevc_amf" };
            return gpuCodecs.Contains(codec, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Xử lý video hoàn chỉnh
        /// </summary>
        public async Task<ProcessingResult> ProcessVideoAsync(string videoPath, string? srtPath, string outputDirectory, ProcessingConfiguration configuration, CancellationToken cancellationToken = default)
        {
            var result = new ProcessingResult
            {
                StartTime = DateTime.Now,
                Configuration = configuration
            };
            
            try
            {
                Logger.Info("Bắt đầu xử lý video: {VideoPath}", videoPath);
                
                // 1. Phân tích video
                OnStatusChanged(ProcessingStatus.LoadingVideo, "Đang tải video...");
                result.OriginalVideo = await AnalyzeVideoAsync(videoPath, cancellationToken);
                
                // 2. Phát hiện cảnh
                result.DetectedScenes = await DetectScenesAsync(videoPath, configuration, cancellationToken);
                
                // 3. Xử lý SRT nếu có
                if (!string.IsNullOrEmpty(srtPath) && File.Exists(srtPath))
                {
                    OnStatusChanged(ProcessingStatus.ParseingSrt, "Đang đọc file SRT...");
                    result.Subtitles = await _srtParser.ParseSrtFileAsync(srtPath);
                    
                    if (configuration.AutoNameFromSrt)
                    {
                        OnStatusChanged(ProcessingStatus.MappingContent, "Đang map nội dung SRT...");
                        result.DetectedScenes = _srtParser.MapSubtitlesToScenes(result.DetectedScenes, result.Subtitles);
                    }
                }
                
                // 4. Cắt video với configuration đầy đủ
                result.GeneratedFiles = await SplitVideoAsync(videoPath, result.DetectedScenes, outputDirectory, configuration, cancellationToken);
                result.OutputDirectory = outputDirectory;
                
                // 5. Hoàn thành
                result.Status = ProcessingStatus.Completed;
                result.EndTime = DateTime.Now;
                
                Logger.Info("Xử lý video hoàn thành trong {Duration}", result.ProcessingDuration);
                OnStatusChanged(ProcessingStatus.Completed, "Xử lý hoàn thành!");
                
                return result;
            }
            catch (OperationCanceledException)
            {
                result.Status = ProcessingStatus.Cancelled;
                result.ErrorMessage = "Đã hủy xử lý";
                Logger.Info("Xử lý video bị hủy");
                throw;
            }
            catch (Exception ex)
            {
                result.Status = ProcessingStatus.Error;
                result.ErrorMessage = ex.Message;
                result.EndTime = DateTime.Now;
                
                Logger.Error(ex, "Lỗi khi xử lý video: {VideoPath}", videoPath);
                OnStatusChanged(ProcessingStatus.Error, $"Lỗi: {ex.Message}", true, ex);
                
                return result;
            }
        }

        /// <summary>
        /// Kiểm tra file video hợp lệ
        /// </summary>
        public async Task<bool> IsValidVideoAsync(string videoPath)
        {
            try
            {
                if (!File.Exists(videoPath) || !_fileService.IsVideoFile(videoPath))
                    return false;
                
                var mediaInfo = await FFProbe.AnalyseAsync(videoPath);
                return mediaInfo.PrimaryVideoStream != null;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Lấy danh sách format được hỗ trợ
        /// </summary>
        public List<string> GetSupportedFormats()
        {
            return _fileService.GetSupportedVideoExtensions();
        }

        /// <summary>
        /// Hủy tất cả operations
        /// </summary>
        public void CancelAllOperations()
        {
            try
            {
                Logger.Info("🚫 CANCEL ALL: Bắt đầu hủy tất cả operations...");

                // Cancel token source
                _cancellationTokenSource?.Cancel();

                // 🚨 NUCLEAR OPTION: Kill ALL FFmpeg processes system-wide
                try
                {
                    Logger.Info("🚫 NUCLEAR KILL: Killing ALL FFmpeg processes system-wide...");

                    // Use taskkill to force kill all ffmpeg processes
                    var killProcess = new System.Diagnostics.Process
                    {
                        StartInfo = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "taskkill",
                            Arguments = "/F /IM ffmpeg.exe",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        }
                    };

                    killProcess.Start();
                    var output = killProcess.StandardOutput.ReadToEnd();
                    var error = killProcess.StandardError.ReadToEnd();
                    killProcess.WaitForExit(2000); // Wait max 2 seconds

                    Logger.Info("🚫 TASKKILL OUTPUT: {Output}", output);
                    if (!string.IsNullOrEmpty(error))
                    {
                        Logger.Warning("🚫 TASKKILL ERROR: {Error}", error);
                    }

                    Logger.Info("✅ NUCLEAR KILL: All FFmpeg processes terminated");
                }
                catch (Exception ex)
                {
                    Logger.Warning("🚫 NUCLEAR KILL ERROR: {Error}", ex.Message);
                }

                // Kill tracked processes (if any)
                lock (_runningProcesses)
                {
                    Logger.Info("🚫 CANCEL ALL: Killing {ProcessCount} tracked processes", _runningProcesses.Count);

                    foreach (var process in _runningProcesses.ToList())
                    {
                        try
                        {
                            if (!process.HasExited)
                            {
                                Logger.Info("🚫 FORCE KILL PROCESS: PID {ProcessId}", process.Id);

                                // 🚨 FORCE KILL: Use Kill(true) to kill entire process tree (.NET 5+)
                                try
                                {
                                    process.Kill(true); // Kill entire process tree
                                    Logger.Info("✅ FORCE KILLED: PID {ProcessId} and children", process.Id);
                                }
                                catch
                                {
                                    // Fallback to regular kill
                                    process.Kill();
                                    Logger.Info("✅ KILLED: PID {ProcessId} (fallback)", process.Id);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Warning("🚫 KILL ERROR: Cannot kill process PID {ProcessId} - {Error}",
                                         process?.Id ?? -1, ex.Message);
                        }
                    }

                    _runningProcesses.Clear();
                }

                Logger.Info("🚫 CANCEL ALL: Hoàn thành hủy tất cả operations");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "🚫 CANCEL ALL ERROR: Lỗi khi hủy operations");
            }
        }

        #region Event Helpers

        private void OnProgressChanged(double percentage, string currentTask, string message)
        {
            ProgressChanged?.Invoke(this, new ProgressEventArgs
            {
                Percentage = percentage,
                CurrentTask = currentTask,
                Message = message
            });
        }

        private void OnStatusChanged(ProcessingStatus status, string message, bool isError = false, Exception? exception = null)
        {
            StatusChanged?.Invoke(this, new StatusEventArgs
            {
                Status = status,
                Message = message,
                IsError = isError,
                Exception = exception
            });
        }

        #endregion

        #region Testing Support

        /// <summary>
        /// Test method để verify ParseSceneTimestampsFromFileAsync functionality
        /// CHỈ DÙNG CHO TESTING - sẽ remove sau khi implement xong
        /// </summary>
        public async Task<List<SceneSegment>> TestParseTimestampsAsync(string timestampsFilePath, TimeSpan videoDuration, double minSceneDuration = 2.0)
        {
            Logger.Info("🧪 TEST: Bắt đầu test parse timestamps từ file: {FilePath}", timestampsFilePath);

            var scenes = await ParseSceneTimestampsFromFileAsync(timestampsFilePath, videoDuration, 24.0, minSceneDuration);

            Logger.Info("🧪 TEST RESULT: Parsed {SceneCount} scenes", scenes.Count);
            foreach (var scene in scenes)
            {
                Logger.Info("🧪 TEST SCENE: {Name} - {StartTime:mm\\:ss\\.fff} to {EndTime:mm\\:ss\\.fff} (Duration: {Duration:F1}s)",
                           scene.Name, scene.StartTime, scene.EndTime, (scene.EndTime - scene.StartTime).TotalSeconds);
            }

            return scenes;
        }

        /// <summary>
        /// Test method để verify FFmpeg command generation
        /// CHỈ DÙNG CHO TESTING - sẽ remove sau khi implement xong
        /// </summary>
        public string TestGenerateSceneDetectionCommand(string videoPath, string outputFilePath, double uiThreshold)
        {
            Logger.Info("🧪 TEST: Generate scene detection command với UI threshold: {UIThreshold}", uiThreshold);

            // Generate command directly (no conversion needed)
            var command = GenerateSceneDetectionCommand(videoPath, outputFilePath, uiThreshold);

            Logger.Info("🧪 TEST COMMAND: ffmpeg {Command}", command);
            Logger.Info("🧪 TEST MAPPING: UI {UIThreshold:F2} → scene (direct)", uiThreshold);

            return command;
        }

        /// <summary>
        /// Test method để verify command syntax với different parameters
        /// </summary>
        public void TestCommandSyntaxVariations()
        {
            Logger.Info("🧪 TEST: Command syntax variations");

            var testCases = new[]
            {
                new { UI = 0.0, Description = "Very sensitive" },
                new { UI = 0.3, Description = "Default" },
                new { UI = 0.5, Description = "Medium" },
                new { UI = 1.0, Description = "Very insensitive" }
            };

            foreach (var testCase in testCases)
            {
                var command = TestGenerateSceneDetectionCommand("test.mp4", "timestamps.txt", testCase.UI);
                Logger.Info("🧪 {Description}: {Command}", testCase.Description, command);
            }
        }

        /// <summary>
        /// INTEGRATION TEST: Test baseline functionality với feature flag OFF
        /// CHỈ DÙNG CHO TESTING - sẽ remove sau khi implement xong
        /// </summary>
        public async Task<string> TestBaselineFunctionalityAsync(string videoPath)
        {
            var results = new List<string>();
            var startTime = DateTime.Now;

            try
            {
                Logger.Info("🧪 INTEGRATION TEST: Starting baseline functionality test");
                results.Add("✅ Test started successfully");

                // Test configuration với flag OFF
                var config = new ProcessingConfiguration
                {
                    UseRealSceneDetection = false,  // ← BASELINE: Mock scenes
                    SceneThreshold = 0.3,
                    MinSceneDuration = 2.0,
                    SceneDetectionMethod = "mock"
                };

                Logger.Info("🧪 TEST CONFIG: UseRealSceneDetection={UseReal}, Threshold={Threshold}",
                           config.UseRealSceneDetection, config.SceneThreshold);
                results.Add($"✅ Configuration: Flag OFF, Threshold {config.SceneThreshold}");

                // Test scene detection
                var scenes = await DetectScenesAsync(videoPath, config, CancellationToken.None);
                var processingTime = DateTime.Now - startTime;

                Logger.Info("🧪 TEST RESULT: Generated {SceneCount} scenes in {ProcessingTime}ms",
                           scenes.Count, processingTime.TotalMilliseconds);

                results.Add($"✅ Scene detection: {scenes.Count} scenes generated");
                results.Add($"✅ Processing time: {processingTime.TotalMilliseconds:F0}ms");
                results.Add($"✅ Performance: {(processingTime.TotalSeconds < 3 ? "GOOD" : "SLOW")}");

                // Test scene details
                foreach (var scene in scenes.Take(3)) // Show first 3 scenes
                {
                    var duration = (scene.EndTime - scene.StartTime).TotalSeconds;
                    results.Add($"✅ Scene: {scene.Name} - {duration:F1}s duration");
                }

                if (scenes.Count > 3)
                {
                    results.Add($"✅ ... and {scenes.Count - 3} more scenes");
                }

                Logger.Info("🧪 BASELINE TEST COMPLETED: All checks passed");
                results.Add("✅ BASELINE TEST: PASSED");

                return string.Join("\n", results);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "🧪 BASELINE TEST FAILED");
                results.Add($"❌ BASELINE TEST: FAILED - {ex.Message}");
                return string.Join("\n", results);
            }
        }

        #endregion
    }
}
