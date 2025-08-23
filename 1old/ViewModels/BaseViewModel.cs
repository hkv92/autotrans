using CommunityToolkit.Mvvm.ComponentModel;

namespace AutoTrans.POC.ViewModels
{
    /// <summary>
    /// Base ViewModel cho MVVM pattern
    /// Cung cấp INotifyPropertyChanged và common functionality
    /// </summary>
    public abstract class BaseViewModel : ObservableObject
    {
        private bool _isLoading;
        private string _statusMessage = string.Empty;
        private string _errorMessage = string.Empty;

        /// <summary>
        /// Indicates if async operation is in progress
        /// Bind to ProgressBar visibility
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        /// <summary>
        /// Status message cho user feedback
        /// </summary>
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        /// <summary>
        /// Error message cho error display
        /// </summary>
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        /// <summary>
        /// Clear all messages
        /// </summary>
        protected void ClearMessages()
        {
            StatusMessage = string.Empty;
            ErrorMessage = string.Empty;
        }
    }
}
