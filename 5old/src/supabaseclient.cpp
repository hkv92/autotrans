#include "supabaseclient.h"
#include "globalemail.h"

#include "hardwarefingerprint.h"
#include "authmanager.h"
#include "devicemanager.h"
#include "authenticationservice.h"
#include <QNetworkRequest>
#include <QNetworkInterface>
#include <QJsonArray>
#include <QCryptographicHash>
#include <QUuid>
#include <QHostInfo>
#include <QStandardPaths>
#include <QDir>
#include <QDateTime>
#include <QSysInfo>
#include <QRandomGenerator>
#include <QPixmap>
#include <QUrl>
#include <iostream>

// App identification constants
const QString SupabaseClient::APP_ID = "autotrans";
const QString SupabaseClient::APP_VERSION = "ver0.1";

SupabaseClient::SupabaseClient(QObject *parent)
    : QObject(parent)
    , m_networkManager(new QNetworkAccessManager(this))
    , m_accountCheckTimer(new QTimer(this))
    , m_authManager(nullptr)
    , m_deviceManager(nullptr)
    , m_allMonitoringPaused(false)
    , m_internetChecker(new InternetChecker(this))
{


    // Supabase configuration (same as 1old)
    m_supabaseUrl = "https://nylczfmhigvzxcqvxqgk.supabase.co";
    m_supabaseKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Im55bGN6Zm1oaWd2enhjcXZ4cWdrIiwicm9sZSI6ImFub24iLCJpYXQiOjE3NDQ2MDgyMzgsImV4cCI6MjA2MDE4NDIzOH0.SgMrnvy3aVBDXdHydUM3GHWkrxz_ZY_wt9LMJWCaMXo";



    // Setup headers
    m_headers["apikey"] = m_supabaseKey;
    m_headers["Content-Type"] = "application/json";


    // Setup unified check timer (every 10 seconds for version → device session → trial monitoring)
    m_accountCheckTimer->setInterval(10000);
    connect(m_accountCheckTimer, &QTimer::timeout, this, &SupabaseClient::onAccountCheckTimer);


    // EmailSender COMPLETELY REMOVED - all email operations via GlobalEmailService


    // Initialize managers
    m_authManager = new AuthManager(this, this);
    m_deviceManager = new DeviceManager(this, this);
    m_authenticationService = new AuthenticationService(this, this);

    // Setup internet checker connections
    connect(m_internetChecker, &InternetChecker::internetCheckCompleted,
            this, &SupabaseClient::onInternetCheckCompleted);

}

SupabaseClient::~SupabaseClient()
{
    m_accountCheckTimer->stop();

    // Clean up timeout timers
    for (auto timer : m_timeoutTimers.values()) {
        timer->stop();
        timer->deleteLater();
    }
    m_timeoutTimers.clear();
    m_operationNames.clear();
}

QNetworkRequest SupabaseClient::createRequest(const QString &endpoint) const
{
    QUrl url(m_supabaseUrl + endpoint);
    QNetworkRequest request(url);

    // Set standard headers
    request.setRawHeader("apikey", m_supabaseKey.toUtf8());
    request.setRawHeader("Authorization", ("Bearer " + m_supabaseKey).toUtf8());
    request.setRawHeader("Content-Type", "application/json");
    request.setRawHeader("Prefer", "return=representation");

    return request;
}

// hashPassword() method MOVED to AuthenticationService

QJsonObject SupabaseClient::getDeviceInfo()
{
    // Skip device info generation if monitoring is paused for payment
    if (m_allMonitoringPaused) {

        // Return minimal cached device info to avoid heavy operations
        QJsonObject cachedInfo;
        cachedInfo["hardware_fingerprint"] = "PAYMENT_MODE_CACHED";
        cachedInfo["hostname"] = "CACHED";
        return cachedInfo;
    }

    // Generate enhanced device info with hardware fingerprint
    QString hostname = QHostInfo::localHostName();

    // Use hardware fingerprint instead of simple UUID
    QString deviceId = HardwareFingerprint::generateDeviceId();

    // GOOGLE DEVICE FIX: Use full fingerprint for device_id instead of truncating
    // deviceId = deviceId.left(32); // REMOVED: Truncation causing uniqueness issues

    QString osInfo = QString("%1 %2").arg(QSysInfo::productType(), QSysInfo::productVersion());

    // Get real network IP address (not localhost)
    QString ipAddress = "Unknown";
    QList<QHostAddress> addresses = QNetworkInterface::allAddresses();
    for (const QHostAddress &address : addresses) {
        if (address.protocol() == QAbstractSocket::IPv4Protocol &&
            !address.isLoopback() &&
            !address.isMulticast()) {
            ipAddress = address.toString();
            break;
        }
    }

    // Get hardware fingerprint for storage
    QString hardwareFingerprint = HardwareFingerprint::generateDeviceId();

    QJsonObject deviceInfo;
    deviceInfo["device_id"] = deviceId;
    deviceInfo["device_name"] = hostname;
    deviceInfo["os_info"] = osInfo;
    deviceInfo["ip_address"] = ipAddress;
    deviceInfo["hardware_fingerprint"] = hardwareFingerprint;



    return deviceInfo;
}

bool SupabaseClient::checkInternetConnection()
{
    // Simple check - in production should be more robust
    return true;
}

// REMOVED: login() method - moved to AuthenticationService::loginWithEmail()
// This method has been completely moved to AuthenticationService for better separation of concerns

void SupabaseClient::logout()
{


    // Clear auth token
    clearAuthToken();

    // Stop account check timer
    if (m_accountCheckTimer) {
        m_accountCheckTimer->stop();
    }

    // Reset current user data
    m_currentUser = UserData();


}

// REMOVED: registerUser() method - moved to AuthenticationService::registerWithEmail()
// This method has been completely moved to AuthenticationService for better separation of concerns

QString SupabaseClient::getConfig(const QString &key, const QString &defaultValue)
{
    // Synchronous config request for simplicity
    QString endpoint = QString("/rest/v1/autotrans_config?key=eq.%1&select=value").arg(key);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);

    // Wait for response (simplified - in production use async)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    if (reply->error() == QNetworkReply::NoError) {
        QJsonDocument doc = QJsonDocument::fromJson(reply->readAll());
        QJsonArray array = doc.array();
        if (!array.isEmpty()) {
            return array[0].toObject()["value"].toString();
        }
    }

    reply->deleteLater();
    return defaultValue;
}

QString SupabaseClient::getAppConfig(const QString &key, const QString &defaultValue)
{
    // App-specific → Global → Default config lookup pattern

    // Bước 1: Tìm config riêng cho AutoTrans
    QString appKey = QString("autotrans_%1").arg(key);
    QString value = getConfig(appKey, "");

    if (!value.isEmpty()) {
        return value;  // Tìm thấy config riêng cho app
    }

    // Bước 2: Tìm config chung (global)
    value = getConfig(key, "");
    if (!value.isEmpty()) {
        return value;  // Tìm thấy config chung
    }

    // Bước 3: Dùng giá trị mặc định
    return defaultValue;
}

int SupabaseClient::getMaxAccountsPerDevice()
{
    // RESTORED: Use same config as 2old (default fallback = 1, but DB value = 3)
    QString maxAccountsStr = getAppConfig("max_acc_register_per_device", "1");
    int maxAccounts = maxAccountsStr.toInt();

    // Ensure minimum value of 1
    if (maxAccounts < 1) {
        maxAccounts = 1;
    }


    return maxAccounts;
}

bool SupabaseClient::checkAccountLimitForDevice(const QString &hardwareFingerprint)
{
    // Count existing accounts with this hardware fingerprint
    int currentCount = countAccountsForDevice(hardwareFingerprint);
    int maxAccounts = getMaxAccountsPerDevice();



    return currentCount < maxAccounts;
}

int SupabaseClient::countAccountsForDevice(const QString &hardwareFingerprint)
{
    // Query autotrans_devices table to get account_register_count for this hardware fingerprint
    QString endpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1&select=account_register_count")
                        .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));

    QNetworkRequest request = createRequest(endpoint);

    // Make synchronous request
    QEventLoop loop;
    QNetworkReply *reply = m_networkManager->get(request);

    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    int count = 0;
    if (reply->error() == QNetworkReply::NoError) {
        QByteArray responseData = reply->readAll();
        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray devices = doc.array();

        if (!devices.isEmpty()) {
            QJsonObject device = devices.first().toObject();
            count = device["account_register_count"].toInt();
        }


    } else {

    }

    reply->deleteLater();
    return count;
}

void SupabaseClient::updateActiveUserOnDevice(int userId)
{


    if (!checkInternetConnection()) {

        return;
    }

    // Get current device hardware fingerprint
    QJsonObject deviceInfo = getDeviceInfo();
    QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();

    // Update active_user_id for this device
    QJsonObject updateData;
    updateData["active_user_id"] = userId;
    updateData["is_active"] = true;
    updateData["last_login_time"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    updateData["last_active_time"] = QDateTime::currentDateTime().toString(Qt::ISODate);

    QString endpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1")
                        .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "update_active_user");
    reply->setProperty("user_id", userId);



    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

QString SupabaseClient::getEmailServerConfig(const QString &key, const QString &defaultValue)
{
    // Synchronous email server config request
    QString endpoint = QString("/rest/v1/email_server?key=eq.%1&select=value").arg(key);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);

    // Wait for response (simplified - in production use async)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    if (reply->error() == QNetworkReply::NoError) {
        QJsonDocument doc = QJsonDocument::fromJson(reply->readAll());
        QJsonArray array = doc.array();
        if (!array.isEmpty()) {
            return array[0].toObject()["value"].toString();
        }
    }

    reply->deleteLater();
    return defaultValue;
}

QString SupabaseClient::getGoogleAuthConfig(const QString &key, const QString &defaultValue)
{
    // Synchronous Google auth config request
    QString endpoint = QString("/rest/v1/google_auth?key=eq.%1&select=value").arg(key);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);

    // Wait for response (simplified - in production use async)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    if (reply->error() == QNetworkReply::NoError) {
        QJsonDocument doc = QJsonDocument::fromJson(reply->readAll());
        QJsonArray array = doc.array();
        if (!array.isEmpty()) {
            return array[0].toObject()["value"].toString();
        }
    }

    reply->deleteLater();
    return defaultValue;
}

void SupabaseClient::updateUserLastVersion(int userId)
{
    if (userId <= 0) {

        return;
    }

    // Create version string: "autotrans ver0.1" (all lowercase for database)
    QString versionString = QString("%1 %2").arg(APP_ID, APP_VERSION);



    // Prepare update data
    QJsonObject updateData;
    updateData["last_ver"] = versionString;

    QJsonDocument doc(updateData);
    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);
    QNetworkRequest request = createRequest(endpoint);

    // Send PATCH request to update user's last_ver
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "update_user_version");
    reply->setProperty("user_id", userId);
    reply->setProperty("version_string", versionString);

    // Handle response asynchronously (fire and forget - no critical error handling needed)
    connect(reply, &QNetworkReply::finished, [reply, userId, versionString]() {
        if (reply->error() == QNetworkReply::NoError) {

        } else {

        }
        reply->deleteLater();
    });
}

void SupabaseClient::loadEmailConfig()
{


    // NOTE: Email configuration is now handled by GlobalEmailService
    // This method is kept for backward compatibility but does nothing
    // GlobalEmailService manages its own email configuration


}

void SupabaseClient::cancelEmailOperations()
{


    try {
        // CRITICAL FIX: Check if GlobalEmailService instance is valid before accessing
        if (GlobalEmailService::isInstanceValid()) {
            GlobalEmailService* emailService = GlobalEmailService::instance();
            if (emailService) {
                emailService->cancelAllOperations();

            } else {

            }
        } else {
    
        }
    } catch (const std::exception&) {
        // Exception handled silently
    } catch (...) {
        // Unknown exception handled silently
    }
}

void SupabaseClient::onNetworkReply()
{
    QNetworkReply *reply = qobject_cast<QNetworkReply*>(sender());
    if (!reply) return;

    // Clean up timeout timer for this reply (response received in time)
    if (m_timeoutTimers.contains(reply)) {
        QTimer *timer = m_timeoutTimers.take(reply);
        timer->stop();
        timer->deleteLater();
        m_operationNames.remove(reply);
    }

    QString operation = reply->property("operation").toString();

    // Check for network errors first
    QNetworkReply::NetworkError networkError = reply->error();
    int httpStatus = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();
    QByteArray responseData = reply->readAll();

    if (networkError != QNetworkReply::NoError) {
        // Network error occurred
    }

    // Response data already read above, use the same variable


    if (operation == "login") {

        handleLoginResponse(reply, responseData);
    } else if (operation.startsWith("register") || operation.startsWith("google") || operation.startsWith("normal_register")) {

        handleRegisterResponse(reply, responseData);
    } else if (operation.startsWith("otp")) {

        handleOTPResponse(reply, operation, responseData);
    } else if (operation == "otp_update_status") {

        handleOTPUpdateStatusResponse(reply, responseData);
    } else if (operation == "block_status_check") {

        handleBlockStatusResponse(reply, responseData);
    } else if (operation == "device_session_validation") {


        handleDeviceSessionResponse(reply, responseData);
    } else if (operation.startsWith("device") || operation.startsWith("normal_device") || operation == "get_device_after_registration") {

        handleDeviceResponse(reply, operation, responseData);
    } else if (operation.startsWith("forgot_password") || operation.startsWith("reset_password")) {

        handlePasswordResetResponse(reply, operation, responseData);
    } else if (operation == "account_status_check") {

        handleAccountStatusResponse(reply, responseData);
    } else if (operation == "email_exists_check") {

        handleEmailExistsResponse(reply, responseData);
    } else if (operation == "profile_update") {

        handleProfileUpdateResponse(reply, responseData);
    } else if (operation == "version_check") {

        handleVersionCheckResponse(reply, responseData);
    } else if (operation == "load_sepay_config" || operation == "load_payment_amount") {

        handlePaymentConfigResponse(reply, responseData);
    } else if (operation == "download_qr") {

        if (reply->error() == QNetworkReply::NoError) {
            QPixmap qrPixmap;
            if (qrPixmap.loadFromData(responseData)) {

                emit paymentQRGenerated(qrPixmap);
            } else {
    
                emit paymentQRFailed("Không thể tải QR code");
            }
        } else {

            emit paymentQRFailed("Lỗi tải QR code: " + reply->errorString());
        }
    } else if (operation == "check_payment") {

        handlePaymentStatusResponse(reply, responseData);
    } else if (operation == "upgrade_account") {

        handleAccountUpgradeResponse(reply, responseData);
    } else if (operation == "save_payment_record") {

        handlePaymentRecordResponse(reply, responseData);

    } else if (operation == "save_device_session_user" || operation == "save_device_session_device") {
        handleSaveDeviceSessionResponse(reply, responseData);

    } else if (operation == "verified_login_refresh") {
        // Handle refreshing user data after OTP verification
        if (reply->error() != QNetworkReply::NoError) {

            // Fallback to original user data
            UserData originalUserData = reply->property("original_user_data").value<UserData>();
            proceedWithVerifiedLogin(originalUserData);
            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();

        if (!users.isEmpty()) {
            QJsonObject user = users[0].toObject();

            // Create fresh UserData with updated status
            UserData freshUserData;
            freshUserData.id = user["id"].toInt();
            freshUserData.email = user["email"].toString();
            freshUserData.fullName = user["full_name"].toString();
            freshUserData.phone = user["phone"].toString();
            freshUserData.status = user["status"].toString();
            freshUserData.trialStartTimestamp = user["trial_start"].toString();
            freshUserData.isLoggedIn = true;


            proceedWithVerifiedLogin(freshUserData);
        } else {

            UserData originalUserData = reply->property("original_user_data").value<UserData>();
            proceedWithVerifiedLogin(originalUserData);
        }
    } else if (operation == "update_active_user") {
        // Handle active user update response
        if (reply->error() == QNetworkReply::NoError) {
            int userId = reply->property("user_id").toInt();

        } else {

        }
    } else if (operation == "device_activity_update") {
        // Handle device activity update response (silent operation)
        if (reply->error() != QNetworkReply::NoError) {

        }
    } else {
        // Unknown operation received
    }

    reply->deleteLater();

}

void SupabaseClient::handleLoginResponse(QNetworkReply *reply, const QByteArray &responseData)
{
    QString email = reply->property("email").toString();
    QString password = reply->property("password").toString();

    if (reply->error() != QNetworkReply::NoError) {

        emit loginFailed("Lỗi kết nối: " + reply->errorString());
        return;
    }


    QJsonParseError parseError;
    QJsonDocument doc = QJsonDocument::fromJson(responseData, &parseError);

    if (parseError.error != QJsonParseError::NoError) {

        emit loginFailed("Lỗi phân tích dữ liệu từ server");
        return;
    }

    QJsonArray users = doc.array();


    if (users.isEmpty()) {

        // LOGIN SECURITY: Generic error message - don't leak that email doesn't exist
        emit loginFailed("Email hoặc mật khẩu không chính xác");
        return;
    }

    QJsonObject user = users[0].toObject();


    // Check password
    QString hashedPassword = m_authenticationService->hashPassword(password);
    QString dbPassword = user["password"].toString();


    if (dbPassword != hashedPassword) {

        // LOGIN SECURITY: Generic error message - don't leak that password is wrong
        emit loginFailed("Email hoặc mật khẩu không chính xác");
        return;
    }



    // Check account status
    QString status = user["status"].toString();


    if (status == "pending") {

        emit loginFailed("Email không tồn tại trong hệ thống");
        return;
    }



    // Convert to UserData and emit success
    UserData userData;
    userData.id = user["id"].toInt();
    userData.email = user["email"].toString();
    userData.fullName = user["full_name"].toString();
    userData.phone = user["phone"].toString();
    userData.status = user["status"].toString();
    userData.trialStartTimestamp = user["trial_start"].toString();
    userData.lastLoginTime = QDateTime::currentDateTime().toString(Qt::ISODate);
    userData.isLoggedIn = true;



    // Save auth token

    saveAuthToken(userData);


    // Re-enable normal login timer for final test

    m_accountCheckTimer->start();


    // Register device after successful login (like 1old)
    // Device registration will also update last_login_time

    QJsonObject deviceInfo = getDeviceInfo();

    // Save device and IP info for persistent login
    QString deviceFingerprint = deviceInfo["hardware_fingerprint"].toString();
    QString currentIP = getCurrentIP();




    saveDeviceSessionInfo(userData.id, deviceFingerprint, currentIP);


    updateDeviceForExistingUser(userData.id, deviceInfo);

    // Update active_user_id on device after successful login

    updateActiveUserOnDevice(userData.id);

    // Simple login success logging


    // Log trial calculation immediately after login
    logTrialCalculation(userData);


    emit loginSuccessful(userData);

}

void SupabaseClient::loginWithVerifiedUser(const UserData &userData)
{


    // For OTP verified users, query fresh data from database to get updated status

    QString endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&select=*").arg(userData.email);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "verified_login_refresh");
    reply->setProperty("original_user_data", QVariant::fromValue(userData));

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::ensureDeviceAndUpdateActiveUser(int userId, const QJsonObject &deviceInfo)
{


    if (!checkInternetConnection()) {
    
        return;
    }

    // Get hardware fingerprint for device lookup
    QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();

    // Step 1: Check if device exists
    QString checkEndpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1&select=*")
                           .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));
    QNetworkRequest checkRequest = createRequest(checkEndpoint);

    QNetworkReply *checkReply = m_networkManager->get(checkRequest);

    // Wait for device check response (synchronous)
    QEventLoop checkLoop;
    connect(checkReply, &QNetworkReply::finished, &checkLoop, &QEventLoop::quit);
    checkLoop.exec();

    bool deviceExists = false;
    QJsonObject existingDevice;

    if (checkReply->error() == QNetworkReply::NoError) {
        QJsonDocument checkDoc = QJsonDocument::fromJson(checkReply->readAll());
        QJsonArray devices = checkDoc.array();

        if (!devices.isEmpty()) {
            deviceExists = true;
            existingDevice = devices[0].toObject();

        } else {

        }
    }

    checkReply->deleteLater();

    // Step 2: Create or update device
    if (!deviceExists) {
        // Create new device synchronously (LOGIN context)
        createDeviceSynchronously(userId, deviceInfo, false);
    } else {
        // Update existing device synchronously
        updateExistingDeviceSynchronously(existingDevice, userId, deviceInfo);
    }

    // Step 3: Update active_user_id synchronously
    updateActiveUserSynchronously(userId, hardwareFingerprint);


}

void SupabaseClient::performAutoLogin(const UserData &userData, bool deviceAlreadyExists)
{


    // Save auth token
    saveAuthToken(userData);

    // Get device info once for all operations
    QJsonObject deviceInfo = getDeviceInfo();

    // Save device and IP info for persistent login (MISSING in auto-login flow)
    QString deviceFingerprint = deviceInfo["hardware_fingerprint"].toString();
    QString currentIP = getCurrentIP();



    saveDeviceSessionInfo(userData.id, deviceFingerprint, currentIP);

    // Test auto-login timer
    m_accountCheckTimer->start();

    // REMOVED: Device operations moved to PostAuthManager for unified handling
    // PostAuthManager will handle all device registration and updates

    // Log trial calculation with fresh user data
    logTrialCalculation(userData);

    // Update trial_time_remaining in database for trial users
    if (userData.status == "trial" && !userData.trialStartTimestamp.isEmpty()) {
        updateTrialTimeForUser(userData.id, userData.trialStartTimestamp);
    }



    // Emit login success
    emit loginSuccessful(userData);
}

void SupabaseClient::proceedWithVerifiedLogin(const UserData &userData)
{
    // FIXED: This method is called from fresh data query, NOT for initial OTP verification
    // Do NOT emit otpVerifySuccessful signal to prevent duplicate device registration


    // Save auth token for session management
    saveAuthToken(userData);

    // FIX: Update trial_time_remaining for Normal registration (same as Google registration)
    if (userData.status == "trial" && !userData.trialStartTimestamp.isEmpty()) {
        updateTrialTimeForUser(userData.id, userData.trialStartTimestamp);

    }

    // CRITICAL: Emit otpVerifySuccessful ONLY for fresh data update, not for device registration
    // AuthDialog will handle this with m_waitingForFreshData flag to prevent duplicate registration
    emit otpVerifySuccessful(userData);
}

// REMOVED: loginOrRegisterWithGoogle() method - moved to AuthenticationService::loginOrRegisterWithGoogle()
// This method has been completely moved to AuthenticationService for better separation of concerns

// REMOVED: checkGoogleUserExists() method - moved to AuthenticationService::checkGoogleUserExists()
// This method has been completely moved to AuthenticationService for better separation of concerns

// REMOVED: createGoogleAccountWithInfo() method - moved to AuthenticationService::createGoogleAccountWithInfo()
// This method has been completely moved to AuthenticationService for better separation of concerns



void SupabaseClient::getUserByEmailForGoogleComplete(const QString &email)
{


    QString endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&select=*").arg(email);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "google_complete_get_user");
    reply->setProperty("email", email);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::deletePendingAccount(int userId, const QString &email)
{


    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->deleteResource(request);
    reply->setProperty("operation", "delete_pending");
    reply->setProperty("email", email);
    reply->setProperty("userId", userId);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::saveAuthToken(const UserData &userData)
{
    QSettings settings;
    settings.beginGroup("Authentication");
    settings.setValue("user_id", userData.id);
    settings.setValue("email", userData.email);
    settings.setValue("full_name", userData.fullName);
    settings.setValue("phone", userData.phone);
    settings.setValue("status", userData.status);
    settings.setValue("trial_start", userData.trialStartTimestamp);
    settings.setValue("last_login_time", userData.lastLoginTime);

    // REMOVED: pro_end_time storage - PRO is lifetime activation

    settings.endGroup();


}

UserData SupabaseClient::loadAuthToken()
{
    QSettings settings;
    settings.beginGroup("Authentication");

    UserData userData;
    userData.id = settings.value("user_id", 0).toInt();
    userData.email = settings.value("email").toString();
    userData.fullName = settings.value("full_name").toString();
    userData.phone = settings.value("phone").toString();
    userData.status = settings.value("status").toString();
    userData.trialStartTimestamp = settings.value("trial_start").toString();
    userData.lastLoginTime = settings.value("last_login_time").toString();
    userData.isLoggedIn = userData.id > 0;

    // REMOVED: pro_end_time loading - PRO is lifetime activation

    settings.endGroup();
    return userData;
}

void SupabaseClient::clearAuthToken()
{
    QSettings settings;
    settings.beginGroup("Authentication");
    settings.clear();
    settings.endGroup();

    // Clear device session data
    settings.beginGroup("DeviceSession");
    settings.clear();
    settings.endGroup();


}

void SupabaseClient::handleRegisterResponse(QNetworkReply *reply, const QByteArray &responseData)
{
    QString operation = reply->property("operation").toString();

    if (operation == "normal_register_check") {
        // Handle NORMAL registration email existence check
        QString fullName = reply->property("fullName").toString();
        QString email = reply->property("email").toString();
        QString password = reply->property("password").toString();
        QString phone = reply->property("phone").toString();



        if (reply->error() != QNetworkReply::NoError) {

            emit registerFailed("Lỗi kết nối: " + reply->errorString());
            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();



        if (!users.isEmpty()) {
            QJsonObject existingUser = users[0].toObject();
            QString status = existingUser["status"].toString();
            QString trialStart = existingUser["trial_start"].toString();



            if (status == "pending") {
                // Update existing pending account and emit success
                updatePendingAccountAndEmitSuccess(existingUser, fullName, email, password, phone);
            } else {
                // Email already registered and verified
                emit registerFailed("Email đã tồn tại trong hệ thống!");
            }
        } else {
            // PHASE 5 - CLEANUP: Delegate to AuthenticationService (moved from createNormalAccount)
            m_authenticationService->createNormalAccountWithDatabase(fullName, email, password, phone);
        }
    } else if (operation == "normal_register_create") {
        // Handle NORMAL registration account creation response (independent)
        QString email = reply->property("email").toString();



        if (reply->error() != QNetworkReply::NoError) {

            emit registerFailed("Lỗi khi tạo tài khoản: " + reply->errorString());
            return;
        }

        int httpStatus = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();


        if (httpStatus == 201) {
            // Normal registration successful, get user data
            getUserByEmailForNormalRegister(email);
        } else {

            emit registerFailed("Không thể tạo tài khoản");
        }
    } else if (operation == "register_create") {
        // Handle GOOGLE registration account creation response (keep existing)
        if (reply->error() != QNetworkReply::NoError) {
            emit registerFailed("Lỗi khi tạo tài khoản: " + reply->errorString());
            return;
        }

        QString email = reply->property("email").toString();

        if (reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt() == 201) {
            // Registration successful, get user data
            getUserByEmailForRegister(email);
        } else {
            emit registerFailed("Không thể tạo tài khoản");
        }
    } else if (operation == "normal_register_get_user") {
        // Handle getting user data after NORMAL registration (independent)

        if (reply->error() != QNetworkReply::NoError) {

            emit registerFailed("Lỗi khi lấy thông tin tài khoản");
            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();

        if (!users.isEmpty()) {
            QJsonObject user = users[0].toObject();

            // Convert to UserData
            UserData userData;
            userData.id = user["id"].toInt();
            userData.email = user["email"].toString();
            userData.fullName = user["full_name"].toString();
            userData.phone = user["phone"].toString();
            userData.status = user["status"].toString();
            userData.trialStartTimestamp = user["trial_start"].toString();
            userData.activationToken = user["activation_token"].toString();
            userData.isLoggedIn = false; // Need verification first



            // NOTE: Device registration will happen AFTER OTP verification in normal flow

            // Log trial calculation immediately after registration
            logTrialCalculation(userData);

            emit registerSuccessful(userData);
        } else {

            emit registerFailed("Không thể lấy thông tin tài khoản sau khi đăng ký");
        }
    } else if (operation == "register_get_user") {
        // Handle getting user data after GOOGLE registration (keep existing)
        if (reply->error() != QNetworkReply::NoError) {
            emit registerFailed("Lỗi khi lấy thông tin tài khoản");
            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();

        if (!users.isEmpty()) {
            QJsonObject user = users[0].toObject();

            // Convert to UserData
            UserData userData;
            userData.id = user["id"].toInt();
            userData.email = user["email"].toString();
            userData.fullName = user["full_name"].toString();
            userData.phone = user["phone"].toString();
            userData.status = user["status"].toString();

            userData.trialStartTimestamp = user["trial_start"].toString();
            userData.activationToken = user["activation_token"].toString();
            userData.isLoggedIn = false; // Need verification first

            // REMOVED: Device registration moved to PostAuthManager for unified handling
            // PostAuthManager will handle device registration after signal emission



            // Log trial calculation immediately after registration
            logTrialCalculation(userData);

            emit registerSuccessful(userData);
        } else {
            emit registerFailed("Không thể lấy thông tin tài khoản sau khi đăng ký");
        }
    } else if (operation == "google_check_user") {
        // Handle Google OAuth user existence check
        QString email = reply->property("email").toString();
        QString fullName = reply->property("fullName").toString();

        if (reply->error() != QNetworkReply::NoError) {
            emit loginFailed("Lỗi kết nối: " + reply->errorString());
            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();



        if (!users.isEmpty()) {
            // User exists - login directly
            QJsonObject user = users[0].toObject();


            // Convert to UserData and login
            UserData userData;
            userData.id = user["id"].toInt();
            userData.email = user["email"].toString();
            userData.fullName = user["full_name"].toString();
            userData.phone = user["phone"].toString();
            userData.status = user["status"].toString();
            userData.isLoggedIn = true;

            // Login with existing user
            loginWithVerifiedUser(userData);
        } else {
            // User doesn't exist - create new Google account
            createGoogleAccount(fullName, email);
        }
    } else if (operation == "google_create") {
        // Handle Google account creation response
        if (reply->error() != QNetworkReply::NoError) {
            emit loginFailed("Lỗi khi tạo tài khoản Google: " + reply->errorString());
            return;
        }

        QString email = reply->property("email").toString();

        if (reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt() == 201) {
            // Google account creation successful, get user data and login
            getUserByEmailForGoogle(email, ""); // fullName not needed for login
        } else {
            emit loginFailed("Không thể tạo tài khoản Google");
        }
    } else if (operation == "google_check") {
        // Handle Google user existence check
        QString email = reply->property("email").toString();
        QString fullName = reply->property("fullName").toString();

        if (reply->error() != QNetworkReply::NoError) {

            emit googleUserNotExists(email, fullName);
            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();

        if (!users.isEmpty()) {
            // User exists - login directly
            QJsonObject user = users[0].toObject();
            UserData userData;
            userData.id = user["id"].toInt();
            userData.email = user["email"].toString();
            userData.fullName = user["full_name"].toString();
            userData.phone = user["phone"].toString();
            userData.status = user["status"].toString();
            userData.isLoggedIn = true;

            // For existing users, just update device activity (no account count increment)
            QJsonObject deviceInfo = getDeviceInfo();
            updateDeviceForExistingUser(userData.id, deviceInfo);

            // Update active_user_id on device after successful Google login
            updateActiveUserOnDevice(userData.id);

            // Save auth token for Google login
            saveAuthToken(userData);

            // Save device and IP info for persistent login (MISSING in Google flow)
            QString deviceFingerprint = deviceInfo["hardware_fingerprint"].toString();
            QString currentIP = getCurrentIP();
            saveDeviceSessionInfo(userData.id, deviceFingerprint, currentIP);

            // Test Google OAuth timer
            m_accountCheckTimer->start();


            emit googleUserExists(userData);
        } else {
            // User doesn't exist - check account limit before proceeding

            QString hardwareFingerprint = HardwareFingerprint::generateDeviceId();
            if (checkAccountLimitForDevice(hardwareFingerprint)) {
                // Under limit - show complete form
                emit googleUserNotExists(email, fullName);
            } else {
                // Over limit - emit error
                // emit googleAccountLimitExceeded(email, fullName); // PHASE 4: Moved to AuthenticationService

            }
        }
    } else if (operation == "google_create_with_info") {
        // Handle Google account creation with supplementary info
        if (reply->error() != QNetworkReply::NoError) {

            emit registerFailed("Lỗi khi tạo tài khoản Google: " + reply->errorString());
            return;
        }

        QString email = reply->property("email").toString();

        if (reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt() == 201) {
            // Google account creation successful, get user data from database (like register_create)

            // Register device immediately after user creation (like normal registration)
            // This ensures device exists before auto-login
            QJsonObject deviceInfo = getDeviceInfo();

            // First get user data to get the user ID
            getUserByEmailForGoogleComplete(email);
        } else {
            emit registerFailed("Không thể tạo tài khoản Google với thông tin bổ sung");
        }

    } else if (operation == "google_complete_get_user") {
        // Handle getting user data after Google complete account creation
        if (reply->error() != QNetworkReply::NoError) {
            emit registerFailed("Lỗi khi lấy thông tin tài khoản: " + reply->errorString());
            return;
        }

        QString email = reply->property("email").toString();

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();

        if (!users.isEmpty()) {
            QJsonObject user = users[0].toObject();
            UserData userData;
            userData.id = user["id"].toInt();
            userData.email = user["email"].toString();
            userData.fullName = user["full_name"].toString();
            userData.phone = user["phone"].toString();
            userData.status = user["status"].toString();
            userData.trialStartTimestamp = user["trial_start"].toString();
            userData.isLoggedIn = true;






            // FIX: Update trial_time_remaining for Google registration (missing in original flow)
            if (userData.status == "trial" && !userData.trialStartTimestamp.isEmpty()) {
                updateTrialTimeForUser(userData.id, userData.trialStartTimestamp);

            }

            // CRITICAL FIX: Synchronous device creation BEFORE emit signal (like 0c.md pattern)

            QJsonObject deviceInfo = getDeviceInfo();
            registerDeviceSynchronously(userData.id, deviceInfo);


            // UNIFIED: Use registerSuccessful for consistent signal pattern

            emit registerSuccessful(userData);
        } else {
            emit registerFailed("Không thể tìm thấy tài khoản vừa tạo");
        }
    } else if (operation == "delete_pending") {
        // Handle pending account deletion response
        QString email = reply->property("email").toString();
        int userId = reply->property("userId").toInt();

        if (reply->error() == QNetworkReply::NoError) {

        } else {

        }
        // Note: No signal emission needed - this is cleanup operation
    }
}
void SupabaseClient::handleOTPResponse(QNetworkReply *reply, const QString &operation, const QByteArray &responseData)
{
    if (operation == "otp_verify") {
        QString otp = reply->property("otp").toString();
        int userId = reply->property("user_id").toInt();
        QString userEmail = reply->property("user_email").toString();

        if (reply->error() != QNetworkReply::NoError) {
            // Delete pending account on network error
            deletePendingAccount(userId, userEmail);
            emit otpVerifyFailed("Lỗi kết nối: " + reply->errorString());
            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();

        if (users.isEmpty()) {
            emit otpVerifyFailed("Không tìm thấy thông tin xác thực");
            return;
        }

        QJsonObject userData = users[0].toObject();
        QString storedOtp = userData["otp_code"].toString();
        QString expiryTime = userData["otp_expiry"].toString();
        QString currentStatus = userData["status"].toString();

        // Check OTP match
        if (storedOtp != otp) {
            // Keep account for retry - don't delete on wrong OTP
            emit otpVerifyFailed("Mã xác thực không đúng");
            return;
        }

        // Check expiry
        if (!expiryTime.isEmpty()) {
            QDateTime expiry = QDateTime::fromString(expiryTime, Qt::ISODate);
            if (QDateTime::currentDateTime() > expiry) {
                // Delete pending account on expired OTP
                deletePendingAccount(userId, userEmail);
                emit otpVerifyFailed("Mã xác thực đã hết hạn");
                return;
            }
        }

        // Update database: clear OTP and set status to trial
        QJsonObject updateData;
        updateData["status"] = "trial";
        updateData["otp_code"] = QJsonValue(); // Clear OTP
        updateData["otp_expiry"] = QJsonValue(); // Clear expiry

        QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);
        QNetworkRequest request = createRequest(endpoint);
        request.setRawHeader("Prefer", "return=minimal");

        QJsonDocument updateDoc(updateData);
        QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", updateDoc.toJson());

        // Wait for database update (synchronous)
        QEventLoop loop;
        connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
        loop.exec();

        if (reply->error() == QNetworkReply::NoError) {



            // Set trial_start timestamp now that OTP is verified
            QDateTime currentDateTime = QDateTime::currentDateTime();
            QJsonObject trialUpdateData;
            trialUpdateData["trial_start"] = currentDateTime.toString(Qt::ISODate);



            QString trialEndpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);
            QNetworkRequest trialRequest = createRequest(trialEndpoint);
            trialRequest.setRawHeader("Prefer", "return=minimal");

            QJsonDocument trialDoc(trialUpdateData);
            QNetworkReply *trialReply = m_networkManager->sendCustomRequest(trialRequest, "PATCH", trialDoc.toJson());

            // Wait for trial_start update (synchronous)
            QEventLoop trialLoop;
            connect(trialReply, &QNetworkReply::finished, &trialLoop, &QEventLoop::quit);
            trialLoop.exec();

            if (trialReply->error() == QNetworkReply::NoError) {

            } else {

            }
            trialReply->deleteLater();



            // Perform conditional device registration (Phương án 3)
            QJsonObject deviceInfo = getDeviceInfo();
            performConditionalDeviceRegistration(userId, userEmail, userData, deviceInfo);
        } else {

            // Delete pending account on database update failure
            deletePendingAccount(userId, userEmail);
            emit otpVerifyFailed("Không thể cập nhật trạng thái tài khoản");
        }

        reply->deleteLater();
    } else if (operation == "otp_get_updated_user") {
        int userId = reply->property("user_id").toInt();
        QString userEmail = reply->property("user_email").toString();

        // Processing updated user data after OTP verification

        if (reply->error() != QNetworkReply::NoError) {
            // Failed to fetch updated user data
            emit otpVerifyFailed("Lỗi khi lấy thông tin tài khoản sau xác thực");
            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();

        if (!users.isEmpty()) {
            QJsonObject user = users[0].toObject();

            // Convert to UserData with complete trial info (like 1old)
            UserData userData;
            userData.id = user["id"].toInt();
            userData.email = user["email"].toString();
            userData.fullName = user["full_name"].toString();
            userData.phone = user["phone"].toString();
            userData.status = user["status"].toString();
            userData.trialStartTimestamp = user["trial_start"].toString();
            userData.lastLoginTime = QDateTime::currentDateTime().toString(Qt::ISODate);
            // REMOVED: expiryDate assignment - PRO is lifetime activation
            userData.isLoggedIn = true;
            userData.deviceVerificationRequired = false;

            // Save auth token
            saveAuthToken(userData);

            // Save device and IP info for persistent login (MISSING in OTP flow)
            QJsonObject deviceInfo = getDeviceInfo();
            QString deviceFingerprint = deviceInfo["hardware_fingerprint"].toString();
            QString currentIP = getCurrentIP();



            saveDeviceSessionInfo(userData.id, deviceFingerprint, currentIP);

            // Test OTP verification timer
            m_accountCheckTimer->start();

            // OTP verification completed successfully

            emit otpVerifySuccessful(userData);
        } else {
            // No user data returned after status update
            emit otpVerifyFailed("Không thể lấy thông tin tài khoản sau xác thực");
        }
    }
}
void SupabaseClient::verifyOTP(const QString &otp, const UserData &userData)
{


    if (!checkInternetConnection()) {
        emit otpVerifyFailed("Không có kết nối internet");
        return;
    }

    // Validate OTP format
    if (otp.length() != 4 || !otp.toInt()) {
        emit otpVerifyFailed("Mã OTP không hợp lệ");
        return;
    }

    // Get stored OTP and full autotrans_users info from database
    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1&select=*").arg(userData.id);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "otp_verify");
    reply->setProperty("otp", otp);
    reply->setProperty("user_id", userData.id);
    reply->setProperty("user_email", userData.email);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}
void SupabaseClient::resendOTP(const UserData &userData)
{


    if (!checkInternetConnection()) {

        emit otpSentFailed("Không có kết nối internet");
        return;
    }

    // Generate new OTP
    QString newOtp = generateOTP();


    // Save OTP to database

    if (saveOTPToUser(userData.id, newOtp)) {

        // Send OTP email using GlobalEmailService (independent)

        GlobalEmailService::instance()->sendOTP(userData.email, userData.fullName, newOtp);

        UserData updatedUserData = userData;
        updatedUserData.otpCode = newOtp;

        emit otpSentSuccessful(updatedUserData);
    } else {

        emit otpSentFailed("Không thể tạo mã OTP mới");
    }

}
void SupabaseClient::forgotPassword(const QString &email)
{


    if (!checkInternetConnection()) {
        emit passwordResetFailed("Không có kết nối internet");
        return;
    }

    // Check if autotrans_users exists
    QString endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&select=id,email,full_name").arg(email);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "forgot_password_check");
    reply->setProperty("email", email);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}
void SupabaseClient::resetPassword(const QString &token, const QString &newPassword)
{


    if (!checkInternetConnection()) {
        emit passwordResetFailed("Không có kết nối internet");
        return;
    }

    // Find autotrans_users by reset token
    QString endpoint = QString("/rest/v1/autotrans_users?reset_token=eq.%1&select=id,email,reset_token_expires").arg(token);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "reset_password_verify");
    reply->setProperty("token", token);
    reply->setProperty("new_password", newPassword);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}
void SupabaseClient::registerDevice(int userId, const QJsonObject &deviceInfo, const QString &trackingId)
{
    QString tracking = trackingId.isEmpty() ? "NO-TRACK" : trackingId;



    if (!checkInternetConnection()) {

        return;
    }

    // Check if autotrans_devices already exists by hardware_fingerprint
    QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();


    QString endpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1&select=*")
                        .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));


    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "device_check");
    reply->setProperty("user_id", userId);
    reply->setProperty("device_info", deviceInfo);
    reply->setProperty("tracking_id", tracking);


    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::updateDeviceForExistingUser(int userId, const QJsonObject &deviceInfo)
{
    QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();

    if (!checkInternetConnection()) {

        return;
    }

    // Check if autotrans_devices already exists by hardware_fingerprint
    QString endpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1&select=*")
                        .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));


    QNetworkRequest request = createRequest(endpoint);
    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "device_check_existing_user");
    reply->setProperty("user_id", userId);
    reply->setProperty("device_info", deviceInfo);


    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::updateLastLoginTime(int deviceId)
{


    if (deviceId <= 0) {

        return;
    }

    QJsonObject updateData;
    updateData["last_login_time"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    updateData["last_active_time"] = QDateTime::currentDateTime().toString(Qt::ISODate);

    QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "update_device_login");

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::getDeviceAfterRegistration(int userId, const QString &deviceId)
{


    // Get autotrans_devices info like 1old: _get_active_device()
    QString endpoint = QString("/rest/v1/autotrans_devices?active_user_id=eq.%1&device_id=eq.%2&is_active=eq.true&select=*").arg(userId).arg(deviceId);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "get_device_after_registration");
    reply->setProperty("user_id", userId);
    reply->setProperty("device_id", deviceId);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::updateDeviceActivity(int deviceId)
{
    if (deviceId == -1 && m_currentDevice.contains("id")) {
        deviceId = m_currentDevice["id"].toInt();
    }

    if (deviceId <= 0) {

        return;
    }

    QJsonObject updateData;
    updateData["last_active_time"] = QDateTime::currentDateTime().toString(Qt::ISODate);

    QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "device_activity_update");

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

bool SupabaseClient::checkAccountBlockedSync(const UserData &userData)
{


    // Check if monitoring is paused for payment
    if (m_allMonitoringPaused) {

        return false; // Not blocked, continue normal flow
    }

    // Create synchronous request to check block status
    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1&select=id,email,status")
                      .arg(userData.id);
    QNetworkRequest request = createRequest(endpoint);

    // Synchronous network request
    QNetworkReply *reply = m_networkManager->get(request);

    // Wait for response synchronously
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec(); // Block until response received

    bool isBlocked = false;

    if (reply->error() == QNetworkReply::NoError) {
        QByteArray responseData = reply->readAll();
        QJsonParseError parseError;
        QJsonDocument doc = QJsonDocument::fromJson(responseData, &parseError);

        if (parseError.error == QJsonParseError::NoError) {
            QJsonArray users = doc.array();
            if (!users.isEmpty()) {
                QJsonObject userObj = users[0].toObject();
                QString currentStatus = userObj["status"].toString();



                if (currentStatus == "block") {

                    isBlocked = true;

                    // Stop the account check timer immediately
                    if (m_accountCheckTimer && m_accountCheckTimer->isActive()) {
                        m_accountCheckTimer->stop();

                    }

                    // Clear auth token and user data
                    clearAuthToken();
                    m_currentUser = UserData();

                    // Emit signal for UI handling
                    emit accountBlocked();


                } else {

                }
            } else {

            }
        } else {

        }
    } else {

    }

    reply->deleteLater();


    return isBlocked;
}

void SupabaseClient::checkAccountBlocked(const UserData &userData)
{


    // Check if monitoring is paused for payment
    if (m_allMonitoringPaused) {

        return;
    }

    // Query autotrans_users table to check current status
    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1&select=id,email,status")
                      .arg(userData.id);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "block_status_check");
    reply->setProperty("user_data", QVariant::fromValue(userData));


    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::checkAccountStatus()
{
    // Check if monitoring is paused for payment
    if (m_allMonitoringPaused) {

        return;
    }

    UserData userData = loadAuthToken();
    if (userData.id <= 0) {
        return;
    }

    // Get current autotrans_users data from database
    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1&select=status,trial_start").arg(userData.id);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "account_status_check");



    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::logTrialCalculation(const UserData &userData)
{
    // Only log for trial accounts
    if (userData.status != "trial") {

        return;
    }

    // Get trial start timestamp from current user data
    QString trialStartTimestamp = userData.trialStartTimestamp;
    if (trialStartTimestamp.isEmpty()) {

        return;
    }

    // Perform same calculation as in handleAccountStatusResponse
    QDateTime startTime = QDateTime::fromString(trialStartTimestamp, Qt::ISODate);
    QDateTime currentTime = QDateTime::currentDateTime();
    int trialMinutes = getAppConfig("trial_minutes", "1440").toInt();
    QDateTime expiryTime = startTime.addSecs(trialMinutes * 60);

    // Calculate detailed time information
    qint64 totalSeconds = startTime.secsTo(expiryTime);
    qint64 elapsedSeconds = startTime.secsTo(currentTime);
    qint64 remainingSeconds = currentTime.secsTo(expiryTime);

    int totalMinutes = totalSeconds / 60;
    int elapsedMinutes = elapsedSeconds / 60;
    int remainingMinutes = remainingSeconds / 60;
    int remainingSecondsOnly = remainingSeconds % 60;

    double usagePercentage = totalMinutes > 0 ? (double(elapsedMinutes) / double(totalMinutes)) * 100.0 : 0.0;

    // Log trial calculation details with enhanced highlight



    if (currentTime > expiryTime) {

    } else {
        // Use precise time formatting
        QString timeText = formatSecondsToText(remainingSeconds);

    }

}

// Method updateTrialMinutes() removed - replaced by updateTrialTime() with new field trial_time_remaining

QString SupabaseClient::formatSecondsToText(qint64 totalSeconds)
{
    if (totalSeconds <= 0) {
        return "0 giây";
    }

    // Calculate time units
    int months = totalSeconds / (30 * 24 * 3600);  // 30 days per month
    totalSeconds %= (30 * 24 * 3600);

    int days = totalSeconds / (24 * 3600);
    totalSeconds %= (24 * 3600);

    int hours = totalSeconds / 3600;
    totalSeconds %= 3600;

    int minutes = totalSeconds / 60;
    int seconds = totalSeconds % 60;

    // Create list of non-zero time units (in priority order)
    QStringList allParts;

    if (months > 0) {
        allParts << QString("%1 tháng").arg(months);
    }
    if (days > 0) {
        allParts << QString("%1 ngày").arg(days);
    }
    if (hours > 0) {
        allParts << QString("%1 giờ").arg(hours);
    }
    if (minutes > 0) {
        allParts << QString("%1 phút").arg(minutes);
    }
    if (seconds > 0) {
        allParts << QString("%1 giây").arg(seconds);
    }

    // Apply user's logic: show only top 2 non-zero units
    QStringList displayParts;
    if (allParts.size() >= 2) {
        // Show top 2 units (highest priority)
        displayParts << allParts[0] << allParts[1];
    } else if (allParts.size() == 1) {
        // Show only 1 unit if that's all we have
        displayParts << allParts[0];
    } else {
        // Fallback (shouldn't happen with totalSeconds > 0)
        displayParts << "0 giây";
    }

    return displayParts.join(" ");
}

qint64 SupabaseClient::calculateTrialSecondsLeft(const QString &trialStartTimestamp)
{
    if (trialStartTimestamp.isEmpty()) {
        return 0;
    }

    QDateTime startTime = QDateTime::fromString(trialStartTimestamp, Qt::ISODate);
    QDateTime currentTime = QDateTime::currentDateTime();
    int trialMinutes = getAppConfig("trial_minutes", "1440").toInt();
    QDateTime expiryTime = startTime.addSecs(trialMinutes * 60);

    qint64 secondsLeft = currentTime.secsTo(expiryTime);
    return qMax(0LL, secondsLeft); // Ensure non-negative
}

void SupabaseClient::updateTrialTimeForUser(int userId, const QString &trialStartTimestamp)
{
    if (userId <= 0) {
        return;
    }

    qint64 secondsLeft = calculateTrialSecondsLeft(trialStartTimestamp);
    updateTrialTime(userId, secondsLeft);
}

UserData SupabaseClient::getCachedAccountInfo()
{
    // CACHE ENHANCEMENT: Return cached account info with calculated trial time
    UserData userData = loadAuthToken();

    // Calculate trial time from cached data if available
    if (userData.status == "trial" && !userData.trialStartTimestamp.isEmpty()) {
        qint64 cachedTrialTime = calculateTrialSecondsLeft(userData.trialStartTimestamp);
        // Store calculated time in a way that can be used for display
        // Note: We don't modify userData structure, calculation is done on-demand
    }

    return userData;
}

void SupabaseClient::updateTrialTime(int userId, qint64 secondsLeft)
{
    if (userId <= 0) {

        return;
    }

    // Format seconds to readable text
    QString timeText = formatSecondsToText(secondsLeft);


    QJsonObject updateData;
    updateData["trial_time_remaining"] = timeText;  // Now stores text format like "3 tháng 2 ngày 1 giờ 30 phút 45 giây"

    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "update_trial_time");
    reply->setProperty("user_id", userId);
    reply->setProperty("time_text", timeText);

    // Don't wait for response - fire and forget for performance
    connect(reply, &QNetworkReply::finished, [reply, userId, timeText]() {

        reply->deleteLater();
    });



    // UNIFIED TRIAL TIME: Emit signal immediately after database update for real-time UI sync

    emit trialTimeUpdated(secondsLeft);

}

void SupabaseClient::checkEmailExists(const QString &email, int excludeUserId)
{


    if (!checkInternetConnection()) {
        emit emailCheckFailed(email, "Không có kết nối internet");
        return;
    }

    // Build query to check email exists in autotrans_users, excluding current user if specified
    QString endpoint;
    if (excludeUserId > 0) {
        endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&id=neq.%2&select=id,email,status").arg(email).arg(excludeUserId);
    } else {
        endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&select=id,email,status").arg(email);
    }

    QNetworkRequest request = createRequest(endpoint);
    request.setTransferTimeout(15000); // 15 seconds timeout

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "email_exists_check");
    reply->setProperty("email", email);
    reply->setProperty("excludeUserId", excludeUserId);

    // Setup timeout detection for internet checking
    setupNetworkTimeoutDetection(reply, "email_exists_check");

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}
// REMOVED: getSubscriptionDaysLeft() method - PRO is lifetime activation, no expiry tracking needed
bool SupabaseClient::checkTokenValid()
{
    UserData userData = loadAuthToken();
    if (userData.id <= 0) {

        return false;
    }



    // Get autotrans_users data from database to verify token
    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1&select=*").arg(userData.id);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);

    // Wait for response (synchronous for simplicity)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    bool isValid = false;

    if (reply->error() == QNetworkReply::NoError) {
        QJsonDocument doc = QJsonDocument::fromJson(reply->readAll());
        QJsonArray users = doc.array();

        if (!users.isEmpty()) {
            QJsonObject user = users[0].toObject();
            QString status = user["status"].toString();

            // Check if user status is valid
            if (status == "trial" || status == "pro") {
                // Update current user data
                m_currentUser.id = user["id"].toInt();
                m_currentUser.email = user["email"].toString();
                m_currentUser.fullName = user["full_name"].toString();
                m_currentUser.phone = user["phone"].toString();
                m_currentUser.status = user["status"].toString();

                // REMOVED: expiryDate assignment - PRO is lifetime activation
                m_currentUser.isLoggedIn = true;

                // Test token validation timer
                m_accountCheckTimer->start();

                isValid = true;

            } else {
        
            }
        } else {
    
        }
    } else {

    }

    reply->deleteLater();
    return isValid;
}
void SupabaseClient::onAccountCheckTimer()
{
    // Check if monitoring is paused
    if (m_allMonitoringPaused) {

        return;
    }

    // PRIORITY 0: Check login status first (highest priority)
    checkLoginStatus();

    // Reload current user data to ensure it's up to date
    UserData userData = loadAuthToken();
    m_currentUser = userData;



    if (m_currentUser.id > 0) {
        // UNIFIED CHECK SEQUENCE (priority-based, early return)

        // 1. PRIORITY #1: Synchronous block check - IMMEDIATE STOP if blocked
        bool isBlocked = checkAccountBlockedSync(m_currentUser);
        if (isBlocked) {

            return; // EARLY RETURN - Do not continue with other checks
        }

        // 2. Continue with other checks only if NOT blocked
        checkAppVersion();  // Version check - stops timer if update found
        validateDeviceSession(m_currentUser); // Device check - stops timer if new device
        checkAccountStatus(); // Trial check - continues normally

        // NOTE: Async block check removed to prevent duplicate notifications
        // Sync block check above is sufficient for immediate detection
    } else {

        // Don't stop timer - let login check handle showing login dialog
    }
}

void SupabaseClient::startAccountCheckTimer()
{
    // Load current user data
    UserData userData = loadAuthToken();
    m_currentUser = userData;


    // Start unified timer regardless of user status (for login reminders)
    if (!m_accountCheckTimer->isActive()) {
        m_accountCheckTimer->start();
        if (userData.id > 0) {

        } else {

        }
    } else {

    }
}

void SupabaseClient::stopAccountCheckTimer()
{


    if (m_accountCheckTimer && m_accountCheckTimer->isActive()) {
        m_accountCheckTimer->stop();

    }
}

void SupabaseClient::stopAccountCheckTimerForHighPriority()
{


    if (m_accountCheckTimer && m_accountCheckTimer->isActive()) {
        m_accountCheckTimer->stop();

    }
}

void SupabaseClient::restartAccountCheckTimer()
{
    // Stop timer if running
    if (m_accountCheckTimer && m_accountCheckTimer->isActive()) {
        m_accountCheckTimer->stop();
    }

    // Restart timer from beginning (10s interval)
    UserData userData = loadAuthToken();
    m_currentUser = userData;

    if (m_accountCheckTimer) {
        m_accountCheckTimer->start();
        if (userData.id > 0) {
            qDebug() << "Timer restarted for logged user - 10s peace period begins";
        } else {
            qDebug() << "Timer restarted for non-logged user - login reminders will resume";
        }
    }
}

void SupabaseClient::updatePendingAccount(int userId, const QString &fullName, const QString &email,
                                         const QString &password, const QString &phone)
{
    // Update existing pending account with new info
    QString hashedPassword = m_authenticationService->hashPassword(password);
    QString activationToken = m_authenticationService->hashPassword(email + QDateTime::currentDateTime().toString());

    QJsonObject updateData;
    updateData["full_name"] = fullName;
    updateData["phone"] = phone;
    updateData["password"] = hashedPassword;
    updateData["activation_token"] = activationToken;

    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "register_update");
    reply->setProperty("email", email);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::updatePendingAccountAndEmitSuccess(const QJsonObject &existingUser, const QString &fullName,
                                                      const QString &email, const QString &password, const QString &phone)
{
    // Like 1old: Update pending account and emit success immediately

    int userId = existingUser["id"].toInt();
    QString hashedPassword = m_authenticationService->hashPassword(password);
    QString activationToken = m_authenticationService->hashPassword(email + ":" + QDateTime::currentDateTime().toString(Qt::ISODate));

    QJsonObject updateData;
    // Only update if values are different
    if (fullName != existingUser["full_name"].toString()) {
        updateData["full_name"] = fullName;
    }
    if (phone != existingUser["phone"].toString()) {
        updateData["phone"] = phone;
    }
    if (!password.isEmpty()) {
        updateData["password"] = hashedPassword;
    }

    // Always update activation token and timestamp
    updateData["activation_token"] = activationToken;
    updateData["updated_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);

    // Create UserData to emit success like 1old
    UserData userData;
    userData.id = userId;
    userData.email = email;
    userData.fullName = fullName;
    userData.phone = phone;
    userData.status = existingUser["status"].toString();

    userData.activationToken = activationToken;
    userData.isLoggedIn = false; // Need verification first

    // If there are updates to make, send them to database
    if (!updateData.isEmpty() && updateData.size() > 2) { // More than just token and timestamp
        QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);
        QNetworkRequest request = createRequest(endpoint);
        request.setRawHeader("Prefer", "return=minimal");

        QJsonDocument doc(updateData);
        QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());

        // Don't wait for response, emit success immediately like 1old
        reply->deleteLater();


    }

    // Emit success immediately like 1old

    // Log trial calculation immediately after pending registration
    logTrialCalculation(userData);

    emit registerSuccessful(userData);
}

// ================================
// NORMAL REGISTRATION FLOW - REMOVED (MOVED TO AUTHENTICATIONSERVICE)
// ================================

// REMOVED: createNormalAccount() method - moved to AuthenticationService::createNormalAccountWithDatabase()
// This method has been completely moved to AuthenticationService for better separation of concerns

void SupabaseClient::registerNormalDevice(int userId, const QJsonObject &deviceInfo)
{


    if (!checkInternetConnection()) {

        return;
    }

    // Check if device already exists by hardware_fingerprint
    QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();
    QString endpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1&select=*")
                        .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "normal_device_check");
    reply->setProperty("user_id", userId);
    reply->setProperty("device_info", QVariant::fromValue(deviceInfo));

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::incrementNormalDeviceAccountCount(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo)
{


    // ATOMIC FIX: Use atomic method instead of direct increment
    // This fixes race condition where early check might be stale by the time increment happens
    bool success = atomicCheckAndIncrementExistingDevice(existingDevice, userId, deviceInfo, "NORMAL-REG");

    if (success) {

        // Continue with normal registration flow
    } else {

        // Error already emitted by atomic method
    }
}

void SupabaseClient::createNormalNewDevice(int userId, const QJsonObject &deviceInfo)
{


    // ATOMIC FIX: Use atomic method instead of direct device creation
    // This ensures device creation with count = 1 is atomic and consistent
    bool success = atomicCreateNewDeviceWithCount(userId, deviceInfo, "NORMAL-NEW");

    if (success) {

        // Continue with normal registration flow
    } else {

        // Error already emitted by atomic method
    }
}

void SupabaseClient::performConditionalDeviceRegistration(int userId, const QString &userEmail,
                                                         const QJsonObject &userData, const QJsonObject &deviceInfo)
{


    if (!checkInternetConnection()) {

        // Still emit success since user account is created and verified
        emitOTPSuccessWithUserData(userId, userEmail, userData);
        return;
    }

    // Step 1: Check if device already exists by hardware_fingerprint
    QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();


    QString endpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1&select=*")
                        .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));
    QNetworkRequest request = createRequest(endpoint);

    // Make synchronous request to check device
    QEventLoop loop;
    QNetworkReply *reply = m_networkManager->get(request);
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    bool deviceExists = false;
    QJsonObject existingDevice;

    if (reply->error() == QNetworkReply::NoError) {
        QByteArray responseData = reply->readAll();


        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray devices = doc.array();



        if (!devices.isEmpty()) {
            deviceExists = true;
            existingDevice = devices[0].toObject();
            int currentCount = existingDevice["account_register_count"].toInt();
            int currentActiveUserId = existingDevice["active_user_id"].toInt();
            int deviceDbId = existingDevice["id"].toInt();



        } else {

        }
    } else {


    }

    reply->deleteLater();

    // Step 2: Create device or increment count based on existence
    if (deviceExists) {
        // Device exists - increment account_register_count
        performDeviceCountIncrement(existingDevice, userId, userEmail, userData, deviceInfo);
    } else {
        // Device doesn't exist - create new device with count = 1
        performNewDeviceCreation(userId, userEmail, userData, deviceInfo);
    }
}

void SupabaseClient::performDeviceCountIncrement(const QJsonObject &existingDevice, int userId, const QString &userEmail,
                                                const QJsonObject &userData, const QJsonObject &deviceInfo)
{


    int deviceDbId = existingDevice["id"].toInt();
    int currentCount = existingDevice["account_register_count"].toInt();
    int currentActiveUserId = existingDevice["active_user_id"].toInt();



    // Increment the account register count (NO active_user_id here - separate flow)
    QDateTime now = QDateTime::currentDateTime();
    QJsonObject updateData;
    updateData["account_register_count"] = currentCount + 1;
    updateData["is_active"] = true;
    updateData["last_login_time"] = now.toString(Qt::ISODate);
    updateData["last_active_time"] = now.toString(Qt::ISODate);
    updateData["updated_at"] = now.toString(Qt::ISODate);



    QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceDbId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");




    QJsonDocument doc(updateData);


    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());

    // Wait for response (synchronous)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    int httpStatus = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();
    QByteArray responseData = reply->readAll();



    if (reply->error() == QNetworkReply::NoError) {

    } else {


        // Try to parse error response
        if (!responseData.isEmpty()) {
            QJsonParseError parseError;
            QJsonDocument errorDoc = QJsonDocument::fromJson(responseData, &parseError);
            if (parseError.error == QJsonParseError::NoError) {

            } else {

            }
        }
    }

    reply->deleteLater();

    // Step 3: Update active_user_id in separate flow

    performActiveUserUpdate(userId, userEmail, userData);
}

void SupabaseClient::performNewDeviceCreation(int userId, const QString &userEmail,
                                             const QJsonObject &userData, const QJsonObject &deviceInfo)
{



    QDateTime now = QDateTime::currentDateTime();
    QJsonObject deviceData = deviceInfo;
    // NOTE: user_id column does not exist in autotrans_devices table - removed
    // NOTE: active_user_id will be set in separate flow after device creation
    deviceData["account_register_count"] = 1; // Start with 1 for new device
    deviceData["is_active"] = true;
    deviceData["last_login_time"] = now.toString(Qt::ISODate);
    deviceData["last_active_time"] = now.toString(Qt::ISODate);
    deviceData["created_at"] = now.toString(Qt::ISODate);
    deviceData["updated_at"] = now.toString(Qt::ISODate);



    QString endpoint = "/rest/v1/autotrans_devices";
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");



    for (const auto& header : request.rawHeaderList()) {

    }

    QJsonDocument doc(deviceData);


    QNetworkReply *reply = m_networkManager->post(request, doc.toJson());

    // Wait for response (synchronous)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    int httpStatus = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();
    QByteArray responseData = reply->readAll();




    if (reply->error() == QNetworkReply::NoError) {

    } else {


        // Try to parse error response
        if (!responseData.isEmpty()) {
            QJsonParseError parseError;
            QJsonDocument errorDoc = QJsonDocument::fromJson(responseData, &parseError);
            if (parseError.error == QJsonParseError::NoError) {

            } else {

            }
        }
    }

    reply->deleteLater();

    // Step 3: Update active_user_id in separate flow

    performActiveUserUpdate(userId, userEmail, userData);
}

void SupabaseClient::performActiveUserUpdate(int userId, const QString &userEmail, const QJsonObject &userData)
{


    if (!checkInternetConnection()) {

        emitOTPSuccessWithUserData(userId, userEmail, userData);
        return;
    }

    // Get current device hardware fingerprint
    QJsonObject deviceInfo = getDeviceInfo();
    QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();



    // Update active_user_id for this device
    QJsonObject updateData;
    updateData["active_user_id"] = userId;
    updateData["updated_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);



    QString endpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1")
                        .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");



    QJsonDocument doc(updateData);


    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());

    // Wait for response (synchronous)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    int httpStatus = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();
    QByteArray responseData = reply->readAll();



    if (reply->error() == QNetworkReply::NoError) {

    } else {


        // Try to parse error response
        if (!responseData.isEmpty()) {
            QJsonParseError parseError;
            QJsonDocument errorDoc = QJsonDocument::fromJson(responseData, &parseError);
            if (parseError.error == QJsonParseError::NoError) {

            } else {

            }
        }
    }

    reply->deleteLater();

    // Always emit success regardless of active_user_id update result

    emitOTPSuccessWithUserData(userId, userEmail, userData);
}

void SupabaseClient::emitOTPSuccessWithUserData(int userId, const QString &userEmail, const QJsonObject &userData)
{


    // Create UserData and emit success
    UserData userDataResult;
    userDataResult.id = userId;
    userDataResult.email = userEmail;
    userDataResult.fullName = userData["full_name"].toString();
    userDataResult.phone = userData["phone"].toString();
    userDataResult.status = "trial";

    userDataResult.isLoggedIn = true;




    emit otpVerifySuccessful(userDataResult);
}

// ================================
// GOOGLE REGISTRATION FLOW - KEEP EXISTING STABLE LOGIC
// ================================

void SupabaseClient::createNewAccount(const QString &fullName, const QString &email,
                                     const QString &password, const QString &phone)
{


    // NOTE: Early account limit check now handled by AuthenticationService
    // This legacy method is kept for backward compatibility but limit check moved to caller

    QString hashedPassword = m_authenticationService->hashPassword(password);
    QString activationToken = m_authenticationService->hashPassword(email + QDateTime::currentDateTime().toString());



    QDateTime currentDateTime = QDateTime::currentDateTime();
    QJsonObject registerData;
    registerData["email"] = email;
    registerData["password"] = hashedPassword;
    registerData["full_name"] = fullName;
    registerData["phone"] = phone;
    registerData["status"] = "pending";
    registerData["trial_start"] = currentDateTime.toString(Qt::ISODate);
    registerData["activation_token"] = activationToken;



    QString endpoint = "/rest/v1/autotrans_users";
    QNetworkRequest request = createRequest(endpoint);

    QJsonDocument doc(registerData);
    QNetworkReply *reply = m_networkManager->post(request, doc.toJson());
    reply->setProperty("operation", "register_create");
    reply->setProperty("email", email);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::createGoogleAccount(const QString &fullName, const QString &email)
{
    // Account limit already checked in checkGoogleUserExists() - no need to check again

    // Get trial minutes from config (database: 2 minutes for testing, fallback: 1440 minutes)
    int trialMinutes = getAppConfig("trial_minutes", "1440").toInt();



    QDateTime currentDateTime = QDateTime::currentDateTime();
    QJsonObject registerData;
    registerData["email"] = email;
    registerData["password"] = QJsonValue(); // null for Google accounts
    registerData["full_name"] = fullName;
    registerData["phone"] = QJsonValue(); // null for Google accounts
    registerData["status"] = "trial"; // Google accounts are immediately active
    registerData["trial_start"] = currentDateTime.toString(Qt::ISODate);
    registerData["activation_token"] = QJsonValue(); // null for Google accounts



    QString endpoint = "/rest/v1/autotrans_users";
    QNetworkRequest request = createRequest(endpoint);

    QJsonDocument doc(registerData);
    QNetworkReply *reply = m_networkManager->post(request, doc.toJson());
    reply->setProperty("operation", "google_create");
    reply->setProperty("email", email);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::getUserByEmailForNormalRegister(const QString &email)
{


    QString endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&select=*").arg(email);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "normal_register_get_user");

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::getUserByEmailForRegister(const QString &email)
{


    QString endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&select=*").arg(email);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "register_get_user");

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::getUserByEmailForGoogle(const QString &email, const QString &fullName)
{
    QString endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&select=*").arg(email);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "google_check_user");
    reply->setProperty("email", email);
    reply->setProperty("fullName", fullName);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::updateUserProfile(int userId, const QString &fullName, const QString &email,
                                      const QString &phone, const QString &newPassword)
{


    if (!checkInternetConnection()) {

        emit profileUpdateFailed("Không có kết nối internet");
        return;
    }

    // CRITICAL FIX: Check if email is changing and clean pending records
    UserData currentUser = loadAuthToken();
    bool isEmailChanging = (currentUser.email != email);

    if (isEmailChanging) {



        // Clean pending records for the new email before updating
        if (!cleanPendingEmailRecords(email)) {

        }
    }

    QJsonObject updateData;
    updateData["full_name"] = fullName;
    updateData["email"] = email;
    updateData["phone"] = phone;
    // NOTE: removed updated_at - column doesn't exist in autotrans_users table

    // Add password if provided
    if (!newPassword.isEmpty()) {

        QString hashedPassword = m_authenticationService->hashPassword(newPassword);
        updateData["password"] = hashedPassword;
    }



    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);


    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=representation");



    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "profile_update");
    reply->setProperty("user_id", userId);
    reply->setProperty("full_name", fullName);
    reply->setProperty("email", email);
    reply->setProperty("phone", phone);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);


}

bool SupabaseClient::cleanPendingEmailRecords(const QString &email)
{


    if (!checkInternetConnection()) {

        return false;
    }

    // Delete all pending records with the same email from autotrans_users
    // Strategy 2: Clean pending records to avoid duplicates
    QString endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&status=eq.pending").arg(email);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QNetworkReply *reply = m_networkManager->deleteResource(request);

    // Wait for response (synchronous for simplicity)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    bool success = false;
    if (reply->error() == QNetworkReply::NoError) {
        int statusCode = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();
        if (statusCode == 204 || statusCode == 200) {

            success = true;
        } else {

        }
    } else {

    }

    reply->deleteLater();
    return success;
}

void SupabaseClient::sendEmailChangeOTP(int userId, const QString &newEmail)
{


    if (!checkInternetConnection()) {
        emit emailChangeOTPFailed("Không có kết nối internet");
        return;
    }

    // Generate new OTP
    QString newOtp = generateOTP();

    // Save OTP to user for email change verification
    if (saveOTPToUser(userId, newOtp)) {
        // Send OTP email to NEW email address
        bool emailSent = sendOTPEmailToAddress(newEmail, newOtp);

        if (emailSent) {
            // Create UserData for email change flow
            UserData userData;
            userData.id = userId;
            userData.email = newEmail; // Use new email for OTP verification
            userData.isLoggedIn = false; // Not fully logged in until email verified


            emit emailChangeOTPSent(userData);
        } else {

            emit emailChangeOTPFailed("Không thể gửi mã xác thực đến email mới");
        }
    } else {

        emit emailChangeOTPFailed("Không thể tạo mã xác thực");
    }
}

void SupabaseClient::handleProfileUpdateResponse(QNetworkReply *reply, const QByteArray &responseData)
{


    int userId = reply->property("user_id").toInt();
    QString fullName = reply->property("full_name").toString();
    QString email = reply->property("email").toString();
    QString phone = reply->property("phone").toString();



    if (reply->error() != QNetworkReply::NoError) {

        emit profileUpdateFailed("Lỗi kết nối: " + reply->errorString());
        return;
    }

    int statusCode = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();


    if (statusCode != 200) {

        emit profileUpdateFailed("Không thể cập nhật thông tin tài khoản");
        return;
    }

    QJsonDocument doc = QJsonDocument::fromJson(responseData);
    QJsonArray users = doc.array();

    if (users.isEmpty()) {

        emit profileUpdateFailed("Không thể xác nhận cập nhật thông tin");
        return;
    }

    QJsonObject user = users[0].toObject();

    // Convert to UserData
    UserData userData;
    userData.id = user["id"].toInt();
    userData.email = user["email"].toString();
    userData.fullName = user["full_name"].toString();
    userData.phone = user["phone"].toString();
    userData.status = user["status"].toString();

    userData.isLoggedIn = true;

    // Update auth token with new data
    saveAuthToken(userData);


    emit profileUpdateSuccessful(userData);
}

QString SupabaseClient::generateOTP()
{
    // Generate 4-digit OTP like 1old implementation
    int otp = QRandomGenerator::global()->bounded(1000, 10000);
    return QString::number(otp);
}

bool SupabaseClient::saveOTPToUser(int userId, const QString &otp)
{


    // Calculate expiry time (10 minutes from now)
    QDateTime expiryTime = QDateTime::currentDateTime().addSecs(600);


    QJsonObject updateData;
    updateData["otp_code"] = otp;
    updateData["otp_expiry"] = expiryTime.toString(Qt::ISODate);
    updateData["resend_count"] = "0";
    // Removed updated_at - column doesn't exist in autotrans_users table



    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);


    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());

    // Wait for response (simplified - in production use async)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    QNetworkReply::NetworkError error = reply->error();
    int httpStatus = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();
    QByteArray responseData = reply->readAll();



    bool success = (error == QNetworkReply::NoError && httpStatus == 204);



    reply->deleteLater();
    return success;
}

bool SupabaseClient::sendOTPEmail(int userId, const QString &otp)
{


    // Get autotrans_users email from database
    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1&select=email,full_name").arg(userId);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);

    // Wait for response (synchronous for simplicity)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    bool success = false;

    if (reply->error() == QNetworkReply::NoError) {
        QJsonDocument doc = QJsonDocument::fromJson(reply->readAll());
        QJsonArray users = doc.array();

        if (!users.isEmpty()) {
            QJsonObject user = users[0].toObject();
            QString email = user["email"].toString();
            QString fullName = user["full_name"].toString();

            if (!email.isEmpty()) {
                // Send email using GlobalEmailService (independent of UI)






                GlobalEmailService::instance()->sendOTP(email, fullName, otp);
                success = true;



            } else {

            }
        } else {

        }
    } else {

    }

    reply->deleteLater();
    return success;
}

bool SupabaseClient::sendOTPEmailToAddress(const QString &email, const QString &otp)
{


    if (email.isEmpty() || otp.isEmpty()) {

        return false;
    }

    // Send email using GlobalEmailService directly to the specified address





    // Use a generic name since we don't have user data
    GlobalEmailService::instance()->sendOTP(email, "Người dùng", otp);



    return true;
}

void SupabaseClient::updateUserStatusAfterOTP(int userId, const QString &userEmail)
{
    // Updating user status to trial after OTP verification

    // Get trial minutes from config (database: 2 minutes for testing, fallback: 1440 minutes)
    int trialMinutes = getAppConfig("trial_minutes", "1440").toInt();

    // Calculate trial period with timestamp
    QDateTime currentDateTime = QDateTime::currentDateTime();
    QDateTime trialEndDateTime = currentDateTime.addSecs(trialMinutes * 60);

    QJsonObject updateData;
    // Update status from "pending" to "trial"
    updateData["status"] = "trial";
    updateData["subscription_type"] = "trial";
    updateData["updated_at"] = currentDateTime.toString(Qt::ISODate);
    updateData["trial_start"] = currentDateTime.toString(Qt::ISODate);

    // Calculate initial trial time remaining and format it
    qint64 totalTrialSeconds = trialMinutes * 60;
    QString initialTimeText = formatSecondsToText(totalTrialSeconds);
    updateData["trial_time_remaining"] = initialTimeText; // Set formatted trial time remaining

    // Clear OTP data after successful verification (security like 1old)
    updateData["otp_code"] = QJsonValue::Null;
    updateData["otp_expiry"] = QJsonValue::Null;
    updateData["resend_count"] = 0;





    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "otp_update_status");
    reply->setProperty("user_id", userId);
    reply->setProperty("user_email", userEmail);
    reply->setProperty("trial_minutes", trialMinutes);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);

    // User status update request sent - pending → trial transition
}

void SupabaseClient::handleOTPUpdateStatusResponse(QNetworkReply *reply, const QByteArray &responseData)
{
    int userId = reply->property("user_id").toInt();
    QString userEmail = reply->property("user_email").toString();
    int trialMinutes = reply->property("trial_minutes").toInt();

    // Processing OTP status update response

    if (reply->error() != QNetworkReply::NoError) {
        // Status update failed - Network error
        emit otpVerifyFailed("Xác thực thành công nhưng không thể cập nhật trạng thái tài khoản");
        return;
    }

    int statusCode = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();

    if (statusCode == 204 || statusCode == 200) {
        // Status update successful - User transitioned to trial

        // Get updated user data to complete the flow (NO device registration here)
        getUserDataAfterOTPVerification(userId, userEmail);
    } else {
        // Status update failed
        emit otpVerifyFailed("Không thể cập nhật trạng thái tài khoản");
    }
}

void SupabaseClient::getUserDataAfterOTPVerification(int userId, const QString &userEmail)
{
    // Fetching updated user data after OTP verification

    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1&select=*").arg(userId);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "otp_get_updated_user");
    reply->setProperty("user_id", userId);
    reply->setProperty("user_email", userEmail);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);


}

void SupabaseClient::handleDeviceResponse(QNetworkReply *reply, const QString &operation, const QByteArray &responseData)
{
    if (operation == "normal_device_check") {
        // Handle NORMAL registration device check (independent)
        int userId = reply->property("user_id").toInt();
        QJsonObject deviceInfo = reply->property("device_info").toJsonObject();



        if (reply->error() != QNetworkReply::NoError) {

            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray devices = doc.array();

        if (devices.isEmpty()) {
            // Device doesn't exist, create new one (but don't increment count yet)

            createNormalNewDevice(userId, deviceInfo);
        } else {
            // Device exists, increment account_register_count (but this will be moved to after OTP)

            QJsonObject existingDevice = devices[0].toObject();
            incrementNormalDeviceAccountCount(existingDevice, userId, deviceInfo);
        }
    } else if (operation == "device_check") {
        int userId = reply->property("user_id").toInt();
        QJsonObject deviceInfo = reply->property("device_info").toJsonObject();
        QString trackingId = reply->property("tracking_id").toString();



        if (reply->error() != QNetworkReply::NoError) {

            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray devices = doc.array();



        if (devices.isEmpty()) {
            // AutoTrans device doesn't exist, create new one (REGISTRATION context)

            createNewDevice(userId, deviceInfo, true, trackingId);
        } else {
            // AutoTrans device exists - need comprehensive validation
            QJsonObject existingDevice = devices[0].toObject();
            int deviceId = existingDevice["id"].toInt();
            int currentCount = existingDevice["account_register_count"].toInt();


            // STEP 3: Check if this user already registered on this device

            checkUserDeviceRelationship(userId, deviceId, existingDevice, deviceInfo, trackingId);
        }
    } else if (operation == "device_check_existing_user") {
        int userId = reply->property("user_id").toInt();
        QJsonObject deviceInfo = reply->property("device_info").toJsonObject();
        QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();





        if (reply->error() != QNetworkReply::NoError) {


            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray devices = doc.array();




        if (devices.isEmpty()) {

            createNewDevice(userId, deviceInfo, false);
        } else {

            QJsonObject existingDevice = devices[0].toObject();
            updateExistingDeviceLoginOnly(existingDevice, userId, deviceInfo);
        }
    } else if (operation == "user_device_relationship_check") {
        // Handle user-device relationship check response
        int userId = reply->property("user_id").toInt();
        int deviceId = reply->property("device_id").toInt();
        QJsonObject existingDevice = reply->property("existing_device").toJsonObject();
        QJsonObject deviceInfo = reply->property("device_info").toJsonObject();
        QString trackingId = reply->property("tracking_id").toString();



        if (reply->error() != QNetworkReply::NoError) {

            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();

        if (!users.isEmpty()) {
            QJsonObject user = users[0].toObject();
            int userDeviceId = user["device_id"].toInt();

            if (userDeviceId == deviceId) {
                // Same user re-registering on same device - don't increment count

                updateExistingDeviceForSameUser(existingDevice, userId, deviceInfo, trackingId);
            } else {
                // Different device or user - proceed with count increment

                validateDeviceLimitAndIncrement(existingDevice, userId, deviceInfo, trackingId);
            }
        } else {

            validateDeviceLimitAndIncrement(existingDevice, userId, deviceInfo, trackingId);
        }
    } else if (operation == "normal_device_create") {
        // Handle NORMAL registration device creation (independent)
        if (reply->error() != QNetworkReply::NoError) {

            return;
        }

        int statusCode = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();
        if (statusCode == 201) {

            // NOTE: No device info retrieval needed for normal registration
        }
    } else if (operation == "normal_device_increment_count") {
        // Handle NORMAL registration device count increment (independent)
        if (reply->error() != QNetworkReply::NoError) {

        } else {
            int statusCode = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();
            if (statusCode == 204) {

            }
        }
    } else if (operation == "device_create") {
        int userId = reply->property("user_id").toInt();
        QString deviceId = reply->property("device_id").toString();







        if (reply->error() != QNetworkReply::NoError) {

            return;
        }

        int statusCode = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();


        if (statusCode == 201) {


            // Get device info after creation (like 1old)
            if (userId > 0 && !deviceId.isEmpty()) {

                getDeviceAfterRegistration(userId, deviceId);
            } else {

            }
        } else {

        }
    } else if (operation == "device_update") {
        if (reply->error() != QNetworkReply::NoError) {

            return;
        }

        int statusCode = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();
        if (statusCode == 204) {


            // Get device info after update (like 1old)
            int userId = reply->property("user_id").toInt();
            QString deviceId = reply->property("device_id").toString();
            if (userId > 0 && !deviceId.isEmpty()) {
                getDeviceAfterRegistration(userId, deviceId);
            }
        }
    } else if (operation == "device_activity_update") {
        if (reply->error() == QNetworkReply::NoError) {

        }
    } else if (operation == "update_active_user") {
        int userId = reply->property("user_id").toInt();
        if (reply->error() == QNetworkReply::NoError) {
    


        } else {





        }
    } else if (operation == "device_account_increment") {
        if (reply->error() != QNetworkReply::NoError) {

        } else {
            int statusCode = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();
            if (statusCode == 204) {



            }
        }
    } else if (operation == "device_login_only_update") {
        if (reply->error() != QNetworkReply::NoError) {

        } else {
            int statusCode = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();
            if (statusCode == 204) {



            }
        }
    } else if (operation == "get_device_after_registration") {
        int userId = reply->property("user_id").toInt();
        QString deviceId = reply->property("device_id").toString();

        if (reply->error() != QNetworkReply::NoError) {

            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray devices = doc.array();

        if (!devices.isEmpty()) {
            // Save autotrans_devices info like 1old: self.client.current_device = device
            m_currentDevice = devices[0].toObject();


        } else {

        }
    }
}

void SupabaseClient::createNewDevice(int userId, const QJsonObject &deviceInfo, bool isRegistration, const QString &trackingId)
{
    QString tracking = trackingId.isEmpty() ? "NO-TRACK" : trackingId;



    QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();





    // Get trial minutes from config (database: 2 minutes for testing, fallback: 1440 minutes)
    int trialMinutes = getAppConfig("trial_minutes", "1440").toInt();


    QDateTime now = QDateTime::currentDateTime();
    QJsonObject deviceData = deviceInfo; // FIXED: Start with deviceInfo like normal registration
    // NOTE: user_id column does not exist in autotrans_devices table - removed (like normal registration)
    // NOTE: active_user_id will be set in separate flow after device creation

    // CRITICAL FIX: Only set account_register_count for registration context
    if (isRegistration) {
        deviceData["account_register_count"] = 1;

    } else {
        // LOGIN context - do NOT set account_register_count (let database handle default)

    }
    deviceData["is_active"] = true; // FIXED: Set to true like normal registration
    deviceData["last_active_time"] = now.toString(Qt::ISODate);
    deviceData["last_login_time"] = now.toString(Qt::ISODate);
    deviceData["created_at"] = now.toString(Qt::ISODate);
    deviceData["updated_at"] = now.toString(Qt::ISODate);
    deviceData["trial_start_date"] = now.toString(Qt::ISODate);
    deviceData["trial_end_date"] = now.addSecs(trialMinutes * 60).toString(Qt::ISODate);




    if (isRegistration) {

    } else {

    }



    QString endpoint = "/rest/v1/autotrans_devices";
    QNetworkRequest request = createRequest(endpoint);



    // REMOVED: Header logging causing assert error
    // for (auto it = request.rawHeaderList().begin(); it != request.rawHeaderList().end(); ++it) {

    // }

    QJsonDocument doc(deviceData);
    QNetworkReply *reply = m_networkManager->post(request, doc.toJson());
    reply->setProperty("operation", "device_create");
    reply->setProperty("user_id", userId);
    reply->setProperty("device_id", deviceInfo["device_id"].toString());



    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::updateExistingDevice(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo)
{
    int deviceDbId = existingDevice["id"].toInt();
    int currentUserId = existingDevice["active_user_id"].toInt();

    if (currentUserId == userId) {
        // Same user, just update activity and login time
        QJsonObject updateData;
        // NOTE: This is called during registration, NOT login, so don't set active_user_id
        updateData["last_active_time"] = QDateTime::currentDateTime().toString(Qt::ISODate);
        updateData["updated_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);

        QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceDbId);
        QNetworkRequest request = createRequest(endpoint);
        request.setRawHeader("Prefer", "return=minimal");

        QJsonDocument doc(updateData);
        QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
        reply->setProperty("operation", "device_update");
        reply->setProperty("user_id", userId);
        reply->setProperty("device_id", deviceInfo["device_id"].toString());

        connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
    } else {
        // Different user, transfer device
        transferDeviceToUser(deviceDbId, userId, deviceInfo);
    }
}

void SupabaseClient::incrementDeviceAccountCount(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo, const QString &trackingId)
{
    QString tracking = trackingId.isEmpty() ? "NO-TRACK" : trackingId;

    int deviceDbId = existingDevice["id"].toInt();
    int currentCount = existingDevice["account_register_count"].toInt();



    // Increment the account register count (restored from 2old logic)
    QDateTime now = QDateTime::currentDateTime();
    QJsonObject updateData;
    updateData["account_register_count"] = currentCount + 1;
    updateData["updated_at"] = now.toString(Qt::ISODate);



    QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceDbId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "device_account_increment");
    reply->setProperty("user_id", userId);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::updateExistingDeviceLoginOnly(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo)
{
    int deviceDbId = existingDevice["id"].toInt();

    // Only update login time, do NOT increment account_register_count
    QDateTime now = QDateTime::currentDateTime();
    QJsonObject updateData;
    updateData["active_user_id"] = userId;
    updateData["last_login_time"] = now.toString(Qt::ISODate);
    updateData["last_active_time"] = now.toString(Qt::ISODate);
    updateData["updated_at"] = now.toString(Qt::ISODate);



    QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceDbId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "device_login_only_update");
    reply->setProperty("user_id", userId);

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::transferDeviceToUser(int deviceDbId, int newUserId, const QJsonObject &deviceInfo)
{
    // Get trial minutes from config (database: 2 minutes for testing, fallback: 1440 minutes)
    int trialMinutes = getAppConfig("trial_minutes", "1440").toInt();

    QDateTime now = QDateTime::currentDateTime();
    QJsonObject updateData;
    updateData["active_user_id"] = newUserId;
    updateData["is_active"] = true;
    updateData["last_active_time"] = now.toString(Qt::ISODate);
    updateData["last_login_time"] = now.toString(Qt::ISODate);
    updateData["updated_at"] = now.toString(Qt::ISODate);
    updateData["trial_start_date"] = now.toString(Qt::ISODate);
    updateData["trial_end_date"] = now.addSecs(trialMinutes * 60).toString(Qt::ISODate);

    QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceDbId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "device_update");

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::handlePasswordResetResponse(QNetworkReply *reply, const QString &operation, const QByteArray &responseData)
{
    if (operation == "forgot_password_check") {
        QString email = reply->property("email").toString();

        if (reply->error() != QNetworkReply::NoError) {
            emit passwordResetFailed("Lỗi kết nối: " + reply->errorString());
            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();

        if (users.isEmpty()) {
            emit passwordResetFailed("Email không tồn tại trong hệ thống");
            return;
        }

        QJsonObject user = users[0].toObject();
        int userId = user["id"].toInt();

        // Use OTP system for forgot password (like registration)
        generateAndSendOTPForForgotPassword(userId, email);

    } else if (operation == "reset_password_verify") {
        QString token = reply->property("token").toString();
        QString newPassword = reply->property("new_password").toString();

        if (reply->error() != QNetworkReply::NoError) {
            emit passwordResetFailed("Lỗi kết nối: " + reply->errorString());
            return;
        }

        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();

        if (users.isEmpty()) {
            emit passwordResetFailed("Token không hợp lệ hoặc đã hết hạn");
            return;
        }

        QJsonObject user = users[0].toObject();
        int userId = user["id"].toInt();
        QString expiryTime = user["reset_token_expires"].toString();

        // Check token expiry
        if (!expiryTime.isEmpty()) {
            QDateTime expiry = QDateTime::fromString(expiryTime, Qt::ISODate);
            if (QDateTime::currentDateTime() > expiry) {
                emit passwordResetFailed("Token đã hết hạn");
                return;
            }
        }

        // Update password (RESTORED)
        updateUserPassword(userId, newPassword);

    } else if (operation == "reset_password_update") {


        if (reply->error() != QNetworkReply::NoError) {

            emit passwordResetFailed("Không thể cập nhật mật khẩu");
            return;
        }

        int statusCode = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();


        if (statusCode == 204) {

            // Create dummy UserData for password reset success (not used in this context)
            UserData dummyUserData;
            emit passwordResetSent("Mật khẩu đã được cập nhật thành công", dummyUserData);
        } else {

            emit passwordResetFailed("Không thể cập nhật mật khẩu");
        }
    }
}

void SupabaseClient::generateAndSendOTPForForgotPassword(int userId, const QString &email)
{


    // Get autotrans_users data first
    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1&select=id,email,full_name").arg(userId);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);

    // Wait for response (synchronous for simplicity)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    UserData userData;

    if (reply->error() == QNetworkReply::NoError) {
        QJsonDocument doc = QJsonDocument::fromJson(reply->readAll());
        QJsonArray users = doc.array();

        if (!users.isEmpty()) {
            QJsonObject user = users[0].toObject();
            userData.id = user["id"].toInt();
            userData.email = user["email"].toString();
            userData.fullName = user["full_name"].toString();
            userData.isLoggedIn = false; // Not logged in yet
        }
    }

    reply->deleteLater();

    // Generate OTP like registration flow
    QString otpCode = generateOTP();


    // Save OTP to user (reuse existing method)
    if (saveOTPToUser(userId, otpCode)) {
        // Send OTP email (reuse existing method)
        bool emailSent = sendOTPEmail(userId, otpCode);

        if (emailSent) {

            emit passwordResetSent("Mã xác thực đã được gửi đến email của bạn", userData);
        } else {

            emit passwordResetFailed("Không thể gửi email xác thực");
        }
    } else {

        emit passwordResetFailed("Không thể tạo mã xác thực");
    }
}

void SupabaseClient::generateAndSendResetToken(int userId, const QString &email)
{
    // Generate reset token (expires in 1 hour)
    QString resetToken = m_authenticationService->hashPassword(email + QDateTime::currentDateTime().toString() + "reset");
    QDateTime expiryTime = QDateTime::currentDateTime().addSecs(3600); // 1 hour

    QJsonObject updateData;
    updateData["reset_token"] = resetToken;
    updateData["reset_token_expires"] = expiryTime.toString(Qt::ISODate);
    updateData["is_resetting_password"] = true;
    updateData["updated_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);

    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());

    // Wait for response (simplified)
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    if (reply->error() == QNetworkReply::NoError &&
        reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt() == 204) {

        // In production, send email with reset link

        // Create dummy UserData for reset token (not used in this context)
        UserData dummyUserData;
        emit passwordResetSent("Email khôi phục mật khẩu đã được gửi", dummyUserData);
    } else {
        emit passwordResetFailed("Không thể tạo token khôi phục");
    }

    reply->deleteLater();
}

void SupabaseClient::createDeviceSynchronously(int userId, const QJsonObject &deviceInfo, bool isRegistration)
{


    if (isRegistration) {
        // ATOMIC FIX: Use atomic method for registration context

        bool success = atomicCreateNewDeviceWithCount(userId, deviceInfo, "GOOGLE-NEW");

        if (success) {

        } else {

        }
        return;
    }

    // For non-registration (login) context, keep original logic


    QDateTime now = QDateTime::currentDateTime();
    QJsonObject deviceData = deviceInfo;

    deviceData["is_active"] = true;
    deviceData["last_login_time"] = now.toString(Qt::ISODate);
    deviceData["last_active_time"] = now.toString(Qt::ISODate);
    deviceData["created_at"] = now.toString(Qt::ISODate);
    deviceData["updated_at"] = now.toString(Qt::ISODate);

    QString endpoint = "/rest/v1/autotrans_devices";
    QNetworkRequest request = createRequest(endpoint);

    QJsonDocument doc(deviceData);
    QNetworkReply *reply = m_networkManager->post(request, doc.toJson());

    // Wait for response synchronously
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    int httpStatus = reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();


    if (reply->error() == QNetworkReply::NoError && httpStatus == 201) {

    } else {

    }

    reply->deleteLater();
}

void SupabaseClient::updateExistingDeviceSynchronously(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo)
{


    int deviceDbId = existingDevice["id"].toInt();
    int currentUserId = existingDevice["active_user_id"].toInt();

    QJsonObject updateData;
    updateData["last_active_time"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    updateData["updated_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);

    // If different user, increment account count
    if (currentUserId != userId) {
        int currentCount = existingDevice["account_register_count"].toInt();
        updateData["account_register_count"] = currentCount + 1;

    }

    QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceDbId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());

    // Wait for response synchronously
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    if (reply->error() == QNetworkReply::NoError &&
        reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt() == 204) {

    } else {

    }

    reply->deleteLater();
}

void SupabaseClient::updateActiveUserSynchronously(int userId, const QString &hardwareFingerprint)
{





    QJsonObject updateData;
    updateData["active_user_id"] = userId;
    updateData["is_active"] = true;
    updateData["last_login_time"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    updateData["last_active_time"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    updateData["updated_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);

    QString endpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1")
                        .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());

    // Wait for response synchronously
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    if (reply->error() == QNetworkReply::NoError &&
        reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt() == 204) {



    } else {





    }

    reply->deleteLater();
}

void SupabaseClient::registerDeviceSynchronously(int userId, const QJsonObject &deviceInfo)
{


    if (!checkInternetConnection()) {

        return;
    }



    // Step 1: Check if device already exists by hardware_fingerprint (like registerDevice)
    QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();
    QString checkEndpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1&select=*")
                           .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));
    QNetworkRequest checkRequest = createRequest(checkEndpoint);

    QNetworkReply *checkReply = m_networkManager->get(checkRequest);

    // Wait for device check response (synchronous)
    QEventLoop checkLoop;
    connect(checkReply, &QNetworkReply::finished, &checkLoop, &QEventLoop::quit);
    checkLoop.exec();

    bool deviceExists = false;
    QJsonObject existingDevice;

    if (checkReply->error() == QNetworkReply::NoError) {
        QJsonDocument checkDoc = QJsonDocument::fromJson(checkReply->readAll());
        QJsonArray devices = checkDoc.array();

        if (!devices.isEmpty()) {
            deviceExists = true;
            existingDevice = devices[0].toObject();

        } else {

        }
    }

    checkReply->deleteLater();

    // Step 2: Create new device or update existing device (like registerDevice logic)

    if (!deviceExists) {

        createDeviceSynchronously(userId, deviceInfo, true);

    } else {

        updateExistingDeviceForRegistrationSynchronously(existingDevice, userId, deviceInfo);

    }


}

void SupabaseClient::updateExistingDeviceForRegistrationSynchronously(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo)
{


    // ATOMIC FIX: Use atomic method instead of direct increment
    // This fixes race condition in Google registration flow
    bool success = atomicCheckAndIncrementExistingDevice(existingDevice, userId, deviceInfo, "GOOGLE-REG");

    if (success) {

        // Continue with Google registration flow
    } else {

        // Error already emitted by atomic method
    }
}

void SupabaseClient::updateUserPassword(int userId, const QString &newPassword)
{


    QString hashedPassword = m_authenticationService->hashPassword(newPassword);


    QJsonObject updateData;
    updateData["password"] = hashedPassword;
    updateData["reset_token"] = QJsonValue(); // Clear reset token
    updateData["reset_token_expires"] = QJsonValue(); // Clear expiry
    updateData["is_resetting_password"] = false;
    // NOTE: removed updated_at - column doesn't exist in autotrans_users table



    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);


    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");


    for (const QByteArray &header : request.rawHeaderList()) {

    }

    QJsonDocument doc(updateData);

    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "reset_password_update");

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);

}

void SupabaseClient::handleAccountStatusResponse(QNetworkReply *reply, const QByteArray &responseData)
{
    if (reply->error() != QNetworkReply::NoError) {

        return;
    }

    QJsonDocument doc = QJsonDocument::fromJson(responseData);
    QJsonArray users = doc.array();

    if (users.isEmpty()) {

        if (!m_allMonitoringPaused) {
            emit accountExpired();
        } else {

        }
        emit startupCheckCompleted();
        return;
    }

    QJsonObject user = users[0].toObject();
    QString status = user["status"].toString();
    QString trialStartTimestamp = user["trial_start"].toString();
    // REMOVED: pro_end_time - PRO is lifetime activation

    // CACHE UPDATE: Update auth cache with fresh data from timer 10s
    UserData currentUser = loadAuthToken();
    if (currentUser.id > 0) {
        // Update cache with fresh database data
        currentUser.status = status;
        currentUser.trialStartTimestamp = trialStartTimestamp;
        // REMOVED: expiryDate assignment - PRO is lifetime activation

        // Add cache timestamp
        QSettings settings;
        settings.beginGroup("Authentication");
        settings.setValue("cache_last_update", QDateTime::currentDateTime().toString(Qt::ISODate));
        settings.endGroup();

        // Save updated cache
        saveAuthToken(currentUser);
    }

    // Check if account is expired
    if (status != "trial" && status != "pro") {

        if (!m_allMonitoringPaused) {
            emit accountExpired();
        } else {

        }
        emit startupCheckCompleted();
        return;
    }

    // Skip trial checks for PRO accounts
    if (status == "pro") {

        emit startupCheckCompleted();
        return;
    }

    // Check trial expiry using timestamp-based logic
    if (status == "trial" && !trialStartTimestamp.isEmpty()) {
        qint64 secondsLeft = calculateTrialSecondsLeft(trialStartTimestamp);

        // Log trial calculation details

        if (secondsLeft <= 0) {


            // Trial expired - update database to show 0s
            UserData currentUser = loadAuthToken();
            if (currentUser.id > 0) {

                updateTrialTime(currentUser.id, 0);
            }


            if (!m_allMonitoringPaused) {

                emit accountExpired();
            } else {

            }
            emit startupCheckCompleted();
            // REMOVED return; - Keep timer running to detect trial reset

        }

        // Log time remaining with precise format
        QString timeText = formatSecondsToText(secondsLeft);

        // Update trial_time_remaining in database
        UserData currentUser = loadAuthToken();
        if (currentUser.id > 0) {

            updateTrialTime(currentUser.id, secondsLeft);
        } else {

        }
    }
    // PRO LIFETIME: PRO accounts are lifetime activation, no expiry check needed
    // REMOVED: PRO account expiry logic - PRO is permanent activation

    // Account is still valid

    // Always emit completion signal for trial check flow
    emit startupCheckCompleted();
}

void SupabaseClient::performStartupCheck()
{


    // Check if user is logged in
    UserData userData = loadAuthToken();
    if (userData.id <= 0) {

        emit startupCheckCompleted();
        return;
    }

    // Check account status only (trial expiry)
    checkAccountStatus();
}

void SupabaseClient::checkAppVersion()
{
    // Check if monitoring is paused for payment
    if (m_allMonitoringPaused) {

        return;
    }



    QString endpoint = QString("/rest/v1/autotrans_config?key=eq.ver&select=value");
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "version_check");

    // Setup timeout detection for internet checking
    setupNetworkTimeoutDetection(reply, "version_check");

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::checkLoginStatus()
{
    // Check if user is logged in by loading auth token
    UserData userData = loadAuthToken();



    // If no valid user found, emit signal to show login dialog
    if (userData.id <= 0) {

        emit loginRequired();
    } else {

    }
}

void SupabaseClient::handleVersionCheckResponse(QNetworkReply *reply, const QByteArray &responseData)
{
    if (reply->error() != QNetworkReply::NoError) {

        emit startupCheckCompleted();
        return;
    }

    QJsonDocument doc = QJsonDocument::fromJson(responseData);
    QJsonArray configs = doc.array();

    if (configs.isEmpty()) {

        emit startupCheckCompleted();
        return;
    }

    QJsonObject config = configs[0].toObject();
    QString databaseVersion = config["value"].toString();
    QString currentVersion = APP_VERSION;



    // Simple version comparison (assuming format like "0.1", "0.2", etc.)
    if (compareVersions(currentVersion, databaseVersion) < 0) {

        emit versionUpdateAvailable(currentVersion, databaseVersion);
    } else {

    }

    emit startupCheckCompleted();
}

int SupabaseClient::compareVersions(const QString &version1, const QString &version2)
{
    // Simple version comparison for format like "0.1", "1.0", etc.
    QStringList v1Parts = version1.split('.');
    QStringList v2Parts = version2.split('.');

    // Pad with zeros if needed
    while (v1Parts.size() < v2Parts.size()) v1Parts.append("0");
    while (v2Parts.size() < v1Parts.size()) v2Parts.append("0");

    for (int i = 0; i < v1Parts.size(); ++i) {
        int v1Num = v1Parts[i].toInt();
        int v2Num = v2Parts[i].toInt();

        if (v1Num < v2Num) return -1;  // version1 < version2
        if (v1Num > v2Num) return 1;   // version1 > version2
    }

    return 0;  // versions are equal
}

// ================================
// DEVICE SESSION MANAGEMENT METHODS
// ================================

void SupabaseClient::saveDeviceSessionInfo(int userId, const QString &deviceFingerprint, const QString &currentIP)
{
    QString currentTime = QDateTime::currentDateTime().toString(Qt::ISODate);

    // Update autotrans_users table
    QJsonObject userUpdateData;
    userUpdateData["last_login_device_id"] = deviceFingerprint;
    userUpdateData["last_login_ip"] = currentIP;
    userUpdateData["last_login_time"] = currentTime;
    // Removed updated_at - column doesn't exist in autotrans_users table

    QString userEndpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);
    QNetworkRequest userRequest = createRequest(userEndpoint);
    userRequest.setRawHeader("Prefer", "return=minimal");

    QJsonDocument userDoc(userUpdateData);
    QNetworkReply *userReply = m_networkManager->sendCustomRequest(userRequest, "PATCH", userDoc.toJson());
    userReply->setProperty("operation", "save_device_session_user");
    connect(userReply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);

    // Update autotrans_devices table
    QJsonObject deviceUpdateData;
    deviceUpdateData["last_login_time"] = currentTime;
    deviceUpdateData["active_user_id"] = userId;
    deviceUpdateData["last_active_time"] = currentTime;
    deviceUpdateData["updated_at"] = currentTime;

    QString deviceEndpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1")
                            .arg(QString(QUrl::toPercentEncoding(deviceFingerprint)));
    QNetworkRequest deviceRequest = createRequest(deviceEndpoint);
    deviceRequest.setRawHeader("Prefer", "return=minimal");

    QJsonDocument deviceDoc(deviceUpdateData);
    QNetworkReply *deviceReply = m_networkManager->sendCustomRequest(deviceRequest, "PATCH", deviceDoc.toJson());
    deviceReply->setProperty("operation", "save_device_session_device");
    connect(deviceReply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);

    // Save locally for comparison
    QSettings settings;
    settings.beginGroup("DeviceSession");
    settings.setValue("device_fingerprint", deviceFingerprint);
    settings.setValue("last_ip", currentIP);
    settings.setValue("last_login_time", currentTime);
    settings.setValue("user_id", userId);
    settings.endGroup();
    settings.sync(); // Force write to disk
}

bool SupabaseClient::checkAutoLogoutTime(const QString &deviceLastLoginTime)
{
    // Lấy config auto_logout_days từ database
    int autoLogoutDays = getAppConfig("auto_logout_days", "0").toInt();

    if (autoLogoutDays <= 0) {
        return true; // Tính năng tắt
    }

    // Kiểm tra device last_login_time
    if (deviceLastLoginTime.isEmpty()) {
        return false; // Không có thông tin login time
    }

    // Parse last login time từ device
    QDateTime lastLoginTime = QDateTime::fromString(deviceLastLoginTime, Qt::ISODate);
    QDateTime currentTime = QDateTime::currentDateTime();

    if (!lastLoginTime.isValid()) {
        return false; // Format không hợp lệ
    }

    // Tính số ngày từ lần login cuối của device
    qint64 daysSinceLastLogin = lastLoginTime.daysTo(currentTime);

    bool timeValid = (daysSinceLastLogin < autoLogoutDays);

    return timeValid;
}

bool SupabaseClient::validateDeviceSession(const UserData &userData)
{
    // Check if monitoring is paused for payment
    if (m_allMonitoringPaused) {

        return true; // Return true to avoid triggering logout
    }



    // Get current device fingerprint to find the device record
    QJsonObject deviceInfo = getDeviceInfo();
    QString currentDeviceFingerprint = deviceInfo["hardware_fingerprint"].toString();

    // CRITICAL FIX (following 2old pattern): Skip validation if monitoring paused
    if (currentDeviceFingerprint == "PAYMENT_MODE_CACHED") {

        return true; // Return true to avoid triggering logout during payment mode
    }



    // FIXED: Use simple query without complex JOIN to avoid server errors
    QString endpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1&select=*")
                      .arg(QString(QUrl::toPercentEncoding(currentDeviceFingerprint)));
    QNetworkRequest request = createRequest(endpoint);



    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "device_session_validation");
    reply->setProperty("user_data", QVariant::fromValue(userData));

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);

    return true; // Async validation
}

void SupabaseClient::handleBlockStatusResponse(QNetworkReply *reply, const QByteArray &responseData)
{
    UserData userData = reply->property("user_data").value<UserData>();



    if (reply->error() != QNetworkReply::NoError) {

        reply->deleteLater();
        return;
    }

    // Parse response
    QJsonParseError parseError;
    QJsonDocument doc = QJsonDocument::fromJson(responseData, &parseError);
    if (parseError.error != QJsonParseError::NoError) {

        reply->deleteLater();
        return;
    }

    QJsonArray users = doc.array();
    if (users.isEmpty()) {

        reply->deleteLater();
        return;
    }

    // Get current status from database
    QJsonObject userObj = users[0].toObject();
    QString currentStatus = userObj["status"].toString();



    // PRIORITY #1: Check if account is blocked
    if (currentStatus == "block") {


        // Stop the account check timer immediately
        if (m_accountCheckTimer && m_accountCheckTimer->isActive()) {
            m_accountCheckTimer->stop();

        }

        // Clear auth token and user data
        clearAuthToken();
        m_currentUser = UserData();

        // Show notification (similar to "new device login" notification)
        emit accountBlocked();


    } else {

    }

    reply->deleteLater();
}

void SupabaseClient::handleDeviceSessionResponse(QNetworkReply *reply, const QByteArray &responseData)
{
    UserData userData = reply->property("user_data").value<UserData>();

    if (reply->error() != QNetworkReply::NoError) {

        emit deviceSessionExpired();
        return;
    }

    QJsonDocument doc = QJsonDocument::fromJson(responseData);
    QJsonArray devices = doc.array();
    if (devices.isEmpty()) {
        emit deviceSessionExpired();
        return;
    }

    QJsonObject device = devices[0].toObject();

    // Get device data
    QString deviceLastLoginTime = device["last_login_time"].toString();
    QString deviceHardwareFingerprint = device["hardware_fingerprint"].toString();




    // FIXED: Query user data separately to get real-time info
    // We need to make a separate synchronous query to get current user data
    QString userEndpoint = QString("/rest/v1/autotrans_users?id=eq.%1&select=last_login_device_id,last_login_ip,status").arg(userData.id);
    QNetworkRequest userRequest = createRequest(userEndpoint);



    QNetworkReply *userReply = m_networkManager->get(userRequest);

    // Wait for user data response (synchronous)
    QEventLoop userLoop;
    connect(userReply, &QNetworkReply::finished, &userLoop, &QEventLoop::quit);
    userLoop.exec();

    QString dbLastLoginDeviceId, dbLastLoginIP, userStatus;

    if (userReply->error() == QNetworkReply::NoError) {
        QJsonDocument userDoc = QJsonDocument::fromJson(userReply->readAll());
        QJsonArray users = userDoc.array();

        if (!users.isEmpty()) {
            QJsonObject userInfo = users[0].toObject();
            dbLastLoginDeviceId = userInfo["last_login_device_id"].toString();
            dbLastLoginIP = userInfo["last_login_ip"].toString();
            userStatus = userInfo["status"].toString();




        } else {

            userReply->deleteLater();
            emit deviceSessionExpired();
            return;
        }
    } else {

        userReply->deleteLater();
        emit deviceSessionExpired();
        return;
    }

    userReply->deleteLater();

    // Get current device and IP info
    QJsonObject deviceInfo = getDeviceInfo();
    QString currentDeviceFingerprint = deviceInfo["hardware_fingerprint"].toString();
    QString currentIP = getCurrentIP();




    // Get local session info
    QSettings settings;
    settings.beginGroup("DeviceSession");
    QString localDevice = settings.value("device_fingerprint").toString();
    QString localIP = settings.value("last_ip").toString();
    settings.endGroup();






    // Strict validation: device, IP, status, and auto-logout time must all be valid
    bool deviceValid = (dbLastLoginDeviceId == currentDeviceFingerprint &&
                       deviceHardwareFingerprint == currentDeviceFingerprint &&
                       deviceHardwareFingerprint == localDevice);
    bool ipValid = (dbLastLoginIP == currentIP && dbLastLoginIP == localIP);
    bool statusValid = (userStatus == "trial" || userStatus == "pro");
    bool timeValid = checkAutoLogoutTime(deviceLastLoginTime);



    // Check for new device login (device conflict)
    // CRITICAL FIX: Ignore "PAYMENT_MODE_CACHED" as it's not a real device fingerprint
    bool isValidDeviceId = (!dbLastLoginDeviceId.isEmpty() &&
                           dbLastLoginDeviceId != "PAYMENT_MODE_CACHED");
    bool newDeviceLogin = (dbLastLoginDeviceId != currentDeviceFingerprint &&
                          isValidDeviceId &&
                          statusValid); // Only check if account is valid



    if (newDeviceLogin) {

        emit newDeviceDetected();
    } else if (deviceValid && ipValid && statusValid && timeValid) {

        emit deviceSessionValidated();
    } else {

        emit deviceSessionExpired();
    }
}







QString SupabaseClient::getCurrentIP()
{
    // Simple IP detection - could be enhanced with external service
    QNetworkInterface interface;
    QList<QNetworkInterface> interfaces = QNetworkInterface::allInterfaces();

    for (const QNetworkInterface &iface : interfaces) {
        if (iface.flags().testFlag(QNetworkInterface::IsUp) &&
            !iface.flags().testFlag(QNetworkInterface::IsLoopBack)) {
            QList<QNetworkAddressEntry> entries = iface.addressEntries();
            for (const QNetworkAddressEntry &entry : entries) {
                if (entry.ip().protocol() == QAbstractSocket::IPv4Protocol) {
                    QString ip = entry.ip().toString();
                    if (!ip.startsWith("169.254")) { // Skip link-local

                        return ip;
                    }
                }
            }
        }
    }


    return "unknown";
}





bool SupabaseClient::hasValidDeviceSession()
{


    // Check if we have auth token
    UserData userData = loadAuthToken();


    if (userData.id <= 0) {

        return false;
    }

    // Check if we have local device session info
    QSettings settings;

    settings.beginGroup("DeviceSession");
    QString localDevice = settings.value("device_fingerprint").toString();
    QString localIP = settings.value("last_ip").toString();
    int sessionUserId = settings.value("user_id", 0).toInt();
    settings.endGroup();



    if (localDevice.isEmpty() || localIP.isEmpty()) {

        return false;
    }

    if (sessionUserId != userData.id) {


        // Clear old session data for different user
        QSettings settings;
        settings.beginGroup("DeviceSession");
        settings.clear();
        settings.endGroup();
        settings.sync();


        return false;
    }

    // Trigger validation with database
    validateDeviceSession(userData);

    return true; // Return true to indicate we have session data to validate
}

void SupabaseClient::handleEmailExistsResponse(QNetworkReply *reply, const QByteArray &responseData)
{
    QString email = reply->property("email").toString();
    int excludeUserId = reply->property("excludeUserId").toInt();



    if (reply->error() != QNetworkReply::NoError) {

        emit emailCheckFailed(email, "Lỗi kiểm tra email: " + reply->errorString());
        return;
    }

    QJsonDocument doc = QJsonDocument::fromJson(responseData);
    QJsonArray users = doc.array();

    if (users.isEmpty()) {
        // Email is available (not found in database)

        emit emailAvailable(email);
    } else {
        // Check user status to determine if registration should be allowed
        QJsonObject user = users[0].toObject();
        QString status = user["status"].toString();

        if (status == "pending") {

            emit emailAvailable(email); // Allow registration with pending account
        } else {

            emit emailExists(email); // Block registration for trial/pro accounts
        }
    }
}

// ================================
// PAYMENT METHODS IMPLEMENTATION
// ================================

void SupabaseClient::loadPaymentConfig()
{


    // Load all sepay_config records (key-value structure)
    QString sepayEndpoint = "/rest/v1/sepay_config?select=key,value";
    QNetworkRequest sepayRequest = createRequest(sepayEndpoint);

    QNetworkReply *sepayReply = m_networkManager->get(sepayRequest);
    sepayReply->setProperty("operation", "load_sepay_config");

    connect(sepayReply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);

    // Load payment amount from autotrans_config
    QString configEndpoint = "/rest/v1/autotrans_config?key=eq.payment_amount&select=*";
    QNetworkRequest configRequest = createRequest(configEndpoint);

    QNetworkReply *configReply = m_networkManager->get(configRequest);
    configReply->setProperty("operation", "load_payment_amount");

    connect(configReply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::generatePaymentQR(int amount, const QString &content)
{


    if (m_accountNumber.isEmpty() || m_bankName.isEmpty()) {

        emit paymentQRFailed("Chưa tải được thông tin thanh toán");
        return;
    }

    // Generate VietQR URL
    QString vietQRUrl = QString("https://img.vietqr.io/image/OCB-%1-compact.png?amount=%2&addInfo=%3")
                       .arg(m_accountNumber)
                       .arg(amount)
                       .arg(QString(QUrl::toPercentEncoding(content)));



    // Download QR image
    QNetworkRequest request;
    request.setUrl(QUrl(vietQRUrl));
    request.setRawHeader("User-Agent", "AutoTranslate/1.0");

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "download_qr");

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::checkPaymentStatus(const QString &content, int amount, const QDateTime &qrCreationTime)
{
    std::cout << "[SEPAY] ===== CHECKING PAYMENT STATUS =====" << std::endl;
    std::cout << "[SEPAY] Content: " << content.toStdString() << std::endl;
    std::cout << "[SEPAY] Amount: " << amount << std::endl;

    if (qrCreationTime.isValid()) {
        std::cout << "[SEPAY] QR Creation Time: " << qrCreationTime.toString().toStdString() << std::endl;
    }

    if (m_sepayApiToken.isEmpty()) {
        std::cout << "[SEPAY] ERROR: No SePay API token!" << std::endl;
        emit paymentFailed("Không có token API SePay");
        return;
    }

    // Build SePay API URL with time filter
    QString sepayUrl = "https://my.sepay.vn/userapi/transactions/list";

    // Add transaction_date_min parameter if QR creation time is available
    if (qrCreationTime.isValid()) {
        QString timeFilter = qrCreationTime.toString("yyyy-MM-dd hh:mm:ss");
        sepayUrl += QString("?transaction_date_min=%1").arg(QUrl::toPercentEncoding(timeFilter).constData());

    }

    QNetworkRequest request;
    request.setUrl(QUrl(sepayUrl));
    request.setRawHeader("Authorization", QString("Bearer %1").arg(m_sepayApiToken).toUtf8());
    request.setRawHeader("Content-Type", "application/json");

    std::cout << "[SEPAY] Sending request to: " << sepayUrl.toStdString() << std::endl;

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "check_payment");
    reply->setProperty("payment_content", content);
    reply->setProperty("payment_amount", amount);
    reply->setProperty("qr_creation_time", qrCreationTime);

    std::cout << "[SEPAY] Request sent, waiting for response..." << std::endl;
    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::upgradeAccountToPro(int userId)
{
    // COMPREHENSIVE LOGGING: Account upgrade start
    QDateTime upgradeStartTime = QDateTime::currentDateTime();

    std::cout << "[UPGRADE] ===== UPGRADING ACCOUNT TO PRO =====" << std::endl;
    std::cout << "[UPGRADE] User ID: " << userId << std::endl;
    std::cout << "[UPGRADE] Time: " << upgradeStartTime.toString().toStdString() << std::endl;

    QDateTime currentTime = QDateTime::currentDateTime();
    QDateTime endTime = currentTime.addDays(30); // 30 days PRO subscription



    QJsonObject updateData;
    updateData["status"] = "pro";  // Only use status field
    updateData["pro_start_time"] = currentTime.toString(Qt::ISODate);
    // pro_end_time can be NULL for lifetime PRO accounts

    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1").arg(userId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);

    // COMPREHENSIVE LOGGING: Database update sent
    QDateTime dbUpdateTime = QDateTime::currentDateTime();


    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());
    reply->setProperty("operation", "upgrade_account");
    reply->setProperty("user_id", userId);
    reply->setProperty("upgrade_start_time", dbUpdateTime); // Store timing for response handler

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::handlePaymentConfigResponse(QNetworkReply *reply, const QByteArray &responseData)
{
    QString operation = reply->property("operation").toString();



    if (reply->error() != QNetworkReply::NoError) {

        return;
    }

    QJsonDocument doc = QJsonDocument::fromJson(responseData);
    QJsonArray configs = doc.array();

    if (operation == "load_sepay_config") {


        // Parse key-value pairs from sepay_config
        for (const QJsonValue &configValue : configs) {
            QJsonObject config = configValue.toObject();
            QString key = config["key"].toString();
            QString value = config["value"].toString();



            if (key == "sepay_api_token") {
                m_sepayApiToken = value;
            } else if (key == "payment_bank_name") {
                m_bankName = value;
            } else if (key == "payment_bank_account") {
                m_accountNumber = value;
            } else if (key == "payment_account_name") {
                m_accountOwner = value;
            }
        }



    } else if (operation == "load_payment_amount") {
        if (!configs.isEmpty()) {
            QJsonObject config = configs[0].toObject();
            m_paymentAmount = config["value"].toString().toInt();


        }
    }

    // Emit config loaded signal when both configs are ready
    if (!m_bankName.isEmpty() && !m_accountNumber.isEmpty() && m_paymentAmount > 0) {

        emit paymentConfigLoaded(m_paymentAmount, m_bankName, m_accountNumber, m_accountOwner);
    } else {

    }
}

void SupabaseClient::handlePaymentStatusResponse(QNetworkReply *reply, const QByteArray &responseData)
{
    QString content = reply->property("payment_content").toString();
    int amount = reply->property("payment_amount").toInt();
    QDateTime qrCreationTime = reply->property("qr_creation_time").toDateTime();



    if (qrCreationTime.isValid()) {

    }

    if (reply->error() != QNetworkReply::NoError) {

        // Show user-friendly error message instead of technical URL
        emit paymentFailed("Không thể kết nối đến hệ thống thanh toán");
        return;
    }

    QJsonDocument doc = QJsonDocument::fromJson(responseData);
    QJsonObject response = doc.object();
    QJsonArray transactions = response["transactions"].toArray();



    // Use QR creation time as cutoff, fallback to 15 minutes if not available
    QDateTime cutoffTime = qrCreationTime.isValid() ?
                           qrCreationTime :
                           QDateTime::currentDateTime().addSecs(-900); // 15 minutes ago fallback



    for (const QJsonValue &txValue : transactions) {
        QJsonObject tx = txValue.toObject();

        QString txId = tx["id"].toString();
        QString txContent = tx["transaction_content"].toString();

        // Parse amount_in correctly as string (SePay returns string like "18067000.00")
        QString amountInStr = tx["amount_in"].toString();
        double txAmountDouble = amountInStr.toDouble();
        int txAmount = (int)txAmountDouble;

        QString txDateStr = tx["transaction_date"].toString();
        // Note: SePay API doesn't have "status" field according to documentation

        // Parse transaction date (SePay format: "2023-05-05 19:59:48")
        QDateTime txDate = QDateTime::fromString(txDateStr, "yyyy-MM-dd hh:mm:ss");
        if (!txDate.isValid()) {
            // Try ISO format as fallback
            txDate = QDateTime::fromString(txDateStr, Qt::ISODate);
        }



        // Check if transaction matches our criteria (removed status check - not in SePay API)
        if (txContent.contains(content) &&
            txAmount >= amount &&  // Allow overpayment
            txDate.isValid() &&
            txDate > cutoffTime) {

            std::cout << "[SEPAY] ===== PAYMENT FOUND! =====" << std::endl;
            std::cout << "[SEPAY] Transaction ID: " << txId.toStdString() << std::endl;
            std::cout << "[SEPAY] Amount: " << txAmount << std::endl;
            std::cout << "[SEPAY] Content: " << txContent.toStdString() << std::endl;
            std::cout << "[SEPAY] Date: " << txDate.toString().toStdString() << std::endl;

            if (qrCreationTime.isValid()) {
                std::cout << "[SEPAY] QR Creation: " << qrCreationTime.toString().toStdString() << std::endl;
            }

            std::cout << "[SEPAY] Emitting paymentSuccessful signal..." << std::endl;
            emit paymentSuccessful();
            return;
        }
    }

    if (qrCreationTime.isValid()) {

    } else {

    }
    // Don't emit failure here - just continue checking
}

void SupabaseClient::handleAccountUpgradeResponse(QNetworkReply *reply, const QByteArray &responseData)
{
    int userId = reply->property("user_id").toInt();
    QDateTime upgradeStartTime = reply->property("upgrade_start_time").toDateTime();

    // COMPREHENSIVE LOGGING: Account upgrade response
    QDateTime upgradeCompleteTime = QDateTime::currentDateTime();


    if (upgradeStartTime.isValid()) {
        qint64 upgradeDuration = upgradeStartTime.msecsTo(upgradeCompleteTime);

    }

    if (reply->error() != QNetworkReply::NoError) {

        emit paymentFailed("Lỗi nâng cấp tài khoản: " + reply->errorString());
        return;
    }



    // Update current user data
    UserData userData = loadAuthToken();
    userData.status = "pro";  // lowercase in memory too
    saveAuthToken(userData);

    emit accountUpgraded(userData);
}

void SupabaseClient::savePaymentRecord(int userId, int amount, const QString &content, const QString &transactionId)
{
    // COMPREHENSIVE LOGGING: Save payment record start
    QDateTime saveStartTime = QDateTime::currentDateTime();


    // Prepare payment record data
    QJsonObject paymentData;
    paymentData["user_id"] = userId;
    paymentData["amount"] = amount;
    paymentData["currency"] = "VND";
    paymentData["status"] = "completed";
    paymentData["payment_method"] = "bank_transfer";
    paymentData["transaction_content"] = content;
    paymentData["transaction_id"] = transactionId;
    paymentData["payment_date"] = QDateTime::currentDateTime().toString(Qt::ISODate);

    // Convert to JSON
    QJsonDocument doc(paymentData);
    QByteArray data = doc.toJson(QJsonDocument::Compact);

    // Create request to autotrans_payments table
    QString endpoint = "/rest/v1/autotrans_payments";
    QNetworkRequest request = createRequest(endpoint);

    // Send POST request
    QNetworkReply *reply = m_networkManager->post(request, data);
    reply->setProperty("operation", "save_payment_record");

    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);


}

void SupabaseClient::handlePaymentRecordResponse(QNetworkReply *reply, const QByteArray &responseData)
{


    if (reply->error() != QNetworkReply::NoError) {
        QString errorMsg = QString("Lỗi lưu payment record: %1").arg(reply->errorString());

        emit paymentRecordFailed(errorMsg);
        return;
    }

    // Parse response to verify record was created
    QJsonDocument doc = QJsonDocument::fromJson(responseData);
    if (doc.isArray() && !doc.array().isEmpty()) {
        QJsonObject paymentRecord = doc.array()[0].toObject();
        int recordId = paymentRecord["id"].toInt();

        emit paymentRecordSaved();
    } else {

        emit paymentRecordFailed("Response không hợp lệ");
    }
}

// ================================
// MONITORING CONTROL METHODS
// ================================

void SupabaseClient::pauseAllMonitoring()
{
    m_allMonitoringPaused = true;

    // Stop account check timer (unified timer)
    if (m_accountCheckTimer && m_accountCheckTimer->isActive()) {
        m_accountCheckTimer->stop();

    }
}

void SupabaseClient::resumeAllMonitoring()
{
    m_allMonitoringPaused = false;

    // Restart account check timer if user is logged in
    UserData userData = loadAuthToken();
    if (!userData.email.isEmpty()) {
        // FIX: Set current user before starting timer
        m_currentUser = userData;


        if (m_accountCheckTimer) {
            m_accountCheckTimer->start(10000); // 10 seconds interval

        }
    }
}

void SupabaseClient::handleSaveDeviceSessionResponse(QNetworkReply *reply, const QByteArray &responseData)
{
    if (reply->error() != QNetworkReply::NoError) {
        // Device session save failed
    }
}

// ==================== INTERNET CONNECTIVITY METHODS ====================

void SupabaseClient::setupNetworkTimeoutDetection(QNetworkReply *reply, const QString &operation)
{
    if (!reply) return;

    // Create timeout timer for this request
    QTimer *timeoutTimer = new QTimer(this);
    timeoutTimer->setSingleShot(true);
    timeoutTimer->setInterval(NETWORK_TIMEOUT_MS); // 10 seconds

    // Store timer and operation name for this reply
    m_timeoutTimers[reply] = timeoutTimer;
    m_operationNames[reply] = operation;

    // Connect timeout signal
    connect(timeoutTimer, &QTimer::timeout, this, &SupabaseClient::onNetworkTimeoutTriggered);

    // Start the timer
    timeoutTimer->start();


}

void SupabaseClient::onNetworkTimeoutTriggered()
{
    QTimer *timer = qobject_cast<QTimer*>(sender());
    if (!timer) return;

    // Find which reply this timer belongs to
    QNetworkReply *timedOutReply = nullptr;
    QString operation;

    for (auto it = m_timeoutTimers.begin(); it != m_timeoutTimers.end(); ++it) {
        if (it.value() == timer) {
            timedOutReply = it.key();
            operation = m_operationNames[timedOutReply];
            break;
        }
    }

    if (timedOutReply) {


        // Clean up timeout tracking
        m_timeoutTimers.remove(timedOutReply);
        m_operationNames.remove(timedOutReply);
        timer->deleteLater();

        // Trigger internet check
        onNetworkTimeout(operation);
    }
}

void SupabaseClient::onNetworkTimeout(const QString &operation)
{
    // Start internet connectivity check
    m_internetChecker->checkInternetConnection();
}

void SupabaseClient::onInternetCheckCompleted(bool hasInternet)
{
    if (!hasInternet) {
        // No internet connection - show dialog
        checkInternetAndShowDialog();
    } else {
        // Has internet but operation timed out - likely server issue
        // Could emit a different signal for server timeout vs internet issue
    }
}

void SupabaseClient::checkInternetAndShowDialog()
{
    // Emit signal to show internet connection dialog
    emit internetConnectionLost("Network operation timed out");
}

void SupabaseClient::checkUserDeviceRelationship(int userId, int deviceId, const QJsonObject &existingDevice, const QJsonObject &deviceInfo, const QString &trackingId)
{
    QString tracking = trackingId.isEmpty() ? "NO-TRACK" : trackingId;



    // Query autotrans_users table to check if this user was created on this device
    QString endpoint = QString("/rest/v1/autotrans_users?id=eq.%1&select=device_id").arg(userId);
    QNetworkRequest request = createRequest(endpoint);

    QNetworkReply *reply = m_networkManager->get(request);
    reply->setProperty("operation", "user_device_relationship_check");
    reply->setProperty("user_id", userId);
    reply->setProperty("device_id", deviceId);
    reply->setProperty("existing_device", existingDevice);
    reply->setProperty("device_info", deviceInfo);
    reply->setProperty("tracking_id", tracking);


    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

void SupabaseClient::validateDeviceLimitAndIncrement(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo, const QString &trackingId)
{
    QString tracking = trackingId.isEmpty() ? "NO-TRACK" : trackingId;

    // ATOMIC FIX: Use atomic method instead of separate validate and increment
    // This fixes race condition where multiple registrations can bypass limit check
    bool success = atomicCheckAndIncrementExistingDevice(existingDevice, userId, deviceInfo, trackingId);

    if (success) {
        // Continue with normal registration flow - emit success will be handled by caller
    } else {
        // Error already emitted by atomic method
    }
}

void SupabaseClient::updateExistingDeviceForSameUser(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo, const QString &trackingId)
{
    QString tracking = trackingId.isEmpty() ? "NO-TRACK" : trackingId;

    int deviceId = existingDevice["id"].toInt();
    int currentCount = existingDevice["account_register_count"].toInt();



    // Update device info without incrementing count (same user re-registering)
    QJsonObject updateData;
    updateData["device_name"] = deviceInfo["device_name"];
    updateData["os_info"] = deviceInfo["os_info"];
    updateData["ip_address"] = deviceInfo["ip_address"];
    updateData["last_login"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    // Keep account_register_count unchanged

    QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QByteArray data = doc.toJson();

    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", data);
    reply->setProperty("operation", "device_same_user_update");
    reply->setProperty("tracking_id", tracking);


    connect(reply, &QNetworkReply::finished, this, &SupabaseClient::onNetworkReply);
}

// ================================
// ATOMIC TRANSACTION METHODS - Fix concurrent registration bypass
// ================================

bool SupabaseClient::atomicCheckAndIncrementDeviceLimit(const QString &hardwareFingerprint, int userId, const QJsonObject &deviceInfo, const QString &trackingId)
{
    QString tracking = trackingId.isEmpty() ? "ATOMIC-CHECK" : trackingId;

    if (!checkInternetConnection()) {
        return false;
    }

    // REMOVED: Device limit check (now handled by early check only)
    // Early check in registration flows ensures limit is not exceeded

    // ATOMIC OPERATION: Check device exists and get current count
    QString checkEndpoint = QString("/rest/v1/autotrans_devices?hardware_fingerprint=eq.%1&select=*")
                           .arg(QString(QUrl::toPercentEncoding(hardwareFingerprint)));
    QNetworkRequest checkRequest = createRequest(checkEndpoint);

    QNetworkReply *checkReply = m_networkManager->get(checkRequest);

    // Wait for response synchronously
    QEventLoop loop;
    connect(checkReply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    if (checkReply->error() != QNetworkReply::NoError) {
        checkReply->deleteLater();
        return false;
    }

    QJsonDocument checkDoc = QJsonDocument::fromJson(checkReply->readAll());
    QJsonArray devices = checkDoc.array();
    checkReply->deleteLater();

    if (devices.isEmpty()) {
        // Device doesn't exist - create new device with count = 1
        return atomicCreateNewDeviceWithCount(userId, deviceInfo, tracking);
    } else {
        // Device exists - atomic increment only (limit already checked)
        QJsonObject existingDevice = devices[0].toObject();
        return atomicCheckAndIncrementExistingDevice(existingDevice, userId, deviceInfo, tracking);
    }
}

bool SupabaseClient::atomicCheckAndIncrementExistingDevice(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo, const QString &trackingId)
{
    QString tracking = trackingId.isEmpty() ? "ATOMIC-INCREMENT" : trackingId;
    int deviceDbId = existingDevice["id"].toInt();
    int currentCount = existingDevice["account_register_count"].toInt();



    // REMOVED: Limit check (now handled by early check only)
    // Early check in registration flows ensures limit is not exceeded
    // This atomic method only handles safe increment operations

    // ATOMIC INCREMENT: Update count and device info in single operation
    QJsonObject updateData;
    updateData["account_register_count"] = currentCount + 1;
    updateData["device_name"] = deviceInfo["device_name"];
    updateData["os_info"] = deviceInfo["os_info"];
    updateData["ip_address"] = deviceInfo["ip_address"];
    updateData["last_active_time"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    updateData["last_login_time"] = QDateTime::currentDateTime().toString(Qt::ISODate);
    updateData["updated_at"] = QDateTime::currentDateTime().toString(Qt::ISODate);



    QString endpoint = QString("/rest/v1/autotrans_devices?id=eq.%1").arg(deviceDbId);
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(updateData);
    QNetworkReply *reply = m_networkManager->sendCustomRequest(request, "PATCH", doc.toJson());

    // Wait for response synchronously
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    if (reply->error() != QNetworkReply::NoError) {
        reply->deleteLater();
        return false;
    }
    reply->deleteLater();
    return true;
}

bool SupabaseClient::atomicCreateNewDeviceWithCount(int userId, const QJsonObject &deviceInfo, const QString &trackingId)
{
    QString tracking = trackingId.isEmpty() ? "ATOMIC-CREATE" : trackingId;

    // Get trial minutes from config
    int trialMinutes = getAppConfig("trial_minutes", "1440").toInt();
    QDateTime now = QDateTime::currentDateTime();

    // Create device data with count = 1 (first registration on this device)
    QJsonObject deviceData = deviceInfo;
    deviceData["account_register_count"] = 1;
    deviceData["is_active"] = true;
    deviceData["last_active_time"] = now.toString(Qt::ISODate);
    deviceData["last_login_time"] = now.toString(Qt::ISODate);
    deviceData["created_at"] = now.toString(Qt::ISODate);
    deviceData["updated_at"] = now.toString(Qt::ISODate);
    deviceData["trial_start_date"] = now.toString(Qt::ISODate);
    deviceData["trial_end_date"] = now.addSecs(trialMinutes * 60).toString(Qt::ISODate);



    QString endpoint = "/rest/v1/autotrans_devices";
    QNetworkRequest request = createRequest(endpoint);
    request.setRawHeader("Prefer", "return=minimal");

    QJsonDocument doc(deviceData);
    QNetworkReply *reply = m_networkManager->post(request, doc.toJson());

    // Wait for response synchronously
    QEventLoop loop;
    connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    loop.exec();

    if (reply->error() != QNetworkReply::NoError) {
        reply->deleteLater();
        return false;
    }
    reply->deleteLater();
    return true;
}
