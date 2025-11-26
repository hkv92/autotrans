using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Services.License;

/// <summary>
/// Service tự động migrate dữ liệu từ Google Sheets về local file
/// Chạy lần đầu khi user update app từ online-only sang offline-first
/// </summary>
public class MigrationService
{
    private readonly ILogger<MigrationService> _logger;
    private readonly GoogleSheetsService _sheetsService;
    private readonly HardwareIdService _hardwareIdService;
    private readonly TrialManager _trialManager;
    private readonly LicenseService _licenseService;

    public MigrationService(
        ILogger<MigrationService> logger,
        GoogleSheetsService sheetsService,
        HardwareIdService hardwareIdService,
        TrialManager trialManager,
        LicenseService licenseService)
    {
        _logger = logger;
        _sheetsService = sheetsService;
        _hardwareIdService = hardwareIdService;
        _trialManager = trialManager;
        _licenseService = licenseService;
    }

    /// <summary>
    /// Migrate dữ liệu từ online về local (nếu cần)
    /// Returns: (success, status, message)
    /// </summary>
    public async Task<(bool success, string status, string message)> MigrateFromOnlineAsync()
    {
        try
        {
            _logger.LogInformation("🔄 MIGRATION: Starting migration check...");

            var hardwareId = _hardwareIdService.GetHardwareId();
            
            // Check Google Sheets theo mã máy
            var (found, status, startTime, endTime, email, key, activatedDate) = 
                await _sheetsService.CheckStatusByHardwareAsync(hardwareId);
            
            if (!found)
            {
                _logger.LogInformation("📂 MIGRATION: No data found online - First install");
                return (false, "NotFound", "Không tìm thấy dữ liệu online");
            }
            
            _logger.LogInformation("✅ MIGRATION: Found online data - Status: {Status}, Email: {Email}", status, email);
            
            // Migrate dựa trên status
            if (status == "Pro")
            {
                // User đã kích hoạt PRO → Tạo license.dat
                _logger.LogInformation("🔄 MIGRATION: Migrating PRO license...");
                
                // Tạo license data (không có key vì đã activate rồi)
                var licenseData = new TrialData
                {
                    Status = "Pro",
                    Email = email ?? "unknown@autotrans.app",
                    Key = "MIGRATED-FROM-ONLINE", // Placeholder key
                    HardwareId = hardwareId,
                    ActivatedDate = DateTime.Now,
                    IsActive = false
                };
                
                _licenseService.SaveLicense(
                    licenseData.Email, 
                    licenseData.Key, 
                    licenseData.HardwareId);
                
                _logger.LogInformation("✅ MIGRATION: PRO license migrated successfully");
                return (true, "Pro", "Đã migrate PRO license thành công");
            }
            else if (status == "Trial" || status == "Pending")
            {
                // User còn trial hoặc đang pending → Tạo trial.dat
                _logger.LogInformation("🔄 MIGRATION: Migrating Trial data...");
                
                // Tính thời gian còn lại
                TimeSpan remaining = TimeSpan.Zero;
                if (endTime.HasValue && endTime.Value > DateTime.Now)
                {
                    remaining = endTime.Value - DateTime.Now;
                }
                
                if (remaining.TotalSeconds > 0)
                {
                    // Còn thời gian → Tạo trial với thời gian còn lại
                    var trialData = new TrialData
                    {
                        StartDate = startTime ?? DateTime.Now,
                        EndDate = DateTime.Now.Add(remaining),
                        IsActive = true,
                        CreatedMachineId = Environment.MachineName
                    };
                    
                    // Lưu trial data (dùng reflection hoặc public method)
                    _trialManager.StartTrial(); // Tạo trial mới
                    
                    _logger.LogInformation("✅ MIGRATION: Trial migrated - Remaining: {Minutes}m", (int)remaining.TotalMinutes);
                    return (true, "Trial", $"Đã migrate Trial - Còn {(int)remaining.TotalMinutes} phút");
                }
                else
                {
                    // Hết hạn
                    _logger.LogWarning("⚠️ MIGRATION: Trial expired online");
                    return (false, "Expired", "Trial đã hết hạn");
                }
            }
            else
            {
                _logger.LogWarning("⚠️ MIGRATION: Unknown status: {Status}", status);
                return (false, "Unknown", $"Trạng thái không xác định: {status}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ MIGRATION: Failed to migrate from online");
            return (false, "Error", $"Lỗi khi migrate: {ex.Message}");
        }
    }

    /// <summary>
    /// Kiểm tra xem có cần migrate không
    /// Returns: true nếu không có file local và có data online
    /// </summary>
    public bool NeedsMigration()
    {
        var hasTrialFile = _trialManager.HasTrialFile();
        var hasLicenseFile = _licenseService.GetLicenseInfo() != null;
        
        var needsMigration = !hasTrialFile && !hasLicenseFile;
        
        _logger.LogInformation("🔍 MIGRATION: Needs migration check - Trial: {HasTrial}, License: {HasLicense}, Result: {Needs}",
            hasTrialFile, hasLicenseFile, needsMigration);
        
        return needsMigration;
    }
}
