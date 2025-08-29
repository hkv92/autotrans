using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoTrans.Core.Models;

namespace AutoTrans.Core.Interfaces
{
    /// <summary>
    /// Interface cho service quản lý keyboard shortcuts
    /// </summary>
    public interface IShortcutService : IDisposable
    {
        /// <summary>
        /// Event được trigger khi shortcut được nhấn
        /// </summary>
        event EventHandler<ShortcutPressedEventArgs> ShortcutPressed;

        /// <summary>
        /// Event được trigger khi có debug message
        /// </summary>
        event EventHandler<string> DebugMessage;



        /// <summary>
        /// Event fired cho keyboard debug information (enterprise pattern từ 3old)
        /// </summary>
        event EventHandler<KeyboardDebugEventArgs> KeyboardDebugMessage;

        /// <summary>
        /// Event fired khi shortcut được captured trong capture mode (3old pattern)
        /// </summary>
        event EventHandler<ShortcutCapturedEventArgs> ShortcutCaptured;

        /// <summary>
        /// Event fired khi shortcut được cleared (Delete/Backspace in capture mode)
        /// </summary>
        event EventHandler<ShortcutClearedEventArgs> ShortcutCleared;

        /// <summary>
        /// Event fired cho real-time display update trong accumulation mode
        /// </summary>
        event EventHandler<ShortcutDisplayUpdateEventArgs> ShortcutDisplayUpdate;

        /// <summary>
        /// Đăng ký một shortcut mới
        /// </summary>
        /// <param name="shortcutName">Tên shortcut</param>
        /// <param name="configuration">Cấu hình shortcut</param>
        /// <returns>True nếu đăng ký thành công</returns>
        Task<bool> RegisterShortcutAsync(string shortcutName, ShortcutConfiguration configuration);

        /// <summary>
        /// Hủy đăng ký shortcut
        /// </summary>
        /// <param name="shortcutName">Tên shortcut</param>
        /// <returns>True nếu hủy thành công</returns>
        Task<bool> UnregisterShortcutAsync(string shortcutName);

        /// <summary>
        /// Lấy danh sách tất cả shortcuts đã đăng ký
        /// </summary>
        /// <returns>Dictionary với key là tên shortcut, value là configuration</returns>
        Task<Dictionary<string, ShortcutConfiguration>> GetRegisteredShortcutsAsync();

        /// <summary>
        /// Parse shortcut string thành configuration
        /// </summary>
        /// <param name="shortcutText">Text shortcut (vd: "Ctrl+Shift+T")</param>
        /// <returns>Shortcut configuration</returns>
        ShortcutConfiguration ParseShortcutText(string shortcutText);

        /// <summary>
        /// Convert shortcut configuration thành display text
        /// </summary>
        /// <param name="configuration">Shortcut configuration</param>
        /// <returns>Display text (vd: "Ctrl+Shift+T")</returns>
        string FormatShortcutText(ShortcutConfiguration configuration);

        /// <summary>
        /// Validate shortcut configuration
        /// </summary>
        /// <param name="configuration">Configuration cần validate</param>
        /// <returns>True nếu valid</returns>
        bool ValidateShortcut(ShortcutConfiguration configuration);

        /// <summary>
        /// Kiểm tra shortcut có conflict với shortcuts khác không
        /// </summary>
        /// <param name="configuration">Configuration cần kiểm tra</param>
        /// <returns>True nếu có conflict</returns>
        Task<bool> HasShortcutConflictAsync(ShortcutConfiguration configuration);

        /// <summary>
        /// Start shortcut monitoring service
        /// </summary>
        /// <returns>True nếu start thành công</returns>
        Task<bool> StartAsync();

        /// <summary>
        /// Stop shortcut monitoring service
        /// </summary>
        /// <returns>True nếu stop thành công</returns>
        Task<bool> StopAsync();

        /// <summary>
        /// Kiểm tra service có đang chạy không
        /// </summary>
        /// <returns>True nếu đang chạy</returns>
        bool IsRunning { get; }





        /// <summary>
        /// Health check cho keyboard service (enterprise pattern từ 3old)
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Health status</returns>
        Task<ServiceHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Pause shortcut processing for capture mode (3old pattern)
        /// </summary>
        /// <param name="reason">Reason for pausing</param>
        /// <returns>Task</returns>
        Task PauseShortcutProcessingAsync(string reason);

        /// <summary>
        /// Resume shortcut processing after capture mode (3old pattern)
        /// </summary>
        /// <param name="reason">Reason for resuming</param>
        /// <returns>Task</returns>
        Task ResumeShortcutProcessingAsync(string reason);

        /// <summary>
        /// Pause only shortcut matching (not key detection) for capture mode
        /// This allows Enhanced VK Scanning to work while preventing translation triggers
        /// </summary>
        /// <param name="reason">Reason for pausing matching</param>
        /// <returns>Task</returns>
        Task PauseShortcutMatchingAsync(string reason);

        /// <summary>
        /// Resume shortcut matching after capture mode
        /// </summary>
        /// <param name="reason">Reason for resuming matching</param>
        /// <returns>Task</returns>
        Task ResumeShortcutMatchingAsync(string reason);

        /// <summary>
        /// Confirm captured shortcut (called when focus lost or click outside)
        /// </summary>
        void ConfirmCapturedShortcut();
    }
}
