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



        // Events (migrated from 3old)
        public event Action<int, bool>? KeyEvent;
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
                DebugMessage?.Invoke($"✅ Keyboard hook stopped. Events: {_totalKeyEvents}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping keyboard hook");
                DebugMessage?.Invoke($"❌ Error stopping keyboard hook: {ex.Message}");
            }
        }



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

                    // DEBUG: Log all key events for troubleshooting (especially VK_255 Fn key)
                    if (vkCode == 255 || vkCode == 231) // Log Fn key and mystery VK_231
                    {
                        _logger.LogInformation("🔍 SPECIAL HOOK: Key event - VK={VK} (0x{VK:X2}), Direction={Direction}, nCode={nCode}",
                            vkCode, vkCode, isKeyDown ? "DOWN" : (isKeyUp ? "UP" : "OTHER"), nCode);
                    }
                    _logger.LogDebug("🔍 HOOK: Key event - VK={VK} (0x{VK:X2}), Direction={Direction}, nCode={nCode}",
                        vkCode, vkCode, isKeyDown ? "DOWN" : (isKeyUp ? "UP" : "OTHER"), nCode);

                    // Normal processing
                    if (isKeyDown || isKeyUp)
                    {
                        HandleKeyEvent(vkCode, isKeyDown);

                        // DEBUG: Log current pressed keys state
                        if (isKeyDown)
                        {
                            _logger.LogDebug("🔍 PRESSED KEYS: Added {VK}, Total pressed: [{Keys}]",
                                vkCode, string.Join(", ", _pressedKeys));
                        }
                        else
                        {
                            _logger.LogDebug("🔍 PRESSED KEYS: Removed {VK}, Remaining: [{Keys}]",
                                vkCode, string.Join(", ", _pressedKeys));
                        }
                    }

                    // Fire event for normal mode
                    _logger.LogDebug("🔍 FIRING EVENT: KeyEvent?.Invoke({VK}, {Direction})", vkCode, isKeyDown);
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
