#ifndef AUTHMANAGER_H
#define AUTHMANAGER_H

#include <QObject>
#include <QNetworkAccessManager>
#include <QNetworkReply>
#include <QJsonObject>
#include <QJsonArray>
#include <QTimer>
#include "userdata.h"

class SupabaseClient;

class AuthManager : public QObject
{
    Q_OBJECT

public:
    explicit AuthManager(SupabaseClient *supabaseClient, QObject *parent = nullptr);

    // Unified login methods
    void loginWithEmail(const QString &email, const QString &password);
    void loginWithGoogle(const QString &email, const QString &fullName);
    void loginWithVerifiedUser(const UserData &userData);

    // Unified registration methods
    void registerWithEmail(const QString &fullName, const QString &email, 
                          const QString &password, const QString &phone);
    void registerWithGoogle(const QString &fullName, const QString &email);
    void registerWithGoogleComplete(const QString &fullName, const QString &email,
                                   const QString &password, const QString &phone);

signals:
    // Login signals
    void loginSuccessful(const UserData &userData);
    void loginFailed(const QString &errorMessage);
    
    // Registration signals
    void registerSuccessful(const UserData &userData);
    void registerFailed(const QString &errorMessage);
    
    // Google specific signals
    void googleUserExists(const UserData &userData);
    void googleUserNotExists(const QString &email, const QString &fullName);
    void googleAccountLimitExceeded(const QString &email, const QString &fullName);

private slots:
    void onSupabaseLoginSuccess(const UserData &userData);
    void onSupabaseLoginFailed(const QString &errorMessage);
    void onSupabaseRegisterSuccess(const UserData &userData);
    void onSupabaseRegisterFailed(const QString &errorMessage);
    void onSupabaseGoogleUserExists(const UserData &userData);
    void onSupabaseGoogleUserNotExists(const QString &email, const QString &fullName);
    void onSupabaseGoogleAccountLimitExceeded(const QString &email, const QString &fullName);

private:
    // Core login/registration processing
    void completeLoginProcess(const UserData &userData);
    void completeRegistrationProcess(const UserData &userData);
    
    // Validation helpers
    bool validateEmailLogin(const QString &email, const QString &password);
    bool validateRegistration(const QString &fullName, const QString &email, 
                            const QString &password, const QString &phone);
    
    // Helper methods
    void setupSupabaseConnections();
    void logLoginSuccess(const UserData &userData, const QString &method);
    void logRegistrationSuccess(const UserData &userData, const QString &method);

private:
    SupabaseClient *m_supabaseClient;
};

#endif // AUTHMANAGER_H
