using System;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Services.License;

/// <summary>
/// Quản lý trial period (24 giờ)
/// Lưu trữ timestamp vào AppData + Registry để chống xóa cài lại
/// </summary>
public class TrialManager
{
    // SINGLE SOURCE OF TRUTH: Chỉ sửa 1 chỗ này cho toàn bộ app
    public const int TRIAL_MINUTES = 1; // 1 phút trial
    
    private readonly ILogger<TrialManager> _logger;
    private readonly EncryptionService _encryptionService;
    private readonly HardwareIdService _hardwareIdService;
    private readonly string _trialFilePath;

    public TrialManager(
        ILogger<TrialManager> logger,
        EncryptionService encryptionService,
        HardwareIdService hardwareIdService)
    {
        _logger = logger;
        _encryptionService = encryptionService;
        _hardwareIdService = hardwareIdService;
        
        // DEV: Lưu vào thư mục new (cùng chỗ với exe) để dễ debug
        // PRODUCTION: Chuyển về AppData
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var projectRoot = Directory.GetParent(baseDir)?.Parent?.Parent?.Parent?.Parent?.FullName ?? baseDir;
        var dataPath = projectRoot; // Lưu trực tiếp vào thư mục new
        
        if (!Directory.Exists(dataPath))
            Directory.CreateDirectory(dataPath);
            
        _trialFilePath = Path.Combine(dataPath, "license.dat");
        
        _logger.LogInformation("📂 LICENSE: File path set to: {Path}", _trialFilePath);
    }

    /// <summary>
    /// Start trial period - gọi lần đầu cài app
    /// </summary>
    public void StartTrial()
    {
        try
        {
            // Check đã có trial chưa
            if (File.Exists(_trialFilePath))
            {
                _logger.LogWarning("⚠️ TRIAL: Trial file already exists, not starting new trial");
                return;
            }

            var trialData = new TrialData
            {
                Status = "Trial",
                StartDate = DateTime.Now,
                EndDate = DateTime.Now.AddMinutes(TRIAL_MINUTES),
                IsActive = true,
                HardwareId = _hardwareIdService.GetHardwareId(),
                CreatedMachineId = Environment.MachineName
            };

            SaveTrialData(trialData);
            _logger.LogInformation("🎉 TRIAL: Started trial - End: {EndDate}", trialData.EndDate);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ TRIAL: Failed to start trial");
        }
    }

    /// <summary>
    /// Recreate trial file với thời gian từ Google Sheets (recovery)
    /// </summary>
    public void RecreateTrialFromSheet(DateTime startDate, DateTime endDate)
    {
        try
        {
            _logger.LogInformation("🔄 RECOVERY: Recreating trial from Sheet - Start: {Start}, End: {End}", startDate, endDate);

            // Xóa file cũ nếu có (bị tampered)
            if (File.Exists(_trialFilePath))
            {
                File.SetAttributes(_trialFilePath, FileAttributes.Normal);
                File.Delete(_trialFilePath);
                _logger.LogInformation("🗑️ RECOVERY: Deleted tampered trial file");
            }

            var trialData = new TrialData
            {
                Status = "Trial",
                StartDate = startDate,
                EndDate = endDate,
                IsActive = true,
                HardwareId = _hardwareIdService.GetHardwareId(),
                CreatedMachineId = Environment.MachineName
            };

            SaveTrialData(trialData);
            _logger.LogInformation("✅ RECOVERY: Trial file recreated from Sheet data");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ RECOVERY: Failed to recreate trial from Sheet");
            throw;
        }
    }

    /// <summary>
    /// Recreate Pro file từ Google Sheets (recovery khi file bị xóa)
    /// </summary>
    public void RecreateProFromSheet(string email, string key, DateTime activatedDate)
    {
        try
        {
            _logger.LogInformation("🔄 RECOVERY: Recreating Pro from Sheet - Email: {Email}, Key: {Key}", email, key);

            // Xóa file cũ nếu có (bị tampered)
            if (File.Exists(_trialFilePath))
            {
                File.SetAttributes(_trialFilePath, FileAttributes.Normal);
                File.Delete(_trialFilePath);
                _logger.LogInformation("🗑️ RECOVERY: Deleted tampered license file");
            }

            var trialData = new TrialData
            {
                Status = "Pro",
                Email = email,
                Key = key,
                ActivatedDate = activatedDate,
                HardwareId = _hardwareIdService.GetHardwareId(),
                CreatedMachineId = Environment.MachineName,
                IsActive = false, // Pro không dùng trial active
                StartDate = DateTime.MinValue, // Pro không dùng trial dates
                EndDate = DateTime.MinValue
            };

            SaveTrialData(trialData);
            _logger.LogInformation("✅ RECOVERY: Pro file recreated from Sheet data");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ RECOVERY: Failed to recreate Pro from Sheet");
            throw;
        }
    }

    /// <summary>
    /// Check trial còn active không
    /// </summary>
    public bool IsTrialActive()
    {
        try
        {
            var trialData = LoadTrialData();
            if (trialData == null)
                return false;

            var isActive = trialData.IsActive && DateTime.Now < trialData.EndDate;
            _logger.LogInformation("🔍 TRIAL: Active check - Result: {IsActive}", isActive);
            return isActive;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ TRIAL: Failed to check trial status");
            return false;
        }
    }

    /// <summary>
    /// Check trial đã hết hạn chưa (SKIP nếu Status = Pending/Pro)
    /// </summary>
    public bool IsTrialExpired()
    {
        try
        {
            var trialData = LoadTrialData();
            if (trialData == null)
                return false;

            // SKIP nếu Status = Pending (đang chờ nhập key) hoặc Pro (đã kích hoạt)
            if (trialData.Status == "Pending" || trialData.Status == "Pro")
            {
                _logger.LogInformation("🔍 TRIAL: Status = {Status} - Skip expiration check", trialData.Status);
                return false;
            }

            var isExpired = DateTime.Now >= trialData.EndDate;
            _logger.LogInformation("🔍 TRIAL: Expired check - Result: {IsExpired}", isExpired);
            return isExpired;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ TRIAL: Failed to check expiration");
            return false;
        }
    }

    /// <summary>
    /// Lấy thời gian còn lại của trial
    /// </summary>
    public TimeSpan GetRemainingTime()
    {
        try
        {
            var trialData = LoadTrialData();
            if (trialData == null)
                return TimeSpan.Zero;

            var remaining = trialData.EndDate - DateTime.Now;
            if (remaining < TimeSpan.Zero)
                return TimeSpan.Zero;

            _logger.LogInformation("⏰ TRIAL: Remaining time - {Hours}h {Minutes}m", 
                remaining.Hours, remaining.Minutes);
            return remaining;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ TRIAL: Failed to get remaining time");
            return TimeSpan.Zero;
        }
    }

    /// <summary>
    /// Lấy thông tin trial
    /// </summary>
    public TrialData? GetTrialInfo()
    {
        return LoadTrialData();
    }

    /// <summary>
    /// Check có trial file không (để detect lần đầu cài)
    /// </summary>
    public bool HasTrialFile()
    {
        return File.Exists(_trialFilePath);
    }

    /// <summary>
    /// Save trial data (encrypted)
    /// </summary>
    private void SaveTrialData(TrialData data)
    {
        try
        {
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions 
            { 
                WriteIndented = true 
            });
            
            // Mã hóa với AES-256 + HMAC
            var encrypted = _encryptionService.EncryptWithSignature(json);
            
            // Remove old file attributes nếu tồn tại
            if (File.Exists(_trialFilePath))
            {
                File.SetAttributes(_trialFilePath, FileAttributes.Normal);
            }
            
            File.WriteAllBytes(_trialFilePath, encrypted);
            
            // TODO: Set file hidden khi hoàn thiện app
            // File.SetAttributes(_trialFilePath, FileAttributes.Hidden | FileAttributes.System);
            
            _logger.LogInformation("💾 TRIAL: Saved encrypted trial data to {Path}", _trialFilePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ TRIAL: Failed to save trial data");
            throw;
        }
    }

    /// <summary>
    /// Load trial data (PUBLIC để App.xaml.cs có thể gọi)
    /// </summary>
    public TrialData? LoadTrialData()
    {
        try
        {
            if (!File.Exists(_trialFilePath))
            {
                _logger.LogWarning("⚠️ TRIAL: Trial file not found");
                return null;
            }

            var encrypted = File.ReadAllBytes(_trialFilePath);
            
            // Giải mã và verify HMAC
            var (isValid, json) = _encryptionService.DecryptAndVerify(encrypted);
            
            if (!isValid || string.IsNullOrEmpty(json))
            {
                _logger.LogWarning("⚠️ TRIAL: File tampered or invalid - Signature verification failed");
                return null;
            }
            
            var data = JsonSerializer.Deserialize<TrialData>(json);
            return data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ TRIAL: Failed to load trial data");
            return null;
        }
    }

    /// <summary>
    /// Invalidate trial (khi activate license)
    /// </summary>
    public void InvalidateTrial()
    {
        try
        {
            var data = LoadTrialData();
            if (data != null)
            {
                data.IsActive = false;
                SaveTrialData(data);
                _logger.LogInformation("✅ TRIAL: Trial invalidated after activation");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ TRIAL: Failed to invalidate trial");
        }
    }

    /// <summary>
    /// CẬP NHẬT Status = Pending (sau khi đăng ký Pro)
    /// </summary>
    public void UpdateToPending(string email)
    {
        try
        {
            var data = LoadTrialData();
            if (data == null)
            {
                _logger.LogWarning("⚠️ TRIAL: Cannot update to Pending - No trial data found");
                return;
            }

            data.Status = "Pending";
            data.Email = email;
            // Xóa EndDate để không còn check hết hạn trial
            data.IsActive = false;
            
            SaveTrialData(data);
            _logger.LogInformation("✅ TRIAL: Updated to Pending status for email: {Email}", email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ TRIAL: Failed to update to Pending");
        }
    }

    /// <summary>
    /// CẬP NHẬT Status = Pro (sau khi kích hoạt thành công)
    /// </summary>
    public void UpdateToPro(string email, string key)
    {
        try
        {
            var data = LoadTrialData();
            if (data == null)
            {
                _logger.LogWarning("⚠️ TRIAL: Cannot update to Pro - No trial data found");
                return;
            }

            data.Status = "Pro";
            data.Email = email;
            data.Key = key;
            data.ActivatedDate = DateTime.Now;
            data.IsActive = false; // Trial không còn active
            
            SaveTrialData(data);
            _logger.LogInformation("✅ TRIAL: Updated to Pro status for email: {Email}", email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ TRIAL: Failed to update to Pro");
        }
    }

    /// <summary>
    /// Recreate file từ Sheet data (wrapper cho RecreateTrialFromSheet/RecreateProFromSheet)
    /// </summary>
    public void RecreateFromSheet(TrialData data)
    {
        try
        {
            _logger.LogInformation("🔄 RECREATE: Creating local file from Sheet data - Status: {Status}", data.Status);
            
            if (data.Status == "Pro")
            {
                // Pro: Cần email, key, activated date
                RecreateProFromSheet(
                    data.Email ?? "", 
                    data.Key ?? "", 
                    data.ActivatedDate ?? DateTime.Now);
            }
            else
            {
                // Trial/Pending: Cần start, end date
                RecreateTrialFromSheet(data.StartDate, data.EndDate);
            }
            
            _logger.LogInformation("✅ RECREATE: Local file created successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ RECREATE: Failed to create local file from Sheet");
            throw;
        }
    }

    /// <summary>
    /// Get license file path (để FileSystemWatcher biết theo dõi file nào)
    /// </summary>
    public string GetLicenseFilePath()
    {
        return _trialFilePath;
    }
}

/// <summary>
/// Trial data model (GỘP với License - dùng Status để phân biệt)
/// </summary>
public class TrialData
{
    // Common fields
    public string Status { get; set; } = "Trial"; // "Trial" | "Pending" | "Pro"
    public string HardwareId { get; set; } = string.Empty;
    public string CreatedMachineId { get; set; } = string.Empty;
    
    // Trial fields
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; }
    
    // Pending/Pro fields
    public string? Email { get; set; }
    public string? Key { get; set; }
    public DateTime? ActivatedDate { get; set; }
}
