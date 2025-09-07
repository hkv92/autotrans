#ifndef INTERNETCHECKER_H
#define INTERNETCHECKER_H

#include <QObject>
#include <QNetworkAccessManager>
#include <QNetworkReply>
#include <QTimer>

class InternetChecker : public QObject
{
    Q_OBJECT

public:
    explicit InternetChecker(QObject *parent = nullptr);
    
    // Check internet connectivity by ping to Google (like 1old)
    void checkInternetConnection();
    
    // Static method for quick check
    static bool hasInternetConnection();

signals:
    void internetCheckCompleted(bool hasInternet);

private slots:
    void onInternetCheckFinished();
    void onInternetCheckTimeout();

private:
    QNetworkAccessManager *m_networkManager;
    QNetworkReply *m_currentReply;
    QTimer *m_timeoutTimer;
    
    static const int INTERNET_CHECK_TIMEOUT = 3000; // 3 seconds like 1old
};

#endif // INTERNETCHECKER_H
