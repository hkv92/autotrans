using System;
using System.Windows.Input;

namespace cutV.Commands
{
    /// <summary>
    /// Command cơ bản cho MVVM pattern
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        /// <summary>
        /// Khởi tạo RelayCommand
        /// </summary>
        /// <param name="execute">Action thực thi khi command được gọi</param>
        /// <param name="canExecute">Function kiểm tra command có thể thực thi không</param>
        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        /// <summary>
        /// Event được raise khi CanExecute thay đổi
        /// </summary>
        public event EventHandler? CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        /// <summary>
        /// Kiểm tra command có thể thực thi không
        /// </summary>
        /// <param name="parameter">Tham số (không sử dụng)</param>
        /// <returns>True nếu có thể thực thi</returns>
        public bool CanExecute(object? parameter)
        {
            return _canExecute?.Invoke() ?? true;
        }

        /// <summary>
        /// Thực thi command
        /// </summary>
        /// <param name="parameter">Tham số (không sử dụng)</param>
        public void Execute(object? parameter)
        {
            _execute();
        }

        /// <summary>
        /// Raise CanExecuteChanged event thủ công
        /// </summary>
        public void RaiseCanExecuteChanged()
        {
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>
    /// Generic RelayCommand với tham số
    /// </summary>
    /// <typeparam name="T">Kiểu tham số</typeparam>
    public class RelayCommand<T> : ICommand
    {
        private readonly Action<T?> _execute;
        private readonly Func<T?, bool>? _canExecute;

        /// <summary>
        /// Khởi tạo RelayCommand với tham số
        /// </summary>
        /// <param name="execute">Action thực thi với tham số</param>
        /// <param name="canExecute">Function kiểm tra với tham số</param>
        public RelayCommand(Action<T?> execute, Func<T?, bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        /// <summary>
        /// Event được raise khi CanExecute thay đổi
        /// </summary>
        public event EventHandler? CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        /// <summary>
        /// Kiểm tra command có thể thực thi không
        /// </summary>
        /// <param name="parameter">Tham số</param>
        /// <returns>True nếu có thể thực thi</returns>
        public bool CanExecute(object? parameter)
        {
            return _canExecute?.Invoke((T?)parameter) ?? true;
        }

        /// <summary>
        /// Thực thi command
        /// </summary>
        /// <param name="parameter">Tham số</param>
        public void Execute(object? parameter)
        {
            _execute((T?)parameter);
        }

        /// <summary>
        /// Raise CanExecuteChanged event thủ công
        /// </summary>
        public void RaiseCanExecuteChanged()
        {
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
