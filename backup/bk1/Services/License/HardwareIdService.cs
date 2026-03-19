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
    /// Lấy Hardware ID duy nhất cho máy này - Quét sâu nhiều thông tin
    /// Format: HW-XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX (32 ký tự hex từ SHA256)
    /// </summary>
    public string GetHardwareId()
    {
        try
        {
            // Cache để tránh query WMI nhiều lần
            if (!string.IsNullOrEmpty(_cachedHardwareId))
                return _cachedHardwareId;

            _logger.LogInformation("🔍 HARDWARE: Deep scanning hardware components...");

            // Thu thập tất cả thông tin hardware
            var fingerprint = new System.Text.StringBuilder();

            // 1. CPU - Processor ID + Name
            var cpuId = GetCpuId();
            var cpuName = GetCpuName();
            fingerprint.Append($"CPU:{cpuId}|{cpuName}");
            _logger.LogInformation("🔍 CPU: ID={CpuId}, Name={CpuName}", 
                TruncateLog(cpuId), TruncateLog(cpuName));

            // 2. Motherboard - Serial + Manufacturer + Product
            var mbSerial = GetMotherboardSerial();
            var mbManufacturer = GetMotherboardManufacturer();
            var mbProduct = GetMotherboardProduct();
            fingerprint.Append($"|MB:{mbSerial}|{mbManufacturer}|{mbProduct}");
            _logger.LogInformation("🔍 MOTHERBOARD: Serial={MbSerial}, Mfr={Mfr}, Product={Product}", 
                TruncateLog(mbSerial), TruncateLog(mbManufacturer), TruncateLog(mbProduct));

            // 3. BIOS - Serial + Version + Manufacturer
            var biosSerial = GetBiosSerial();
            var biosVersion = GetBiosVersion();
            var biosMfr = GetBiosManufacturer();
            fingerprint.Append($"|BIOS:{biosSerial}|{biosVersion}|{biosMfr}");
            _logger.LogInformation("🔍 BIOS: Serial={BiosSerial}, Ver={BiosVer}, Mfr={BiosMfr}", 
                TruncateLog(biosSerial), TruncateLog(biosVersion), TruncateLog(biosMfr));

            // 4. Physical Disk - Serial Number (tất cả ổ cứng vật lý)
            var diskSerials = GetAllDiskSerials();
            fingerprint.Append($"|DISK:{string.Join(",", diskSerials)}");
            _logger.LogInformation("🔍 DISK: Found {Count} physical disks", diskSerials.Count);

            // 5. MAC Address - Tất cả network adapters vật lý
            var macAddresses = GetPhysicalMacAddresses();
            fingerprint.Append($"|MAC:{string.Join(",", macAddresses)}");
            _logger.LogInformation("🔍 NETWORK: Found {Count} physical adapters", macAddresses.Count);

            // 6. System UUID (nếu có)
            var systemUuid = GetSystemUuid();
            fingerprint.Append($"|UUID:{systemUuid}");
            _logger.LogInformation("🔍 SYSTEM: UUID={Uuid}", TruncateLog(systemUuid));

            // 7. Windows Product ID
            var windowsProductId = GetWindowsProductId();
            fingerprint.Append($"|WIN:{windowsProductId}");
            _logger.LogInformation("🔍 WINDOWS: ProductID={ProductId}", TruncateLog(windowsProductId));

            // Hash tất cả thông tin thành Hardware ID (32 ký tự từ SHA256)
            var combined = fingerprint.ToString();
            var hardwareId = GenerateDeepHardwareIdHash(combined);
            _cachedHardwareId = hardwareId;

            _logger.LogInformation("✅ HARDWARE: Deep Hardware ID generated: {HardwareId}", hardwareId);
            _logger.LogInformation("📊 HARDWARE: Total data collected: {Length} characters", combined.Length);
            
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
    /// Truncate log string để không quá dài
    /// </summary>
    private string TruncateLog(string? input)
    {
        if (string.IsNullOrEmpty(input)) return "N/A";
        return input.Length > 20 ? input.Substring(0, 20) + "..." : input;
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
        return "N/A";
    }

    /// <summary>
    /// Lấy tên CPU
    /// </summary>
    private string? GetCpuName()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor");
            foreach (ManagementObject obj in searcher.Get())
            {
                return obj["Name"]?.ToString()?.Trim();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get CPU Name");
        }
        return "N/A";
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
                var serial = obj["SerialNumber"]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(serial) && serial != "Default string")
                    return serial;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get Motherboard Serial");
        }
        return "N/A";
    }

    /// <summary>
    /// Lấy Motherboard Manufacturer
    /// </summary>
    private string? GetMotherboardManufacturer()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Manufacturer FROM Win32_BaseBoard");
            foreach (ManagementObject obj in searcher.Get())
            {
                return obj["Manufacturer"]?.ToString()?.Trim();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get Motherboard Manufacturer");
        }
        return "N/A";
    }

    /// <summary>
    /// Lấy Motherboard Product
    /// </summary>
    private string? GetMotherboardProduct()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Product FROM Win32_BaseBoard");
            foreach (ManagementObject obj in searcher.Get())
            {
                return obj["Product"]?.ToString()?.Trim();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get Motherboard Product");
        }
        return "N/A";
    }

    /// <summary>
    /// Lấy tất cả Disk Serial Numbers (tất cả ổ cứng vật lý)
    /// </summary>
    private List<string> GetAllDiskSerials()
    {
        var serials = new List<string>();
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT SerialNumber, Model FROM Win32_DiskDrive");
            foreach (ManagementObject obj in searcher.Get())
            {
                var serial = obj["SerialNumber"]?.ToString()?.Trim();
                var model = obj["Model"]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(serial))
                {
                    serials.Add($"{serial}:{model}");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get Disk Serials");
        }
        return serials.Count > 0 ? serials : new List<string> { "N/A" };
    }

    /// <summary>
    /// Lấy tất cả BIOS Serial Number
    /// </summary>
    private string? GetBiosSerial()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BIOS");
            foreach (ManagementObject obj in searcher.Get())
            {
                return obj["SerialNumber"]?.ToString()?.Trim();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get BIOS Serial");
        }
        return "N/A";
    }

    /// <summary>
    /// Lấy BIOS Version
    /// </summary>
    private string? GetBiosVersion()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Version FROM Win32_BIOS");
            foreach (ManagementObject obj in searcher.Get())
            {
                return obj["Version"]?.ToString()?.Trim();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get BIOS Version");
        }
        return "N/A";
    }

    /// <summary>
    /// Lấy BIOS Manufacturer
    /// </summary>
    private string? GetBiosManufacturer()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Manufacturer FROM Win32_BIOS");
            foreach (ManagementObject obj in searcher.Get())
            {
                return obj["Manufacturer"]?.ToString()?.Trim();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get BIOS Manufacturer");
        }
        return "N/A";
    }

    /// <summary>
    /// Lấy tất cả MAC Addresses của physical network adapters
    /// </summary>
    private List<string> GetPhysicalMacAddresses()
    {
        var macs = new List<string>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT MACAddress, Name, AdapterType FROM Win32_NetworkAdapter WHERE PhysicalAdapter=True AND MACAddress IS NOT NULL");
            foreach (ManagementObject obj in searcher.Get())
            {
                var mac = obj["MACAddress"]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(mac))
                {
                    macs.Add(mac);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get MAC Addresses");
        }
        return macs.Count > 0 ? macs : new List<string> { "N/A" };
    }

    /// <summary>
    /// Lấy System UUID từ Win32_ComputerSystemProduct
    /// </summary>
    private string? GetSystemUuid()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT UUID FROM Win32_ComputerSystemProduct");
            foreach (ManagementObject obj in searcher.Get())
            {
                return obj["UUID"]?.ToString()?.Trim();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get System UUID");
        }
        return "N/A";
    }

    /// <summary>
    /// Lấy Windows Product ID
    /// </summary>
    private string? GetWindowsProductId()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_OperatingSystem");
            foreach (ManagementObject obj in searcher.Get())
            {
                return obj["SerialNumber"]?.ToString()?.Trim();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ HARDWARE: Failed to get Windows Product ID");
        }
        return "N/A";
    }

    /// <summary>
    /// Hash combined hardware info thành Deep Hardware ID (32 ký tự)
    /// </summary>
    private string GenerateDeepHardwareIdHash(string input)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
        
        // Lấy 16 bytes đầu (32 hex chars) - mạnh hơn nhiều so với 8 bytes cũ
        var hex = BitConverter.ToString(hashBytes, 0, 16).Replace("-", "");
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
            return GenerateDeepHardwareIdHash(combined);
        }
        catch
        {
            // Worst case: Random ID (sẽ khác mỗi lần chạy)
            _logger.LogError("❌ HARDWARE: Cannot generate hardware ID, using random");
            return $"HW-{Guid.NewGuid().ToString("N").Substring(0, 32).ToUpper()}";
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
