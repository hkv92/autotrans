#include "authmanager.h"
#include "supabaseclient.h"
#include "authenticationservice.h"
#include <QRegularExpression>

AuthManager::AuthManager(SupabaseClient *supabaseClient, QObject *parent)
    : QObject(parent)
    , m_supabaseClient(supabaseClient)
{
    setupSupabaseConnections();

}

void AuthManager::setupSupabaseConnections()
{
    // Connect to SupabaseClient signals
    connect(m_supabaseClient, &SupabaseClient::loginSuccessful, 
            this, &AuthManager::onSupabaseLoginSuccess);
    connect(m_supabaseClient, &SupabaseClient::loginFailed, 
            this, &AuthManager::onSupabaseLoginFailed);
    connect(m_supabaseClient, &SupabaseClient::registerSuccessful, 
            this, &AuthManager::onSupabaseRegisterSuccess);
    connect(m_supabaseClient, &SupabaseClient::registerFailed, 
            this, &AuthManager::onSupabaseRegisterFailed);
    connect(m_supabaseClient, &SupabaseClient::googleUserExists, 
            this, &AuthManager::onSupabaseGoogleUserExists);
    connect(m_supabaseClient, &SupabaseClient::googleUserNotExists, 
            this, &AuthManager::onSupabaseGoogleUserNotExists);
    connect(m_supabaseClient, &SupabaseClient::googleAccountLimitExceeded, 
            this, &AuthManager::onSupabaseGoogleAccountLimitExceeded);
    

}

void AuthManager::loginWithEmail(const QString &email, const QString &password)
{
    // AuthenticationService handles validation internally (PHASE 2 - SIMPLIFIED)
    m_supabaseClient->authenticationService()->loginWithEmail(email, password);
}

void AuthManager::loginWithGoogle(const QString &email, const QString &fullName)
{
    // Delegate to AuthenticationService (PHASE 4 - NEW)
    m_supabaseClient->authenticationService()->checkGoogleUserExists(email, fullName);
}

void AuthManager::loginWithVerifiedUser(const UserData &userData)
{
    // Delegate to SupabaseClient
    m_supabaseClient->loginWithVerifiedUser(userData);
}

void AuthManager::registerWithEmail(const QString &fullName, const QString &email,
                                   const QString &password, const QString &phone)
{
    // AuthenticationService handles validation internally (PHASE 2 - SIMPLIFIED)
    m_supabaseClient->authenticationService()->registerWithEmail(fullName, email, password, phone);
}

void AuthManager::registerWithGoogle(const QString &fullName, const QString &email)
{
    // Delegate to SupabaseClient
    m_supabaseClient->createGoogleAccount(fullName, email);
}

void AuthManager::registerWithGoogleComplete(const QString &fullName, const QString &email,
                                            const QString &password, const QString &phone)
{
    // AuthenticationService handles validation internally (PHASE 4 - SIMPLIFIED)
    m_supabaseClient->authenticationService()->createGoogleAccountWithInfo(fullName, email, password, phone);
}

// ================================
// CORE PROCESSING METHODS
// ================================

void AuthManager::completeLoginProcess(const UserData &userData)
{
    // This is where all login flows converge
    // All necessary steps are already handled by SupabaseClient

    // Update user's last app version on successful login
    if (userData.id > 0) {
        m_supabaseClient->updateUserLastVersion(userData.id);
    }

    logLoginSuccess(userData, "Unified");
    emit loginSuccessful(userData);
}

void AuthManager::completeRegistrationProcess(const UserData &userData)
{
    // This is where all registration flows converge
    // All necessary steps are already handled by SupabaseClient
    // Just log and emit success

    logRegistrationSuccess(userData, "Unified");
    emit registerSuccessful(userData);
}

// ================================
// VALIDATION METHODS
// ================================

bool AuthManager::validateEmailLogin(const QString &email, const QString &password)
{
    if (email.trimmed().isEmpty()) {
        emit loginFailed("Vui lòng nhập email");
        return false;
    }

    if (password.isEmpty()) {
        emit loginFailed("Vui lòng nhập mật khẩu");
        return false;
    }

    // Use AuthenticationService for email validation
    if (!m_supabaseClient->authenticationService()->validateEmailFormat(email)) {
        emit loginFailed("Email không hợp lệ");
        return false;
    }

    return true;
}

bool AuthManager::validateRegistration(const QString &fullName, const QString &email, 
                                      const QString &password, const QString &phone)
{
    // Full name validation
    if (fullName.trimmed().length() < 5) {
        emit registerFailed("Họ tên phải có ít nhất 5 ký tự");
        return false;
    }
    
    // Email validation
    if (email.trimmed().isEmpty()) {
        emit registerFailed("Vui lòng nhập email");
        return false;
    }
    
    // Use AuthenticationService for email format validation
    if (!m_supabaseClient->authenticationService()->validateEmailFormat(email)) {
        emit registerFailed("Email không hợp lệ");
        return false;
    }

    // Use AuthenticationService for email domain validation
    if (!m_supabaseClient->authenticationService()->validateEmailDomain(email)) {
        emit registerFailed("Chỉ chấp nhận email Gmail, Hotmail hoặc Outlook");
        return false;
    }
    
    if (email.length() > 50) {
        emit registerFailed("Email không được vượt quá 50 ký tự");
        return false;
    }
    
    // Password validation
    if (password.length() < 4) {
        emit registerFailed("Mật khẩu phải có ít nhất 4 ký tự");
        return false;
    }
    
    // Use AuthenticationService for phone validation
    if (!m_supabaseClient->authenticationService()->validatePhoneFormat(phone)) {
        emit registerFailed("Số điện thoại phải có đúng 10 chữ số");
        return false;
    }
    
    return true;
}

// ================================
// SUPABASE SIGNAL HANDLERS
// ================================

void AuthManager::onSupabaseLoginSuccess(const UserData &userData)
{
    completeLoginProcess(userData);
}

void AuthManager::onSupabaseLoginFailed(const QString &errorMessage)
{
    emit loginFailed(errorMessage);
}

void AuthManager::onSupabaseRegisterSuccess(const UserData &userData)
{
    completeRegistrationProcess(userData);
}

void AuthManager::onSupabaseRegisterFailed(const QString &errorMessage)
{
    emit registerFailed(errorMessage);
}

void AuthManager::onSupabaseGoogleUserExists(const UserData &userData)
{
    // For Google login, complete the login process first, then emit specific signal
    completeLoginProcess(userData);
    emit googleUserExists(userData);
}

void AuthManager::onSupabaseGoogleUserNotExists(const QString &email, const QString &fullName)
{
    emit googleUserNotExists(email, fullName);
}

void AuthManager::onSupabaseGoogleAccountLimitExceeded(const QString &email, const QString &fullName)
{
    emit googleAccountLimitExceeded(email, fullName);
}

// ================================
// HELPER METHODS
// ================================

void AuthManager::logLoginSuccess(const UserData &userData, const QString &method)
{
    // Login success logged
}

void AuthManager::logRegistrationSuccess(const UserData &userData, const QString &method)
{
    // Registration success logged
}
