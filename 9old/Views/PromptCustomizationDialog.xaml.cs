using System.Windows;
using cutV.ViewModels;

namespace cutV.Views
{
    /// <summary>
    /// Interaction logic for PromptCustomizationDialog.xaml
    /// </summary>
    public partial class PromptCustomizationDialog : Window
    {
        public PromptCustomizationDialogViewModel ViewModel { get; private set; }

        public PromptCustomizationDialog(string currentPrompt = "")
        {
            InitializeComponent();
            
            ViewModel = new PromptCustomizationDialogViewModel(currentPrompt);
            DataContext = ViewModel;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        /// <summary>
        /// Lấy prompt đã tùy chỉnh
        /// </summary>
        public string GetCustomPrompt()
        {
            return ViewModel?.CustomPrompt ?? string.Empty;
        }
    }
}
