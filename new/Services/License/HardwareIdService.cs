using System;
using System.Management;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Services.License;

/// <summary>
/// Service để lấy Hardware ID unique cho mỗi máy
/// Sử dụng CPU ID + Motherboard Serial để tạo fingerprint
/// </summary>
public class HardwareIdService
{
    private readonly ILogger<HardwareIdService> _logger;
    private string? _cachedHardwareId;

    public HardwareIdService(ILogger<HardwareIdService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Lấy Hardware ID duy nhất cho máy này
    /// Format: HW-XXXXXXXXXXXXXXXX (16 ký tự hex)
    /// </summary>
    public string GetHardwareId()
    {
        try
        {
            // Cache để tránh query WMI nhiều lần
            if (!string.IsNullOrEmpty(_cachedHardwareId))
                return _cachedHardwareId;

            _logger.LogInformation("🔍 HARDWARE: Getting hardware ID...");

            var cpuId = GetCpuId();
            var motherboardSerial = GetMotherboardSerial();
            var diskSerial = GetDiskSerial();

            // Combine 3 thông tin để tạo fingerprint
            var combined = $"{cpuId}|{motherboardSerial}|{diskSerial}";
            _logger.LogInformation("🔍 HARDWARE: Raw data - CPU: {Cpu}, MB: {Mb}, Disk: {Disk}", 
                cpuId != null ? cpuId.Substring(0, Math.Min(8, cpuId.Length)) : "N/A", 
                motherboardSerial != null ? motherboardSerial.Substring(0, Math.Min(8, motherboardSerial.Length)) : "N/A",
                diskSerial != null ? diskSerial.Substring(0, Math.Min(8, diskSerial.Length)) : "N/A");

            // Hash để tạo ID ngắn gọn và ẩn thông tin hardware
            var hardwareId = GenerateHardwareIdHash(combined);
            _cachedHardwareId = hardwareId;

            _logger.LogInformation("✅ HARDWARE: Hardware ID generated: {HardwareId}", hardwareId);
            return hardwareId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ HARDWARE: Failed to get hardware ID");
            // Fallback: Sử dụng machine name + user name
            return GenerateFallbackHardwareId();
        }
    }

    /// <summary>
    /// Lấy CPU ID (Processor ID)
    /// </summary>
    private string? GetCpuId()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT ProcessorId FROM Win32_Processor");
            foreach (ManagementObject obj in searcher.Get())
            {
                var cpuId = obj["ProcessorId"]?.ToString();
                if (!string.IsNullOrEmpty(cpuId))
                    return cpuId;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get CPU ID");
        }
        return null;
    }

    /// <summary>
    /// Lấy Motherboard Serial Number
    /// </summary>
    private string? GetMotherboardSerial()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BaseBoard");
            foreach (ManagementObject obj in searcher.Get())
            {
                var serial = obj["SerialNumber"]?.ToString();
                if (!string.IsNullOrEmpty(serial))
                    return serial;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get Motherboard Serial");
        }
        return null;
    }

    /// <summary>
    /// Lấy Disk Serial (ổ C:)
    /// </summary>
    private string? GetDiskSerial()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_PhysicalMedia");
            foreach (ManagementObject obj in searcher.Get())
            {
                var serial = obj["SerialNumber"]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(serial))
                    return serial;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get Disk Serial");
        }
        return null;
    }

    /// <summary>
    /// Hash combined hardware info thành ID ngắn gọn
    /// </summary>
    private string GenerateHardwareIdHash(string input)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
        
        // Lấy 8 bytes đầu (16 hex chars)
        var hex = BitConverter.ToString(hashBytes, 0, 8).Replace("-", "");
        return $"HW-{hex}";
    }

    /// <summary>
    /// Fallback Hardware ID khi không lấy được thông tin hardware
    /// Sử dụng Machine Name + User Name
    /// </summary>
    private string GenerateFallbackHardwareId()
    {
        try
        {
            var machineName = Environment.MachineName;
            var userName = Environment.UserName;
            var combined = $"{machineName}|{userName}";
            
            _logger.LogWarning("⚠️ HARDWARE: Using fallback ID based on machine/user name");
            return GenerateHardwareIdHash(combined);
        }
        catch
        {
            // Worst case: Random ID (sẽ khác mỗi lần chạy)
            _logger.LogError("❌ HARDWARE: Cannot generate hardware ID, using random");
            return $"HW-{Guid.NewGuid().ToString("N").Substring(0, 16).ToUpper()}";
        }
    }

    /// <summary>
    /// Verify hardware ID có khớp với máy hiện tại không
    /// </summary>
    public bool VerifyHardwareId(string storedHardwareId)
    {
        try
        {
            var currentHardwareId = GetHardwareId();
            var isMatch = currentHardwareId.Equals(storedHardwareId, StringComparison.OrdinalIgnoreCase);
            
            _logger.LogInformation("🔐 HARDWARE: Verifying hardware ID - Match: {IsMatch}", isMatch);
            return isMatch;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ HARDWARE: Failed to verify hardware ID");
            return false;
        }
    }
}
