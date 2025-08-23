using AutoTrans.POC.Models;
using AutoTrans.POC.Utils;

namespace AutoTrans.POC.Services
{
    /// <summary>
    /// Interface cho Fn Key Learning POC - WEEK 1 REAL IMPLEMENTATION
    /// Test P/Invoke Windows API với real Fn key detection
    /// </summary>
    public interface IGlobalKeyboardService
    {
        /// <summary>
        /// Event khi detect được key press với detailed info
        /// </summary>
        event Action<GlobalKeyboardHook.KeyPressInfo> KeyPressed;

        /// <summary>
        /// Event khi detect được Fn key specifically
        /// </summary>
        event Action<GlobalKeyboardHook.FnKeyInfo> FnKeyDetected;

        /// <summary>
        /// Event cho debug messages
        /// </summary>
        event Action<string> DebugMessage;
        
        /// <summary>
        /// Start global keyboard hook
        /// </summary>
        bool StartHook();
        
        /// <summary>
        /// Stop global keyboard hook
        /// </summary>
        void StopHook();
        
        /// <summary>
        /// Check if Fn key detection is working
        /// </summary>
        bool IsFnKeySupported();
        
        /// <summary>
        /// Get laptop brand cho compatibility testing
        /// </summary>
        string GetLaptopBrand();
        
        /// <summary>
        /// Save learned key mapping
        /// </summary>
        Task SaveKeyMappingAsync(KeyLearningInfo keyInfo);
        
        /// <summary>
        /// Load saved key mappings
        /// </summary>
        Task<List<KeyLearningInfo>> LoadKeyMappingsAsync();
    }
}
