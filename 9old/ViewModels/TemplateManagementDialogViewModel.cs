using System.ComponentModel;
using cutV.Services;

namespace cutV.ViewModels
{
    /// <summary>
    /// ViewModel cho dialog quản lý template
    /// </summary>
    public class TemplateManagementDialogViewModel : BaseViewModel
    {
        private string _templateName = string.Empty;
        private string _templateDescription = string.Empty;
        private string _templateContent = string.Empty;
        private bool _isEditMode = false;

        /// <summary>
        /// Constructor cho chế độ thêm mới
        /// </summary>
        public TemplateManagementDialogViewModel()
        {
            _isEditMode = false;
        }

        /// <summary>
        /// Constructor cho chế độ chỉnh sửa
        /// </summary>
        public TemplateManagementDialogViewModel(CustomPromptTemplate template)
        {
            _isEditMode = true;
            _templateName = template.Name;
            _templateDescription = template.Description;
            _templateContent = template.Template;
        }

        #region Properties

        /// <summary>
        /// Tiêu đề dialog
        /// </summary>
        public string DialogTitle => "Sửa template prompt AI";

        /// <summary>
        /// Tên template
        /// </summary>
        public string TemplateName
        {
            get => _templateName;
            set
            {
                if (SetProperty(ref _templateName, value))
                {
                    OnPropertyChanged(nameof(CanSave));
                }
            }
        }

        /// <summary>
        /// Mô tả template
        /// </summary>
        public string TemplateDescription
        {
            get => _templateDescription;
            set => SetProperty(ref _templateDescription, value);
        }

        /// <summary>
        /// Nội dung template
        /// </summary>
        public string TemplateContent
        {
            get => _templateContent;
            set
            {
                if (SetProperty(ref _templateContent, value))
                {
                    OnPropertyChanged(nameof(CanSave));
                    OnPropertyChanged(nameof(CharacterCountText));
                }
            }
        }

        /// <summary>
        /// Có thể lưu không
        /// </summary>
        public bool CanSave => !string.IsNullOrWhiteSpace(TemplateName) && 
                               !string.IsNullOrWhiteSpace(TemplateContent);

        /// <summary>
        /// Text hiển thị số ký tự
        /// </summary>
        public string CharacterCountText => $"{TemplateContent.Length} ký tự";

        /// <summary>
        /// Chế độ chỉnh sửa
        /// </summary>
        public bool IsEditMode => _isEditMode;

        #endregion

        #region Methods

        /// <summary>
        /// Tạo CustomPromptTemplate từ dữ liệu hiện tại
        /// </summary>
        public CustomPromptTemplate CreateTemplate()
        {
            return new CustomPromptTemplate
            {
                Name = TemplateName.Trim(),
                Description = TemplateDescription.Trim(),
                Template = TemplateContent.Trim(),
                CreatedAt = _isEditMode ? DateTime.Now : DateTime.Now, // Sẽ được override nếu edit
                UpdatedAt = DateTime.Now
            };
        }

        /// <summary>
        /// Validate dữ liệu đầu vào
        /// </summary>
        public (bool IsValid, string ErrorMessage) ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(TemplateName))
                return (false, "Tên template không được để trống.");

            if (TemplateName.Trim().Length > 50)
                return (false, "Tên template không được quá 50 ký tự.");

            if (string.IsNullOrWhiteSpace(TemplateContent))
                return (false, "Nội dung template không được để trống.");

            // Check for invalid characters in name
            var invalidChars = new char[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|' };
            if (TemplateName.IndexOfAny(invalidChars) >= 0)
                return (false, "Tên template chứa ký tự không hợp lệ.");

            return (true, string.Empty);
        }

        #endregion
    }
}
