#include "postauthmanager.h"
#include "mainwindow.h"
#include "supabaseclient.h"

PostAuthManager::PostAuthManager(MainWindow *mainWindow, SupabaseClient *supabaseClient, QObject *parent)
    : QObject(parent)
    , m_mainWindow(mainWindow)
    , m_supabaseClient(supabaseClient)
    , m_backgroundTimer(new QTimer(this))
    , m_timersPaused(false)
{
    // Setup background timer for device operations
    m_backgroundTimer->setSingleShot(true);

    // Connect timer signal
    connect(m_backgroundTimer, &QTimer::timeout, this, &PostAuthManager::executeBackgroundOperations);

    // TIMER CLEANUP: Removed m_checksTimer and m_runtimeTimer (disabled functions)
    // These timers were disabled and only contained REMOVED comments


}

void PostAuthManager::handleAuthSuccess(const UserData &userData, AuthType authType)
{
    // Generate unique tracking ID for this registration flow
    QString trackingId = QString("DEVICE-TRACK-%1").arg(QDateTime::currentMSecsSinceEpoch());
    m_currentTrackingId = trackingId;



    // Store current operation context
    m_currentUserData = userData;
    m_currentAuthType = authType;

    // PHASE 1: Immediate operations (0ms) - User sees results instantly

    saveUserData(userData);
    updateMainWindowUI();

    // Update user's last app version for ALL auth types (LOGIN, REGISTER, AUTO_LOGIN, etc.)
    if (userData.id > 0) {
        m_supabaseClient->updateUserLastVersion(userData.id);
    }

    // PHASE 2: Background pipeline - Non-blocking operations
    startBackgroundPipeline(authType);
}

void PostAuthManager::saveUserData(const UserData &userData)
{

    
    // Save auth token to persistent storage
    m_supabaseClient->saveAuthToken(userData);
    
    // Save device session info for persistent login
    QJsonObject deviceInfo = m_supabaseClient->getDeviceInfo();
    QString deviceFingerprint = deviceInfo["hardware_fingerprint"].toString();
    QString currentIP = m_supabaseClient->getCurrentIP();

    m_supabaseClient->saveDeviceSessionInfo(userData.id, deviceFingerprint, currentIP);
    

}

void PostAuthManager::updateMainWindowUI()
{
    // CRITICAL: Set login state for auto-login (both normal and Google registration)
    m_mainWindow->setLoggedIn(true);
    // Update user interface (icon ☰ → 👤)
    m_mainWindow->updateUserInterface();
}

void PostAuthManager::startBackgroundPipeline(AuthType authType)
{
    // Schedule background operations with delays to avoid blocking UI
    m_backgroundTimer->start(500);   // Device operations after 500ms

    // TIMER CLEANUP: Removed m_checksTimer and m_runtimeTimer starts
    // Version/trial checks and runtime timer now handled by MainWindow unified timer
}

void PostAuthManager::executeBackgroundOperations()
{
    handleDeviceOperations(m_currentAuthType);
}

// TIMER CLEANUP: Removed executeVersionAndTrialChecks() and executeRuntimeTimerStart()
// These methods only contained REMOVED comments and no actual functionality

void PostAuthManager::pauseAllTimers()
{


    m_timersPaused = true;

    // Stop background timer
    if (m_backgroundTimer && m_backgroundTimer->isActive()) {
        m_backgroundTimer->stop();

    }

    // TIMER CLEANUP: Removed m_checksTimer and m_runtimeTimer stops (timers removed)


}

void PostAuthManager::resumeAllTimers()
{
    m_timersPaused = false;
    // Note: We don't restart timers here because they are single-shot timers
    // that were designed to run once after auth. The monitoring will be
    // handled by SupabaseClient's resumeAllMonitoring()
}

void PostAuthManager::handleDeviceOperations(AuthType authType)
{
    // Check if timers are paused for payment
    if (m_timersPaused) {
        return;
    }

    QJsonObject deviceInfo = m_supabaseClient->getDeviceInfo();
    QString hardwareFingerprint = deviceInfo["hardware_fingerprint"].toString();

    bool needsRegistration = needsDeviceRegistration(authType);

    if (needsRegistration) {
        // Register or update device for new registrations
        m_supabaseClient->registerDevice(m_currentUserData.id, deviceInfo, m_currentTrackingId);

        // CRITICAL: Also update active_user_id for registrations (both REGISTER and GOOGLE_REGISTER)
        m_supabaseClient->updateActiveUserOnDevice(m_currentUserData.id);
    } else {
        // Check if this is Google registration (device already handled synchronously)
        if (authType == GOOGLE_REGISTER) {
            m_supabaseClient->updateActiveUserOnDevice(m_currentUserData.id);
        } else {
            // Update existing device for logins
            m_supabaseClient->updateDeviceForExistingUser(m_currentUserData.id, deviceInfo);
            m_supabaseClient->updateActiveUserOnDevice(m_currentUserData.id);
        }
    }
}

QString PostAuthManager::authTypeToString(AuthType type) const
{
    switch (type) {
        case LOGIN: return "LOGIN";
        case REGISTER: return "REGISTER";
        case GOOGLE_LOGIN: return "GOOGLE_LOGIN";
        case GOOGLE_REGISTER: return "GOOGLE_REGISTER";
        case AUTO_LOGIN: return "AUTO_LOGIN";
        default: return "UNKNOWN";
    }
}

bool PostAuthManager::needsDeviceRegistration(AuthType type) const
{
    // UPDATED: Only Normal registration needs device registration here
    // Google registration now handles device creation synchronously in SupabaseClient
    bool needs = (type == REGISTER); // REMOVED: GOOGLE_REGISTER
    return needs;
}

bool PostAuthManager::needsImmediateChecks(AuthType type) const
{
    // All auth types except auto-login need immediate checks
    return (type != AUTO_LOGIN);
}

void PostAuthManager::gracefulCleanup()
{
    // Stop background timer immediately
    if (m_backgroundTimer && m_backgroundTimer->isActive()) {
        m_backgroundTimer->stop();
    }

    // TIMER CLEANUP: Removed m_checksTimer and m_runtimeTimer stops (timers removed)

    // Stop SupabaseClient account check timer
    if (m_supabaseClient) {
        m_supabaseClient->stopAccountCheckTimer();
    }
}
