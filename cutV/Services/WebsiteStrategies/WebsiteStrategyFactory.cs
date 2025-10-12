using System;
using System.Collections.Generic;

namespace cutV.Services.WebsiteStrategies
{
    /// <summary>
    /// Factory để tạo strategy phù hợp dựa vào URL
    /// </summary>
    public static class WebsiteStrategyFactory
    {
        private static readonly Dictionary<string, IWebsiteStrategy> _strategies = new()
        {
            { "Gemini", new GeminiWebsiteStrategy() },
            { "LMArena", new LMArenaWebsiteStrategy() },
            { "ChatGPT", new ChatGPTWebsiteStrategy() }
        };

        /// <summary>
        /// Phát hiện website từ URL
        /// </summary>
        public static string DetectWebsite(string url)
        {
            if (url.Contains("gemini.google.com"))
                return "Gemini";
            else if (url.Contains("lmarena.ai"))
                return "LMArena";
            else if (url.Contains("chatgpt.com") || url.Contains("chat.openai.com"))
                return "ChatGPT";
            else
                return "Unknown";
        }

        /// <summary>
        /// Lấy strategy phù hợp dựa vào URL
        /// </summary>
        public static IWebsiteStrategy GetStrategy(string url)
        {
            var websiteName = DetectWebsite(url);
            
            if (_strategies.TryGetValue(websiteName, out var strategy))
            {
                return strategy;
            }

            // Fallback: Dùng Gemini strategy cho unknown websites
            return _strategies["Gemini"];
        }

        /// <summary>
        /// Lấy strategy phù hợp dựa vào tên website
        /// </summary>
        public static IWebsiteStrategy GetStrategyByName(string websiteName)
        {
            if (_strategies.TryGetValue(websiteName, out var strategy))
            {
                return strategy;
            }

            // Fallback: Dùng Gemini strategy
            return _strategies["Gemini"];
        }
    }
}

