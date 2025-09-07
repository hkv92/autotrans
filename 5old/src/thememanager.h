#ifndef THEMEMANAGER_H
#define THEMEMANAGER_H

#include <QObject>
#include <QString>
#include <QApplication>
#include <QSettings>

class ThemeManager : public QObject
{
    Q_OBJECT

public:
    enum Theme {
        Auto,
        Light,
        Dark
    };

    static ThemeManager* instance();

    // Apply theme to entire application
    void applyTheme(Theme theme);
    void applyTheme(const QString &themeName);

    // Font management
    void setFont(const QString &fontFamily);
    void setFontWeight(const QString &fontWeight);
    void setFontSize(int fontSize);
    QString currentFont() const { return m_fontFamily; }
    QString currentFontWeight() const { return m_fontWeight; }
    int currentFontSize() const { return m_fontSize; }

    // Get current theme
    Theme currentTheme() const { return m_currentTheme; }
    QString currentThemeString() const;

    // Get theme CSS for specific components
    QString getMainWindowCSS() const;
    QString getPopupWindowCSS() const;
    QString getDialogCSS() const;
    QString getMenuCSS() const;

    // System theme detection
    bool isSystemDarkMode() const;
    bool isDarkMode() const { return m_isDarkMode; }

    // Simple color getters - SINGLE SOURCE OF TRUTH
    QColor getBackgroundColor() const;
    QColor getTextColor() const;

    // Phase 3.3: Centralized dialog colors
    QColor getPrimaryButtonColor() const;    // Blue buttons (#0078d4)
    QColor getAccentButtonColor() const;     // Orange buttons (#ff9800)
    QColor getSuccessButtonColor() const;    // Green buttons
    QColor getDangerButtonColor() const;     // Red buttons
    QColor getHoverColor() const;           // Hover effects

    // Phase 4: Responsive font system
    int getResponsiveButtonHeight() const;   // Dynamic button height based on font
    int getResponsiveInputHeight() const;    // Dynamic input height (smaller than buttons)
    int getResponsiveMargin() const;         // Dynamic margin based on font
    int getResponsivePadding() const;        // Dynamic padding based on font
    int getResponsiveIconSize() const;       // Dynamic icon size based on font
    QFont getSystemFont() const;             // Get current system font

    // Phase 5: Performance optimization
    void batchApplyTheme(const QList<QWidget*>& widgets);  // Batch theme application
    void optimizedThemeSwitch();                           // Optimized theme switching
    void clearStyleCache();                                // Clear cached styles
    void cleanupUnusedWidgets();                           // Cleanup unused widget references
    void performMemoryOptimization();                      // Comprehensive memory optimization

    // Native widget setup (1old style approach)
    void setupNativeWidget(QWidget* widget) const;
    QPalette getNativePalette() const;

signals:
    void themeChanged(Theme theme);
    void fontChanged(const QString &fontFamily);
    void fontWeightChanged(const QString &fontWeight);
    void fontSizeChanged(int fontSize);

private:
    explicit ThemeManager(QObject *parent = nullptr);
    static ThemeManager* m_instance;

    Theme m_currentTheme;
    bool m_isDarkMode;
    QString m_fontFamily;
    QString m_fontWeight;
    int m_fontSize;

    void updateThemeState();
    QString generateLightThemeCSS() const;
    QString generateDarkThemeCSS() const;
    QString getFontCSS() const;
    QString getBaseCSSTemplate() const;
    QString applyThemeColors(const QString& cssTemplate, bool isDark) const;
};

#endif // THEMEMANAGER_H
