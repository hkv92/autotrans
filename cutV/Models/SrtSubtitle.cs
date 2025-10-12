using System;
using System.Collections.Generic;

namespace cutV.Models
{
    /// <summary>
    /// Đại diện cho một subtitle entry trong file SRT
    /// </summary>
    public class SrtSubtitle
    {
        /// <summary>
        /// Số thứ tự của subtitle
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// Thời điểm bắt đầu hiển thị subtitle
        /// </summary>
        public TimeSpan StartTime { get; set; }

        /// <summary>
        /// Thời điểm kết thúc hiển thị subtitle
        /// </summary>
        public TimeSpan EndTime { get; set; }

        /// <summary>
        /// Thời lượng hiển thị subtitle
        /// </summary>
        public TimeSpan Duration => EndTime - StartTime;

        /// <summary>
        /// Nội dung text của subtitle
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Nội dung text đã được làm sạch (loại bỏ HTML tags, etc.)
        /// </summary>
        public string CleanText => CleanSubtitleText(Text);

        /// <summary>
        /// Kiểm tra subtitle có chứa từ khóa không
        /// </summary>
        /// <param name="keyword">Từ khóa cần tìm</param>
        /// <returns>True nếu chứa từ khóa</returns>
        public bool ContainsKeyword(string keyword)
        {
            return !string.IsNullOrEmpty(CleanText) && 
                   CleanText.Contains(keyword, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Làm sạch text subtitle (loại bỏ HTML tags, ký tự đặc biệt)
        /// </summary>
        /// <param name="text">Text gốc</param>
        /// <returns>Text đã làm sạch</returns>
        private static string CleanSubtitleText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            // Loại bỏ HTML tags
            var cleanText = System.Text.RegularExpressions.Regex.Replace(text, "<.*?>", string.Empty);
            
            // Loại bỏ ký tự xuống dòng và khoảng trắng thừa
            cleanText = System.Text.RegularExpressions.Regex.Replace(cleanText, @"\s+", " ");
            
            return cleanText.Trim();
        }

        /// <summary>
        /// Tạo tên file từ nội dung subtitle
        /// </summary>
        /// <param name="maxLength">Độ dài tối đa của tên file</param>
        /// <returns>Tên file hợp lệ</returns>
        public string GenerateFileName(int maxLength = 50)
        {
            var cleanText = CleanText;
            if (string.IsNullOrEmpty(cleanText))
                return $"Subtitle_{Index:D3}";

            // Cắt ngắn nếu quá dài
            if (cleanText.Length > maxLength)
                cleanText = cleanText.Substring(0, maxLength);

            // Loại bỏ ký tự không hợp lệ cho tên file
            var invalidChars = System.IO.Path.GetInvalidFileNameChars();
            foreach (var c in invalidChars)
            {
                cleanText = cleanText.Replace(c, '_');
            }

            // Loại bỏ khoảng trắng thừa và thay thế bằng underscore
            cleanText = System.Text.RegularExpressions.Regex.Replace(cleanText, @"\s+", "_");

            return string.IsNullOrEmpty(cleanText) ? $"Subtitle_{Index:D3}" : cleanText;
        }
    }

    /// <summary>
    /// Collection của các SRT subtitles với các phương thức tiện ích
    /// </summary>
    public class SrtSubtitleCollection : List<SrtSubtitle>
    {
        /// <summary>
        /// Tìm subtitle tại thời điểm cụ thể
        /// </summary>
        /// <param name="time">Thời điểm cần tìm</param>
        /// <returns>Subtitle tại thời điểm đó, null nếu không tìm thấy</returns>
        public SrtSubtitle? FindSubtitleAtTime(TimeSpan time)
        {
            return this.FirstOrDefault(s => s.StartTime <= time && s.EndTime >= time);
        }

        /// <summary>
        /// Tìm tất cả subtitles trong khoảng thời gian
        /// </summary>
        /// <param name="startTime">Thời điểm bắt đầu</param>
        /// <param name="endTime">Thời điểm kết thúc</param>
        /// <returns>Danh sách subtitles trong khoảng thời gian</returns>
        public List<SrtSubtitle> FindSubtitlesInRange(TimeSpan startTime, TimeSpan endTime)
        {
            return this.Where(s => s.StartTime < endTime && s.EndTime > startTime).ToList();
        }

        /// <summary>
        /// Tìm subtitle chứa từ khóa
        /// </summary>
        /// <param name="keyword">Từ khóa cần tìm</param>
        /// <returns>Danh sách subtitles chứa từ khóa</returns>
        public List<SrtSubtitle> FindSubtitlesWithKeyword(string keyword)
        {
            return this.Where(s => s.ContainsKeyword(keyword)).ToList();
        }
    }
}
