#ifndef POSTAUTHMANAGER_H
#define POSTAUTHMANAGER_H

#include <QObject>
#include <QTimer>
#include "userdata.h"

class MainWindow;
class SupabaseClient;

/**
 * @brief Unified Post-Authentication Manager
 * 
 * Handles all post-authentication operations in a centralized, optimized way.
 * Eliminates code duplication and provides consistent behavior across all auth types.
 */
class PostAuthManager : public QObject
{
    Q_OBJECT

public:
    enum AuthType {
        LOGIN,           // Normal email/password login
        REGISTER,        // Normal email/password registration
        GOOGLE_LOGIN,    // Google OAuth login (existing user)
        GOOGLE_REGISTER, // Google OAuth registration (new user)
        AUTO_LOGIN       // Device session auto-login
    };

    explicit PostAuthManager(MainWindow *mainWindow, SupabaseClient *supabaseClient, QObject *parent = nullptr);

    /**
     * @brief Main entry point for all post-authentication operations
     * @param userData User data from successful authentication
     * @param authType Type of authentication that occurred
     */
    void handleAuthSuccess(const UserData &userData, AuthType authType);

    /**
     * @brief Graceful cleanup of all background operations and timers
     */
    void gracefulCleanup();

    /**
     * @brief Pause all PostAuthManager timers for payment focus
     */
    void pauseAllTimers();

    /**
     * @brief Resume all PostAuthManager timers after payment
     */
    void resumeAllTimers();

private slots:
    void executeBackgroundOperations();
    // TIMER CLEANUP: Removed executeVersionAndTrialChecks() and executeRuntimeTimerStart() slots

private:
    // Core operations
    void saveUserData(const UserData &userData);
    void updateMainWindowUI();
    void handleDeviceOperations(AuthType authType);
    void startBackgroundPipeline(AuthType authType);

    // Helper methods
    QString authTypeToString(AuthType type) const;
    bool needsDeviceRegistration(AuthType type) const;
    bool needsImmediateChecks(AuthType type) const;

    // Dependencies
    MainWindow *m_mainWindow;
    SupabaseClient *m_supabaseClient;

    // Pipeline state
    UserData m_currentUserData;
    AuthType m_currentAuthType;
    QString m_currentTrackingId;
    QTimer *m_backgroundTimer;
    // TIMER CLEANUP: Removed m_checksTimer and m_runtimeTimer (disabled timers)

    // Monitoring control
    bool m_timersPaused;
};

#endif // POSTAUTHMANAGER_H
