using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AutoTrans.Presentation.ViewModels
{
    /// <summary>
    /// Base class cho tất cả ViewModels, implement INotifyPropertyChanged
    /// </summary>
    public abstract class BaseViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Thông báo property đã thay đổi để update UI
        /// </summary>
        /// <param name="propertyName">Tên property (tự động lấy từ caller)</param>
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// Set giá trị cho property và thông báo thay đổi nếu khác giá trị cũ
        /// </summary>
        /// <typeparam name="T">Kiểu dữ liệu của property</typeparam>
        /// <param name="field">Reference đến backing field</param>
        /// <param name="value">Giá trị mới</param>
        /// <param name="propertyName">Tên property (tự động lấy từ caller)</param>
        /// <returns>True nếu giá trị đã thay đổi</returns>
        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (Equals(field, value))
                return false;

            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
