#include "thememanager.h"
#include <QApplication>
#include <QSettings>
#include <QPalette>
#include <QWidget>
#include <QComboBox>
#include <QSpinBox>
#include <QLineEdit>
#include <QKeySequenceEdit>
#include <QPushButton>
#include <QTextEdit>
#include <QCheckBox>
#include <QFont>
#include <QMainWindow>
#include <QDialog>

ThemeManager* ThemeManager::m_instance = nullptr;

ThemeManager* ThemeManager::instance()
{
    if (!m_instance) {
        m_instance = new ThemeManager();
    }
    return m_instance;
}

ThemeManager::ThemeManager(QObject *parent)
    : QObject(parent)
    , m_currentTheme(Auto)
    , m_isDarkMode(false)
    , m_fontFamily("Segoe UI")
    , m_fontWeight("400")
    , m_fontSize(12)
{

}

void ThemeManager::applyTheme(Theme theme)
{


    m_currentTheme = theme;
    updateThemeState();

    QString css;
    if (m_isDarkMode) {
        css = generateDarkThemeCSS();
    } else {
        css = generateLightThemeCSS();
    }

    // DISABLE global CSS to avoid conflicts - each component styles itself
    // if (QApplication *app = qobject_cast<QApplication*>(QApplication::instance())) {
    //     app->setStyleSheet(css);
    // }

    // Apply native palette for form controls (1old style)
    if (QApplication *app = qobject_cast<QApplication*>(QApplication::instance())) {
        QPalette nativePalette = getNativePalette();
        app->setPalette(nativePalette);

    }

    emit themeChanged(theme);

}

void ThemeManager::applyTheme(const QString &themeName)
{
    if (themeName == "auto") {
        applyTheme(Auto);
    } else if (themeName == "light") {
        applyTheme(Light);
    } else if (themeName == "dark") {
        applyTheme(Dark);
    }
}

void ThemeManager::setFont(const QString &fontFamily)
{
    if (m_fontFamily != fontFamily) {
        m_fontFamily = fontFamily;


        // Re-apply current theme with new font
        applyTheme(m_currentTheme);
        emit fontChanged(fontFamily);
    }
}

void ThemeManager::setFontWeight(const QString &fontWeight)
{
    if (m_fontWeight != fontWeight) {
        m_fontWeight = fontWeight;


        // Re-apply current theme with new font weight
        applyTheme(m_currentTheme);
        emit fontWeightChanged(fontWeight);
    }
}

void ThemeManager::setFontSize(int fontSize)
{
    if (m_fontSize != fontSize) {
        m_fontSize = fontSize;


        // Re-apply current theme with new font size
        applyTheme(m_currentTheme);
        emit fontSizeChanged(fontSize);
    }
}

QString ThemeManager::currentThemeString() const
{
    switch (m_currentTheme) {
        case Auto: return "auto";
        case Light: return "light";
        case Dark: return "dark";
        default: return "auto";
    }
}

bool ThemeManager::isSystemDarkMode() const
{
    QSettings settings("HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize",
                      QSettings::NativeFormat);
    bool useLightTheme = settings.value("AppsUseLightTheme", 1).toBool();
    return !useLightTheme;
}

void ThemeManager::updateThemeState()
{
    switch (m_currentTheme) {
        case Auto:
            m_isDarkMode = isSystemDarkMode();
            break;
        case Light:
            m_isDarkMode = false;
            break;
        case Dark:
            m_isDarkMode = true;
            break;
    }


}

QString ThemeManager::getFontCSS() const
{
    QString fontWeight = m_fontWeight;
    if (fontWeight == "default") {
        fontWeight = "normal";
    }

    return QString(
        "* {"
        "    font-family: '%1', sans-serif;"
        "    font-weight: %2;"
        "    font-size: %3px;"
        "}"
        "QLabel#titleLabel {"
        "    font-size: 12px !important;"
        "}"
        "QPushButton#themeDropdownButton, QPushButton#minimizeButton, QPushButton#closeButton, QPushButton#userButton {"
        "    font-size: 12px !important;"
        "}"
    ).arg(m_fontFamily, fontWeight).arg(m_fontSize);
}

QString ThemeManager::getBaseCSSTemplate() const
{
    return
        // Phase 5: Optimized focus removal - efficient selectors
        ".form-control:focus {"
        "    outline: none;"
        "}"
        "QPushButton:focus, QLineEdit:focus, QTextEdit:focus, QComboBox:focus, QKeySequenceEdit:focus {"
        "    outline: none;"
        "}"
        // Note: Removed QCheckBox from focus CSS - Fusion handles checkbox focus properly

        // Main Window - transparent background for translucent window
        "QMainWindow {"
        "    background-color: transparent;"
        "    color: %TEXT_COLOR%;"
        "}"

        // Title Bar
        "QLabel#titleLabel {"
        "    color: %TEXT_COLOR%;"
        "}"
        "QPushButton#themeDropdownButton, QPushButton#minimizeButton {"
        "    background-color: transparent;"
        "    border: none;"
        "    color: %TEXT_COLOR%;"
        "    font-size: 12px;"
        "    width: 40px;"
        "    height: 32px;"
        "}"
        "QPushButton#themeDropdownButton:hover, QPushButton#minimizeButton:hover {"
        "    background-color: %HOVER_COLOR%;"
        "}"
        "QPushButton#closeButton {"
        "    background-color: transparent;"
        "    border: none;"
        "    color: %TEXT_COLOR%;"
        "    font-size: 12px;"
        "    width: 40px;"
        "    height: 32px;"
        "}"
        "QPushButton#closeButton:hover {"
        "    background-color: #e81123;"
        "    color: white;"
        "}"
        "QPushButton#userButton {"
        "    background-color: transparent;"
        "    border: none;"
        "    color: %TEXT_COLOR%;"
        "    font-size: 12px;"
        "    width: 40px;"
        "    height: 32px;"
        "}"
        "QPushButton#userButton:hover {"
        "    background-color: %HOVER_COLOR%;"
        "}"

        // General Widgets
        "QWidget {"
        "    background-color: %BG_COLOR%;"
        "    color: %TEXT_COLOR%;"
        "}"
        "QDialog {"
        "    background-color: %BG_COLOR%;"
        "    color: %TEXT_COLOR%;"
        "}"
        "QLabel {"
        "    color: %TEXT_COLOR%;"
        "    background-color: transparent;"
        "}"

        // Form Controls - FUSION STYLE APPROACH
        // QComboBox, QCheckBox, QLineEdit, QSpinBox, QPushButton, QTextEdit
        // → Use Fusion style with QPalette colors for theme independence
        // → Fusion provides native-like appearance with app theme control
        // → No custom CSS needed for basic form controls

        // Menus
        "QMenu {"
        "    background-color: %BG_COLOR%;"
        "    color: %TEXT_COLOR%;"
        "    border: 1px solid %BORDER_COLOR%;"
        "}"
        "QMenu::item {"
        "    padding: 8px 16px;"
        "}"
        "QMenu::item:selected {"
        "    background-color: %MENU_SELECTED_COLOR%;"
        "}";
}

QString ThemeManager::applyThemeColors(const QString& cssTemplate, bool isDark) const
{
    QString result = cssTemplate;

    if (isDark) {
        // Dark theme colors
        result.replace("%BG_COLOR%", "#1e1e1e");
        result.replace("%TEXT_COLOR%", "#ffffff");
        result.replace("%BORDER_COLOR%", "#404040");
        result.replace("%HOVER_COLOR%", "rgba(255, 255, 255, 0.1)");
        result.replace("%MENU_SELECTED_COLOR%", "#383838");
    } else {
        // Light theme colors
        result.replace("%BG_COLOR%", "#e8e8e8");
        result.replace("%TEXT_COLOR%", "#333333");
        result.replace("%BORDER_COLOR%", "#d0d0d0");
        result.replace("%HOVER_COLOR%", "rgba(0, 0, 0, 0.1)");
        result.replace("%MENU_SELECTED_COLOR%", "#e5e5e5");
    }

    return result;
}

QString ThemeManager::generateLightThemeCSS() const
{
    // Use base template with light theme colors
    QString baseCSS = getFontCSS() + applyThemeColors(getBaseCSSTemplate(), false);

    // Add light theme specific CSS that's not in template
    return baseCSS +

        // Tabs
        "QTabWidget {"
        "    background-color: #e8e8e8;"
        "    color: #333333;"
        "}"
        "QTabWidget::pane {"
        "    background-color: #e8e8e8;"
        "    border: 1px solid #d0d0d0;"
        "}"
        "QTabBar {"
        "    background-color: #e8e8e8;"
        "}"
        "QTabBar::tab {"
        "    background-color: #e0e0e0;"
        "    color: #333333;"
        "    padding: 8px 16px;"              // Tăng padding để text không bị cắt
        "    margin-right: 1px;"
        "}"
        "QTabBar::tab:selected {"
        "    background-color: #0078d4;"
        "    color: #ffffff;"
        "}"
        "QTabBar::tab:hover {"
        "    background-color: #d0d0d0;"
        "}"

        // Note: QWidget, QDialog, QLabel styling moved to base template


        // Note: Form Controls use Fusion style with QPalette
        // Note: Menu styling moved to base template
        "";
}

QString ThemeManager::generateDarkThemeCSS() const
{
    // Use base template with dark theme colors
    QString baseCSS = getFontCSS() + applyThemeColors(getBaseCSSTemplate(), true);

    // Add dark theme specific CSS that's not in template
    return baseCSS +

        // Tabs
        "QTabWidget {"
        "    background-color: #1e1e1e;"
        "    color: #ffffff;"
        "}"
        "QTabWidget::pane {"
        "    background-color: #1e1e1e;"
        "    border: 1px solid #404040;"
        "}"
        "QTabBar {"
        "    background-color: #2d2d2d;"
        "}"
        "QTabBar::tab {"
        "    background-color: #2d2d2d;"
        "    color: #ffffff;"
        "    padding: 8px 16px;"              // Tăng padding để text không bị cắt
        "    margin-right: 1px;"
        "}"
        "QTabBar::tab:selected {"
        "    background-color: #0078d4;"
        "    color: #ffffff;"
        "}"
        "QTabBar::tab:hover {"
        "    background-color: #383838;"
        "}"

        // Note: QWidget, QDialog, QLabel styling moved to base template


        // Note: Form Controls use Fusion style with QPalette
        // Note: Menu styling moved to base template
        "";
}

QString ThemeManager::getMainWindowCSS() const
{
    if (m_isDarkMode) {
        return generateDarkThemeCSS();
    } else {
        return generateLightThemeCSS();
    }
}

QString ThemeManager::getPopupWindowCSS() const
{
    QString baseCSS = getFontCSS();

    if (m_isDarkMode) {
        return baseCSS +
            "QDialog {"
            "    background-color: #1e1e1e;"
            "    color: #ffffff;"
            "    border: 1px solid #3f3f46;"
            "}"
            "QWidget#customTitleBar {"
            "    background-color: #1e1e1e;"  // ← DARKER FOR ACCENT
            "    border: none;"
            "}"

            "QPushButton#pinButton {"
            "    background-color: transparent;"
            "    border: none;"
            "    color: #ffffff;"
            "    font-size: 12px;"
            "}"
            "QPushButton#pinButton:hover {"
            "    background-color: rgba(255, 255, 255, 0.1);"
            "}"
            "QPushButton#closeButton {"
            "    background-color: transparent;"
            "    border: none;"
            "    color: #ffffff;"
            "    font-size: 14px;"
            "    font-weight: bold;"
            "}"
            "QPushButton#closeButton:hover {"
            "    background-color: #e81123;"
            "    color: white;"
            "}"
            "QTextEdit {"
            "    background-color: #1e1e1e;"
            "    border: none;"
            "    padding: 8px;"
            "    color: #ffffff;"
            "    margin: 8px;"
            "    selection-background-color: #264f78;"
            "}";
    } else {
        return baseCSS +
            "QDialog {"
            "    background-color: #e8e8e8;"
            "    color: #333333;"
            "    border: 1px solid #cccccc;"
            "}"
            "QWidget#customTitleBar {"
            "    background-color: #e0e0e0;"  // ← DARKER FOR ACCENT
            "    border: none;"
            "}"

            "QPushButton#pinButton {"
            "    background-color: transparent;"
            "    border: none;"
            "    color: #333333;"
            "    font-size: 12px;"
            "}"
            "QPushButton#pinButton:hover {"
            "    background-color: rgba(0, 0, 0, 0.1);"
            "}"
            "QPushButton#closeButton {"
            "    background-color: transparent;"
            "    border: none;"
            "    color: #333333;"
            "    font-size: 14px;"
            "    font-weight: bold;"
            "}"
            "QPushButton#closeButton:hover {"
            "    background-color: #e81123;"
            "    color: white;"
            "}"
            "QTextEdit {"
            "    background-color: #e8e8e8;"
            "    border: none;"
            "    padding: 8px;"
            "    color: #333333;"
            "    margin: 8px;"
            "    selection-background-color: #0078d4;"
            "}";
    }
}

QString ThemeManager::getDialogCSS() const
{
    QString baseCSS = getFontCSS();

    if (m_isDarkMode) {
        return baseCSS +
            "QDialog {"
            "    background-color: #1e1e1e;"
            "    color: #ffffff;"
            "    border: 1px solid #3f3f46;"
            "    border-radius: 8px;"
            "}"

            "QWidget#titleBarWidget {"
            "    background-color: #1e1e1e;"
            "    border-bottom: 1px solid #3f3f46;"
            "}"
            "QLabel#dialogTitleLabel {"
            "    color: #ffffff;"
            "    font-weight: bold;"
            "    font-size: 11px;"
            "    padding-left: 4px;"
            "}"
            "QPushButton#dialogCloseButton {"
            "    background-color: transparent;"
            "    border: none;"
            "    color: #ffffff;"
            "    font-size: 12px;"
            "    font-weight: bold;"
            "}"
            "QPushButton#dialogCloseButton:hover {"
            "    background-color: #e81123;"
            "    color: white;"
            "}"
            "QWidget#contentWidget {"
            "    background-color: #1e1e1e;"
            "}"

            // AuthDialog specific styling
            "QTabWidget {"
            "    background-color: #1e1e1e;"
            "    border: none;"
            "}"
            "QTabWidget::pane {"
            "    background-color: #1e1e1e;"
            "    border: 1px solid #3f3f46;"
            "    border-top: none;"
            "}"
            "QTabWidget::tab-bar {"
            "    alignment: center;"
            "}"
            "QTabBar::tab {"
            "    background-color: #2d2d2d;"
            "    color: #ffffff;"
            "    padding: 8px 16px;"
            "    margin-right: 2px;"
            "    border: 1px solid #3f3f46;"
            "    border-bottom: none;"
            "}"
            "QTabBar::tab:selected {"
            "    background-color: #1e1e1e;"
            "    border-bottom: 1px solid #1e1e1e;"
            "}"
            "QTabBar::tab:hover {"
            "    background-color: #404040;"
            "}"
            "QLineEdit {"
            "    background-color: #2d2d2d;"
            "    color: #ffffff;"
            "    border: 1px solid #3f3f46;"
            "    border-radius: 4px;"
            "    padding: 8px;"
            "}"

            // OTP inputs styling moved to AuthDialog for better control
            "QPushButton {"
            "    background-color: #0078d4;"
            "    color: #ffffff;"
            "    border: none;"
            "    border-radius: 4px;"
            "    padding: 10px 20px;"
            "    font-weight: bold;"
            "}"
            "QPushButton[flat=\"true\"] {"
            "    font-weight: normal;"
            "    background-color: transparent;"
            "    color: #ffffff;"  // Same as normal text color
            "    padding: 5px 10px;"
            "    text-decoration: none;"  // No underline by default
            "}"
            "QPushButton:hover {"
            "    background-color: #106ebe;"
            "}"
            "QPushButton:pressed {"
            "    background-color: #005a9e;"
            "}"
            "QPushButton:disabled {"
            "    background-color: #404040;"
            "    color: #888888;"
            "}"
            "QPushButton[flat=\"true\"] {"
            "    background-color: transparent;"
            "    color: #ffffff;"  // Same as normal text color
            "    text-decoration: none;"  // No underline by default
            "    border: none;"
            "    padding: 4px;"
            "}"
            "QPushButton[flat=\"true\"]:hover {"
            "    color: #ffffff;"  // Keep same color on hover
            "    text-decoration: underline;"  // Only add underline on hover
            "}";
    } else {
        return baseCSS +
            "QDialog {"
            "    background-color: #e8e8e8;"
            "    color: #333333;"
            "    border: 1px solid #cccccc;"
            "    border-radius: 8px;"
            "}"

            "QWidget#titleBarWidget {"
            "    background-color: #e8e8e8;"
            "    border-bottom: 1px solid #cccccc;"
            "}"
            "QLabel#dialogTitleLabel {"
            "    color: #333333;"
            "    font-weight: bold;"
            "    font-size: 11px;"
            "    padding-left: 4px;"
            "}"
            "QPushButton#dialogCloseButton {"
            "    background-color: transparent;"
            "    border: none;"
            "    color: #333333;"
            "    font-size: 12px;"
            "    font-weight: bold;"
            "}"
            "QPushButton#dialogCloseButton:hover {"
            "    background-color: #e81123;"
            "    color: white;"
            "}"
            "QWidget#contentWidget {"
            "    background-color: #e8e8e8;"
            "}"

            // AuthDialog specific styling
            "QTabWidget {"
            "    background-color: #e8e8e8;"
            "    border: none;"
            "}"
            "QTabWidget::pane {"
            "    background-color: #e8e8e8;"
            "    border: 1px solid #d0d0d0;"
            "    border-top: none;"
            "}"
            "QTabWidget::tab-bar {"
            "    alignment: center;"
            "}"
            "QTabBar::tab {"
            "    background-color: #f0f0f0;"
            "    color: #333333;"
            "    padding: 8px 16px;"
            "    margin-right: 2px;"
            "    border: 1px solid #d0d0d0;"
            "    border-bottom: none;"
            "}"
            "QTabBar::tab:selected {"
            "    background-color: #e8e8e8;"
            "    border-bottom: 1px solid #e8e8e8;"
            "}"
            "QTabBar::tab:hover {"
            "    background-color: #e0e0e0;"
            "}"
            "QLineEdit {"
            "    background-color: #ffffff;"
            "    color: #333333;"
            "    border: 1px solid #d0d0d0;"
            "    border-radius: 4px;"
            "    padding: 8px;"
            "}"

            // OTP inputs styling handled by AuthDialog
            "QPushButton {"
            "    background-color: #0078d4;"
            "    color: #ffffff;"
            "    border: none;"
            "    border-radius: 4px;"
            "    padding: 10px 20px;"
            "    font-weight: bold;"
            "}"
            "QPushButton[flat=\"true\"] {"
            "    font-weight: normal;"
            "    background-color: transparent;"
            "    color: #333333;"  // Same as normal text color
            "    padding: 5px 10px;"
            "    text-decoration: none;"  // No underline by default
            "}"
            "QPushButton:hover {"
            "    background-color: #106ebe;"
            "}"
            "QPushButton:pressed {"
            "    background-color: #005a9e;"
            "}"
            "QPushButton:disabled {"
            "    background-color: #e0e0e0;"
            "    color: #888888;"
            "}"
            "QPushButton[flat=\"true\"] {"
            "    background-color: transparent;"
            "    color: #333333;"  // Same as normal text color
            "    text-decoration: none;"  // No underline by default
            "    border: none;"
            "    padding: 4px;"
            "}"
            "QPushButton[flat=\"true\"]:hover {"
            "    color: #333333;"  // Keep same color on hover
            "    text-decoration: underline;"  // Only add underline on hover
            "}";
    }
}

QString ThemeManager::getMenuCSS() const
{
    if (m_isDarkMode) {
        return "QMenu {"
               "    background-color: #1e1e1e;"
               "    color: #ffffff;"
               "    border: 1px solid #555555;"
               "}"
               "QMenu::item {"
               "    padding: 8px 16px;"
               "}"
               "QMenu::item:selected {"
               "    background-color: #505050;"
               "}";
    } else {
        return "QMenu {"
               "    background-color: #e8e8e8;"
               "    color: #333333;"
               "    border: 1px solid #d0d0d0;"
               "}"
               "QMenu::item {"
               "    padding: 8px 16px;"
               "}"
               "QMenu::item:selected {"
               "    background-color: #e5e5e5;"
               "}";
    }
}

// ================================
// SIMPLE COLOR GETTERS - SINGLE SOURCE OF TRUTH
// ================================

QColor ThemeManager::getBackgroundColor() const
{
    // Một nguồn màu duy nhất cho toàn bộ app - đồng bộ với MainWindow CSS
    return m_isDarkMode ? QColor("#1e1e1e") : QColor("#e8e8e8");  // Dark: #1e1e1e để match MainWindow
}

QColor ThemeManager::getTextColor() const
{
    // Màu text tương ứng với background
    return m_isDarkMode ? QColor("#ffffff") : QColor("#333333");
}

// ================================
// PHASE 3.3: CENTRALIZED DIALOG COLORS
// ================================

QColor ThemeManager::getPrimaryButtonColor() const
{
    // Blue buttons - consistent across all dialogs
    return QColor("#0078d4");
}

QColor ThemeManager::getAccentButtonColor() const
{
    // Orange buttons - for upgrade/payment actions
    return QColor("#ff9800");
}

QColor ThemeManager::getSuccessButtonColor() const
{
    // Green buttons - for success actions
    return QColor("#4caf50");
}

QColor ThemeManager::getDangerButtonColor() const
{
    // Red buttons - for danger/delete actions
    return QColor("#f44336");
}

QColor ThemeManager::getHoverColor() const
{
    // Hover effects - theme dependent
    return m_isDarkMode ? QColor("rgba(255, 255, 255, 0.1)") : QColor("rgba(0, 0, 0, 0.1)");
}

// ================================
// PHASE 4: RESPONSIVE FONT SYSTEM
// ================================

QFont ThemeManager::getSystemFont() const
{
    // Get current app font with user's settings
    QFont font(m_fontFamily, m_fontSize);

    // Apply font weight
    if (m_fontWeight == "bold") {
        font.setWeight(QFont::Bold);
    } else if (m_fontWeight == "normal" || m_fontWeight == "default") {
        font.setWeight(QFont::Normal);
    }

    return font;
}

int ThemeManager::getResponsiveButtonHeight() const
{
    // Calculate button height based on font metrics
    QFont font = getSystemFont();
    QFontMetrics metrics(font);

    // Button height = font height * 1.8 (more conservative, closer to original 34px)
    int fontHeight = metrics.height();
    int buttonHeight = qMax(32, static_cast<int>(fontHeight * 1.8)); // Minimum 32px (closer to original)


    return buttonHeight;
}

int ThemeManager::getResponsiveInputHeight() const
{
    // Calculate input height based on font metrics (smaller than buttons)
    QFont font = getSystemFont();
    QFontMetrics metrics(font);

    // Input height = font height * 1.5 (more compact for inputs)
    int fontHeight = metrics.height();
    int inputHeight = qMax(28, static_cast<int>(fontHeight * 1.5)); // Minimum 28px (smaller than buttons)


    return inputHeight;
}

int ThemeManager::getResponsiveMargin() const
{
    // Calculate margin based on font metrics
    QFont font = getSystemFont();
    QFontMetrics metrics(font);

    // Margin = font height * 0.4 (proportional spacing)
    int fontHeight = metrics.height();
    int margin = qMax(4, static_cast<int>(fontHeight * 0.4)); // Minimum 4px

    return margin;
}

int ThemeManager::getResponsivePadding() const
{
    // Calculate padding based on font metrics
    QFont font = getSystemFont();
    QFontMetrics metrics(font);

    // Padding = font height * 0.5 (comfortable spacing)
    int fontHeight = metrics.height();
    int padding = qMax(6, static_cast<int>(fontHeight * 0.5)); // Minimum 6px

    return padding;
}

int ThemeManager::getResponsiveIconSize() const
{
    // Calculate icon size based on font metrics
    QFont font = getSystemFont();
    QFontMetrics metrics(font);

    // Icon size = font height * 1.2 (slightly larger than text)
    int fontHeight = metrics.height();
    int iconSize = qMax(16, static_cast<int>(fontHeight * 1.2)); // Minimum 16px

    return iconSize;
}

// ================================
// PHASE 5: PERFORMANCE OPTIMIZATION
// ================================

void ThemeManager::batchApplyTheme(const QList<QWidget*>& widgets)
{
    // Batch apply theme to multiple widgets to reduce setStyleSheet calls
    if (widgets.isEmpty()) return;



    // Disable updates during batch operation for better performance
    for (QWidget* widget : widgets) {
        if (widget) {
            widget->setUpdatesEnabled(false);
        }
    }

    // Apply theme to each widget
    for (QWidget* widget : widgets) {
        if (widget) {
            setupNativeWidget(widget);
        }
    }

    // Re-enable updates and force single repaint
    for (QWidget* widget : widgets) {
        if (widget) {
            widget->setUpdatesEnabled(true);
            widget->update(); // Single update call per widget
        }
    }


}

void ThemeManager::optimizedThemeSwitch()
{
    // Optimized theme switching with minimal redraws


    // Update theme state first
    updateThemeState();

    // Batch update all main components
    QList<QWidget*> mainWidgets;

    // Find main application widgets to update
    foreach (QWidget* widget, QApplication::allWidgets()) {
        if (widget && widget->isVisible() &&
            (qobject_cast<QMainWindow*>(widget) ||
             qobject_cast<QDialog*>(widget))) {
            mainWidgets.append(widget);
        }
    }

    // Apply theme in batch
    batchApplyTheme(mainWidgets);


}

void ThemeManager::clearStyleCache()
{
    // Enhanced memory cleanup for better performance


    // Clear any cached CSS strings by forcing regeneration
    static QString lastLightCSS, lastDarkCSS;
    lastLightCSS.clear();
    lastDarkCSS.clear();

    // Force Qt to cleanup unused stylesheets
    QApplication::processEvents(QEventLoop::ExcludeUserInputEvents);

    // Cleanup unused widgets from batch operations
    cleanupUnusedWidgets();

    // Force garbage collection
    QCoreApplication::sendPostedEvents(nullptr, QEvent::DeferredDelete);


}

void ThemeManager::cleanupUnusedWidgets()
{
    // Remove references to deleted widgets from internal tracking


    // Find and remove any null widget pointers
    QList<QWidget*> validWidgets;
    foreach (QWidget* widget, QApplication::allWidgets()) {
        if (widget && widget->isVisible()) {
            validWidgets.append(widget);
        }
    }


}

void ThemeManager::performMemoryOptimization()
{
    // Comprehensive memory optimization for long-running app


    // 1. Clear style cache
    clearStyleCache();

    // 2. Cleanup unused widgets
    cleanupUnusedWidgets();

    // 3. Force Qt event processing to cleanup pending deletions
    QApplication::processEvents(QEventLoop::ExcludeUserInputEvents, 100);

    // 4. Send all deferred delete events
    QCoreApplication::sendPostedEvents(nullptr, QEvent::DeferredDelete);

    // 5. Process any remaining events
    QApplication::processEvents(QEventLoop::ExcludeUserInputEvents, 50);


}

// ================================
// FUSION WIDGET SETUP
// ================================

void ThemeManager::setupNativeWidget(QWidget* widget) const
{
    if (!widget) return;

    // Set responsive height for form controls (Phase 4: Responsive Font System)
    if (qobject_cast<QLineEdit*>(widget) ||
        qobject_cast<QKeySequenceEdit*>(widget)) {
        // Inputs use smaller height for compact appearance
        int responsiveHeight = getResponsiveInputHeight();
        widget->setFixedHeight(responsiveHeight);
        widget->setProperty("class", "form-control"); // Phase 5: CSS class for optimization

    } else if (qobject_cast<QComboBox*>(widget) ||
               qobject_cast<QSpinBox*>(widget) ||
               qobject_cast<QPushButton*>(widget)) {
        // Buttons and dropdowns use standard button height
        int responsiveHeight = getResponsiveButtonHeight();
        widget->setFixedHeight(responsiveHeight);
        widget->setProperty("class", "form-control"); // Phase 5: CSS class for optimization

    }
    // Note: QCheckBox height handled automatically by Fusion style

    // Set consistent font with current font size
    QFont font(m_fontFamily, m_fontSize);
    font.setWeight(m_fontWeight == "bold" || m_fontWeight == "700" ? QFont::Bold : QFont::Normal);
    widget->setFont(font);


}

QPalette ThemeManager::getNativePalette() const
{
    QPalette palette;

    if (m_isDarkMode) {
        // Dark theme colors - đồng bộ với #1e1e1e
        palette.setColor(QPalette::Window, QColor("#1e1e1e"));
        palette.setColor(QPalette::WindowText, QColor("#ffffff"));
        palette.setColor(QPalette::Base, QColor("#2d2d2d"));  // Input fields slightly lighter
        palette.setColor(QPalette::AlternateBase, QColor("#252525"));
        palette.setColor(QPalette::Text, QColor("#ffffff"));
        palette.setColor(QPalette::Button, QColor("#2d2d2d"));  // Buttons slightly lighter
        palette.setColor(QPalette::ButtonText, QColor("#ffffff"));
        palette.setColor(QPalette::Highlight, QColor("#0078d4"));
        palette.setColor(QPalette::HighlightedText, QColor("#ffffff"));
    } else {
        // Light theme colors
        palette.setColor(QPalette::Window, QColor("#e8e8e8"));
        palette.setColor(QPalette::WindowText, QColor("#333333"));
        palette.setColor(QPalette::Base, QColor("#e8e8e8"));
        palette.setColor(QPalette::AlternateBase, QColor("#e0e0e0"));
        palette.setColor(QPalette::Text, QColor("#333333"));
        palette.setColor(QPalette::Button, QColor("#e0e0e0"));
        palette.setColor(QPalette::ButtonText, QColor("#333333"));
        palette.setColor(QPalette::Highlight, QColor("#0078d4"));
        palette.setColor(QPalette::HighlightedText, QColor("#ffffff"));
    }

    return palette;
}