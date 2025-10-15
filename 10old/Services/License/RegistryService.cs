using System;
using Microsoft.Win32;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Services.License;

/// <summary>
/// Service để lưu thông tin trial vào Registry
/// Chống người dùng xóa cài lại để reset trial
/// </summary>
public class RegistryService
{
    private readonly ILogger<RegistryService> _logger;
    
    // Registry path: HKEY_LOCAL_MACHINE\SOFTWARE\AutoTrans
    private const string REGISTRY_PATH = @"SOFTWARE\AutoTrans";
    private const string INSTALL_DATE_KEY = "InstallDate";
    private const string HARDWARE_HASH_KEY = "HwHash";

    public RegistryService(ILogger<RegistryService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Lưu install date vào Registry (HKLM - cần quyền admin)
    /// </summary>
    public bool SaveInstallDate(DateTime installDate, string hardwareId)
    {
        try
        {
            using var key = Registry.LocalMachine.CreateSubKey(REGISTRY_PATH, true);
            if (key == null)
            {
                _logger.LogError("❌ REGISTRY: Cannot create registry key (need admin rights?)");
                return false;
            }

            // Lưu timestamp
            key.SetValue(INSTALL_DATE_KEY, installDate.ToBinary(), RegistryValueKind.QWord);
            
            // Lưu hash của hardware ID (ẩn thông tin)
            var hwHash = HashString(hardwareId);
            key.SetValue(HARDWARE_HASH_KEY, hwHash, RegistryValueKind.String);
            
            _logger.LogInformation("💾 REGISTRY: Saved install date: {Date}", installDate);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogWarning("⚠️ REGISTRY: Access denied - app not running as admin");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ REGISTRY: Failed to save install date");
            return false;
        }
    }

    /// <summary>
    /// Đọc install date từ Registry
    /// </summary>
    public DateTime? GetInstallDate()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(REGISTRY_PATH, false);
            if (key == null)
            {
                _logger.LogInformation("📂 REGISTRY: No registry key found");
                return null;
            }

            var value = key.GetValue(INSTALL_DATE_KEY);
            if (value == null)
            {
                _logger.LogInformation("📂 REGISTRY: No install date found");
                return null;
            }

            var binary = (long)value;
            var date = DateTime.FromBinary(binary);
            
            _logger.LogInformation("📂 REGISTRY: Retrieved install date: {Date}", date);
            return date;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ REGISTRY: Failed to get install date");
            return null;
        }
    }

    /// <summary>
    /// Check có phải lần đầu cài không (chưa có registry key)
    /// </summary>
    public bool IsFirstInstall()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(REGISTRY_PATH, false);
            var isFirst = key == null;
            _logger.LogInformation("🔍 REGISTRY: First install check: {IsFirst}", isFirst);
            return isFirst;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ REGISTRY: Failed to check first install");
            return true; // Assume first install nếu lỗi
        }
    }

    /// <summary>
    /// Verify hardware ID có khớp với registry không (chống dời license)
    /// </summary>
    public bool VerifyHardwareId(string currentHardwareId)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(REGISTRY_PATH, false);
            if (key == null)
                return true; // Chưa có registry, cho phép

            var storedHash = key.GetValue(HARDWARE_HASH_KEY)?.ToString();
            if (string.IsNullOrEmpty(storedHash))
                return true; // Chưa có hash, cho phép

            var currentHash = HashString(currentHardwareId);
            var isMatch = storedHash.Equals(currentHash, StringComparison.OrdinalIgnoreCase);
            
            _logger.LogInformation("🔐 REGISTRY: Hardware verify - Match: {IsMatch}", isMatch);
            return isMatch;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ REGISTRY: Failed to verify hardware ID");
            return true; // Allow nếu lỗi
        }
    }

    /// <summary>
    /// Detect reinstall attack (xóa cài lại để reset trial)
    /// So sánh install date trong Registry vs AppData
    /// </summary>
    public bool DetectReinstall(DateTime appDataInstallDate)
    {
        try
        {
            var registryDate = GetInstallDate();
            if (registryDate == null)
                return false; // Chưa có registry, không phải reinstall

            // Nếu AppData install date mới hơn Registry → Có thể đã xóa cài lại
            var isReinstall = appDataInstallDate > registryDate.Value.AddMinutes(5); // Cho phép sai lệch 5 phút
            
            if (isReinstall)
            {
                _logger.LogWarning("⚠️ REGISTRY: Reinstall detected! AppData: {AppData}, Registry: {Registry}",
                    appDataInstallDate, registryDate);
            }
            
            return isReinstall;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ REGISTRY: Failed to detect reinstall");
            return false;
        }
    }

    /// <summary>
    /// Hash string với SHA256
    /// </summary>
    private string HashString(string input)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
        return BitConverter.ToString(hashBytes).Replace("-", "");
    }

    /// <summary>
    /// Xóa registry key (for testing/debug)
    /// </summary>
    public bool DeleteRegistryKey()
    {
        try
        {
            Registry.LocalMachine.DeleteSubKey(REGISTRY_PATH, false);
            _logger.LogInformation("🗑️ REGISTRY: Deleted registry key");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ REGISTRY: Failed to delete registry key");
            return false;
        }
    }
}
