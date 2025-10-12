using OpenQA.Selenium;
using Serilog;
using System.Collections.Generic;

namespace cutV.Services.WebsiteStrategies
{
    /// <summary>
    /// Strategy cho ChatGPT website
    /// </summary>
    public class ChatGPTWebsiteStrategy : IWebsiteStrategy
    {
        public string WebsiteName => "ChatGPT";

        public List<By> GetInputSelectors()
        {
            return new List<By>
            {
                By.CssSelector("textarea[data-id='root']"),
                By.CssSelector("textarea"),
            };
        }

        public List<By> GetSendButtonSelectors()
        {
            return new List<By>
            {
                By.CssSelector("button[data-testid='send-button']"),
                By.CssSelector("button[aria-label*='Send']"),
            };
        }

        public List<By> GetStopButtonSelectors()
        {
            return new List<By>
            {
                By.CssSelector("button[aria-label*='Stop']"),
            };
        }

        public List<By> GetResponseContentSelectors()
        {
            return new List<By>
            {
                By.CssSelector("code[data-test-id='code-content']"),
                By.CssSelector("code.code-container"),
                By.CssSelector("pre code"),
                By.CssSelector("code"),
            };
        }

        public bool SupportsStopButton()
        {
            // ChatGPT có nút Stop
            return true;
        }

        public bool SupportsModelSelection()
        {
            // ChatGPT không hỗ trợ chọn model qua code
            return false;
        }

        public List<By> GetModelSelectors()
        {
            // DEPRECATED - ChatGPT không hỗ trợ chọn model
            return new List<By>();
        }

        /// <summary>
        /// ChatGPT không hỗ trợ chọn model qua code
        /// </summary>
        public bool SelectModel(IWebDriver driver, string modelName, ILogger logger)
        {
            logger.Information("ℹ️ ChatGPT: Không hỗ trợ chọn model qua code");
            return true; // Không phải lỗi
        }
    }
}

