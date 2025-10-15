using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Services.License;

/// <summary>
/// Service quản lý license: tạo key, verify key, lưu activation
/// </summary>
public class LicenseService
{
    private readonly ILogger<LicenseService> _logger;
    private readonly HardwareIdService _hardwareIdService;
    private readonly EncryptionService _encryptionService;
    private readonly string _licenseFilePath;
    
    // Secret key để tạo license - Load từ config hoặc environment variable
    private readonly string _secretKey;
    
    public LicenseService(
        ILogger<LicenseService> logger,
        HardwareIdService hardwareIdService,
        EncryptionService encryptionService)
    {
        _logger = logger;
        _hardwareIdService = hardwareIdService;
        _encryptionService = encryptionService;
        
        // TODO: Load từ secure config trong production
        _secretKey = "AutoTrans-" + Environment.MachineName + "-2025";
        
        // DEV: Lưu vào thư mục new (cùng chỗ với exe) để dễ debug
        // PRODUCTION: Chuyển về AppData
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var projectRoot = Directory.GetParent(baseDir)?.Parent?.Parent?.Parent?.Parent?.FullName ?? baseDir;
        var dataPath = projectRoot; // Lưu trực tiếp vào thư mục new
        
        if (!Directory.Exists(dataPath))
            Directory.CreateDirectory(dataPath);
            
        _licenseFilePath = Path.Combine(dataPath, "license.dat");
        
        _logger.LogInformation("📂 LICENSE: File path set to: {Path}", _licenseFilePath);
    }

    /// <summary>
    /// Generate activation key từ email + hardware ID
    /// Format: KEY-XXXX-XXXX-XXXX-XXXX (4 segments, mỗi segment 4 ký tự)
    /// </summary>
    public string GenerateKey(string email, string hardwareId)
    {
        try
        {
            _logger.LogInformation("🔑 LICENSE: Generating key for email: {Email}, Hardware: {HardwareId}", 
                email, hardwareId);

            // Tạo timestamp (valid trong 10 phút)
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var expiryTime = timestamp + (10 * 60); // 10 minutes

            // Combine email + hardwareId + timestamp + secret
            var data = $"{email.ToLower()}|{hardwareId}|{expiryTime}|{_secretKey}";
            
            // Hash với SHA256
            using var sha256 = SHA256.Create();
            var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
            
            // Lấy 16 bytes đầu (32 hex chars)
            var hex = BitConverter.ToString(hashBytes, 0, 16).Replace("-", "");
            
            // Format thành KEY-XXXX-XXXX-XXXX-XXXX
            var key = $"KEY-{hex.Substring(0, 4)}-{hex.Substring(4, 4)}-{hex.Substring(8, 4)}-{hex.Substring(12, 4)}";
            
            _logger.LogInformation("✅ LICENSE: Key generated: {Key}, Expiry: {Expiry}", 
                key, DateTimeOffset.FromUnixTimeSeconds(expiryTime));
            
            return key;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ LICENSE: Failed to generate key");
            throw;
        }
    }

    /// <summary>
    /// Verify activation key
    /// </summary>
    public bool VerifyKey(string email, string key, string hardwareId, long createdTimestamp)
    {
        try
        {
            _logger.LogInformation("🔐 LICENSE: Verifying key for email: {Email}", email);

            // Check format
            if (string.IsNullOrWhiteSpace(key) || !key.StartsWith("KEY-"))
            {
                _logger.LogWarning("⚠️ LICENSE: Invalid key format");
                return false;
            }

            // Check expiry (10 minutes)
            var currentTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var expiryTime = createdTimestamp + (10 * 60);
            
            if (currentTime > expiryTime)
            {
                _logger.LogWarning("⚠️ LICENSE: Key expired - Created: {Created}, Current: {Current}", 
                    DateTimeOffset.FromUnixTimeSeconds(createdTimestamp),
                    DateTimeOffset.FromUnixTimeSeconds(currentTime));
                return false;
            }

            // Regenerate key để so sánh
            var data = $"{email.ToLower()}|{hardwareId}|{expiryTime}|{_secretKey}";
            using var sha256 = SHA256.Create();
            var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
            var hex = BitConverter.ToString(hashBytes, 0, 16).Replace("-", "");
            var expectedKey = $"KEY-{hex.Substring(0, 4)}-{hex.Substring(4, 4)}-{hex.Substring(8, 4)}-{hex.Substring(12, 4)}";

            var isValid = key.Equals(expectedKey, StringComparison.OrdinalIgnoreCase);
            
            _logger.LogInformation("🔐 LICENSE: Verification result: {IsValid}", isValid);
            return isValid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ LICENSE: Failed to verify key");
            return false;
        }
    }

    /// <summary>
    /// Save activated license
    /// </summary>
    public void SaveLicense(string email, string key, string hardwareId)
    {
        try
        {
            var license = new LicenseData
            {
                Email = email,
                Key = key,
                HardwareId = hardwareId,
                ActivatedDate = DateTime.Now,
                IsActivated = true
            };

            var json = JsonSerializer.Serialize(license, new JsonSerializerOptions 
            { 
                WriteIndented = true 
            });
            
            // Mã hóa với AES-256 + HMAC
            var encrypted = _encryptionService.EncryptWithSignature(json);
            
            // Remove read-only/hidden attributes if exists
            if (File.Exists(_licenseFilePath))
            {
                File.SetAttributes(_licenseFilePath, FileAttributes.Normal);
            }
            
            File.WriteAllBytes(_licenseFilePath, encrypted);
            
            // TODO: Set file hidden khi hoàn thiện app
            // File.SetAttributes(_licenseFilePath, FileAttributes.Hidden | FileAttributes.System);
            
            _logger.LogInformation("💾 LICENSE: Saved encrypted license for {Email}", email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ LICENSE: Failed to save license");
            throw;
        }
    }

    /// <summary>
    /// Load license từ file
    /// </summary>
    public LicenseData? LoadLicense()
    {
        try
        {
            if (!File.Exists(_licenseFilePath))
            {
                _logger.LogInformation("📂 LICENSE: No license file found");
                return null;
            }

            var encrypted = File.ReadAllBytes(_licenseFilePath);
            
            // Giải mã và verify HMAC
            var (isValid, json) = _encryptionService.DecryptAndVerify(encrypted);
            
            if (!isValid || string.IsNullOrEmpty(json))
            {
                _logger.LogWarning("⚠️ LICENSE: File tampered or invalid - Signature verification failed");
                return null;
            }
            
            var license = JsonSerializer.Deserialize<LicenseData>(json);
            
            if (license != null)
            {
                _logger.LogInformation("📂 LICENSE: Loaded encrypted license for {Email}, Activated: {Date}", 
                    license.Email, license.ActivatedDate);
            }
            
            return license;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ LICENSE: Failed to load license");
            return null;
        }
    }

    /// <summary>
    /// Check app đã được activate chưa
    /// </summary>
    public bool IsActivated()
    {
        try
        {
            var license = LoadLicense();
            if (license == null || !license.IsActivated)
                return false;

            // Verify hardware ID
            var isValidHardware = _hardwareIdService.VerifyHardwareId(license.HardwareId);
            
            if (!isValidHardware)
            {
                _logger.LogWarning("⚠️ LICENSE: Hardware ID mismatch - License may have been moved to different machine");
                return false;
            }

            _logger.LogInformation("✅ LICENSE: App is activated for {Email}", license.Email);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ LICENSE: Failed to check activation status");
            return false;
        }
    }

    /// <summary>
    /// Get license info
    /// </summary>
    public LicenseData? GetLicenseInfo()
    {
        return LoadLicense();
    }
}

/// <summary>
/// License data model
/// </summary>
public class LicenseData
{
    public string Email { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string HardwareId { get; set; } = string.Empty;
    public DateTime ActivatedDate { get; set; }
    public bool IsActivated { get; set; }
}
