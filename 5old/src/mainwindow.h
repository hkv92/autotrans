#ifndef MAINWINDOW_H
#define MAINWINDOW_H

#include <QMainWindow>
#include <QClipboard>
#include <QTimer>
#include <QSettings>
#include <QSystemTrayIcon>
#include <QNetworkAccessManager>
#include <QNetworkReply>
#include <QJsonDocument>
#include <QJsonObject>
#include <QJsonArray>
#include <QUrlQuery>
#include <QtWidgets/QKeySequenceEdit>
#include <QLabel>
#include <QMenu>
#include <QMouseEvent>
#include <QDesktopServices>
#include <QMessageBox>
#include "textreplacerinterface.h"
#include "globalshortcut.h"
#include "learnkeyboarddialog.h"
#include "authdialog.h"
#include "notificationdialog.h"
#include "supabaseclient.h"
#include "thememanager.h"

// Forward declaration
class PopupWindow;
class QKeySequenceEdit;
class FeedbackPopup;
class PostAuthManager;
class IconManager;

QT_BEGIN_NAMESPACE
namespace Ui { class MainWindow; }
QT_END_NAMESPACE

// API key cho Google Translate (để trống nếu sử dụng API miễn phí)
const QString GOOGLE_API_KEY = "";

class MainWindow : public QMainWindow
{
    Q_OBJECT

public:
    MainWindow(QWidget *parent = nullptr);
    ~MainWindow();

    // Clipboard monitoring control
    void setClipboardMonitoringEnabled(bool enabled);

    // Public methods for PostAuthManager
    void setLoggedIn(bool loggedIn);
    void updateUserInterface();

    // Graceful app exit for version updates
    void gracefulAppExit();

    // Public getter for IconManager - allows direct access from AuthDialog
    IconManager* getIconManager() const { return m_iconManager; }

    // Public methods for PostAuthManager control - allows AuthDialog to pause/resume
    void pausePostAuthManager();
    void resumePostAuthManager();

    // Payment mode control - allows AuthDialog to set payment state
    void setPaymentMode(bool inPaymentMode);

    // Auth state checking - determines if user can access app features
    bool isUserAuthorized() const;

    // Fast translation check - optimized for frequent calls (clipboard, shortcuts)
    bool isTranslationAllowed() const;

    // Initialize auth cache on startup
    void initializeAuthCache();

    // Show login dialog immediately on startup if not logged in
    void showStartupLoginDialog();

    // UI state control based on auth status
    void updateUIBasedOnAuthState();

    // Dialog state management - blocks features when dialogs are open
    void setDialogOpen(bool isOpen);

public slots:
    // Authentication slots that need to be accessible from other classes
    void onLogoutRequested();
    void onLoginSuccessful(const UserData &userData);
    void onRegistrationSuccessful(const UserData &userData, PostAuthManager::AuthType authType);

signals:
    // Signal emit khi có phím được nhấn từ global hook
    void globalKeyPressed(DWORD virtualKey);

protected:
    // Event filter để xử lý QKeySequenceEdit focus issues
    bool eventFilter(QObject *watched, QEvent *event) override;

    // Override mousePressEvent để xử lý click ra ngoài ô input và title bar dragging
    void mousePressEvent(QMouseEvent *event) override;

    // Override closeEvent để handle system tray
    void closeEvent(QCloseEvent *event) override;

    // Override mouseMoveEvent để xử lý title bar dragging
    void mouseMoveEvent(QMouseEvent *event) override;

    // Override mouseReleaseEvent để xử lý kết thúc dragging
    void mouseReleaseEvent(QMouseEvent *event) override;

private slots:
    // Các slot xử lý sự kiện UI
    void onClipboardChanged();
    void onAutoTranslateToggled(bool checked);
    void onTargetLanguageChanged(const QString &language);
    void onSecondLanguageChanged(const QString &language);
    void onRememberPositionToggled(bool checked);
    void onPopupTimeoutChanged(int seconds);
    void onPopupWidthChanged(int width);
    void validateAndApplyPopupWidth();
    void onPopupWidthChangedFromResize(int width);
    void onTranslateShortcutChanged(const QString &shortcut);
    void onReplaceShortcutChanged(const QString &shortcut);

    // Font management slots
    void onFontChanged(const QString &fontFamily);
    void onFontWeightChanged(const QString &fontWeight);
    void onFontSizeChanged(int fontSize);

    // Slot xử lý học bàn phím
    void onLearnKeyboardClicked();
    void onLearnKeyboardCompleted(const LearnedKeyboardTemplate &template_);
    void onLearnKeyboardCancelled();

    // Slot xử lý phím Fn cho QKeySequenceEdit
    void onGlobalKeyPressedForShortcutEdit(DWORD virtualKey);

    // Custom Title Bar slots
    void toggleTheme();              // Toggle between light/dark theme (no auto)
    void onMinimizeClicked();
    void onCloseClicked();
    void onUserButtonClicked();
    void onInfoButtonClicked();
    void setupTitleBarHoverEffects();

    // Page Navigation slots
    void onTranslatePageClicked();
    void onInterfacePageClicked();
    void onPopupPageClicked();
    void onShortcutPageClicked();
    void onSystemPageClicked();

    // Các slot xử lý phím tắt
    void translateSelectedText();
    void translateAndReplaceSelectedText();

    // Slot xử lý phím tắt toàn cục (REMOVED - không cần nữa với Qt Events)
    // void onGlobalShortcutActivated(GlobalShortcut::ShortcutType type);

    // Authentication slots (moved to public slots)
    void handlePostLoginActions();

    // Notification slots
    void onAccountExpired();
    void onVersionUpdateAvailable(const QString &currentVersion, const QString &newVersion);
    void onVersionCheckCompleted();
    void onTrialCheckCompleted();

    // Notification dialog slots
    void onUpgradeRequested();
    void onDownloadRequested();
    void onRemindLaterRequested();
    void onVersionUpdateDialogClosed();

    // Startup check methods
    void performSerializedNotificationChecks();
    void checkAppVersion();
    void checkAppVersionForNonLoggedUsers();
    void performTrialCheck();
    void checkAndShowNotifications();
    void showVersionUpdateDialog();
    void showTrialExpiredDialog();
    void showNewDeviceLogoutDialog(); // Show new device logout notification
    void showAccountBlockedDialog(); // PRIORITY #1 - Show account blocked notification
    void checkExistingDeviceSession();

    // Device session management slots
    void onDeviceSessionExpired();
    void onDeviceSessionValidated();
    void onNewDeviceDetected(); // Handle new device login detection
    void onAccountBlocked(); // PRIORITY #1 - Handle account blocked signal
    void showMandatoryAuthDialog(); // Show mandatory auth dialog for unauthenticated users
    void onLoginRequired(); // Handle login reminder from timer

    // UNIFIED TRIAL TIME: Handle trial time updates in MainWindow
    void onTrialTimeUpdated(qint64 secondsLeft);

    // Internet connectivity slots
    void onInternetConnectionLost(const QString &operation);
    void showInternetConnectionDialog();

    // Timer management
    void startAccountCheckTimerIfLoggedIn();

    // System Tray slots
    void onSystemTrayActivated(QSystemTrayIcon::ActivationReason reason);
    void showFromSystemTray();
    void hideToSystemTray();
    void onTrayExitRequested();

    // Các slot khác
    void saveSettings();
    void loadSettings();

    // Slot xử lý kết quả từ API
    void handleTranslationResponse(QNetworkReply *reply);
    void handleLanguageDetectionResponse(QNetworkReply *reply);

private:
    // Các thuộc tính riêng tư
    Ui::MainWindow *ui;
    PopupWindow *popupWindow;
    QClipboard *clipboard;
    QSettings *settings;
    QTimer *saveSettingsTimer;
    QString lastClipboardText;

    // Custom methods để xử lý Fn key hiển thị
    void setCustomKeySequence(QKeySequenceEdit *edit, const QString &sequence);
    QString getCustomKeySequence(QKeySequenceEdit *edit);

    // Overlay labels để hiển thị "Fn" thay vì "F24"
    QLabel *translateShortcutOverlay = nullptr;
    QLabel *replaceShortcutOverlay = nullptr;

    // Title bar icon label
    QLabel *m_titleIconLabel = nullptr;
    void createOverlayLabel(QKeySequenceEdit *edit, QLabel **overlay);
    void updateOverlayText(QKeySequenceEdit *edit, QLabel *overlay, const QString &text);

    // Page navigation and styling
    void setupPageNavigation();
    void setupPageButtonStyling();
    void setupUniformTabSpacing();
    void setupTabBarExpanding();

    // Custom Title Bar functionality
    void setupCustomTitleBar();
    void setupNativeWidgets();
    void updateThemeIcon();
    void applyMainWindowTheme();
    void applyWindowsRounding();
    void performOptimizedThemeUpdate(); // Phase 5: Optimized theme switching
    void applyLoginStyleToLearnButton(); // Apply login button style to learn keyboard button
    void updatePageButtonStates(int currentIndex);

    // System Tray functionality
    void setupSystemTray();
    void createTrayMenu();
    void syncAutoTranslateSettings();
    QPoint dragPosition;
    bool isDragging = false;

    // Authentication functionality
    bool m_isLoggedIn;
    void showAccountInfo();
    void showAccountInfoDialog();
    void showPaymentFormDialog();  // Show payment form directly from trial notification
    UserData getCurrentUserData(); // Helper to get fresh data from auth token

    // Network manager cho API calls
    QNetworkAccessManager *networkManager;

    // Biến cho quá trình dịch
    struct TranslationRequest {
        QString originalText;
        QString detectedLanguage;
        bool isDetecting;
        bool isForReplacement; // Thêm flag để xác định nếu kết quả dịch sẽ được dùng để thay thế
    };
    TranslationRequest currentRequest;

    // Chunk translation state
    struct ChunkTranslationState {
        QStringList translatedChunks;
        int completedChunks;
        int totalChunks;
        bool isChunkedTranslation;
        QString originalText;
        QString sourceLanguage;
        QString targetLanguage;
    };
    ChunkTranslationState chunkState;

    // Cài đặt ứng dụng
    struct {
        bool autoTranslateEnabled;
        QString targetLanguage;
        QString secondLanguage;
        bool rememberPopupPosition;
        int popupTimeout;
        int popupWidth;
        QString translateShortcutSequence;
        QString replaceShortcutSequence;
        QString fontFamily;
        QString fontWeight;
        int fontSize;
    } appSettings;

    // Biến theo dõi trạng thái template
    bool hasKeyboardTemplate;

    // Notification state
    bool m_trialExpired;
    bool m_versionUpdateAvailable;
    bool m_trialExpiredDialogShown;
    bool m_newDeviceDialogShown;  // Flag to prevent repeated new device dialogs
    bool m_versionUpdateDialogShown;  // Flag to prevent repeated version update dialogs
    QString m_currentVersion;
    QString m_newVersion;

    // Version notification snooze
    bool m_versionNotificationSnoozed;
    QTimer *m_versionSnoozeTimer;

    // Global SupabaseClient for runtime checks
    SupabaseClient *m_supabaseClient;

    // Unified Post-Auth Manager for optimized auth operations
    PostAuthManager *m_postAuthManager;

    // Independent Icon Manager for reliable icon updates
    IconManager *m_iconManager;

    // System Tray functionality
    QSystemTrayIcon *m_systemTrayIcon;
    QMenu *m_trayMenu;

    // Payment mode flag
    bool m_isInPaymentMode;

    // Mandatory auth dialog flag to prevent multiple dialogs
    bool m_mandatoryAuthDialogShown;

    // Login reminder dialog flag to prevent multiple dialogs
    bool m_loginReminderDialogShown;

    // Session-based mandatory auth flag
    bool m_hasLoggedInThisSession;

    // Dialog blocking flag - blocks all features when any modal dialog is open
    bool m_isDialogOpen;

    // Fast auth cache - updated by 10s timer system, used for translation checks
    bool m_isUserValid;

    // Bản đồ phím đã học (tên phím -> mã phím vật lý)
    QMap<QString, DWORD> banPhimDaHoc;        // Unified key mapping (Qt Events)

    // Connection cho dialog học phím để có thể disconnect
    QMetaObject::Connection learnDialogConnection;

    // Flag để disable chức năng dịch khi đang học phím
    bool isLearningKeyboard = false;

    // Theo dõi phím đang nhấn để nhận diện tổ hợp
    QSet<DWORD> phimDangNhan;
    QTimer *bodemNhanDienToHop;

    // Các hàm tiện ích
    void setupUi();
    void setupAppIcon();
    void connectSignals();
    void setupClipboardMonitoring();
    void setupShortcuts();
    void showTranslationPopup(const QString &originalText, const QString &translatedText);

    // Strict plain text check
    bool isPlainTextOnly() const;

    // Smart content detection - skip non-translatable content
    bool isTranslatableContent(const QString &text) const;

    // Các hàm xử lý dịch và phát hiện ngôn ngữ
    void startTranslation(const QString &text, bool isForReplacement = false);
    void detectLanguage(const QString &text);
    void translateText(const QString &text, const QString &sourceLanguage, const QString &targetLanguage);
    QString getLanguageCode(const QString &languageName);
    QString getLanguageName(const QString &languageCode);

    // Smart text chunking for large texts
    QStringList splitTextIntoChunks(const QString &text) const;
    int findBestBreakPoint(const QString &text, int start, int maxEnd) const;
    void translateTextChunks(const QStringList &chunks, const QString &sourceLanguage, const QString &targetLanguage);
    void translateSingleChunk(const QString &chunk, int chunkIndex, const QString &sourceLanguage, const QString &targetLanguage);
    void handleChunkTranslationResponse(QNetworkReply *reply, int chunkIndex);

    // Các hàm xử lý thay thế văn bản
    void replaceSelectedTextWithTranslation(const QString &translatedText);

    // Các hàm xử lý template bàn phím
    void checkKeyboardTemplate();
    void updateLearnButtonVisibility();
    void saveKeyboardTemplate(const LearnedKeyboardTemplate &template_);
    void initializeStandardKeys();         // Khởi tạo mã phím Windows chuẩn
    void saveTemplateToFile(const LearnedKeyboardTemplate &template_);
    bool loadTemplateFromFile();
    bool loadKeyboardTemplate();
    bool isLearnedSuccessfully(const LearnedKeyboardTemplate &template_);

    // Các hàm xử lý phím tắt mới
    QSet<DWORD> phanTichPhimTat(const QString &chuoiPhimTat);
    bool kiemTraKhopPhimTat(const QSet<DWORD> &phimDangNhan, const QString &phimTatCauHinh);
    QString kiemTraPhimTatHopLe(const QString &chuoiPhimTat);
    QStringList taoGoiYPhimTat();

    // Xử lý nhận diện phím toàn cục
    void xuLyNhanPhim(DWORD maPhim);
    void xuLyThaPhim(DWORD maPhim);
    void kiemTraToHopPhim();
    void kiemTraToHopPhimNgayLapTuc();  // Kiểm tra ngay khi nhấn phím

    bool currentTranslationIsForReplacement = false; // Biến lưu trạng thái thay thế văn bản
};

#endif // MAINWINDOW_H