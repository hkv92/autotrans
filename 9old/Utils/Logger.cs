using System;
using Serilog;

namespace cutV.Utils
{
    /// <summary>
    /// Logger utility sử dụng Serilog global - Pattern 1old
    /// </summary>
    public static class Logger
    {
        /// <summary>
        /// Sử dụng global Serilog logger được setup trong App.xaml.cs
        /// </summary>
        private static ILogger _logger => Log.Logger;

        /// <summary>
        /// Log thông tin debug
        /// </summary>
        /// <param name="message">Thông báo</param>
        /// <param name="args">Tham số</param>
        public static void Debug(string message, params object[] args)
        {
            _logger.Debug(message, args);
        }

        /// <summary>
        /// Log thông tin
        /// </summary>
        /// <param name="message">Thông báo</param>
        /// <param name="args">Tham số</param>
        public static void Info(string message, params object[] args)
        {
            _logger.Information(message, args);
        }

        /// <summary>
        /// Log cảnh báo
        /// </summary>
        /// <param name="message">Thông báo</param>
        /// <param name="args">Tham số</param>
        public static void Warning(string message, params object[] args)
        {
            _logger.Warning(message, args);
        }

        /// <summary>
        /// Log lỗi
        /// </summary>
        /// <param name="message">Thông báo</param>
        /// <param name="args">Tham số</param>
        public static void Error(string message, params object[] args)
        {
            _logger.Error(message, args);
        }

        /// <summary>
        /// Log lỗi với exception
        /// </summary>
        /// <param name="exception">Exception</param>
        /// <param name="message">Thông báo</param>
        /// <param name="args">Tham số</param>
        public static void Error(Exception exception, string message, params object[] args)
        {
            _logger.Error(exception, message, args);
        }

        /// <summary>
        /// Log lỗi nghiêm trọng
        /// </summary>
        /// <param name="message">Thông báo</param>
        /// <param name="args">Tham số</param>
        public static void Fatal(string message, params object[] args)
        {
            _logger.Fatal(message, args);
        }

        /// <summary>
        /// Log lỗi nghiêm trọng với exception
        /// </summary>
        /// <param name="exception">Exception</param>
        /// <param name="message">Thông báo</param>
        /// <param name="args">Tham số</param>
        public static void Fatal(Exception exception, string message, params object[] args)
        {
            _logger.Fatal(exception, message, args);
        }

        /// <summary>
        /// Đóng logger
        /// </summary>
        public static void Close()
        {
            Log.CloseAndFlush();
        }

        // ============ SCENE DETECTION SPECIFIC LOGGING ============

        /// <summary>
        /// Log bắt đầu scene detection với method
        /// </summary>
        public static void SceneDetectionStart(string method, string videoPath, double threshold)
        {
            Info("🎬 SCENE DETECTION START: Method={Method}, Video={VideoPath}, Threshold={Threshold}",
                 method, videoPath, threshold);
        }

        /// <summary>
        /// Log kết quả scene detection
        /// </summary>
        public static void SceneDetectionResult(string method, int sceneCount, TimeSpan processingTime)
        {
            Info("✅ SCENE DETECTION RESULT: Method={Method}, Scenes={SceneCount}, Time={ProcessingTime}",
                 method, sceneCount, processingTime);
        }

        /// <summary>
        /// Log fallback to mock scenes
        /// </summary>
        public static void SceneDetectionFallback(string reason)
        {
            Warning("🔄 SCENE DETECTION FALLBACK: Reason={Reason}, switching to mock scenes", reason);
        }

        /// <summary>
        /// Log FFmpeg command execution
        /// </summary>
        public static void FFmpegCommand(string command, string tempFile)
        {
            Debug("🔧 FFMPEG COMMAND: {Command}, TempFile={TempFile}", command, tempFile);
        }

        /// <summary>
        /// Log file parsing operation
        /// </summary>
        public static void FileParsing(string filePath, int timestampCount)
        {
            Debug("📄 FILE PARSING: File={FilePath}, Timestamps={TimestampCount}", filePath, timestampCount);
        }
    }
}
