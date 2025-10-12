using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using cutV.Models;
using cutV.ViewModels;

namespace cutV.Views
{
    /// <summary>
    /// Interaction logic for ChatTabView.xaml
    /// </summary>
    public partial class ChatTabView : UserControl
    {
        public ChatTabView()
        {
            InitializeComponent();

            ChatRichTextBox.Document.Blocks.Clear();

            // Auto-focus on message input when tab is loaded
            Loaded += ChatTabView_Loaded;

            // Subscribe to DataContext changes to handle ChatMessages collection changes
            DataContextChanged += ChatTabView_DataContextChanged;
        }

        /// <summary>
        /// Auto-focus on message input when tab is loaded
        /// </summary>
        private void ChatTabView_Loaded(object sender, RoutedEventArgs e)
        {
            MessageInputTextBox.Focus();
        }

        /// <summary>
        /// Handle Enter key: Enter (main) và Enter (numpad) đều gửi tin nhắn
        /// </summary>
        private void MessageInputTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Bắt cả Enter chính và Enter numpad
            if (e.Key == Key.Enter || e.Key == Key.Return)
            {
                e.Handled = true;

                if (DataContext is ChatTabViewModel viewModel)
                {
                    var command = viewModel.SendOrCancelCommand;
                    if (command.CanExecute(null))
                    {
                        command.Execute(null);
                    }
                }
            }
        }

        /// <summary>
        /// Handle DataContext changes to subscribe to ChatMessages collection changes
        /// </summary>
        private void ChatTabView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is ChatTabViewModel oldViewModel)
            {
                oldViewModel.ChatMessages.CollectionChanged -= ChatMessages_CollectionChanged;
            }

            if (e.NewValue is ChatTabViewModel newViewModel)
            {
                newViewModel.ChatMessages.CollectionChanged += ChatMessages_CollectionChanged;
                RebuildChatDocument(newViewModel.ChatMessages);
            }
            else
            {
                ChatRichTextBox.Document.Blocks.Clear();
            }
        }

        private void ChatMessages_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(() => ChatMessages_CollectionChanged(sender, e));
                return;
            }

            if (DataContext is not ChatTabViewModel viewModel)
                return;

            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    foreach (var message in e.NewItems?.Cast<ChatMessage>() ?? Enumerable.Empty<ChatMessage>())
                    {
                        AppendMessageToDocument(message);
                    }
                    break;
                case NotifyCollectionChangedAction.Reset:
                    RebuildChatDocument(viewModel.ChatMessages);
                    break;
                default:
                    RebuildChatDocument(viewModel.ChatMessages);
                    break;
            }
        }

        private void RebuildChatDocument(IEnumerable<ChatMessage> messages)
        {
            ChatRichTextBox.Document.Blocks.Clear();
            foreach (var message in messages)
            {
                AppendMessageToDocument(message);
            }
            ChatRichTextBox.ScrollToEnd();
        }

        private void AppendMessageToDocument(ChatMessage message)
        {
            var paragraph = new Paragraph();

            var timestampRun = new Run($"[{message.Timestamp}] ")
            {
                Foreground = Brushes.Gray
            };
            paragraph.Inlines.Add(timestampRun);

            var contentRun = new Run(message.Content ?? string.Empty)
            {
                Foreground = ConvertToBrush(message.TextColor),
                FontWeight = ConvertToFontWeight(message.FontWeight)
            };
            paragraph.Inlines.Add(contentRun);

            ChatRichTextBox.Document.Blocks.Add(paragraph);
            ChatRichTextBox.ScrollToEnd();
        }

        private Brush ConvertToBrush(string color)
        {
            if (string.IsNullOrWhiteSpace(color))
                return Brushes.Black;

            try
            {
                var converter = new BrushConverter();
                return (Brush)(converter.ConvertFromString(color) ?? Brushes.Black);
            }
            catch
            {
                return Brushes.Black;
            }
        }

        private FontWeight ConvertToFontWeight(string fontWeight)
        {
            if (string.IsNullOrWhiteSpace(fontWeight))
                return FontWeights.Normal;

            try
            {
                var converter = new FontWeightConverter();
                return (FontWeight)(converter.ConvertFromString(fontWeight) ?? FontWeights.Normal);
            }
            catch
            {
                return FontWeights.Normal;
            }
        }
    }
}

