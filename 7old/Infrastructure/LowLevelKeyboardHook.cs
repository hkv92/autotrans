using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Infrastructure
{
    /// <summary>
    /// Low-Level Keyboard Hook để capture tất cả phím đặc biệt
    /// Kết hợp với WPF KeyDown để có coverage 100%
    /// </summary>
    public class LowLevelKeyboardHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;

        private readonly ILogger<LowLevelKeyboardHook> _logger;
        private LowLevelKeyboardProc _proc = HookCallback;
        private IntPtr _hookID = IntPtr.Zero;
        private static LowLevelKeyboardHook? _instance;

        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        public event EventHandler<LowLevelKeyEventArgs>? KeyDown;

        public LowLevelKeyboardHook(ILogger<LowLevelKeyboardHook> logger)
        {
            _logger = logger;
            _instance = this;
        }

        public void StartHook()
        {
            if (_hookID != IntPtr.Zero)
            {
                _logger.LogWarning("🔗 HOOK: Hook đã được khởi tạo rồi");
                return;
            }

            _hookID = SetHook(_proc);
            if (_hookID != IntPtr.Zero)
            {
                _logger.LogInformation("🔗 HOOK: Low-Level Keyboard Hook started successfully");
            }
            else
            {
                _logger.LogError("🔗 HOOK: Failed to start Low-Level Keyboard Hook");
            }
        }

        public void StopHook()
        {
            if (_hookID != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookID);
                _hookID = IntPtr.Zero;
                _logger.LogInformation("🔗 HOOK: Low-Level Keyboard Hook stopped");
            }
        }

        private IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using Process curProcess = Process.GetCurrentProcess();
            using ProcessModule? curModule = curProcess.MainModule;
            
            if (curModule?.ModuleName == null)
            {
                _logger.LogError("🔗 HOOK: Cannot get current module name");
                return IntPtr.Zero;
            }

            return SetWindowsHookEx(WH_KEYBOARD_LL, proc,
                GetModuleHandle(curModule.ModuleName), 0);
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
            {
                try
                {
                    int vkCode = Marshal.ReadInt32(lParam);
                    _instance?.OnKeyDown(vkCode);
                }
                catch (Exception ex)
                {
                    _instance?._logger.LogError(ex, "🔗 HOOK: Error in hook callback");
                }
            }

            return CallNextHookEx(_instance?._hookID ?? IntPtr.Zero, nCode, wParam, lParam);
        }

        private void OnKeyDown(int vkCode)
        {
            try
            {
                var args = new LowLevelKeyEventArgs(vkCode);
                KeyDown?.Invoke(this, args);
                
                _logger.LogDebug("🔗 HOOK: Captured VK_{VkCode:X2}", vkCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔗 HOOK: Error processing key VK_{VkCode:X2}", vkCode);
            }
        }

        public void Dispose()
        {
            StopHook();
            _instance = null;
        }

        #region Win32 API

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

    public class LowLevelKeyEventArgs : EventArgs
    {
        public int VirtualKeyCode { get; }
        public string KeyName { get; }

        public LowLevelKeyEventArgs(int vkCode)
        {
            VirtualKeyCode = vkCode;
            KeyName = GetVirtualKeyName(vkCode);
        }

        private static string GetVirtualKeyName(int vkCode)
        {
            // Comprehensive VK mapping cho tất cả phím đặc biệt
            return vkCode switch
            {
                // Media Keys - hiển thị Phím + mã
                0xAD => "Phím 173", // VolumeMute
                0xAE => "Phím 174", // VolumeDown
                0xAF => "Phím 175", // VolumeUp
                0xB0 => "Phím 176", // NextTrack
                0xB1 => "Phím 177", // PrevTrack
                0xB2 => "Phím 178", // MediaStop
                0xB3 => "Phím 179", // PlayPause

                // Browser Keys - hiển thị Phím + mã
                0xA6 => "Phím 166", // BrowserBack
                0xA7 => "Phím 167", // BrowserForward
                0xA8 => "Phím 168", // BrowserRefresh
                0xA9 => "Phím 169", // BrowserStop
                0xAA => "Phím 170", // BrowserSearch
                0xAB => "Phím 171", // BrowserFavorites
                0xAC => "Phím 172", // BrowserHome

                // Application Keys - hiển thị Phím + mã
                0xB4 => "Phím 180", // LaunchMail
                0xB5 => "Phím 181", // LaunchMediaSelect
                0xB6 => "Phím 182", // LaunchApp1
                0xB7 => "Phím 183", // LaunchApp2

                // Special Keys - hiển thị Phím + mã thay vì tên
                0xFF => "Phím 255", // Function key (hiển thị mã thay vì "Fn")
                0x5D => "Phím 93", // Context menu key (hiển thị mã thay vì "Apps")
                0x5F => "Phím 95", // Sleep key (hiển thị mã thay vì "Sleep")

                // Unknown special keys - hiển thị Phím + mã
                _ when vkCode >= 0x07 && vkCode <= 0x0F => $"Phím {vkCode}",
                _ when vkCode >= 0x16 && vkCode <= 0x19 => $"Phím {vkCode}",
                _ when vkCode >= 0x1A && vkCode <= 0x1F => $"Phím {vkCode}",
                _ when vkCode >= 0x3A && vkCode <= 0x40 => $"Phím {vkCode}",
                _ when vkCode >= 0x5E && vkCode <= 0x5F => $"Phím {vkCode}",
                _ when vkCode >= 0x88 && vkCode <= 0x8F => $"Phím {vkCode}",
                _ when vkCode >= 0x97 && vkCode <= 0x9F => $"Phím {vkCode}",
                _ when vkCode >= 0xB8 && vkCode <= 0xB9 => $"Phím {vkCode}",
                _ when vkCode >= 0xC1 && vkCode <= 0xD7 => $"Phím {vkCode}",
                _ when vkCode >= 0xD8 && vkCode <= 0xDA => $"Phím {vkCode}",
                _ when vkCode >= 0xE0 && vkCode <= 0xE2 => $"Phím {vkCode}",
                _ when vkCode >= 0xE3 && vkCode <= 0xE4 => $"Phím {vkCode}",
                _ when vkCode >= 0xE6 => $"Phím {vkCode}",

                // Default: return Phím + mã for any unmapped keys
                _ => $"Phím {vkCode}"
            };
        }
    }
}
