using AutoTrans.POC.Models;
using AutoTrans.POC.Utils;

namespace AutoTrans.POC.Services
{
    /// <summary>
    /// WEEK 1 IMPLEMENTATION: Real Global Keyboard Service
    /// Wraps GlobalKeyboardHook và provides service interface
    /// </summary>
    public class GlobalKeyboardService : IGlobalKeyboardService, IDisposable
    {
        private readonly GlobalKeyboardHook _hook;
        private bool _isDisposed = false;

        public GlobalKeyboardService()
        {
            _hook = new GlobalKeyboardHook();
            
            // Wire up events from hook to service interface
            GlobalKeyboardHook.KeyPressed += OnKeyPressed;
            GlobalKeyboardHook.FnKeyPressed += OnFnKeyPressed;
            GlobalKeyboardHook.DebugMessage += OnDebugMessage;
        }

        #region Events

        public event Action<GlobalKeyboardHook.KeyPressInfo>? KeyPressed;
        public event Action<GlobalKeyboardHook.FnKeyInfo>? FnKeyDetected;
        public event Action<string>? DebugMessage;

        #endregion

        #region Event Handlers

        private void OnKeyPressed(GlobalKeyboardHook.KeyPressInfo keyInfo)
        {
            KeyPressed?.Invoke(keyInfo);
        }

        private void OnFnKeyPressed(GlobalKeyboardHook.FnKeyInfo fnInfo)
        {
            FnKeyDetected?.Invoke(fnInfo);
        }

        private void OnDebugMessage(string message)
        {
            DebugMessage?.Invoke(message);
        }

        #endregion

        #region IGlobalKeyboardService Implementation

        public bool StartHook()
        {
            return _hook.StartHook();
        }

        public void StopHook()
        {
            _hook.StopHook();
        }

        public bool IsFnKeySupported()
        {
            // For POC, we'll test this by trying to start the hook
            return true; // Will be validated during actual testing
        }

        public string GetLaptopBrand()
        {
            try
            {
                return Environment.GetEnvironmentVariable("COMPUTERNAME") ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        public async Task SaveKeyMappingAsync(KeyLearningInfo keyInfo)
        {
            // TODO: Implement key mapping persistence
            await Task.Run(() =>
            {
                // For POC, just log the mapping
                System.Diagnostics.Debug.WriteLine($"Saving key mapping: {keyInfo.KeyName} (VK:{keyInfo.VirtualKeyCode})");
            });
        }

        public async Task<List<KeyLearningInfo>> LoadKeyMappingsAsync()
        {
            // TODO: Implement key mapping loading
            return await Task.Run(() =>
            {
                // For POC, return empty list
                return new List<KeyLearningInfo>();
            });
        }

        #endregion

        #region Dispose

        public void Dispose()
        {
            if (!_isDisposed)
            {
                // Unsubscribe from events
                GlobalKeyboardHook.KeyPressed -= OnKeyPressed;
                GlobalKeyboardHook.FnKeyPressed -= OnFnKeyPressed;
                GlobalKeyboardHook.DebugMessage -= OnDebugMessage;
                
                // Dispose hook
                _hook?.Dispose();
                
                _isDisposed = true;
            }
            GC.SuppressFinalize(this);
        }

        #endregion
    }
}
