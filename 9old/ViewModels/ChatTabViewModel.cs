using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using cutV.Commands;
using cutV.Models;
using cutV.Services;
using cutV.Services.Interfaces;
using cutV.Utils;
using Serilog;
using static cutV.Services.AdvancedAiParameters;

namespace cutV.ViewModels
{
    /// <summary>
    /// ViewModel for Chat Tab - Real-time AI chat interface
    /// </summary>
    public class ChatTabViewModel : BaseViewModel, IDisposable
    {
        private readonly IAiRouter _aiRouter;
        private readonly NamingTabViewModel _namingTabViewModel;
        private readonly McpSettingsViewModel _mcpSettingsViewModel;
        private readonly ILogger Logger = Log.ForContext<ChatTabViewModel>();

        // Private fields
        private string _messageInput = string.Empty;
        private string _currentModel = "No model selected";
        private double _currentTemperature = 0.7;
        private bool _isSending = false;
        private CancellationTokenSource? _cancellationTokenSource;

        // Chat session data
        private int _messageCount = 0;

        public ChatTabViewModel(IAiRouter aiRouter, NamingTabViewModel namingTabViewModel, McpSettingsViewModel mcpSettingsViewModel)
        {
            _aiRouter = aiRouter ?? throw new ArgumentNullException(nameof(aiRouter));
            _namingTabViewModel = namingTabViewModel ?? throw new ArgumentNullException(nameof(namingTabViewModel));
            _mcpSettingsViewModel = mcpSettingsViewModel ?? throw new ArgumentNullException(nameof(mcpSettingsViewModel));

            // Initialize chat messages collection
            ChatMessages = new ObservableCollection<ChatMessage>();

            // Initialize commands
            SendMessageCommand = new AsyncCommand(SendMessageAsync, () => CanSendMessage());
            ClearChatCommand = new RelayCommand(ClearChat);
            SendOrCancelCommand = new RelayCommand(ExecuteSendOrCancel, CanSendOrCancel);

            // Subscribe to NamingTab changes for real-time sync
            _namingTabViewModel.PropertyChanged += OnNamingTabPropertyChanged;
            _namingTabViewModel.AiConfig.PropertyChanged += OnAiConfigPropertyChanged;

            // Initialize current model info
            UpdateCurrentModelInfo();

            Logger.Information("💬 CHAT TAB: ViewModel initialized");
        }

        #region Properties

        /// <summary>
        /// Collection of chat messages
        /// </summary>
        public ObservableCollection<ChatMessage> ChatMessages { get; private set; }

        /// <summary>
        /// Message input from user
        /// </summary>
        public string MessageInput
        {
            get => _messageInput;
            set
            {
                if (SetProperty(ref _messageInput, value))
                {
                    SendMessageCommand.RaiseCanExecuteChanged();
                    SendOrCancelCommand.RaiseCanExecuteChanged();
                }
            }
        }

        /// <summary>
        /// Current selected model (synced from Tab 2)
        /// </summary>
        public string CurrentModel
        {
            get => _currentModel;
            set => SetProperty(ref _currentModel, value);
        }

        /// <summary>
        /// Current temperature (synced from Tab 2)
        /// </summary>
        public double CurrentTemperature
        {
            get => _currentTemperature;
            set => SetProperty(ref _currentTemperature, value);
        }

        /// <summary>
        /// Is currently sending message
        /// </summary>
        public bool IsSending
        {
            get => _isSending;
            set
            {
                if (SetProperty(ref _isSending, value))
                {
                    SendMessageCommand.RaiseCanExecuteChanged();
                    SendOrCancelCommand.RaiseCanExecuteChanged();
                    OnPropertyChanged(nameof(SendButtonLabel));
                    OnPropertyChanged(nameof(SendButtonToolTip));
                    OnPropertyChanged(nameof(IsSendButtonDefault));
                }
            }
        }

        #endregion

        #region Commands

        public AsyncCommand SendMessageCommand { get; }
        public RelayCommand SendOrCancelCommand { get; }
        public RelayCommand ClearChatCommand { get; }

        public string SendButtonLabel => IsSending ? "Stop" : "Send";
        public string SendButtonToolTip => IsSending ? "Hủy yêu cầu hiện tại" : "Gửi tin nhắn (hoặc nhấn Enter)";
        public bool IsSendButtonDefault => !IsSending;

        #endregion

        #region Chat Operations

        /// <summary>
        /// Send message to AI
        /// </summary>
        private async Task SendMessageAsync()
        {
            if (IsSending)
                return;

            if (string.IsNullOrWhiteSpace(MessageInput))
            {
                SendOrCancelCommand.RaiseCanExecuteChanged();
                return;
            }

            var userMessage = MessageInput.Trim();
            MessageInput = string.Empty; // Clear input immediately

            try
            {
                IsSending = true;
                _cancellationTokenSource = new CancellationTokenSource();

                // Add user message to chat
                AddMessageToChat(ChatMessageType.User, userMessage);

                Logger.Information("💬 CHAT: Sending message to AI with model '{Model}'", CurrentModel);

                // Get current AI configuration from Tab 2
                var systemPrompt = _namingTabViewModel.AiConfig.SystemPrompt ?? string.Empty;
                var temperature = _namingTabViewModel.AiConfig.Temperature;
                var maxTokens = _namingTabViewModel.AiConfig.MaxTokens;

                // Check if MCP is enabled and workspace is set
                var workspaceDirectory = _mcpSettingsViewModel.WorkspaceDirectory;
                var useMcp = !string.IsNullOrEmpty(workspaceDirectory);

                AiGenerationResult aiResult;
                if (useMcp)
                {
                    Logger.Information("🔧 CHAT: Using MCP-enabled chat with workspace '{Workspace}'", workspaceDirectory);
                    // Send to AI Router using MCP-enabled chat method
                    aiResult = await _aiRouter.GenerateChatWithMcpAsync(
                        userMessage,
                        _namingTabViewModel.AiConfig.SelectedModel,
                        systemPrompt,
                        temperature,
                        maxTokens,
                        workspaceDirectory,
                        3, // maxRetries
                        _cancellationTokenSource.Token);
                }
                else
                {
                    Logger.Information("💬 CHAT: Using regular chat (no MCP workspace)");
                    // Send to AI Router using pure chat method
                    aiResult = await _aiRouter.GenerateChatAsync(
                        userMessage,
                        _namingTabViewModel.AiConfig.SelectedModel,
                        systemPrompt,
                        temperature,
                        maxTokens,
                        3, // maxRetries
                        _cancellationTokenSource.Token);
                }

                if (aiResult.IsSuccess)
                {
                    // Add AI response to chat
                    AddMessageToChat(ChatMessageType.AI, aiResult.AiGeneratedName);
                    Logger.Information("✅ CHAT: AI response received in {Time}ms", aiResult.ProcessingTimeMs);
                }
                else
                {
                    // Add error message to chat
                    AddMessageToChat(ChatMessageType.System, $"❌ Error: {aiResult.ErrorMessage}");
                    Logger.Error("❌ CHAT: AI response failed: {Error}", aiResult.ErrorMessage);
                }
            }
            catch (OperationCanceledException)
            {
                AddMessageToChat(ChatMessageType.System, "⏹️ Message cancelled");
                Logger.Information("⏹️ CHAT: Message sending cancelled");
            }
            catch (Exception ex)
            {
                AddMessageToChat(ChatMessageType.System, $"💥 Unexpected error: {ex.Message}");
                Logger.Error(ex, "💥 CHAT: Unexpected error during message sending");
            }
            finally
            {
                IsSending = false;
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
            }
        }

        /// <summary>
        /// Check if can send message
        /// </summary>
        private bool CanSendMessage()
        {
            return !string.IsNullOrWhiteSpace(MessageInput) &&
                   !IsSending &&
                   !string.IsNullOrEmpty(_namingTabViewModel.AiConfig.SelectedModel);
        }

        private bool CanSendOrCancel()
        {
            return IsSending || CanSendMessage();
        }

        private void ExecuteSendOrCancel()
        {
            if (IsSending)
            {
                CancelSending();
            }
            else if (SendMessageCommand.CanExecute(null))
            {
                SendMessageCommand.Execute(null);
            }
        }

        private void CancelSending()
        {
            if (!IsSending)
                return;

            try
            {
                Logger.Information("dY'� CHAT: Cancellation requested by user");
                _cancellationTokenSource?.Cancel();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "dY'� CHAT: Error while cancelling chat request");
            }
        }

        /// <summary>
        /// Clear chat history
        /// </summary>
        private void ClearChat()
        {
            try
            {
                ChatMessages.Clear();
                _messageCount = 0;

                Logger.Information("🗑️ CHAT: Chat history cleared");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ CHAT: Error clearing chat history");
            }
        }

        /// <summary>
        /// Add message to chat history
        /// </summary>
        private void AddMessageToChat(ChatMessageType messageType, string message)
        {
            try
            {
                _messageCount++;
                var timestamp = DateTime.Now.ToString("HH:mm:ss");

                var chatMessage = new ChatMessage
                {
                    Content = message,
                    Timestamp = timestamp,
                    MessageType = messageType
                };

                // Update UI on main thread
                Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    ChatMessages.Add(chatMessage);
                });

                Logger.Debug("💬 CHAT: Added message from {MessageType} (total: {Count})", messageType, _messageCount);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ CHAT: Error adding message to chat");
            }
        }

        #endregion

        #region Real-time Sync with Tab 2

        /// <summary>
        /// Handle NamingTab property changes
        /// </summary>
        private void OnNamingTabPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // Update current model info when NamingTab changes
            if (e.PropertyName == nameof(NamingTabViewModel.AiConfig))
            {
                UpdateCurrentModelInfo();
            }
        }

        /// <summary>
        /// Handle AiConfig property changes
        /// </summary>
        private void OnAiConfigPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AiNamingTestConfig.SelectedModel) ||
                e.PropertyName == nameof(AiNamingTestConfig.Temperature))
            {
                UpdateCurrentModelInfo();
                SendMessageCommand.RaiseCanExecuteChanged();
                SendOrCancelCommand.RaiseCanExecuteChanged();
            }
        }

        /// <summary>
        /// Update current model info display
        /// </summary>
        private void UpdateCurrentModelInfo()
        {
            try
            {
                CurrentModel = string.IsNullOrEmpty(_namingTabViewModel.AiConfig.SelectedModel) 
                    ? "No model selected" 
                    : _namingTabViewModel.AiConfig.SelectedModel;
                    
                CurrentTemperature = _namingTabViewModel.AiConfig.Temperature;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "❌ CHAT: Error updating current model info");
            }
        }

        #endregion

        #region Cleanup

        public void Dispose()
        {
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource?.Dispose();
            
            // Unsubscribe from events
            _namingTabViewModel.PropertyChanged -= OnNamingTabPropertyChanged;
            _namingTabViewModel.AiConfig.PropertyChanged -= OnAiConfigPropertyChanged;
            
            Logger.Information("🗑️ CHAT TAB: ViewModel disposed");
        }

        #endregion
    }
}
