using System;

namespace cutV.Utils
{
    /// <summary>
    /// Utility class để handle scene detection parameter conversion và validation
    /// </summary>
    public static class SceneDetectionParameters
    {
        #region Constants

        /// <summary>
        /// Minimum UI threshold value (official FFmpeg select+scene range: 0.0-1.0)
        /// </summary>
        public const double UI_THRESHOLD_MIN = 0.0;

        /// <summary>
        /// Maximum UI threshold value (official FFmpeg select+scene range: 0.0-1.0)
        /// </summary>
        public const double UI_THRESHOLD_MAX = 1.0;

        /// <summary>
        /// Default UI threshold value (synchronized with scene threshold)
        /// Giá trị mặc định tối ưu: 0.2
        /// </summary>
        public const double UI_THRESHOLD_DEFAULT = 0.2;

        /// <summary>
        /// Minimum FFmpeg scdet threshold value (official range: 0-100, maximum sensitivity)
        /// </summary>
        public const double SCDET_THRESHOLD_MIN = 0.0;

        /// <summary>
        /// Maximum FFmpeg scdet threshold value (official range: 0-100)
        /// </summary>
        public const double SCDET_THRESHOLD_MAX = 100.0;

        /// <summary>
        /// Default FFmpeg scdet threshold value (official default: 10)
        /// </summary>
        public const double SCDET_THRESHOLD_DEFAULT = 10.0;

        #endregion

        #region Conversion Methods

        /// <summary>
        /// Convert UI threshold (0.0-1.0) to FFmpeg scdet threshold (0.0-100.0)
        /// </summary>
        /// <param name="uiThreshold">UI threshold from slider (0.0-1.0)</param>
        /// <returns>FFmpeg scdet threshold (0.0-100.0)</returns>
        public static double ConvertUIToScdetThreshold(double uiThreshold)
        {
            // Clamp input to valid range
            uiThreshold = ClampUIThreshold(uiThreshold);

            // Linear mapping: 0.0 → 0.0, 1.0 → 100.0
            double scdetThreshold = SCDET_THRESHOLD_MIN + (uiThreshold * (SCDET_THRESHOLD_MAX - SCDET_THRESHOLD_MIN));

            // Log conversion for debugging
            Logger.Debug("🎯 THRESHOLD CONVERSION: UI={UIThreshold:F2} → scdet={ScdetThreshold:F1}",
                         uiThreshold, scdetThreshold);

            return scdetThreshold;
        }

        /// <summary>
        /// Convert FFmpeg scdet threshold back to UI threshold (for reverse mapping)
        /// </summary>
        /// <param name="scdetThreshold">FFmpeg scdet threshold (0.0-100.0)</param>
        /// <returns>UI threshold (0.0-1.0)</returns>
        public static double ConvertScdetToUIThreshold(double scdetThreshold)
        {
            // Clamp input to valid range
            scdetThreshold = ClampScdetThreshold(scdetThreshold);

            // Reverse linear mapping: 0.0 → 0.0, 100.0 → 1.0
            double uiThreshold = (scdetThreshold - SCDET_THRESHOLD_MIN) / (SCDET_THRESHOLD_MAX - SCDET_THRESHOLD_MIN);

            return ClampUIThreshold(uiThreshold);
        }

        #endregion

        #region Validation Methods

        /// <summary>
        /// Validate UI threshold is in acceptable range (synchronized with scene threshold)
        /// </summary>
        /// <param name="uiThreshold">UI threshold to validate</param>
        /// <returns>True if valid</returns>
        public static bool IsValidUIThreshold(double uiThreshold)
        {
            return !double.IsNaN(uiThreshold) &&
                   !double.IsInfinity(uiThreshold) &&
                   uiThreshold >= UI_THRESHOLD_MIN &&
                   uiThreshold <= UI_THRESHOLD_MAX;
        }

        /// <summary>
        /// Validate scdet threshold is in acceptable range
        /// </summary>
        /// <param name="scdetThreshold">FFmpeg scdet threshold to validate</param>
        /// <returns>True if valid</returns>
        public static bool IsValidScdetThreshold(double scdetThreshold)
        {
            return !double.IsNaN(scdetThreshold) && 
                   !double.IsInfinity(scdetThreshold) &&
                   scdetThreshold >= SCDET_THRESHOLD_MIN && 
                   scdetThreshold <= SCDET_THRESHOLD_MAX;
        }

        #endregion

        #region Clamping Methods

        /// <summary>
        /// Clamp UI threshold to valid range (0.0-1.0)
        /// </summary>
        /// <param name="uiThreshold">UI threshold to clamp</param>
        /// <returns>Clamped UI threshold</returns>
        public static double ClampUIThreshold(double uiThreshold)
        {
            if (double.IsNaN(uiThreshold) || double.IsInfinity(uiThreshold))
            {
                Logger.Warning("⚠️ INVALID UI THRESHOLD: {Value}, using default {Default}",
                              uiThreshold, UI_THRESHOLD_DEFAULT);
                return UI_THRESHOLD_DEFAULT;
            }

            var clamped = Math.Max(UI_THRESHOLD_MIN, Math.Min(UI_THRESHOLD_MAX, uiThreshold));
            // Fix floating point precision: round to 2 decimal places
            return Math.Round(clamped, 2);
        }

        /// <summary>
        /// Clamp scdet threshold to valid range (8.0-14.0)
        /// </summary>
        /// <param name="scdetThreshold">scdet threshold to clamp</param>
        /// <returns>Clamped scdet threshold</returns>
        public static double ClampScdetThreshold(double scdetThreshold)
        {
            if (double.IsNaN(scdetThreshold) || double.IsInfinity(scdetThreshold))
            {
                Logger.Warning("⚠️ INVALID SCDET THRESHOLD: {Value}, using default {Default}", 
                              scdetThreshold, SCDET_THRESHOLD_DEFAULT);
                return SCDET_THRESHOLD_DEFAULT;
            }

            return Math.Max(SCDET_THRESHOLD_MIN, Math.Min(SCDET_THRESHOLD_MAX, scdetThreshold));
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Get expected scene count range based on UI threshold
        /// </summary>
        /// <param name="uiThreshold">UI threshold</param>
        /// <param name="videoDurationMinutes">Video duration in minutes</param>
        /// <returns>Tuple of (min scenes, max scenes)</returns>
        public static (int minScenes, int maxScenes) GetExpectedSceneRange(double uiThreshold, double videoDurationMinutes)
        {
            // Base scenes per minute based on threshold
            double scenesPerMinute;

            if (uiThreshold <= 0.05)
            {
                scenesPerMinute = 100.0; // Extreme sensitivity - detects every minor change
            }
            else if (uiThreshold <= 0.2)
            {
                scenesPerMinute = 20.0; // Very sensitive - for videos with many short scenes (1-5s)
            }
            else if (uiThreshold <= 0.4)
            {
                scenesPerMinute = 10.0; // Moderate - for mixed scene lengths
            }
            else if (uiThreshold <= 0.6)
            {
                scenesPerMinute = 5.0; // Less sensitive - for longer scenes
            }
            else if (uiThreshold <= 0.8)
            {
                scenesPerMinute = 2.0; // Low sensitivity - for very long scenes
            }
            else if (uiThreshold <= 0.95)
            {
                scenesPerMinute = 1.0; // Very low sensitivity - minimal cuts
            }
            else
            {
                scenesPerMinute = 0.5; // Extreme low sensitivity - only major scene changes
            }

            int baseScenes = (int)(videoDurationMinutes * scenesPerMinute);
            int minScenes = Math.Max(1, (int)(baseScenes * 0.7)); // -30%
            int maxScenes = (int)(baseScenes * 1.5); // +50%

            return (minScenes, maxScenes);
        }

        /// <summary>
        /// Get human-readable description of threshold sensitivity (synchronized range)
        /// </summary>
        /// <param name="uiThreshold">UI threshold (0.05-0.8)</param>
        /// <returns>Description string</returns>
        public static string GetThresholdDescription(double uiThreshold)
        {
            return uiThreshold switch
            {
                <= 0.1 => "Rất nhạy cảm - phát hiện nhiều cảnh",
                <= 0.2 => "Nhạy cảm - phát hiện cảnh chi tiết",
                <= 0.3 => "Cân bằng - phát hiện cảnh vừa phải",
                <= 0.5 => "Ít nhạy cảm - chỉ cảnh rõ ràng",
                <= 0.7 => "Rất ít nhạy cảm - chỉ thay đổi lớn",
                _ => "Tối thiểu - chỉ thay đổi rất lớn"
            };
        }

        #endregion

        #region Testing Support

        /// <summary>
        /// Generate test threshold values for validation (synchronized range)
        /// </summary>
        /// <returns>Array of test UI threshold values</returns>
        public static double[] GetTestThresholds()
        {
            return new double[] { 0.05, 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8 };
        }

        /// <summary>
        /// Log threshold mapping table for debugging
        /// </summary>
        public static void LogThresholdMappingTable()
        {
            Logger.Info("📊 THRESHOLD MAPPING TABLE:");
            Logger.Info("UI Threshold | scdet Threshold | Description");
            Logger.Info("-------------|-----------------|------------");
            
            foreach (double uiThreshold in GetTestThresholds())
            {
                double scdetThreshold = ConvertUIToScdetThreshold(uiThreshold);
                string description = GetThresholdDescription(uiThreshold);
                Logger.Info("{UIThreshold:F1}          | {ScdetThreshold:F1}             | {Description}", 
                           uiThreshold, scdetThreshold, description);
            }
        }

        #endregion
    }
}
