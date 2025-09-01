using System.Windows;

namespace AutoTrans;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        
        // Save settings on close
        Closing += async (s, e) =>
        {
            if (DataContext is MainViewModel vm)
                await vm.SaveSettingsAsync();
        };
    }
}
