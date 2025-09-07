#include "mainwindow.h"
#include "ui_mainwindow.h"
#include "popupwindow.h"
#include "supabaseclient.h"
#include "thememanager.h"
#include "postauthmanager.h"
#include "iconmanager.h"
#include "authdialog.h"

#include <QMessageBox>
#include <QCloseEvent>
#include <QMouseEvent>
#include <QMenu>
#include <QApplication>
#include <QNetworkAccessManager>
#include <QNetworkReply>
#include <QNetworkRequest>
#include <windows.h>
#include <dwmapi.h>
#include <QUrlQuery>
#include <QJsonDocument>
#include <QJsonObject>
#include <QJsonArray>
#include <QKeySequenceEdit>
#include <QRegularExpression>
#include <QLineEdit>
#include <QScopedPointer>
#include <QRegularExpression>
#include <QStandardPaths>
#include <QDataStream>
#include <QDir>
#include <QTextEdit>
#include <QCheckBox>
#include <QComboBox>
#include <QSpinBox>
#include <QMimeData>
#include <QRegularExpression>

// Các hằng số
const QString DEFAULT_TARGET_LANGUAGE = "vi";
const QString DEFAULT_SECOND_LANGUAGE = "en";
const int DEFAULT_POPUP_TIMEOUT = 10;
const int DEFAULT_POPUP_WIDTH = 400;
const QString DEFAULT_TRANSLATE_SHORTCUT = "Alt+Z";
const QString DEFAULT_REPLACE_SHORTCUT = "Ctrl+Shift+Q";
const QString DEFAULT_FONT_FAMILY = "Segoe UI";
const QString DEFAULT_FONT_WEIGHT = "400";
const int DEFAULT_FONT_SIZE = 12;

MainWindow::MainWindow(QWidget *parent)
    : QMainWindow(parent)
    , ui(new Ui::MainWindow)
    , popupWindow(nullptr)
    , lastClipboardText("")
    , bodemNhanDienToHop(nullptr)
    , m_isLoggedIn(false)
    , m_trialExpired(false)
    , m_versionUpdateAvailable(false)
    , m_trialExpiredDialogShown(false)
    , m_newDeviceDialogShown(false)
    , m_versionUpdateDialogShown(false)
    , m_supabaseClient(nullptr)
    , m_isInPaymentMode(false)
    , m_mandatoryAuthDialogShown(false)
    , m_loginReminderDialogShown(false)
    , m_hasLoggedInThisSession(false)
    , m_versionNotificationSnoozed(false)
    , m_versionSnoozeTimer(nullptr)
    , m_isDialogOpen(false)
    , m_isUserValid(false)
{


    // Initialize chunk state
    chunkState.completedChunks = 0;
    chunkState.totalChunks = 0;
    chunkState.isChunkedTranslation = false;

    // Thiết lập UI từ file .ui
    ui->setupUi(this);

    // Remove default window frame to use custom title bar
    setWindowFlags(Qt::Window | Qt::FramelessWindowHint);
    setAttribute(Qt::WA_TranslucentBackground, true);  // Enable translucent background for rounded corners

    // Khởi tạo các đối tượng
    clipboard = QApplication::clipboard();
    settings = new QSettings("AutoTranslate", "AutoTranslate", this);
    saveSettingsTimer = new QTimer(this);
    networkManager = new QNetworkAccessManager(this);

    // Khởi tạo biến request
    currentRequest.isDetecting = false;
    currentRequest.isForReplacement = false;

    // Khởi tạo TextReplacerInterface
    if (!TextReplacerInterface::initialize()) {

    }

    // Khởi tạo GlobalShortcut
    if (!GlobalShortcut::instance()->initialize()) {

    }

    // Tải cài đặt
    loadSettings();

    // Thiết lập UI
    setupUi();

    // Kết nối signals và slots
    connectSignals();

    // Thiết lập phím tắt
    setupShortcuts();

    // Bắt đầu theo dõi clipboard nếu được bật
    setupClipboardMonitoring();

    // Kiểm tra template bàn phím
    checkKeyboardTemplate();

    // Thiết lập overlay labels cho hiển thị Fn
    createOverlayLabel(ui->translateShortcutEdit, &translateShortcutOverlay);
    createOverlayLabel(ui->replaceShortcutEdit, &replaceShortcutOverlay);

    // Setup page navigation system
    setupPageNavigation();

    // Áp dụng spacing đồng bộ cho tất cả tabs
    setupUniformTabSpacing();

    // Setup custom title bar
    setupCustomTitleBar();

    // Setup app icon cho title bar và taskbar (sau khi custom title bar đã setup)
    setupAppIcon();

    // Setup tab bar to expand and fill full width
    setupTabBarExpanding();

    // Apply Windows 11 rounded corners
    applyWindowsRounding();

    // Initialize global SupabaseClient for runtime checks
    m_supabaseClient = new SupabaseClient(this);
    connect(m_supabaseClient, &SupabaseClient::accountExpired, this, &MainWindow::onAccountExpired);
    connect(m_supabaseClient, &SupabaseClient::deviceSessionExpired, this, &MainWindow::onDeviceSessionExpired);
    connect(m_supabaseClient, &SupabaseClient::deviceSessionValidated, this, &MainWindow::onDeviceSessionValidated);
    connect(m_supabaseClient, &SupabaseClient::newDeviceDetected, this, &MainWindow::onNewDeviceDetected);
    connect(m_supabaseClient, &SupabaseClient::accountBlocked, this, &MainWindow::onAccountBlocked); // PRIORITY #1 - Block signal
    connect(m_supabaseClient, &SupabaseClient::versionUpdateAvailable, this, &MainWindow::onVersionUpdateAvailable);

    connect(m_supabaseClient, &SupabaseClient::internetConnectionLost, this, &MainWindow::onInternetConnectionLost);
    connect(m_supabaseClient, &SupabaseClient::loginRequired, this, &MainWindow::onLoginRequired);

    // TIMER CONFLICT FIX: Connect MainWindow timer signal to forward to AuthDialog
    connect(m_supabaseClient, &SupabaseClient::trialTimeUpdated, this, &MainWindow::onTrialTimeUpdated);

    // FAST TRANSLATION CACHE: Connect auth state changes to update translation cache
    connect(m_supabaseClient, &SupabaseClient::accountExpired, this, [this]() { m_isUserValid = false; });
    connect(m_supabaseClient, &SupabaseClient::accountBlocked, this, [this]() { m_isUserValid = false; });
    connect(m_supabaseClient, &SupabaseClient::deviceSessionExpired, this, [this]() { m_isUserValid = false; });

    // Initialize auth cache immediately to avoid 10s delay for translation
    initializeAuthCache();

    // Initialize version snooze timer (24h single-shot)
    m_versionSnoozeTimer = new QTimer(this);
    m_versionSnoozeTimer->setSingleShot(true);
    connect(m_versionSnoozeTimer, &QTimer::timeout, this, [this]() {

        m_versionNotificationSnoozed = false;
    });

    // Initialize PostAuthManager for optimized auth operations
    m_postAuthManager = new PostAuthManager(this, m_supabaseClient, this);

    // Initialize IconManager for reliable icon updates
    m_iconManager = new IconManager(ui->userButton, this);

    // Initialize user interface
    updateUserInterface();

    // Setup system tray với app icon
    setupSystemTray();

    // Sync auto translate settings ngay sau khi setup UI và tray
    syncAutoTranslateSettings();

    // Update theme icon immediately after UI initialization
    updateThemeIcon();

    // Check for existing device session (KEEP - needed for auto-login, real-time monitoring via unified timer)
    QTimer::singleShot(500, this, &MainWindow::checkExistingDeviceSession);

    // REMOVED: Mandatory auth dialog - now handled by unified timer with login reminders
    // QTimer::singleShot(1500, this, &MainWindow::showMandatoryAuthDialog);

    // Check version only for non-logged users (logged users use unified timer)
    QTimer::singleShot(800, this, &MainWindow::checkAppVersionForNonLoggedUsers);

    // Start unified timer if user already logged in (for app restart scenarios)
    QTimer::singleShot(1200, this, &MainWindow::startAccountCheckTimerIfLoggedIn);

    // COMMENTED: Startup notification checks - let post-login handle it
    // QTimer::singleShot(1000, this, &MainWindow::performSerializedNotificationChecks);


}

void MainWindow::setCustomKeySequence(QKeySequenceEdit *edit, const QString &sequence)
{
    if (sequence == "Fn") {
        // Set F24 for internal Qt handling (focus works)
        edit->setKeySequence(QKeySequence("F24"));
        edit->setProperty("actualSequence", "Fn");

        // FIX: Use direct text override instead of CSS pseudo-elements
        edit->setStyleSheet(
            "QKeySequenceEdit {"
            "    font-size: 10pt;"
            "}"
        );

        // Force display "Fn" by overriding the line edit text directly
        QLineEdit *lineEdit = edit->findChild<QLineEdit*>();
        if (lineEdit) {
            lineEdit->setText("Fn");
            lineEdit->setReadOnly(true);

        } else {

        }

        // Hide any overlay
        if (edit == ui->translateShortcutEdit && translateShortcutOverlay) {
            translateShortcutOverlay->hide();
        }
        if (edit == ui->replaceShortcutEdit && replaceShortcutOverlay) {
            replaceShortcutOverlay->hide();
        }


    } else if (sequence.contains("Fn")) {
        // Convert Fn to F24 for internal handling
        QString displaySequence = sequence;
        displaySequence.replace("Fn", "F24");

        edit->setKeySequence(QKeySequence(displaySequence));
        edit->setProperty("actualSequence", sequence);

        // Override display text
        QString displayText = sequence; // Keep original with "Fn"
        edit->setStyleSheet(QString(
            "QKeySequenceEdit {"
            "    font-size: 10pt;"
            "}"
            "QKeySequenceEdit QLineEdit {"
            "    color: transparent;"
            "}"
            "QKeySequenceEdit::before {"
            "    content: '%1';"
            "    color: palette(text);"
            "    font-size: 10pt;"
            "    margin-left: 4px;"
            "}"
        ).arg(displayText));

        // Hide overlays
        if (edit == ui->translateShortcutEdit && translateShortcutOverlay) {
            translateShortcutOverlay->hide();
        }
        if (edit == ui->replaceShortcutEdit && replaceShortcutOverlay) {
            replaceShortcutOverlay->hide();
        }


    } else {
        // Normal sequences
        edit->setKeySequence(QKeySequence(sequence));
        edit->setProperty("actualSequence", sequence);
        edit->setStyleSheet(""); // Clear custom styling

        // Hide overlays
        if (edit == ui->translateShortcutEdit && translateShortcutOverlay) {
            translateShortcutOverlay->hide();
        }
        if (edit == ui->replaceShortcutEdit && replaceShortcutOverlay) {
            replaceShortcutOverlay->hide();
        }


    }
}

QString MainWindow::getCustomKeySequence(QKeySequenceEdit *edit)
{
    // Lấy sequence thực từ property, nếu không có thì lấy từ widget
    QString actualSequence = edit->property("actualSequence").toString();
    if (!actualSequence.isEmpty()) {
        return actualSequence;
    }

    // Fallback: convert F24 về Fn
    QString sequence = edit->keySequence().toString();
    sequence.replace("F24", "Fn");
    return sequence;
}

void MainWindow::createOverlayLabel(QKeySequenceEdit *edit, QLabel **overlay)
{
    *overlay = new QLabel(edit);
    (*overlay)->setAlignment(Qt::AlignLeft | Qt::AlignVCenter);
    (*overlay)->setStyleSheet(
        "QLabel {"
        "    background-color: palette(base);" // Màu nền giống input
        "    color: palette(text);" // Màu text bình thường
        "    border: none;" // Không border riêng
        "    padding-left: 4px;"
        "    margin: 1px;" // Margin nhỏ để khớp với border của QKeySequenceEdit
        "}"
    );
    (*overlay)->setAttribute(Qt::WA_TransparentForMouseEvents, true); // Cho phép click qua overlay
    (*overlay)->hide(); // Ẩn ban đầu


}

void MainWindow::updateOverlayText(QKeySequenceEdit *edit, QLabel *overlay, const QString &text)
{
    if (!overlay) return;

    if (text.isEmpty()) {
        // Ẩn overlay khi không có text tùy chỉnh
        overlay->hide();
        edit->setStyleSheet(""); // Reset style

    } else {
        // Hiển thị overlay với text tùy chỉnh
        overlay->setText(text);

        // 🔧 FIX: Không phủ toàn bộ widget, chỉ overlay content area
        QRect editRect = edit->rect();
        QRect overlayRect = QRect(editRect.x() + 2, editRect.y() + 2,
                                  editRect.width() - 4, editRect.height() - 4);
        overlay->setGeometry(overlayRect);
        overlay->show();

        // Che text gốc bằng background và làm text trong suốt
        edit->setStyleSheet(
            "QKeySequenceEdit {"
            "    color: rgba(0,0,0,0);" // Hoàn toàn trong suốt
            "    background-color: palette(base);" // Background bình thường
            "}"
        );

        // Update overlay style để đảm bảo hiển thị đúng
        overlay->setStyleSheet(
            "QLabel {"
            "    background-color: palette(base);" // Cùng màu background
            "    color: palette(text);" // Màu text bình thường
            "    border: 1px solid palette(mid);" // Border giống QKeySequenceEdit
            "    padding-left: 4px;"
            "    font-size: " + QString::number(edit->font().pointSize()) + "pt;"
            "}"
        );


    }
}

void MainWindow::setupUniformTabSpacing()
{
    // Get theme CSS first, then append tab spacing CSS
    QString themeCSS = ThemeManager::instance()->getMainWindowCSS();

    // Get background color based on current theme
    QString bgColor = ThemeManager::instance()->isDarkMode() ? "#1e1e1e" : "#e8e8e8";

    QString tabSpacingCSS =
        // Add border-radius to central widget for rounded window corners
        "QWidget#centralwidget {"
        "    border-radius: 8px;"
        "    background-color: " + bgColor + ";"
        "}"
        "QStackedWidget {"
        "    padding: 15px;"
        "    border-radius: 8px;"
        "    background-color: inherit;"
        "}"
        "QWidget[objectName$=\"Page\"] {"
        "    padding: 10px;"
        "}"
        "QLabel {"
        "    margin: 5px 0px;"
        "    min-height: 18px;"
        "}"
        "QLineEdit, QSpinBox, QComboBox, QKeySequenceEdit {"
        "    min-height: 24px;"
        "    margin: 3px 0px 8px 0px;"
        "}"
        "QCheckBox {"
        "    margin: %1px 0px;"  // Phase 4: Responsive margin
        "}"
        /* Phase 5: Optimized CSS selectors - faster parsing */
        "QPushButton.form-button {"
        "    min-height: %2px;"  // Phase 4: Responsive button height
        "    margin: %3px 0px;"  // Phase 4: Responsive margin
        "}"
        "QPushButton.nav-button {"
        "    margin: 0px !important;"
        "    border: none !important;"
        "    border-radius: 0px !important;"
        "    box-shadow: none !important;"
        "}";

    // Apply responsive values (Phase 4: Responsive Font System)
    int responsiveMargin = ThemeManager::instance()->getResponsiveMargin();
    int responsiveHeight = ThemeManager::instance()->getResponsiveButtonHeight();
    int responsivePadding = ThemeManager::instance()->getResponsivePadding();

    tabSpacingCSS = tabSpacingCSS.arg(responsiveMargin)     // %1 - checkbox margin
                                 .arg(responsiveHeight)     // %2 - button height
                                 .arg(responsivePadding);   // %3 - button margin

    // Merge theme CSS with responsive tab spacing CSS
    this->setStyleSheet(themeCSS + tabSpacingCSS);


}

void MainWindow::setupPageNavigation()
{
    // Connect page navigation buttons
    connect(ui->translatePageButton, &QPushButton::clicked, this, &MainWindow::onTranslatePageClicked);
    connect(ui->interfacePageButton, &QPushButton::clicked, this, &MainWindow::onInterfacePageClicked);
    connect(ui->popupPageButton, &QPushButton::clicked, this, &MainWindow::onPopupPageClicked);
    connect(ui->shortcutPageButton, &QPushButton::clicked, this, &MainWindow::onShortcutPageClicked);
    connect(ui->systemPageButton, &QPushButton::clicked, this, &MainWindow::onSystemPageClicked);

    // Setup equal width distribution for buttons using stretch factors
    QHBoxLayout* buttonLayout = ui->buttonBarLayout;
    if (buttonLayout) {
        // Set stretch factor = 1 for each button to make them equal width
        buttonLayout->setStretchFactor(ui->translatePageButton, 1);
        buttonLayout->setStretchFactor(ui->interfacePageButton, 1);
        buttonLayout->setStretchFactor(ui->popupPageButton, 1);
        buttonLayout->setStretchFactor(ui->shortcutPageButton, 1);
        buttonLayout->setStretchFactor(ui->systemPageButton, 1);

        // Set size policy for buttons to expand horizontally
        ui->translatePageButton->setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
        ui->interfacePageButton->setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
        ui->popupPageButton->setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
        ui->shortcutPageButton->setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
        ui->systemPageButton->setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);

        // Remove spacing and margins for seamless appearance
        buttonLayout->setSpacing(0);
        buttonLayout->setContentsMargins(0, 0, 0, 0);
    }

    // Apply individual button styling to avoid CSS conflicts
    setupPageButtonStyling();

    // Connect to theme changes to update button styling
    connect(ThemeManager::instance(), &ThemeManager::themeChanged, this, &MainWindow::setupPageButtonStyling);

    // Set initial page to translate (index 0)
    ui->stackedWidget->setCurrentIndex(0);
    updatePageButtonStates(0);
}

void MainWindow::setupPageButtonStyling()
{
    // Get theme background color to blend buttons with window background
    QString bgColor = ThemeManager::instance()->isDarkMode() ? "#1e1e1e" : "#e8e8e8";
    QString textColor = ThemeManager::instance()->isDarkMode() ? "#ffffff" : "#333333";
    QString hoverColor = ThemeManager::instance()->isDarkMode() ? "#2a2a2a" : "#d8d8d8";

    // Apply individual styling to each button with !important to override global CSS
    QString buttonStyle =
        "QPushButton {"
        "    border: none !important;"
        "    border-radius: 0px !important;"
        "    padding: 8px 4px !important;"
        "    font-weight: bold !important;"
        "    background-color: " + bgColor + " !important;"
        "    color: " + textColor + " !important;"
        "    margin: 0px !important;"
        "    box-shadow: none !important;"
        "}"
        "QPushButton:checked {"
        "    background-color: #0078d4 !important;"
        "    color: white !important;"
        "    font-weight: bold !important;"
        "}"
        "QPushButton:hover:!checked {"
        "    background-color: " + hoverColor + " !important;"
        "}";

    // Phase 5: Apply CSS classes for optimized selectors
    ui->translatePageButton->setProperty("class", "nav-button");
    ui->interfacePageButton->setProperty("class", "nav-button");
    ui->popupPageButton->setProperty("class", "nav-button");
    ui->shortcutPageButton->setProperty("class", "nav-button");
    ui->systemPageButton->setProperty("class", "nav-button");

    // Apply to each navigation button individually
    ui->translatePageButton->setStyleSheet(buttonStyle);
    ui->interfacePageButton->setStyleSheet(buttonStyle);
    ui->popupPageButton->setStyleSheet(buttonStyle);
    ui->shortcutPageButton->setStyleSheet(buttonStyle);
    ui->systemPageButton->setStyleSheet(buttonStyle);
}

void MainWindow::setupTabBarExpanding()
{
    // Legacy method - no longer needed with new page system
}

MainWindow::~MainWindow()
{
    // Lưu cài đặt khi đóng ứng dụng
    saveSettings();

    // Dọn dẹp
    if (popupWindow) {
        delete popupWindow;
    }



    // Giải phóng TextReplacerInterface
    TextReplacerInterface::cleanup();

    // Giải phóng GlobalShortcut
    GlobalShortcut::instance()->cleanup();

    delete ui;
}

void MainWindow::setupUi()
{
    // Thiết lập UI dựa trên cài đặt đã tải

    // Cài đặt checkbox dịch tự động
    ui->autoTranslateCheckbox->setChecked(appSettings.autoTranslateEnabled);

    // Thêm dữ liệu cho combobox ngôn ngữ
    ui->targetLanguageCombo->clear();
    ui->targetLanguageCombo->addItem("Tiếng Việt", "vi");
    ui->targetLanguageCombo->addItem("Tiếng Anh", "en");
    ui->targetLanguageCombo->addItem("Trung(Giản thể)", "zh-CN");
    ui->targetLanguageCombo->addItem("Trung(Phồn thể)", "zh-TW");
    ui->targetLanguageCombo->addItem("Nhật", "ja");
    ui->targetLanguageCombo->addItem("Hàn Quốc", "ko");
    ui->targetLanguageCombo->addItem("Đức", "de");
    ui->targetLanguageCombo->addItem("Pháp", "fr");
    ui->targetLanguageCombo->addItem("Hindi", "hi");
    ui->targetLanguageCombo->addItem("Lào", "lo");
    ui->targetLanguageCombo->addItem("Campuchia", "km");
    ui->targetLanguageCombo->addItem("Thái Lan", "th");
    ui->targetLanguageCombo->addItem("Nga", "ru");
    ui->targetLanguageCombo->addItem("Ả Rập", "ar");
    ui->targetLanguageCombo->addItem("Tây Ban Nha", "es");
    ui->targetLanguageCombo->addItem("Bồ Đào Nha", "pt");

    ui->secondLanguageCombo->clear();
    ui->secondLanguageCombo->addItem("Tiếng Anh", "en");
    ui->secondLanguageCombo->addItem("Tiếng Việt", "vi");
    ui->secondLanguageCombo->addItem("Trung(Giản thể)", "zh-CN");
    ui->secondLanguageCombo->addItem("Trung(Phồn thể)", "zh-TW");
    ui->secondLanguageCombo->addItem("Nhật", "ja");
    ui->secondLanguageCombo->addItem("Hàn Quốc", "ko");
    ui->secondLanguageCombo->addItem("Đức", "de");
    ui->secondLanguageCombo->addItem("Pháp", "fr");
    ui->secondLanguageCombo->addItem("Hindi", "hi");
    ui->secondLanguageCombo->addItem("Lào", "lo");
    ui->secondLanguageCombo->addItem("Campuchia", "km");
    ui->secondLanguageCombo->addItem("Thái Lan", "th");
    ui->secondLanguageCombo->addItem("Nga", "ru");
    ui->secondLanguageCombo->addItem("Ả Rập", "ar");
    ui->secondLanguageCombo->addItem("Tây Ban Nha", "es");
    ui->secondLanguageCombo->addItem("Bồ Đào Nha", "pt");

    // Cài đặt ngôn ngữ đích
    int targetIndex = ui->targetLanguageCombo->findData(appSettings.targetLanguage);
    if (targetIndex != -1) {
        ui->targetLanguageCombo->setCurrentIndex(targetIndex);
    }

    // Cài đặt ngôn ngữ phụ
    int secondIndex = ui->secondLanguageCombo->findData(appSettings.secondLanguage);
    if (secondIndex != -1) {
        ui->secondLanguageCombo->setCurrentIndex(secondIndex);
    }

    // Cài đặt nhớ vị trí popup
    ui->rememberPositionCheckbox->setChecked(appSettings.rememberPopupPosition);

    // Cài đặt thời gian hiển thị popup
    ui->popupTimeoutSpin->setValue(appSettings.popupTimeout);

    // Cài đặt chiều rộng popup
    ui->popupWidthSpin->setMinimum(1);        // Cho phép nhập số nhỏ
    ui->popupWidthSpin->setMaximum(9999);     // Cho phép nhập số lớn để test validation
    ui->popupWidthSpin->setValue(appSettings.popupWidth);



    // Cài đặt phím tắt sử dụng custom method
    setCustomKeySequence(ui->translateShortcutEdit, appSettings.translateShortcutSequence);
    setCustomKeySequence(ui->replaceShortcutEdit, appSettings.replaceShortcutSequence);

    // Cài đặt font controls
    ui->font->setCurrentText(appSettings.fontFamily);

    // Chuyển đổi từ CSS font-weight sang tiếng Việt (chỉ 2 lựa chọn)
    QString displayWeight;
    if (appSettings.fontWeight == "700" || appSettings.fontWeight == "bold") {
        displayWeight = "Đậm";
    } else {
        displayWeight = "Mặc định"; // default cho tất cả các giá trị khác
    }
    ui->do_dam->setCurrentText(displayWeight);

    // Cài đặt font size slider (chuyển đổi từ fontSize sang slider value)
    int sliderValue = appSettings.fontSize - 9; // fontSize 9-15 → slider 0-6
    ui->horizontalSlider->setValue(sliderValue);

    // Áp dụng font settings vào ThemeManager
    ThemeManager::instance()->setFont(appSettings.fontFamily);
    ThemeManager::instance()->setFontWeight(appSettings.fontWeight);
    ThemeManager::instance()->setFontSize(appSettings.fontSize);


}

void MainWindow::connectSignals()
{
    // Kết nối các signals từ UI tới slots
    connect(ui->autoTranslateCheckbox, &QCheckBox::toggled, this, &MainWindow::onAutoTranslateToggled);
    connect(ui->targetLanguageCombo, &QComboBox::currentTextChanged, this, &MainWindow::onTargetLanguageChanged);
    connect(ui->secondLanguageCombo, &QComboBox::currentTextChanged, this, &MainWindow::onSecondLanguageChanged);
    connect(ui->rememberPositionCheckbox, &QCheckBox::toggled, this, &MainWindow::onRememberPositionToggled);

    // Kết nối signals cho spinbox
    connect(ui->popupTimeoutSpin, QOverload<int>::of(&QSpinBox::valueChanged), this, &MainWindow::onPopupTimeoutChanged);
    connect(ui->popupTimeoutSpin, &QSpinBox::editingFinished, [this]() {
        onPopupTimeoutChanged(ui->popupTimeoutSpin->value());
    });

    connect(ui->popupWidthSpin, QOverload<int>::of(&QSpinBox::valueChanged), this, &MainWindow::onPopupWidthChanged);
    connect(ui->popupWidthSpin, &QSpinBox::editingFinished, [this]() {
        validateAndApplyPopupWidth();
    });

    // Kết nối signals cho QKeySequenceEdit
    connect(ui->translateShortcutEdit, &QKeySequenceEdit::editingFinished, this, [this]() {
        onTranslateShortcutChanged(ui->translateShortcutEdit->keySequence().toString());
    });

    connect(ui->replaceShortcutEdit, &QKeySequenceEdit::editingFinished, this, [this]() {
        onReplaceShortcutChanged(ui->replaceShortcutEdit->keySequence().toString());
    });

    // Fix: Đảm bảo QKeySequenceEdit có thể nhập lại sau editingFinished
    ui->translateShortcutEdit->installEventFilter(this);
    ui->replaceShortcutEdit->installEventFilter(this);

    // Kết nối nút học phím tắt
    connect(ui->learnKeyboardButton, &QPushButton::clicked, this, &MainWindow::onLearnKeyboardClicked);

    // Apply login button style to learn keyboard button (giữ nguyên width, responsive height)
    applyLoginStyleToLearnButton();

    // Kết nối signal để gửi phím Fn đến QKeySequenceEdit
    connect(this, &MainWindow::globalKeyPressed, this, &MainWindow::onGlobalKeyPressedForShortcutEdit);

    // Kết nối font controls
    connect(ui->font, &QComboBox::currentTextChanged, this, &MainWindow::onFontChanged);
    connect(ui->do_dam, &QComboBox::currentTextChanged, this, &MainWindow::onFontWeightChanged);
    connect(ui->horizontalSlider, &QSlider::sliderReleased, this, [this]() {
        onFontSizeChanged(ui->horizontalSlider->value());
    });

    // Kết nối timer cho việc lưu cài đặt tự động
    connect(saveSettingsTimer, &QTimer::timeout, this, &MainWindow::saveSettings);

    // Kết nối signal cho page change để lưu page hiện tại
    connect(ui->stackedWidget, &QStackedWidget::currentChanged, this, [this](int index) {
        saveSettingsTimer->start(1000); // Lưu sau 1 giây
    });

    // Kết nối signals cho network manager
    connect(networkManager, &QNetworkAccessManager::finished, this, &MainWindow::handleTranslationResponse);

    // 🎯 Simple Focus Management - Auto-save khi user hoàn tất nhập
    connect(ui->popupTimeoutSpin, &QSpinBox::editingFinished, [this]() {

        saveSettingsTimer->start(1000);
    });

    connect(ui->popupWidthSpin, &QSpinBox::editingFinished, [this]() {

        saveSettingsTimer->start(1000);
    });

    // Note: QKeySequenceEdit auto-save được xử lý trong connections ở trên

    // Kết nối signal từ GlobalShortcut (REMOVED - dùng key detection trực tiếp)
    // connect(GlobalShortcut::instance(), &GlobalShortcut::shortcutActivated, this, &MainWindow::onGlobalShortcutActivated);
}

void MainWindow::setupClipboardMonitoring()
{


    // Reset lastClipboardText khi bắt đầu theo dõi
    lastClipboardText.clear();

    // Chỉ kết nối signal nếu tính năng được bật
    if (appSettings.autoTranslateEnabled) {

        connect(clipboard, &QClipboard::dataChanged, this, &MainWindow::onClipboardChanged);
    }
}

void MainWindow::setupShortcuts()
{


    // Kết nối signals từ GlobalShortcut để nhận phím được nhấn
    connect(GlobalShortcut::instance(), &GlobalShortcut::keyPressed,
            this, &MainWindow::xuLyNhanPhim);
    connect(GlobalShortcut::instance(), &GlobalShortcut::keyReleased,
            this, &MainWindow::xuLyThaPhim);



    // TODO: Có thể giữ lại registration cũ nếu muốn compatibility
    // Tạm thời comment out để sử dụng hệ thống mới hoàn toàn

    /*
    // OLD CODE - không cần nữa với Qt Events Only
    // Đăng ký phím tắt dịch
    if (!appSettings.translateShortcutSequence.isEmpty()) {
        bool success = GlobalShortcut::instance()->registerShortcut(
            GlobalShortcut::SHORTCUT_TRANSLATE,
            appSettings.translateShortcutSequence);

        if (success) {

        } else {

        }
    } else {

    }

    // OLD CODE - không cần nữa với Qt Events Only
    // Đăng ký phím tắt thay thế
    if (!appSettings.replaceShortcutSequence.isEmpty()) {
        bool success = GlobalShortcut::instance()->registerShortcut(
            GlobalShortcut::SHORTCUT_REPLACE,
            appSettings.replaceShortcutSequence);

        if (success) {

        } else {

        }
    } else {

    }
    */


}

void MainWindow::onClipboardChanged()
{
    // FIXED AUTH CHECK: Now with proper cache initialization
    if (!isTranslationAllowed()) {
        return;
    }

    // Kiểm tra nếu tính năng dịch tự động không được bật
    if (!appSettings.autoTranslateEnabled) {
        return;
    }

    // STRICT PLAIN TEXT CHECK
    if (!isPlainTextOnly()) {
        return;
    }

    // Lấy văn bản từ clipboard
    QString clipText = clipboard->text();

    // Kiểm tra nếu văn bản rỗng
    if (clipText.isEmpty()) {
        return;
    }

    // SMART CONTENT DETECTION - Skip non-translatable content
    if (!isTranslatableContent(clipText)) {
        return;
    }

    // Simple length check only
    if (clipText.trimmed().length() < 2) {
        return;
    }



    // REMOVED: No need to save for duplicate check
    // lastClipboardText = clipText;

    // Bắt đầu quá trình dịch
    startTranslation(clipText);
}

void MainWindow::onAutoTranslateToggled(bool checked)
{
    appSettings.autoTranslateEnabled = checked;

    if (checked) {
        // Chỉ kết nối signal
        connect(clipboard, &QClipboard::dataChanged, this, &MainWindow::onClipboardChanged);
        // Reset lastClipboardText để tránh so sánh với text cũ
        lastClipboardText.clear();
    } else {
        disconnect(clipboard, &QClipboard::dataChanged, this, &MainWindow::onClipboardChanged);
    }

    // Sync ngay lập tức hai chiều
    syncAutoTranslateSettings();

    // Lưu cài đặt sau 1 giây
    saveSettingsTimer->start(1000);
}

void MainWindow::onTargetLanguageChanged(const QString &language)
{
    // Lấy mã ngôn ngữ từ combobox
    int index = ui->targetLanguageCombo->currentIndex();
    appSettings.targetLanguage = ui->targetLanguageCombo->itemData(index).toString();



    // Lưu cài đặt sau 1 giây
    saveSettingsTimer->start(1000);
}

void MainWindow::onSecondLanguageChanged(const QString &language)
{
    // Lấy mã ngôn ngữ từ combobox
    int index = ui->secondLanguageCombo->currentIndex();
    appSettings.secondLanguage = ui->secondLanguageCombo->itemData(index).toString();



    // Lưu cài đặt sau 1 giây
    saveSettingsTimer->start(1000);
}

void MainWindow::onRememberPositionToggled(bool checked)
{
    appSettings.rememberPopupPosition = checked;

    // Lưu cài đặt sau 1 giây
    saveSettingsTimer->start(1000);
}

void MainWindow::onPopupTimeoutChanged(int seconds)
{
    appSettings.popupTimeout = seconds;

    // Lưu cài đặt sau 1 giây
    saveSettingsTimer->start(1000);
}

void MainWindow::onPopupWidthChanged(int width)
{
    // Simple update without validation (for valueChanged signal)
    appSettings.popupWidth = width;

    // Cập nhật popup width nếu popup đang tồn tại
    if (popupWindow) {
        popupWindow->setPopupWidth(width);
    }

    // Lưu cài đặt sau 1 giây
    saveSettingsTimer->start(1000);
}

void MainWindow::validateAndApplyPopupWidth()
{
    int width = ui->popupWidthSpin->value();

    // Validation: clamp width to range 100-1200
    int originalWidth = width;
    int clampedWidth = qBound(100, width, 1200);

    // Show validation feedback if value was clamped
    if (originalWidth != clampedWidth) {
    

        // Update input to clamped value
        ui->popupWidthSpin->blockSignals(true);
        ui->popupWidthSpin->setValue(clampedWidth);
        ui->popupWidthSpin->blockSignals(false);

        // Select all text to highlight the corrected value
        ui->popupWidthSpin->selectAll();
    }

    // Apply the clamped value
    onPopupWidthChanged(clampedWidth);
}

void MainWindow::onPopupWidthChangedFromResize(int width)
{


    // Cập nhật input mà không trigger signal loop
    ui->popupWidthSpin->blockSignals(true);
    ui->popupWidthSpin->setValue(width);
    ui->popupWidthSpin->blockSignals(false);

    // Cập nhật appSettings
    appSettings.popupWidth = width;

    // Lưu cài đặt sau 1 giây
    saveSettingsTimer->start(1000);
}

void MainWindow::onTranslateShortcutChanged(const QString &shortcut)
{


    // Convert F24 thành Fn để lưu
    QString convertedShortcut = shortcut;
    convertedShortcut.replace("F24", "Fn");



    // Kiểm tra tính hợp lệ nếu đã học phím
    if (!banPhimDaHoc.isEmpty()) {
        QString loi = kiemTraPhimTatHopLe(convertedShortcut);
        if (!loi.isEmpty()) {

            // TODO: Hiển thị lỗi trên UI
            return;
        }
    }

    appSettings.translateShortcutSequence = convertedShortcut;


    // 🔧 FIX: Update UI để hiển thị shortcut mới
    setCustomKeySequence(ui->translateShortcutEdit, convertedShortcut);

    // Lưu cài đặt sau 1 giây
    saveSettingsTimer->start(1000);
}

void MainWindow::onReplaceShortcutChanged(const QString &shortcut)
{


    // Convert F24 thành Fn để lưu
    QString convertedShortcut = shortcut;
    convertedShortcut.replace("F24", "Fn");



    // Kiểm tra tính hợp lệ nếu đã học phím
    if (!banPhimDaHoc.isEmpty()) {
        QString loi = kiemTraPhimTatHopLe(convertedShortcut);
        if (!loi.isEmpty()) {

            // TODO: Hiển thị lỗi trên UI
            return;
        }
    }

    appSettings.replaceShortcutSequence = convertedShortcut;


    // 🔧 FIX: Update UI để hiển thị shortcut mới
    setCustomKeySequence(ui->replaceShortcutEdit, convertedShortcut);

    // Lưu cài đặt sau 1 giây
    saveSettingsTimer->start(1000);
}

void MainWindow::onFontChanged(const QString &fontFamily)
{


    // Lưu vào appSettings
    appSettings.fontFamily = fontFamily;

    // Cập nhật ThemeManager với font mới
    ThemeManager::instance()->setFont(fontFamily);

    // Lưu cài đặt sau 1 giây
    saveSettingsTimer->start(1000);
}

void MainWindow::onFontWeightChanged(const QString &fontWeight)
{


    // Chuyển đổi từ tiếng Việt sang CSS font-weight values (chỉ 2 lựa chọn)
    QString cssWeight;
    if (fontWeight == "Đậm") {
        cssWeight = "700";
    } else {
        cssWeight = "400"; // Mặc định cho tất cả các giá trị khác
    }

    // Lưu vào appSettings
    appSettings.fontWeight = cssWeight;

    // Cập nhật ThemeManager với font weight mới
    ThemeManager::instance()->setFontWeight(cssWeight);

    // Lưu cài đặt sau 1 giây
    saveSettingsTimer->start(1000);
}

void MainWindow::onFontSizeChanged(int sliderValue)
{
    // Chuyển đổi slider value (0-6) sang font size (9-15)
    int fontSize = 9 + sliderValue;


    // Lưu vào appSettings
    appSettings.fontSize = fontSize;

    // Cập nhật ThemeManager với font size mới
    ThemeManager::instance()->setFontSize(fontSize);

    // Lưu cài đặt sau 1 giây
    saveSettingsTimer->start(1000);
}

// REMOVED: onGlobalShortcutActivated - không cần nữa với Qt Events Only
/*
void MainWindow::onGlobalShortcutActivated(GlobalShortcut::ShortcutType type)
{


    // Đảm bảo TextReplacerInterface được khởi tạo trước khi sử dụng
    if (!TextReplacerInterface::initialize()) {

        return;
    }

    if (type == GlobalShortcut::SHORTCUT_TRANSLATE) {
        translateSelectedText();
    } else if (type == GlobalShortcut::SHORTCUT_REPLACE) {
        translateAndReplaceSelectedText();
    }
}
*/

void MainWindow::translateSelectedText()
{
    // FIXED AUTH CHECK: Now with proper cache initialization
    if (!isTranslationAllowed()) {
        return;
    }

    if (TextReplacerInterface::hasSelectedText()) {
        QString selectedText = TextReplacerInterface::getSelectedText();

        if (!selectedText.isEmpty()) {
            currentTranslationIsForReplacement = false; // Đảm bảo không thay thế
            startTranslation(selectedText, false); // isForReplacement = false
        } else {

        }
    } else {

        // Có thể hiển thị thông báo cho người dùng ở đây
    }
}

void MainWindow::translateAndReplaceSelectedText()
{
    // FIXED AUTH CHECK: Now with proper cache initialization
    if (!isTranslationAllowed()) {
        return;
    }

    // Kiểm tra xem đã học bàn phím chưa
    if (!hasKeyboardTemplate) {
        // Hiển thị dialog cảnh báo
        QMessageBox::warning(this, "Cảnh báo", "Bạn chưa học bàn phím");
        return;
    }

    if (TextReplacerInterface::hasSelectedText()) {
        QString selectedText = TextReplacerInterface::getSelectedText();

        if (!selectedText.isEmpty()) {
            currentTranslationIsForReplacement = true; // Đánh dấu để thay thế
            startTranslation(selectedText, true); // isForReplacement = true
        } else {

        }
    } else {

        // Có thể hiển thị thông báo cho người dùng ở đây
    }
}

void MainWindow::replaceSelectedTextWithTranslation(const QString &translatedText)
{

    if (!translatedText.isEmpty()) {
        bool success = TextReplacerInterface::replaceSelectedText(translatedText);
        if (success) {

        } else {

            // Có thể hiển thị thông báo lỗi cho người dùng
        }
    } else {

    }
}

void MainWindow::startTranslation(const QString &text, bool isForReplacement)
{

    currentRequest.originalText = text;
    currentRequest.isForReplacement = isForReplacement; // Lưu trạng thái isForReplacement
    currentRequest.isDetecting = true;

    // Ưu tiên dịch sang ngôn ngữ phụ nếu văn bản gốc là ngôn ngữ đích
    // và ngược lại
    // Tạm thời bỏ qua logic này và luôn dịch sang targetLanguage


    detectLanguage(text);
}

void MainWindow::detectLanguage(const QString &text)
{


    // OPTIMIZE: Only use first 500 chars for language detection
    QString textForDetection = text.left(500);


    // Sử dụng API không chính thức (tương tự phiên bản cũ)
    QUrl url("https://translate.googleapis.com/translate_a/single");
    QUrlQuery query;

    // Thêm các tham số
    query.addQueryItem("client", "gtx"); // Sử dụng client gtx
    query.addQueryItem("sl", "auto");
    query.addQueryItem("tl", "en"); // Ngôn ngữ đích không quan trọng khi phát hiện
    query.addQueryItem("dt", "t");
    query.addQueryItem("q", textForDetection); // Use limited text instead of full text

    url.setQuery(query);

    // Tạo request
    QNetworkRequest request(url);
    request.setHeader(QNetworkRequest::UserAgentHeader, "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36");

    // Gửi request GET
    QNetworkReply *reply = networkManager->get(request);

    // Ngắt kết nối handleTranslationResponse và kết nối với handleLanguageDetectionResponse
    disconnect(networkManager, &QNetworkAccessManager::finished, this, &MainWindow::handleTranslationResponse);
    connect(reply, &QNetworkReply::finished, this, [this, reply]() {
        handleLanguageDetectionResponse(reply);
    });


}

void MainWindow::handleLanguageDetectionResponse(QNetworkReply *reply)
{
    // Đảm bảo reply được xóa khi hàm kết thúc
    QScopedPointer<QNetworkReply> replyGuard(reply);

    // Kiểm tra lỗi
    if (reply->error() != QNetworkReply::NoError) {


        // Nếu có lỗi, sử dụng "auto" làm ngôn ngữ nguồn
        currentRequest.detectedLanguage = "auto";
        currentRequest.isDetecting = false;

        // Tiếp tục với dịch
        translateText(currentRequest.originalText, currentRequest.detectedLanguage, appSettings.targetLanguage);
        return;
    }

    // Đọc dữ liệu trả về
    QByteArray data = reply->readAll();


    // Xử lý kết quả từ API không chính thức
    // Format: [[["translated text","original text",null,null,1]],null,"en"]
    // Ngôn ngữ phát hiện nằm ở phần tử cuối cùng của mảng ngoài cùng

    try {
        QJsonDocument document = QJsonDocument::fromJson(data);

        if (document.isArray()) {
            QJsonArray outerArray = document.array();

            // Ngôn ngữ phát hiện thường ở phần tử thứ 3 của mảng ngoài cùng
            if (outerArray.size() >= 3 && outerArray[2].isString()) {
                QString languageCode = outerArray[2].toString();


                currentRequest.detectedLanguage = languageCode;
                currentRequest.isDetecting = false;

                // Nếu ngôn ngữ phát hiện trùng với ngôn ngữ đích, sử dụng ngôn ngữ phụ
                if (getLanguageCode(appSettings.targetLanguage) == languageCode) {

                    translateText(currentRequest.originalText, languageCode, appSettings.secondLanguage);
                } else {
                    translateText(currentRequest.originalText, languageCode, appSettings.targetLanguage);
                }
                return;
            }
        }
    } catch (const std::exception &) {
        // Ignore parsing errors
    }

    // Nếu không phân tích được kết quả, sử dụng "auto"

    currentRequest.detectedLanguage = "auto";
    currentRequest.isDetecting = false;
    translateText(currentRequest.originalText, currentRequest.detectedLanguage, appSettings.targetLanguage);
}

void MainWindow::translateText(const QString &text, const QString &sourceLanguage, const QString &targetLanguage)
{


    // CHECK IF TEXT NEEDS CHUNKING (>5000 chars)
    if (text.length() > 5000) {

        QStringList chunks = splitTextIntoChunks(text);
        translateTextChunks(chunks, sourceLanguage, targetLanguage);
        return;
    }

    // SINGLE TEXT TRANSLATION (<=5000 chars)


    // Sử dụng API không chính thức (tương tự phiên bản cũ)
    QUrl url("https://translate.googleapis.com/translate_a/single");
    QUrlQuery query;

    // Thêm các tham số
    query.addQueryItem("client", "gtx"); // Sử dụng client gtx
    query.addQueryItem("sl", sourceLanguage == "auto" ? "auto" : sourceLanguage);
    query.addQueryItem("tl", getLanguageCode(targetLanguage));
    query.addQueryItem("dt", "t"); // Chỉ lấy văn bản dịch
    query.addQueryItem("q", text);

    url.setQuery(query);



    // Tạo request
    QNetworkRequest request(url);
    request.setHeader(QNetworkRequest::UserAgentHeader, "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36");

    // Gửi request GET
    QNetworkReply *reply = networkManager->get(request);

    // Kết nối lại handleTranslationResponse
    disconnect(networkManager, &QNetworkAccessManager::finished, this, &MainWindow::handleTranslationResponse);
    connect(reply, &QNetworkReply::finished, this, [this, reply]() {
        handleTranslationResponse(reply);
    });
}

void MainWindow::handleTranslationResponse(QNetworkReply *reply)
{

    if (reply->error() == QNetworkReply::NoError) {
        QByteArray responseData = reply->readAll();


        // Phân tích phản hồi từ API không chính thức
        // Format: [[["translated text","original text",null,null,1]],null,"en"]
        QJsonDocument jsonDoc = QJsonDocument::fromJson(responseData);

        if (!jsonDoc.isNull()) {
            if (jsonDoc.isArray()) {
                // Xử lý phản hồi dạng mảng từ API không chính thức
                QJsonArray outerArray = jsonDoc.array();

                if (!outerArray.isEmpty() && outerArray[0].isArray()) {
                    QJsonArray translationsArray = outerArray[0].toArray();

                    // Ghép các phần dịch lại với nhau
                    QString translatedText;
                    for (const QJsonValue &item : translationsArray) {
                        if (item.isArray() && !item.toArray().isEmpty() && item.toArray()[0].isString()) {
                            translatedText += item.toArray()[0].toString();
                        }
                    }



                    // Hiển thị popup hoặc thay thế văn bản
                    if (currentRequest.isForReplacement) {

                        replaceSelectedTextWithTranslation(translatedText);
                    } else {

                        showTranslationPopup(currentRequest.originalText, translatedText);
                    }

                    reply->deleteLater();
                    return;
                }
            } else if (jsonDoc.isObject()) {
                // Xử lý phản hồi dạng object (có thể từ API chính thức hoặc định dạng khác)
                QJsonObject jsonObj = jsonDoc.object();
                if (currentRequest.isDetecting) {

                    // Xử lý phản hồi phát hiện ngôn ngữ
                    if (jsonObj.contains("data") && jsonObj["data"].isObject()) {
                        QJsonObject dataObj = jsonObj["data"].toObject();
                        if (dataObj.contains("detections") && dataObj["detections"].isArray()) {
                            QJsonArray detectionsArray = dataObj["detections"].toArray();
                            if (!detectionsArray.isEmpty() && detectionsArray.first().isArray()) {
                                QJsonArray firstDetection = detectionsArray.first().toArray();
                                if (!firstDetection.isEmpty() && firstDetection.first().isObject()) {
                                    QJsonObject langObj = firstDetection.first().toObject();
                                    if (langObj.contains("language") && langObj["language"].isString()) {
                                        currentRequest.detectedLanguage = langObj["language"].toString();

                                        currentRequest.isDetecting = false;

                                        QString targetLangCode = getLanguageCode(appSettings.targetLanguage);
                                        QString secondLangCode = getLanguageCode(appSettings.secondLanguage);
                                        QString finalTargetLang = targetLangCode;

                                        // Logic chọn ngôn ngữ đích dựa trên ngôn ngữ phát hiện được
                                        if (currentRequest.detectedLanguage == targetLangCode) {
                                            finalTargetLang = secondLangCode;

                                        } else if (currentRequest.detectedLanguage == secondLangCode) {

                                        }

                                        translateText(currentRequest.originalText, currentRequest.detectedLanguage, finalTargetLang);
                                        reply->deleteLater();
                                        return;
                                    }
                                }
                            }
                        }
                    }

                    translateText(currentRequest.originalText, "auto", getLanguageCode(appSettings.targetLanguage));
                    reply->deleteLater();
                    return;
                } else {

                    // Xử lý phản hồi dịch
                    if (jsonObj.contains("data") && jsonObj["data"].isObject()) {
                        QJsonObject dataObj = jsonObj["data"].toObject();
                        if (dataObj.contains("translations") && dataObj["translations"].isArray()) {
                            QJsonArray translationsArray = dataObj["translations"].toArray();
                            if (!translationsArray.isEmpty() && translationsArray.first().isObject()) {
                                QJsonObject firstTranslation = translationsArray.first().toObject();
                                if (firstTranslation.contains("translatedText") && firstTranslation["translatedText"].isString()) {
                                    QString translatedText = firstTranslation["translatedText"].toString();


                                    // Hiển thị popup hoặc thay thế văn bản
                                    if (currentRequest.isForReplacement) {

                                        replaceSelectedTextWithTranslation(translatedText);
                                    } else {

                                        showTranslationPopup(currentRequest.originalText, translatedText);
                                    }

                                    reply->deleteLater();
                                    return;
                                }
                            }
                        }
                    }
                }
            }
        }

        // Nếu không thể xử lý phản hồi bằng cách nào, thử phân tích thủ công
        QString responseStr = QString::fromUtf8(responseData);
        QRegularExpression regex("\\[\\[\\[\"(.*?)\"");
        QRegularExpressionMatch match = regex.match(responseStr);

        if (match.hasMatch()) {
            QString translatedText = match.captured(1);
            // Xử lý các ký tự escape trong chuỗi JSON
            translatedText.replace("\\n", "\n");
            translatedText.replace("\\\"", "\"");
            translatedText.replace("\\\\", "\\");



            // Hiển thị popup hoặc thay thế văn bản
            if (currentRequest.isForReplacement) {

                replaceSelectedTextWithTranslation(translatedText);
            } else {

                showTranslationPopup(currentRequest.originalText, translatedText);
            }
        } else {

        }
    } else {

    }

    reply->deleteLater();
}

QString MainWindow::getLanguageCode(const QString &languageName)
{
    // Ánh xạ tên ngôn ngữ sang mã ngôn ngữ
    QMap<QString, QString> languageMap;
    languageMap["Tiếng Việt"] = "vi";
    languageMap["Tiếng Anh"] = "en";
    languageMap["Trung(Giản thể)"] = "zh-CN";
    languageMap["Trung(Phồn thể)"] = "zh-TW";
    languageMap["Nhật"] = "ja";
    languageMap["Hàn Quốc"] = "ko";
    languageMap["Đức"] = "de";
    languageMap["Pháp"] = "fr";
    languageMap["Hindi"] = "hi";
    languageMap["Lào"] = "lo";
    languageMap["Campuchia"] = "km";
    languageMap["Thái Lan"] = "th";
    languageMap["Nga"] = "ru";
    languageMap["Ả Rập"] = "ar";
    languageMap["Tây Ban Nha"] = "es";
    languageMap["Bồ Đào Nha"] = "pt";

    // Trả về mã ngôn ngữ hoặc tên ngôn ngữ nếu không tìm thấy
    return languageMap.value(languageName, languageName);
}

QString MainWindow::getLanguageName(const QString &languageCode)
{
    // Ánh xạ mã ngôn ngữ sang tên ngôn ngữ
    QMap<QString, QString> languageMap;
    languageMap["vi"] = "Tiếng Việt";
    languageMap["en"] = "Tiếng Anh";
    languageMap["zh-CN"] = "Trung(Giản thể)";
    languageMap["zh-TW"] = "Trung(Phồn thể)";
    languageMap["ja"] = "Nhật";
    languageMap["ko"] = "Hàn Quốc";
    languageMap["de"] = "Đức";
    languageMap["fr"] = "Pháp";
    languageMap["hi"] = "Hindi";
    languageMap["lo"] = "Lào";
    languageMap["km"] = "Campuchia";
    languageMap["th"] = "Thái Lan";
    languageMap["ru"] = "Nga";
    languageMap["ar"] = "Ả Rập";
    languageMap["es"] = "Tây Ban Nha";
    languageMap["pt"] = "Bồ Đào Nha";

    // Trả về tên ngôn ngữ hoặc mã ngôn ngữ nếu không tìm thấy
    return languageMap.value(languageCode, languageCode);
}

void MainWindow::showTranslationPopup(const QString &originalText, const QString &translatedText)
{
    // Tạo popup window nếu chưa tồn tại
    if (!popupWindow) {
        popupWindow = new PopupWindow(this);

        // Connect resize signal
        connect(popupWindow, &PopupWindow::widthChanged,
                this, &MainWindow::onPopupWidthChangedFromResize);
    }

    // Áp dụng theme hiện tại
    popupWindow->applyTheme();

    // Cập nhật nội dung và hiển thị popup
    popupWindow->setTexts(originalText, translatedText);
    popupWindow->setTimeout(appSettings.popupTimeout);
    popupWindow->setRememberPosition(appSettings.rememberPopupPosition);
    popupWindow->setPopupWidth(appSettings.popupWidth);
    popupWindow->show();



}

void MainWindow::saveSettings()
{
    // Dừng timer nếu đang chạy
    if (saveSettingsTimer->isActive()) {
        saveSettingsTimer->stop();
    }

    // Lưu các cài đặt vào QSettings
    settings->setValue("autoTranslateEnabled", appSettings.autoTranslateEnabled);
    settings->setValue("targetLanguage", appSettings.targetLanguage);
    settings->setValue("secondLanguage", appSettings.secondLanguage);
    settings->setValue("rememberPopupPosition", appSettings.rememberPopupPosition);
    settings->setValue("popupTimeout", appSettings.popupTimeout);
    settings->setValue("popupWidth", appSettings.popupWidth);
    settings->setValue("translateShortcutSequence", appSettings.translateShortcutSequence);
    settings->setValue("replaceShortcutSequence", appSettings.replaceShortcutSequence);
    settings->setValue("fontFamily", appSettings.fontFamily);
    settings->setValue("fontWeight", appSettings.fontWeight);
    settings->setValue("fontSize", appSettings.fontSize);

    // Lưu page hiện tại
    settings->setValue("currentPageIndex", ui->stackedWidget->currentIndex());

    // Đồng bộ với ổ đĩa
    settings->sync();


}

void MainWindow::loadSettings()
{
    // Tải cài đặt với giá trị mặc định nếu không tồn tại
    appSettings.autoTranslateEnabled = settings->value("autoTranslateEnabled", true).toBool();
    appSettings.targetLanguage = settings->value("targetLanguage", DEFAULT_TARGET_LANGUAGE).toString();
    appSettings.secondLanguage = settings->value("secondLanguage", DEFAULT_SECOND_LANGUAGE).toString();
    appSettings.rememberPopupPosition = settings->value("rememberPopupPosition", true).toBool();
    appSettings.popupTimeout = settings->value("popupTimeout", DEFAULT_POPUP_TIMEOUT).toInt();
    appSettings.popupWidth = settings->value("popupWidth", DEFAULT_POPUP_WIDTH).toInt();
    appSettings.translateShortcutSequence = settings->value("translateShortcutSequence", DEFAULT_TRANSLATE_SHORTCUT).toString();
    appSettings.replaceShortcutSequence = settings->value("replaceShortcutSequence", DEFAULT_REPLACE_SHORTCUT).toString();
    appSettings.fontFamily = settings->value("fontFamily", DEFAULT_FONT_FAMILY).toString();
    appSettings.fontWeight = settings->value("fontWeight", DEFAULT_FONT_WEIGHT).toString();
    appSettings.fontSize = settings->value("fontSize", DEFAULT_FONT_SIZE).toInt();

    // Tải page hiện tại (mặc định là page 0 - Dịch)
    int savedPageIndex = settings->value("currentPageIndex", 0).toInt();
    if (savedPageIndex >= 0 && savedPageIndex < ui->stackedWidget->count()) {
        ui->stackedWidget->setCurrentIndex(savedPageIndex);
        // Update button states
        updatePageButtonStates(savedPageIndex);
    }


}



void MainWindow::checkKeyboardTemplate()
{
    // Luôn khởi tạo phím chuẩn trước
    initializeStandardKeys();

    // Quét ngầm để kiểm tra có template phím đã học không (chỉ phím Fn)
    hasKeyboardTemplate = loadKeyboardTemplate();

    // **SYNC: Đồng bộ tất cả phím vào GlobalShortcut**
    GlobalShortcut::instance()->updateLearnedKeys(banPhimDaHoc);

    // Cập nhật hiển thị nút học
    updateLearnButtonVisibility();


}

void MainWindow::updateLearnButtonVisibility()
{
    if (hasKeyboardTemplate) {
        // Đã học thành công - đổi tên nút thành "Học lại phím Fn"
        ui->learnKeyboardButton->setText("Học lại phím Fn");
        ui->learnKeyboardButton->setVisible(true);
    } else {
        // Chưa học hoặc học thất bại - giữ tên "Học phím Fn"
        ui->learnKeyboardButton->setText("Học phím Fn");
        ui->learnKeyboardButton->setVisible(true);
    }

}

bool MainWindow::loadKeyboardTemplate()
{
    // Đọc template từ file
    return loadTemplateFromFile();
}

void MainWindow::saveKeyboardTemplate(const LearnedKeyboardTemplate &template_)
{


    // Xóa bản đồ cũ
    banPhimDaHoc.clear();

    // Khởi tạo mã phím Windows chuẩn (không cần học)
    initializeStandardKeys();

    // Lưu phím đã học (chỉ phím Fn) vào bản đồ
    for (const KeyLearningInfo &keyInfo : template_.learnedKeys) {
        banPhimDaHoc[keyInfo.keyName] = keyInfo.virtualKey;  // Qt Events code

    }

    // **SYNC: Cập nhật phím đặc biệt vào GlobalShortcut**
    GlobalShortcut::instance()->updateLearnedKeys(banPhimDaHoc);

    // **PERSIST: Lưu template vào file**
    saveTemplateToFile(template_);


}

void MainWindow::onLearnKeyboardClicked()
{


    // Disable chức năng dịch khi đang học phím
    isLearningKeyboard = true;


    // Tạo dialog học bàn phím
    auto dialog = new LearnKeyboardDialog(this);

    // Kết nối signals
    connect(dialog, &LearnKeyboardDialog::learningCompleted,
            this, &MainWindow::onLearnKeyboardCompleted);

    connect(dialog, &LearnKeyboardDialog::learningCancelled,
            this, &MainWindow::onLearnKeyboardCancelled);

    // Kết nối signal để gửi phím từ global hook đến dialog và lưu connection
    learnDialogConnection = connect(this, &MainWindow::globalKeyPressed,
                                   dialog, &LearnKeyboardDialog::onGlobalKeyPressed);

    // Hiển thị dialog modal
    dialog->show();
}

void MainWindow::onLearnKeyboardCompleted(const LearnedKeyboardTemplate &template_)
{


    // Kiểm tra xem có thực sự học được gì không
    if (isLearnedSuccessfully(template_)) {
        // Học thành công

        hasKeyboardTemplate = true;
        saveKeyboardTemplate(template_);

        // Thông báo thành công với text mới
        QMessageBox::information(this, "Thành công", "Lưu phím tắt thành công");
    } else {
        // Bỏ qua tất cả - học thất bại

        hasKeyboardTemplate = false;

        // Hiển thị dialog cảnh báo
        QMessageBox::warning(this, "Cảnh báo", "Bạn chưa học bàn phím");
    }

    // Cập nhật UI (tên nút)
    updateLearnButtonVisibility();

    // Re-enable chức năng dịch sau khi hoàn thành học
    isLearningKeyboard = false;


    // Disconnect signal để ngừng gửi global key events đến dialog đã đóng
    if (learnDialogConnection) {
        disconnect(learnDialogConnection);

    }
}

void MainWindow::onLearnKeyboardCancelled()
{


    // Re-enable chức năng dịch sau khi hủy học
    isLearningKeyboard = false;


    // Disconnect signal để ngừng gửi global key events đến dialog đã đóng
    if (learnDialogConnection) {
        disconnect(learnDialogConnection);

    }
}

bool MainWindow::isLearnedSuccessfully(const LearnedKeyboardTemplate &template_)
{
    // Kiểm tra xem có ít nhất 1 phím được học không (không quan tâm isWorking)
    int learnedKeysCount = template_.learnedKeys.size();



    // Trả về true nếu có ít nhất 1 phím được học (không bỏ qua tất cả)
    return learnedKeysCount > 0;
}



QSet<DWORD> MainWindow::phanTichPhimTat(const QString &chuoiPhimTat)
{
    QSet<DWORD> danhSachPhim;



    if (chuoiPhimTat.contains("+")) {
        // Trường hợp tổ hợp phím: "Fn+F1", "Ctrl+Shift+T"
        QStringList cacPhim = chuoiPhimTat.split("+");

        for (QString tenPhim : cacPhim) {
            tenPhim = tenPhim.trimmed(); // Xóa khoảng trắng
            if (banPhimDaHoc.contains(tenPhim)) {
                DWORD vk = banPhimDaHoc[tenPhim];
                danhSachPhim.insert(vk);

            } else {

            }
        }
    } else {
        // Trường hợp phím đơn: "F1", "Fn", "Space"
        QString tenPhim = chuoiPhimTat.trimmed();
        if (banPhimDaHoc.contains(tenPhim)) {
            DWORD vk = banPhimDaHoc[tenPhim];
            danhSachPhim.insert(vk);

        } else {

        }
    }


    return danhSachPhim;
}

bool MainWindow::kiemTraKhopPhimTat(const QSet<DWORD> &phimDangNhan, const QString &phimTatCauHinh)
{
    QSet<DWORD> phimCanThiet = phanTichPhimTat(phimTatCauHinh);



    // Kiểm tra exact match trước
    if (phimDangNhan == phimCanThiet) {

        return true;
    }

    // Kiểm tra với Left/Right modifier mapping
    QSet<DWORD> phimDangNhanMapped = phimDangNhan;

    // Map Left/Right modifiers về generic
    if (phimDangNhanMapped.contains(VK_LCONTROL)) {
        phimDangNhanMapped.remove(VK_LCONTROL);
        phimDangNhanMapped.insert(VK_CONTROL);
    }
    if (phimDangNhanMapped.contains(VK_RCONTROL)) {
        phimDangNhanMapped.remove(VK_RCONTROL);
        phimDangNhanMapped.insert(VK_CONTROL);
    }

    if (phimDangNhanMapped.contains(VK_LMENU)) {
        phimDangNhanMapped.remove(VK_LMENU);
        phimDangNhanMapped.insert(VK_MENU);
    }
    if (phimDangNhanMapped.contains(VK_RMENU)) {
        phimDangNhanMapped.remove(VK_RMENU);
        phimDangNhanMapped.insert(VK_MENU);
    }

    if (phimDangNhanMapped.contains(VK_LSHIFT)) {
        phimDangNhanMapped.remove(VK_LSHIFT);
        phimDangNhanMapped.insert(VK_SHIFT);
    }
    if (phimDangNhanMapped.contains(VK_RSHIFT)) {
        phimDangNhanMapped.remove(VK_RSHIFT);
        phimDangNhanMapped.insert(VK_SHIFT);
    }

    bool matchWithMapping = (phimDangNhanMapped == phimCanThiet);



    return matchWithMapping;
}

QString MainWindow::kiemTraPhimTatHopLe(const QString &chuoiPhimTat)
{
    if (chuoiPhimTat.isEmpty()) {
        return "Không được để trống";
    }

    QStringList cacPhim;
    if (chuoiPhimTat.contains("+")) {
        cacPhim = chuoiPhimTat.split("+");
    } else {
        cacPhim << chuoiPhimTat;
    }

    // Kiểm tra từng phím đã được học chưa
    for (QString tenPhim : cacPhim) {
        tenPhim = tenPhim.trimmed();
        if (!banPhimDaHoc.contains(tenPhim)) {
            return QString("Phím '%1' chưa được học").arg(tenPhim);
        }
    }

    return ""; // Hợp lệ
}

QStringList MainWindow::taoGoiYPhimTat()
{
    QStringList goiY;

    // Tất cả phím đơn có sẵn (bao gồm chuẩn + đã học)
    for (auto it = banPhimDaHoc.begin(); it != banPhimDaHoc.end(); ++it) {
        goiY << it.key();  // "F1", "F2", "Fn", "Ctrl", "A", "1", etc.
    }

    // Tổ hợp phổ biến với Fn (nếu đã học được phím Fn)
    if (banPhimDaHoc.contains("Fn")) {
        for (int i = 1; i <= 12; ++i) {
            QString phimF = QString("F%1").arg(i);
            if (banPhimDaHoc.contains(phimF)) {
                goiY << QString("Fn+%1").arg(phimF);  // "Fn+F1", "Fn+F2", ...
            }
        }

        // Thêm một số tổ hợp Fn phổ biến khác
        goiY << "Fn+Delete" << "Fn+Insert" << "Fn+Home" << "Fn+End";
    }

    // Tổ hợp với Ctrl, Shift, Alt
    QStringList modifiers = {"Ctrl", "Shift", "Alt"};
    for (const QString &mod : modifiers) {
        if (banPhimDaHoc.contains(mod)) {
            goiY << QString("%1+A").arg(mod) << QString("%1+Z").arg(mod);
            goiY << QString("%1+F1").arg(mod) << QString("%1+F4").arg(mod);
        }
    }


    return goiY;
}



void MainWindow::xuLyNhanPhim(DWORD maPhim)
{


    // Emit signal để các dialog khác có thể nhận
    emit globalKeyPressed(maPhim);

    // DISABLE chức năng dịch khi đang học phím
    if (isLearningKeyboard) {

        return;  // Không thực thi bất kỳ chức năng dịch nào khi đang học phím
    }

    phimDangNhan.insert(maPhim);



    // Kiểm tra xem có đang focus vào ô input phím tắt không
    QWidget *focusWidget = QApplication::focusWidget();
    if (focusWidget == ui->translateShortcutEdit || focusWidget == ui->replaceShortcutEdit) {

        return;  // Không thực thi phím tắt khi đang input
    }

    // Kiểm tra ngay lập tức cho phím đơn (đặc biệt là Fn)
    kiemTraToHopPhimNgayLapTuc();

    // Bắt đầu hoặc reset timer để kiểm tra tổ hợp (cho trường hợp multi-key)
    if (!bodemNhanDienToHop) {
        bodemNhanDienToHop = new QTimer(this);
        bodemNhanDienToHop->setSingleShot(true);
        connect(bodemNhanDienToHop, &QTimer::timeout, this, &MainWindow::kiemTraToHopPhim);
    }

    bodemNhanDienToHop->start(100); // Cửa sổ 100ms để nhận diện tổ hợp

}

void MainWindow::xuLyThaPhim(DWORD maPhim)
{
    phimDangNhan.remove(maPhim);
}

void MainWindow::kiemTraToHopPhim()
{
    if (phimDangNhan.isEmpty()) {

        return;
    }

    // Kiểm tra xem có đang focus vào ô input phím tắt không
    QWidget *focusWidget = QApplication::focusWidget();
    if (focusWidget == ui->translateShortcutEdit || focusWidget == ui->replaceShortcutEdit) {

        return;
    }



    // Kiểm tra phím tắt dịch
    if (!appSettings.translateShortcutSequence.isEmpty() &&
        kiemTraKhopPhimTat(phimDangNhan, appSettings.translateShortcutSequence)) {

        translateSelectedText();
        return;
    }

    // Kiểm tra phím tắt thay thế
    if (!appSettings.replaceShortcutSequence.isEmpty() &&
        kiemTraKhopPhimTat(phimDangNhan, appSettings.replaceShortcutSequence)) {

        translateAndReplaceSelectedText();
        return;
    }


}

void MainWindow::kiemTraToHopPhimNgayLapTuc()
{
    if (phimDangNhan.isEmpty()) {
        return;
    }

    // Kiểm tra xem có đang focus vào ô input phím tắt không
    QWidget *focusWidget = QApplication::focusWidget();
    if (focusWidget == ui->translateShortcutEdit || focusWidget == ui->replaceShortcutEdit) {

        return;
    }



    // Kiểm tra phím tắt dịch
    if (!appSettings.translateShortcutSequence.isEmpty() &&
        kiemTraKhopPhimTat(phimDangNhan, appSettings.translateShortcutSequence)) {

        translateSelectedText();
        return;
    }

    // Kiểm tra phím tắt thay thế
    if (!appSettings.replaceShortcutSequence.isEmpty() &&
        kiemTraKhopPhimTat(phimDangNhan, appSettings.replaceShortcutSequence)) {

        translateAndReplaceSelectedText();
        return;
    }


}



void MainWindow::initializeStandardKeys()
{


    // Function Keys F1-F12 (Windows VK codes)
    banPhimDaHoc["F1"] = VK_F1;     // 0x70
    banPhimDaHoc["F2"] = VK_F2;     // 0x71
    banPhimDaHoc["F3"] = VK_F3;     // 0x72
    banPhimDaHoc["F4"] = VK_F4;     // 0x73
    banPhimDaHoc["F5"] = VK_F5;     // 0x74
    banPhimDaHoc["F6"] = VK_F6;     // 0x75
    banPhimDaHoc["F7"] = VK_F7;     // 0x76
    banPhimDaHoc["F8"] = VK_F8;     // 0x77
    banPhimDaHoc["F9"] = VK_F9;     // 0x78
    banPhimDaHoc["F10"] = VK_F10;   // 0x79
    banPhimDaHoc["F11"] = VK_F11;   // 0x7A
    banPhimDaHoc["F12"] = VK_F12;   // 0x7B

    // Modifier Keys - Hỗ trợ cả Left/Right variants
    banPhimDaHoc["Ctrl"] = VK_CONTROL;      // 0x11 (generic)
    banPhimDaHoc["LCtrl"] = VK_LCONTROL;    // 0xA2 (left)
    banPhimDaHoc["RCtrl"] = VK_RCONTROL;    // 0xA3 (right)

    banPhimDaHoc["Shift"] = VK_SHIFT;       // 0x10 (generic)
    banPhimDaHoc["LShift"] = VK_LSHIFT;     // 0xA0 (left)
    banPhimDaHoc["RShift"] = VK_RSHIFT;     // 0xA1 (right)

    banPhimDaHoc["Alt"] = VK_MENU;          // 0x12 (generic)
    banPhimDaHoc["LAlt"] = VK_LMENU;        // 0xA4 (left)
    banPhimDaHoc["RAlt"] = VK_RMENU;        // 0xA5 (right)

    banPhimDaHoc["Win"] = VK_LWIN;          // 0x5B (left win key)

    // Navigation Keys
    banPhimDaHoc["Insert"] = VK_INSERT;     // 0x2D
    banPhimDaHoc["Delete"] = VK_DELETE;     // 0x2E
    banPhimDaHoc["Home"] = VK_HOME;         // 0x24
    banPhimDaHoc["End"] = VK_END;           // 0x23
    banPhimDaHoc["PageUp"] = VK_PRIOR;      // 0x21
    banPhimDaHoc["PageDown"] = VK_NEXT;     // 0x22

    // Arrow Keys
    banPhimDaHoc["ArrowUp"] = VK_UP;        // 0x26
    banPhimDaHoc["ArrowDown"] = VK_DOWN;    // 0x28
    banPhimDaHoc["ArrowLeft"] = VK_LEFT;    // 0x25
    banPhimDaHoc["ArrowRight"] = VK_RIGHT;  // 0x27

    // Basic Keys
    banPhimDaHoc["Space"] = VK_SPACE;       // 0x20
    banPhimDaHoc["Enter"] = VK_RETURN;      // 0x0D
    banPhimDaHoc["Tab"] = VK_TAB;           // 0x09
    banPhimDaHoc["Escape"] = VK_ESCAPE;     // 0x1B

    // Letter Keys A-Z
    for (int i = 0; i < 26; ++i) {
        QString letter = QString(QChar('A' + i));
        banPhimDaHoc[letter] = 'A' + i;     // VK_A = 0x41, VK_B = 0x42, etc.
    }

    // Number Keys 0-9
    for (int i = 0; i <= 9; ++i) {
        QString number = QString::number(i);
        banPhimDaHoc[number] = '0' + i;     // VK_0 = 0x30, VK_1 = 0x31, etc.
    }


}



void MainWindow::saveTemplateToFile(const LearnedKeyboardTemplate &template_)
{
    QString filePath = QStandardPaths::writableLocation(QStandardPaths::AppDataLocation) + "/keyboard_template.dat";

    // Tạo thư mục nếu chưa có
    QDir dir(QStandardPaths::writableLocation(QStandardPaths::AppDataLocation));
    if (!dir.exists()) {
        dir.mkpath(".");
    }

    QFile file(filePath);
    if (file.open(QIODevice::WriteOnly)) {
        QDataStream out(&file);
        out.setVersion(QDataStream::Qt_5_15);

        // Lưu header
        out << QString("KEYBOARD_TEMPLATE_V2");  // Version 2 - Qt Events Only

        // Lưu template info
        out << template_.machineModel;
        out << template_.templateName;
        out << template_.createdTime;

        // Lưu số lượng phím đã học
        out << (qint32)template_.learnedKeys.size();

        // Lưu từng phím đã học
        for (const KeyLearningInfo &keyInfo : template_.learnedKeys) {
            out << keyInfo.keyName;
            out << (quint32)keyInfo.virtualKey;
            out << (quint32)keyInfo.scanCode;
            out << keyInfo.withCtrl;
            out << keyInfo.withShift;
            out << keyInfo.withAlt;
            out << keyInfo.withWin;
            out << keyInfo.isWorking;
            out << keyInfo.timestamp;
        }

        file.close();

    } else {

    }
}

bool MainWindow::loadTemplateFromFile()
{
    QString filePath = QStandardPaths::writableLocation(QStandardPaths::AppDataLocation) + "/keyboard_template.dat";

    QFile file(filePath);
    if (!file.exists()) {

        return false;
    }

    if (file.open(QIODevice::ReadOnly)) {
        QDataStream in(&file);
        in.setVersion(QDataStream::Qt_5_15);

        // Đọc header
        QString header;
        in >> header;
        if (header != "KEYBOARD_TEMPLATE_V2") {

            return false;
        }

        // Đọc template info
        LearnedKeyboardTemplate template_;
        in >> template_.machineModel;
        in >> template_.templateName;
        in >> template_.createdTime;

        // Đọc số lượng phím
        qint32 keyCount;
        in >> keyCount;

        // Đọc từng phím
        template_.learnedKeys.clear();
        for (int i = 0; i < keyCount; ++i) {
            KeyLearningInfo keyInfo;
            quint32 vk, scan;

            in >> keyInfo.keyName;
            in >> vk; keyInfo.virtualKey = vk;
            in >> scan; keyInfo.scanCode = scan;
            in >> keyInfo.withCtrl;
            in >> keyInfo.withShift;
            in >> keyInfo.withAlt;
            in >> keyInfo.withWin;
            in >> keyInfo.isWorking;
            in >> keyInfo.timestamp;

            template_.learnedKeys.append(keyInfo);
        }

        file.close();

        // Load vào banPhimDaHoc
        for (const KeyLearningInfo &keyInfo : template_.learnedKeys) {
            banPhimDaHoc[keyInfo.keyName] = keyInfo.virtualKey;

        }


        return true;
    } else {

        return false;
    }
}

void MainWindow::onGlobalKeyPressedForShortcutEdit(DWORD virtualKey)
{
    // Chỉ xử lý phím Fn (VK: 255) cho QKeySequenceEdit
    if (virtualKey != 255) {
        return;
    }

    // Kiểm tra xem có QKeySequenceEdit nào đang có focus không
    QWidget *focusWidget = QApplication::focusWidget();
    QKeySequenceEdit *shortcutEdit = qobject_cast<QKeySequenceEdit*>(focusWidget);

    if (shortcutEdit) {


        // Sử dụng custom method để set "Fn"
        setCustomKeySequence(shortcutEdit, "Fn");

        // Lưu "Fn" vào settings
        QString fnSequence = "Fn";

        if (shortcutEdit == ui->translateShortcutEdit) {
            appSettings.translateShortcutSequence = fnSequence;

        } else if (shortcutEdit == ui->replaceShortcutEdit) {
            appSettings.replaceShortcutSequence = fnSequence;

        }

        // Lưu settings
        saveSettingsTimer->start(1000);
    }
}




bool MainWindow::eventFilter(QObject *watched, QEvent *event)
{
    // Xử lý QKeySequenceEdit focus issues
    if (QKeySequenceEdit *keyEdit = qobject_cast<QKeySequenceEdit*>(watched)) {
        if (event->type() == QEvent::MouseButtonPress) {


            // Clear widget và reset để sẵn sàng nhập
            keyEdit->clear();
            keyEdit->setStyleSheet(""); // Reset stylesheet
            keyEdit->setProperty("actualSequence", ""); // Clear property

            // Hide overlays
            if (keyEdit == ui->translateShortcutEdit && translateShortcutOverlay) {
                translateShortcutOverlay->hide();
            }
            if (keyEdit == ui->replaceShortcutEdit && replaceShortcutOverlay) {
                replaceShortcutOverlay->hide();
            }

            keyEdit->setFocus();
            return false; // Let Qt handle the rest
        }
    }

    return QMainWindow::eventFilter(watched, event);
}

// Override mousePressEvent để xử lý click ra ngoài ô input và title bar dragging
void MainWindow::mousePressEvent(QMouseEvent *event)
{
    // Handle title bar dragging first
    if (event->button() == Qt::LeftButton) {
        // Check if click is on title bar area (first 32 pixels of window height)
        if (event->pos().y() <= 32) {
            // Check if click is not on buttons
            QWidget *clickedWidget = childAt(event->pos());
            if (clickedWidget != ui->userButton &&
                clickedWidget != ui->infoButton &&
                clickedWidget != ui->themeDropdownButton &&
                clickedWidget != ui->minimizeButton &&
                clickedWidget != ui->closeButton) {

                isDragging = true;
                dragPosition = event->globalPosition().toPoint() - frameGeometry().topLeft();

                event->accept();
                return;
            }
        }
    }

    // Lấy widget hiện tại đang có focus
    QWidget *focusWidget = QApplication::focusWidget();

    // Kiểm tra xem có phải QSpinBox đang focus không
    if (QSpinBox *spinBox = qobject_cast<QSpinBox*>(focusWidget)) {
        // Lấy vị trí click
        QPoint clickPos = event->pos();

        // Chuyển đổi tọa độ để kiểm tra xem click có nằm trong ô input không
        QRect spinBoxRect = spinBox->geometry();
        QWidget *spinBoxParent = spinBox->parentWidget();

        // Chuyển đổi tọa độ từ MainWindow sang parent của QSpinBox
        QPoint relativePos = clickPos;
        if (spinBoxParent) {
            relativePos = spinBoxParent->mapFromGlobal(this->mapToGlobal(clickPos));
        }

        // Nếu click KHÔNG nằm trong ô input → clearFocus và áp dụng thay đổi
        if (!spinBoxRect.contains(relativePos)) {


            // Trigger editingFinished manually để áp dụng thay đổi
            if (spinBox == ui->popupWidthSpin) {
                validateAndApplyPopupWidth();
            } else if (spinBox == ui->popupTimeoutSpin) {
                onPopupTimeoutChanged(ui->popupTimeoutSpin->value());
            }

            // Clear focus
            spinBox->clearFocus();
        }
    }
    // Kiểm tra xem có phải QKeySequenceEdit đang focus không
    else if (QKeySequenceEdit *keyEdit = qobject_cast<QKeySequenceEdit*>(focusWidget)) {
        // Lấy vị trí click
        QPoint clickPos = event->pos();

        // Chuyển đổi tọa độ để kiểm tra xem click có nằm trong ô input không
        QRect editRect = keyEdit->geometry();
        QWidget *editParent = keyEdit->parentWidget();

        // Chuyển đổi tọa độ từ MainWindow sang parent của QKeySequenceEdit
        QPoint relativePos = clickPos;
        if (editParent) {
            relativePos = editParent->mapFromGlobal(this->mapToGlobal(clickPos));
        }

        // Nếu click KHÔNG nằm trong ô input → clearFocus và áp dụng thay đổi
        if (!editRect.contains(relativePos)) {


            // Trigger editingFinished manually để áp dụng thay đổi
            if (keyEdit == ui->translateShortcutEdit) {
                onTranslateShortcutChanged(ui->translateShortcutEdit->keySequence().toString());
            } else if (keyEdit == ui->replaceShortcutEdit) {
                onReplaceShortcutChanged(ui->replaceShortcutEdit->keySequence().toString());
            }

            // Clear focus
            keyEdit->clearFocus();
        }
    }

    // Gọi implementation gốc
    QMainWindow::mousePressEvent(event);
}

void MainWindow::mouseMoveEvent(QMouseEvent *event)
{
    // Handle title bar dragging
    if (event->buttons() & Qt::LeftButton && isDragging) {
        QPoint newPos = event->globalPosition().toPoint() - dragPosition;
        move(newPos);
        // Log được chuyển sang mouseReleaseEvent để tránh spam
        event->accept();
        return;
    }

    // Gọi implementation gốc
    QMainWindow::mouseMoveEvent(event);
}

void MainWindow::mouseReleaseEvent(QMouseEvent *event)
{
    // Stop dragging
    if (event->button() == Qt::LeftButton && isDragging) {
        isDragging = false;
        // Log vị trí cuối cùng khi nhả chuột




        event->accept();
        return;
    }

    // Gọi implementation gốc
    QMainWindow::mouseReleaseEvent(event);
}



void MainWindow::setupCustomTitleBar()
{


    // Connect button signals
    connect(ui->userButton, &QPushButton::clicked, this, &MainWindow::onUserButtonClicked);
    connect(ui->infoButton, &QPushButton::clicked, this, &MainWindow::onInfoButtonClicked);
    connect(ui->themeDropdownButton, &QPushButton::clicked, this, &MainWindow::toggleTheme);
    connect(ui->minimizeButton, &QPushButton::clicked, this, &MainWindow::onMinimizeClicked);
    connect(ui->closeButton, &QPushButton::clicked, this, &MainWindow::onCloseClicked);

    // Apply default theme (light) using ThemeManager - no auto theme
    ThemeManager::instance()->applyTheme("light");

    // Apply MainWindow styling manually since global CSS is disabled
    applyMainWindowTheme();

    // Setup native widgets (1old style approach)
    setupNativeWidgets();

    // Connect to theme changes
    connect(ThemeManager::instance(), &ThemeManager::themeChanged, this, &MainWindow::applyMainWindowTheme);

    // Add hover effects to title bar buttons
    setupTitleBarHoverEffects();

    updateThemeIcon();


}

void MainWindow::toggleTheme()
{
    // Toggle between light and dark theme (no auto theme)
    QString currentTheme = ThemeManager::instance()->currentThemeString();



    if (currentTheme == "dark") {
        // Switch to light theme
        ThemeManager::instance()->applyTheme("light");

    } else {
        // Switch to dark theme (covers "light" and "auto" cases)
        ThemeManager::instance()->applyTheme("dark");

    }

    // Apply optimized theme update
    performOptimizedThemeUpdate();
}

void MainWindow::onMinimizeClicked()
{

    this->showMinimized();
}

void MainWindow::onCloseClicked()
{
    // Kiểm tra login status trước khi quyết định hành động
    if (m_isLoggedIn) {
        // Đã đăng nhập → hide to system tray (nếu có)
        if (m_systemTrayIcon && m_systemTrayIcon->isVisible()) {
            hideToSystemTray();
        } else {
            // Không có system tray, close bình thường
            this->close();
        }
    } else {
        // Chưa đăng nhập → tắt app hoàn toàn
        this->close();
    }
}

void MainWindow::setupTitleBarHoverEffects()
{
    // Get theme-specific colors
    bool isDark = ThemeManager::instance()->isDarkMode();
    QString hoverBgColor = isDark ? "#404040" : "#e5e5e5";
    QString textColor = isDark ? "#ffffff" : "#000000";

    // Set theme-appropriate icons for minimize and close buttons
    QString minimizeIconPath = isDark ? ":/icon/minimize-dark.png" : ":/icon/minimize-light.png";
    QString closeIconPath = isDark ? ":/icon/close-dark.png" : ":/icon/close-light.png";

    ui->minimizeButton->setIcon(QIcon(minimizeIconPath));
    ui->minimizeButton->setIconSize(QSize(12, 12));
    ui->minimizeButton->setText(""); // Remove text

    ui->closeButton->setIcon(QIcon(closeIconPath));
    ui->closeButton->setIconSize(QSize(12, 12));
    ui->closeButton->setText(""); // Remove text

    // Add hover effects with lift and background for theme/user/minimize buttons
    QString normalHoverStyle = QString(
        "QPushButton {"
        "    background-color: transparent;"
        "    border: none;"
        "    margin-top: 2px;"
        "    margin-bottom: 2px;"
        "    border-radius: 4px;"
        "}"
        "QPushButton:hover {"
        "    background-color: %1;"
        "    border: none;"
        "    margin-top: 0px;"
        "    margin-bottom: 4px;"
        "}"
    ).arg(hoverBgColor);

    // Close button has special red hover
    QString closeHoverStyle = QString(
        "QPushButton {"
        "    background-color: transparent;"
        "    border: none;"
        "    margin-top: 2px;"
        "    margin-bottom: 2px;"
        "    border-radius: 4px;"
        "}"
        "QPushButton:hover {"
        "    background-color: #e81123;"
        "    border: none;"
        "    margin-top: 0px;"
        "    margin-bottom: 4px;"
        "}"
    );

    ui->infoButton->setStyleSheet(normalHoverStyle);
    ui->themeDropdownButton->setStyleSheet(normalHoverStyle);
    ui->userButton->setStyleSheet(normalHoverStyle);
    ui->minimizeButton->setStyleSheet(normalHoverStyle);
    ui->closeButton->setStyleSheet(closeHoverStyle);


}

void MainWindow::updateThemeIcon()
{
    // Update theme toggle button icon based on current theme (light/dark only)
    QString currentTheme = ThemeManager::instance()->currentThemeString();

    if (currentTheme == "dark") {
        // Show dark theme icon when in dark mode
        QString iconPath = ":/icon/dark-them.png";
        QIcon darkIcon(iconPath);
        ui->themeDropdownButton->setIcon(darkIcon);
        ui->themeDropdownButton->setIconSize(QSize(12, 12));
        ui->themeDropdownButton->setText(""); // Remove emoji text
        ui->themeDropdownButton->setToolTip("Chuyển sang chủ đề sáng");
    } else {
        // Show light theme icon when in light mode (covers "light" and "auto" cases)
        QString iconPath = ":/icon/light-them.png";
        QIcon lightIcon(iconPath);
        ui->themeDropdownButton->setIcon(lightIcon);
        ui->themeDropdownButton->setIconSize(QSize(12, 12));
        ui->themeDropdownButton->setText(""); // Remove emoji text
        ui->themeDropdownButton->setToolTip("Chuyển sang chủ đề tối");
    }



    // Update minimize and close button icons for current theme
    setupTitleBarHoverEffects();
}

void MainWindow::setupAppIcon()
{
    // Setup app icon cho title bar, taskbar và system tray
    QString iconPath = ":/icon/autotrans.ico";
    QIcon appIcon(iconPath);

    if (!appIcon.isNull()) {
        // Set icon cho main window (taskbar)
        setWindowIcon(appIcon);

        // Set icon cho application (fallback cho system-wide usage)
        QApplication::setWindowIcon(appIcon);

        // Add icon to custom title bar - create separate QLabel for icon
        if (ui->titleLabel && ui->titleBarLayout) {
            // Create icon label if not exists
            if (!m_titleIconLabel) {
                m_titleIconLabel = new QLabel(this);
                m_titleIconLabel->setFixedSize(16, 16);
                m_titleIconLabel->setScaledContents(true);

                // Insert icon label before title label in layout
                ui->titleBarLayout->insertWidget(0, m_titleIconLabel);
            }

            // Set icon pixmap
            QPixmap iconPixmap = appIcon.pixmap(16, 16);
            m_titleIconLabel->setPixmap(iconPixmap);

            // Add spacing between icon and text
            ui->titleLabel->setStyleSheet("QLabel { margin-left: 3px; }");
        }
    }
}

void MainWindow::setupNativeWidgets()
{


    // Find all form control widgets and setup native styling
    QList<QWidget*> widgets = findChildren<QWidget*>();

    for (QWidget* widget : widgets) {
        // Skip title bar buttons, navigation buttons, learn keyboard button, and special widgets
        if (widget->objectName().contains("Button") &&
            (widget->objectName().contains("theme") ||
             widget->objectName().contains("minimize") ||
             widget->objectName().contains("close") ||
             widget->objectName().contains("PageButton") ||
             widget->objectName().contains("learnKeyboard"))) {
            continue;
        }

        // Setup standardized Fusion styling for form controls
        if (qobject_cast<QCheckBox*>(widget) ||
            qobject_cast<QComboBox*>(widget) ||
            qobject_cast<QLineEdit*>(widget) ||
            qobject_cast<QSpinBox*>(widget) ||
            qobject_cast<QKeySequenceEdit*>(widget) ||
            qobject_cast<QPushButton*>(widget) ||
            qobject_cast<QTextEdit*>(widget)) {

            // Phase 3: Standardized form control setup
            ThemeManager::instance()->setupNativeWidget(widget);

            // Ensure no individual CSS overrides conflict with Fusion style
            if (!widget->objectName().contains("Button") ||
                (!widget->objectName().contains("theme") &&
                 !widget->objectName().contains("minimize") &&
                 !widget->objectName().contains("close") &&
                 !widget->objectName().contains("user"))) {
                widget->setStyleSheet(""); // Clear any individual styling
            }
        }
    }


}

void MainWindow::applyMainWindowTheme()
{
    // Apply MainWindow styling using ThemeManager CSS
    QString mainWindowCSS = ThemeManager::instance()->getMainWindowCSS();
    this->setStyleSheet(mainWindowCSS);
}

void MainWindow::performOptimizedThemeUpdate()
{
    // Phase 5: Optimized theme update with batched operations


    // Disable updates during theme change for better performance
    this->setUpdatesEnabled(false);

    // Batch all theme-related updates
    updateThemeIcon();
    applyMainWindowTheme();
    setupPageButtonStyling();
    applyLoginStyleToLearnButton(); // Re-apply learn button style after theme change

    // Re-enable updates and force single repaint
    this->setUpdatesEnabled(true);
    this->update();

    // Phase 5: Enhanced memory optimization
    ThemeManager::instance()->performMemoryOptimization();


}

void MainWindow::applyLoginStyleToLearnButton()
{
    // Apply login button style to learn keyboard button
    // Style giống nút đăng nhập: primary color, responsive height, giữ nguyên width

    if (!ui->learnKeyboardButton) return;

    // Get centralized colors from ThemeManager (same as login button)
    QString primaryColor = ThemeManager::instance()->getPrimaryButtonColor().name();
    QString textColor = "#ffffff"; // White text like login button

    // Get responsive height (same as login button)
    int responsiveHeight = ThemeManager::instance()->getResponsiveButtonHeight();

    // Apply styling - giống nút đăng nhập nhưng giữ nguyên width
    QString buttonStyle = QString(
        "QPushButton {"
        "    background-color: %1;"
        "    color: %2;"
        "    border: none;"
        "    border-radius: 4px;"
        "    font-weight: bold;"
        "    font-size: 12px;"
        "    height: %3px;"  // Responsive height like login button
        "}"
        "QPushButton:hover {"
        "    background-color: #106ebe;"  // Darker blue on hover
        "}"
        "QPushButton:pressed {"
        "    background-color: #005a9e;"  // Even darker when pressed
        "}"
        "QPushButton:disabled {"
        "    background-color: #cccccc;"
        "    color: #666666;"
        "}"
    ).arg(primaryColor, textColor).arg(responsiveHeight);

    ui->learnKeyboardButton->setStyleSheet(buttonStyle);

    // Force update to override any previous styling
    ui->learnKeyboardButton->update();


}

void MainWindow::applyWindowsRounding()
{
#ifdef Q_OS_WIN
    // Try to apply Windows 11 rounded corners using DWM API
    HWND hwnd = reinterpret_cast<HWND>(winId());
    if (hwnd) {
        // Define the corner preference enum values
        enum DWM_WINDOW_CORNER_PREFERENCE {
            DWMWCP_DEFAULT = 0,
            DWMWCP_DONOTROUND = 1,
            DWMWCP_ROUND = 2,
            DWMWCP_ROUNDSMALL = 3
        };

        // Set rounded corners
        DWM_WINDOW_CORNER_PREFERENCE preference = DWMWCP_ROUND;
        HRESULT hr = DwmSetWindowAttribute(hwnd,
                                         33, // DWMWA_WINDOW_CORNER_PREFERENCE
                                         &preference,
                                         sizeof(preference));

        if (SUCCEEDED(hr)) {

        } else {

        }
    }
#else

#endif
}

// Page Navigation Methods
void MainWindow::onTranslatePageClicked()
{
    ui->stackedWidget->setCurrentIndex(0);
    updatePageButtonStates(0);

    // Save current page
    QSettings *settings = new QSettings(QSettings::IniFormat, QSettings::UserScope, "autoTrans", "settings");
    settings->setValue("currentPageIndex", 0);
    delete settings;
}

void MainWindow::onInterfacePageClicked()
{
    ui->stackedWidget->setCurrentIndex(1);
    updatePageButtonStates(1);

    // Save current page
    QSettings *settings = new QSettings(QSettings::IniFormat, QSettings::UserScope, "autoTrans", "settings");
    settings->setValue("currentPageIndex", 1);
    delete settings;
}

void MainWindow::onPopupPageClicked()
{
    ui->stackedWidget->setCurrentIndex(2);
    updatePageButtonStates(2);

    // Save current page
    QSettings *settings = new QSettings(QSettings::IniFormat, QSettings::UserScope, "autoTrans", "settings");
    settings->setValue("currentPageIndex", 2);
    delete settings;
}

void MainWindow::onShortcutPageClicked()
{
    ui->stackedWidget->setCurrentIndex(3);
    updatePageButtonStates(3);

    // Save current page
    QSettings *settings = new QSettings(QSettings::IniFormat, QSettings::UserScope, "autoTrans", "settings");
    settings->setValue("currentPageIndex", 3);
    delete settings;
}

void MainWindow::onSystemPageClicked()
{
    ui->stackedWidget->setCurrentIndex(4);
    updatePageButtonStates(4);

    // Save current page
    QSettings *settings = new QSettings(QSettings::IniFormat, QSettings::UserScope, "autoTrans", "settings");
    settings->setValue("currentPageIndex", 4);
    delete settings;
}

void MainWindow::updatePageButtonStates(int currentIndex)
{
    // Reset all buttons to unchecked
    ui->translatePageButton->setChecked(false);
    ui->interfacePageButton->setChecked(false);
    ui->popupPageButton->setChecked(false);
    ui->shortcutPageButton->setChecked(false);
    ui->systemPageButton->setChecked(false);

    // Set current button as checked
    switch(currentIndex) {
        case 0:
            ui->translatePageButton->setChecked(true);
            break;
        case 1:
            ui->interfacePageButton->setChecked(true);
            break;
        case 2:
            ui->popupPageButton->setChecked(true);
            break;
        case 3:
            ui->shortcutPageButton->setChecked(true);
            break;
        case 4:
            ui->systemPageButton->setChecked(true);
            break;
    }
}



bool MainWindow::isPlainTextOnly() const
{
    const QMimeData *mimeData = clipboard->mimeData();
    if (!mimeData) {

        return false;
    }

    // Phải có text/plain format
    if (!mimeData->hasText()) {

        return false;
    }

    // Lấy tất cả formats có trong clipboard
    QStringList formats = mimeData->formats();


    // Kiểm tra có text/plain format không
    bool hasPlainText = false;
    for (const QString &format : formats) {
        if (format.startsWith("text/plain")) {
            hasPlainText = true;
            break;
        }
    }

    if (!hasPlainText) {

        return false;
    }

    // Danh sách formats được phép (bao gồm browser formats)
    QStringList allowedFormats = {
        "text/plain",           // Plain text
        "text/html",            // Browser HTML (OK if has text/plain)
        "text/uri-list",        // URLs (sometimes with text)
        "application/x-qt-image" // Qt internal
    };

    // Kiểm tra formats không được phép (reject binary/image data)
    QStringList blockedPrefixes = {
        "image/",               // Images
        "application/octet-stream", // Binary files
        "application/x-moz-file",   // Firefox files
        "application/x-kde4-urilist" // KDE files
    };

    for (const QString &format : formats) {
        // Skip allowed formats
        bool isAllowed = false;
        for (const QString &allowed : allowedFormats) {
            if (format == allowed || format.startsWith(allowed)) {
                isAllowed = true;
                break;
            }
        }

        if (isAllowed) continue;

        // Check blocked formats
        bool isBlocked = false;
        for (const QString &blocked : blockedPrefixes) {
            if (format.startsWith(blocked)) {
                isBlocked = true;
                break;
            }
        }

        if (isBlocked) {

            return false;
        }

        // Unknown format - log but allow (conservative approach)

    }


    return true;
}



void MainWindow::setClipboardMonitoringEnabled(bool enabled)
{
    if (enabled) {
        // Connect clipboard signal
        connect(clipboard, &QClipboard::dataChanged, this, &MainWindow::onClipboardChanged);

    } else {
        // Disconnect clipboard signal
        disconnect(clipboard, &QClipboard::dataChanged, this, &MainWindow::onClipboardChanged);

    }
}



bool MainWindow::isTranslatableContent(const QString &text) const
{
    QString trimmedText = text.trimmed();

    // 1. MINIMUM LENGTH CHECK ONLY
    if (trimmedText.length() < 2) {

        return false;
    }

    // 2. URL DETECTION
    QRegularExpression urlPattern(R"((https?|ftp)://[^\s]+|www\.[^\s]+|[^\s]+\.com[^\s]*|[^\s]+\.org[^\s]*|[^\s]+\.net[^\s]*)",
                                 QRegularExpression::CaseInsensitiveOption);
    if (urlPattern.match(trimmedText).hasMatch()) {

        return false;
    }

    // 3. FILE PATH DETECTION
    QRegularExpression pathPattern(R"([A-Za-z]:\\[^<>:"|?*\n]+|/[^<>:"|?*\n\s]+/[^<>:"|?*\n\s]*|\\\\[^<>:"|?*\n]+)");
    if (pathPattern.match(trimmedText).hasMatch()) {

        return false;
    }

    // 4. EMAIL DETECTION
    QRegularExpression emailPattern(R"([a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,})");
    if (emailPattern.match(trimmedText).hasMatch()) {

        return false;
    }

    // 5. PURE NUMBERS DETECTION (including phone, IDs)
    QRegularExpression numberPattern(R"(^[\d\s+()-._]+$)");
    if (numberPattern.match(trimmedText).hasMatch()) {

        return false;
    }

    // 6. CODE-LIKE PATTERN DETECTION
    // Check for programming syntax indicators
    QStringList codeIndicators = {"{", "}", ";", "function", "var", "const", "let", "import", "export",
                                 "class", "def", "if (", "for (", "while (", "<?", "?>", "<script", "</script"};

    for (const QString &indicator : codeIndicators) {
        if (trimmedText.contains(indicator, Qt::CaseInsensitive)) {

            return false;
        }
    }

    // 7. HIGH SPECIAL CHAR RATIO (likely not natural text)
    int totalChars = trimmedText.length();
    int specialChars = 0;
    for (const QChar &ch : trimmedText) {
        if (!ch.isLetter() && !ch.isSpace() && !ch.isPunct()) {
            specialChars++;
        }
    }

    double specialRatio = (double)specialChars / totalChars;
    if (specialRatio > 0.3) { // More than 30% special chars

        return false;
    }

    // 8. PASSED ALL CHECKS - TRANSLATABLE

    return true;
}



QStringList MainWindow::splitTextIntoChunks(const QString &text) const
{
    QStringList chunks;
    const int targetSize = 4000;        // Target chunk size
    const int minSize = 2000;           // Minimum acceptable chunk
    const int maxSize = 4800;           // Hard limit (buffer from 5000)

    int start = 0;
    int textLength = text.length();



    while (start < textLength) {
        int end = start + targetSize;

        if (end >= textLength) {
            // Last chunk - take everything remaining
            QString lastChunk = text.mid(start).trimmed();
            if (!lastChunk.isEmpty()) {
                chunks.append(lastChunk);

            }
            break;
        }

        // Find best break point between start and end
        int breakPoint = findBestBreakPoint(text, start, end);

        // Ensure minimum chunk size
        if (breakPoint - start < minSize && start + minSize < textLength) {
            breakPoint = start + minSize;

        }

        // Ensure maximum chunk size
        if (breakPoint - start > maxSize) {
            breakPoint = start + maxSize;

        }

        QString chunk = text.mid(start, breakPoint - start).trimmed();
        if (!chunk.isEmpty()) {
            chunks.append(chunk);

        }

        start = breakPoint;
    }


    return chunks;
}

int MainWindow::findBestBreakPoint(const QString &text, int start, int maxEnd) const
{
    // Search window: look back 500 chars from target end
    int searchStart = qMax(start + 2000, maxEnd - 500);  // Don't go below minimum
    int searchEnd = maxEnd;



    // Priority 1: Paragraph break (double newline)
    for (int i = searchEnd - 2; i >= searchStart; i--) {
        if (text.mid(i, 2) == "\n\n") {

            return i + 2;
        }
    }

    // Priority 2: Sentence endings
    QStringList sentenceEnders = {". ", "? ", "! "};
    for (int i = searchEnd - 2; i >= searchStart; i--) {
        for (const QString &ender : sentenceEnders) {
            if (text.mid(i, ender.length()) == ender) {

                return i + ender.length();
            }
        }
    }

    // Priority 3: Single newline
    for (int i = searchEnd - 1; i >= searchStart; i--) {
        if (text[i] == '\n') {

            return i + 1;
        }
    }

    // Priority 4: Word boundary (space)
    for (int i = searchEnd - 1; i >= searchStart; i--) {
        if (text[i] == ' ') {

            return i + 1;
        }
    }

    // Fallback: hard cut at maxEnd

    return maxEnd;
}

void MainWindow::translateTextChunks(const QStringList &chunks, const QString &sourceLanguage, const QString &targetLanguage)
{
    // Initialize chunk state
    chunkState.translatedChunks.clear();
    chunkState.translatedChunks.resize(chunks.size());
    chunkState.completedChunks = 0;
    chunkState.totalChunks = chunks.size();
    chunkState.isChunkedTranslation = true;
    chunkState.originalText = currentRequest.originalText;
    chunkState.sourceLanguage = sourceLanguage;
    chunkState.targetLanguage = targetLanguage;



    // Start translating chunks sequentially
    for (int i = 0; i < chunks.size(); i++) {
        translateSingleChunk(chunks[i], i, sourceLanguage, targetLanguage);
    }
}

void MainWindow::translateSingleChunk(const QString &chunk, int chunkIndex, const QString &sourceLanguage, const QString &targetLanguage)
{


    // Use same API as single translation
    QUrl url("https://translate.googleapis.com/translate_a/single");
    QUrlQuery query;

    query.addQueryItem("client", "gtx");
    query.addQueryItem("sl", sourceLanguage == "auto" ? "auto" : sourceLanguage);
    query.addQueryItem("tl", getLanguageCode(targetLanguage));
    query.addQueryItem("dt", "t");
    query.addQueryItem("q", chunk);

    url.setQuery(query);

    QNetworkRequest request(url);
    request.setHeader(QNetworkRequest::UserAgentHeader, "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");

    QNetworkReply *reply = networkManager->get(request);

    // Connect to chunk-specific handler
    connect(reply, &QNetworkReply::finished, this, [this, reply, chunkIndex]() {
        handleChunkTranslationResponse(reply, chunkIndex);
    });
}

void MainWindow::handleChunkTranslationResponse(QNetworkReply *reply, int chunkIndex)
{


    if (reply->error() == QNetworkReply::NoError) {
        QByteArray responseData = reply->readAll();


        try {
            // Parse JSON response (same as single translation)
            QJsonParseError parseError;
            QJsonDocument jsonDoc = QJsonDocument::fromJson(responseData, &parseError);

            if (parseError.error != QJsonParseError::NoError) {

                reply->deleteLater();
                return;
            }

            QJsonArray jsonArray = jsonDoc.array();
            if (jsonArray.isEmpty()) {

                reply->deleteLater();
                return;
            }
            // Extract translated text
            QString translatedText;
            QJsonArray translationArray = jsonArray[0].toArray();
            for (const QJsonValue &value : translationArray) {
                QJsonArray translationPair = value.toArray();
                if (translationPair.size() >= 1) {
                    translatedText += translationPair[0].toString();
                }
            }

            if (!translatedText.isEmpty()) {


                // Store translated chunk
                chunkState.translatedChunks[chunkIndex] = translatedText;
                chunkState.completedChunks++;



                // Check if all chunks are completed
                if (chunkState.completedChunks >= chunkState.totalChunks) {
                    // Combine all chunks and show result
                    QString finalTranslation = chunkState.translatedChunks.join("\n\n");


                    // Show popup with combined result
                    if (currentRequest.isForReplacement) {
                        replaceSelectedTextWithTranslation(finalTranslation);
                    } else {
                        showTranslationPopup(chunkState.originalText, finalTranslation);
                    }

                    // Reset chunk state
                    chunkState.isChunkedTranslation = false;
                }
            } else {

            }
        } catch (const std::exception &e) {

        }
    } else {

    }

    reply->deleteLater();
}

void MainWindow::onUserButtonClicked()
{


    // Disable user button to prevent multiple dialogs
    ui->userButton->setEnabled(false);

    if (!m_isLoggedIn) {
        // Show login/register dialog (non-modal for independent operation)
        AuthDialog *authDialog = new AuthDialog(this, LoginContext::MANUAL);

        // Connect signals
        connect(authDialog, &AuthDialog::loginSuccessful, this, &MainWindow::onLoginSuccessful);
        connect(authDialog, QOverload<const UserData &, PostAuthManager::AuthType>::of(&AuthDialog::registrationSuccessful),
                this, &MainWindow::onRegistrationSuccessful);

        // Re-enable user button when dialog closes
        connect(authDialog, &QDialog::finished, this, [this]() {
            ui->userButton->setEnabled(true);

        });

        // Auto-delete when closed
        connect(authDialog, &QDialog::finished, authDialog, &QObject::deleteLater);

        // Set dialog state before showing modal dialog
        setDialogOpen(true);

        // Show dialog (modal - blocking main window)
        authDialog->exec();  // Modal execution

        // Clear dialog state after dialog closes
        setDialogOpen(false);
    } else {
        // Show account info dialog (not menu)
        showAccountInfoDialog();
    }
}

void MainWindow::onInfoButtonClicked()
{


    // Disable info button to prevent multiple dialogs
    ui->infoButton->setEnabled(false);

    // Create AuthDialog in ABOUT mode
    AuthDialog *aboutDialog = new AuthDialog(this);

    // Switch to ABOUT form
    aboutDialog->switchToAboutInfo();

    // Re-enable info button when dialog closes
    connect(aboutDialog, &QDialog::finished, this, [this]() {
        ui->infoButton->setEnabled(true);

    });

    // Auto-delete when closed
    connect(aboutDialog, &QDialog::finished, aboutDialog, &QObject::deleteLater);

    // Set dialog state before showing modal dialog
    setDialogOpen(true);

    // Show dialog (modal - blocking main window)

    aboutDialog->exec();  // Modal execution

    // Clear dialog state after dialog closes
    setDialogOpen(false);
}

UserData MainWindow::getCurrentUserData()
{
    // Single source of truth: always load from auth token
    SupabaseClient client;
    UserData userData = client.loadAuthToken();

    return userData;
}

void MainWindow::pausePostAuthManager()
{
    if (m_postAuthManager) {
        m_postAuthManager->pauseAllTimers();

    }
}

void MainWindow::resumePostAuthManager()
{
    if (m_postAuthManager) {
        m_postAuthManager->resumeAllTimers();
    }
}

void MainWindow::setPaymentMode(bool inPaymentMode)
{
    m_isInPaymentMode = inPaymentMode;
}

void MainWindow::handlePostLoginActions()
{


    // Update UI first
    updateUserInterface();

    // Log trial calculation with fresh data from database
    QTimer::singleShot(500, [this]() {
        SupabaseClient client;
        UserData freshUserData = client.loadAuthToken();

        // If still no trial_start_timestamp, query database directly
        if (freshUserData.trialStartTimestamp.isEmpty() && freshUserData.id > 0) {

            // For now, just skip - the 30s timer will catch it
            return;
        }

        client.logTrialCalculation(freshUserData);
    });

    // Start unified timer-based monitoring (handles version → device session → trial checks)

    m_supabaseClient->startAccountCheckTimer();

    // REMOVED: Immediate post-login check - let timer handle everything
    // QTimer::singleShot(800, this, &MainWindow::performSerializedNotificationChecks);


}

void MainWindow::onLoginSuccessful(const UserData &userData)
{


    // Reset mandatory auth dialog flag and set session flag on successful login
    m_mandatoryAuthDialogShown = false;
    m_loginReminderDialogShown = false; // Reset login reminder flag
    m_hasLoggedInThisSession = true;

    // Update fast translation cache on successful login
    m_isUserValid = true;

    // DIRECT ICON UPDATE - Independent of PostAuthManager
    m_iconManager->setLoginIcon(userData);

    // Use PostAuthManager for optimized auth operations
    m_postAuthManager->handleAuthSuccess(userData, PostAuthManager::LOGIN);

    // Start unified timer for logged in user

    handlePostLoginActions();

    // No popup needed - user can see login status from UI changes
}

void MainWindow::performSerializedNotificationChecks()
{


    // Reset flags
    m_versionUpdateAvailable = false;
    m_trialExpired = false;

    // Start with version check
    checkAppVersion();
}

void MainWindow::checkAppVersion()
{


    // Use main SupabaseClient instead of creating new instance
    // Connect version update signal with unique connection
    connect(m_supabaseClient, &SupabaseClient::versionUpdateAvailable, this, &MainWindow::onVersionUpdateAvailable, Qt::UniqueConnection);
    connect(m_supabaseClient, &SupabaseClient::startupCheckCompleted, this, &MainWindow::onVersionCheckCompleted, Qt::UniqueConnection);

    // Check app version using main client
    m_supabaseClient->checkAppVersion();
}

void MainWindow::performTrialCheck()
{


    // Create SupabaseClient for trial check
    SupabaseClient *client = new SupabaseClient(this);

    // Check if user is logged in first
    UserData userData = client->loadAuthToken();
    if (userData.id <= 0) {

        return;
    }

    // Connect trial expired signal
    connect(client, &SupabaseClient::accountExpired, this, &MainWindow::onAccountExpired);
    connect(client, &SupabaseClient::startupCheckCompleted, this, &MainWindow::onTrialCheckCompleted);

    // Check account status (trial expiry) only
    client->checkAccountStatus();
}

void MainWindow::checkAppVersionForNonLoggedUsers()
{


    // Check if user is already logged in
    if (m_supabaseClient && m_supabaseClient->loadAuthToken().id > 0) {

        return;
    }



    // Use main SupabaseClient instead of creating new instance
    // Connect only version update signal (no startup completion signal)
    connect(m_supabaseClient, &SupabaseClient::versionUpdateAvailable, this, &MainWindow::onVersionUpdateAvailable, Qt::UniqueConnection);

    // Check version only using main client
    m_supabaseClient->checkAppVersion();
}

void MainWindow::onAccountExpired()
{


    // Check if in payment mode - don't show popup during payment
    if (m_isInPaymentMode) {

        return;
    }

    // Check if any AuthDialog is open - don't show popup when user is in account management
    QList<QWidget*> topLevelWidgets = QApplication::topLevelWidgets();
    for (QWidget* widget : topLevelWidgets) {
        if (qobject_cast<AuthDialog*>(widget) && widget->isVisible()) {

            return;
        }
    }



    // Set trial expired flag
    m_trialExpired = true;

    // Show dialog immediately (unified timer handles both post-login and runtime)
    // Priority logic: show if no version update OR version is snoozed
    if (!m_versionUpdateAvailable || m_versionNotificationSnoozed) {

        showTrialExpiredDialog();
    } else {

    }

}

void MainWindow::onVersionUpdateAvailable(const QString &currentVersion, const QString &newVersion)
{


    // Check if version notification is snoozed
    if (m_versionNotificationSnoozed) {

        return;
    }

    // Prevent repeated dialogs - only show once like new device dialog
    if (m_versionUpdateDialogShown) {

        return;
    }

    m_versionUpdateAvailable = true;
    m_currentVersion = currentVersion;
    m_newVersion = newVersion;
    m_versionUpdateDialogShown = true;

    // HIGH PRIORITY: Stop unified timer to prevent trial checks

    m_supabaseClient->stopAccountCheckTimerForHighPriority();

    // Show version update dialog immediately (unified timer-based)

    showVersionUpdateDialog();
}

void MainWindow::onVersionCheckCompleted()
{


    if (m_versionUpdateAvailable) {
        // Version update available - show immediately, skip trial check

        showVersionUpdateDialog();
    } else {
        // No version update - proceed with trial check if user is logged in

        if (m_isLoggedIn) {
            performTrialCheck();
        } else {

        }
    }
}

void MainWindow::onTrialCheckCompleted()
{


    // Show trial notification if no version update OR version is snoozed
    if ((!m_versionUpdateAvailable || m_versionNotificationSnoozed) && m_trialExpired) {

        showTrialExpiredDialog();
    } else if (m_versionUpdateAvailable && !m_versionNotificationSnoozed) {

    } else {

    }
}

void MainWindow::checkAndShowNotifications()
{
    // Priority 1: Version update (only if not snoozed)
    if (m_versionUpdateAvailable && !m_versionNotificationSnoozed) {
        showVersionUpdateDialog();
        return; // Don't show trial notification when version update is active
    }

    // Priority 2: Trial expired (when no active version update)
    if (m_trialExpired) {
        showTrialExpiredDialog();
    }
}

void MainWindow::showVersionUpdateDialog()
{
    // STEP 3: Stop timer when showing dialog to prevent immediate re-display
    m_supabaseClient->stopAccountCheckTimerForHighPriority();

    NotificationDialog *dialog = new NotificationDialog(this);

    // Check if update link is available
    QString updateLink = m_supabaseClient->getAppConfig("link_update_ver", "");
    bool hasUpdateLink = !updateLink.isEmpty();



    // Connect download signal only if link is available
    if (hasUpdateLink) {
        connect(dialog, &NotificationDialog::downloadRequested, this, &MainWindow::onDownloadRequested);
    }

    // Connect close event to snooze notification (single connection only)
    connect(dialog, &QDialog::finished, this, [this, dialog](int result) {
        // Reset flag for future version checks
        m_versionUpdateDialogShown = false;

        if (result == QDialog::Rejected) {
            // User closed dialog without downloading - start 24h snooze

            m_versionNotificationSnoozed = true;
            m_versionSnoozeTimer->start(24 * 60 * 60 * 1000); // 24 hours in milliseconds
        }

        // STEP 3: Always restart timer when dialog closes - gives user 10s peace
        m_supabaseClient->restartAccountCheckTimer();

        dialog->deleteLater();
    });

    // Setup version update notification with link availability info
    dialog->setupVersionUpdateNotification(m_currentVersion, m_newVersion, hasUpdateLink);

    // Set dialog state before showing modal dialog
    setDialogOpen(true);

    // Show modal dialog (blocking)
    dialog->exec();

    // Clear dialog state after dialog closes
    setDialogOpen(false);
}

void MainWindow::showTrialExpiredDialog()
{


    // Prevent duplicate dialogs
    if (m_trialExpiredDialogShown) {

        return;
    }

    // Set flag to prevent duplicates
    m_trialExpiredDialogShown = true;

    // STEP 2: Stop timer when showing dialog to prevent immediate re-display
    m_supabaseClient->stopAccountCheckTimerForHighPriority();

    NotificationDialog *dialog = new NotificationDialog(this);

    // Connect payment form signal
    connect(dialog, &NotificationDialog::showPaymentFormRequested, this, &MainWindow::showPaymentFormDialog);

    // Reset flag when dialog closes to allow future notifications
    connect(dialog, &QDialog::finished, [this]() {

        m_trialExpiredDialogShown = false;

        // STEP 2: Restart timer when dialog closes - gives user 10s peace
        m_supabaseClient->restartAccountCheckTimer();
    });

    // Auto-delete when closed
    connect(dialog, &QDialog::finished, dialog, &QObject::deleteLater);

    // Setup trial expired notification
    dialog->setupTrialExpiredNotification();

    // Set dialog state before showing modal dialog
    setDialogOpen(true);

    // Show dialog
    dialog->exec();

    // Clear dialog state after dialog closes
    setDialogOpen(false);
}

void MainWindow::showNewDeviceLogoutDialog()
{
    // STEP 4: Stop timer when showing dialog to prevent immediate re-display
    m_supabaseClient->stopAccountCheckTimerForHighPriority();

    NotificationDialog *dialog = new NotificationDialog(this);

    // Connect close event to graceful exit (similar to version update)
    connect(dialog, &QDialog::finished, this, [this, dialog](int result) {
        // User closed dialog - force logout and exit app

        // Clear auth token and device session
        m_supabaseClient->clearAuthToken();
        m_isLoggedIn = false;

        // Reset flag for future sessions
        m_newDeviceDialogShown = false;

        updateUserInterface();

        // Graceful exit
        gracefulAppExit();

        dialog->deleteLater();
    });

    // Setup new device logout notification (no remind later button, only close)
    dialog->setupNewDeviceLogoutNotification();

    // Set dialog state before showing modal dialog
    setDialogOpen(true);

    // Show modal dialog (blocking)
    dialog->exec();

    // Clear dialog state after dialog closes
    setDialogOpen(false);
}

void MainWindow::showAccountBlockedDialog()
{
    NotificationDialog *dialog = new NotificationDialog(this);

    // Connect close event to graceful exit (similar to new device logout)
    connect(dialog, &QDialog::finished, this, [this, dialog](int result) {
        // User closed dialog - force logout and exit app

        // Clear auth token and device session (already done in onAccountBlocked)
        m_supabaseClient->clearAuthToken();
        m_isLoggedIn = false;

        updateUserInterface();

        // Graceful exit - account is blocked, cannot continue
        gracefulAppExit();

        dialog->deleteLater();
    });

    // Setup account blocked notification (no remind later button, only close)
    dialog->setupAccountBlockedNotification();

    // Set dialog state before showing modal dialog
    setDialogOpen(true);

    // Show modal dialog (blocking)
    dialog->exec();

    // Clear dialog state after dialog closes
    setDialogOpen(false);
}

void MainWindow::onUpgradeRequested()
{

    // Open upgrade/payment page
    QDesktopServices::openUrl(QUrl("https://your-upgrade-url.com"));
}

void MainWindow::onDownloadRequested()
{


    // Reset flag since user is taking action
    m_versionUpdateDialogShown = false;

    // CRITICAL: Restart unified timer since user took action

    m_supabaseClient->startAccountCheckTimer();

    // Get update link from config
    QString updateLink = m_supabaseClient->getAppConfig("link_update_ver", "");

    if (!updateLink.isEmpty()) {

        QDesktopServices::openUrl(QUrl(updateLink));
    } else {

        // Không làm gì nếu không có link
    }
}

void MainWindow::gracefulAppExit()
{


    // Phase 1: Stop all background operations
    if (m_postAuthManager) {
        m_postAuthManager->gracefulCleanup();
    }

    // Phase 2: Stop main SupabaseClient timer
    if (m_supabaseClient) {
        m_supabaseClient->stopAccountCheckTimer();
    }

    // Phase 3: Save settings immediately
    saveSettings();

    // Phase 4: Delayed exit for proper cleanup
    QTimer::singleShot(200, this, []() {

        QApplication::quit();
    });
}

void MainWindow::onVersionUpdateDialogClosed()
{

    gracefulAppExit();
}

void MainWindow::onRemindLaterRequested()
{

    // Reset version update flag so it will be checked again next time
    m_versionUpdateAvailable = false;
}

void MainWindow::checkExistingDeviceSession()
{
    // Check for existing device session silently
    if (m_supabaseClient->hasValidDeviceSession()) {
        // Validation will happen async, result comes via signals
    }
    // No action needed if no session found
}

void MainWindow::onDeviceSessionExpired()
{


    // Check if user was actually logged in before expiry
    bool wasLoggedIn = m_isLoggedIn;

    // Force logout silently - device or IP changed
    m_isLoggedIn = false;

    // Only reset session flag if user was actually logged in
    // If user already logged out, keep session flag to avoid duplicate login dialogs
    if (wasLoggedIn) {
        m_hasLoggedInThisSession = false;
    }
    // If user already logged out (wasLoggedIn = false), keep session flag as is



    // Clear auth token and device session
    m_supabaseClient->clearAuthToken();

    // Reset new device dialog flag for future logins
    m_newDeviceDialogShown = false;

    // Update UI to logged out state
    updateUserInterface();

    // REMOVED: Mandatory auth dialog - now handled by unified timer with login reminders
    // QTimer::singleShot(500, this, &MainWindow::showMandatoryAuthDialog);
}

void MainWindow::startAccountCheckTimerIfLoggedIn()
{


    // Always start timer - it will handle both logged in users and login reminders
    UserData userData = m_supabaseClient->loadAuthToken();
    if (userData.id > 0) {

    } else {

    }

    m_supabaseClient->startAccountCheckTimer();
}

void MainWindow::onDeviceSessionValidated()
{
    // Load user data from auth token
    UserData userData = m_supabaseClient->loadAuthToken();
    if (userData.id > 0) {
        // DIRECT ICON UPDATE - Independent of PostAuthManager
        m_iconManager->setLoginIcon(userData);

        // Update fast translation cache on successful validation
        m_isUserValid = true;

        // Use PostAuthManager for optimized auth operations
        m_postAuthManager->handleAuthSuccess(userData, PostAuthManager::AUTO_LOGIN);
    } else {
        onDeviceSessionExpired();
    }
}

void MainWindow::onNewDeviceDetected()
{


    // Check if we have valid auth token (more reliable than m_isLoggedIn during startup)
    UserData userData = getCurrentUserData();
    bool hasValidToken = (userData.id > 0 && !userData.email.isEmpty());


    // CRITICAL FIX: Don't show new device dialog during authentication process OR startup
    // This prevents false positives during login/registration when device creation fails
    if (m_mandatoryAuthDialogShown || !m_isLoggedIn || !hasValidToken) {

        return;
    }

    // Prevent repeated dialogs - only show once like version update
    if (m_newDeviceDialogShown) {

        return;
    }


    m_newDeviceDialogShown = true;

    // HIGH PRIORITY: Stop unified timer to prevent trial checks

    m_supabaseClient->stopAccountCheckTimerForHighPriority();

    // Show new device logout notification (similar to version update)
    showNewDeviceLogoutDialog();
}

void MainWindow::onAccountBlocked()
{


    // HIGH PRIORITY: Stop unified timer immediately

    m_supabaseClient->stopAccountCheckTimerForHighPriority();

    // Clear login state
    m_isLoggedIn = false;
    m_hasLoggedInThisSession = false;
    m_mandatoryAuthDialogShown = false;
    m_loginReminderDialogShown = false;

    // Update icon to logged out state
    m_iconManager->setLogoutIcon();

    // Show account blocked notification (similar to new device detection)
    showAccountBlockedDialog();


}

void MainWindow::showMandatoryAuthDialog()
{


    // Session-based check: Nếu đã login trong session này, không bắt login nữa
    if (m_hasLoggedInThisSession) {

        return;
    }

    // Prevent multiple mandatory auth dialogs
    if (m_mandatoryAuthDialogShown) {

        return;
    }

    // Check if user is already logged in (auto-login successful)
    if (m_isLoggedIn) {
        m_hasLoggedInThisSession = true;
        return;
    }

    // Check if there's valid auth token (auto-login might be in progress)
    UserData userData = m_supabaseClient->loadAuthToken();

    if (userData.id > 0) {

        m_isLoggedIn = true;
        m_hasLoggedInThisSession = true;
        updateUserInterface();

        return;
    }



    // Check if any AuthDialog is currently open and close it first
    QList<QWidget*> topLevelWidgets = QApplication::topLevelWidgets();
    for (QWidget* widget : topLevelWidgets) {
        if (qobject_cast<AuthDialog*>(widget) && widget->isVisible()) {

            widget->close(); // Force close existing dialog
            widget->deleteLater(); // Schedule for deletion
        }
    }

    // Set flag to prevent multiple dialogs
    m_mandatoryAuthDialogShown = true;

    // Add small delay to ensure existing dialog cleanup is completed
    QTimer::singleShot(200, this, [this]() {
        // Double-check flag in case multiple calls happened
        if (!m_mandatoryAuthDialogShown) {
            return;
        }

        // Show modal AuthDialog - user MUST authenticate to use app
        AuthDialog *authDialog = new AuthDialog(this, LoginContext::MANDATORY);

        // Set modal to block main window interaction
        authDialog->setModal(true);

        // Mark as mandatory authentication dialog
        authDialog->setProperty("isMandatory", true);

        // Connect success signals - tận dụng logic có sẵn
        connect(authDialog, &AuthDialog::loginSuccessful, this, &MainWindow::onLoginSuccessful);
        connect(authDialog, QOverload<const UserData &, PostAuthManager::AuthType>::of(&AuthDialog::registrationSuccessful),
                this, &MainWindow::onRegistrationSuccessful);

        // Connect finished signal với logic phân biệt mandatory vs normal
        connect(authDialog, &QDialog::finished, this, [this, authDialog](int result) {
            bool isMandatory = authDialog->property("isMandatory").toBool();

            if (isMandatory) {
                // Reset flag khi mandatory dialog đóng
                m_mandatoryAuthDialogShown = false;

                if (!m_isLoggedIn) {
                    // Mandatory auth và user chưa login → Exit app

                    QApplication::quit();
                } else {
                    // Đã login thành công → App tiếp tục hoạt động

                }
            } else {
                // Normal case → App tiếp tục hoạt động

            }

            authDialog->deleteLater();
        });

        // Set dialog state before showing modal dialog
        setDialogOpen(true);

        // Show dialog - blocks until user authenticates or exits

        authDialog->exec();  // Use exec() for proper modal behavior

        // Clear dialog state after dialog closes
        setDialogOpen(false);
    });
}

void MainWindow::onLoginRequired()
{


    // Check if dialog is already shown to prevent duplicates
    if (m_loginReminderDialogShown) {

        return;
    }

    // LOGIN REMINDER: Do NOT stop timer - we want continuous reminders every 10s

    // Check if user is already logged in (race condition protection)
    UserData userData = m_supabaseClient->loadAuthToken();
    if (userData.id > 0) {

        return;
    }

    // Check if any AuthDialog is currently open - if yes, skip showing new dialog
    QList<QWidget*> topLevelWidgets = QApplication::topLevelWidgets();
    for (QWidget* widget : topLevelWidgets) {
        if (qobject_cast<AuthDialog*>(widget) && widget->isVisible()) {

            return; // Skip showing new dialog, keep existing one
        }
    }

    // Set flag to prevent multiple dialogs
    m_loginReminderDialogShown = true;



    // Create and show AuthDialog (non-mandatory)
    AuthDialog *authDialog = new AuthDialog(this, LoginContext::REMINDER);
    authDialog->setProperty("isMandatory", false); // This is a reminder, not mandatory

    // Connect signals for login/registration success
    connect(authDialog, &AuthDialog::loginSuccessful, this, &MainWindow::onLoginSuccessful);
    connect(authDialog, &AuthDialog::registrationSuccessful, this, &MainWindow::onRegistrationSuccessful);
    connect(authDialog, &AuthDialog::logoutRequested, this, &MainWindow::onLogoutRequested);

    // Handle dialog close event
    connect(authDialog, &QDialog::finished, this, [this, authDialog](int result) {
        // Reset flag when dialog closes
        m_loginReminderDialogShown = false;

        // LOGIN REMINDER: Do NOT restart timer - let it continue running for continuous reminders

        authDialog->deleteLater();
    });

    // Show dialog (non-modal for reminder)
    authDialog->show();
}

void MainWindow::onRegistrationSuccessful(const UserData &userData, PostAuthManager::AuthType authType)
{


    // Reset mandatory auth dialog flag and set session flag on successful registration
    m_mandatoryAuthDialogShown = false;
    m_loginReminderDialogShown = false; // Reset login reminder flag
    m_hasLoggedInThisSession = true;

    // DIRECT ICON UPDATE - Independent of PostAuthManager
    m_iconManager->setLoginIcon(userData);

    // Use PostAuthManager for optimized auth operations with correct AuthType
    m_postAuthManager->handleAuthSuccess(userData, authType);

    // No popup needed - user can see registration status from UI changes

}

void MainWindow::onLogoutRequested()
{


    m_isLoggedIn = false;
    // Reset session flag to allow login reminders after logout
    m_hasLoggedInThisSession = false;
    // Reset login reminder flag to allow new reminders
    m_loginReminderDialogShown = false;

    // Update fast translation cache on logout
    m_isUserValid = false;

    // No need to reset m_userData - auth token will be cleared

    // DIRECT ICON UPDATE - Independent of other systems
    m_iconManager->setLogoutIcon();

    updateUserInterface();

    // No popup needed - user can see logout status from UI changes

}

void MainWindow::setLoggedIn(bool loggedIn)
{
    m_isLoggedIn = loggedIn;
}

void MainWindow::updateUserInterface()
{
    // Use IconManager for reliable icon updates
    if (m_isLoggedIn) {
        // Get fresh user data from auth token
        UserData userData = getCurrentUserData();
        m_iconManager->setLoginIcon(userData);
    } else {
        m_iconManager->setLogoutIcon();
    }

    // Update UI elements based on auth state
    updateUIBasedOnAuthState();
}

bool MainWindow::isUserAuthorized() const
{
    // PRIORITY CHECK: Block all features when any modal dialog is open
    if (m_isDialogOpen) {

        return false;
    }

    // Check if user is logged in
    if (!m_isLoggedIn) {
        return false;
    }

    // Get current user data to check status and trial - use SupabaseClient directly for const method
    SupabaseClient client;
    UserData userData = client.loadAuthToken();

    // Check if user ID is valid
    if (userData.id <= 0) {
        return false;
    }

    // Check account status - must be trial or pro
    if (userData.status != "trial" && userData.status != "pro") {
        return false;
    }

    // For trial users, check if trial has expired
    if (userData.status == "trial") {
        if (!userData.trialStartTimestamp.isEmpty()) {
            QDateTime trialStart = QDateTime::fromString(userData.trialStartTimestamp, Qt::ISODate);
            QDateTime currentTime = QDateTime::currentDateTime();

            // Trial period is 7 days (7 * 24 * 60 * 60 = 604800 seconds)
            qint64 trialDurationSeconds = 7 * 24 * 60 * 60;

            if (trialStart.secsTo(currentTime) > trialDurationSeconds) {
                return false; // Trial expired
            }
        }
    }

    // PRO LIFETIME: PRO accounts are lifetime activation, no expiry check needed
    // REMOVED: PRO expiry logic - PRO is permanent activation

    // All checks passed - user is authorized
    return true;
}

bool MainWindow::isTranslationAllowed() const
{
    // Fast translation check - optimized for frequent calls
    // Only check basic conditions, auth validation handled by 10s timer system
    return !m_isDialogOpen && m_isUserValid;
}

void MainWindow::initializeAuthCache()
{
    // Initialize auth cache on startup to avoid 10s delay
    UserData userData = m_supabaseClient->loadAuthToken();

    if (userData.id > 0 && userData.isLoggedIn) {
        // User was previously logged in - set cache to allow translation immediately
        m_isUserValid = true;
        m_isLoggedIn = true;
    } else {
        // No valid login found - keep cache as false
        m_isUserValid = false;
        m_isLoggedIn = false;

        // IMMEDIATE STARTUP LOGIN: Show login dialog right away instead of waiting 10s
        QTimer::singleShot(800, this, &MainWindow::showStartupLoginDialog);
    }
}

void MainWindow::showStartupLoginDialog()
{
    // Only show if user is still not logged in and no dialog is already shown
    if (!m_isUserValid && !m_loginReminderDialogShown) {
        // Reuse existing login reminder logic for consistency
        onLoginRequired();
    }
}

void MainWindow::updateUIBasedOnAuthState()
{
    bool authorized = isUserAuthorized();



    // Enable/disable main content area (stackedWidget)
    if (ui->stackedWidget) {
        ui->stackedWidget->setEnabled(authorized);

    }

    // Enable/disable navigation buttons
    if (ui->translatePageButton) {
        ui->translatePageButton->setEnabled(authorized);
    }
    if (ui->interfacePageButton) {
        ui->interfacePageButton->setEnabled(authorized);
    }
    if (ui->popupPageButton) {
        ui->popupPageButton->setEnabled(authorized);
    }
    if (ui->shortcutPageButton) {
        ui->shortcutPageButton->setEnabled(authorized);
    }
    if (ui->systemPageButton) {
        ui->systemPageButton->setEnabled(authorized);
    }



    // Visual feedback - gray out disabled content
    if (ui->stackedWidget) {
        QString styleSheet = authorized ? "" : "QStackedWidget { background-color: rgba(128, 128, 128, 0.3); }";
        ui->stackedWidget->setStyleSheet(styleSheet);
    }


}

void MainWindow::setDialogOpen(bool isOpen)
{


    if (m_isDialogOpen != isOpen) {
        m_isDialogOpen = isOpen;

        // Update UI state immediately when dialog state changes
        updateUIBasedOnAuthState();


    }
}

void MainWindow::showAccountInfo()
{


    // Get fresh user data from auth token
    UserData userData = getCurrentUserData();

    // Create account info menu
    QMenu *accountMenu = new QMenu(this);

    // Add account info
    QAction *nameAction = accountMenu->addAction(QString("👤 %1").arg(userData.fullName));
    nameAction->setEnabled(false);

    QAction *emailAction = accountMenu->addAction(QString("📧 %1").arg(userData.email));
    emailAction->setEnabled(false);

    accountMenu->addSeparator();

    // Add account type info
    QString accountTypeText;
    if (userData.status == "pro") {
        accountTypeText = "⭐ Tài khoản Pro";
    } else if (userData.status == "trial") {
        accountTypeText = "🕒 Dùng thử"; // REMOVED: expiry date display - not needed for trial
    } else {
        accountTypeText = "❌ Tài khoản hết hạn";
    }

    QAction *accountTypeAction = accountMenu->addAction(accountTypeText);
    accountTypeAction->setEnabled(false);

    accountMenu->addSeparator();

    // Add logout action
    QAction *logoutAction = accountMenu->addAction("🚪 Đăng xuất");
    connect(logoutAction, &QAction::triggered, this, &MainWindow::onLogoutRequested);

    // Show menu below user button
    QPoint menuPos = ui->userButton->mapToGlobal(QPoint(0, ui->userButton->height()));
    accountMenu->exec(menuPos);

    // Clean up
    accountMenu->deleteLater();
}

void MainWindow::showAccountInfoDialog()
{


    // Create auth dialog and switch to account info (non-modal for independent operation)
    AuthDialog *authDialog = new AuthDialog(this);

    // CRITICAL FIX: Always load fresh data from auth token
    UserData userData = getCurrentUserData();


    authDialog->setUserData(userData);

    // Switch directly to account info form
    authDialog->switchToAccountInfo();

    // Connect logout signal only (no need for profile update signal)
    connect(authDialog, &AuthDialog::logoutRequested, this, &MainWindow::onLogoutRequested);

    // Re-enable user button when dialog closes
    connect(authDialog, &QDialog::finished, this, [this]() {
        ui->userButton->setEnabled(true);

    });

    // Auto-delete when closed
    connect(authDialog, &QDialog::finished, authDialog, &QObject::deleteLater);

    // Set dialog state before showing modal dialog
    setDialogOpen(true);

    // Show dialog (modal - blocking main window)

    authDialog->exec();  // Modal execution

    // Clear dialog state after dialog closes
    setDialogOpen(false);
}

void MainWindow::showPaymentFormDialog()
{


    // Create auth dialog and switch directly to payment form
    AuthDialog *authDialog = new AuthDialog(this);

    // Load fresh user data from auth token
    UserData userData = getCurrentUserData();


    authDialog->setUserData(userData);

    // Switch directly to payment form
    authDialog->switchToPaymentForm();

    // Connect logout signal
    connect(authDialog, &AuthDialog::logoutRequested, this, &MainWindow::onLogoutRequested);

    // Re-enable user button when dialog closes
    connect(authDialog, &QDialog::finished, this, [this]() {
        ui->userButton->setEnabled(true);

    });

    // Auto-delete when closed
    connect(authDialog, &QDialog::finished, authDialog, &QObject::deleteLater);

    // Set dialog state before showing modal dialog
    setDialogOpen(true);

    // Show dialog (modal - blocking main window)

    authDialog->exec();  // Modal execution

    // Clear dialog state after dialog closes
    setDialogOpen(false);
}



void MainWindow::setupSystemTray()
{
    // Kiểm tra system tray có available không
    if (!QSystemTrayIcon::isSystemTrayAvailable()) {

        return;
    }

    // Tạo system tray icon với app icon
    m_systemTrayIcon = new QSystemTrayIcon(this);
    QIcon appIcon(":/icon/autotrans.ico");
    m_systemTrayIcon->setIcon(appIcon);
    m_systemTrayIcon->setToolTip("autoTrans - Ứng dụng dịch thuật tự động");

    // Tạo context menu cho system tray
    createTrayMenu();

    // Connect signals
    connect(m_systemTrayIcon, &QSystemTrayIcon::activated,
            this, &MainWindow::onSystemTrayActivated);

    // Show system tray icon
    m_systemTrayIcon->show();


}

void MainWindow::createTrayMenu()
{
    m_trayMenu = new QMenu(this);

    // Thêm checkbox "Dịch tự động" (không có icon, chỉ text)
    QAction *autoTranslateAction = m_trayMenu->addAction("Dịch tự động");
    autoTranslateAction->setCheckable(true);
    autoTranslateAction->setChecked(appSettings.autoTranslateEnabled);

    // Action "Thoát" (không có icon, chỉ text)
    QAction *exitAction = m_trayMenu->addAction("Thoát");

    // Connect actions
    connect(autoTranslateAction, &QAction::toggled, this, &MainWindow::onAutoTranslateToggled);
    connect(exitAction, &QAction::triggered, this, &MainWindow::onTrayExitRequested);

    // Set context menu cho system tray
    m_systemTrayIcon->setContextMenu(m_trayMenu);
}

void MainWindow::syncAutoTranslateSettings()
{
    // Sync ngay lập tức hai chiều: UI Tab 1 ↔ System Tray

    // 1. Update UI checkbox trong Tab 1
    if (ui->autoTranslateCheckbox) {
        // Temporarily disconnect để tránh recursive calls
        disconnect(ui->autoTranslateCheckbox, &QCheckBox::toggled, this, &MainWindow::onAutoTranslateToggled);
        ui->autoTranslateCheckbox->setChecked(appSettings.autoTranslateEnabled);
        connect(ui->autoTranslateCheckbox, &QCheckBox::toggled, this, &MainWindow::onAutoTranslateToggled);
    }

    // 2. Update tray menu checkbox
    if (m_trayMenu) {
        QList<QAction*> actions = m_trayMenu->actions();
        if (!actions.isEmpty()) {
            QAction *autoTranslateAction = actions.first(); // First action là "Dịch tự động"
            if (autoTranslateAction && autoTranslateAction->isCheckable()) {
                // Temporarily disconnect để tránh recursive calls
                disconnect(autoTranslateAction, &QAction::toggled, this, &MainWindow::onAutoTranslateToggled);
                autoTranslateAction->setChecked(appSettings.autoTranslateEnabled);
                connect(autoTranslateAction, &QAction::toggled, this, &MainWindow::onAutoTranslateToggled);
            }
        }
    }


}

void MainWindow::onSystemTrayActivated(QSystemTrayIcon::ActivationReason reason)
{
    switch (reason) {
    case QSystemTrayIcon::Trigger:
    case QSystemTrayIcon::DoubleClick:
        // Single click hoặc double click → show window
        showFromSystemTray();
        break;
    case QSystemTrayIcon::MiddleClick:
        // Middle click → show tray message
        m_systemTrayIcon->showMessage("autoTrans",
                                     "Ứng dụng đang chạy trong khay hệ thống",
                                     QSystemTrayIcon::Information, 3000);
        break;
    default:
        break;
    }
}

void MainWindow::showFromSystemTray()
{


    // Restore window từ system tray
    show();
    raise();
    activateWindow();
    setWindowState(windowState() & ~Qt::WindowMinimized);


}

void MainWindow::hideToSystemTray()
{


    // Hide window xuống system tray
    hide();



    // Show notification lần đầu
    static bool firstHide = true;
    if (firstHide) {
        m_systemTrayIcon->showMessage("autoTrans",
                                     "Ứng dụng đã được ẩn xuống khay hệ thống.\nClick vào icon để hiển thị lại.",
                                     QSystemTrayIcon::Information, 5000);
        firstHide = false;
    }


}

void MainWindow::onTrayExitRequested()
{


    // Force close application completely
    QApplication::quit();
}



void MainWindow::closeEvent(QCloseEvent *event)
{
    // Kiểm tra login status trước khi quyết định hành động
    if (m_isLoggedIn) {
        // Đã đăng nhập → hide to system tray (nếu có)
        if (m_systemTrayIcon && m_systemTrayIcon->isVisible()) {
            hideToSystemTray();
            event->ignore(); // Không thoát app
            return;
        }
        // Không có system tray → thoát bình thường

        event->accept();
    } else {
        // Chưa đăng nhập → tắt app hoàn toàn

        event->accept();
    }
}



void MainWindow::onInternetConnectionLost(const QString &operation)
{


    // Show internet connection dialog
    showInternetConnectionDialog();
}

void MainWindow::showInternetConnectionDialog()
{


    // Create simple message box with user-requested message
    QMessageBox msgBox(this);
    msgBox.setWindowTitle("Thông báo");
    msgBox.setText("Vui lòng kết nối internet để sử dụng app!");
    msgBox.setIcon(QMessageBox::Warning);
    msgBox.setStandardButtons(QMessageBox::Ok);
    msgBox.setDefaultButton(QMessageBox::Ok);

    // Apply theme styling using ThemeManager singleton
    QString currentTheme = ThemeManager::instance()->currentThemeString();
    if (currentTheme == "dark" || ThemeManager::instance()->isDarkMode()) {
        msgBox.setStyleSheet(
            "QMessageBox { background-color: #2b2b2b; color: #ffffff; }"
            "QMessageBox QPushButton { background-color: #404040; color: #ffffff; border: 1px solid #555555; padding: 5px 15px; }"
            "QMessageBox QPushButton:hover { background-color: #505050; }"
        );
    } else {
        msgBox.setStyleSheet(
            "QMessageBox { background-color: #e8e8e8; color: #000000; }"
            "QMessageBox QPushButton { background-color: #f0f0f0; color: #000000; border: 1px solid #cccccc; padding: 5px 15px; }"
            "QMessageBox QPushButton:hover { background-color: #e0e0e0; }"
        );
    }

    // Show dialog and wait for user response
    msgBox.exec();


}

// TIMER CONFLICT FIX: Forward signals from MainWindow timer to AuthDialog
// AuthDialog timer is disabled to prevent conflicts, but still needs to receive updates
void MainWindow::onTrialTimeUpdated(qint64 secondsLeft)
{


    // Forward signal to any open AuthDialog instances
    // This ensures UI updates from MainWindow timer only (no conflicts)
    QList<AuthDialog*> authDialogs = findChildren<AuthDialog*>();
    for (AuthDialog* dialog : authDialogs) {
        if (dialog && dialog->isVisible()) {

            dialog->onTrialTimeUpdated(secondsLeft);
        }
    }


}
