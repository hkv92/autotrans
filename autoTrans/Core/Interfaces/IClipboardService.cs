using AutoTrans.Core.Models;

namespace AutoTrans.Core.Interfaces
{
    /// <summary>
    /// Enterprise clipboard service contract (từ 3old)
    /// Handles clipboard monitoring và text extraction
    /// </summary>
    public interface IClipboardService : IDisposable
    {
        /// <summary>
        /// Event fired khi text được copied to clipboard
        /// </summary>
        event EventHandler<TextCopiedEventArgs> TextCopied;

        /// <summary>
        /// Event fired cho debug information
        /// </summary>
        event EventHandler<ClipboardDebugEventArgs> DebugMessage;

        /// <summary>
        /// Start clipboard monitoring
        /// </summary>
        /// <param name="windowHandle">Owner window handle</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Success status</returns>
        Task<ServiceResult> StartMonitoringAsync(
            IntPtr windowHandle, 
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Stop clipboard monitoring
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Success status</returns>
        Task<ServiceResult> StopMonitoringAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get current clipboard text
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Clipboard text với metadata</returns>
        Task<ClipboardTextResult> GetTextAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Set clipboard text
        /// </summary>
        /// <param name="text">Text to set</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Success status</returns>
        Task<ServiceResult> SetTextAsync(
            string text, 
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Check if clipboard contains text
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Text availability status</returns>
        Task<bool> ContainsTextAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get monitoring status
        /// </summary>
        bool IsMonitoring { get; }

        /// <summary>
        /// Get clipboard history (if enabled)
        /// </summary>
        IReadOnlyCollection<ClipboardHistoryItem> History { get; }

        /// <summary>
        /// Health check cho clipboard service
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Health status</returns>
        Task<ServiceHealthResult> CheckHealthAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Set popup focus state để tránh dịch text từ popup khi có focus
        /// </summary>
        /// <param name="isFocused">Popup có đang focus không</param>
        /// <param name="currentText">Text hiện tại trong popup</param>
        void SetPopupFocusState(bool isFocused, string? currentText = null);

        /// <summary>
        /// Notify khi copy button được click
        /// </summary>
        void OnCopyButtonClicked();

        /// <summary>
        /// Set text area focus state
        /// </summary>
        /// <param name="isFocused">Text area có đang focus không</param>
        void SetTextAreaFocusState(bool isFocused);

        /// <summary>
        /// Set popup lock state
        /// </summary>
        /// <param name="isLocked">Popup có đang locked không</param>
        void SetPopupLockState(bool isLocked);

        /// <summary>
        /// Reset tất cả clipboard filtering state về trạng thái bình thường
        /// </summary>
        void ResetClipboardFilteringState();

        /// <summary>
        /// Đánh dấu bắt đầu/kết thúc replace workflow để tránh vòng lặp
        /// </summary>
        /// <param name="isActive">True để bắt đầu workflow, false để kết thúc</param>
        void SetReplaceWorkflowActive(bool isActive);
    }
}
