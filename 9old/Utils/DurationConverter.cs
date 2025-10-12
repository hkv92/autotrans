using System;

namespace cutV.Utils
{
    /// <summary>
    /// Utility class để convert giữa frame và giây cho MinSceneDuration
    /// </summary>
    public static class DurationConverter
    {
        #region Constants

        /// <summary>
        /// FPS mặc định khi không có thông tin video (30 fps)
        /// </summary>
        public const double DEFAULT_FPS = 30.0;

        /// <summary>
        /// Minimum frames (1 frame)
        /// </summary>
        public const int MIN_FRAMES = 1;

        /// <summary>
        /// Maximum frames (30 phút * 60 giây * 60 fps = 108000 frames)
        /// </summary>
        public const int MAX_FRAMES = 108000;

        /// <summary>
        /// Minimum seconds (0.1 giây)
        /// </summary>
        public const double MIN_SECONDS = 0.1;

        /// <summary>
        /// Maximum seconds (30 giây)
        /// </summary>
        public const double MAX_SECONDS = 30.0;

        #endregion

        #region Conversion Methods

        /// <summary>
        /// Convert từ frame sang giây
        /// </summary>
        /// <param name="frames">Số frame</param>
        /// <param name="fps">Frame rate (fps)</param>
        /// <returns>Số giây</returns>
        public static double FramesToSeconds(int frames, double fps)
        {
            if (fps <= 0) fps = DEFAULT_FPS;
            return Math.Max(MIN_SECONDS, (double)frames / fps);
        }

        /// <summary>
        /// Convert từ giây sang frame
        /// </summary>
        /// <param name="seconds">Số giây</param>
        /// <param name="fps">Frame rate (fps)</param>
        /// <returns>Số frame</returns>
        public static int SecondsToFrames(double seconds, double fps)
        {
            if (fps <= 0) fps = DEFAULT_FPS;
            return Math.Max(MIN_FRAMES, (int)Math.Round(seconds * fps));
        }

        /// <summary>
        /// Clamp frames trong phạm vi hợp lệ
        /// </summary>
        /// <param name="frames">Số frame</param>
        /// <returns>Số frame đã clamp</returns>
        public static int ClampFrames(int frames)
        {
            return Math.Max(MIN_FRAMES, Math.Min(MAX_FRAMES, frames));
        }

        /// <summary>
        /// Clamp seconds trong phạm vi hợp lệ
        /// </summary>
        /// <param name="seconds">Số giây</param>
        /// <returns>Số giây đã clamp</returns>
        public static double ClampSeconds(double seconds)
        {
            return Math.Max(MIN_SECONDS, Math.Min(MAX_SECONDS, seconds));
        }

        #endregion

        #region Validation Methods

        /// <summary>
        /// Kiểm tra fps có hợp lệ không
        /// </summary>
        /// <param name="fps">Frame rate</param>
        /// <returns>True nếu hợp lệ</returns>
        public static bool IsValidFps(double fps)
        {
            return fps > 0 && fps <= 120; // Reasonable fps range
        }

        /// <summary>
        /// Get safe fps (fallback to default if invalid)
        /// </summary>
        /// <param name="fps">Frame rate</param>
        /// <returns>Safe fps value</returns>
        public static double GetSafeFps(double fps)
        {
            return IsValidFps(fps) ? fps : DEFAULT_FPS;
        }

        #endregion

        #region FPS Consistency Validation

        /// <summary>
        /// Kiểm tra xem MinSceneDuration có phù hợp với FPS không
        /// </summary>
        /// <param name="seconds">Số giây</param>
        /// <param name="fps">Frame rate</param>
        /// <returns>True nếu tạo ra số frame nguyên</returns>
        public static bool IsFramePerfect(double seconds, double fps)
        {
            if (!IsValidFps(fps)) return false;

            var frames = seconds * fps;
            return Math.Abs(frames - Math.Round(frames)) < 0.001; // Tolerance for floating point
        }

        /// <summary>
        /// Tìm MinSceneDuration gần nhất để tạo ra frame nguyên
        /// </summary>
        /// <param name="targetSeconds">Giá trị mục tiêu</param>
        /// <param name="fps">Frame rate</param>
        /// <returns>Giá trị seconds tạo ra frame nguyên</returns>
        public static double GetFramePerfectSeconds(double targetSeconds, double fps)
        {
            if (!IsValidFps(fps)) return targetSeconds;

            var targetFrames = Math.Round(targetSeconds * fps);
            return Math.Max(MIN_SECONDS, targetFrames / fps);
        }

        /// <summary>
        /// Validate và suggest optimal MinSceneDuration cho FPS
        /// </summary>
        /// <param name="currentSeconds">Giá trị hiện tại</param>
        /// <param name="fps">Frame rate</param>
        /// <returns>Tuple (isValid, suggestedSeconds, frameCount)</returns>
        public static (bool isValid, double suggestedSeconds, int frameCount) ValidateForFps(double currentSeconds, double fps)
        {
            fps = GetSafeFps(fps);
            var frameCount = SecondsToFrames(currentSeconds, fps);
            var suggestedSeconds = FramesToSeconds(frameCount, fps);
            var isValid = Math.Abs(currentSeconds - suggestedSeconds) < 0.01;

            return (isValid, suggestedSeconds, frameCount);
        }

        #endregion

        #region Smart Time Display

        /// <summary>
        /// Format thời gian thông minh dựa trên FPS nguồn
        /// Logic: XhYmZsWf, tự động rút gọn khi tròn
        /// </summary>
        /// <param name="totalFrames">Tổng số frame</param>
        /// <param name="fps">Frame rate nguồn</param>
        /// <returns>String formatted thông minh</returns>
        public static string FormatSmartTime(int totalFrames, double fps)
        {
            if (totalFrames <= 0) return "0f";
            if (!IsValidFps(fps)) fps = DEFAULT_FPS;

            // Tính toán các đơn vị
            var framesPerSecond = (int)Math.Round(fps);
            var framesPerMinute = framesPerSecond * 60;
            var framesPerHour = framesPerMinute * 60;

            // Phân tách thời gian
            var hours = totalFrames / framesPerHour;
            var remainingAfterHours = totalFrames % framesPerHour;

            var minutes = remainingAfterHours / framesPerMinute;
            var remainingAfterMinutes = remainingAfterHours % framesPerMinute;

            var seconds = remainingAfterMinutes / framesPerSecond;
            var frames = remainingAfterMinutes % framesPerSecond;

            // Build string thông minh
            var parts = new List<string>();

            if (hours > 0) parts.Add($"{hours}h");
            if (minutes > 0) parts.Add($"{minutes}m");
            if (seconds > 0) parts.Add($"{seconds}s");
            if (frames > 0) parts.Add($"{frames}f");

            // Nếu không có gì, hiển thị 0f
            return parts.Count > 0 ? string.Join("", parts) : "0f";
        }

        /// <summary>
        /// Format thời gian từ giây với FPS nguồn
        /// </summary>
        /// <param name="seconds">Số giây</param>
        /// <param name="fps">Frame rate nguồn</param>
        /// <returns>String formatted thông minh</returns>
        public static string FormatSmartTimeFromSeconds(double seconds, double fps)
        {
            var totalFrames = SecondsToFrames(seconds, fps);
            return FormatSmartTime(totalFrames, fps);
        }

        /// <summary>
        /// Format thời gian với đơn vị cao nhất (chỉ hiển thị 1 đơn vị duy nhất)
        /// Logic: 1-23f → frames, 24f+ → seconds, 1440f+ → minutes
        /// Giới hạn: 30 phút tối đa
        /// </summary>
        /// <param name="totalFrames">Tổng số frame</param>
        /// <param name="fps">Frame rate nguồn</param>
        /// <returns>String với đơn vị cao nhất duy nhất</returns>
        public static string FormatHighestUnit(int totalFrames, double fps)
        {
            if (totalFrames <= 0) return "1f";
            if (!IsValidFps(fps)) fps = DEFAULT_FPS;

            var framesPerSecond = (int)Math.Round(fps);
            var framesPerMinute = framesPerSecond * 60;
            var maxFrames = framesPerMinute * 30; // 30 phút tối đa

            // Giới hạn tối đa 30 phút
            if (totalFrames > maxFrames) totalFrames = maxFrames;

            // Nếu dưới 1 giây → hiển thị frames
            if (totalFrames < framesPerSecond)
            {
                return $"{totalFrames}f";
            }

            // Nếu dưới 1 phút → hiển thị seconds
            if (totalFrames < framesPerMinute)
            {
                var seconds = totalFrames / framesPerSecond;
                return $"{seconds}s";
            }

            // Từ 1 phút trở lên → chỉ hiển thị minutes (bỏ qua phần lẻ)
            var minutes = totalFrames / framesPerMinute;
            return $"{minutes}p";
        }

        /// <summary>
        /// Chỉ trả về đơn vị (f/s/p) không có số
        /// Logic: 1-23f → "f", 24f → "s", 1440f → "p"
        /// </summary>
        /// <param name="totalFrames">Tổng số frame</param>
        /// <param name="fps">Frame rate nguồn</param>
        /// <returns>Chỉ đơn vị: "f", "s", hoặc "p"</returns>
        public static string GetUnitOnly(int totalFrames, double fps)
        {
            if (totalFrames <= 0) return "f";
            if (!IsValidFps(fps)) fps = DEFAULT_FPS;

            var framesPerSecond = (int)Math.Round(fps);
            var framesPerMinute = framesPerSecond * 60;

            // Nếu dưới 1 giây → "f"
            if (totalFrames < framesPerSecond)
            {
                return "f";
            }

            // Nếu dưới 1 phút → "s"
            if (totalFrames < framesPerMinute)
            {
                return "s";
            }

            // Từ 1 phút trở lên → "p"
            return "p";
        }

        /// <summary>
        /// Parse smart time string về frames
        /// Ví dụ: "1h30m45s12f" → frames
        /// </summary>
        /// <param name="smartTime">Smart time string</param>
        /// <param name="fps">Frame rate nguồn</param>
        /// <returns>Tổng số frames</returns>
        public static int ParseSmartTimeToFrames(string smartTime, double fps)
        {
            if (string.IsNullOrEmpty(smartTime)) return 0;
            if (!IsValidFps(fps)) fps = DEFAULT_FPS;

            var framesPerSecond = (int)Math.Round(fps);
            var framesPerMinute = framesPerSecond * 60;
            var framesPerHour = framesPerMinute * 60;

            var totalFrames = 0;

            // Parse hours
            var hourMatch = System.Text.RegularExpressions.Regex.Match(smartTime, @"(\d+)h");
            if (hourMatch.Success)
                totalFrames += int.Parse(hourMatch.Groups[1].Value) * framesPerHour;

            // Parse minutes
            var minuteMatch = System.Text.RegularExpressions.Regex.Match(smartTime, @"(\d+)m");
            if (minuteMatch.Success)
                totalFrames += int.Parse(minuteMatch.Groups[1].Value) * framesPerMinute;

            // Parse seconds
            var secondMatch = System.Text.RegularExpressions.Regex.Match(smartTime, @"(\d+)s");
            if (secondMatch.Success)
                totalFrames += int.Parse(secondMatch.Groups[1].Value) * framesPerSecond;

            // Parse frames
            var frameMatch = System.Text.RegularExpressions.Regex.Match(smartTime, @"(\d+)f");
            if (frameMatch.Success)
                totalFrames += int.Parse(frameMatch.Groups[1].Value);

            return Math.Max(0, totalFrames);
        }

        #endregion

        #region Display Helpers (Legacy)

        /// <summary>
        /// Format frames cho hiển thị UI (legacy)
        /// </summary>
        /// <param name="frames">Số frame</param>
        /// <returns>String formatted</returns>
        public static string FormatFrames(int frames)
        {
            return $"{frames}f";
        }

        /// <summary>
        /// Format seconds cho hiển thị UI (legacy)
        /// </summary>
        /// <param name="seconds">Số giây</param>
        /// <returns>String formatted</returns>
        public static string FormatSeconds(double seconds)
        {
            return $"{seconds:F1}s";
        }

        /// <summary>
        /// Get display text cho dual mode với smart formatting
        /// </summary>
        /// <param name="useFrameMode">True nếu dùng frame mode</param>
        /// <param name="frames">Số frame</param>
        /// <param name="seconds">Số giây</param>
        /// <param name="fps">Frame rate nguồn</param>
        /// <returns>Display text</returns>
        public static string GetSmartDisplayText(bool useFrameMode, int frames, double seconds, double fps)
        {
            return useFrameMode ? FormatSmartTime(frames, fps) : FormatSmartTimeFromSeconds(seconds, fps);
        }

        #endregion
    }
}
