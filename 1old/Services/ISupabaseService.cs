using AutoTrans.POC.Models;

namespace AutoTrans.POC.Services
{
    /// <summary>
    /// Interface cho Database POC - Test async operations
    /// </summary>
    public interface ISupabaseService
    {
        /// <summary>
        /// Async login - test UI blocking resolution
        /// </summary>
        Task<LoginResult> LoginAsync(string email, string password);
        
        /// <summary>
        /// Async register - test concurrent operations
        /// </summary>
        Task<LoginResult> RegisterAsync(string email, string password, string fullName);
        
        /// <summary>
        /// Test multiple concurrent database calls
        /// </summary>
        Task<User?> GetUserAsync(int userId);
        
        /// <summary>
        /// Test error handling và timeout
        /// </summary>
        Task<bool> TestConnectionAsync();
    }
}
