#include "internetchecker.h"
#include <QNetworkRequest>
#include <QUrl>

InternetChecker::InternetChecker(QObject *parent)
    : QObject(parent)
    , m_networkManager(new QNetworkAccessManager(this))
    , m_currentReply(nullptr)
    , m_timeoutTimer(new QTimer(this))
{
    // Setup timeout timer
    m_timeoutTimer->setSingleShot(true);
    m_timeoutTimer->setInterval(INTERNET_CHECK_TIMEOUT);
    connect(m_timeoutTimer, &QTimer::timeout, this, &InternetChecker::onInternetCheckTimeout);
}

void InternetChecker::checkInternetConnection()
{
    // Cancel any existing check
    if (m_currentReply) {
        m_currentReply->abort();
        m_currentReply->deleteLater();
        m_currentReply = nullptr;
    }
    
    // Stop any running timeout timer
    m_timeoutTimer->stop();
    
    // Create request to Google (same as 1old pattern)
    QNetworkRequest request(QUrl("https://www.google.com"));
    request.setRawHeader("User-Agent", "autoTrans Internet Check");
    
    // Start the request
    m_currentReply = m_networkManager->get(request);
    connect(m_currentReply, &QNetworkReply::finished, this, &InternetChecker::onInternetCheckFinished);
    
    // Start timeout timer
    m_timeoutTimer->start();
}

bool InternetChecker::hasInternetConnection()
{
    // Static method for synchronous check - simplified version
    QNetworkAccessManager manager;
    QNetworkRequest request(QUrl("https://www.google.com"));
    request.setRawHeader("User-Agent", "autoTrans Internet Check");
    
    QNetworkReply *reply = manager.get(request);
    
    // Wait for response with timeout
    QTimer timer;
    timer.setSingleShot(true);
    timer.setInterval(INTERNET_CHECK_TIMEOUT);
    
    QEventLoop loop;
    QObject::connect(reply, &QNetworkReply::finished, &loop, &QEventLoop::quit);
    QObject::connect(&timer, &QTimer::timeout, &loop, &QEventLoop::quit);
    
    timer.start();
    loop.exec();
    
    bool hasInternet = false;
    if (timer.isActive()) {
        // Reply finished before timeout
        timer.stop();
        hasInternet = (reply->error() == QNetworkReply::NoError);
    }
    
    reply->deleteLater();
    return hasInternet;
}

void InternetChecker::onInternetCheckFinished()
{
    if (!m_currentReply) {
        return;
    }
    
    // Stop timeout timer
    m_timeoutTimer->stop();
    
    bool hasInternet = (m_currentReply->error() == QNetworkReply::NoError);
    
    // Clean up
    m_currentReply->deleteLater();
    m_currentReply = nullptr;
    
    // Emit result
    emit internetCheckCompleted(hasInternet);
}

void InternetChecker::onInternetCheckTimeout()
{
    // Cancel the request
    if (m_currentReply) {
        m_currentReply->abort();
        m_currentReply->deleteLater();
        m_currentReply = nullptr;
    }
    
    // Emit no internet result
    emit internetCheckCompleted(false);
}
