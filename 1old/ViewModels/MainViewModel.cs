using CommunityToolkit.Mvvm.Input;
using AutoTrans.POC.Services;
using AutoTrans.POC.Models;
using System.Windows.Input;

namespace AutoTrans.POC.ViewModels
{
    /// <summary>
    /// Main ViewModel cho POC testing
    /// Combine cả Database và Fn Key POCs
    /// </summary>
    public class MainViewModel : BaseViewModel
    {
        private readonly ISupabaseService _supabaseService;
        private readonly IGlobalKeyboardService _keyboardService;
        
        private string _email = string.Empty;
        private string _password = string.Empty;
        private User? _currentUser;
        private bool _isKeyboardHookActive;

        public MainViewModel(ISupabaseService supabaseService, IGlobalKeyboardService keyboardService)
        {
            _supabaseService = supabaseService;
            _keyboardService = keyboardService;
            
            // Initialize commands
            LoginCommand = new AsyncRelayCommand(LoginAsync);
            StartKeyLearningCommand = new AsyncRelayCommand(StartKeyLearningAsync);
            StopKeyLearningCommand = new RelayCommand(StopKeyLearning);
            TestConcurrentOperationsCommand = new AsyncRelayCommand(TestConcurrentOperationsAsync);
        }

        #region Properties

        public string Email
        {
            get => _email;
            set => SetProperty(ref _email, value);
        }

        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        public User? CurrentUser
        {
            get => _currentUser;
            set => SetProperty(ref _currentUser, value);
        }

        public bool IsKeyboardHookActive
        {
            get => _isKeyboardHookActive;
            set => SetProperty(ref _isKeyboardHookActive, value);
        }

        #endregion

        #region Commands

        public IAsyncRelayCommand LoginCommand { get; }
        public IAsyncRelayCommand StartKeyLearningCommand { get; }
        public IRelayCommand StopKeyLearningCommand { get; }
        public IAsyncRelayCommand TestConcurrentOperationsCommand { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Test Database POC - Async login without UI blocking
        /// </summary>
        private async Task LoginAsync()
        {
            try
            {
                IsLoading = true;
                ClearMessages();
                StatusMessage = "Đang đăng nhập...";

                // Simulate 2-3s database call để test UI blocking
                var result = await _supabaseService.LoginAsync(Email, Password);

                if (result.IsSuccess)
                {
                    CurrentUser = result.User;
                    StatusMessage = $"Đăng nhập thành công! Chào {result.User?.FullName}";
                }
                else
                {
                    ErrorMessage = result.ErrorMessage;
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Lỗi đăng nhập: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// Test Fn Key POC - Start keyboard hook
        /// </summary>
        private async Task StartKeyLearningAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = "Đang khởi động keyboard hook...";

                await Task.Run(() =>
                {
                    var success = _keyboardService.StartHook();
                    IsKeyboardHookActive = success;
                });

                if (IsKeyboardHookActive)
                {
                    StatusMessage = "Keyboard hook active. Nhấn Fn key để test...";
                }
                else
                {
                    ErrorMessage = "Không thể khởi động keyboard hook";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Lỗi keyboard hook: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// Stop keyboard hook
        /// </summary>
        private void StopKeyLearning()
        {
            _keyboardService.StopHook();
            IsKeyboardHookActive = false;
            StatusMessage = "Keyboard hook đã dừng";
        }

        /// <summary>
        /// Test concurrent database operations
        /// </summary>
        private async Task TestConcurrentOperationsAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = "Testing concurrent operations...";

                // Test multiple concurrent database calls
                var tasks = new List<Task>
                {
                    _supabaseService.TestConnectionAsync(),
                    _supabaseService.GetUserAsync(1),
                    _supabaseService.GetUserAsync(2),
                    _supabaseService.TestConnectionAsync()
                };

                await Task.WhenAll(tasks);
                StatusMessage = "Concurrent operations completed successfully!";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Concurrent operations failed: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        #endregion
    }
}
