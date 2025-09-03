using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AutoTrans;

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
    // Legacy properties - giữ để backward compatibility
    public string SourceLanguage { get; set; } = "en";
    public string TargetLanguage { get; set; } = "vi";

    // New smart translation properties
    public string PrimaryLanguage { get; set; } = "vi";    // Ngôn ngữ 1 (mặc định Tiếng Việt)
    public string SecondaryLanguage { get; set; } = "en";  // Ngôn ngữ 2 (mặc định Tiếng Anh)
    public bool AutoDetectEnabled { get; set; } = true;    // Auto detect luôn bật

    public string TranslateShortcut { get; set; } = "Ctrl+Shift+T";
    public string ReplaceShortcut { get; set; } = "Ctrl+Shift+R";
    public int AutoCloseSeconds { get; set; } = 10;
    public bool RememberPosition { get; set; } = false;
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public double? WindowWidth { get; set; }
    public double? WindowHeight { get; set; }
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
