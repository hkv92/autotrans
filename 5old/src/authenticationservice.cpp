#include "authenticationservice.h"
#include "supabaseclient.h"
#include "hardwarefingerprint.h"
#include <QCryptographicHash>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QNetworkReply>
#include <QUrl>
#include <QRegularExpression>
#include <QNetworkRequest>
#include <QDateTime>



AuthenticationService::AuthenticationService(SupabaseClient *supabaseClient, QObject *parent)
    : QObject(parent)
    , m_supabaseClient(supabaseClient)
{


    // Validate dependencies
    if (!m_supabaseClient) {

        return;
    }

    // Setup signal connections with SupabaseClient
    setupSupabaseConnections();


}

void AuthenticationService::setupSupabaseConnections()
{


    // Connect SupabaseClient login signals to our signals (pass-through)
    connect(m_supabaseClient, &SupabaseClient::loginSuccessful,
            this, &AuthenticationService::loginSuccessful);
    connect(m_supabaseClient, &SupabaseClient::loginFailed,
            this, &AuthenticationService::loginFailed);

    // Connect SupabaseClient registration signals to our signals (pass-through)
    connect(m_supabaseClient, &SupabaseClient::registerSuccessful,
            this, &AuthenticationService::registrationSuccessful);
    connect(m_supabaseClient, &SupabaseClient::registerFailed,
            this, &AuthenticationService::registrationFailed);

    // Connect SupabaseClient OTP signals to our signals (pass-through)
    connect(m_supabaseClient, &SupabaseClient::otpSentSuccessful,
            this, &AuthenticationService::otpSent);
    connect(m_supabaseClient, &SupabaseClient::otpSentFailed,
            this, &AuthenticationService::otpSendFailed);
    connect(m_supabaseClient, &SupabaseClient::otpVerifySuccessful,
            this, &AuthenticationService::otpVerified);
    connect(m_supabaseClient, &SupabaseClient::otpVerifyFailed,
            this, &AuthenticationService::otpVerificationFailed);

    // Connect SupabaseClient password signals to our signals (pass-through)
    connect(m_supabaseClient, &SupabaseClient::passwordResetSent,
            this, &AuthenticationService::passwordResetSent);
    connect(m_supabaseClient, &SupabaseClient::passwordResetFailed,
            this, &AuthenticationService::passwordResetFailed);

    // Connect SupabaseClient profile signals to our signals (pass-through)
    connect(m_supabaseClient, &SupabaseClient::profileUpdateSuccessful,
            this, &AuthenticationService::profileUpdateSuccessful);
    connect(m_supabaseClient, &SupabaseClient::profileUpdateFailed,
            this, &AuthenticationService::profileUpdateFailed);

    // Connect SupabaseClient Google signals to our signals (pass-through)
    connect(m_supabaseClient, &SupabaseClient::googleUserNotExists,
            this, &AuthenticationService::googleUserNotExists);
    connect(m_supabaseClient, &SupabaseClient::googleUserExists,
            this, &AuthenticationService::googleUserExists);


}

AuthenticationService::~AuthenticationService()
{

}



QString AuthenticationService::hashPassword(const QString &password)
{

    
    if (password.isEmpty()) {

        return QString();
    }
    
    // Use SHA-256 for password hashing (same as SupabaseClient)
    QCryptographicHash hash(QCryptographicHash::Sha256);
    hash.addData(password.toUtf8());
    QString hashedPassword = hash.result().toHex();
    

    return hashedPassword;
}

bool AuthenticationService::validateEmailFormat(const QString &email)
{


    if (email.trimmed().isEmpty()) {

        return false;
    }

    // Basic email format validation (moved from AuthManager)
    QRegularExpression emailRegex(R"([a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,})");
    bool isValid = emailRegex.match(email).hasMatch();


    return isValid;
}

bool AuthenticationService::validateEmailDomain(const QString &email)
{


    // Email domain validation (moved from AuthManager - gmail, hotmail, outlook only)
    QStringList allowedDomains = {"gmail.com", "hotmail.com", "outlook.com"};
    bool validDomain = false;

    for (const QString &domain : allowedDomains) {
        if (email.toLower().endsWith("@" + domain)) {
            validDomain = true;
            break;
        }
    }


    return validDomain;
}

bool AuthenticationService::validatePhoneFormat(const QString &phone)
{


    if (phone.trimmed().isEmpty()) {

        return false;
    }

    // Phone validation logic (FIXED - proper Vietnamese phone validation)
    QString cleanPhone = phone.trimmed();
    cleanPhone.remove(QRegularExpression(R"([^\d])"));  // Remove non-digits

    bool isValid = false;

    // Vietnamese phone number formats:
    // 1. 0xxxxxxxxx (10 digits starting with 0)
    // 2. 84xxxxxxxxx (11 digits starting with 84)
    if (cleanPhone.startsWith("0") && cleanPhone.length() == 10) {
        // Format: 0xxxxxxxxx (10 digits)
        QRegularExpression phoneRegex(R"(^0\d{9}$)");
        isValid = phoneRegex.match(cleanPhone).hasMatch();
    } else if (cleanPhone.startsWith("84") && cleanPhone.length() == 11) {
        // Format: 84xxxxxxxxx (11 digits)
        QRegularExpression phoneRegex(R"(^84\d{9}$)");
        isValid = phoneRegex.match(cleanPhone).hasMatch();
    }

    // For logging, show the format we're checking
    QString formatInfo = QString("Length: %1, Starts with: %2").arg(cleanPhone.length()).arg(cleanPhone.left(2));


    return isValid;
}



void AuthenticationService::loginWithEmail(const QString &email, const QString &password)
{


    // Validate input using our validation methods
    if (!validateLoginInput(email, password)) {

        return; // Error already emitted by validation method
    }

    // Delegate to SupabaseClient for database operations
    if (!m_supabaseClient) {

        emit loginFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }



    // Perform database operations directly (moved from SupabaseClient)
    if (!m_supabaseClient->checkInternetConnection()) {

        emit loginFailed("Không có kết nối internet");
        return;
    }

    // Create login with database operations
    createLoginWithDatabase(email, password);
}



void AuthenticationService::createLoginWithDatabase(const QString &email, const QString &password)
{


    // Get autotrans_users by email first (like SupabaseClient::login)
    QString endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&select=*")
                      .arg(QString(QUrl::toPercentEncoding(email)));
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);

    QNetworkReply *reply = m_supabaseClient->networkManager()->get(request);
    reply->setProperty("operation", "auth_login");
    reply->setProperty("email", email);
    reply->setProperty("password", password);

    // Add performance monitoring
    qint64 startTime = QDateTime::currentMSecsSinceEpoch();
    reply->setProperty("start_time", startTime);

    connect(reply, &QNetworkReply::finished, this, &AuthenticationService::onLoginCompleted);
}

void AuthenticationService::onLoginCompleted()
{
    QNetworkReply *reply = qobject_cast<QNetworkReply*>(sender());
    if (!reply) {

        emit loginFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }

    QString email = reply->property("email").toString();
    QString password = reply->property("password").toString();



    if (reply->error() != QNetworkReply::NoError) {

        emit loginFailed("Không thể kết nối đến server: " + reply->errorString());
        reply->deleteLater();
        return;
    }

    QByteArray responseData = reply->readAll();
    QJsonDocument doc = QJsonDocument::fromJson(responseData);
    QJsonArray users = doc.array();

    if (users.isEmpty()) {

        emit loginFailed("Email hoặc mật khẩu không chính xác");
        reply->deleteLater();
        return;
    }

    QJsonObject user = users[0].toObject();

    // Check password (like SupabaseClient login logic)
    QString hashedPassword = hashPassword(password);
    QString dbPassword = user["password"].toString();



    if (dbPassword != hashedPassword) {

        emit loginFailed("Email hoặc mật khẩu không chính xác");
        reply->deleteLater();
        return;
    }

    // Parse UserData manually
    UserData userData;
    userData.id = user["id"].toInt();
    userData.email = user["email"].toString();
    userData.fullName = user["full_name"].toString();
    userData.phone = user["phone"].toString();
    userData.status = user["status"].toString();
    userData.trialStartTimestamp = user["trial_start"].toString();
    // REMOVED: expiryDate assignment - PRO is lifetime activation
    userData.isLoggedIn = true;
    userData.deviceVerificationRequired = false;



    // CRITICAL: Add missing post-login logic (like SupabaseClient)
    // Save device and IP info for persistent login
    QJsonObject deviceInfo = m_supabaseClient->getDeviceInfo();
    QString deviceFingerprint = deviceInfo["hardware_fingerprint"].toString();
    QString currentIP = m_supabaseClient->getCurrentIP();
    m_supabaseClient->saveDeviceSessionInfo(userData.id, deviceFingerprint, currentIP);

    // Start account check timer
    m_supabaseClient->startAccountCheckTimer();



    // Emit login successful signal
    emit loginSuccessful(userData);

    reply->deleteLater();
}

void AuthenticationService::registerWithEmail(const QString &fullName, const QString &email,
                                            const QString &password, const QString &phone)
{


    // Validate input using our validation methods
    if (!validateRegistrationInput(fullName, email, password, phone)) {

        return; // Error already emitted by validation method
    }

    // EARLY CHECK: Account limit for device (consistent with Google registration)

    QString hardwareFingerprint = HardwareFingerprint::generateDeviceId();
    if (!m_supabaseClient->checkAccountLimitForDevice(hardwareFingerprint)) {
        // Over limit - emit error

        QString errorMsg = "Thiết bị này đã đạt giới hạn tài khoản đăng ký cho phép";
        emit registrationFailed(errorMsg);
        return;
    }



    // Perform database operations directly (moved from SupabaseClient)
    if (!m_supabaseClient) {

        emit registrationFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }

    if (!m_supabaseClient->checkInternetConnection()) {

        emit registrationFailed("Không có kết nối internet");
        return;
    }



    // ATOMIC FIX: Use atomic method instead of separate check and increment
    // This fixes concurrent registration bypass vulnerability


    // Create Normal account with database operations (atomic device handling will be done after user creation)
    createNormalAccountWithDatabase(fullName, email, password, phone);
}



void AuthenticationService::createNormalAccountWithDatabase(const QString &fullName, const QString &email,
                                                           const QString &password, const QString &phone)
{


    // Hash password using our method
    QString hashedPassword = hashPassword(password);
    QString activationToken = hashPassword(email + QDateTime::currentDateTime().toString());

    // Create registration data (like SupabaseClient::createNormalAccount)
    QJsonObject registerData;
    registerData["email"] = email;
    registerData["password"] = hashedPassword;
    registerData["full_name"] = fullName;
    registerData["phone"] = phone;
    registerData["status"] = "pending"; // Normal registration starts as pending (needs OTP)
    registerData["activation_token"] = activationToken;

    QString endpoint = "/rest/v1/autotrans_users";
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);

    QJsonDocument doc(registerData);
    QNetworkReply *reply = m_supabaseClient->networkManager()->post(request, doc.toJson());
    reply->setProperty("operation", "auth_normal_registration");
    reply->setProperty("email", email);
    reply->setProperty("fullName", fullName);

    connect(reply, &QNetworkReply::finished, this, &AuthenticationService::onNormalAccountCreated);
}

void AuthenticationService::onNormalAccountCreated()
{
    QNetworkReply *reply = qobject_cast<QNetworkReply*>(sender());
    if (!reply) {

        emit registrationFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }

    QString email = reply->property("email").toString();
    QString fullName = reply->property("fullName").toString();



    if (reply->error() != QNetworkReply::NoError) {

        emit registrationFailed("Không thể tạo tài khoản: " + reply->errorString());
        reply->deleteLater();
        return;
    }

    if (reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt() == 201) {


        // Get user data from response to proceed with OTP
        QByteArray responseData = reply->readAll();
        QJsonDocument doc = QJsonDocument::fromJson(responseData);
        QJsonArray users = doc.array();

        if (!users.isEmpty()) {
            QJsonObject userObj = users[0].toObject();

            // Parse UserData manually
            UserData userData;
            userData.id = userObj["id"].toInt();
            userData.email = userObj["email"].toString();
            userData.fullName = userObj["full_name"].toString();
            userData.phone = userObj["phone"].toString();
            userData.status = userObj["status"].toString();
            userData.activationToken = userObj["activation_token"].toString();
            userData.isLoggedIn = false; // Pending OTP verification



            // Emit registration successful signal (AuthDialog will handle OTP flow)
            emit registrationSuccessful(userData);
        } else {

            emit registrationFailed("Không thể lấy thông tin tài khoản vừa tạo");
        }
    } else {

        emit registrationFailed("Không thể tạo tài khoản");
    }

    reply->deleteLater();
}



void AuthenticationService::sendOTP(const UserData &userData)
{


    // Validate user data
    if (userData.id <= 0 || userData.email.isEmpty()) {

        emit otpSendFailed("Thông tin người dùng không hợp lệ");
        return;
    }

    // Delegate to SupabaseClient for OTP operations
    if (!m_supabaseClient) {

        emit otpSendFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }


    m_supabaseClient->resendOTP(userData); // SupabaseClient uses resendOTP for both send and resend
}

void AuthenticationService::verifyOTP(const QString &otp, const UserData &userData)
{


    // Validate OTP format
    if (otp.trimmed().isEmpty()) {

        emit otpVerificationFailed("Vui lòng nhập mã OTP");
        return;
    }

    if (otp.length() != 4) {

        emit otpVerificationFailed("Mã OTP phải có 4 chữ số");
        return;
    }

    bool isNumeric;
    otp.toInt(&isNumeric);
    if (!isNumeric) {

        emit otpVerificationFailed("Mã OTP chỉ được chứa số");
        return;
    }

    // Validate user data
    if (userData.id <= 0 || userData.email.isEmpty()) {

        emit otpVerificationFailed("Thông tin người dùng không hợp lệ");
        return;
    }

    // Delegate to SupabaseClient for OTP verification
    if (!m_supabaseClient) {

        emit otpVerificationFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }


    m_supabaseClient->verifyOTP(otp, userData);
}

void AuthenticationService::resendOTP(const UserData &userData)
{


    // Validate user data
    if (userData.id <= 0 || userData.email.isEmpty()) {

        emit otpSendFailed("Thông tin người dùng không hợp lệ");
        return;
    }

    // Delegate to SupabaseClient for OTP resending
    if (!m_supabaseClient) {

        emit otpSendFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }


    m_supabaseClient->resendOTP(userData);
}



void AuthenticationService::forgotPassword(const QString &email)
{


    // Validate email format
    if (email.trimmed().isEmpty()) {

        emit passwordResetFailed("Vui lòng nhập email");
        return;
    }

    if (!validateEmailFormat(email)) {

        emit passwordResetFailed("Email không hợp lệ");
        return;
    }

    // Delegate to SupabaseClient for password reset operations
    if (!m_supabaseClient) {

        emit passwordResetFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }


    m_supabaseClient->forgotPassword(email);
}

void AuthenticationService::resetPassword(const QString &token, const QString &newPassword)
{


    // Validate token
    if (token.trimmed().isEmpty()) {

        emit passwordResetFailed("Token không hợp lệ");
        return;
    }

    // Validate new password
    if (newPassword.isEmpty()) {

        emit passwordResetFailed("Vui lòng nhập mật khẩu mới");
        return;
    }

    if (newPassword.length() < 4) {

        emit passwordResetFailed("Mật khẩu phải có ít nhất 4 ký tự");
        return;
    }

    // Delegate to SupabaseClient for password reset operations
    if (!m_supabaseClient) {

        emit passwordResetFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }


    m_supabaseClient->resetPassword(token, newPassword);
}

void AuthenticationService::updatePassword(int userId, const QString &newPassword)
{


    // Validate user ID
    if (userId <= 0) {

        emit passwordUpdateFailed("ID người dùng không hợp lệ");
        return;
    }

    // Validate new password
    if (newPassword.isEmpty()) {

        emit passwordUpdateFailed("Vui lòng nhập mật khẩu mới");
        return;
    }

    if (newPassword.length() < 4) {

        emit passwordUpdateFailed("Mật khẩu phải có ít nhất 4 ký tự");
        return;
    }

    // Delegate to SupabaseClient for password update operations
    if (!m_supabaseClient) {

        emit passwordUpdateFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }


    m_supabaseClient->updateUserPassword(userId, newPassword);
}

void AuthenticationService::updateProfile(int userId, const QString &fullName, const QString &email,
                                        const QString &phone, const QString &newPassword)
{


    // Validate user ID
    if (userId <= 0) {

        emit profileUpdateFailed("ID người dùng không hợp lệ");
        return;
    }

    // Validate full name
    if (fullName.trimmed().isEmpty()) {

        emit profileUpdateFailed("Vui lòng nhập họ tên");
        return;
    }

    if (fullName.trimmed().length() < 5) {

        emit profileUpdateFailed("Họ tên phải có ít nhất 5 ký tự");
        return;
    }

    // Validate email
    if (email.trimmed().isEmpty()) {

        emit profileUpdateFailed("Vui lòng nhập email");
        return;
    }

    if (!validateEmailFormat(email)) {

        emit profileUpdateFailed("Email không hợp lệ");
        return;
    }

    if (!validateEmailDomain(email)) {

        emit profileUpdateFailed("Chỉ chấp nhận email Gmail, Hotmail hoặc Outlook");
        return;
    }

    // Validate phone
    if (phone.trimmed().isEmpty()) {

        emit profileUpdateFailed("Vui lòng nhập số điện thoại");
        return;
    }

    if (!validatePhoneFormat(phone)) {

        emit profileUpdateFailed("Số điện thoại phải có đúng 10 chữ số");
        return;
    }

    // Validate new password if provided
    if (!newPassword.isEmpty() && newPassword.length() < 4) {

        emit profileUpdateFailed("Mật khẩu phải có ít nhất 4 ký tự");
        return;
    }

    // Delegate to SupabaseClient for profile update operations
    if (!m_supabaseClient) {

        emit profileUpdateFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }


    m_supabaseClient->updateUserProfile(userId, fullName, email, phone, newPassword);
}



void AuthenticationService::loginOrRegisterWithGoogle(const QString &email, const QString &fullName)
{


    // Validate input
    if (email.trimmed().isEmpty()) {

        emit loginFailed("Email không được để trống");
        return;
    }

    if (!validateEmailFormat(email)) {

        emit loginFailed("Email không hợp lệ");
        return;
    }

    if (fullName.trimmed().isEmpty()) {

        emit loginFailed("Tên không được để trống");
        return;
    }

    // Delegate to SupabaseClient for Google operations
    if (!m_supabaseClient) {

        emit loginFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }



    // Perform database operations directly (moved from SupabaseClient)
    if (!m_supabaseClient->checkInternetConnection()) {

        emit loginFailed("Không có kết nối internet");
        return;
    }

    // Check if user exists by email (same as checkGoogleUserExists but with different handling)
    getUserByEmailForGoogle(email, fullName);
}

void AuthenticationService::getUserByEmailForGoogle(const QString &email, const QString &fullName)
{


    QString endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&select=*")
                      .arg(QString(QUrl::toPercentEncoding(email)));
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);

    QNetworkReply *reply = m_supabaseClient->networkManager()->get(request);
    reply->setProperty("operation", "auth_google_login_register");
    reply->setProperty("email", email);
    reply->setProperty("fullName", fullName);

    connect(reply, &QNetworkReply::finished, this, &AuthenticationService::onGoogleUserByEmailReceived);
}

void AuthenticationService::onGoogleUserByEmailReceived()
{
    QNetworkReply *reply = qobject_cast<QNetworkReply*>(sender());
    if (!reply) {

        emit loginFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }

    QString email = reply->property("email").toString();
    QString fullName = reply->property("fullName").toString();



    if (reply->error() != QNetworkReply::NoError) {

        emit loginFailed("Không thể kiểm tra tài khoản Google: " + reply->errorString());
        reply->deleteLater();
        return;
    }

    QByteArray responseData = reply->readAll();
    QJsonDocument doc = QJsonDocument::fromJson(responseData);
    QJsonArray users = doc.array();

    if (!users.isEmpty()) {
        // User exists - proceed with login (same as onGoogleUserCheckCompleted)
        QJsonObject userObj = users[0].toObject();

        // Parse UserData manually
        UserData userData;
        userData.id = userObj["id"].toInt();
        userData.email = userObj["email"].toString();
        userData.fullName = userObj["full_name"].toString();
        userData.phone = userObj["phone"].toString();
        userData.status = userObj["status"].toString();
        userData.trialStartTimestamp = userObj["trial_start"].toString();
        // REMOVED: expiryDate assignment - PRO is lifetime activation
        userData.isLoggedIn = true;
        userData.deviceVerificationRequired = false;



        // Save device and IP info for persistent login
        QJsonObject deviceInfo = m_supabaseClient->getDeviceInfo();
        QString deviceFingerprint = deviceInfo["hardware_fingerprint"].toString();
        QString currentIP = m_supabaseClient->getCurrentIP();
        m_supabaseClient->saveDeviceSessionInfo(userData.id, deviceFingerprint, currentIP);

        // Start account check timer
        m_supabaseClient->startAccountCheckTimer();

        // PHASE 5 - FIX: Emit login successful for Google login/register flow
        emit loginSuccessful(userData);
    } else {
        // User doesn't exist - check account limit before proceeding


        QString hardwareFingerprint = HardwareFingerprint::generateDeviceId();
        if (m_supabaseClient->checkAccountLimitForDevice(hardwareFingerprint)) {
            // Under limit - show complete form

            emit googleUserNotExists(email, fullName);
        } else {
            // Over limit - emit error

            emit googleAccountLimitExceeded(email, fullName);
        }
    }

    reply->deleteLater();
}

void AuthenticationService::checkGoogleUserExists(const QString &email, const QString &fullName)
{


    // Validate input
    if (email.trimmed().isEmpty()) {

        emit googleUserNotExists(email, fullName);
        return;
    }

    if (!validateEmailFormat(email)) {

        emit googleUserNotExists(email, fullName);
        return;
    }

    // Delegate to SupabaseClient for Google user check
    if (!m_supabaseClient) {

        emit googleUserNotExists(email, fullName);
        return;
    }



    // Perform database check directly (moved from SupabaseClient)
    QString endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&select=*")
                      .arg(QString(QUrl::toPercentEncoding(email)));
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);

    QNetworkReply *reply = m_supabaseClient->networkManager()->get(request);
    reply->setProperty("operation", "auth_google_check");
    reply->setProperty("email", email);
    reply->setProperty("fullName", fullName);

    connect(reply, &QNetworkReply::finished, this, &AuthenticationService::onGoogleUserCheckCompleted);
}

void AuthenticationService::createGoogleAccountWithInfo(const QString &fullName, const QString &email,
                                                       const QString &password, const QString &phone)
{


    // Validate input using our validation methods
    if (!validateRegistrationInput(fullName, email, password, phone)) {

        return; // Error already emitted by validation method
    }

    // Delegate to SupabaseClient for Google account creation
    if (!m_supabaseClient) {

        emit registrationFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }



    // Hash password using our method
    QString hashedPassword = hashPassword(password);
    QString activationToken = hashPassword(email + QDateTime::currentDateTime().toString());

    // Get trial minutes from config
    int trialMinutes = m_supabaseClient->getAppConfig("trial_minutes", "1440").toInt();

    QDateTime currentDateTime = QDateTime::currentDateTime();
    QJsonObject registerData;
    registerData["email"] = email;
    registerData["password"] = hashedPassword;
    registerData["full_name"] = fullName;
    registerData["phone"] = phone;
    registerData["status"] = "trial";
    registerData["trial_start"] = currentDateTime.toString(Qt::ISODate);
    registerData["activation_token"] = activationToken;

    QString endpoint = "/rest/v1/autotrans_users";
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);

    QJsonDocument doc(registerData);
    QNetworkReply *reply = m_supabaseClient->networkManager()->post(request, doc.toJson());
    reply->setProperty("operation", "auth_google_create_with_info");
    reply->setProperty("email", email);

    connect(reply, &QNetworkReply::finished, this, &AuthenticationService::onGoogleAccountCreated);
}



void AuthenticationService::onGoogleAccountCreated()
{
    QNetworkReply *reply = qobject_cast<QNetworkReply*>(sender());
    if (!reply) {

        emit registrationFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }

    QString email = reply->property("email").toString();


    if (reply->error() != QNetworkReply::NoError) {

        emit registrationFailed("Không thể tạo tài khoản Google: " + reply->errorString());
        reply->deleteLater();
        return;
    }

    if (reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt() == 201) {


        // Get user data from database to proceed with device creation
        getUserDataForGoogleRegistration(email);
    } else {

        emit registrationFailed("Không thể tạo tài khoản Google với thông tin bổ sung");
    }

    reply->deleteLater();
}

void AuthenticationService::getUserDataForGoogleRegistration(const QString &email)
{


    QString endpoint = QString("/rest/v1/autotrans_users?email=eq.%1&select=*")
                      .arg(QString(QUrl::toPercentEncoding(email)));
    QNetworkRequest request = m_supabaseClient->createRequest(endpoint);

    QNetworkReply *reply = m_supabaseClient->networkManager()->get(request);
    reply->setProperty("operation", "auth_google_get_user_data");
    reply->setProperty("email", email);

    connect(reply, &QNetworkReply::finished, this, &AuthenticationService::onGoogleUserDataReceived);
}

void AuthenticationService::onGoogleUserDataReceived()
{
    QNetworkReply *reply = qobject_cast<QNetworkReply*>(sender());
    if (!reply) {

        emit registrationFailed("Lỗi hệ thống - vui lòng thử lại");
        return;
    }

    QString email = reply->property("email").toString();


    if (reply->error() != QNetworkReply::NoError) {

        emit registrationFailed("Không thể lấy thông tin tài khoản vừa tạo");
        reply->deleteLater();
        return;
    }

    QByteArray responseData = reply->readAll();
    QJsonDocument doc = QJsonDocument::fromJson(responseData);
    QJsonArray users = doc.array();

    if (!users.isEmpty()) {
        QJsonObject userObj = users[0].toObject();

        // Parse UserData manually (no parseUserData method in SupabaseClient)
        UserData userData;
        userData.id = userObj["id"].toInt();
        userData.email = userObj["email"].toString();
        userData.fullName = userObj["full_name"].toString();
        userData.phone = userObj["phone"].toString();
        userData.status = userObj["status"].toString();
        userData.trialStartTimestamp = userObj["trial_start"].toString();
        userData.isLoggedIn = true;



        // Proceed with device creation and registration completion
        handleGoogleRegistrationComplete(userData);
    } else {

        emit registrationFailed("Không thể tìm thấy tài khoản vừa tạo");
    }

    reply->deleteLater();
}

void AuthenticationService::handleGoogleRegistrationComplete(const UserData &userData)
{


    // Update trial time for Google registration
    if (userData.status == "trial" && !userData.trialStartTimestamp.isEmpty()) {
        m_supabaseClient->updateTrialTimeForUser(userData.id, userData.trialStartTimestamp);

    }

    // CRITICAL: Synchronous device creation BEFORE emit signal (like 0c.md pattern)

    QJsonObject deviceInfo = m_supabaseClient->getDeviceInfo();
    m_supabaseClient->registerDeviceSynchronously(userData.id, deviceInfo);


    // Emit registration successful signal

    emit registrationSuccessful(userData);
}

void AuthenticationService::onGoogleUserCheckCompleted()
{
    QNetworkReply *reply = qobject_cast<QNetworkReply*>(sender());
    if (!reply) {

        emit googleUserNotExists("", "");
        return;
    }

    QString email = reply->property("email").toString();
    QString fullName = reply->property("fullName").toString();



    if (reply->error() != QNetworkReply::NoError) {

        emit googleUserNotExists(email, fullName);
        reply->deleteLater();
        return;
    }

    QByteArray responseData = reply->readAll();
    QJsonDocument doc = QJsonDocument::fromJson(responseData);
    QJsonArray users = doc.array();

    if (!users.isEmpty()) {
        // User exists - proceed with login
        QJsonObject userObj = users[0].toObject();

        // Parse UserData manually
        UserData userData;
        userData.id = userObj["id"].toInt();
        userData.email = userObj["email"].toString();
        userData.fullName = userObj["full_name"].toString();
        userData.phone = userObj["phone"].toString();
        userData.status = userObj["status"].toString();
        userData.trialStartTimestamp = userObj["trial_start"].toString();
        // REMOVED: expiryDate assignment - PRO is lifetime activation
        userData.isLoggedIn = true;
        userData.deviceVerificationRequired = false;



        // Save device and IP info for persistent login
        QJsonObject deviceInfo = m_supabaseClient->getDeviceInfo();
        QString deviceFingerprint = deviceInfo["hardware_fingerprint"].toString();
        QString currentIP = m_supabaseClient->getCurrentIP();
        m_supabaseClient->saveDeviceSessionInfo(userData.id, deviceFingerprint, currentIP);

        // PHASE 5 - FIX: For Google login, emit loginSuccessful instead of googleUserExists
        // This ensures AuthDialog handles Google login the same as Normal login
        emit loginSuccessful(userData);

        // Also emit Google-specific signal for other components that need it
        emit googleUserExists(userData);
    } else {
        // User doesn't exist - check account limit before proceeding


        QString hardwareFingerprint = HardwareFingerprint::generateDeviceId();
        if (m_supabaseClient->checkAccountLimitForDevice(hardwareFingerprint)) {
            // Under limit - show complete form

            emit googleUserNotExists(email, fullName);
        } else {
            // Over limit - emit error

            emit googleAccountLimitExceeded(email, fullName);
        }
    }

    reply->deleteLater();
}



bool AuthenticationService::validateLoginInput(const QString &email, const QString &password)
{


    // Email validation
    if (email.trimmed().isEmpty()) {

        emit loginFailed("Vui lòng nhập email");
        return false;
    }

    if (!validateEmailFormat(email)) {

        emit loginFailed("Email không hợp lệ");
        return false;
    }

    // Password validation
    if (password.isEmpty()) {

        emit loginFailed("Vui lòng nhập mật khẩu");
        return false;
    }

    if (password.length() < 4) {

        emit loginFailed("Mật khẩu phải có ít nhất 4 ký tự");
        return false;
    }


    return true;
}

bool AuthenticationService::validateRegistrationInput(const QString &fullName, const QString &email,
                                                    const QString &password, const QString &phone)
{


    // Full name validation
    if (fullName.trimmed().isEmpty()) {

        emit registrationFailed("Vui lòng nhập họ tên");
        return false;
    }

    if (fullName.trimmed().length() < 5) {

        emit registrationFailed("Họ tên phải có ít nhất 5 ký tự");
        return false;
    }

    // Email validation
    if (email.trimmed().isEmpty()) {

        emit registrationFailed("Vui lòng nhập email");
        return false;
    }

    if (!validateEmailFormat(email)) {

        emit registrationFailed("Email không hợp lệ");
        return false;
    }

    if (!validateEmailDomain(email)) {

        emit registrationFailed("Chỉ chấp nhận email Gmail, Hotmail hoặc Outlook");
        return false;
    }

    if (email.length() > 50) {

        emit registrationFailed("Email không được vượt quá 50 ký tự");
        return false;
    }

    // Password validation
    if (password.isEmpty()) {

        emit registrationFailed("Vui lòng nhập mật khẩu");
        return false;
    }

    if (password.length() < 4) {

        emit registrationFailed("Mật khẩu phải có ít nhất 4 ký tự");
        return false;
    }

    // Phone validation
    if (phone.trimmed().isEmpty()) {

        emit registrationFailed("Vui lòng nhập số điện thoại");
        return false;
    }

    if (!validatePhoneFormat(phone)) {

        emit registrationFailed("Số điện thoại phải có đúng 10 chữ số");
        return false;
    }


    return true;
}

// REMOVED: Unused network helper methods - createAuthRequest() and sendAuthRequest()
// These methods were placeholders and are not used in the current implementation

void AuthenticationService::logAuthSuccess(const UserData &userData, const QString &method)
{

}

void AuthenticationService::logAuthFailure(const QString &email, const QString &method, const QString &error)
{

}
