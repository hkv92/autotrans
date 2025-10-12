using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using cutV.Models;
using cutV.Utils;

namespace cutV.Services
{
    /// <summary>
    /// Service quáº£n lÃ½ lÆ°u/load cÃ i Ä‘áº·t á»©ng dá»¥ng - Pattern 1old
    /// </summary>
    public class SettingsService
    {
        private readonly string _filePath;
        private AppSettings _current;

        public AppSettings Current => _current;

        public SettingsService()
        {
            // LÆ°u settings.json trong thÆ° má»¥c new (cÃ¹ng vá»›i app)
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var newDir = Directory.GetParent(baseDir)?.Parent?.Parent?.Parent?.FullName;

            if (string.IsNullOrEmpty(newDir) || !Directory.Exists(newDir))
            {
                // Fallback: current working directory (build.bat launches exe from new/)
                newDir = Directory.GetCurrentDirectory();
            }

            _filePath = Path.Combine(newDir!, "settings.json");

            // KhÃ´ng cáº§n táº¡o thÆ° má»¥c vÃ¬ lÆ°u trá»±c tiáº¿p trong new/

            _current = new AppSettings();
        }

        /// <summary>
        /// Load cÃ i Ä‘áº·t tá»« file
        /// </summary>
        public async Task LoadAsync()
        {
            try
            {
                Logger.Info($"ðŸ”„ SETTINGS LOAD: Báº¯t Ä‘áº§u load settings tá»« {_filePath}");

                if (!File.Exists(_filePath))
                {
                    Logger.Info("ðŸ“ SETTINGS LOAD: File khÃ´ng tá»“n táº¡i, táº¡o settings máº·c Ä‘á»‹nh");
                    _current = new AppSettings();
                    await SaveAsync();
                    return;
                }

                var json = await File.ReadAllTextAsync(_filePath);
                Logger.Info($"ðŸ“„ SETTINGS LOAD: Äá»c Ä‘Æ°á»£c JSON ({json.Length} chars): {json.Substring(0, Math.Min(200, json.Length))}...");

                // FIX: Sá»­ dá»¥ng cÃ¹ng options nhÆ° SaveAsync Ä‘á»ƒ Ä‘á»c Ä‘Æ°á»£c camelCase JSON
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                var settings = JsonSerializer.Deserialize<AppSettings>(json, options);

                if (settings != null)
                {
                    // Migration: chuáº©n hÃ³a tÃªn model náº¿u cÅ© cÃ³ háº­u tá»‘ (free)
                    if (!string.IsNullOrEmpty(settings.AiSelectedModel) && settings.AiSelectedModel.EndsWith("(free)"))
                    {
                        settings.AiSelectedModel = settings.AiSelectedModel.Substring(0, settings.AiSelectedModel.Length - 6);
                    }

                    _current = settings;
                    Logger.Info($"âœ… SETTINGS LOAD: Load thÃ nh cÃ´ng - SceneThreshold={_current.SceneThreshold}, LastVideoPath='{_current.LastVideoPath}'");
                }
                else
                {
                    Logger.Warning("âš ï¸ SETTINGS LOAD: Deserialize tráº£ vá» null, sá»­ dá»¥ng settings máº·c Ä‘á»‹nh");
                    _current = new AppSettings();
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "âŒ SETTINGS LOAD: Lá»—i khi load settings");
                _current = new AppSettings();
            }
        }

        /// <summary>
        /// LÆ°u cÃ i Ä‘áº·t vÃ o file
        /// </summary>
        public async Task SaveAsync()
        {
            try
            {
                Logger.Info("ðŸ’¾ SETTINGS SERVICE: Starting SaveAsync to file: '{FilePath}'", _filePath);
                Logger.Info("ðŸ’¾ SETTINGS SERVICE: Current.AiOutputDirectory = '{AiOutputDir}'", _current.AiOutputDirectory);
                Logger.Info("ðŸ’¾ SETTINGS SERVICE: Current.LastOutputDirectory = '{LastOutputDir}'", _current.LastOutputDirectory);

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                var json = JsonSerializer.Serialize(_current, options);

                Logger.Info("ðŸ’¾ SETTINGS SERVICE: Serialized JSON length: {Length} chars", json.Length);
                Logger.Info("ðŸ’¾ SETTINGS SERVICE: JSON preview (first 500 chars): {JsonPreview}",
                    json.Substring(0, Math.Min(500, json.Length)));

                await File.WriteAllTextAsync(_filePath, json);

                Logger.Info("âœ… SETTINGS SERVICE: Successfully saved settings to: '{FilePath}'", _filePath);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "âŒ SETTINGS SERVICE: Lá»—i khi lÆ°u settings");
            }
        }

        /// <summary>
        /// Láº¥y Ä‘Æ°á»ng dáº«n file settings
        /// </summary>
        public string GetSettingsFilePath() => _filePath;
    }

    /// <summary>
    /// Model chá»©a táº¥t cáº£ cÃ i Ä‘áº·t á»©ng dá»¥ng - Thá»© tá»± Ä‘Ãºng theo yÃªu cáº§u
    /// </summary>
    public class AppSettings
    {
        // ÄÆ°á»ng dáº«n Ä‘Ã£ sá»­ dá»¥ng - Ä‘áº§u tiÃªn
        public string LastVideoPath { get; set; } = "";
        public string LastSrtPath { get; set; } = "";
        public string LastOutputDirectory { get; set; } = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

        // UI controls theo thá»© tá»± tá»« trÃªn xuá»‘ng
        public bool AutoNameFromSrt { get; set; } = false;
        public double SceneThreshold { get; set; } = 0.2; // GiÃ¡ trá»‹ máº·c Ä‘á»‹nh tá»‘i Æ°u
        public double MinSceneDuration { get; set; } = 2.0; // 0-30 giÃ¢y (0 = khÃ´ng loáº¡i bá», cáº¯t táº¥t cáº£)
        public int OutputQuality { get; set; } = 23; // CRF 23 - FFmpeg H.264 default recommended
        public string SelectedEncodingMethod { get; set; } = "GPU"; // PhÆ°Æ¡ng thá»©c encoding Ä‘Æ°á»£c chá»n - Máº·c Ä‘á»‹nh GPU
        public string SelectedCodec { get; set; } = "libx264"; // Codec Ä‘Æ°á»£c chá»n

        // AI Naming Settings - Tab 2
        public string AiSelectedModel { get; set; } = "qwen2.5:7b"; // Model AI Ä‘Æ°á»£c chá»n
        public double AiTemperature { get; set; } = 0.3; // Temperature (0.0-2.0) - ENHANCED for Claude
        public int AiMaxTokens { get; set; } = 30; // Max tokens (10-100) - DEPRECATED, now auto-set per model
        public string AiSelectedTemplate { get; set; } = "Máº·c Ä‘á»‹nh"; // Template Ä‘Æ°á»£c chá»n (DEPRECATED - replaced by SystemPrompt)
        public string AiCustomPrompt { get; set; } = ""; // Custom prompt (DEPRECATED - sá»­ dá»¥ng SystemPrompt)
        public string AiSystemPrompt { get; set; } = ""; // NEW: System Prompt for AI (replaces templates)
        public string AiSystemPromptFilePath { get; set; } = ""; // NEW: Path to .md file containing system prompt
        public string LastAiSrtPath { get; set; } = ""; // ÄÆ°á»ng dáº«n SRT file cho AI test
        public string AiOutputDirectory { get; set; } = ""; // ThÆ° má»¥c output cho AI naming
        public bool AiRefreshModelsOnStartup { get; set; } = false; // NEW: KhÃ´ng lÃ m má»›i models khi khá»Ÿi Ä‘á»™ng (cÃ³ thá»ƒ báº­t láº¡i náº¿u muá»‘n)

        // Custom Templates Management
        public List<CustomPromptTemplate> CustomTemplates { get; set; } = new List<CustomPromptTemplate>();

        // NEW: Model Profiles System
        public Dictionary<string, ModelProfile> ModelProfiles { get; set; } = new Dictionary<string, ModelProfile>();

        // OpenRouter Settings
        public string OpenRouterApiKey { get; set; } = "";
        public string OpenRouterSiteUrl { get; set; } = "cutV-app";
        public string OpenRouterSiteTitle { get; set; } = "cutV Video Processing Tool";
        public bool OpenRouterIsEnabled { get; set; } = false;

        // MCP Settings - Tab 4
        public bool McpIsEnabled { get; set; } = false;
        public string McpWorkspaceDirectory { get; set; } = ""; // DEPRECATED: Di chuyá»ƒn sang SrtWorkspaceDirectory
        public string McpPromptFilePath { get; set; } = ""; // ÄÆ°á»ng dáº«n file prompt cho MCP

        // Gemini Settings - Tab Gemini
        public string GeminiSelectedTargetPage { get; set; } = "Gemini"; // TÃªn trang Ä‘Ã­ch Ä‘Æ°á»£c chá»n
        public string GeminiPromptFilePath { get; set; } = ""; // ÄÆ°á»ng dáº«n file prompt cho AI browser
        public bool GeminiShowBrowser { get; set; } = false; // Hiá»ƒn thá»‹ browser
        public bool GeminiCloseBrowserAfter { get; set; } = true; // ÄÃ³ng browser sau khi xong
        public bool GeminiUseMcp { get; set; } = false; // Sá»­ dá»¥ng MCP

        // SRT Tab Settings - Tab SRT Translation
        public string SrtProjectDirectory { get; set; } = ""; // ThÆ° má»¥c dá»± Ã¡n chá»©a file SRT
        public string SrtPromptFilePath { get; set; } = ""; // ÄÆ°á»ng dáº«n file prompt (.txt/.md)
        public string SrtSelectedMode { get; set; } = "Dá»‹ch sang tiáº¿ng Viá»‡t"; // Cháº¿ Ä‘á»™ xá»­ lÃ½ Ä‘Æ°á»£c chá»n
        public string SrtSelectedLanguage { get; set; } = "Tiáº¿ng Viá»‡t"; // NgÃ´n ngá»¯ SRT output (NguyÃªn gá»‘c/Tiáº¿ng Viá»‡t) - Máº·c Ä‘á»‹nh Tiáº¿ng Viá»‡t
        public string SrtDownloadDirectory { get; set; } = ""; // ThÆ° má»¥c táº£i chá»©a MP3 vÃ  TXT (máº·c Ä‘á»‹nh trá»‘ng)
        public string SrtDirectory { get; set; } = ""; // ThÆ° má»¥c SRT (workspace cho SRT tab, tÃ¡ch riÃªng khá»i MCP)
        // REMOVED: SrtIsAutoEnabled - This is a runtime state, not persisted to settings

        // Google Sheets Integration Settings
        public string SrtJsonFilePath { get; set; } = ""; // ÄÆ°á»ng dáº«n file JSON credentials (máº·c Ä‘á»‹nh trá»‘ng)
        public string SrtSheetUrl { get; set; } = ""; // URL cá»§a Google Sheets (máº·c Ä‘á»‹nh trá»‘ng)
        public string SrtSelectedWebsite { get; set; } = "Gemini"; // Trang web Ä‘Æ°á»£c chá»n cho dá»‹ch SRT (máº·c Ä‘á»‹nh Gemini)
        public string SrtSelectedLMArenaModel { get; set; } = "gemini-2.5-pro"; // Model Ä‘Æ°á»£c chá»n cho LMArena (máº·c Ä‘á»‹nh gemini-2.5-pro)
        public string SrtSelectedGeminiModel { get; set; } = ""; // Model Ä‘Æ°á»£c chá»n cho Gemini (máº·c Ä‘á»‹nh trá»‘ng - TODO: TÃ¬m model)

        // CapCut Project Settings
        public string CapCutProjectDirectory { get; set; } = ""; // ThÆ° má»¥c lÆ°u dá»± Ã¡n CapCut (draft_content.json, draft_meta_info.json)
        public int ProjectFps { get; set; } = 24; // FPS cá»§a dá»± Ã¡n CapCut (máº·c Ä‘á»‹nh 24 fps)
        public int AudioVolumeDb { get; set; } = 0; // Ã‚m lÆ°á»£ng audio trong CapCut (-60dB Ä‘áº¿n +20dB, máº·c Ä‘á»‹nh 0dB)
        public bool IncludeVideo { get; set; } = true; // Báº­t/táº¯t video trong dá»± Ã¡n CapCut (máº·c Ä‘á»‹nh báº­t)
        public bool IncludeAudio { get; set; } = true; // Báº­t/táº¯t audio trong dá»± Ã¡n CapCut (máº·c Ä‘á»‹nh báº­t)
        public bool IncludeSrt { get; set; } = true; // Báº­t/táº¯t SRT trong dá»± Ã¡n CapCut (máº·c Ä‘á»‹nh báº­t)
    }

    /// <summary>
    /// Model cho custom prompt template Ä‘Æ°á»£c lÆ°u trong settings
    /// </summary>
    public class CustomPromptTemplate
    {
        /// <summary>
        /// TÃªn template
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Ná»™i dung prompt template
        /// </summary>
        public string Template { get; set; } = string.Empty;

        /// <summary>
        /// MÃ´ táº£ template
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Thá»i gian táº¡o
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        /// <summary>
        /// Thá»i gian cáº­p nháº­t cuá»‘i
        /// </summary>
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }

}

