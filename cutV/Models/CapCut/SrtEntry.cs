namespace cutV.Models.CapCut
{
    /// <summary>
    /// Represents a single SRT subtitle entry
    /// </summary>
    public class SrtEntry
    {
        /// <summary>
        /// Subtitle index (1-based)
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// Start time in microseconds
        /// </summary>
        public long StartMicroseconds { get; set; }

        /// <summary>
        /// Duration in microseconds
        /// </summary>
        public long DurationMicroseconds { get; set; }

        /// <summary>
        /// Subtitle text content
        /// </summary>
        public string Text { get; set; } = "";
    }
}

