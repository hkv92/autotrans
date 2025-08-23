using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AutoTrans.POC.Services
{
    /// <summary>
    /// Smart Language Detection Service
    /// Implements intelligent language detection for AutoTrans
    /// </summary>
    public class LanguageDetectionService
    {
        // Language patterns for detection
        private readonly Dictionary<string, LanguagePattern> _languagePatterns = new Dictionary<string, LanguagePattern>
        {
            ["en"] = new LanguagePattern
            {
                Code = "en",
                Name = "English",
                CommonWords = new[] { "the", "and", "or", "but", "in", "on", "at", "to", "for", "of", "with", "by" },
                CharacterRanges = new[] { (0x0020, 0x007F) }, // Basic Latin
                TypicalLength = (3, 50),
                Confidence = 0.0
            },
            ["vi"] = new LanguagePattern
            {
                Code = "vi",
                Name = "Vietnamese",
                CommonWords = new[] { "và", "của", "có", "là", "được", "trong", "với", "để", "từ", "này", "đó", "các" },
                CharacterRanges = new[] { (0x0020, 0x007F), (0x00C0, 0x1EF9) }, // Latin + Vietnamese diacritics
                TypicalLength = (2, 30),
                Confidence = 0.0
            },
            ["zh"] = new LanguagePattern
            {
                Code = "zh",
                Name = "Chinese",
                CommonWords = new[] { "的", "是", "在", "有", "和", "了", "不", "我", "你", "他", "她", "它" },
                CharacterRanges = new[] { (0x4E00, 0x9FFF) }, // CJK Unified Ideographs
                TypicalLength = (1, 20),
                Confidence = 0.0
            },
            ["ja"] = new LanguagePattern
            {
                Code = "ja",
                Name = "Japanese",
                CommonWords = new[] { "の", "に", "は", "を", "が", "で", "と", "も", "から", "まで", "です", "ます" },
                CharacterRanges = new[] { (0x3040, 0x309F), (0x30A0, 0x30FF), (0x4E00, 0x9FFF) }, // Hiragana, Katakana, Kanji
                TypicalLength = (1, 25),
                Confidence = 0.0
            },
            ["ko"] = new LanguagePattern
            {
                Code = "ko",
                Name = "Korean",
                CommonWords = new[] { "이", "그", "저", "의", "를", "에", "와", "과", "도", "만", "까지", "부터" },
                CharacterRanges = new[] { (0xAC00, 0xD7AF) }, // Hangul Syllables
                TypicalLength = (1, 30),
                Confidence = 0.0
            },
            ["fr"] = new LanguagePattern
            {
                Code = "fr",
                Name = "French",
                CommonWords = new[] { "le", "de", "et", "à", "un", "il", "être", "et", "en", "avoir", "que", "pour" },
                CharacterRanges = new[] { (0x0020, 0x007F), (0x00C0, 0x017F) }, // Latin + Latin Extended
                TypicalLength = (2, 40),
                Confidence = 0.0
            },
            ["de"] = new LanguagePattern
            {
                Code = "de",
                Name = "German",
                CommonWords = new[] { "der", "die", "und", "in", "den", "von", "zu", "das", "mit", "sich", "des", "auf" },
                CharacterRanges = new[] { (0x0020, 0x007F), (0x00C0, 0x017F) }, // Latin + Latin Extended
                TypicalLength = (3, 60),
                Confidence = 0.0
            },
            ["es"] = new LanguagePattern
            {
                Code = "es",
                Name = "Spanish",
                CommonWords = new[] { "el", "la", "de", "que", "y", "a", "en", "un", "ser", "se", "no", "te" },
                CharacterRanges = new[] { (0x0020, 0x007F), (0x00C0, 0x017F) }, // Latin + Latin Extended
                TypicalLength = (2, 45),
                Confidence = 0.0
            },
            ["ru"] = new LanguagePattern
            {
                Code = "ru",
                Name = "Russian",
                CommonWords = new[] { "в", "и", "не", "на", "я", "быть", "тот", "он", "оно", "она", "они", "мы" },
                CharacterRanges = new[] { (0x0400, 0x04FF) }, // Cyrillic
                TypicalLength = (2, 35),
                Confidence = 0.0
            },
            ["ar"] = new LanguagePattern
            {
                Code = "ar",
                Name = "Arabic",
                CommonWords = new[] { "في", "من", "إلى", "على", "هذا", "هذه", "التي", "الذي", "كان", "كانت", "يكون", "تكون" },
                CharacterRanges = new[] { (0x0600, 0x06FF) }, // Arabic
                TypicalLength = (2, 30),
                Confidence = 0.0
            },
            ["th"] = new LanguagePattern
            {
                Code = "th",
                Name = "Thai",
                CommonWords = new[] { "ที่", "และ", "ใน", "การ", "เป็น", "ของ", "ได้", "มี", "จะ", "ไม่", "ก็", "แล้ว" },
                CharacterRanges = new[] { (0x0E00, 0x0E7F) }, // Thai
                TypicalLength = (1, 25),
                Confidence = 0.0
            }
        };

        /// <summary>
        /// Detect language of input text using smart algorithms
        /// </summary>
        public LanguageDetectionResult DetectLanguage(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return new LanguageDetectionResult
                {
                    DetectedLanguage = "en",
                    Confidence = 0.0,
                    Method = "Default"
                };
            }

            // Clean and normalize text
            var cleanText = CleanText(text);
            var results = new List<LanguageDetectionResult>();

            // Method 1: Character range analysis
            var charRangeResult = DetectByCharacterRanges(cleanText);
            if (charRangeResult.Confidence > 0.7)
            {
                return charRangeResult;
            }
            results.Add(charRangeResult);

            // Method 2: Common words analysis
            var commonWordsResult = DetectByCommonWords(cleanText);
            results.Add(commonWordsResult);

            // Method 3: Statistical analysis
            var statisticalResult = DetectByStatistics(cleanText);
            results.Add(statisticalResult);

            // Combine results and return best match
            return CombineResults(results);
        }

        /// <summary>
        /// Determine target language using smart routing logic
        /// </summary>
        public string DetermineTargetLanguage(string sourceText, string language1, string language2)
        {
            var detection = DetectLanguage(sourceText);
            var detectedLang = detection.DetectedLanguage;

            // Smart routing logic:
            // 1. If detected = Language1 → translate to Language2
            // 2. If detected = Language2 → translate to Language1  
            // 3. If detected ≠ both → prefer Language1 (primary language)

            if (detectedLang == language1)
            {
                return language2;
            }
            else if (detectedLang == language2)
            {
                return language1;
            }
            else
            {
                // Unknown language → default to primary language (Language1)
                return language1;
            }
        }

        /// <summary>
        /// Clean and normalize text for analysis
        /// </summary>
        private string CleanText(string text)
        {
            // Remove extra whitespace, normalize
            text = Regex.Replace(text, @"\s+", " ").Trim();
            
            // Remove URLs, emails, numbers for better detection
            text = Regex.Replace(text, @"https?://[^\s]+", "");
            text = Regex.Replace(text, @"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b", "");
            text = Regex.Replace(text, @"\b\d+\b", "");
            
            return text.Trim();
        }

        /// <summary>
        /// Detect language by character ranges
        /// </summary>
        private LanguageDetectionResult DetectByCharacterRanges(string text)
        {
            var scores = new Dictionary<string, double>();

            foreach (var lang in _languagePatterns)
            {
                var pattern = lang.Value;
                var score = 0.0;
                var totalChars = 0;

                foreach (char c in text)
                {
                    totalChars++;
                    foreach (var range in pattern.CharacterRanges)
                    {
                        if (c >= range.Item1 && c <= range.Item2)
                        {
                            score++;
                            break;
                        }
                    }
                }

                if (totalChars > 0)
                {
                    scores[lang.Key] = score / totalChars;
                }
            }

            var bestMatch = scores.OrderByDescending(x => x.Value).FirstOrDefault();
            
            return new LanguageDetectionResult
            {
                DetectedLanguage = bestMatch.Key ?? "en",
                Confidence = bestMatch.Value,
                Method = "CharacterRange"
            };
        }

        /// <summary>
        /// Detect language by common words
        /// </summary>
        private LanguageDetectionResult DetectByCommonWords(string text)
        {
            var words = text.ToLower().Split(new[] { ' ', '\t', '\n', '\r', '.', ',', '!', '?' }, 
                StringSplitOptions.RemoveEmptyEntries);
            
            var scores = new Dictionary<string, double>();

            foreach (var lang in _languagePatterns)
            {
                var pattern = lang.Value;
                var matches = 0;

                foreach (var word in words)
                {
                    if (pattern.CommonWords.Contains(word))
                    {
                        matches++;
                    }
                }

                if (words.Length > 0)
                {
                    scores[lang.Key] = (double)matches / words.Length;
                }
            }

            var bestMatch = scores.OrderByDescending(x => x.Value).FirstOrDefault();
            
            return new LanguageDetectionResult
            {
                DetectedLanguage = bestMatch.Key ?? "en",
                Confidence = bestMatch.Value,
                Method = "CommonWords"
            };
        }

        /// <summary>
        /// Detect language by statistical analysis
        /// </summary>
        private LanguageDetectionResult DetectByStatistics(string text)
        {
            var scores = new Dictionary<string, double>();

            foreach (var lang in _languagePatterns)
            {
                var pattern = lang.Value;
                var score = 0.0;

                // Word length analysis
                var words = text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length > 0)
                {
                    var avgWordLength = words.Average(w => w.Length);
                    var expectedMin = pattern.TypicalLength.Item1;
                    var expectedMax = pattern.TypicalLength.Item2;
                    
                    if (avgWordLength >= expectedMin && avgWordLength <= expectedMax)
                    {
                        score += 0.5;
                    }
                }

                // Character frequency analysis (simplified)
                var uniqueChars = text.Distinct().Count();
                if (uniqueChars > 10 && uniqueChars < 100) // Reasonable range
                {
                    score += 0.3;
                }

                scores[lang.Key] = score;
            }

            var bestMatch = scores.OrderByDescending(x => x.Value).FirstOrDefault();
            
            return new LanguageDetectionResult
            {
                DetectedLanguage = bestMatch.Key ?? "en",
                Confidence = bestMatch.Value,
                Method = "Statistical"
            };
        }

        /// <summary>
        /// Combine multiple detection results
        /// </summary>
        private LanguageDetectionResult CombineResults(List<LanguageDetectionResult> results)
        {
            if (!results.Any())
            {
                return new LanguageDetectionResult { DetectedLanguage = "en", Confidence = 0.0, Method = "Default" };
            }

            // Weight the results (character range is most reliable)
            var weightedScores = new Dictionary<string, double>();

            foreach (var result in results)
            {
                var weight = result.Method switch
                {
                    "CharacterRange" => 0.5,
                    "CommonWords" => 0.3,
                    "Statistical" => 0.2,
                    _ => 0.1
                };

                if (!weightedScores.ContainsKey(result.DetectedLanguage))
                {
                    weightedScores[result.DetectedLanguage] = 0;
                }

                weightedScores[result.DetectedLanguage] += result.Confidence * weight;
            }

            var bestMatch = weightedScores.OrderByDescending(x => x.Value).FirstOrDefault();

            return new LanguageDetectionResult
            {
                DetectedLanguage = bestMatch.Key ?? "en",
                Confidence = bestMatch.Value,
                Method = "Combined"
            };
        }
    }

    /// <summary>
    /// Language pattern for detection
    /// </summary>
    public class LanguagePattern
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string[] CommonWords { get; set; } = Array.Empty<string>();
        public (int, int)[] CharacterRanges { get; set; } = Array.Empty<(int, int)>();
        public (int, int) TypicalLength { get; set; }
        public double Confidence { get; set; }
    }

    /// <summary>
    /// Language detection result
    /// </summary>
    public class LanguageDetectionResult
    {
        public string DetectedLanguage { get; set; } = "en";
        public double Confidence { get; set; }
        public string Method { get; set; } = "";
    }
}
