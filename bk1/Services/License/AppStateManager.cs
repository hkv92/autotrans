using Microsoft.Extensions.Logging;

namespace AutoTrans.Services.License;

/// <summary>
/// Trạng thái app - Single Source of Truth
/// </summary>
public enum AppState
{
    INITIALIZING,      // Đang khởi tạo, chưa biết state
    ALLOWED_PRO,       // Cho phép dùng - Pro activated
    ALLOWED_TRIAL,     // Cho phép dùng - Trial còn hạn
    BLOCKED_EXPIRED,   // Chặn - Trial hết hạn
    BLOCKED_NO_CONNECTION, // Chặn - Không kết nối được Sheet
    BLOCKED_ERROR      // Chặn - Lỗi hệ thống
}

/// <summary>
/// State Manager - Boss duy nhất quản lý trạng thái app
/// Tất cả components CHỈ ĐƯỢC ĐỌC state, không tự ý thay đổi
/// </summary>
public class AppStateManager
{
    private readonly ILogger<AppStateManager> _logger;
    private AppState _currentState = AppState.INITIALIZING;
    private readonly object _lock = new object();

    /// <summary>
    /// State hiện tại - READ ONLY từ bên ngoài
    /// </summary>
    public AppState CurrentState 
    { 
        get
        {
            lock (_lock)
            {
                return _currentState;
            }
        }
    }

    /// <summary>
    /// Event khi state thay đổi - Tất cả components listen event này
    /// </summary>
    public event EventHandler<AppState>? StateChanged;

    public AppStateManager(ILogger<AppStateManager> logger)
    {
        _logger = logger;
        _logger.LogInformation("🎯 STATE MANAGER: Initialized with state={State}", _currentState);
    }

    /// <summary>
    /// HÀM DUY NHẤT được phép thay đổi state
    /// Gọi từ LicenseStateResolver hoặc UI events (activation dialog)
    /// </summary>
    public void TransitionTo(AppState newState, string reason = "")
    {
        lock (_lock)
        {
            if (_currentState == newState)
            {
                _logger.LogDebug("🎯 STATE: Already in {State}, skipping transition", newState);
                return;
            }

            var oldState = _currentState;
            _currentState = newState;

            var reasonLog = string.IsNullOrEmpty(reason) ? "" : $" (Reason: {reason})";
            _logger.LogInformation("🎯 STATE TRANSITION: {OldState} → {NewState}{Reason}", 
                oldState, newState, reasonLog);
        }

        // Notify listeners (outside lock to prevent deadlock)
        StateChanged?.Invoke(this, newState);
    }

    /// <summary>
    /// Check xem có đang ở trạng thái cho phép dùng không
    /// </summary>
    public bool IsAllowed()
    {
        var state = CurrentState;
        return state == AppState.ALLOWED_PRO || state == AppState.ALLOWED_TRIAL;
    }

    /// <summary>
    /// Check xem có đang ở trạng thái bị chặn không
    /// </summary>
    public bool IsBlocked()
    {
        var state = CurrentState;
        return state == AppState.BLOCKED_EXPIRED 
            || state == AppState.BLOCKED_NO_CONNECTION
            || state == AppState.BLOCKED_ERROR;
    }

    /// <summary>
    /// Get message hiển thị tương ứng với state
    /// </summary>
    public string GetStateMessage()
    {
        return CurrentState switch
        {
            AppState.INITIALIZING => "Đang khởi động...",
            AppState.ALLOWED_PRO => "Pro - Đã kích hoạt",
            AppState.ALLOWED_TRIAL => "Trial - Đang dùng thử",
            AppState.BLOCKED_EXPIRED => "Hết hạn dùng thử",
            AppState.BLOCKED_NO_CONNECTION => "Không kết nối được máy chủ",
            AppState.BLOCKED_ERROR => "Lỗi hệ thống",
            _ => "Unknown"
        };
    }
}
