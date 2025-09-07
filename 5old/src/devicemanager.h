#ifndef DEVICEMANAGER_H
#define DEVICEMANAGER_H

#include <QObject>
#include <QJsonObject>
#include <QNetworkReply>
#include <QDateTime>

class SupabaseClient;

class DeviceManager : public QObject
{
    Q_OBJECT

public:
    explicit DeviceManager(SupabaseClient *supabaseClient, QObject *parent = nullptr);

    // Unified device operations
    void handleDeviceForUser(int userId, const QString &operation);
    void updateActiveUserOnDevice(int userId);
    void updateDeviceActivity(int deviceId = -1);
    
    // Device limit checking
    bool checkAccountLimitForDevice(const QString &hardwareFingerprint);
    int getMaxAccountsPerDevice();
    int countAccountsForDevice(const QString &hardwareFingerprint);

signals:
    void deviceOperationCompleted(const QString &operation, bool success);
    void deviceLimitExceeded(const QString &hardwareFingerprint);

private:
    // Core device operations
    void createNewDevice(int userId, const QJsonObject &deviceInfo);
    void updateExistingDevice(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo);
    void transferDeviceToUser(int deviceDbId, int newUserId, const QJsonObject &deviceInfo);
    
    // Device state management
    void setDeviceActive(int userId, const QJsonObject &deviceInfo);
    void incrementDeviceAccountCount(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo);
    void updateDeviceLoginOnly(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo);
    
    // Helper methods
    QJsonObject getDeviceInfo();
    QJsonObject createDeviceData(int userId, const QJsonObject &deviceInfo, bool isNewDevice = true);
    void logDeviceOperation(const QString &operation, int userId, const QString &deviceId);

private:
    SupabaseClient *m_supabaseClient;
};

#endif // DEVICEMANAGER_H
