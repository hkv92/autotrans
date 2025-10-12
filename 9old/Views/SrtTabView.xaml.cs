using System.Windows.Controls;

namespace cutV.Views
{
    /// <summary>
    /// Interaction logic for SrtTabView.xaml
    /// </summary>
    public partial class SrtTabView : UserControl
    {
        public SrtTabView()
        {
            InitializeComponent();
        }

        private void LogTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Auto-scroll to bottom when text changes
            if (sender is TextBox textBox)
            {
                textBox.ScrollToEnd();
            }
        }
    }
}

