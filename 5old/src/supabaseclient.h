#ifndef SUPABASECLIENT_H
#define SUPABASECLIENT_H

#include <QObject>
#include <QNetworkAccessManager>
#include <QNetworkReply>
#include <QJsonObject>
#include <QJsonDocument>
#include <QTimer>
#include <QSettings>
#include <QPixmap>
#include "userdata.h"
#include "internetchecker.h"

class AuthManager;
class DeviceManager;
class PostAuthManager;
class AuthenticationService;

class SupabaseClient : public QObject
{
    Q_OBJECT

    // Friend class for PostAuthManager to access private methods
    friend class PostAuthManager;

public:
    // App identification constants
    static const QString APP_ID;
    static const QString APP_VERSION;

    explicit SupabaseClient(QObject *parent = nullptr);
    ~SupabaseClient();

    // Manager access methods
    AuthManager* authManager() const { return m_authManager; }
    DeviceManager* deviceManager() const { return m_deviceManager; }
    AuthenticationService* authenticationService() const { return m_authenticationService; }

    // Expose network manager and methods for managers
    QNetworkAccessManager* networkManager() const { return m_networkManager; }
    QNetworkRequest createRequest(const QString &endpoint) const;

    // SEPARATED REGISTRATION FLOWS - Independent implementations

    // REMOVED: registerUser() - moved to AuthenticationService::registerWithEmail()

    // Google registration flow (independent - keep existing stable logic)
    void createGoogleAccount(const QString &fullName, const QString &email);
    // REMOVED: createGoogleAccountWithInfo() - moved to AuthenticationService::createGoogleAccountWithInfo()
    // OTP methods (RESTORED for functionality)
    void verifyOTP(const QString &otp, const UserData &userData);
    void resendOTP(const UserData &userData);
    void loginWithVerifiedUser(const UserData &userData);
    void performAutoLogin(const UserData &userData, bool deviceAlreadyExists = false);

    // REMOVED: login() - moved to AuthenticationService::loginWithEmail()
    void proceedWithVerifiedLogin(const UserData &userData);
    // REMOVED: loginOrRegisterWithGoogle() - moved to AuthenticationService::loginOrRegisterWithGoogle()
    // REMOVED: checkGoogleUserExists() - moved to AuthenticationService::checkGoogleUserExists()


    void getUserByEmailForGoogleComplete(const QString &email);
    void deletePendingAccount(int userId, const QString &email);
    void logout();
    void forgotPassword(const QString &email);
    void resetPassword(const QString &token, const QString &newPassword);
    void updateUserPassword(int userId, const QString &newPassword);
    void updateUserProfile(int userId, const QString &fullName, const QString &email,
                          const QString &phone, const QString &newPassword = QString());
    void sendEmailChangeOTP(int userId, const QString &newEmail);
    bool cleanPendingEmailRecords(const QString &email);
    
    // Device management
    void registerDevice(int userId, const QJsonObject &deviceInfo, const QString &trackingId = QString());
    void updateDeviceForExistingUser(int userId, const QJsonObject &deviceInfo);
    void updateDeviceActivity(int deviceId = -1);
    void updateLastLoginTime(int deviceId);
    void getDeviceAfterRegistration(int userId, const QString &deviceId);
    void updateActiveUserOnDevice(int userId);
    void ensureDeviceAndUpdateActiveUser(int userId, const QJsonObject &deviceInfo);

    // Device info (made public for AuthenticationService)
    QJsonObject getDeviceInfo();
    void registerDeviceSynchronously(int userId, const QJsonObject &deviceInfo);

    // Utility methods (made public for AuthenticationService)
    bool checkInternetConnection();
    bool checkAccountLimitForDevice(const QString &hardwareFingerprint);

    // Network utilities (made public for AuthenticationService)
    QString getCurrentIP();

    // Configuration
    QString getConfig(const QString &key, const QString &defaultValue = QString());
    QString getAppConfig(const QString &key, const QString &defaultValue = QString());
    QString getEmailServerConfig(const QString &key, const QString &defaultValue = QString());
    QString getGoogleAuthConfig(const QString &key, const QString &defaultValue = QString());
    void loadEmailConfig();

    // Version tracking
    void updateUserLastVersion(int userId);

    // Cancel current email operations
    void cancelEmailOperations();

    // Account limit validation
    int getMaxAccountsPerDevice();
    // bool checkAccountLimitForDevice(const QString &hardwareFingerprint); // MOVED to public section for AuthenticationService access
    int countAccountsForDevice(const QString &hardwareFingerprint);
    
    // Account status
    bool checkAccountBlockedSync(const UserData &userData); // PRIORITY #1 - Synchronous block check - returns immediately
    void checkAccountBlocked(const UserData &userData); // PRIORITY #1 - Async block check for detailed logging
    void checkAccountStatus();
    void logTrialCalculation(const UserData &userData);
    void updateTrialTime(int userId, qint64 secondsLeft); // Updates trial_time_remaining field with formatted text
    QString formatSecondsToText(qint64 totalSeconds);

    // Trial time calculation helpers (shared logic)
    qint64 calculateTrialSecondsLeft(const QString &trialStartTimestamp);
    void updateTrialTimeForUser(int userId, const QString &trialStartTimestamp);

    // CACHE ENHANCEMENT: Get cached account info for immediate display
    UserData getCachedAccountInfo();

    // REMOVED: getSubscriptionDaysLeft() - PRO is lifetime activation
    void startAccountCheckTimer();
    void stopAccountCheckTimer();
    void stopAccountCheckTimerForHighPriority(); // Stop timer for version update or new device notifications
    void restartAccountCheckTimer(); // Restart timer from beginning (for dialog close events)

    // Email validation
    void checkEmailExists(const QString &email, int excludeUserId = -1);

    // Token management
    bool checkTokenValid();
    void saveAuthToken(const UserData &userData);
    UserData loadAuthToken();
    void clearAuthToken();

    // Device-based persistent login
    bool hasValidDeviceSession(); // Check device + IP for auto-login
    bool validateDeviceSession(const UserData &userData);
    void saveDeviceSessionInfo(int userId, const QString &deviceFingerprint, const QString &currentIP);
    bool checkAutoLogoutTime(const QString &deviceLastLoginTime); // Check auto-logout time from device data

    // Payment methods
    void loadPaymentConfig();
    void generatePaymentQR(int amount, const QString &content);
    void checkPaymentStatus(const QString &content, int amount, const QDateTime &qrCreationTime = QDateTime());
    void upgradeAccountToPro(int userId);
    void savePaymentRecord(int userId, int amount, const QString &content, const QString &transactionId);

    // Payment monitoring control
    void pauseAllMonitoring();
    void resumeAllMonitoring();

signals:
    // Authentication signals
    void loginSuccessful(const UserData &userData);
    void loginFailed(const QString &errorMessage);
    void registerSuccessful(const UserData &userData);
    void registerFailed(const QString &errorMessage);
    void otpVerifySuccessful(const UserData &userData);
    void otpVerifyFailed(const QString &errorMessage);
    void otpSentSuccessful(const UserData &userData);
    void otpSentFailed(const QString &errorMessage);
    void passwordResetSent(const QString &message, const UserData &userData);
    void passwordResetFailed(const QString &errorMessage);
    void profileUpdateSuccessful(const UserData &userData);
    void profileUpdateFailed(const QString &errorMessage);
    void emailChangeOTPSent(const UserData &userData);
    void emailChangeOTPFailed(const QString &errorMessage);
    void accountExpired();
    // emailConfigLoaded signal removed - now handled by GlobalEmailService

    // Startup notification signals
    void versionUpdateAvailable(const QString &currentVersion, const QString &newVersion);
    void startupCheckCompleted();

    // Login reminder signals
    void loginRequired();

    // Trial time signals
    void trialTimeUpdated(qint64 secondsLeft);

    // Device session signals
    void deviceSessionExpired();
    void deviceSessionValidated();
    void newDeviceDetected(); // New signal for device conflict detection

    // Account block signals
    void accountBlocked(); // PRIORITY #1 - Account blocked signal

    // Email validation signals
    void emailExists(const QString &email);
    void emailAvailable(const QString &email);
    void emailCheckFailed(const QString &email, const QString &errorMessage);

    // Google OAuth signals
    void googleUserExists(const UserData &userData);
    void googleUserNotExists(const QString &email, const QString &fullName);
    void googleAccountLimitExceeded(const QString &email, const QString &fullName);
    void googleAccountCreated(const UserData &userData);

    // Payment signals
    void paymentConfigLoaded(int amount, const QString &bankName, const QString &accountNumber, const QString &accountOwner);
    void paymentQRGenerated(const QPixmap &qrCode);
    void paymentQRFailed(const QString &errorMessage);
    void paymentSuccessful();
    void paymentFailed(const QString &errorMessage);
    void paymentRecordSaved();
    void paymentRecordFailed(const QString &errorMessage);
    void accountUpgraded(const UserData &userData);

    // Internet connectivity signals
    void internetConnectionLost(const QString &operation);

public slots:
    // Startup check methods
    void performStartupCheck();
    void checkAppVersion();
    void checkLoginStatus();

private slots:
    void onNetworkReply();
    void onAccountCheckTimer();
    void onInternetCheckCompleted(bool hasInternet);
    void onNetworkTimeoutTriggered();

private:
    // Network
    QNetworkAccessManager *m_networkManager;
    QTimer *m_accountCheckTimer;
    
    // Supabase configuration
    QString m_supabaseUrl;
    QString m_supabaseKey;
    QJsonObject m_headers;
    
    // Current user data
    UserData m_currentUser;
    QJsonObject m_currentDevice;

    // Manager instances
    AuthManager *m_authManager;
    DeviceManager *m_deviceManager;
    AuthenticationService *m_authenticationService;

    // Payment data
    QString m_sepayApiToken;
    QString m_bankName;
    QString m_accountNumber;
    QString m_accountOwner;
    int m_paymentAmount;

    // Monitoring control
    bool m_allMonitoringPaused;
    
    // Helper methods
    // QJsonObject getDeviceInfo(); // MOVED to public section for AuthenticationService access
    // QString hashPassword(const QString &password); // MOVED to AuthenticationService

    void handleAuthResponse(QNetworkReply *reply, const QString &operation);
    void handleRegisterResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handleLoginResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handleOTPResponse(QNetworkReply *reply, const QString &operation, const QByteArray &responseData);
    void handleOTPUpdateStatusResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handleBlockStatusResponse(QNetworkReply *reply, const QByteArray &responseData); // PRIORITY #1 - Block status handler
    void handleDeviceResponse(QNetworkReply *reply, const QString &operation, const QByteArray &responseData);
    void handlePasswordResetResponse(QNetworkReply *reply, const QString &operation, const QByteArray &responseData);
    void handleAccountStatusResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handleEmailExistsResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handleProfileUpdateResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handleVersionCheckResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handleDeviceSessionResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handleSaveDeviceSessionResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handlePaymentConfigResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handlePaymentStatusResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handlePaymentRecordResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handleAccountUpgradeResponse(QNetworkReply *reply, const QByteArray &responseData);
    void handleConfigResponse(QNetworkReply *reply, const QString &key);

    // Forgot password helpers
    void generateAndSendOTPForForgotPassword(int userId, const QString &email);
    void generateAndSendResetToken(int userId, const QString &email);
    
    // Device methods
    QJsonObject getUserByEmail(const QString &email);
    QJsonObject getUserById(int userId);
    QJsonObject getActiveDevice(int userId, const QString &deviceId);
    QJsonArray getAllActiveDevices(int userId);
    bool deactivateDevice(int deviceId);
    
    // OTP methods
    QString generateOTP();
    bool saveOTPToUser(int userId, const QString &otp);
    bool sendOTPEmail(int userId, const QString &otp);
    bool sendOTPEmailToAddress(const QString &email, const QString &otp);
    void updateUserStatusAfterOTP(int userId, const QString &userEmail);
    void getUserDataAfterOTPVerification(int userId, const QString &userEmail);

    // Device helper methods
    void createNewDevice(int userId, const QJsonObject &deviceInfo, bool isRegistration = false, const QString &trackingId = QString());
    void updateExistingDevice(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo);
    void updateExistingDeviceLoginOnly(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo);
    void incrementDeviceAccountCount(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo, const QString &trackingId = QString());
    void checkUserDeviceRelationship(int userId, int deviceId, const QJsonObject &existingDevice, const QJsonObject &deviceInfo, const QString &trackingId = QString());
    void validateDeviceLimitAndIncrement(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo, const QString &trackingId = QString());
    void updateExistingDeviceForSameUser(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo, const QString &trackingId = QString());
    void transferDeviceToUser(int deviceDbId, int newUserId, const QJsonObject &deviceInfo);

    // ATOMIC TRANSACTION METHODS - Fix concurrent registration bypass
    bool atomicCheckAndIncrementDeviceLimit(const QString &hardwareFingerprint, int userId, const QJsonObject &deviceInfo, const QString &trackingId = QString());
    bool atomicCheckAndIncrementExistingDevice(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo, const QString &trackingId = QString());
    bool atomicCreateNewDeviceWithCount(int userId, const QJsonObject &deviceInfo, const QString &trackingId = QString());

    // Synchronous device operations for simplified flow
    void createDeviceSynchronously(int userId, const QJsonObject &deviceInfo, bool isRegistration = false);
    void updateExistingDeviceSynchronously(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo);
    void updateActiveUserSynchronously(int userId, const QString &hardwareFingerprint);
    // void registerDeviceSynchronously(int userId, const QJsonObject &deviceInfo); // MOVED to public section for AuthenticationService access
    void updateExistingDeviceForRegistrationSynchronously(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo);

    // Password reset helper methods

    // SEPARATED REGISTRATION HELPER METHODS

    // REMOVED: createNormalAccount() - moved to AuthenticationService::createNormalAccountWithDatabase()
    void registerNormalDevice(int userId, const QJsonObject &deviceInfo);
    void incrementNormalDeviceAccountCount(const QJsonObject &existingDevice, int userId, const QJsonObject &deviceInfo);
    void createNormalNewDevice(int userId, const QJsonObject &deviceInfo);

    // Conditional device registration for OTP success (Phương án 3)
    void performConditionalDeviceRegistration(int userId, const QString &userEmail,
                                            const QJsonObject &userData, const QJsonObject &deviceInfo);
    void performDeviceCountIncrement(const QJsonObject &existingDevice, int userId, const QString &userEmail,
                                   const QJsonObject &userData, const QJsonObject &deviceInfo);
    void performNewDeviceCreation(int userId, const QString &userEmail,
                                const QJsonObject &userData, const QJsonObject &deviceInfo);
    void performActiveUserUpdate(int userId, const QString &userEmail, const QJsonObject &userData);
    void emitOTPSuccessWithUserData(int userId, const QString &userEmail, const QJsonObject &userData);
    void updatePendingAccount(int userId, const QString &fullName, const QString &email,
                             const QString &password, const QString &phone);
    void updatePendingAccountAndEmitSuccess(const QJsonObject &existingUser, const QString &fullName,
                                          const QString &email, const QString &password, const QString &phone);

    // Google registration helpers (keep existing - independent)
    void createNewAccount(const QString &fullName, const QString &email,
                         const QString &password, const QString &phone);

    // Helper methods for separated flows
    void getUserByEmailForNormalRegister(const QString &email);
    void getUserByEmailForRegister(const QString &email); // Keep for Google flow
    void getUserByEmailForGoogle(const QString &email, const QString &fullName);

    // Version check methods
    int compareVersions(const QString &version1, const QString &version2);

    // Session utility methods
    // QString getCurrentIP(); // MOVED to public section for AuthenticationService access

    // Utility methods
    // bool checkInternetConnection(); // MOVED to public section for AuthenticationService access
    void emitError(const QString &operation, const QString &error);

    // Internet connectivity checking (timeout-triggered)
    void setupNetworkTimeoutDetection(QNetworkReply *reply, const QString &operation);
    void onNetworkTimeout(const QString &operation);
    void checkInternetAndShowDialog();

    // Internet checker instance
    InternetChecker *m_internetChecker;

    // Network timeout tracking
    QMap<QNetworkReply*, QTimer*> m_timeoutTimers;
    QMap<QNetworkReply*, QString> m_operationNames;
    static const int NETWORK_TIMEOUT_MS = 10000; // 10 seconds as requested
};

#endif // SUPABASECLIENT_H
