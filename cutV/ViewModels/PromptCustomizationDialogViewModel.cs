using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using cutV.Commands;
using cutV.Models;
using cutV.Utils;

namespace cutV.ViewModels
{
    /// <summary>
    /// ViewModel cho dialog tùy chỉnh prompt
    /// </summary>
    public class PromptCustomizationDialogViewModel : INotifyPropertyChanged
    {
        private PromptTemplate _selectedTemplate;
        private string _customPrompt;
        private string _previewPrompt;
        private string _testContent = "Xin chào các bạn, hôm nay tôi sẽ hướng dẫn các bạn cách cài đặt Photoshop";

        public PromptCustomizationDialogViewModel(string initialPrompt = "")
        {
            _customPrompt = initialPrompt;
            
            // Initialize templates
            InitializeTemplates();
            
            // Initialize commands
            TestPromptCommand = new RelayCommand(TestPrompt);
            
            // Set default template
            _selectedTemplate = AvailableTemplates[0];
            
            // Update preview
            UpdatePreview();
            
            Logger.Info("📝 PROMPT DIALOG: ViewModel initialized");
        }

        #region Properties

        /// <summary>
        /// Danh sách templates có sẵn
        /// </summary>
        public ObservableCollection<PromptTemplate> AvailableTemplates { get; private set; } = new();

        /// <summary>
        /// Template được chọn
        /// </summary>
        public PromptTemplate SelectedTemplate
        {
            get => _selectedTemplate;
            set
            {
                if (SetProperty(ref _selectedTemplate, value))
                {
                    // Khi chọn template mới, cập nhật custom prompt
                    if (value != null && !string.IsNullOrEmpty(value.Template))
                    {
                        CustomPrompt = value.Template;
                    }
                }
            }
        }

        /// <summary>
        /// Prompt tùy chỉnh
        /// </summary>
        public string CustomPrompt
        {
            get => _customPrompt;
            set
            {
                if (SetProperty(ref _customPrompt, value))
                {
                    UpdatePreview();
                }
            }
        }

        /// <summary>
        /// Preview prompt
        /// </summary>
        public string PreviewPrompt
        {
            get => _previewPrompt;
            set => SetProperty(ref _previewPrompt, value);
        }

        /// <summary>
        /// Nội dung test
        /// </summary>
        public string TestContent
        {
            get => _testContent;
            set
            {
                if (SetProperty(ref _testContent, value))
                {
                    UpdatePreview();
                }
            }
        }

        #endregion

        #region Commands

        public RelayCommand TestPromptCommand { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Khởi tạo danh sách templates
        /// </summary>
        private void InitializeTemplates()
        {
            var templates = new[]
            {
                new PromptTemplate
                {
                    Name = "Cơ bản",
                    Template = "Tạo tên ngắn gọn cho đoạn video:\n\"{content}\"\n\nTên:",
                    Description = "Template đơn giản, trực tiếp"
                },
                new PromptTemplate
                {
                    Name = "Chi tiết",
                    Template = "Phân tích nội dung phụ đề và tạo tên có ý nghĩa:\nNội dung: \"{content}\"\nYêu cầu: Tối đa {max_length} ký tự, tiếng Việt tự nhiên\nTên:",
                    Description = "Template chi tiết với yêu cầu cụ thể"
                },
                new PromptTemplate
                {
                    Name = "Sáng tạo",
                    Template = "Dựa vào nội dung sau, hãy tạo tên thu hút và sáng tạo:\n\"{content}\"\nTên sáng tạo:",
                    Description = "Template khuyến khích sáng tạo"
                },
                new PromptTemplate
                {
                    Name = "Chuyên nghiệp",
                    Template = "Tạo tiêu đề chuyên nghiệp cho video dựa trên transcript:\n\nTranscript: \"{content}\"\n\nYêu cầu:\n- Tối đa {max_length} ký tự\n- Ngôn ngữ chuyên nghiệp\n- Súc tích và rõ ràng\n\nTiêu đề:",
                    Description = "Template cho nội dung chuyên nghiệp"
                },
                new PromptTemplate
                {
                    Name = "YouTube Style",
                    Template = "Tạo tiêu đề YouTube hấp dẫn:\n\"{content}\"\n\nYêu cầu:\n- Tối đa {max_length} ký tự\n- Thu hút người xem\n- Có thể dùng emoji phù hợp\n\nTiêu đề YouTube:",
                    Description = "Template phong cách YouTube"
                },
                new PromptTemplate
                {
                    Name = "Tùy chỉnh",
                    Template = "",
                    Description = "Tự định nghĩa prompt hoàn toàn",
                    IsEditable = true
                }
            };

            foreach (var template in templates)
            {
                AvailableTemplates.Add(template);
            }
        }

        /// <summary>
        /// Cập nhật preview prompt
        /// </summary>
        private void UpdatePreview()
        {
            try
            {
                var preview = CustomPrompt ?? "";
                
                // Replace variables với test content
                preview = preview
                    .Replace("{content}", TestContent ?? "")
                    .Replace("{max_length}", "30");

                PreviewPrompt = preview;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 PROMPT DIALOG: Error updating preview");
                PreviewPrompt = "Lỗi preview: " + ex.Message;
            }
        }

        /// <summary>
        /// Test prompt
        /// </summary>
        private void TestPrompt()
        {
            try
            {
                Logger.Info("🧪 PROMPT DIALOG: Testing prompt");
                
                if (string.IsNullOrWhiteSpace(CustomPrompt))
                {
                    MessageBox.Show("Vui lòng nhập prompt trước khi test.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(TestContent))
                {
                    MessageBox.Show("Vui lòng nhập nội dung test.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Show preview in a message box for now
                var testPrompt = CustomPrompt
                    .Replace("{content}", TestContent)
                    .Replace("{max_length}", "30");

                MessageBox.Show($"Prompt sẽ được gửi đến AI:\n\n{testPrompt}", 
                    "Test Prompt", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "💥 PROMPT DIALOG: Error testing prompt");
                MessageBox.Show($"Lỗi khi test prompt: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        #endregion
    }
}
