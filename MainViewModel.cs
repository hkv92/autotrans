using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace AutoTrans;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly TranslationService _translationService;
    private readonly SettingsService _settingsService;
    private readonly ILogger<MainViewModel> _logger;
    
    private string _sourceText = string.Empty;
    private string _translatedText = string.Empty;
    private string _sourceLanguage = "auto";
    private string _targetLanguage = "vi";
    private bool _isTranslating = false;
    
    public MainViewModel(
        TranslationService translationService,
        SettingsService settingsService,
        ILogger<MainViewModel> logger)
    {
        _translationService = translationService;
        _settingsService = settingsService;
        _logger = logger;
        
        TranslateCommand = new AsyncRelayCommand(TranslateAsync, CanTranslate);
        ClearCommand = new RelayCommand(Clear);
        SwapLanguagesCommand = new RelayCommand(SwapLanguages);
        
        LoadSettings();
    }
    
    public string SourceText
    {
        get => _sourceText;
        set
        {
            if (SetProperty(ref _sourceText, value))
                ((AsyncRelayCommand)TranslateCommand).NotifyCanExecuteChanged();
        }
    }
    
    public string TranslatedText
    {
        get => _translatedText;
        set => SetProperty(ref _translatedText, value);
    }
    
    public string SourceLanguage
    {
        get => _sourceLanguage;
        set => SetProperty(ref _sourceLanguage, value);
    }
    
    public string TargetLanguage
    {
        get => _targetLanguage;
        set => SetProperty(ref _targetLanguage, value);
    }
    
    public bool IsTranslating
    {
        get => _isTranslating;
        set => SetProperty(ref _isTranslating, value);
    }
    
    public ICommand TranslateCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand SwapLanguagesCommand { get; }
    
    private bool CanTranslate() => !string.IsNullOrWhiteSpace(SourceText) && !IsTranslating;
    
    private async Task TranslateAsync()
    {
        try
        {
            IsTranslating = true;
            
            var result = await _translationService.TranslateAsync(SourceText, SourceLanguage, TargetLanguage);
            TranslatedText = result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Translation failed");
            TranslatedText = "Translation failed";
        }
        finally
        {
            IsTranslating = false;
        }
    }
    
    private void Clear()
    {
        SourceText = string.Empty;
        TranslatedText = string.Empty;
    }
    
    private void SwapLanguages()
    {
        if (SourceLanguage == "auto") return;
        
        (SourceLanguage, TargetLanguage) = (TargetLanguage, SourceLanguage);
        (SourceText, TranslatedText) = (TranslatedText, SourceText);
    }
    
    private async void LoadSettings()
    {
        try
        {
            await _settingsService.LoadAsync();
            SourceLanguage = _settingsService.Current.SourceLanguage;
            TargetLanguage = _settingsService.Current.TargetLanguage;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load settings");
        }
    }
    
    public async Task SaveSettingsAsync()
    {
        try
        {
            _settingsService.Current.SourceLanguage = SourceLanguage;
            _settingsService.Current.TargetLanguage = TargetLanguage;
            await _settingsService.SaveAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings");
        }
    }
    
    public event PropertyChangedEventHandler? PropertyChanged;
    
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
