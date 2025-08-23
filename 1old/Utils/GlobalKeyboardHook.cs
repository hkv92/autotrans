using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AutoTrans.POC.Utils
{
    /// <summary>
    /// Global Keyboard Hook cho Fn Key Detection POC
    /// WEEK 1 IMPLEMENTATION: Real P/Invoke Windows API
    /// Test Fn key detection across different laptop brands
    /// </summary>
    public class GlobalKeyboardHook : IDisposable
    {
        #region Constants và P/Invoke Declarations

        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        // Fn key virtual codes - different laptops may use different codes
        private const int VK_FN = 255;           // Standard Fn key (0xFF)
        private const int VK_LWIN = 0x5B;        // Left Windows key (sometimes combined with Fn)
        private const int VK_RWIN = 0x5C;        // Right Windows key

        private LowLevelKeyboardProc _proc = HookCallback;
        private IntPtr _hookID = IntPtr.Zero;
        private static GlobalKeyboardHook? _instance;
        private static readonly object _lockObject = new object();

        // Statistics for POC validation
        private static int _totalKeyPresses = 0;
        private static int _fnKeyDetections = 0;
        private static DateTime _lastFnKeyPress = DateTime.MinValue;

        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        /// <summary>
        /// Event khi detect được key press với detailed info
        /// </summary>
        public static event Action<KeyPressInfo>? KeyPressed;

        /// <summary>
        /// Event khi detect được Fn key specifically
        /// </summary>
        public static event Action<FnKeyInfo>? FnKeyPressed;

        /// <summary>
        /// Event cho debugging - all key events
        /// </summary>
        public static event Action<string>? DebugMessage;

        #endregion

        #region Data Structures

        public struct KeyPressInfo
        {
            public int VirtualKeyCode { get; set; }
            public string KeyName { get; set; }
            public bool IsKeyDown { get; set; }
            public bool IsSystemKey { get; set; }
            public DateTime Timestamp { get; set; }
            public string LaptopBrand { get; set; }
        }

        public struct FnKeyInfo
        {
            public int VirtualKeyCode { get; set; }
            public DateTime Timestamp { get; set; }
            public string LaptopBrand { get; set; }
            public bool IsConfirmedFnKey { get; set; }
            public string DetectionMethod { get; set; }
        }

        #endregion

        #region Constructor và Initialization

        public GlobalKeyboardHook()
        {
            _instance = this;
            LogDebug("GlobalKeyboardHook initialized");
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Start global keyboard hook - WEEK 1 REAL IMPLEMENTATION
        /// </summary>
        public bool StartHook()
        {
            lock (_lockObject)
            {
                try
                {
                    if (_hookID != IntPtr.Zero)
                    {
                        LogDebug("Hook already active");
                        return true;
                    }

                    LogDebug("Starting global keyboard hook...");
                    _hookID = SetHook(_proc);

                    bool success = _hookID != IntPtr.Zero;
                    LogDebug($"Hook setup result: {(success ? "SUCCESS" : "FAILED")}");

                    if (success)
                    {
                        LogDebug($"Hook ID: {_hookID}");
                        LogDebug($"Laptop brand: {GetLaptopBrand()}");
                        LogDebug("Fn key detection active - press Fn key to test");
                    }

                    return success;
                }
                catch (Exception ex)
                {
                    LogDebug($"StartHook failed: {ex.Message}");
                    return false;
                }
            }
        }

        /// <summary>
        /// Stop global keyboard hook - WEEK 1 REAL IMPLEMENTATION
        /// </summary>
        public void StopHook()
        {
            lock (_lockObject)
            {
                try
                {
                    if (_hookID != IntPtr.Zero)
                    {
                        LogDebug("Stopping global keyboard hook...");
                        bool success = UnhookWindowsHookEx(_hookID);
                        LogDebug($"Unhook result: {(success ? "SUCCESS" : "FAILED")}");
                        _hookID = IntPtr.Zero;

                        // Log statistics
                        LogDebug($"Session stats - Total keys: {_totalKeyPresses}, Fn detections: {_fnKeyDetections}");
                        if (_fnKeyDetections > 0)
                        {
                            double successRate = (_fnKeyDetections * 100.0) / _totalKeyPresses;
                            LogDebug($"Fn key detection rate: {successRate:F2}%");
                        }
                    }
                    else
                    {
                        LogDebug("Hook was not active");
                    }
                }
                catch (Exception ex)
                {
                    LogDebug($"StopHook failed: {ex.Message}");
                }
            }
        }

        #endregion

        #region Private Methods

        private IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            try
            {
                LogDebug("Setting up low-level keyboard hook...");

                using (Process curProcess = Process.GetCurrentProcess())
                using (ProcessModule? curModule = curProcess.MainModule)
                {
                    if (curModule?.ModuleName != null)
                    {
                        LogDebug($"Module name: {curModule.ModuleName}");
                        IntPtr moduleHandle = GetModuleHandle(curModule.ModuleName);
                        LogDebug($"Module handle: {moduleHandle}");

                        IntPtr hookId = SetWindowsHookEx(WH_KEYBOARD_LL, proc, moduleHandle, 0);
                        LogDebug($"SetWindowsHookEx result: {hookId}");

                        return hookId;
                    }
                    else
                    {
                        LogDebug("Failed to get module name");
                    }
                }
            }
            catch (Exception ex)
            {
                LogDebug($"SetHook exception: {ex.Message}");
            }
            return IntPtr.Zero;
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0)
                {
                    int vkCode = Marshal.ReadInt32(lParam);
                    bool isKeyDown = (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN);
                    bool isSystemKey = (wParam == (IntPtr)WM_SYSKEYDOWN || wParam == (IntPtr)WM_SYSKEYUP);

                    _totalKeyPresses++;

                    // Create detailed key info
                    var keyInfo = new KeyPressInfo
                    {
                        VirtualKeyCode = vkCode,
                        KeyName = GetKeyName(vkCode),
                        IsKeyDown = isKeyDown,
                        IsSystemKey = isSystemKey,
                        Timestamp = DateTime.Now,
                        LaptopBrand = GetLaptopBrand()
                    };

                    // Trigger general key press event
                    KeyPressed?.Invoke(keyInfo);

                    // Check for Fn key specifically - multiple detection methods
                    if (isKeyDown && IsFnKey(vkCode))
                    {
                        _fnKeyDetections++;
                        _lastFnKeyPress = DateTime.Now;

                        var fnInfo = new FnKeyInfo
                        {
                            VirtualKeyCode = vkCode,
                            Timestamp = DateTime.Now,
                            LaptopBrand = GetLaptopBrand(),
                            IsConfirmedFnKey = true,
                            DetectionMethod = GetDetectionMethod(vkCode)
                        };

                        LogDebug($"🎯 FN KEY DETECTED! VK: {vkCode}, Method: {fnInfo.DetectionMethod}, Brand: {fnInfo.LaptopBrand}");
                        FnKeyPressed?.Invoke(fnInfo);
                    }

                    // Log interesting keys for debugging
                    if (isKeyDown && (vkCode == VK_FN || vkCode >= 0xF0))
                    {
                        LogDebug($"Key: {keyInfo.KeyName} (VK:{vkCode}) - {(isSystemKey ? "SYS" : "REG")}");
                    }
                }
            }
            catch (Exception ex)
            {
                LogDebug($"HookCallback error: {ex.Message}");
            }

            return CallNextHookEx(_instance?._hookID ?? IntPtr.Zero, nCode, wParam, lParam);
        }

        /// <summary>
        /// Check if virtual key code is Fn key - multiple detection methods
        /// </summary>
        private static bool IsFnKey(int vkCode)
        {
            // Method 1: Standard Fn key codes
            if (vkCode == VK_FN)
                return true;

            // Method 2: High range codes often used by Fn keys
            if (vkCode >= 0xF0 && vkCode <= 0xFF)
                return true;

            // Method 3: Laptop-specific codes
            string brand = GetLaptopBrand().ToLower();
            switch (brand)
            {
                case "hp":
                case "hewlett-packard":
                    return vkCode == 0xFF || vkCode == 0xF0;
                case "dell":
                    return vkCode == 0xFF || vkCode == 0xF1;
                case "lenovo":
                    return vkCode == 0xFF || vkCode == 0xF2;
                case "asus":
                    return vkCode == 0xFF || vkCode == 0xF3;
                default:
                    return vkCode == 0xFF;
            }
        }

        /// <summary>
        /// Get detection method used for Fn key
        /// </summary>
        private static string GetDetectionMethod(int vkCode)
        {
            if (vkCode == VK_FN) return "Standard VK_FN";
            if (vkCode >= 0xF0 && vkCode <= 0xFF) return $"High Range (0x{vkCode:X})";
            return $"Brand Specific (0x{vkCode:X})";
        }

        /// <summary>
        /// Get human-readable key name
        /// </summary>
        private static string GetKeyName(int vkCode)
        {
            switch (vkCode)
            {
                case VK_FN:
                    return "Fn";
                case VK_LWIN:
                    return "Left Win";
                case VK_RWIN:
                    return "Right Win";
                case 0x20:
                    return "Space";
                case 0x0D:
                    return "Enter";
                case 0x1B:
                    return "Escape";
                default:
                    if (vkCode >= 0x41 && vkCode <= 0x5A) // A-Z
                        return ((char)vkCode).ToString();
                    if (vkCode >= 0x30 && vkCode <= 0x39) // 0-9
                        return ((char)vkCode).ToString();
                    return $"VK_{vkCode:X}";
            }
        }

        /// <summary>
        /// Get laptop brand for compatibility testing
        /// </summary>
        private static string GetLaptopBrand()
        {
            try
            {
                // Simplified - just return computer name for now
                return Environment.GetEnvironmentVariable("COMPUTERNAME") ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        /// <summary>
        /// Log debug message
        /// </summary>
        private static void LogDebug(string message)
        {
            string logMessage = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
            Debug.WriteLine(logMessage);
            DebugMessage?.Invoke(logMessage);
        }

        public void Dispose()
        {
            StopHook();
            GC.SuppressFinalize(this);
        }

        #endregion

        #region P/Invoke Declarations

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook,
            LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode,
            IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        #endregion
    }
}
