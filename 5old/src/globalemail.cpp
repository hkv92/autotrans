#include "globalemail.h"
#include "smtpclient.h"

#include "supabaseclient.h"
#include <QMutexLocker>
#include <QPointer>

// Static members initialization
GlobalEmailService* GlobalEmailService::m_instance = nullptr;
QMutex GlobalEmailService::m_mutex;

GlobalEmailService::GlobalEmailService(QObject *parent)
    : QObject(parent)
    , m_smtpEmail("")
    , m_smtpPassword("")
    , m_smtpServer("")
{
    // Load email configuration from database
    loadEmailConfig();
}

GlobalEmailService::~GlobalEmailService()
{
    // CRITICAL: Cancel all operations before destruction
    try {
        cancelAllOperations();
    } catch (...) {
        // Exception during cancelAllOperations in destructor
    }

    // CRITICAL: Clear singleton instance to prevent access after destruction
    {
        QMutexLocker locker(&m_mutex);
        m_instance = nullptr;
    }
    
    cleanup();
}

GlobalEmailService* GlobalEmailService::instance()
{
    // Thread-safe singleton pattern
    if (m_instance == nullptr) {
        QMutexLocker locker(&m_mutex);
        if (m_instance == nullptr) {
            m_instance = new GlobalEmailService();
        }
    }
    return m_instance;
}

bool GlobalEmailService::isInstanceValid()
{
    QMutexLocker locker(&m_mutex);
    return m_instance != nullptr;
}

void GlobalEmailService::sendOTP(const QString &email, const QString &name, const QString &otp)
{
    // Create independent SMTP client for this operation
    SmtpClient* smtpClient = createIndependentSmtpClient();

    if (smtpClient) {
        smtpClient->sendOTPEmail(email, name, otp);
    }
}

SmtpClient* GlobalEmailService::createIndependentSmtpClient()
{
    // Create SMTP client with NO parent (completely independent)
    SmtpClient* smtpClient = new SmtpClient(nullptr);

    // Thread-safe tracking of active clients
    {
        QMutexLocker locker(&m_clientsMutex);
        m_activeClients.insert(smtpClient);
    }
    
    // Configure with loaded email settings
    smtpClient->setGmailConfigFromServer(m_smtpEmail, m_smtpPassword, m_smtpServer);
    
    // CRITICAL FIX: Use QPointer to prevent use-after-free in callback
    QPointer<SmtpClient> safeClientPtr(smtpClient);
    
    // Connect to self-cleanup signal with QUEUED connection for thread safety
    connect(smtpClient, &SmtpClient::emailSent, this, [this, safeClientPtr](bool success, const QString &message) {
        // CRITICAL: Check if client still exists before accessing
        if (!safeClientPtr) {
            return;
        }

        // Remove from tracking
        removeClient(safeClientPtr.data());

        // Safe deletion with Qt's event system - use deleteLater for thread safety
        if (safeClientPtr) {
            safeClientPtr->deleteLater();
        }
    }, Qt::QueuedConnection);  // CRITICAL: Use queued connection to prevent use-after-free

    return smtpClient;
}

void GlobalEmailService::removeClient(SmtpClient* client)
{
    QMutexLocker locker(&m_clientsMutex);
    m_activeClients.remove(client);
}

void GlobalEmailService::cancelAllOperations()
{
    QSet<SmtpClient*> clientsToCancel;

    // Get copy of active clients for thread-safe iteration
    {
        QMutexLocker locker(&m_clientsMutex);
        clientsToCancel = m_activeClients;

        // CRITICAL: Clear tracking IMMEDIATELY to prevent dangling pointers
        // The clients will handle their own cleanup via emailSent signal
        m_activeClients.clear();
    }

    // Cancel all active SMTP operations
    for (SmtpClient* client : clientsToCancel) {
        if (client) {
            // CRITICAL: Disconnect the emailSent signal to prevent callback
            client->disconnect(this);

            // Call detachAndComplete to stop operations (will call deleteLater internally)
            client->detachAndComplete();
        }
    }
}

void GlobalEmailService::loadEmailConfig()
{
    // Create temporary SupabaseClient to load config
    SupabaseClient supabaseClient;

    // Load email server configuration from database
    m_smtpEmail = supabaseClient.getEmailServerConfig("smtp_email", "");
    m_smtpPassword = supabaseClient.getEmailServerConfig("smtp_password", "");
    m_smtpServer = supabaseClient.getEmailServerConfig("smtp_server", "");
}

void GlobalEmailService::cleanup()
{
    // Cancel all operations before cleanup
    cancelAllOperations();
}
