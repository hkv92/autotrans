#ifndef HARDWAREFINGERPRINT_H
#define HARDWAREFINGERPRINT_H

#include <QString>
#include <QObject>

/**
 * @brief Hardware Fingerprint System
 * 
 * Tạo device ID duy nhất dựa trên thông tin phần cứng:
 * - CPU ID (Processor Serial Number)
 * - Motherboard Serial (Mainboard UUID)
 * - MAC Address (Primary Network Adapter)
 * - Windows Product ID (OS Installation ID)
 * 
 * Mục đích: Chống hack dùng thử bằng cách tạo device ID khó fake
 */
class HardwareFingerprint : public QObject
{
    Q_OBJECT

public:
    explicit HardwareFingerprint(QObject *parent = nullptr);
    
    /**
     * @brief Tạo hardware fingerprint hoàn chỉnh
     * @return Device ID duy nhất (SHA256 hash của hardware info)
     */
    static QString generateDeviceId();
    
    /**
     * @brief Lấy thông tin CPU ID
     * @return CPU serial number hoặc CPU signature
     */
    static QString getCPUId();
    
    /**
     * @brief Lấy Motherboard Serial Number
     * @return Motherboard UUID từ WMI
     */
    static QString getMotherboardSerial();
    
    /**
     * @brief Lấy MAC Address của network adapter chính
     * @return Primary MAC address
     */
    static QString getPrimaryMACAddress();
    
    /**
     * @brief Lấy Windows Product ID
     * @return Windows installation unique ID từ registry
     */
    static QString getWindowsProductId();
    
    /**
     * @brief Tạo SHA256 hash từ raw hardware data
     * @param rawData Chuỗi thông tin hardware gốc
     * @return SHA256 hash (64 characters)
     */
    static QString createHash(const QString &rawData);
    
    /**
     * @brief Kiểm tra xem có phải máy ảo không
     * @return true nếu detect VM, false nếu physical machine
     */
    static bool isVirtualMachine();
    
    /**
     * @brief Lấy thông tin hardware đầy đủ cho debug
     * @return Chuỗi chứa tất cả hardware info (không hash)
     */
    static QString getHardwareInfo();

private:
    /**
     * @brief Lấy giá trị từ Windows Registry
     * @param keyPath Đường dẫn registry key
     * @param valueName Tên value cần lấy
     * @return Giá trị registry hoặc empty string nếu lỗi
     */
    static QString getRegistryValue(const QString &keyPath, const QString &valueName);

    /**
     * @brief Chuẩn hóa MAC address format
     * @param macAddress MAC address raw
     * @return MAC address đã chuẩn hóa (uppercase, no separators)
     */
    static QString normalizeMACAddress(const QString &macAddress);
};

#endif // HARDWAREFINGERPRINT_H
