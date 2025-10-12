namespace cutV.Models
{
    /// <summary>
    /// Trạng thái kết nối với Gemini
    /// </summary>
    public enum ConnectionStatus
    {
        Unknown,
        Connected,
        Disconnected,
        Connecting,
        Error
    }

    /// <summary>
    /// Trang đích (Target Page) cho Gemini
    /// </summary>
    public class GeminiTargetPage
    {
        public string Name { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;

        public GeminiTargetPage() { }

        public GeminiTargetPage(string name, string url)
        {
            Name = name;
            Url = url;
        }
    }

    /// <summary>
    /// Template prompt có sẵn cho Gemini
    /// </summary>
    public class GeminiPromptTemplate
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Template { get; set; } = string.Empty;

        public GeminiPromptTemplate() { }

        public GeminiPromptTemplate(string name, string description, string template)
        {
            Name = name;
            Description = description;
            Template = template;
        }
    }

    /// <summary>
    /// Cấu hình Gemini
    /// </summary>
    public class GeminiConfig
    {
        public string SelectedBrowser { get; set; } = "Chrome";
        public bool ShowBrowser { get; set; } = true;
        public bool CloseBrowserAfter { get; set; } = false;
        public List<GeminiPromptTemplate> Templates { get; set; } = new();
        public List<GeminiTargetPage> TargetPages { get; set; } = new();

        public GeminiConfig()
        {
            // Trang đích mặc định
            TargetPages = new List<GeminiTargetPage>
            {
                new GeminiTargetPage("Gemini", "https://gemini.google.com")
            };

            // Templates mặc định
            Templates = new List<GeminiPromptTemplate>
            {
                new GeminiPromptTemplate("Không dùng", "Nhập prompt tự do", "{prompt}"),
                new GeminiPromptTemplate("Dịch sang tiếng Anh", "Dịch văn bản sang tiếng Anh", "Translate the following text to English:\n\n{prompt}"),
                new GeminiPromptTemplate("Dịch sang tiếng Việt", "Dịch văn bản sang tiếng Việt", "Translate the following text to Vietnamese:\n\n{prompt}"),
                new GeminiPromptTemplate("Tóm tắt", "Tóm tắt nội dung ngắn gọn", "Summarize the following text concisely:\n\n{prompt}"),
                new GeminiPromptTemplate("Giải thích", "Giải thích chi tiết", "Explain the following in detail:\n\n{prompt}"),
            };
        }
    }

    /// <summary>
    /// Lịch sử chat với Gemini
    /// </summary>
    public class GeminiChatHistory
    {
        public DateTime Timestamp { get; set; }
        public string Prompt { get; set; } = string.Empty;
        public string Response { get; set; } = string.Empty;

        public GeminiChatHistory()
        {
            Timestamp = DateTime.Now;
        }

        public GeminiChatHistory(string prompt, string response)
        {
            Timestamp = DateTime.Now;
            Prompt = prompt;
            Response = response;
        }
    }

    /// <summary>
    /// Website option cho SRT translation
    /// </summary>
    public class WebsiteOption
    {
        public string Name { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;

        public WebsiteOption() { }

        public WebsiteOption(string name, string url)
        {
            Name = name;
            Url = url;
        }

        public override string ToString() => Name;
    }
}

