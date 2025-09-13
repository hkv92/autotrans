using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;

namespace autoTrans.Services
{
    /// <summary>
    /// Comprehensive test service for Global Keyboard Hooks in WinUI 3
    /// Tests all approaches used in AutoTrans WPF version
    /// </summary>
    public class GlobalHotkeyTestService
    {
        // Win32 API Constants
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint VK_T = 0x54; // T key

        // Win32 API Imports
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        public class HotkeyTestResult
        {
            public bool RegisterHotkeySuccess { get; set; }
            public bool LowLevelHookSuccess { get; set; }
            public bool WindowHandleSuccess { get; set; }
            public bool MessageLoopSuccess { get; set; }
            public string ErrorMessage { get; set; } = string.Empty;
            public string Details { get; set; } = string.Empty;
        }

        /// <summary>
        /// Test all Global Keyboard Hook approaches for WinUI 3 compatibility
        /// </summary>
        public static HotkeyTestResult TestAllApproaches()
        {
            var result = new HotkeyTestResult();
            var details = new System.Text.StringBuilder();

            try
            {
                // Test 1: RegisterHotKey API (GlobalHotkeyService approach)
                details.AppendLine("🔧 Testing RegisterHotKey API...");
                result.RegisterHotkeySuccess = TestRegisterHotkey(details);

                // Test 2: Low-Level Keyboard Hook (SmartPureHotkeyService approach)
                details.AppendLine("🔗 Testing Low-Level Keyboard Hook...");
                result.LowLevelHookSuccess = TestLowLevelHook(details);

                // Test 3: Window Handle Access (Required for both approaches)
                details.AppendLine("🖥️ Testing Window Handle Access...");
                result.WindowHandleSuccess = TestWindowHandle(details);

                // Test 4: Message Loop Integration (HybridHotkeyService approach)
                details.AppendLine("📨 Testing Message Loop Integration...");
                result.MessageLoopSuccess = TestMessageLoop(details);

                result.Details = details.ToString();
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                result.Details = details.ToString() + $"\n❌ FATAL ERROR: {ex.Message}";
            }

            return result;
        }

        private static bool TestRegisterHotkey(System.Text.StringBuilder details)
        {
            try
            {
                // Get WinUI 3 window handle
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
                if (hwnd == IntPtr.Zero)
                {
                    details.AppendLine("❌ RegisterHotkey: Cannot get window handle");
                    return false;
                }

                // Test RegisterHotKey API
                bool success = RegisterHotKey(hwnd, 999, MOD_CONTROL | MOD_SHIFT, VK_T);
                if (success)
                {
                    details.AppendLine("✅ RegisterHotkey: Successfully registered Ctrl+Shift+T");
                    UnregisterHotKey(hwnd, 999); // Cleanup
                    details.AppendLine("✅ RegisterHotkey: Successfully unregistered");
                    return true;
                }
                else
                {
                    var error = Marshal.GetLastWin32Error();
                    details.AppendLine($"❌ RegisterHotkey: Failed to register (Error: {error})");
                    return false;
                }
            }
            catch (Exception ex)
            {
                details.AppendLine($"❌ RegisterHotkey: Exception - {ex.Message}");
                return false;
            }
        }

        private static bool TestLowLevelHook(System.Text.StringBuilder details)
        {
            IntPtr hookId = IntPtr.Zero;
            try
            {
                // Create hook procedure
                var proc = new LowLevelKeyboardProc((nCode, wParam, lParam) =>
                {
                    return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
                });

                // Install low-level keyboard hook
                hookId = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle("user32"), 0);
                
                if (hookId != IntPtr.Zero)
                {
                    details.AppendLine("✅ LowLevelHook: Successfully installed keyboard hook");
                    return true;
                }
                else
                {
                    var error = Marshal.GetLastWin32Error();
                    details.AppendLine($"❌ LowLevelHook: Failed to install hook (Error: {error})");
                    return false;
                }
            }
            catch (Exception ex)
            {
                details.AppendLine($"❌ LowLevelHook: Exception - {ex.Message}");
                return false;
            }
            finally
            {
                // Cleanup
                if (hookId != IntPtr.Zero)
                {
                    UnhookWindowsHookEx(hookId);
                    details.AppendLine("✅ LowLevelHook: Successfully uninstalled hook");
                }
            }
        }

        private static bool TestWindowHandle(System.Text.StringBuilder details)
        {
            try
            {
                // Test WinUI 3 window handle access
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
                if (hwnd != IntPtr.Zero)
                {
                    details.AppendLine($"✅ WindowHandle: Successfully got handle (0x{hwnd:X})");
                    return true;
                }
                else
                {
                    details.AppendLine("❌ WindowHandle: Got null handle");
                    return false;
                }
            }
            catch (Exception ex)
            {
                details.AppendLine($"❌ WindowHandle: Exception - {ex.Message}");
                return false;
            }
        }

        private static bool TestMessageLoop(System.Text.StringBuilder details)
        {
            try
            {
                // Test if we can access WinUI 3 message loop
                var dispatcher = App.MainWindow?.DispatcherQueue;
                if (dispatcher != null)
                {
                    details.AppendLine("✅ MessageLoop: DispatcherQueue accessible");
                    
                    // Test if we can dispatch to UI thread
                    bool dispatchSuccess = false;
                    dispatcher.TryEnqueue(() => { dispatchSuccess = true; });
                    
                    // Give it a moment
                    System.Threading.Thread.Sleep(10);
                    
                    if (dispatchSuccess)
                    {
                        details.AppendLine("✅ MessageLoop: UI thread dispatch successful");
                        return true;
                    }
                    else
                    {
                        details.AppendLine("❌ MessageLoop: UI thread dispatch failed");
                        return false;
                    }
                }
                else
                {
                    details.AppendLine("❌ MessageLoop: DispatcherQueue not accessible");
                    return false;
                }
            }
            catch (Exception ex)
            {
                details.AppendLine($"❌ MessageLoop: Exception - {ex.Message}");
                return false;
            }
        }
    }
}
