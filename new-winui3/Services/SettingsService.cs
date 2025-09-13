using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace autoTrans.Services;

/// <summary>
/// Model cho language item trong combobox
/// </summary>
public class LanguageItem
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string NativeName { get; set; } = string.Empty;
    public bool IsSupported { get; set; } = true;

    public override string ToString()
    {
        return Name;
    }

    public override bool Equals(object? obj)
    {
        return obj is LanguageItem other && Code == other.Code;
    }

    public override int GetHashCode()
    {
        return Code.GetHashCode();
    }
}

public class AppSettings
{
    // Smart translation properties (CLEANED UP - removed duplicates)
    public string PrimaryLanguage { get; set; } = "vi";    // Ngôn ngữ 1 (mặc định Tiếng Việt)
    public string SecondaryLanguage { get; set; } = "en";  // Ngôn ngữ 2 (mặc định Tiếng Anh)
    // Note: AutoDetect luôn enabled, không cần setting

    public string TranslateShortcut { get; set; } = "Ctrl+Shift+T";
    public string ReplaceShortcut { get; set; } = "Ctrl+Shift+R";
    public int AutoCloseSeconds { get; set; } = 0; // Mặc định không tự động đóng
    public bool RememberPosition { get; set; } = false;

    // Popup position properties
    public double PopupLeft { get; set; } = -1; // -1 means center
    public double PopupTop { get; set; } = -1;  // -1 means center
    public double PopupWidth { get; set; } = 400;

    // Popup UI state properties
    public bool Pinned { get; set; } = true; // Mặc định pin
    public bool Locked { get; set; } = true; // Mặc định lock

    // API và App settings
    public string GoogleTranslateEndpoint { get; set; } = "https://translate.googleapis.com/translate_a/single";
    public int RequestTimeoutMs { get; set; } = 30000;
    public string AppVersion { get; set; } = "0.1";
}

public class SettingsService
{
    private readonly string _filePath;
    private readonly ILogger<SettingsService> _logger;
    private AppSettings _current;
    
    public AppSettings Current => _current;
    
    public SettingsService(ILogger<SettingsService> logger)
    {
        _logger = logger;
        _filePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AutoTrans", "settings.json");
        
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        
        _current = new AppSettings();
    }
    
    public async Task LoadAsync()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                _current = new AppSettings();
                await SaveAsync();
                return;
            }
            
            var json = await File.ReadAllTextAsync(_filePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json);
            
            if (settings != null)
                _current = settings;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load settings");
            _current = new AppSettings();
        }
    }
    
    public async Task SaveAsync()
    {
        try
        {
            var json = JsonSerializer.Serialize(_current, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_filePath, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings");
        }
    }
}
