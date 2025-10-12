using CommunityToolkit.Mvvm.ComponentModel;
using System.Runtime.CompilerServices;

namespace cutV.ViewModels
{
    /// <summary>
    /// Base ViewModel cung cấp INotifyPropertyChanged và các tính năng MVVM cơ bản
    /// </summary>
    public abstract class BaseViewModel : ObservableObject
    {
        private bool _isBusy;
        private string _statusMessage = string.Empty;

        /// <summary>
        /// Trạng thái bận của ViewModel (đang xử lý)
        /// </summary>
        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        /// <summary>
        /// Thông báo trạng thái hiện tại
        /// </summary>
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        /// <summary>
        /// Kiểm tra ViewModel có đang bận không
        /// </summary>
        public bool IsNotBusy => !IsBusy;

        /// <summary>
        /// SetProperty với auto-save logic - Pattern 1old
        /// </summary>
        protected bool SetPropertyWithAutoSave<T>(ref T field, T newValue, [CallerMemberName] string? propertyName = null)
        {
            bool result = SetProperty(ref field, newValue, propertyName);

            if (result)
            {
                // Virtual method để subclass có thể override
                OnPropertyChangedWithAutoSave(propertyName);
            }

            return result;
        }

        /// <summary>
        /// Virtual method để subclass override cho auto-save logic
        /// </summary>
        protected virtual void OnPropertyChangedWithAutoSave(string? propertyName)
        {
            // Base implementation does nothing
        }
    }
}
