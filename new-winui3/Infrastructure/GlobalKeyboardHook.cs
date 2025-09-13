using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace autoTrans.Infrastructure;

/// <summary>
/// Global Keyboard Hook - WinUI 3 version migrated from WPF
/// Low-level keyboard hook using Win32 APIs
/// </summary>
public class GlobalKeyboardHook : IDisposable
{
    private readonly ILogger<GlobalKeyboardHook> _logger;
    private readonly LowLevelKeyboardProc _proc;
    
    // Hook state
    private IntPtr _hookID = IntPtr.Zero;
    private bool _isHookActive = false;
    private bool _isDisposed = false;
    
    // Statistics
    private long _totalKeyEvents = 0;
    private readonly Dictionary<int, int> _keyEventCounts = new();
    
    // Events
    public event Action<int, bool>? KeyEvent;
    public event Action<string>? DebugMessage;
    
    // Win32 API constants
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;
    
    // Win32 API imports
    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
    
    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    
    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);
    
    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    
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
    /// Handle key event for statistics and debugging
    /// </summary>
    private void HandleKeyEvent(int vkCode, bool isKeyDown)
    {
        try
        {
            if (isKeyDown)
            {
                _keyEventCounts[vkCode] = _keyEventCounts.GetValueOrDefault(vkCode, 0) + 1;
                
                // Log common keys for debugging
                if (IsCommonKey(vkCode))
                {
                    _logger.LogDebug("🔗 HOOK: Key VK_{VkCode:X2} pressed (count: {Count})", 
                        vkCode, _keyEventCounts[vkCode]);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🔗 HOOK: Error handling key event VK_{VkCode:X2}", vkCode);
        }
    }
    
    /// <summary>
    /// Check if key is commonly used (for debugging)
    /// </summary>
    private static bool IsCommonKey(int vkCode)
    {
        // Common modifier keys and letters
        return vkCode == 0x11 || // VK_CONTROL
               vkCode == 0x10 || // VK_SHIFT  
               vkCode == 0x12 || // VK_MENU (Alt)
               vkCode == 0x5B || // VK_LWIN
               (vkCode >= 0x41 && vkCode <= 0x5A) || // A-Z
               (vkCode >= 0x30 && vkCode <= 0x39);   // 0-9
    }
    
    /// <summary>
    /// Get hook statistics
    /// </summary>
    public (long TotalEvents, bool IsActive, Dictionary<int, int> KeyCounts) GetStatistics()
    {
        return (_totalKeyEvents, _isHookActive, new Dictionary<int, int>(_keyEventCounts));
    }
    
    /// <summary>
    /// Check if hook is active
    /// </summary>
    public bool IsHookActive => _isHookActive && !_isDisposed;
    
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
