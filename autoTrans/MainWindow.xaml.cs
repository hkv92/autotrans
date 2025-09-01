using System.Windows;
using Microsoft.Extensions.Logging;

namespace AutoTrans;

public partial class MainWindow : Window
{
    private readonly ILogger<MainWindow> _logger;

    public MainWindow(MainViewModel viewModel, ILogger<MainWindow> logger)
    {
        _logger = logger;
        InitializeComponent();
        DataContext = viewModel;

        // Initialize hotkeys after window is loaded
        Loaded += (s, e) =>
        {
            if (DataContext is MainViewModel vm)
                vm.InitializeHotkeys(this);
        };

        // Event handlers are now in XAML

        // Save settings on close
        Closing += (s, e) =>
        {
            if (DataContext is MainViewModel vm && vm.SaveSettingsCommand.CanExecute(null))
                vm.SaveSettingsCommand.Execute(null);
        };
    }

    private void OnTranslationShortcutClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        e.Handled = true; // Prevent further processing

        if (DataContext is MainViewModel vm)
        {
            try
            {
                var loggerFactory = LoggerFactory.Create(builder =>
                    builder.AddConsole().SetMinimumLevel(LogLevel.Warning));
                var dialogLogger = loggerFactory.CreateLogger<ShortcutInputDialog>();

                var dialog = new ShortcutInputDialog(vm.TranslateShortcut, dialogLogger)
                {
                    Owner = this
                };

                if (dialog.ShowDialog() == true && !string.IsNullOrEmpty(dialog.Result))
                {
                    vm.TranslateShortcut = dialog.Result;
                    vm.UpdateHotkeys();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening shortcut dialog: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void OnReplaceShortcutClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        e.Handled = true; // Prevent further processing

        if (DataContext is MainViewModel vm)
        {
            try
            {
                var loggerFactory = LoggerFactory.Create(builder =>
                    builder.AddConsole().SetMinimumLevel(LogLevel.Warning));
                var dialogLogger = loggerFactory.CreateLogger<ShortcutInputDialog>();

                var dialog = new ShortcutInputDialog(vm.ReplaceShortcut, dialogLogger)
                {
                    Owner = this
                };

                if (dialog.ShowDialog() == true && !string.IsNullOrEmpty(dialog.Result))
                {
                    vm.ReplaceShortcut = dialog.Result;
                    vm.UpdateHotkeys();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening shortcut dialog: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
