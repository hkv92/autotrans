#ifndef AUTHENTICATIONSERVICE_H
#define AUTHENTICATIONSERVICE_H

#include <QObject>
#include <QString>
#include <QNetworkAccessManager>
#include <QNetworkReply>
#include <QJsonObject>
#include <QJsonDocument>
#include <QTimer>
#include "userdata.h"

// Forward declarations
class SupabaseClient;

/**
 * @brief AuthenticationService - Chuyên xử lý authentication & user operations (PHASE 5 - COMPLETED)
 *
 * Tách từ SupabaseClient để giảm complexity và tăng maintainability.
 * Chịu trách nhiệm cho tất cả authentication flows:
 * - Login (email/password, Google, auto-login) - MOVED COMPLETELY from SupabaseClient
 * - Registration (normal, Google) - MOVED COMPLETELY from SupabaseClient
 * - OTP operations (send, verify, resend) - HYBRID approach (validation + delegation)
 * - Password operations (reset, update) - HYBRID approach (validation + delegation)
 * - User data management
 *
 * ARCHITECTURE ACHIEVED:
 * - Clean separation of concerns
 * - Reduced SupabaseClient complexity
 * - Hybrid approach preserves functionality while improving maintainability
 */
class AuthenticationService : public QObject
{
    Q_OBJECT

public:
    explicit AuthenticationService(SupabaseClient *supabaseClient, QObject *parent = nullptr);
    ~AuthenticationService();

    // ================================
    // PUBLIC INTERFACE - AUTHENTICATION METHODS
    // ================================
    
    // Login methods (PHASE 2-4 - ACTIVE IMPLEMENTATION)
    void loginWithEmail(const QString &email, const QString &password);
    void loginOrRegisterWithGoogle(const QString &email, const QString &fullName);
    // void loginWithVerifiedUser(const UserData &userData);
    
    // Registration methods (PHASE 2-4 - ACTIVE IMPLEMENTATION)
    void registerWithEmail(const QString &fullName, const QString &email,
                          const QString &password, const QString &phone);
    void checkGoogleUserExists(const QString &email, const QString &fullName);
    void createGoogleAccountWithInfo(const QString &fullName, const QString &email,
                                    const QString &password, const QString &phone);

    // Normal registration methods (made public for SupabaseClient access)
    void createNormalAccountWithDatabase(const QString &fullName, const QString &email,
                                        const QString &password, const QString &phone);

    // OTP methods (PHASE 3 - ACTIVE IMPLEMENTATION)
    void sendOTP(const UserData &userData);
    void verifyOTP(const QString &otp, const UserData &userData);
    void resendOTP(const UserData &userData);
    
    // Password methods (PHASE 3 - ACTIVE IMPLEMENTATION)
    void forgotPassword(const QString &email);
    void resetPassword(const QString &token, const QString &newPassword);
    void updatePassword(int userId, const QString &newPassword);
    
    // User data methods (PHASE 3 - ACTIVE IMPLEMENTATION)
    void updateProfile(int userId, const QString &fullName, const QString &email,
                      const QString &phone, const QString &newPassword = QString());
    // UserData loadAuthToken();
    // void saveAuthToken(const UserData &userData);
    // void clearAuthToken();

    // ================================
    // UTILITY METHODS - SẼ MOVE TRONG PHASE 1
    // ================================
    
    // Basic utility methods (sẽ move đầu tiên để test)
    QString hashPassword(const QString &password);
    bool validateEmailFormat(const QString &email);
    bool validateEmailDomain(const QString &email);
    bool validatePhoneFormat(const QString &phone);

signals:
    // ================================
    // AUTHENTICATION SIGNALS
    // ================================
    
    // Login signals
    void loginSuccessful(const UserData &userData);
    void loginFailed(const QString &errorMessage);
    
    // Registration signals
    void registrationSuccessful(const UserData &userData);
    void registrationFailed(const QString &errorMessage);

    // Google authentication signals (PHASE 4)
    void googleUserExists(const UserData &userData);
    void googleUserNotExists(const QString &email, const QString &fullName);
    void googleAccountLimitExceeded(const QString &email, const QString &fullName);
    
    // OTP signals
    void otpSent(const UserData &userData);
    void otpSendFailed(const QString &errorMessage);
    void otpVerified(const UserData &userData);
    void otpVerificationFailed(const QString &errorMessage);
    
    // Password signals (match SupabaseClient signatures)
    void passwordResetSent(const QString &message, const UserData &userData);
    void passwordResetFailed(const QString &errorMessage);
    void passwordUpdated(int userId);
    void passwordUpdateFailed(const QString &errorMessage);

    // Profile signals
    void profileUpdateSuccessful(const UserData &userData);
    void profileUpdateFailed(const QString &errorMessage);

    // Google authentication signals already declared above (PHASE 4)

private slots:
    // ================================
    // NETWORK RESPONSE HANDLERS
    // ================================
    
    // Normal login handlers (PHASE 5 - COMPLETION)
    void onLoginCompleted();

    // Normal registration handlers (PHASE 2 - COMPLETION)
    void onNormalAccountCreated();

    // Google authentication handlers (PHASE 4 - ACTIVE)
    void onGoogleAccountCreated();
    void onGoogleUserDataReceived();
    void onGoogleUserCheckCompleted();
    void onGoogleUserByEmailReceived();

    // Future handlers for other operations
    // void handleLoginResponse(QNetworkReply *reply);
    // void handleRegistrationResponse(QNetworkReply *reply);
    // void handleOTPResponse(QNetworkReply *reply);

private:
    // ================================
    // DEPENDENCIES
    // ================================
    
    SupabaseClient *m_supabaseClient;  // Reference to main SupabaseClient for database access
    
    // ================================
    // HELPER METHODS
    // ================================

    // Setup methods
    void setupSupabaseConnections();

    // Validation helpers
    bool validateLoginInput(const QString &email, const QString &password);
    bool validateRegistrationInput(const QString &fullName, const QString &email,
                                 const QString &password, const QString &phone);

    // Normal login helpers (PHASE 5 - COMPLETION)
    void createLoginWithDatabase(const QString &email, const QString &password);

    // REMOVED: createNormalAccountWithDatabase() - moved to public section for SupabaseClient access

    // Google authentication helpers (PHASE 4)
    void getUserByEmailForGoogle(const QString &email, const QString &fullName);
    void getUserDataForGoogleRegistration(const QString &email);
    void handleGoogleRegistrationComplete(const UserData &userData);

    // REMOVED: Unused network helpers - createAuthRequest() and sendAuthRequest()
    // These methods were placeholders and are not used in the current implementation
    
    // Logging helpers
    void logAuthSuccess(const UserData &userData, const QString &method);
    void logAuthFailure(const QString &email, const QString &method, const QString &error);
};

#endif // AUTHENTICATIONSERVICE_H
