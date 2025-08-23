using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using AutoTrans.Core.Models;

namespace AutoTrans.Infrastructure.Utils
{
    /// <summary>
    /// Global Keyboard Hook (migrated from 3old enterprise implementation)
    /// Low-level Windows API keyboard hook với cross-laptop compatibility
    /// </summary>
    public class GlobalKeyboardHook : IDisposable
    {
        private readonly ILogger _logger;

        // Windows API constants (migrated from 3old)
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        // Windows API imports (migrated from 3old)
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        // Hook delegate
        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        // Hook state (migrated from 3old)
        private LowLevelKeyboardProc? _proc;
        private IntPtr _hookID = IntPtr.Zero;
        private bool _isHookActive = false;
        private bool _isDisposed = false;

        // Key tracking (migrated from 3old)
        private readonly HashSet<int> _pressedKeys = new();
        private readonly Dictionary<int, DateTime> _keyPressTimes = new();
        private int _totalKeyEvents = 0;

        // Fn key learning (migrated from 3old)
        private bool _isFnKeyLearning = false;
        private int? _learnedFnKey = null;
        private int _fnKeyDetections = 0;

        // Fn key candidates (migrated from 3old - cross-laptop compatibility)
        private readonly HashSet<int> _fnKeyCandidates = new()
        {
            255,    // Most common Fn key code
            0xFF,   // Alternative representation
            0x5B,   // Left Windows key (sometimes mapped to Fn)
            0x5C,   // Right Windows key (sometimes mapped to Fn)
            0x12,   // Alt key (some laptops)
            0x11,   // Ctrl key (some laptops)
            0x14,   // Caps Lock (some laptops remap)
            0x91,   // Scroll Lock (some laptops)
            0x90,   // Num Lock (some laptops)
            0x13,   // Pause key (some laptops)
            0x2C,   // Print Screen (some laptops)
            0x2D,   // Insert (some laptops)
            0x2E,   // Delete (some laptops)
            0x23,   // End (some laptops)
            0x24,   // Home (some laptops)
            0x21,   // Page Up (some laptops)
            0x22,   // Page Down (some laptops)
            0x87,   // F23 (some laptops use function keys)
            0x88,   // F24 (some laptops use function keys)
        };

        // Events (migrated from 3old)
        public event Action<int, bool>? KeyEvent;
        public event Action<int>? FnKeyDetected;
        public event Action<string>? DebugMessage;

        public GlobalKeyboardHook(ILogger logger)
        {
            _logger = logger;
            _proc = HookCallback;
        }

        /// <summary>
        /// Start global keyboard hook (migrated from 3old)
        /// </summary>
        public bool StartHook()
        {
            try
            {
                if (_isHookActive || _isDisposed)
                {
                    _logger.LogWarning("Hook already active or disposed");
                    return false;
                }

                _logger.LogInformation("Starting global keyboard hook...");

                using (var curProcess = Process.GetCurrentProcess())
                using (var curModule = curProcess.MainModule)
                {
                    if (curModule?.ModuleName == null)
                    {
                        _logger.LogError("Cannot get current module name");
                        return false;
                    }

                    _hookID = SetWindowsHookEx(
                        WH_KEYBOARD_LL,
                        _proc!,
                        GetModuleHandle(curModule.ModuleName),
                        0);
                }

                if (_hookID == IntPtr.Zero)
                {
                    var error = Marshal.GetLastWin32Error();
                    _logger.LogError("Failed to install keyboard hook. Error: {Error}", error);
                    return false;
                }

                _isHookActive = true;
                _logger.LogInformation("✅ Global keyboard hook started successfully");
                DebugMessage?.Invoke("🚀 Global keyboard hook started");

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting keyboard hook");
                DebugMessage?.Invoke($"❌ Error starting keyboard hook: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Stop global keyboard hook (migrated from 3old)
        /// </summary>
        public void StopHook()
        {
            try
            {
                if (!_isHookActive)
                {
                    _logger.LogWarning("Hook not active");
                    return;
                }

                _logger.LogInformation("Stopping global keyboard hook...");

                if (_hookID != IntPtr.Zero)
                {
                    UnhookWindowsHookEx(_hookID);
                    _hookID = IntPtr.Zero;
                }

                _isHookActive = false;
                _pressedKeys.Clear();
                _keyPressTimes.Clear();

                _logger.LogInformation("✅ Global keyboard hook stopped");
                DebugMessage?.Invoke($"✅ Keyboard hook stopped. Events: {_totalKeyEvents}, Fn: {_fnKeyDetections}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping keyboard hook");
                DebugMessage?.Invoke($"❌ Error stopping keyboard hook: {ex.Message}");
            }
        }

        /// <summary>
        /// Start Fn key learning mode (migrated from 3old)
        /// </summary>
        public void StartFnKeyLearning()
        {
            _logger.LogInformation("Starting Fn key learning mode...");
            _isFnKeyLearning = true;
            _learnedFnKey = null;
            _pressedKeys.Clear();
            _keyPressTimes.Clear();
            
            DebugMessage?.Invoke("🔍 Fn key learning started. Press Fn key on your laptop...");
        }

        /// <summary>
        /// Stop Fn key learning mode (migrated from 3old)
        /// </summary>
        public void StopFnKeyLearning()
        {
            _logger.LogInformation("Stopping Fn key learning mode...");
            _isFnKeyLearning = false;
            
            DebugMessage?.Invoke("🔍 Fn key learning stopped");
        }

        /// <summary>
        /// Get learned Fn key (migrated from 3old)
        /// </summary>
        public int? GetLearnedFnKey() => _learnedFnKey;

        /// <summary>
        /// Check if in learning mode (migrated from 3old)
        /// </summary>
        public bool IsLearningMode => _isFnKeyLearning;

        /// <summary>
        /// Low-level keyboard hook callback (migrated from 3old)
        /// </summary>
        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0)
                {
                    int vkCode = Marshal.ReadInt32(lParam);
                    bool isKeyDown = wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN;
                    bool isKeyUp = wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP;

                    _totalKeyEvents++;

                    // DEBUG: Log all key events during learning
                    if (_isFnKeyLearning)
                    {
                        _logger.LogInformation("🔍 FN LEARNING: Key event - VK={VK} (0x{VK:X2}), Down={Down}", vkCode, vkCode, isKeyDown);
                        DebugMessage?.Invoke($"🔍 KEY EVENT: {vkCode} (0x{vkCode:X2}) {(isKeyDown ? "DOWN" : "UP")}");
                    }

                    // HYBRID SOLUTION: Selective suppression per mode (migrated from 3old)
                    if (_isFnKeyLearning)
                    {
                        // Fn learning: Handle then suppress (prevent shortcuts)
                        if (isKeyDown || isKeyUp)
                        {
                            HandleKeyEvent(vkCode, isKeyDown);
                        }

                        if (isKeyDown)
                        {
                            HandleFnKeyLearning(vkCode);
                        }

                        // SUPPRESS - prevent shortcut execution during learning
                        _logger.LogDebug("🔒 Fn learning - event suppressed: VK={VK}", vkCode);
                        return (IntPtr)1; // Suppress event
                    }

                    // Normal processing
                    if (isKeyDown || isKeyUp)
                    {
                        HandleKeyEvent(vkCode, isKeyDown);
                    }

                    // Fire event for normal mode
                    KeyEvent?.Invoke(vkCode, isKeyDown);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in keyboard hook callback");
            }

            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        /// <summary>
        /// Handle key event tracking (migrated from 3old)
        /// </summary>
        private void HandleKeyEvent(int vkCode, bool isKeyDown)
        {
            if (isKeyDown)
            {
                _pressedKeys.Add(vkCode);
                _keyPressTimes[vkCode] = DateTime.UtcNow;
            }
            else
            {
                _pressedKeys.Remove(vkCode);
                _keyPressTimes.Remove(vkCode);
            }
        }

        /// <summary>
        /// Handle Fn key learning logic (migrated from 3old)
        /// </summary>
        private void HandleFnKeyLearning(int vkCode)
        {
            try
            {
                // DEBUG: Log all keys being checked
                _logger.LogInformation("🔍 FN CHECK: Checking key {KeyCode} (0x{KeyCode:X2}) - IsCandidate={IsCandidate}",
                    vkCode, vkCode, _fnKeyCandidates.Contains(vkCode));

                // Check if this could be an Fn key
                if (_fnKeyCandidates.Contains(vkCode))
                {
                    _logger.LogInformation("🎯 FN CANDIDATE: Detected candidate key {KeyCode} (0x{KeyCode:X2})", vkCode, vkCode);
                    DebugMessage?.Invoke($"🎯 FN CANDIDATE: {vkCode} (0x{vkCode:X2}) - {GetKeyName(vkCode)}");

                    // Additional validation logic
                    if (IsLikelyFnKey(vkCode))
                    {
                        _learnedFnKey = vkCode;
                        _fnKeyDetections++;

                        _logger.LogInformation("✅ FN KEY LEARNED: {KeyCode} (0x{KeyCode:X2})", vkCode, vkCode);

                        FnKeyDetected?.Invoke(vkCode);
                        DebugMessage?.Invoke($"🎯 Fn key detected: {vkCode} (0x{vkCode:X2}) - {GetKeyName(vkCode)}");

                        // Auto-stop learning after successful detection
                        StopFnKeyLearning();
                    }
                }
                else
                {
                    // DEBUG: Log non-candidate keys
                    DebugMessage?.Invoke($"❌ NOT CANDIDATE: {vkCode} (0x{vkCode:X2})");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Fn key learning");
            }
        }

        /// <summary>
        /// Validate if key is likely Fn key (migrated from 3old)
        /// </summary>
        private bool IsLikelyFnKey(int vkCode)
        {
            // Simple validation - can be enhanced with more sophisticated logic
            return _fnKeyCandidates.Contains(vkCode);
        }

        /// <summary>
        /// Get key name for display (migrated from 3old)
        /// </summary>
        private string GetKeyName(int vkCode)
        {
            return vkCode switch
            {
                255 => "Fn", // 0xFF
                0x5B => "LWin",
                0x5C => "RWin",
                0x12 => "Alt",
                0x11 => "Ctrl",
                _ => $"Key_{vkCode}"
            };
        }

        /// <summary>
        /// Dispose resources (migrated from 3old)
        /// </summary>
        public void Dispose()
        {
            if (!_isDisposed)
            {
                StopHook();
                _isDisposed = true;
                _logger.LogInformation("GlobalKeyboardHook disposed");
            }
        }
    }
}
