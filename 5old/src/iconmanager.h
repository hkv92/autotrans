#ifndef ICONMANAGER_H
#define ICONMANAGER_H

#include <QObject>
#include <QDebug>
#include <QPushButton>
#include "userdata.h"
#include "thememanager.h"

/**
 * @brief IconManager - Quản lý icon user button độc lập
 * 
 * Single responsibility: Chỉ quản lý việc chuyển đổi icon user button
 * Independent: Không phụ thuộc vào PostAuthManager hay signal connections
 * Direct triggers: Explicit calls cho mọi login/logout scenarios
 * Immediate updates: No delays hoặc async dependencies
 */
class IconManager : public QObject
{
    Q_OBJECT

public:
    explicit IconManager(QPushButton *userButton, QObject *parent = nullptr);

    /**
     * @brief Set icon to logged in state (👤)
     * @param userData User data for tooltip
     */
    void setLoginIcon(const UserData &userData);

    /**
     * @brief Set icon to logged out state (☰)
     */
    void setLogoutIcon();

private slots:
    /**
     * @brief Update icons when theme changes
     */
    void onThemeChanged();

    /**
     * @brief Force refresh icon state based on current login status
     * @param isLoggedIn Current login state
     * @param userData User data if logged in
     */
    void forceUpdate(bool isLoggedIn, const UserData &userData = UserData());

    /**
     * @brief Get current icon state
     * @return true if showing login icon (👤), false if showing logout icon (☰)
     */
    bool isShowingLoginIcon() const;

private:
    QPushButton *m_userButton;
    bool m_isShowingLoginIcon;
    UserData m_currentUserData;

    /**
     * @brief Internal method to update icon and tooltip
     * @param showLoginIcon true for 👤, false for ☰
     * @param userData User data for tooltip (only used if showLoginIcon is true)
     */
    void updateIcon(bool showLoginIcon, const UserData &userData = UserData());
};

#endif // ICONMANAGER_H
