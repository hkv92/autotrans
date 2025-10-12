using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace cutV.Commands
{
    /// <summary>
    /// Async Command cho các tác vụ bất đồng bộ
    /// </summary>
    public class AsyncCommand : ICommand
    {
        private readonly Func<Task> _execute;
        private readonly Func<bool>? _canExecute;
        private bool _isExecuting;

        /// <summary>
        /// Khởi tạo AsyncCommand
        /// </summary>
        /// <param name="execute">Async function thực thi</param>
        /// <param name="canExecute">Function kiểm tra có thể thực thi không</param>
        public AsyncCommand(Func<Task> execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        /// <summary>
        /// Command có đang thực thi không
        /// </summary>
        public bool IsExecuting
        {
            get => _isExecuting;
            private set
            {
                _isExecuting = value;
                RaiseCanExecuteChanged();
            }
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
        /// <returns>True nếu có thể thực thi và không đang thực thi</returns>
        public bool CanExecute(object? parameter)
        {
            return !IsExecuting && (_canExecute?.Invoke() ?? true);
        }

        /// <summary>
        /// Thực thi command bất đồng bộ
        /// </summary>
        /// <param name="parameter">Tham số (không sử dụng)</param>
        public async void Execute(object? parameter)
        {
            if (IsExecuting) return;

            try
            {
                IsExecuting = true;
                await _execute();
            }
            catch (Exception ex)
            {
                // Log exception hoặc handle error
                System.Diagnostics.Debug.WriteLine($"AsyncCommand Error: {ex.Message}");
                throw;
            }
            finally
            {
                IsExecuting = false;
            }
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
    /// Generic AsyncCommand với tham số
    /// </summary>
    /// <typeparam name="T">Kiểu tham số</typeparam>
    public class AsyncCommand<T> : ICommand
    {
        private readonly Func<T?, Task> _execute;
        private readonly Func<T?, bool>? _canExecute;
        private bool _isExecuting;

        /// <summary>
        /// Khởi tạo AsyncCommand với tham số
        /// </summary>
        /// <param name="execute">Async function thực thi với tham số</param>
        /// <param name="canExecute">Function kiểm tra với tham số</param>
        public AsyncCommand(Func<T?, Task> execute, Func<T?, bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        /// <summary>
        /// Command có đang thực thi không
        /// </summary>
        public bool IsExecuting
        {
            get => _isExecuting;
            private set
            {
                _isExecuting = value;
                RaiseCanExecuteChanged();
            }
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
        /// <returns>True nếu có thể thực thi và không đang thực thi</returns>
        public bool CanExecute(object? parameter)
        {
            return !IsExecuting && (_canExecute?.Invoke((T?)parameter) ?? true);
        }

        /// <summary>
        /// Thực thi command bất đồng bộ
        /// </summary>
        /// <param name="parameter">Tham số</param>
        public async void Execute(object? parameter)
        {
            if (IsExecuting) return;

            try
            {
                IsExecuting = true;
                await _execute((T?)parameter);
            }
            catch (Exception ex)
            {
                // Log exception hoặc handle error
                System.Diagnostics.Debug.WriteLine($"AsyncCommand Error: {ex.Message}");
                throw;
            }
            finally
            {
                IsExecuting = false;
            }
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
