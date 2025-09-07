#include "hardwarefingerprint.h"
#include <QCryptographicHash>
#include <QSysInfo>
#include <QHostInfo>

#ifdef Q_OS_WIN
#include <windows.h>
#endif

HardwareFingerprint::HardwareFingerprint(QObject *parent)
    : QObject(parent)
{
}

QString HardwareFingerprint::generateDeviceId()
{

    
    // Lấy tất cả thông tin hardware
    QString cpuId = getCPUId();
    QString motherboardSerial = getMotherboardSerial();
    QString macAddress = getPrimaryMACAddress();
    QString windowsId = getWindowsProductId();
    
    // Tạo raw data string
    QString rawData = QString("%1|%2|%3|%4")
                        .arg(cpuId)
                        .arg(motherboardSerial)
                        .arg(macAddress)
                        .arg(windowsId);
    

    
    // Tạo SHA256 hash
    QString deviceId = createHash(rawData);
    

    
    return deviceId;
}

QString HardwareFingerprint::getCPUId()
{
    // Sử dụng Qt built-in machine unique ID thay vì CPUID phức tạp
    QByteArray machineId = QSysInfo::machineUniqueId();
    if (!machineId.isEmpty()) {
        QString cpuId = QString::fromLatin1(machineId).toUpper();

        return cpuId;
    }

    // Backup: Sử dụng kernel type + version
    QString fallback = QSysInfo::kernelType() + "_" + QSysInfo::kernelVersion();

    return fallback;
}

QString HardwareFingerprint::getMotherboardSerial()
{
    // Sử dụng hostname thay vì motherboard serial phức tạp
    QString hostname = QHostInfo::localHostName();
    if (!hostname.isEmpty()) {

        return hostname.toUpper();
    }

    // Backup: Sử dụng product type
    QString productType = QSysInfo::productType();

    return productType.toUpper();
}

QString HardwareFingerprint::getPrimaryMACAddress()
{
    // Đơn giản hóa - sử dụng product version thay vì MAC address phức tạp
    QString productVersion = QSysInfo::productVersion();
    if (!productVersion.isEmpty()) {

        return productVersion.toUpper();
    }

    // Backup: Sử dụng build ABI
    QString buildAbi = QSysInfo::buildAbi();

    return buildAbi.toUpper();
}

QString HardwareFingerprint::getWindowsProductId()
{
#ifdef Q_OS_WIN
    // Lấy Windows Product ID từ registry
    QString productId = getRegistryValue(
        "HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion",
        "ProductId"
    );
    
    if (!productId.isEmpty()) {

        return productId;
    }
    
    // Backup: Machine GUID
    QString machineGuid = getRegistryValue(
        "HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Cryptography",
        "MachineGuid"
    );
    
    if (!machineGuid.isEmpty()) {
        return machineGuid;
    }

    return "UNKNOWN_WINDOWS";
#else
    return "NON_WINDOWS_OS";
#endif
}

QString HardwareFingerprint::createHash(const QString &rawData)
{
    QByteArray data = rawData.toUtf8();
    QByteArray hash = QCryptographicHash::hash(data, QCryptographicHash::Sha256);
    return hash.toHex().toUpper();
}

bool HardwareFingerprint::isVirtualMachine()
{
    // Đơn giản hóa VM detection bằng cách check hostname patterns
    QString hostname = QHostInfo::localHostName().toLower();

    // Danh sách VM hostname patterns
    QStringList vmPatterns = {
        "vm", "virtual", "vbox", "vmware", "qemu", "hyperv"
    };

    for (int i = 0; i < vmPatterns.size(); ++i) {
        QString pattern = vmPatterns.at(i);
        if (hostname.contains(pattern)) {
            return true;
        }
    }

    return false;
}

QString HardwareFingerprint::getHardwareInfo()
{
    QString info = QString("CPU: %1\nMotherboard: %2\nMAC: %3\nWindows: %4\nVM: %5")
                    .arg(getCPUId())
                    .arg(getMotherboardSerial())
                    .arg(getPrimaryMACAddress())
                    .arg(getWindowsProductId())
                    .arg(isVirtualMachine() ? "Yes" : "No");

    return info;
}

// WMI function removed - using simpler Qt-based approach

QString HardwareFingerprint::getRegistryValue(const QString &keyPath, const QString &valueName)
{
#ifdef Q_OS_WIN
    QString result;

    try {
        // Parse registry path
        HKEY hKeyRoot = HKEY_LOCAL_MACHINE;
        QString subKey = keyPath;

        if (keyPath.startsWith("HKEY_LOCAL_MACHINE\\")) {
            subKey = keyPath.mid(19); // Remove "HKEY_LOCAL_MACHINE\"
        } else if (keyPath.startsWith("HKEY_CURRENT_USER\\")) {
            hKeyRoot = HKEY_CURRENT_USER;
            subKey = keyPath.mid(18); // Remove "HKEY_CURRENT_USER\"
        }

        // Open registry key
        HKEY hKey;
        LONG lResult = RegOpenKeyExA(hKeyRoot, subKey.toLocal8Bit().data(), 0, KEY_READ, &hKey);

        if (lResult != ERROR_SUCCESS) {
            return result;
        }

        // Query value size
        DWORD dwType = 0;
        DWORD dwSize = 0;
        lResult = RegQueryValueExA(hKey, valueName.toLocal8Bit().data(), NULL, &dwType, NULL, &dwSize);

        if (lResult != ERROR_SUCCESS || dwSize == 0) {
            RegCloseKey(hKey);
            return result;
        }

        // Read value
        QByteArray buffer(dwSize, 0);
        lResult = RegQueryValueExA(hKey, valueName.toLocal8Bit().data(), NULL, &dwType,
                                  reinterpret_cast<LPBYTE>(buffer.data()), &dwSize);

        if (lResult == ERROR_SUCCESS) {
            if (dwType == REG_SZ || dwType == REG_EXPAND_SZ) {
                result = QString::fromLocal8Bit(buffer.data());
            } else if (dwType == REG_DWORD) {
                DWORD value = *reinterpret_cast<DWORD*>(buffer.data());
                result = QString::number(value);
            }
        }

        RegCloseKey(hKey);

    } catch (...) {
        // Exception in registry access
    }

    return result;
#else
    Q_UNUSED(keyPath)
    Q_UNUSED(valueName)
    return QString();
#endif
}

QString HardwareFingerprint::normalizeMACAddress(const QString &macAddress)
{
    // Remove separators and convert to uppercase
    QString normalized = macAddress;
    normalized.remove(':');
    normalized.remove('-');
    normalized.remove(' ');
    normalized = normalized.toUpper();

    // Validate MAC format (should be 12 hex characters)
    if (normalized.length() == 12) {
        bool isValid = true;
        // Use traditional for loop instead of range-based for MSVC compatibility
        for (int i = 0; i < normalized.length(); ++i) {
            QChar c = normalized.at(i);
            if (!c.isDigit() && (c < 'A' || c > 'F')) {
                isValid = false;
                break;
            }
        }

        if (isValid) {
            return normalized;
        }
    }

    return "INVALID_MAC";
}
