using System;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Infrastructure.Utils
{
    /// <summary>
    /// Windows API helper for text selection and manipulation
    /// Provides reliable text operations without SendKeys
    /// </summary>
    public static class WindowsApiHelper
    {
        private static ILogger? _logger;

        public static void SetLogger(ILogger logger)
        {
            _logger = logger;
        }

        #region Windows API Declarations

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr GetFocus();

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

        [DllImport("user32.dll")]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetParent(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr ChildWindowFromPoint(IntPtr hWndParent, POINT Point);

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT Point);

        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, uint Msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, uint Msg, int wParam, StringBuilder lParam);

        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, uint Msg, int wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        public static extern short GetKeyState(int nVirtKey);

        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("user32.dll")]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        #endregion

        #region Constants

        // Window Messages
        public const uint WM_GETTEXT = 0x000D;
        public const uint WM_GETTEXTLENGTH = 0x000E;
        public const uint WM_SETTEXT = 0x000C;
        public const uint WM_COPY = 0x0301;
        public const uint WM_PASTE = 0x0302;
        public const uint WM_CUT = 0x0300;
        public const uint WM_CLEAR = 0x0303;

        // Edit Control Messages
        public const uint EM_GETSEL = 0x00B0;
        public const uint EM_SETSEL = 0x00B1;
        public const uint EM_GETSELTEXT = 0x00B2;
        public const uint EM_REPLACESEL = 0x00C2;
        public const uint EM_GETLINECOUNT = 0x00BA;
        public const uint EM_GETLINE = 0x00C4;

        // Rich Edit Messages
        public const uint EM_GETTEXTRANGE = 0x043B;
        public const uint EM_SETTEXTEX = 0x0461;

        // Virtual Key Codes
        public const int VK_CONTROL = 0x11;
        public const int VK_SHIFT = 0x10;
        public const int VK_MENU = 0x12; // Alt key

        // Key Event Flags
        public const uint KEYEVENTF_KEYUP = 0x0002;

        // GetWindow Constants
        public const uint GW_CHILD = 5;
        public const uint GW_HWNDNEXT = 2;

        #endregion

        #region Structures

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct TEXTRANGE
        {
            public CHARRANGE chrg;
            public IntPtr lpstrText;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct CHARRANGE
        {
            public int cpMin;
            public int cpMax;
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Get window title for logging purposes
        /// </summary>
        public static string GetWindowTitle(IntPtr hWnd)
        {
            try
            {
                int length = GetWindowTextLength(hWnd);
                if (length == 0) return "[No Title]";

                StringBuilder sb = new StringBuilder(length + 1);
                GetWindowText(hWnd, sb, sb.Capacity);
                return sb.ToString();
            }
            catch
            {
                return "[Error Getting Title]";
            }
        }

        /// <summary>
        /// Check if a window handle is valid
        /// </summary>
        public static bool IsValidWindow(IntPtr hWnd)
        {
            return hWnd != IntPtr.Zero && hWnd != new IntPtr(-1);
        }

        /// <summary>
        /// Log window information for debugging
        /// </summary>
        public static void LogWindowInfo(IntPtr hWnd, string context)
        {
            if (_logger == null) return;

            try
            {
                string title = GetWindowTitle(hWnd);
                _logger.LogDebug("🪟 WINDOW INFO [{Context}]: Handle=0x{Handle:X}, Title='{Title}'", 
                    context, hWnd.ToInt64(), title);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error logging window info for context: {Context}", context);
            }
        }

        #endregion
    }
}
