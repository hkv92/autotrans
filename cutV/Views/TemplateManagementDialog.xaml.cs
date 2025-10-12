using System.Windows;
using cutV.ViewModels;
using cutV.Services;

namespace cutV.Views
{
    /// <summary>
    /// Interaction logic for TemplateManagementDialog.xaml
    /// </summary>
    public partial class TemplateManagementDialog : Window
    {
        public TemplateManagementDialogViewModel ViewModel { get; private set; }

        /// <summary>
        /// Constructor cho chế độ thêm mới
        /// </summary>
        public TemplateManagementDialog()
        {
            InitializeComponent();
            
            ViewModel = new TemplateManagementDialogViewModel();
            DataContext = ViewModel;
        }

        /// <summary>
        /// Constructor cho chế độ chỉnh sửa
        /// </summary>
        public TemplateManagementDialog(CustomPromptTemplate template)
        {
            InitializeComponent();
            
            ViewModel = new TemplateManagementDialogViewModel(template);
            DataContext = ViewModel;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            // Validate input
            var (isValid, errorMessage) = ViewModel.ValidateInput();
            if (!isValid)
            {
                MessageBox.Show(errorMessage, "Lỗi nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        /// <summary>
        /// Lấy template đã tạo/chỉnh sửa
        /// </summary>
        public CustomPromptTemplate GetTemplate()
        {
            return ViewModel?.CreateTemplate() ?? new CustomPromptTemplate();
        }
    }
}
