using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Serilog;

namespace cutV.Services
{
    /// <summary>
    /// Service để chia content dài thành các chunks thông minh
    /// Ưu tiên: 1) Dòng trống sau dấu chấm, 2) Dấu chấm, 3) Dòng trống, 4) Cắt cứng
    ///
    /// Chunk size được tính toán dựa trên giới hạn của gemini-2.0-flash-lite-001 (planner model):
    /// - Max output tokens: 8,192 tokens
    /// - 1 token ≈ 4 chars (tiếng Anh) hoặc 2-3 chars (tiếng Việt)
    /// - Input 5,000 chars → Output ~6,500 tokens (an toàn cho 8,192 limit)
    /// - Input 7,000 chars → Output ~9,000 tokens (có thể vượt limit)
    /// </summary>
    public class ContentChunkingService
    {
        private readonly ILogger _logger;
        // Giảm chunk size để phù hợp với gemini-2.0-flash-lite-001 max output (8,192 tokens)
        private const int DEFAULT_MIN_CHARS = 5000;  // ~6,500 tokens output (an toàn)
        private const int DEFAULT_MAX_CHARS = 7000;  // ~9,000 tokens output (gần limit)

        public ContentChunkingService(ILogger logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Chia content thành các chunks thông minh
        /// </summary>
        /// <param name="content">Nội dung cần chia</param>
        /// <param name="minChars">Kích thước tối thiểu của chunk (mặc định: 8000)</param>
        /// <param name="maxChars">Kích thước tối đa của chunk (mặc định: 10000)</param>
        /// <returns>Danh sách các chunks</returns>
        public List<string> SplitIntoChunks(string content, int minChars = DEFAULT_MIN_CHARS, int maxChars = DEFAULT_MAX_CHARS)
        {
            if (string.IsNullOrEmpty(content))
            {
                _logger.Warning("⚠️ CHUNKING: Content is null or empty");
                return new List<string>();
            }

            if (content.Length <= maxChars)
            {
                _logger.Information("✅ CHUNKING: Content ({Length} chars) fits in single chunk", content.Length);
                return new List<string> { content };
            }

            _logger.Information("📄 CHUNKING: Splitting content ({Length} chars) into chunks (min={Min}, max={Max})", 
                content.Length, minChars, maxChars);

            var chunks = new List<string>();
            int start = 0;
            int chunkIndex = 1;

            while (start < content.Length)
            {
                int remaining = content.Length - start;

                // Nếu phần còn lại nhỏ hơn maxChars, lấy hết
                if (remaining <= maxChars)
                {
                    var lastChunk = content.Substring(start).Trim();
                    if (!string.IsNullOrEmpty(lastChunk))
                    {
                        chunks.Add(lastChunk);
                        _logger.Information("✅ CHUNKING: Chunk {Index}/{Total} - {Length} chars (final chunk)", 
                            chunkIndex, chunkIndex, lastChunk.Length);
                    }
                    break;
                }

                // Tìm điểm cắt tốt nhất trong vùng [minChars, maxChars]
                int cutPoint = FindBestCutPoint(content, start, minChars, maxChars);

                var chunk = content.Substring(start, cutPoint - start).Trim();
                if (!string.IsNullOrEmpty(chunk))
                {
                    chunks.Add(chunk);
                    _logger.Information("✅ CHUNKING: Chunk {Index} - {Length} chars (cut at position {Position})", 
                        chunkIndex, chunk.Length, cutPoint - start);
                    chunkIndex++;
                }

                start = cutPoint;
            }

            _logger.Information("✅ CHUNKING: Split into {Count} chunks", chunks.Count);
            return chunks;
        }

        /// <summary>
        /// Tìm điểm cắt tốt nhất trong vùng [minChars, maxChars]
        /// </summary>
        private int FindBestCutPoint(string content, int start, int minChars, int maxChars)
        {
            int searchStart = start + minChars;
            int searchEnd = Math.Min(start + maxChars, content.Length);

            // Ưu tiên 1: Quét ngược từ maxChars về minChars tìm "dòng trống sau dấu chấm"
            int cutPoint = FindBlankLineAfterPeriod(content, searchStart, searchEnd);
            if (cutPoint != -1)
            {
                _logger.Debug("🎯 CHUNKING: Found blank line after period at position {Position}", cutPoint - start);
                return cutPoint;
            }

            // Ưu tiên 2: Tìm dấu chấm
            cutPoint = FindLastPeriod(content, searchStart, searchEnd);
            if (cutPoint != -1)
            {
                _logger.Debug("🎯 CHUNKING: Found period at position {Position}", cutPoint - start);
                return cutPoint;
            }

            // Ưu tiên 3: Tìm dòng trống bất kỳ
            cutPoint = FindLastBlankLine(content, searchStart, searchEnd);
            if (cutPoint != -1)
            {
                _logger.Debug("🎯 CHUNKING: Found blank line at position {Position}", cutPoint - start);
                return cutPoint;
            }

            // Fallback: Nếu không tìm thấy gì trong [minChars, maxChars]
            // Quét từ minChars về start (tìm điểm cắt gần nhất)
            cutPoint = FindLastPeriod(content, start, searchStart);
            if (cutPoint != -1)
            {
                _logger.Warning("⚠️ CHUNKING: Had to cut before minChars at position {Position}", cutPoint - start);
                return cutPoint;
            }

            // Last resort: Cắt cứng tại maxChars
            _logger.Warning("⚠️ CHUNKING: Hard cut at maxChars {MaxChars}", maxChars);
            return searchEnd;
        }

        /// <summary>
        /// Tìm dòng trống sau dấu chấm (quét ngược từ searchEnd về searchStart)
        /// Pattern: dấu chấm + khoảng trắng/xuống dòng + dòng trống
        /// </summary>
        private int FindBlankLineAfterPeriod(string content, int searchStart, int searchEnd)
        {
            // Pattern: . + whitespace + newline + blank line
            // Ví dụ: "Câu này.\n\nCâu khác"
            var regex = new Regex(@"\.\s*\r?\n\s*\r?\n");

            // Quét ngược từ searchEnd về searchStart
            for (int i = searchEnd - 1; i >= searchStart; i--)
            {
                // Chỉ cần check một đoạn nhỏ (tối đa 50 chars) để tìm pattern
                int checkLength = Math.Min(50, searchEnd - i);
                if (checkLength < 3) continue; // Pattern tối thiểu cần 3 chars

                var match = regex.Match(content, i, checkLength);
                if (match.Success && match.Index == i)
                {
                    // Trả về vị trí SAU dòng trống (để chunk mới bắt đầu từ nội dung)
                    return i + match.Length;
                }
            }

            return -1;
        }

        /// <summary>
        /// Tìm dấu chấm cuối cùng trong vùng (quét ngược)
        /// </summary>
        private int FindLastPeriod(string content, int searchStart, int searchEnd)
        {
            // Quét ngược từ searchEnd về searchStart
            for (int i = searchEnd - 1; i >= searchStart; i--)
            {
                if (content[i] == '.')
                {
                    // Kiểm tra xem có phải dấu chấm kết thúc câu không
                    // Bỏ qua nếu sau dấu chấm là chữ số (có thể là số thập phân như 3.14)
                    if (i + 1 < content.Length)
                    {
                        char nextChar = content[i + 1];
                        
                        // Bỏ qua nếu sau dấu chấm là chữ số
                        if (char.IsDigit(nextChar))
                            continue;

                        // Chấp nhận nếu sau dấu chấm là khoảng trắng, xuống dòng, hoặc hết chuỗi
                        if (char.IsWhiteSpace(nextChar) || nextChar == '\r' || nextChar == '\n')
                        {
                            // Trả về vị trí SAU dấu chấm
                            return i + 1;
                        }
                    }
                    else
                    {
                        // Dấu chấm ở cuối chuỗi
                        return i + 1;
                    }
                }
            }

            return -1;
        }

        /// <summary>
        /// Tìm dòng trống cuối cùng trong vùng (quét ngược)
        /// </summary>
        private int FindLastBlankLine(string content, int searchStart, int searchEnd)
        {
            // Pattern: newline + optional whitespace + newline
            // Ví dụ: "text\n\ntext" hoặc "text\n  \ntext"
            var regex = new Regex(@"\r?\n\s*\r?\n");

            // Quét ngược từ searchEnd về searchStart
            for (int i = searchEnd - 1; i >= searchStart; i--)
            {
                int checkLength = Math.Min(20, searchEnd - i);
                if (checkLength < 2) continue;

                var match = regex.Match(content, i, checkLength);
                if (match.Success && match.Index == i)
                {
                    // Trả về vị trí SAU dòng trống
                    return i + match.Length;
                }
            }

            return -1;
        }

        /// <summary>
        /// Đếm số lượng SRT entries trong content (để validation)
        /// </summary>
        public int CountSrtEntries(string content)
        {
            if (string.IsNullOrEmpty(content))
                return 0;

            // Đếm số dòng chỉ chứa số (index của SRT entry)
            var matches = Regex.Matches(content, @"^\d+$", RegexOptions.Multiline);
            return matches.Count;
        }

        /// <summary>
        /// Kiểm tra xem content có phải là file SRT không
        /// </summary>
        public bool IsSrtContent(string content)
        {
            if (string.IsNullOrEmpty(content))
                return false;

            // Check pattern: số + timestamp + text
            var srtPattern = new Regex(@"^\d+\s*\r?\n\d{2}:\d{2}:\d{2},\d{3}\s*-->\s*\d{2}:\d{2}:\d{2},\d{3}", RegexOptions.Multiline);
            return srtPattern.IsMatch(content);
        }
    }
}

