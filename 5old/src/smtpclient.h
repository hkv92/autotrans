#ifndef SMTPCLIENT_H
#define SMTPCLIENT_H

#include <QObject>
#include <QTcpSocket>
#include <QSslSocket>
#include <QString>
#include <QTimer>

class SmtpClient : public QObject
{
    Q_OBJECT

public:
    explicit SmtpClient(QObject *parent = nullptr);
    ~SmtpClient();
    
    // Gmail SMTP configuration (same as 1old)
    void setGmailConfig(const QString &email, const QString &appPassword);
    void setGmailConfigFromServer(const QString &email, const QString &appPassword, const QString &server);
    void loadGmailConfig();
    
    // Send OTP email
    void sendOTPEmail(const QString &toEmail, const QString &toName, const QString &otp);

    // Cancel current SMTP operation immediately
    void cancelOperation();

    // Detach from parent and complete operation independently
    void detachAndComplete();

signals:
    void emailSent(bool success, const QString &message);

private slots:
    void onConnected();
    void onReadyRead();
    void onDisconnected();
    void onError(QAbstractSocket::SocketError error);
    void onSslErrors(const QList<QSslError> &errors);

private:
    QSslSocket *m_socket;
    QTimer *m_timeoutTimer;
    
    // SMTP configuration
    QString m_smtpServer;
    int m_smtpPort;
    QString m_senderEmail;
    QString m_senderPassword;
    
    // Current email data
    QString m_recipientEmail;
    QString m_recipientName;
    QString m_otpCode;
    
    // SMTP state
    enum SmtpState {
        Init,
        HandShake,
        Auth,
        Mail,
        Rcpt,
        Data,
        Body,
        Quit,
        Close
    };
    SmtpState m_state;
    bool m_cancelled;
    bool m_detached;
    
    // Helper methods
    void connectToServer();
    void sendCommand(const QString &command);
    void processResponse(const QString &response);
    QString createEmailContent();
    QString createOTPEmailHTML();
    void nextStep();
    void handleError(const QString &error);
    void cleanup();
};

#endif // SMTPCLIENT_H
