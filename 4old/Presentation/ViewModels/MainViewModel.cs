using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using AutoTrans.Presentation.Commands;

namespace AutoTrans.Presentation.ViewModels
{
    /// <summary>
    /// ViewModel chính cho màn hình dịch thuật
    /// </summary>
    public class MainViewModel : BaseViewModel
    {
        private readonly ITranslationService _translationService;
        private readonly ITranslationHistoryService _historyService;

        private string _sourceText = string.Empty;
        private string _translatedText = string.Empty;
        private string _sourceLanguage = "auto";
        private string _targetLanguage = "vi";
        private bool _isTranslating = false;

        public MainViewModel(ITranslationService translationService, ITranslationHistoryService historyService)
        {
            _translationService = translationService;
            _historyService = historyService;

            // Khởi tạo commands
            TranslateCommand = new RelayCommand(async () => await TranslateAsync(), CanTranslate);
            ClearCommand = new RelayCommand(Clear);
            SwapLanguagesCommand = new RelayCommand(SwapLanguages);

            // Khởi tạo collections
            TranslationHistory = new ObservableCollection<TranslationModel>();

            // Load dữ liệu ban đầu
            _ = LoadHistoryAsync();
        }

        #region Properties

        /// <summary>
        /// Văn bản nguồn cần dịch
        /// </summary>
        public string SourceText
        {
            get => _sourceText;
            set => SetProperty(ref _sourceText, value);
        }

        /// <summary>
        /// Văn bản đã dịch
        /// </summary>
        public string TranslatedText
        {
            get => _translatedText;
            set => SetProperty(ref _translatedText, value);
        }

        /// <summary>
        /// Ngôn ngữ nguồn
        /// </summary>
        public string SourceLanguage
        {
            get => _sourceLanguage;
            set => SetProperty(ref _sourceLanguage, value);
        }

        /// <summary>
        /// Ngôn ngữ đích
        /// </summary>
        public string TargetLanguage
        {
            get => _targetLanguage;
            set => SetProperty(ref _targetLanguage, value);
        }

        /// <summary>
        /// Trạng thái đang dịch
        /// </summary>
        public bool IsTranslating
        {
            get => _isTranslating;
            set => SetProperty(ref _isTranslating, value);
        }

        /// <summary>
        /// Lịch sử dịch thuật
        /// </summary>
        public ObservableCollection<TranslationModel> TranslationHistory { get; }

        #endregion

        #region Commands

        public ICommand TranslateCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand SwapLanguagesCommand { get; }

        #endregion

        #region Methods

        private bool CanTranslate()
        {
            return !string.IsNullOrWhiteSpace(SourceText) && !IsTranslating;
        }

        private async Task TranslateAsync()
        {
            if (string.IsNullOrWhiteSpace(SourceText))
                return;

            IsTranslating = true;

            try
            {
                var result = await _translationService.TranslateAsync(SourceText, SourceLanguage, TargetLanguage);
                TranslatedText = result.TranslatedText;

                // Convert TranslationResult to TranslationModel for history
                var translationModel = ConvertToTranslationModel(result);

                // Lưu vào lịch sử
                await _historyService.SaveTranslationAsync(translationModel);
                TranslationHistory.Insert(0, translationModel);
            }
            catch (System.Exception ex)
            {
                // TODO: Xử lý lỗi - hiển thị thông báo cho user
                TranslatedText = $"Lỗi dịch thuật: {ex.Message}";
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
            if (SourceLanguage == "auto")
                return;

            (SourceLanguage, TargetLanguage) = (TargetLanguage, SourceLanguage);
            (SourceText, TranslatedText) = (TranslatedText, SourceText);
        }

        private async Task LoadHistoryAsync()
        {
            try
            {
                var history = await _historyService.GetHistoryAsync(50);
                TranslationHistory.Clear();
                foreach (var item in history)
                {
                    TranslationHistory.Add(item);
                }
            }
            catch
            {
                // TODO: Xử lý lỗi load lịch sử
            }
        }

        /// <summary>
        /// Convert TranslationResult (enterprise model) to TranslationModel (legacy model) for history
        /// </summary>
        private TranslationModel ConvertToTranslationModel(TranslationResult result)
        {
            return new TranslationModel
            {
                Id = new Random().Next(1000, 9999), // Generate ID for legacy model
                SourceText = result.OriginalText,
                TranslatedText = result.TranslatedText,
                SourceLanguage = result.SourceLanguage,
                TargetLanguage = result.TargetLanguage,
                CreatedAt = result.Timestamp.ToLocalTime(),
                TranslationEngine = result.TranslationProvider,
                ConfidenceScore = result.ConfidenceScore,
                IsFavorite = false // Default value
            };
        }

        #endregion
    }
}
