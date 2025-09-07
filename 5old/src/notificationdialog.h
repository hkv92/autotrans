#ifndef NOTIFICATIONDIALOG_H
#define NOTIFICATIONDIALOG_H

#include <QDialog>
#include <QLabel>
#include <QPushButton>
#include <QVBoxLayout>
#include <QHBoxLayout>
#include <QPixmap>
#include <QIcon>
#include <QTimer>

class NotificationDialog : public QDialog
{
    Q_OBJECT

public:
    enum NotificationType {
        TrialExpired,
        VersionUpdate
    };

    explicit NotificationDialog(QWidget *parent = nullptr);
    ~NotificationDialog();

    // Setup methods for different notification types
    void setupTrialExpiredNotification();
    void setupVersionUpdateNotification(const QString &currentVersion, const QString &newVersion, bool hasUpdateLink = true);
    void setupNewDeviceLogoutNotification(); // Setup new device logout notification
    void setupAccountBlockedNotification(); // PRIORITY #1 - Setup account blocked notification


signals:
    void upgradeRequested();
    void downloadRequested();
    void remindLaterRequested();
    void showPaymentFormRequested();  // Signal để mở payment form

private slots:
    void onUpgradeClicked();
    void onDownloadClicked();
    void onRemindLaterClicked();
    void onCloseClicked();

private:
    void setupUI();
    void setupConnections();
    void applyTheme();
    
    // UI components
    QVBoxLayout *m_mainLayout;
    QHBoxLayout *m_iconLayout;
    QHBoxLayout *m_buttonLayout;
    
    QLabel *m_iconLabel;
    QLabel *m_titleLabel;
    QLabel *m_messageLabel;
    
    QPushButton *m_upgradeButton;
    QPushButton *m_downloadButton;
    QPushButton *m_remindLaterButton;
    QPushButton *m_closeButton;
    
    // State
    NotificationType m_notificationType;
    QString m_currentVersion;
    QString m_newVersion;
};

#endif // NOTIFICATIONDIALOG_H
