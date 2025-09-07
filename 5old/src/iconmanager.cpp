#include "iconmanager.h"

IconManager::IconManager(QPushButton *userButton, QObject *parent)
    : QObject(parent)
    , m_userButton(userButton)
    , m_isShowingLoginIcon(false)
{
    if (!m_userButton) {
        // User button is null
    }

    // Connect to theme changes to update icons automatically
    connect(ThemeManager::instance(), &ThemeManager::themeChanged, this, &IconManager::onThemeChanged);
}

void IconManager::setLoginIcon(const UserData &userData)
{
    updateIcon(true, userData);
}

void IconManager::setLogoutIcon()
{
    updateIcon(false);
}

void IconManager::forceUpdate(bool isLoggedIn, const UserData &userData)
{
    if (isLoggedIn) {
        setLoginIcon(userData);
    } else {
        setLogoutIcon();
    }
}

bool IconManager::isShowingLoginIcon() const
{
    return m_isShowingLoginIcon;
}

void IconManager::updateIcon(bool showLoginIcon, const UserData &userData)
{
    if (!m_userButton) {
        return;
    }

    if (showLoginIcon) {
        // Set user icon from Qt resource (logged in state)
        QString iconPath = ":/icon/user.png";
        QIcon userIcon(iconPath);

        m_userButton->setIcon(userIcon);
        m_userButton->setIconSize(QSize(12, 12));
        m_userButton->setText(""); // Remove emoji text
        m_userButton->setToolTip("Thông tin tài khoản");

        // Store user data
        m_currentUserData = userData;
        m_isShowingLoginIcon = true;

    } else {
        // Set login icon based on current theme (logged out state)
        bool isDarkMode = ThemeManager::instance()->isDarkMode();
        QString iconPath = isDarkMode ? ":/icon/login-dark.png" : ":/icon/login-light.png";
        QIcon loginIcon(iconPath);

        m_userButton->setIcon(loginIcon);
        m_userButton->setIconSize(QSize(12, 12));
        m_userButton->setText(""); // Remove emoji text
        m_userButton->setToolTip("Đăng nhập / Đăng ký");

        // Clear user data
        m_currentUserData = UserData();
        m_isShowingLoginIcon = false;
    }
}

void IconManager::onThemeChanged()
{
    // Update icon when theme changes, but only if currently showing login icon (logged out state)
    if (!m_isShowingLoginIcon) {
        // Re-apply logout icon with new theme
        updateIcon(false);
    }
    // Note: User icon doesn't change with theme, so no update needed for logged in state
}
