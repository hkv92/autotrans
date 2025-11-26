using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Services.License;

/// <summary>
/// Service mã hóa/giải mã file với AES-256 + HMAC signature
/// Machine-bound key: File chỉ hoạt động trên máy tạo ra nó
/// </summary>
public class EncryptionService
{
    private readonly ILogger<EncryptionService> _logger;
    private readonly HardwareIdService _hardwareIdService;
    private const string PBKDF2_SALT = "AutoTrans-2025-SecureEncryption-V1";
    
    public EncryptionService(
        ILogger<EncryptionService> logger,
        HardwareIdService hardwareIdService)
    {
        _logger = logger;
        _hardwareIdService = hardwareIdService;
    }

    /// <summary>
    /// Mã hóa JSON data thành binary với signature
    /// Format: [HMAC 32 bytes] + [IV 16 bytes] + [Encrypted Data]
    /// </summary>
    public byte[] EncryptWithSignature(string jsonData)
    {
        try
        {
            var hardwareId = _hardwareIdService.GetHardwareId();
            var key = DeriveKey(hardwareId);
            
            using var aes = Aes.Create();
            aes.Key = key;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.GenerateIV();
            
            var iv = aes.IV;
            
            // Mã hóa data
            byte[] encrypted;
            using (var encryptor = aes.CreateEncryptor())
            using (var ms = new MemoryStream())
            {
                using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                using (var writer = new StreamWriter(cs))
                {
                    writer.Write(jsonData);
                }
                encrypted = ms.ToArray();
            }
            
            // Tạo HMAC signature cho (IV + Encrypted Data)
            var dataToSign = iv.Concat(encrypted).ToArray();
            byte[] signature;
            using (var hmac = new HMACSHA256(key))
            {
                signature = hmac.ComputeHash(dataToSign);
            }
            
            // Kết hợp: [Signature 32] + [IV 16] + [Encrypted]
            var result = signature.Concat(iv).Concat(encrypted).ToArray();
            
            _logger.LogInformation("🔐 ENCRYPT: Data encrypted - Size: {Size} bytes", result.Length);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ ENCRYPT: Failed to encrypt data");
            throw;
        }
    }

    /// <summary>
    /// Giải mã và verify HMAC signature
    /// Returns: (isValid, jsonData)
    /// </summary>
    public (bool isValid, string? jsonData) DecryptAndVerify(byte[] encryptedData)
    {
        try
        {
            if (encryptedData.Length < 48) // Min: 32 (HMAC) + 16 (IV)
            {
                _logger.LogWarning("⚠️ DECRYPT: Data too short, invalid format");
                return (false, null);
            }
            
            // Tách các phần: [Signature 32] + [IV 16] + [Encrypted]
            var signature = encryptedData.Take(32).ToArray();
            var iv = encryptedData.Skip(32).Take(16).ToArray();
            var encrypted = encryptedData.Skip(48).ToArray();
            
            var hardwareId = _hardwareIdService.GetHardwareId();
            var key = DeriveKey(hardwareId);
            
            // Verify HMAC signature
            var dataToVerify = iv.Concat(encrypted).ToArray();
            using (var hmac = new HMACSHA256(key))
            {
                var computedSignature = hmac.ComputeHash(dataToVerify);
                if (!signature.SequenceEqual(computedSignature))
                {
                    _logger.LogWarning("⚠️ DECRYPT: HMAC signature mismatch - File tampered or wrong machine");
                    return (false, null);
                }
            }
            
            // Giải mã data
            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            
            string jsonData;
            using (var decryptor = aes.CreateDecryptor())
            using (var ms = new MemoryStream(encrypted))
            using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
            using (var reader = new StreamReader(cs))
            {
                jsonData = reader.ReadToEnd();
            }
            
            _logger.LogInformation("✅ DECRYPT: Data decrypted and verified successfully");
            return (true, jsonData);
        }
        catch (CryptographicException ex)
        {
            _logger.LogWarning(ex, "⚠️ DECRYPT: Decryption failed - Invalid key or corrupted data");
            return (false, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ DECRYPT: Unexpected error during decryption");
            return (false, null);
        }
    }

    /// <summary>
    /// Derive AES key từ Hardware ID + Secret Salt
    /// Sử dụng PBKDF2 với 10000 iterations
    /// </summary>
    private byte[] DeriveKey(string hardwareId)
    {
        var password = $"{hardwareId}|{PBKDF2_SALT}";
        var salt = Encoding.UTF8.GetBytes(PBKDF2_SALT);
        
        using var pbkdf2 = new Rfc2898DeriveBytes(
            password,
            salt,
            iterations: 10000,
            HashAlgorithmName.SHA256);
        
        return pbkdf2.GetBytes(32); // 256 bits for AES-256
    }
}
