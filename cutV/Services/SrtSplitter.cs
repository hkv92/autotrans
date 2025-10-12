using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Serilog;

namespace cutV.Services
{
    /// <summary>
    /// Service để chia file SRT thành các Part thông minh
    /// </summary>
    public class SrtSplitter
    {
        private readonly ILogger _logger;
        private const int TARGET_SIZE = 100; // Mục tiêu ~100 subtitle/Part
        private const int TOLERANCE = 10;    // Cho phép ±10 subtitle
        private const int MIN_SIZE = 80;     // Tối thiểu 80 subtitle

        // Pattern để tìm subtitle entries
        private static readonly Regex SubtitlePattern = new Regex(
            @"^(\d+)\s*\n" +                                    // Subtitle number
            @"(\d{2}:\d{2}:\d{2},\d{3})\s*-->\s*" +            // Start time
            @"(\d{2}:\d{2}:\d{2},\d{3})\s*\n" +                // End time
            @"(.*?)(?=\n\s*\n|\n\s*\d+\s*\n|\Z)",              // Text content
            RegexOptions.Multiline | RegexOptions.Singleline
        );

        // Pattern để tìm dấu chấm kết thúc câu
        private static readonly Regex SentenceEndPattern = new Regex(@"[.!?]\s*$");

        public SrtSplitter()
        {
            _logger = Log.ForContext<SrtSplitter>();
        }

        /// <summary>
        /// Kiểm tra xem file SRT có cần chia không
        /// </summary>
        public bool NeedsSplitting(string filePath)
        {
            try
            {
                var subtitles = ParseSrtFile(filePath);
                return subtitles.Count > TARGET_SIZE + TOLERANCE;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error checking if file needs splitting: {Path}", filePath);
                return false;
            }
        }

        /// <summary>
        /// Đếm số subtitle trong file
        /// </summary>
        public int CountSubtitles(string filePath)
        {
            try
            {
                var subtitles = ParseSrtFile(filePath);
                return subtitles.Count;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error counting subtitles: {Path}", filePath);
                return 0;
            }
        }

        /// <summary>
        /// Chia file SRT thành các Part
        /// </summary>
        public List<string> SplitSrtFile(string filePath, string outputDirectory)
        {
            try
            {
                _logger.Information("📖 Reading file: {Path}", filePath);
                var subtitles = ParseSrtFile(filePath);

                if (subtitles.Count == 0)
                {
                    throw new Exception("Không tìm thấy subtitle nào trong file!");
                }

                _logger.Information("📊 Found {Count} subtitle entries", subtitles.Count);

                if (subtitles.Count <= TARGET_SIZE + TOLERANCE)
                {
                    _logger.Information("ℹ️ File có ≤ {Max} subtitles, không cần chia", TARGET_SIZE + TOLERANCE);
                    return new List<string>();
                }

                // Chia thành các Part
                var createdFiles = new List<string>();
                int partNumber = 1;
                int currentIndex = 0;

                while (currentIndex < subtitles.Count)
                {
                    _logger.Information("📋 Processing Part {Part}:", partNumber);
                    _logger.Information("   Current index: {Index}", currentIndex);
                    _logger.Information("   Remaining subtitles: {Remaining}", subtitles.Count - currentIndex);

                    // Tìm điểm cắt thông minh
                    int splitPoint = FindSmartSplitPoint(subtitles, currentIndex);

                    // Lấy subtitles cho Part này
                    var partSubtitles = subtitles.GetRange(currentIndex, splitPoint - currentIndex);

                    if (partSubtitles.Count > 0)
                    {
                        string filename = Path.Combine(outputDirectory, $"Part{partNumber}.srt");
                        WriteSrtPart(partSubtitles, filename);
                        createdFiles.Add(filename);

                        var lastSubtitle = partSubtitles[^1];
                        bool hasPeriod = HasSentenceEnding(lastSubtitle.Text);
                        string periodIndicator = hasPeriod ? "✅" : "❌";

                        _logger.Information("✅ Created {File}: {Count} subtitles (#{Start}-#{End})",
                            Path.GetFileName(filename), partSubtitles.Count,
                            partSubtitles[0].Number, lastSubtitle.Number);
                        _logger.Information("   Ends with: \"{Text}\" {Indicator}",
                            lastSubtitle.Text.Length > 35 ? lastSubtitle.Text.Substring(0, 35) + "..." : lastSubtitle.Text,
                            periodIndicator);

                        partNumber++;
                    }

                    currentIndex = splitPoint;
                }

                return createdFiles;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error splitting SRT file: {Path}", filePath);
                throw;
            }
        }

        /// <summary>
        /// Ghép các file Part đã dịch thành file hoàn chỉnh
        /// </summary>
        public string MergeTranslatedParts(List<string> partFiles, string outputPath)
        {
            try
            {
                _logger.Information("🔗 Merging {Count} translated parts...", partFiles.Count);

                // Sắp xếp theo số Part trong tên file (Part1, Part2, ..., Part10, ...)
                var sortedFiles = partFiles.OrderBy(f =>
                {
                    var fileName = Path.GetFileNameWithoutExtension(f);
                    var match = Regex.Match(fileName, @"Part(\d+)");
                    if (match.Success && int.TryParse(match.Groups[1].Value, out int partNumber))
                    {
                        return partNumber;
                    }
                    return int.MaxValue;
                }).ToList();

                // Nối trực tiếp nội dung các file (giống type >> trong batch)
                using (var writer = new StreamWriter(outputPath, false, System.Text.Encoding.UTF8))
                {
                    foreach (var partFile in sortedFiles)
                    {
                        _logger.Information("   Appending {File}", Path.GetFileName(partFile));

                        // Đọc toàn bộ nội dung file
                        string content = File.ReadAllText(partFile, System.Text.Encoding.UTF8);

                        // Ghi vào file output
                        writer.Write(content);

                        // Thêm dòng trống giữa các file (giống echo. trong batch)
                        writer.WriteLine();
                    }
                }

                _logger.Information("✅ Merged file created: {Path}", outputPath);
                return outputPath;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error merging translated parts");
                throw;
            }
        }


        #region Private Methods

        private List<SrtSubtitleEntry> ParseSrtFile(string filePath)
        {
            string content = File.ReadAllText(filePath, System.Text.Encoding.UTF8);
            var subtitles = new List<SrtSubtitleEntry>();

            var matches = SubtitlePattern.Matches(content);

            foreach (Match match in matches)
            {
                int number = int.Parse(match.Groups[1].Value);
                string startTime = match.Groups[2].Value;
                string endTime = match.Groups[3].Value;
                string text = match.Groups[4].Value.Trim();

                if (!string.IsNullOrWhiteSpace(text))
                {
                    subtitles.Add(new SrtSubtitleEntry
                    {
                        Number = number,
                        StartTime = startTime,
                        EndTime = endTime,
                        Text = text
                    });
                }
            }

            return subtitles;
        }

        private bool HasSentenceEnding(string text)
        {
            return SentenceEndPattern.IsMatch(text);
        }

        private int FindSmartSplitPoint(List<SrtSubtitleEntry> subtitles, int startIndex)
        {
            int totalRemaining = subtitles.Count - startIndex;

            // Nếu còn ít hơn hoặc bằng 100, không cần chia
            if (totalRemaining <= TARGET_SIZE)
            {
                return subtitles.Count;
            }

            // Vùng tìm kiếm: từ 80 đến 100 subtitles từ start_index
            int searchStartIdx = startIndex + MIN_SIZE - 1;
            int searchEndIdx = Math.Min(startIndex + TARGET_SIZE, subtitles.Count);

            _logger.Information("🔍 Finding split point in range #{Start}-#{End} (ensuring ≤100)",
                subtitles[searchStartIdx].Number,
                subtitles[searchEndIdx - 1].Number);

            // Tìm tất cả subtitle có dấu chấm trong vùng tìm kiếm
            var candidates = new List<(int Index, int Number, string Text, int Distance)>();

            for (int i = searchStartIdx; i < searchEndIdx; i++)
            {
                if (HasSentenceEnding(subtitles[i].Text))
                {
                    int distanceToMax = Math.Abs(i - (searchEndIdx - 1));
                    candidates.Add((i, subtitles[i].Number, subtitles[i].Text, distanceToMax));
                }
            }

            if (candidates.Count > 0)
            {
                // Sắp xếp theo khoảng cách đến vị trí 100 (gần nhất trước)
                var best = candidates.OrderBy(c => c.Distance).First();

                int partSize = best.Index - startIndex + 1;
                _logger.Information("✅ Found {Count} sentence endings, choosing closest to 100:", candidates.Count);
                _logger.Information("   👉 #{Number}: \"{Text}\" (size: {Size})",
                    best.Number,
                    best.Text.Length > 35 ? best.Text.Substring(0, 35) + "..." : best.Text,
                    partSize);

                return best.Index + 1; // Cắt sau subtitle này
            }

            // Fallback: cắt tại vị trí 100
            int fallbackIdx = searchEndIdx - 1;
            int partSize2 = fallbackIdx - startIndex + 1;
            _logger.Warning("⚠️ No sentence ending found, cutting at #{Number} (size: {Size})",
                subtitles[fallbackIdx].Number, partSize2);

            return fallbackIdx + 1;
        }

        private void WriteSrtPart(List<SrtSubtitleEntry> subtitles, string filePath)
        {
            WriteSrtFile(subtitles, filePath);
        }

        private void WriteSrtFile(List<SrtSubtitleEntry> subtitles, string filePath)
        {
            using (var writer = new StreamWriter(filePath, false, System.Text.Encoding.UTF8))
            {
                foreach (var subtitle in subtitles)
                {
                    writer.WriteLine(subtitle.Number);
                    writer.WriteLine($"{subtitle.StartTime} --> {subtitle.EndTime}");
                    writer.WriteLine(subtitle.Text);
                    writer.WriteLine();
                }
            }
        }

        #endregion
    }

    /// <summary>
    /// Model cho một subtitle entry (dùng cho SrtSplitter)
    /// </summary>
    public class SrtSubtitleEntry
    {
        public int Number { get; set; }
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
    }
}

