namespace AutoTrans.POC.Models
{
    /// <summary>
    /// Result model cho Database POC login operations
    /// </summary>
    public class LoginResult
    {
        public bool IsSuccess { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public User? User { get; set; }

        public static LoginResult Success(User user)
        {
            return new LoginResult
            {
                IsSuccess = true,
                User = user
            };
        }

        public static LoginResult Failure(string errorMessage)
        {
            return new LoginResult
            {
                IsSuccess = false,
                ErrorMessage = errorMessage
            };
        }
    }
}
