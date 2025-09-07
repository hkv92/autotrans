#ifndef GLOBALEMAIL_H
#define GLOBALEMAIL_H

#include <QObject>
#include <QMutex>
#include <QSet>

class SmtpClient;

class GlobalEmailService : public QObject
{
    Q_OBJECT

public:
    // Singleton pattern
    static GlobalEmailService* instance();
    
    // Check if instance is valid (not destroyed)
    static bool isInstanceValid();
    
    // Send OTP email independently of UI
    void sendOTP(const QString &email, const QString &name, const QString &otp);
    
    // Cancel all active SMTP operations
    void cancelAllOperations();
    
    // Cleanup method for app shutdown
    void cleanup();

private:
    explicit GlobalEmailService(QObject *parent = nullptr);
    ~GlobalEmailService();
    
    // Singleton instance
    static GlobalEmailService* m_instance;
    static QMutex m_mutex;
    
    // Track active SMTP clients
    QSet<SmtpClient*> m_activeClients;
    QMutex m_clientsMutex;
    
    // Create independent SMTP client
    SmtpClient* createIndependentSmtpClient();
    
    // Remove client from tracking
    void removeClient(SmtpClient* client);
    
    // Email configuration
    void loadEmailConfig();
    QString m_smtpEmail;
    QString m_smtpPassword;
    QString m_smtpServer;
    
    // Prevent copy
    GlobalEmailService(const GlobalEmailService&) = delete;
    GlobalEmailService& operator=(const GlobalEmailService&) = delete;
};

#endif // GLOBALEMAIL_H
