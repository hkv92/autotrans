namespace AutoTrans.Domain.ValueObjects;

/// <summary>
/// Value object representing a language
/// Immutable and lightweight for memory efficiency
/// </summary>
public record Language
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string NativeName { get; init; } = string.Empty;
    
    private Language() { }
    
    private Language(string code, string name, string nativeName)
    {
        Code = code;
        Name = name;
        NativeName = nativeName;
    }
    
    /// <summary>
    /// Creates a new language instance
    /// </summary>
    public static Language Create(string code, string name, string nativeName)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Language code cannot be empty", nameof(code));
        
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Language name cannot be empty", nameof(name));
        
        return new Language(code.ToLowerInvariant(), name, nativeName ?? name);
    }
    
    /// <summary>
    /// Predefined common languages for memory efficiency
    /// </summary>
    public static class Common
    {
        public static readonly Language Auto = new("auto", "Auto Detect", "Tự động phát hiện");
        public static readonly Language Vietnamese = new("vi", "Vietnamese", "Tiếng Việt");
        public static readonly Language English = new("en", "English", "English");
        public static readonly Language Chinese = new("zh", "Chinese", "中文");
        public static readonly Language Japanese = new("ja", "Japanese", "日本語");
        public static readonly Language Korean = new("ko", "Korean", "한국어");
        public static readonly Language French = new("fr", "French", "Français");
        public static readonly Language German = new("de", "German", "Deutsch");
        public static readonly Language Spanish = new("es", "Spanish", "Español");
        public static readonly Language Russian = new("ru", "Russian", "Русский");
        public static readonly Language Thai = new("th", "Thai", "ไทย");
        
        /// <summary>
        /// Gets all common languages as a readonly list
        /// </summary>
        public static IReadOnlyList<Language> All { get; } = new List<Language>
        {
            Auto, Vietnamese, English, Chinese, Japanese, Korean,
            French, German, Spanish, Russian, Thai
        }.AsReadOnly();
        
        /// <summary>
        /// Gets a language by code
        /// </summary>
        public static Language? GetByCode(string code)
        {
            return All.FirstOrDefault(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        }
    }
    
    public override string ToString() => $"{Name} ({Code})";
}
