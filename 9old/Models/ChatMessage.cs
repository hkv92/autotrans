using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace cutV.Models
{
    /// <summary>
    /// Model cho một tin nhắn chat
    /// </summary>
    public class ChatMessage : INotifyPropertyChanged
    {
        private string _content = string.Empty;
        private string _timestamp = string.Empty;
        private ChatMessageType _messageType = ChatMessageType.User;

        /// <summary>
        /// Nội dung tin nhắn
        /// </summary>
        public string Content
        {
            get => _content;
            set => SetProperty(ref _content, value);
        }

        /// <summary>
        /// Thời gian gửi tin nhắn (HH:mm:ss)
        /// </summary>
        public string Timestamp
        {
            get => _timestamp;
            set => SetProperty(ref _timestamp, value);
        }

        /// <summary>
        /// Loại tin nhắn (User, AI, System)
        /// </summary>
        public ChatMessageType MessageType
        {
            get => _messageType;
            set => SetProperty(ref _messageType, value);
        }

        /// <summary>
        /// Font weight cho tin nhắn (User = SemiBold, AI = Normal)
        /// </summary>
        public string FontWeight => MessageType == ChatMessageType.User ? "SemiBold" : "Normal";

        /// <summary>
        /// Màu sắc cho tin nhắn system
        /// </summary>
        public string TextColor => MessageType == ChatMessageType.System ? "#666666" : "#000000";

        public event PropertyChangedEventHandler? PropertyChanged;

        protected bool SetProperty<T>(ref T field, T newValue, [CallerMemberName] string? propertyName = null)
        {
            if (Equals(field, newValue))
                return false;

            field = newValue;
            OnPropertyChanged(propertyName);
            return true;
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// Loại tin nhắn chat
    /// </summary>
    public enum ChatMessageType
    {
        /// <summary>
        /// Tin nhắn từ người dùng
        /// </summary>
        User,

        /// <summary>
        /// Tin nhắn từ AI
        /// </summary>
        AI,

        /// <summary>
        /// Tin nhắn hệ thống (lỗi, thông báo)
        /// </summary>
        System
    }
}
