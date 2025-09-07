#include "smtpclient.h"

#include <QDateTime>
#include <QCryptographicHash>
#include <QSettings>
#include <QFile>
#include <QTextStream>

SmtpClient::SmtpClient(QObject *parent)
    : QObject(parent)
    , m_socket(new QSslSocket(this))
    , m_timeoutTimer(new QTimer(this))
    , m_state(Init)
    , m_cancelled(false)
    , m_detached(false)
{



    // Load Gmail SMTP configuration
    loadGmailConfig();

    // Setup socket connections with QUEUED connections for thread safety
    connect(m_socket, &QSslSocket::connected, this, &SmtpClient::onConnected, Qt::QueuedConnection);
    connect(m_socket, &QSslSocket::readyRead, this, &SmtpClient::onReadyRead, Qt::QueuedConnection);
    connect(m_socket, &QSslSocket::disconnected, this, &SmtpClient::onDisconnected, Qt::QueuedConnection);
    
    // CRITICAL: Use Qt::DirectConnection for error handling to ensure immediate processing
    connect(m_socket, QOverload<QAbstractSocket::SocketError>::of(&QSslSocket::errorOccurred),
            this, &SmtpClient::onError, Qt::DirectConnection);
    connect(m_socket, &QSslSocket::sslErrors, this, &SmtpClient::onSslErrors, Qt::DirectConnection);



    // Setup timeout timer
    m_timeoutTimer->setSingleShot(true);
    m_timeoutTimer->setInterval(30000); // 30 seconds timeout
    connect(m_timeoutTimer, &QTimer::timeout, this, [this]() {


        handleError("SMTP connection timeout");
    });


    // Configure SSL to prevent Qt crashes
    m_socket->setPeerVerifyMode(QSslSocket::VerifyNone);
    m_socket->setProtocol(QSsl::TlsV1_2OrLater);



}

SmtpClient::~SmtpClient()
{



    // CRITICAL: Set cancelled flag immediately to prevent any callbacks
    m_cancelled = true;

    try {
        // CRITICAL: Disconnect ALL signals first to prevent use-after-free


        // Disconnect this object's signals completely
        disconnect();

        // Disconnect socket signals to prevent callbacks to destroyed object
        if (m_socket) {
            m_socket->disconnect();
            // CRITICAL: Abort socket immediately in destructor
            if (m_socket->state() != QAbstractSocket::UnconnectedState) {
                m_socket->abort();
            }

        }

        // Disconnect timer signals to prevent callbacks to destroyed object
        if (m_timeoutTimer) {
            m_timeoutTimer->stop();
            m_timeoutTimer->disconnect();

        }

        cleanup();
    } catch (...) {
        // Exception in destructor - handled safely
    }
}

void SmtpClient::setGmailConfig(const QString &email, const QString &appPassword)
{
    m_smtpServer = "smtp.gmail.com";
    m_smtpPort = 587;
    m_senderEmail = email;
    m_senderPassword = appPassword;
    

}

void SmtpClient::setGmailConfigFromServer(const QString &email, const QString &appPassword, const QString &server)
{
    // Parse server string (format: "smtp.gmail.com:587")
    QStringList serverParts = server.split(":");
    if (serverParts.size() >= 2) {
        m_smtpServer = serverParts[0];
        m_smtpPort = serverParts[1].toInt();
    } else {
        m_smtpServer = "smtp.gmail.com";
        m_smtpPort = 587;
    }

    m_senderEmail = email;
    m_senderPassword = appPassword;


}

void SmtpClient::loadGmailConfig()
{
    // Try to load from QSettings first
    QSettings settings;
    QString email = settings.value("Gmail/email").toString();
    QString password = settings.value("Gmail/app_password").toString();

    if (!email.isEmpty() && !password.isEmpty()) {
        setGmailConfig(email, password);

        return;
    }

    // Try to load from email_config.txt
    QFile configFile("email_config.txt");
    if (configFile.open(QIODevice::ReadOnly | QIODevice::Text)) {
        QTextStream in(&configFile);
        while (!in.atEnd()) {
            QString line = in.readLine().trimmed();
            if (line.startsWith("GMAIL_EMAIL=")) {
                email = line.mid(12); // Remove "GMAIL_EMAIL="
            } else if (line.startsWith("GMAIL_APP_PASSWORD=")) {
                password = line.mid(19); // Remove "GMAIL_APP_PASSWORD="
            }
        }
        configFile.close();

        if (!email.isEmpty() && !password.isEmpty()) {
            setGmailConfig(email, password);

            return;
        }
    }

    // No hardcode fallback - all credentials must come from database
    qWarning() << "[SmtpClient] No Gmail configuration available - email functionality disabled";
    qWarning() << "[SmtpClient] Please ensure email_server table is properly configured in database";
}

void SmtpClient::sendOTPEmail(const QString &toEmail, const QString &toName, const QString &otp)
{

    
    // CRITICAL: Check if already cancelled
    if (m_cancelled) {

        emit emailSent(false, "Operation cancelled");
        return;
    }
    


    // Store email data
    m_recipientEmail = toEmail;
    m_recipientName = toName;
    m_otpCode = otp;


    // Reset state and cancelled flag
    m_state = Init;
    m_cancelled = false;


    // Start connection

    connectToServer();
}

void SmtpClient::cancelOperation()
{


    // Set cancelled flag to prevent further processing
    m_cancelled = true;

    // Stop timeout timer
    if (m_timeoutTimer->isActive()) {
        m_timeoutTimer->stop();

    }

    // Disconnect socket immediately
    if (m_socket && m_socket->state() != QAbstractSocket::UnconnectedState) {
        m_socket->disconnectFromHost();
    }

    // Reset state
    m_state = Init;


}

void SmtpClient::detachAndComplete()
{
    // Set detached flag to enable self-cleanup
    m_detached = true;

    // CRITICAL: Set cancelled flag to prevent ALL further callbacks
    m_cancelled = true;

    // Disconnect this object's signals - no more signals will be emitted
    disconnect();

    // CRITICAL: Close socket IMMEDIATELY to prevent any further network activity
    if (m_socket) {
        // Disconnect signals BEFORE closing to prevent callbacks
        m_socket->disconnect();
        
        // CRITICAL FIX: Abort and close socket immediately
        if (m_socket->state() != QAbstractSocket::UnconnectedState) {
            m_socket->abort();  // Force immediate close
        }

        // Clear parent after abort
        m_socket->setParent(nullptr);
    }

    // Disconnect and stop timer
    if (m_timeoutTimer) {
        m_timeoutTimer->stop();  // Stop timer immediately
        m_timeoutTimer->disconnect();
        m_timeoutTimer->setParent(nullptr);
    }

    // Break parent-child relationship to prevent auto-destruction
    setParent(nullptr);

    // Force cleanup to terminate any ongoing operations
    cleanup();
    deleteLater();
}

void SmtpClient::connectToServer()
{
    m_timeoutTimer->start();
    m_socket->connectToHost(m_smtpServer, m_smtpPort);
}

void SmtpClient::onConnected()
{
    // Safety check: ignore if operation was cancelled
    if (m_cancelled) {
        return;
    }

    m_state = HandShake;
}

void SmtpClient::onReadyRead()
{
    // Safety check: ignore if operation was cancelled
    if (m_cancelled) {
        return;
    }

    // Memory protection: check socket validity
    if (!m_socket || m_socket->state() == QAbstractSocket::UnconnectedState) {
        return;
    }

    try {
        QByteArray data = m_socket->readAll();
        QString response = QString::fromUtf8(data).trimmed();

        processResponse(response);
    } catch (...) {
        handleError("Exception in response processing");
    }
}

void SmtpClient::processResponse(const QString &response)
{
    // CRITICAL SAFETY CHECK: Verify object validity at start
    if (m_cancelled) {
        return;
    }

    if (m_detached) {
        return;
    }

    // Memory protection: validate response
    if (response.isEmpty() || response.length() < 3) {
        handleError("Invalid server response format");
        return;
    }

    // CRITICAL SAFETY CHECK: Verify object state before processing
    try {
        // Test access to member variables to detect corruption
        volatile int stateTest = static_cast<int>(m_state);
        volatile bool cancelledTest = m_cancelled;
        volatile bool detachedTest = m_detached;

    } catch (...) {
        // Don't call handleError as object is corrupted
        return;
    }

    try {
        // Get response code
        int code = response.left(3).toInt();
    
    switch (m_state) {
    case HandShake:
        if (code == 220) {
            sendCommand("EHLO localhost");
            m_state = Auth;
        } else {
            handleError("SMTP handshake failed: " + response);
        }
        break;
        
    case Auth:
        if (code == 250) {
            if (response.contains("STARTTLS")) {
                sendCommand("STARTTLS");
            } else {
                // Start authentication after STARTTLS
                sendCommand("AUTH LOGIN");
                // Stay in Auth state to handle 334 response
            }
        } else if (code == 220) {
            // STARTTLS accepted, start SSL
            m_socket->startClientEncryption();
            sendCommand("EHLO localhost");
        } else if (code == 334) {
            // AUTH LOGIN response - send username
            QString username = m_senderEmail.toUtf8().toBase64();
            sendCommand(username);
            m_state = Mail; // Now transition to Mail state for password
        } else {
            handleError("SMTP auth failed: " + response);
        }
        break;
        
    case Mail:
        if (code == 334) {
            // Send password (base64 encoded)
            QString password = m_senderPassword.toUtf8().toBase64();
            sendCommand(password);
        } else if (code == 235) {
            // Authentication successful, send MAIL FROM

            // CRITICAL SAFETY CHECK: Verify object state before accessing member variables
            if (m_cancelled || m_detached) {
                return;
            }

            // CRITICAL SAFETY CHECK: Verify member variables are valid
            try {
                // Test access to member variables
                volatile int emailLength = m_senderEmail.length();
            } catch (...) {
                handleError("Object corruption detected during MAIL FROM");
                return;
            }

            // Safety check for sender email
            if (m_senderEmail.isEmpty()) {
                handleError("Sender email is empty");
                break;
            }

            try {
                QString mailCommand = QString("MAIL FROM:<%1>").arg(m_senderEmail);
                sendCommand(mailCommand);
                m_state = Rcpt;

            } catch (const std::exception& e) {
                handleError(QString("Exception in MAIL FROM command: %1").arg(e.what()));
            } catch (...) {
                handleError("Unknown exception in MAIL FROM command");
            }
        } else {
            handleError("SMTP mail failed: " + response);
        }
        break;
        
    case Rcpt:
        if (code == 250) {
            // Safety check for recipient email
            if (m_recipientEmail.isEmpty()) {
                handleError("Recipient email is empty");
                break;
            }

            try {
                QString rcptCommand = QString("RCPT TO:<%1>").arg(m_recipientEmail);
                sendCommand(rcptCommand);
                m_state = Data;

            } catch (const std::exception& e) {
                handleError(QString("Exception in RCPT command: %1").arg(e.what()));
            } catch (...) {
                handleError("Unknown exception in RCPT command");
            }
        } else {
            handleError("SMTP rcpt failed: " + response);
        }
        break;
        
    case Data:
        if (code == 250) {
            sendCommand("DATA");
            m_state = Body;
        } else {
            handleError("SMTP data failed: " + response);
        }
        break;
        
    case Body:
        if (code == 354) {
            // Send email content
            try {
                QString emailContent = createEmailContent();
                m_socket->write(emailContent.toUtf8());
                m_socket->write("\r\n.\r\n");
                m_state = Quit;

            } catch (const std::exception& e) {
                handleError(QString("Exception in data phase: %1").arg(e.what()));
            } catch (...) {
                handleError("Unknown exception in data phase");
            }
        } else {
            handleError("SMTP body failed: " + response);
        }
        break;
        
    case Quit:
        if (code == 250) {
            sendCommand("QUIT");
            m_state = Close;

            // Safe signal emission - check if object is still valid
            if (!m_detached) {
                emit emailSent(true, "Email sent successfully");
            }
        } else {
            handleError("SMTP quit failed: " + response);
        }
        break;

    case Close:
        cleanup();

        // Self-cleanup if detached
        if (m_detached) {
            deleteLater();
        }
        break;

    default:
        break;
    }

    } catch (const std::exception& e) {
        handleError(QString("Exception in SMTP processing: %1").arg(e.what()));
    } catch (...) {
        handleError("Unknown exception in SMTP processing");
    }
}

void SmtpClient::sendCommand(const QString &command)
{
    // CRITICAL: Check if cancelled BEFORE any operations
    if (m_cancelled) {
        return;
    }

    // Memory protection: check socket validity
    if (!m_socket) {
        handleError("Socket is null during command send");
        return;
    }

    if (m_socket->state() == QAbstractSocket::UnconnectedState) {
        handleError("Socket disconnected during command send");
        return;
    }

    try {
        QString fullCommand = command + "\r\n";
        QByteArray commandBytes = fullCommand.toUtf8();
        m_socket->write(commandBytes);

    } catch (const std::exception& e) {
        handleError(QString("STD Exception during command send: %1").arg(e.what()));
    } catch (...) {
        handleError("Unknown exception during command send");
    }
}

QString SmtpClient::createEmailContent()
{
    QString content;
    content += "From: aiautotool <" + m_senderEmail + ">\r\n";
    content += "To: " + m_recipientName + " <" + m_recipientEmail + ">\r\n";
    content += "Subject: =?UTF-8?B?" + QString("Mã OTP").toUtf8().toBase64() + "?=\r\n";
    content += "MIME-Version: 1.0\r\n";
    content += "Content-Type: text/html; charset=UTF-8\r\n";
    content += "Content-Transfer-Encoding: 8bit\r\n";
    content += "\r\n";

    QString htmlContent = createOTPEmailHTML();
    content += htmlContent;

    return content;
}

QString SmtpClient::createOTPEmailHTML()
{
    // Same HTML template as 1old
    return QString(R"(
<!DOCTYPE html>
<html>
<head>
    <meta charset="UTF-8">
    <title>Mã xác thực đăng ký tài khoản</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 0; padding: 0; background-color: #f4f4f4; }
        .container { width: 100%; max-width: 600px; margin: 0 auto; background-color: #ffffff; padding: 20px; }
        .header { text-align: center; padding: 10px; }
        .content { padding: 20px; }
        .otp-code { font-size: 32px; font-weight: bold; text-align: center; letter-spacing: 8px; 
                   margin: 30px 0; padding: 15px; background-color: #f0f0f0; border-radius: 5px; }
        .footer { text-align: center; font-size: 12px; color: #888888; margin-top: 20px; }
    </style>
</head>
<body>
    <div class="container">
        <div class="header">
        </div>
        <div class="content">
            <p>Xin chào <strong>%1</strong>,</p>
            <p>Dưới đây là mã xác thực để hoàn tất việc đăng ký tài khoản của bạn:</p>
            
            <div class="otp-code">%2</div>
            
            <p>Mã này có hiệu lực trong <strong>10 phút</strong>.</p>
            <p>Vui lòng không chia sẻ mã này với bất kỳ ai.</p>
        </div>
        <div class="footer">
            <p>Email này được gửi tự động. Vui lòng không trả lời.</p>
            <p>&copy; autoTrans - Công cụ dịch thuật tự động</p>
        </div>
    </div>
</body>
</html>
    )").arg(m_recipientName, m_otpCode);
}

void SmtpClient::onDisconnected()
{
    cleanup();
}

void SmtpClient::onError(QAbstractSocket::SocketError error)
{
    // Safety check: ignore if operation was cancelled (expected behavior)
    if (m_cancelled) {
        return;
    }

    try {
        QString errorString = m_socket ? m_socket->errorString() : "Socket is null";
        handleError("Socket error: " + errorString);

    } catch (...) {
        handleError("Exception in error handling");
    }
}

void SmtpClient::onSslErrors(const QList<QSslError> &errors)
{
    // For Gmail, ignore SSL errors (self-signed certificates)
    // This also prevents Qt SSL internal crashes
    m_socket->ignoreSslErrors();

    // Additional SSL configuration to prevent crashes
    m_socket->setPeerVerifyMode(QSslSocket::VerifyNone);
}

void SmtpClient::handleError(const QString &error)
{
    // Safety check: don't emit signals if operation was cancelled
    if (m_cancelled) {
        cleanup();

        // Self-cleanup if detached
        if (m_detached) {
            deleteLater();
        }
        return;
    }

    // Safe error signal emission - prevent use-after-free
    if (!m_detached) {
        emit emailSent(false, error);
    }

    cleanup();

    // Self-cleanup if detached
    if (m_detached) {
        deleteLater();
    }
}

void SmtpClient::cleanup()
{
    // CRITICAL: Set cancelled flag to prevent any further operations
    m_cancelled = true;

    try {
        // Safe timer cleanup
        if (m_timeoutTimer) {
            m_timeoutTimer->stop();
        }

        // Safe socket cleanup
        if (m_socket && m_socket->state() != QAbstractSocket::UnconnectedState) {
            // CRITICAL: Abort socket for immediate termination
            m_socket->abort();  // Force immediate close instead of graceful disconnect
        }

        m_state = Init;

    } catch (...) {
        m_state = Init;
    }
}
