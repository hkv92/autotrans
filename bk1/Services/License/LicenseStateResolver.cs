using Microsoft.Extensions.Logging;

namespace AutoTrans.Services.License;

/// <summary>
/// License State Resolver - HÀM DUY NHẤT quyết định state của app
/// Không tự thay đổi state, chỉ trả về state nên là gì
/// AppStateManager sẽ nhận kết quả và thực hiện transition
/// </summary>
public class LicenseStateResolver
{
    private readonly ILogger<LicenseStateResolver> _logger;
    private readonly TrialManager _trialManager;
    private readonly LicenseService _licenseService;
    private readonly GoogleSheetsService _sheetsService;
    private readonly HardwareIdService _hardwareIdService;

    public LicenseStateResolver(
        ILogger<LicenseStateResolver> logger,
        TrialManager trialManager,
        LicenseService licenseService,
        GoogleSheetsService sheetsService,
        HardwareIdService hardwareIdService)
    {
        _logger = logger;
        _trialManager = trialManager;
        _licenseService = licenseService;
        _sheetsService = sheetsService;
        _hardwareIdService = hardwareIdService;
    }

    /// <summary>
    /// HÀM TRÁI TIM - Quyết định app nên ở state nào
    /// Gọi khi: App khởi động, File bị xóa/corrupt, User activate
    /// </summary>
    public async Task<AppState> ResolveStateAsync()
    {
        _logger.LogInformation("🔍 RESOLVER: Starting state resolution...");

        try
        {
            // ═══════════════════════════════════════════════════════════════
            // BƯỚC 1: CHECK LOCAL FILE (PRIORITY 1 - Nhanh nhất)
            // ═══════════════════════════════════════════════════════════════
            _logger.LogInformation("📂 RESOLVER: Step 1 - Checking local file...");
            var localData = _trialManager.LoadTrialData();

            if (localData != null)
            {
                _logger.LogInformation("✅ RESOLVER: Local file found - Status={Status}, EndDate={EndDate}",
                    localData.Status, localData.EndDate);

                // Check Pro
                if (localData.Status == "Pro" && _licenseService.IsActivated())
                {
                    _logger.LogInformation("💎 RESOLVER: PRO user detected");
                    return AppState.ALLOWED_PRO;
                }

                // Check Trial còn hạn
                if (localData.Status == "Trial" && DateTime.Now < localData.EndDate)
                {
                    var remaining = localData.EndDate - DateTime.Now;
                    _logger.LogInformation("⏰ RESOLVER: Trial active - Remaining: {Hours}h {Minutes}m",
                        (int)remaining.TotalHours, remaining.Minutes);
                    return AppState.ALLOWED_TRIAL;
                }

                // Trial hết hạn
                if (localData.Status == "Trial" && DateTime.Now >= localData.EndDate)
                {
                    _logger.LogWarning("⛔ RESOLVER: Trial expired");
                    return AppState.BLOCKED_EXPIRED;
                }
            }

            // ═══════════════════════════════════════════════════════════════
            // BƯỚC 2: FILE KHÔNG CÓ HOẶC CORRUPT - SYNC SHEET
            // ═══════════════════════════════════════════════════════════════
            _logger.LogInformation("🌐 RESOLVER: Step 2 - Local file missing/corrupt, syncing with Sheet...");

            var hardwareId = _hardwareIdService.GetHardwareId();
            _logger.LogInformation("🔧 RESOLVER: Hardware ID: {HardwareId}", hardwareId);

            // Sync với timeout 3 giây × 2 lần = 6 giây tối đa
            var syncResult = await SyncWithSheetAsync(hardwareId);

            if (!syncResult.Success)
            {
                _logger.LogError("❌ RESOLVER: Sheet sync failed - {Error}", syncResult.ErrorMessage);
                return AppState.BLOCKED_NO_CONNECTION;
            }

            _logger.LogInformation("✅ RESOLVER: Sheet sync success, rechecking local file...");

            // Sau khi sync xong, file đã được tạo - Check lại
            return await ResolveStateAsync(); // Đệ quy
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ RESOLVER: Exception during state resolution");
            return AppState.BLOCKED_ERROR;
        }
    }

    /// <summary>
    /// Sync với Google Sheet (1 lần thử, timeout 2s)
    /// </summary>
    private async Task<(bool Success, string ErrorMessage)> SyncWithSheetAsync(string hardwareId)
    {
        const int MAX_RETRIES = 1;
        const int TIMEOUT_SECONDS = 2;

        for (int attempt = 1; attempt <= MAX_RETRIES; attempt++)
        {
            try
            {
                _logger.LogInformation("🔄 RESOLVER: Sync attempt {Attempt}/{Max}...", attempt, MAX_RETRIES);

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(TIMEOUT_SECONDS));

                var sheetResult = await Task.Run(async () =>
                {
                    return await _sheetsService.CheckStatusByHardwareAsync(hardwareId, TIMEOUT_SECONDS);
                }, cts.Token);

                if (!sheetResult.found)
                {
                    // Không tìm thấy trên Sheet → Tạo trial mới
                    _logger.LogInformation("📝 RESOLVER: Not found on Sheet, creating new trial...");
                    
                    // BƯỚC 1: Ghi lên Sheet TRƯỚC (để có backup)
                    // QUAN TRỌNG: PHẢI ghi được Sheet thì mới tạo file local
                    var writeSuccess = await _sheetsService.WriteAutoTrialAsync(hardwareId, TIMEOUT_SECONDS);
                    
                    if (!writeSuccess)
                    {
                        // ❌ KHÔNG ghi được Sheet → BLOCK APP
                        _logger.LogError("❌ RESOLVER: Failed to write to Sheet - BLOCKING app (no local file created)");
                        return (false, "Không thể ghi thông tin lên hệ thống. Vui lòng kiểm tra kết nối internet.");
                    }
                    
                    _logger.LogInformation("✅ RESOLVER: Trial written to Sheet successfully");
                    
                    // BƯỚC 2: Tạo file local (chỉ khi đã ghi Sheet thành công)
                    _trialManager.StartTrial();
                    
                    return (true, "");
                }

                // Tìm thấy → Recreate local file
                _logger.LogInformation("✅ RESOLVER: Found on Sheet - Status={Status}", sheetResult.status);
                RecreateLocalFile(sheetResult);
                return (true, "");
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("⏱️ RESOLVER: Timeout on attempt {Attempt}", attempt);

                if (attempt == MAX_RETRIES)
                {
                    return (false, $"Không kết nối được sau {MAX_RETRIES} lần thử");
                }

                // Delay before retry
                await Task.Delay(1000);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ RESOLVER: Error on attempt {Attempt}", attempt);

                if (attempt == MAX_RETRIES)
                {
                    return (false, ex.Message);
                }

                await Task.Delay(1000);
            }
        }

        return (false, "Unknown error");
    }

    /// <summary>
    /// Tạo lại file local từ Sheet data
    /// </summary>
    private void RecreateLocalFile((bool found, string status, DateTime? startTime, DateTime? endTime, string email, string key, DateTime? activatedDate) sheetResult)
    {
        try
        {
            // ⚠️ QUAN TRỌNG: Pending = Trial về mặt hoạt động
            // Chỉ xử lý 2 trạng thái: Trial và Pro
            DateTime calculatedEndDate;
            string localStatus;
            
            if (sheetResult.status == "Pro")
            {
                // Pro: Dùng endTime từ Sheet (hoặc không quan trọng vì Pro không hết hạn)
                calculatedEndDate = sheetResult.endTime ?? DateTime.Now.AddMinutes(TrialManager.TRIAL_MINUTES);
                localStatus = "Pro";
                _logger.LogInformation("💎 RESOLVER: Status=Pro - Using Sheet endTime");
            }
            else
            {
                // Trial hoặc Pending → Coi như Trial
                // Sheet.endTime là expiry của KEY (10 phút), KHÔNG PHẢI trial duration!
                calculatedEndDate = (sheetResult.startTime ?? DateTime.Now).AddMinutes(TrialManager.TRIAL_MINUTES);
                localStatus = "Trial"; // Luôn lưu Trial (không lưu Pending vào local)
                _logger.LogInformation("⏰ RESOLVER: Status={Status} → Local=Trial, Using TRIAL_MINUTES ({Minutes}m)", 
                    sheetResult.status, TrialManager.TRIAL_MINUTES);
            }
            
            var data = new TrialData
            {
                Status = localStatus, // Trial hoặc Pro (KHÔNG có Pending)
                StartDate = sheetResult.startTime ?? DateTime.Now,
                EndDate = calculatedEndDate,
                Email = sheetResult.email,
                Key = sheetResult.key,
                ActivatedDate = sheetResult.activatedDate
            };

            _logger.LogInformation("💾 RESOLVER: Recreating local file - LocalStatus={Status}, EndDate={EndDate}", 
                data.Status, data.EndDate);
            _trialManager.RecreateFromSheet(data);
            _logger.LogInformation("✅ RESOLVER: Local file recreated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ RESOLVER: Failed to recreate local file");
            throw;
        }
    }
}
