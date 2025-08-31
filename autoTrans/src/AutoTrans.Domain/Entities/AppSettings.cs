namespace AutoTrans.Domain.Entities;

/// <summary>
/// Domain entity for application settings
/// Lightweight alternative to complex settings architecture
/// </summary>
public class AppSettings
{
    // Translation Settings
    public string DefaultSourceLanguage { get; set; } = "auto";
    public string DefaultTargetLanguage { get; set; } = "vi";
    public int MaxCacheSize { get; set; } = 100;
    public int RequestTimeoutMs { get; set; } = 5000;
    
    // UI Settings
    public string Theme { get; set; } = "Light";
    public string UILanguage { get; set; } = "vi";
    public bool RememberWindowPosition { get; set; } = false;
    public int AutoClosePopupSeconds { get; set; } = 10;
    public int DefaultWindowWidth { get; set; } = 400;
    public int DefaultWindowHeight { get; set; } = 300;
    
    // Window Position (only if RememberWindowPosition is true)
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public double? WindowWidth { get; set; }
    public double? WindowHeight { get; set; }
    
    // Shortcuts
    public string TranslateShortcut { get; set; } = "Ctrl+Shift+T";
    public string ReplaceShortcut { get; set; } = "Ctrl+Shift+R";
    public string ShowHideShortcut { get; set; } = "Ctrl+Shift+H";
    
    // Performance Settings
    public bool LazyLoadServices { get; set; } = true;
    public bool EnableMemoryOptimization { get; set; } = true;
    public int MaxMemoryUsageMB { get; set; } = 50;
    
    // Logging
    public bool EnableFileLogging { get; set; } = false;
    public int MaxLogFileSizeMB { get; set; } = 10;
    
    /// <summary>
    /// Creates default settings
    /// </summary>
    public static AppSettings CreateDefault()
    {
        return new AppSettings();
    }
    
    /// <summary>
    /// Validates settings values
    /// </summary>
    public bool IsValid()
    {
        return !string.IsNullOrWhiteSpace(DefaultSourceLanguage) &&
               !string.IsNullOrWhiteSpace(DefaultTargetLanguage) &&
               MaxCacheSize > 0 &&
               RequestTimeoutMs > 0 &&
               AutoClosePopupSeconds > 0 &&
               DefaultWindowWidth > 200 &&
               DefaultWindowHeight > 150 &&
               MaxMemoryUsageMB > 10;
    }
    
    /// <summary>
    /// Clones the settings
    /// </summary>
    public AppSettings Clone()
    {
        return new AppSettings
        {
            DefaultSourceLanguage = DefaultSourceLanguage,
            DefaultTargetLanguage = DefaultTargetLanguage,
            MaxCacheSize = MaxCacheSize,
            RequestTimeoutMs = RequestTimeoutMs,
            Theme = Theme,
            UILanguage = UILanguage,
            RememberWindowPosition = RememberWindowPosition,
            AutoClosePopupSeconds = AutoClosePopupSeconds,
            DefaultWindowWidth = DefaultWindowWidth,
            DefaultWindowHeight = DefaultWindowHeight,
            WindowLeft = WindowLeft,
            WindowTop = WindowTop,
            WindowWidth = WindowWidth,
            WindowHeight = WindowHeight,
            TranslateShortcut = TranslateShortcut,
            ReplaceShortcut = ReplaceShortcut,
            ShowHideShortcut = ShowHideShortcut,
            LazyLoadServices = LazyLoadServices,
            EnableMemoryOptimization = EnableMemoryOptimization,
            MaxMemoryUsageMB = MaxMemoryUsageMB,
            EnableFileLogging = EnableFileLogging,
            MaxLogFileSizeMB = MaxLogFileSizeMB
        };
    }
}
