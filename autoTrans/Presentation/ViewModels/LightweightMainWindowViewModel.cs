using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Services;
using CommunityToolkit.Mvvm.Input;

namespace AutoTrans.Presentation.ViewModels
{
    /// <summary>
    /// Lightweight MainWindow ViewModel with Lazy Loading
    /// Only loads services and properties when accessed
    /// RAM optimized version of MainWindowViewModel
    /// </summary>
    public class LightweightMainWindowViewModel : INotifyPropertyChanged
    {
        private readonly ILogger<LightweightMainWindowViewModel> _logger;
        private readonly LazyServiceLocator _serviceLocator;

        // Lazy-loaded services
        private ISettingsManager? _settingsManager;
        private ILanguageService? _languageService;
        private IShortcutService? _shortcutService;
        private ITranslationService? _translationService;

        // Lazy-loaded properties
        private string? _sourceText;
        private string? _translatedText;
        private string? _sourceLanguage;
        private string? _targetLanguage;
        private bool _isTranslating;

        // Commands - created only when accessed
        private ICommand? _translateCommand;
        private ICommand? _clearCommand;
        private ICommand? _swapLanguagesCommand;

        public LightweightMainWindowViewModel()
        {
            _logger = NullLogger<LightweightMainWindowViewModel>.Instance;
            _serviceLocator = LazyServiceLocator.Instance;
        }

        #region Lazy Properties

        public string SourceText
        {
            get => _sourceText ?? string.Empty;
            set
            {
                if (SetProperty(ref _sourceText, value))
                {
                    // Only create command if needed
                    ((RelayCommand?)TranslateCommand)?.NotifyCanExecuteChanged();
                }
            }
        }

        public string TranslatedText
        {
            get => _translatedText ?? string.Empty;
            set => SetProperty(ref _translatedText, value);
        }

        public string SourceLanguage
        {
            get => _sourceLanguage ?? "auto";
            set => SetProperty(ref _sourceLanguage, value);
        }

        public string TargetLanguage
        {
            get => _targetLanguage ?? "vi";
            set => SetProperty(ref _targetLanguage, value);
        }

        public bool IsTranslating
        {
            get => _isTranslating;
            set => SetProperty(ref _isTranslating, value);
        }

        #endregion

        #region Lazy Services

        private ISettingsManager SettingsManager => 
            _settingsManager ??= _serviceLocator.GetService<ISettingsManager>();

        private ILanguageService LanguageService => 
            _languageService ??= _serviceLocator.GetService<ILanguageService>();

        private IShortcutService ShortcutService => 
            _shortcutService ??= _serviceLocator.GetService<IShortcutService>();

        private ITranslationService TranslationService => 
            _translationService ??= _serviceLocator.GetService<ITranslationService>();

        #endregion

        #region Lazy Commands

        public ICommand TranslateCommand => 
            _translateCommand ??= new RelayCommand(ExecuteTranslate, CanExecuteTranslate);

        public ICommand ClearCommand => 
            _clearCommand ??= new RelayCommand(ExecuteClear);

        public ICommand SwapLanguagesCommand => 
            _swapLanguagesCommand ??= new RelayCommand(ExecuteSwapLanguages);

        #endregion

        #region Command Implementations

        private bool CanExecuteTranslate()
        {
            return !string.IsNullOrWhiteSpace(SourceText) && !IsTranslating;
        }

        private async void ExecuteTranslate()
        {
            if (string.IsNullOrWhiteSpace(SourceText)) return;

            try
            {
                IsTranslating = true;
                
                // Simple translation - no complex error handling
                var result = await TranslationService.TranslateAsync(SourceText, SourceLanguage, TargetLanguage);
                TranslatedText = result?.TranslatedText ?? "Translation failed";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Translation failed");
                TranslatedText = "Translation error";
            }
            finally
            {
                IsTranslating = false;
            }
        }

        private void ExecuteClear()
        {
            SourceText = string.Empty;
            TranslatedText = string.Empty;
        }

        private void ExecuteSwapLanguages()
        {
            if (SourceLanguage == "auto") return; // Can't swap from auto-detect

            (SourceLanguage, TargetLanguage) = (TargetLanguage, SourceLanguage);
            (SourceText, TranslatedText) = (TranslatedText, SourceText);
        }

        #endregion

        #region Minimal Settings Support

        public async void LoadSettingsAsync()
        {
            try
            {
                // Only load basic settings
                SourceLanguage = await SettingsManager.GetSettingAsync<string>("SourceLanguage") ?? "auto";
                TargetLanguage = await SettingsManager.GetSettingAsync<string>("TargetLanguage") ?? "vi";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load settings");
            }
        }

        public async void SaveSettingsAsync()
        {
            try
            {
                // Only save basic settings
                await SettingsManager.SetSettingAsync("SourceLanguage", SourceLanguage);
                await SettingsManager.SetSettingAsync("TargetLanguage", TargetLanguage);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to save settings");
            }
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler? PropertyChanged;

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (Equals(field, value)) return false;
            
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            return true;
        }

        #endregion

        #region Memory Diagnostics

        public string GetMemoryInfo()
        {
            var servicesCreated = 0;
            if (_serviceLocator.IsServiceCreated<ISettingsManager>()) servicesCreated++;
            if (_serviceLocator.IsServiceCreated<ILanguageService>()) servicesCreated++;
            if (_serviceLocator.IsServiceCreated<IShortcutService>()) servicesCreated++;
            if (_serviceLocator.IsServiceCreated<ITranslationService>()) servicesCreated++;

            return $"Services created: {servicesCreated}/4, Commands created: {(_translateCommand != null ? 1 : 0) + (_clearCommand != null ? 1 : 0) + (_swapLanguagesCommand != null ? 1 : 0)}/3";
        }

        #endregion
    }
}
