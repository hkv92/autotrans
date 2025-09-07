#include "devicemanager.h"
#include "supabaseclient.h"
#include "hardwarefingerprint.h"
#include <QJsonDocument>
#include <QJsonArray>
#include <QJsonObject>
#include <QEventLoop>
#include <QUrl>
#include <QNetworkRequest>
#include <QNetworkReply>

DeviceManager::DeviceManager(SupabaseClient *supabaseClient, QObject *parent)
    : QObject(parent)
    , m_supabaseClient(supabaseClient)
{

}

// ================================
// UNIFIED DEVICE OPERATIONS
// ================================

void DeviceManager::handleDeviceForUser(int userId, const QString &operation)
{
    
    QJsonObject deviceInfo = getDeviceInfo();
    QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();
    
    // Check if device already exists
    QString endpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1&select=*")
                        .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);
    
    QNetworkReply *reply = m_supabaseClient->networkManager()->get(request);
    
    // Wait for response (synchronous for simplicity)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();
    
    if (reply->error() == QNetworkReply::NoError) {
        QJsonDocument doc = QJsonDocument::fromJson(reply->readAll());
        QJsonArray devices = doc.array();
        
        if (devices.isEmpty()) {
            // Device doesn't exist - create new one
            createNewDevice(userId, deviceInfo);
        } else {
            // Device exists - update based on operation
            QJsonObject existingDevice = devices[0].toObject();
            
            if (operation == "registration") {
                updateExistingDevice(existingDevice, userId, deviceInfo);
            } else if (operation == "login") {
                updateDeviceLoginOnly(existingDevice, userId, deviceInfo);
            }
        }
    } else {
        emit deviceOperationCompleted(operation, false);
    }
    
    reply->deleteLater();
}

void DeviceManager::updateActiveUserOnDevice(int userId)
{

    
    QJsonObject deviceInfo = getDeviceInfo();
    QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();
    
    // Update active_user_id for this device
    QJsonObject updateData;
    updateData["active_user_id"] = userId;
    updateData["is_active"] = true;
    updateData["last_login_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    updateData["last_active_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    updateData["updated_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);

    QString endpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1")
                        .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_supabaseClient->networkManager()->sendCustomRequest(request, "PATCH", doc.toJson());
    
    // Don't wait for response - fire and forget for performance
    connect(reply, &QNetworkReply::finished, [this, userId, reply]() {
        if (reply->error() == QNetworkReply::NoError) {
            emit deviceOperationCompleted("update_active_user", true);
        } else {
            emit deviceOperationCompleted("update_active_user", false);
        }
        reply->deleteLater();
    });
}

void DeviceManager::updateDeviceActivity(int deviceId)
{

    
    QJsonObject updateData;
    updateData["last_active_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    updateData["updated_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);

    QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceId);
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_supabaseClient->networkManager()->sendCustomRequest(request, "PATCH", doc.toJson());
    
    connect(reply, &QNetworkReply::finished, [this, deviceId, reply]() {
        if (reply->error() == QNetworkReply::NoError) {
            // Device activity updated successfully
        } else {
            // Failed to update device activity
        }
        reply->deleteLater();
    });
}

// ================================
// DEVICE LIMIT CHECKING
// ================================

bool DeviceManager::checkAccountLimitForDevice(const QString &hardwareFingerprint)
{
    int currentCount = countAccountsForDevice(hardwareFingerprint);
    int maxAccounts = getMaxAccountsPerDevice();
    

    
    bool withinLimit = currentCount < maxAccounts;
    if (!withinLimit) {
        emit deviceLimitExceeded(hardwareFingerprint);
    }
    
    return withinLimit;
}

int DeviceManager::getMaxAccountsPerDevice()
{
    QString maxAccountsStr = m_supabaseClient->getAppConfig("max_acc_register_per_device", "1");
    int maxAccounts = maxAccountsStr.toInt();
    
    if (maxAccounts < 1) {
        maxAccounts = 1;
    }
    
    return maxAccounts;
}

int DeviceManager::countAccountsForDevice(const QString &hardwareFingerprint)
{
    QString endpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1&select=account_register_count")
                        .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);
    
    QEventLoop loop;
    QNetworkReply *reply = m_supabaseClient->networkManager()->get(request);
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();
    
    int count = 0;
    if (reply->error() == QNetworkReply::NoError) {
        QJsonDocument doc = QJsonDocument::fromJson(reply->readAll());
        QJsonArray devices = doc.array();
        
        if (!devices.isEmpty()) {
            QJsonObject device = devices.first().toObject();
            count = device["account_register_count"].toInt();
        }
        
        // Device register count retrieved
    } else {
        // Failed to get register count
    }
    
    reply->deleteLater();
    return count;
}

// ================================
// CORE DEVICE OPERATIONS
// ================================

void DeviceManager::createNewDevice(int userId, const QJsonObject &deviceInfo)
{

    
    QJsonObject deviceData = createDeviceData(userId, deviceInfo, true);
    
    QString endpoint = "/rest/v1/autotrans_devices";
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);
    
    QJsonDocument doc(deviceData);
    QNetworkReply *reply = m_supabaseClient->networkManager()->post(request, doc.toJson());
    
    connect(reply, &QNetworkReply::finished, [this, userId, reply]() {
        if (reply->error() == QNetworkReply::NoError) {
            emit deviceOperationCompleted("create_device", true);
        } else {
            emit deviceOperationCompleted("create_device", false);
        }
        reply->deleteLater();
    });
}

void DeviceManager::updateExistingDevice(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo)
{
    int deviceDbId = existingDevice["id"].toInt();
    int currentUserId = existingDevice["active_user_id"].toInt();
    
    if (currentUserId == userId) {
        // Same user, just update activity (registration flow)
        QJsonObject updateData;
        updateData["last_active_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);
        updateData["updated_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);
        
        QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceDbId);
        QNetworkRequest request = m_supabaseClient->createRequest(endpoint);
        request.setRawHeader("Prefer", "return=minimal");
        
        QJsonDocument doc(updateData);
        QNetworkReply *reply = m_supabaseClient->networkManager()->sendCustomRequest(request, "PATCH", doc.toJson());
        
        connect(reply, &QNetworkReply::finished, [this, reply]() {
            emit deviceOperationCompleted("update_device", reply->error() == QNetworkReply::NoError);
            reply->deleteLater();
        });
    } else {
        // Different user, transfer device
        transferDeviceToUser(deviceDbId, userId, deviceInfo);
    }
}

void DeviceManager::updateDeviceLoginOnly(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo)
{
    int deviceDbId = existingDevice["id"].toInt();
    
    QJsonObject updateData;
    updateData["active_user_id"] = userId;
    updateData["last_login_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    updateData["last_active_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    updateData["updated_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    

    
    QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceDbId);
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");
    
    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_supabaseClient->networkManager()->sendCustomRequest(request, "PATCH", doc.toJson());
    
    connect(reply, &QNetworkReply::finished, [this, reply]() {
        emit deviceOperationCompleted("login_update", reply->error() == QNetworkReply::NoError);
        reply->deleteLater();
    });
}

void DeviceManager::transferDeviceToUser(int deviceDbId, int newUserId, const QJsonObject &deviceInfo)
{
    int trialMinutes = m_supabaseClient->getAppConfig("trial_minutes", "1440").toInt();
    
    QDateTime now = QDateTime::currentDateTime();
    QJsonObject updateData;
    updateData["active_user_id"] = newUserId;
    updateData["is_active"] = true;
    updateData["last_active_at"] = now.toString(Qt::ISODate);
    updateData["last_login_at"] = now.toString(Qt::ISODate);
    updateData["updated_at"] = now.toString(Qt::ISODate);
    updateData["trial_start_date"] = now.toString(Qt::ISODate);
    updateData["trial_end_date"] = now.addSecs(trialMinutes * 60).toString(Qt::ISODate);
    
    QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceDbId);
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");
    
    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_supabaseClient->networkManager()->sendCustomRequest(request, "PATCH", doc.toJson());
    
    connect(reply, &QNetworkReply::finished, [this, newUserId, reply]() {
        if (reply->error() == QNetworkReply::NoError) {
            // Device transferred successfully
        } else {
            // Failed to transfer device
        }
        emit deviceOperationCompleted("transfer_device", reply->error() == QNetworkReply::NoError);
        reply->deleteLater();
    });
}

// ================================
// HELPER METHODS
// ================================

QJsonObject DeviceManager::getDeviceInfo()
{
    QJsonObject deviceInfo;
    deviceInfo["device_id"] = HardwareFingerprint::generateDeviceId();
    deviceInfo["device_name"] = "PC";
    deviceInfo["os_info"] = "windows 11";
    deviceInfo["ip_address"] = "192.168.1.9"; // This should be dynamic in production
    deviceInfo["hardware_fingerprint"] = HardwareFingerprint::generateDeviceId();
    
    return deviceInfo;
}

QJsonObject DeviceManager::createDeviceData(int userId, const QJsonObject &deviceInfo, bool isNewDevice)
{
    QDateTime now = QDateTime::currentDateTime();
    int trialMinutes = m_supabaseClient->getAppConfig("trial_minutes", "1440").toInt();
    
    QJsonObject deviceData;
    // NOTE: active_user_id will be set only on successful login, not during registration
    deviceData["device_id"] = deviceInfo["device_id"];
    deviceData["device_name"] = deviceInfo["device_name"];
    deviceData["os_info"] = deviceInfo["os_info"];
    deviceData["ip_address"] = deviceInfo["ip_address"];
    deviceData["hardware_fingerprint"] = deviceInfo["hardware_fingerprint"];
    deviceData["account_register_count"] = isNewDevice ? 1 : QJsonValue(); // Only set for new devices
    deviceData["is_active"] = false; // Will be set to true on first login
    deviceData["last_active_at"] = now.toString(Qt::ISODate);
    deviceData["created_at"] = now.toString(Qt::ISODate);
    deviceData["updated_at"] = now.toString(Qt::ISODate);
    deviceData["trial_start_date"] = now.toString(Qt::ISODate);
    deviceData["trial_end_date"] = now.addSecs(trialMinutes * 60).toString(Qt::ISODate);
    
    return deviceData;
}

void DeviceManager::logDeviceOperation(const QString &operation, int userId, const QString &deviceId)
{
    // Device operation completed
}
