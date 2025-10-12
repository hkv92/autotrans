using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using cutV.Models;

namespace cutV.Services
{
    /// <summary>
    /// Service để đọc và phân tích file SRT
    /// </summary>
    public class SrtParser
    {
        private static readonly Regex TimeRegex = new Regex(
            @"(\d{2}):(\d{2}):(\d{2}),(\d{3})\s*-->\s*(\d{2}):(\d{2}):(\d{2}),(\d{3})",
            RegexOptions.Compiled);

        /// <summary>
        /// Đọc file SRT và trả về danh sách subtitles
        /// </summary>
        /// <param name="srtFilePath">Đường dẫn file SRT</param>
        /// <returns>Collection subtitles</returns>
        public async Task<SrtSubtitleCollection> ParseSrtFileAsync(string srtFilePath)
        {
            if (string.IsNullOrEmpty(srtFilePath) || !File.Exists(srtFilePath))
                throw new FileNotFoundException($"File SRT không tồn tại: {srtFilePath}");

            var subtitles = new SrtSubtitleCollection();

            try
            {
                // Đọc toàn bộ file với encoding UTF-8
                var content = await File.ReadAllTextAsync(srtFilePath, Encoding.UTF8);
                
                // Nếu không đọc được với UTF-8, thử với encoding khác
                if (string.IsNullOrEmpty(content) || content.Contains("�"))
                {
                    content = await File.ReadAllTextAsync(srtFilePath, Encoding.GetEncoding("windows-1252"));
                }

                // Tách thành các block subtitle
                var blocks = content.Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var block in blocks)
                {
                    var subtitle = ParseSubtitleBlock(block.Trim());
                    if (subtitle != null)
                    {
                        subtitles.Add(subtitle);
                    }
                }

                // Sắp xếp theo thời gian
                subtitles.Sort((s1, s2) => s1.StartTime.CompareTo(s2.StartTime));
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Lỗi khi đọc file SRT: {ex.Message}", ex);
            }

            return subtitles;
        }

        /// <summary>
        /// Phân tích một block subtitle
        /// </summary>
        /// <param name="block">Nội dung block</param>
        /// <returns>SrtSubtitle hoặc null nếu không hợp lệ</returns>
        private SrtSubtitle? ParseSubtitleBlock(string block)
        {
            if (string.IsNullOrEmpty(block))
                return null;

            var lines = block.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 3)
                return null;

            try
            {
                // Dòng 1: Index
                if (!int.TryParse(lines[0].Trim(), out int index))
                    return null;

                // Dòng 2: Thời gian
                var timeMatch = TimeRegex.Match(lines[1]);
                if (!timeMatch.Success)
                    return null;

                var startTime = ParseTime(timeMatch.Groups[1].Value, timeMatch.Groups[2].Value, 
                                        timeMatch.Groups[3].Value, timeMatch.Groups[4].Value);
                var endTime = ParseTime(timeMatch.Groups[5].Value, timeMatch.Groups[6].Value, 
                                      timeMatch.Groups[7].Value, timeMatch.Groups[8].Value);

                // Dòng 3+: Text
                var textLines = new List<string>();
                for (int i = 2; i < lines.Length; i++)
                {
                    textLines.Add(lines[i].Trim());
                }

                var text = string.Join("\n", textLines);

                return new SrtSubtitle
                {
                    Index = index,
                    StartTime = startTime,
                    EndTime = endTime,
                    Text = text
                };
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Chuyển đổi thời gian từ string sang TimeSpan
        /// </summary>
        /// <param name="hours">Giờ</param>
        /// <param name="minutes">Phút</param>
        /// <param name="seconds">Giây</param>
        /// <param name="milliseconds">Mili giây</param>
        /// <returns>TimeSpan</returns>
        private TimeSpan ParseTime(string hours, string minutes, string seconds, string milliseconds)
        {
            return new TimeSpan(0, int.Parse(hours), int.Parse(minutes), int.Parse(seconds), int.Parse(milliseconds));
        }

        /// <summary>
        /// Kiểm tra file có phải là SRT hợp lệ không
        /// </summary>
        /// <param name="filePath">Đường dẫn file</param>
        /// <returns>True nếu hợp lệ</returns>
        public async Task<bool> IsValidSrtFileAsync(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return false;

            try
            {
                // Đọc 1000 ký tự đầu để kiểm tra format
                var buffer = new char[1000];
                using var reader = new StreamReader(filePath, Encoding.UTF8);
                var charsRead = await reader.ReadAsync(buffer, 0, buffer.Length);
                var sample = new string(buffer, 0, charsRead);

                // Kiểm tra có chứa pattern thời gian SRT không
                return TimeRegex.IsMatch(sample);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Map subtitles với scenes dựa trên thời gian
        /// </summary>
        /// <param name="scenes">Danh sách scenes</param>
        /// <param name="subtitles">Danh sách subtitles</param>
        /// <returns>Scenes đã được map với subtitles</returns>
        public List<SceneSegment> MapSubtitlesToScenes(List<SceneSegment> scenes, SrtSubtitleCollection subtitles)
        {
            foreach (var scene in scenes)
            {
                // Tìm subtitles trong khoảng thời gian của scene
                var sceneSubtitles = subtitles.FindSubtitlesInRange(scene.StartTime, scene.EndTime);
                
                if (sceneSubtitles.Count > 0)
                {
                    // Lấy subtitle đầu tiên làm tên scene
                    var firstSubtitle = sceneSubtitles[0];
                    scene.Name = firstSubtitle.GenerateFileName();
                    
                    // Ghép tất cả subtitle content
                    var allText = string.Join(" ", sceneSubtitles.Select(s => s.CleanText));
                    scene.SubtitleContent = allText;
                    scene.Description = allText.Length > 100 ? allText.Substring(0, 100) + "..." : allText;
                }
                else
                {
                    // Không có subtitle, tạo tên mặc định
                    scene.Name = $"Scene_{scene.StartTime:hhmm}";
                    scene.Description = $"Cảnh từ {scene.StartTime:hh\\:mm\\:ss} đến {scene.EndTime:hh\\:mm\\:ss}";
                }
            }

            return scenes;
        }

        /// <summary>
        /// Tạo file SRT mới từ danh sách subtitles
        /// </summary>
        /// <param name="subtitles">Danh sách subtitles</param>
        /// <param name="outputPath">Đường dẫn file output</param>
        /// <returns>Task</returns>
        public async Task WriteSrtFileAsync(SrtSubtitleCollection subtitles, string outputPath)
        {
            var content = new StringBuilder();

            foreach (var subtitle in subtitles.OrderBy(s => s.StartTime))
            {
                content.AppendLine(subtitle.Index.ToString());
                content.AppendLine($"{FormatTime(subtitle.StartTime)} --> {FormatTime(subtitle.EndTime)}");
                content.AppendLine(subtitle.Text);
                content.AppendLine();
            }

            await File.WriteAllTextAsync(outputPath, content.ToString(), Encoding.UTF8);
        }

        /// <summary>
        /// Format TimeSpan thành string SRT
        /// </summary>
        /// <param name="time">TimeSpan</param>
        /// <returns>String format SRT</returns>
        private string FormatTime(TimeSpan time)
        {
            return $"{time.Hours:D2}:{time.Minutes:D2}:{time.Seconds:D2},{time.Milliseconds:D3}";
        }
    }
}
