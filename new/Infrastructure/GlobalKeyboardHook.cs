using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AutoTrans.Infrastructure
{
    /// <summary>
    /// Global Keyboard Hook for 4old - Enhanced version
    /// Low-level Windows API keyboard hook để detect tất cả phím
    /// </summary>
    public class GlobalKeyboardHook : IDisposable
    {
        private readonly ILogger<GlobalKeyboardHook> _logger;

        // Windows API constants
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        // Windows API imports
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

        // Hook state
        private LowLevelKeyboardProc? _proc;
        private IntPtr _hookID = IntPtr.Zero;
        private bool _isHookActive = false;
        private bool _isDisposed = false;

        // Key tracking
        private readonly HashSet<int> _pressedKeys = new();
        private readonly Dictionary<int, DateTime> _keyPressTimes = new();
        private int _totalKeyEvents = 0;

        // Events
        public event Action<int, bool>? KeyEvent;
        public event Action<string>? DebugMessage;

        public GlobalKeyboardHook(ILogger<GlobalKeyboardHook> logger)
        {
            _logger = logger;
            _proc = HookCallback;
        }

        /// <summary>
        /// Start global keyboard hook
        /// </summary>
        public bool StartHook()
        {
            try
            {
                if (_isHookActive || _isDisposed)
                {
                    _logger.LogWarning("🔗 HOOK: Hook already active or disposed");
                    return false;
                }

                _logger.LogInformation("🔗 HOOK: Starting global keyboard hook...");

                using (var curProcess = Process.GetCurrentProcess())
                using (var curModule = curProcess.MainModule)
                {
                    if (curModule?.ModuleName == null)
                    {
                        _logger.LogError("🔗 HOOK: Cannot get current module name");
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
                    _logger.LogError("🔗 HOOK: Failed to install keyboard hook. Error: {Error}", error);
                    return false;
                }

                _isHookActive = true;
                _logger.LogInformation("✅ HOOK: Global keyboard hook started successfully");
                DebugMessage?.Invoke("🔗 GlobalKeyboardHook started");
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔗 HOOK: Error starting keyboard hook");
                return false;
            }
        }

        /// <summary>
        /// Stop global keyboard hook
        /// </summary>
        public void StopHook()
        {
            try
            {
                if (_hookID != IntPtr.Zero)
                {
                    UnhookWindowsHookEx(_hookID);
                    _hookID = IntPtr.Zero;
                    _isHookActive = false;
                    _logger.LogInformation("🔗 HOOK: Global keyboard hook stopped");
                    DebugMessage?.Invoke("🔗 GlobalKeyboardHook stopped");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔗 HOOK: Error stopping keyboard hook");
            }
        }

        /// <summary>
        /// Hook callback - xử lý tất cả keyboard events
        /// </summary>
        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0)
                {
                    bool isKeyDown = wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN;
                    bool isKeyUp = wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP;

                    if (isKeyDown || isKeyUp)
                    {
                        int vkCode = Marshal.ReadInt32(lParam);
                        
                        // DEBUG: Log EVERY key event để debug
                        _logger.LogInformation("🔗 HOOK CALLBACK: vkCode={VkCode}, isKeyDown={IsKeyDown}", vkCode, isKeyDown);
                        
                        // Handle key event tracking
                        HandleKeyEvent(vkCode, isKeyDown);
                        
                        // Fire event for subscribers
                        KeyEvent?.Invoke(vkCode, isKeyDown);
                        
                        _totalKeyEvents++;
                        
                        if (_totalKeyEvents % 100 == 0)
                        {
                            _logger.LogDebug("🔗 HOOK: Processed {TotalEvents} keyboard events", _totalKeyEvents);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔗 HOOK: Error in hook callback");
            }

            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        /// <summary>
        /// Handle key event tracking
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
        /// Get currently pressed keys
        /// </summary>
        public HashSet<int> GetPressedKeys()
        {
            return new HashSet<int>(_pressedKeys);
        }

        /// <summary>
        /// Check if hook is active
        /// </summary>
        public bool IsHookActive => _isHookActive;

        /// <summary>
        /// Get total events processed
        /// </summary>
        public int TotalEventsProcessed => _totalKeyEvents;

        /// <summary>
        /// Dispose resources
        /// </summary>
        public void Dispose()
        {
            if (!_isDisposed)
            {
                StopHook();
                _isDisposed = true;
                _logger.LogInformation("🔗 HOOK: GlobalKeyboardHook disposed");
            }
        }
    }
}
