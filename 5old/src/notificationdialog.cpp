#include "notificationdialog.h"
#include "thememanager.h"
#include <QApplication>
#include <QDesktopServices>
#include <QUrl>
#include <QStyle>

NotificationDialog::NotificationDialog(QWidget *parent)
    : QDialog(parent)
    , m_mainLayout(nullptr)
    , m_iconLayout(nullptr)
    , m_buttonLayout(nullptr)
    , m_iconLabel(nullptr)
    , m_titleLabel(nullptr)
    , m_messageLabel(nullptr)
    , m_upgradeButton(nullptr)
    , m_downloadButton(nullptr)
    , m_remindLaterButton(nullptr)
    , m_closeButton(nullptr)
    , m_notificationType(TrialExpired)
{

    setupUI();
    setupConnections();
    applyTheme();
}

NotificationDialog::~NotificationDialog()
{

}

void NotificationDialog::setupUI()
{
    // Dialog properties
    setWindowTitle("autoTrans - Thông báo");
    setModal(true);
    setFixedSize(415, 250);  // Tăng chiều rộng lên 15px
    setWindowFlags(Qt::Dialog | Qt::WindowTitleHint | Qt::WindowCloseButtonHint);

    // Set app icon cho NotificationDialog
    QIcon appIcon(":/icon/autotrans.ico");
    setWindowIcon(appIcon);
    
    // Main layout
    m_mainLayout = new QVBoxLayout(this);
    m_mainLayout->setSpacing(6);   // Tăng spacing để thoải mái hơn
    m_mainLayout->setContentsMargins(20, 8, 20, 20);  // Tăng mạnh margins trái/phải/dưới
    
    // Icon and title layout
    m_iconLayout = new QHBoxLayout();
    m_iconLayout->setSpacing(6);  // Thu ngắn spacing giữa icon và title
    
    // Icon label - thu nhỏ để compact hơn
    m_iconLabel = new QLabel();
    m_iconLabel->setFixedSize(32, 32);  // Giảm từ 48x48 xuống 32x32
    m_iconLabel->setScaledContents(true);
    m_iconLayout->addWidget(m_iconLabel);
    
    // Title label
    m_titleLabel = new QLabel();
    m_titleLabel->setWordWrap(true);
    QFont titleFont = m_titleLabel->font();
    titleFont.setPointSize(titleFont.pointSize() + 2);
    titleFont.setBold(true);
    m_titleLabel->setFont(titleFont);
    m_iconLayout->addWidget(m_titleLabel, 1);
    
    m_mainLayout->addLayout(m_iconLayout);
    
    // Message label
    m_messageLabel = new QLabel();
    m_messageLabel->setWordWrap(true);
    m_messageLabel->setAlignment(Qt::AlignTop | Qt::AlignLeft);
    m_mainLayout->addWidget(m_messageLabel, 0);  // Bỏ stretch factor để giảm khoảng trống
    
    // Button layout
    m_buttonLayout = new QHBoxLayout();
    m_buttonLayout->setSpacing(5);  // Thu ngắn spacing giữa buttons
    
    // Create buttons (initially hidden)
    m_upgradeButton = new QPushButton("🔥 Nâng cấp PRO");
    m_downloadButton = new QPushButton("Tải về");
    m_remindLaterButton = new QPushButton("Nhắc lại sau");
    m_closeButton = new QPushButton("Đóng");
    
    // Set button properties - giảm height để cực kỳ compact
    m_upgradeButton->setMinimumHeight(25);  // Giảm xuống 25px để nhỏ gọn
    m_upgradeButton->setMinimumWidth(120);  // Đủ rộng cho "Nâng cấp PRO"

    // Apply centralized accent button styling (Phase 3.3)
    QString accentColor = ThemeManager::instance()->getAccentButtonColor().name();
    m_upgradeButton->setStyleSheet(
        QString("QPushButton {"
        "    background-color: %1;"
        "    color: white;"
        "    border: none;"
        "    padding: 8px 16px;"  // Smaller padding for compact notification
        "    border-radius: 4px;"  // Smaller radius for compact look
        "    font-weight: bold;"
        "}"
        "QPushButton:hover {"
        "    background-color: %2;"
        "}"
        "QPushButton:pressed {"
        "    background-color: %3;"
        "}").arg(accentColor, "#f57c00", "#ef6c00")  // Keep hover/pressed for now
    );
    m_downloadButton->setMinimumHeight(25);
    m_downloadButton->setMinimumWidth(80);
    m_remindLaterButton->setMinimumHeight(25);
    m_remindLaterButton->setMinimumWidth(100);
    m_closeButton->setMinimumHeight(25);
    m_closeButton->setMinimumWidth(60);

    // Apply centralized primary button styling (Phase 3.3)
    QString primaryColor = ThemeManager::instance()->getPrimaryButtonColor().name();
    m_closeButton->setStyleSheet(
        QString("QPushButton {"
        "    background-color: %1 !important;"
        "    color: white !important;"
        "    border: none !important;"
        "    border-radius: 4px;"
        "    padding: 8px 16px;"
        "    font-weight: bold;"
        "    font-size: 12px;"
        "}"
        "QPushButton:hover {"
        "    background-color: #106ebe !important;"  // Keep hover for now
        "}"
        "QPushButton:pressed {"
        "    background-color: #005a9e !important;"  // Keep pressed for now
        "}").arg(primaryColor)
    );
    
    // Add buttons to layout (will be shown/hidden based on notification type)
    // Bỏ addStretch() để giảm khoảng trống và center buttons
    m_buttonLayout->addWidget(m_upgradeButton);
    m_buttonLayout->addWidget(m_downloadButton);
    m_buttonLayout->addWidget(m_remindLaterButton);
    m_buttonLayout->addWidget(m_closeButton);
    
    m_mainLayout->addLayout(m_buttonLayout);
    
    // Initially hide all buttons
    m_upgradeButton->hide();
    m_downloadButton->hide();
    m_remindLaterButton->hide();
    m_closeButton->hide();
}

void NotificationDialog::setupConnections()
{
    connect(m_upgradeButton, &QPushButton::clicked, this, &NotificationDialog::onUpgradeClicked);
    connect(m_downloadButton, &QPushButton::clicked, this, &NotificationDialog::onDownloadClicked);
    connect(m_remindLaterButton, &QPushButton::clicked, this, &NotificationDialog::onRemindLaterClicked);
    connect(m_closeButton, &QPushButton::clicked, this, &NotificationDialog::onCloseClicked);
}

void NotificationDialog::applyTheme()
{
    // Apply theme using ThemeManager
    ThemeManager::instance()->setupNativeWidget(this);
    ThemeManager::instance()->setupNativeWidget(m_titleLabel);
    ThemeManager::instance()->setupNativeWidget(m_messageLabel);
    ThemeManager::instance()->setupNativeWidget(m_upgradeButton);
    ThemeManager::instance()->setupNativeWidget(m_downloadButton);
    ThemeManager::instance()->setupNativeWidget(m_remindLaterButton);
    ThemeManager::instance()->setupNativeWidget(m_closeButton);
}

void NotificationDialog::setupTrialExpiredNotification()
{


    m_notificationType = TrialExpired;

    // Set window title
    setWindowTitle("Thông báo");

    // Hiển thị icon information giống version update
    m_iconLabel->setPixmap(style()->standardIcon(QStyle::SP_MessageBoxInformation).pixmap(32, 32));
    m_iconLabel->show();

    // Hiển thị title label
    m_titleLabel->setText("Hết thời gian dùng thử!");
    m_titleLabel->show();

    m_messageLabel->setText("Thời gian dùng thử autoTrans của bạn đã hết hạn.\n"
                           "Vui lòng nâng cấp lên phiên bản PRO để tiếp tục sử dụng.");

    // Tăng chiều cao lên 180px, chiều rộng lên 315px
    setFixedSize(315, 180);

    // Show appropriate buttons
    m_upgradeButton->show();
    m_closeButton->hide();  // Bỏ nút đóng - user phải nâng cấp
    m_downloadButton->hide();
    m_remindLaterButton->hide();
}

void NotificationDialog::setupVersionUpdateNotification(const QString &currentVersion, const QString &newVersion, bool hasUpdateLink)
{


    m_notificationType = VersionUpdate;
    m_currentVersion = currentVersion;
    m_newVersion = newVersion;

    // Set window title cho thanh tiêu đề
    setWindowTitle("Thông báo");

    // Set browser reload icon - thể hiện update/refresh context
    m_iconLabel->setPixmap(style()->standardIcon(QStyle::SP_BrowserReload).pixmap(32, 32));

    // Set title label theo yêu cầu user
    m_titleLabel->setText("Cập nhật phiên bản");
    m_messageLabel->setText(QString("autoTrans đã có phiên bản mới:\n"
                                   "autoTrans v%1\n"
                                   "Vui lòng cập nhật để tiếp tục sử dụng ứng dụng.")
                           .arg(newVersion));

    // Tăng chiều cao lên để vừa 3 dòng text, chiều rộng lên 315px
    setFixedSize(315, 180);

    // Change button text and enable/disable based on link availability
    m_downloadButton->setText("Cập nhật");
    m_downloadButton->setEnabled(hasUpdateLink);

    // Apply centralized primary button styling (Phase 3.3)
    QString primaryColor = ThemeManager::instance()->getPrimaryButtonColor().name();
    QString downloadButtonStyle =
        QString("QPushButton {"
        "    background-color: %1 !important;"
        "    color: white !important;"
        "    border: none !important;"
        "    border-radius: 4px;"
        "    padding: 8px 16px;"
        "    font-weight: bold;"
        "    font-size: 12px;"
        "}"
        "QPushButton:hover {"
        "    background-color: #106ebe !important;"  // Keep hover for now
        "}"
        "QPushButton:pressed {"
        "    background-color: #005a9e !important;"  // Keep pressed for now
        "}"
        "QPushButton:disabled {"
        "    background-color: #cccccc !important;"
        "    color: #666666 !important;"
        "}").arg(primaryColor);

    m_downloadButton->setStyleSheet(downloadButtonStyle);

    if (!hasUpdateLink) {

    }
    m_downloadButton->setMinimumWidth(0); // Remove minimum width constraint

    // Show only download button (no close button, no remind later for force update)
    m_downloadButton->show();
    m_remindLaterButton->hide(); // Force update - no remind later
    m_upgradeButton->hide();
    m_closeButton->hide(); // Hide close button - only X icon to exit app

    // Make download button full width by setting stretch factor
    m_buttonLayout->setStretchFactor(m_downloadButton, 1);

    // Tăng khoảng cách giữa nút và nội dung bên trên
    m_buttonLayout->setContentsMargins(0, 15, 0, 0);  // Top margin 15px cho button layout
}

void NotificationDialog::setupNewDeviceLogoutNotification()
{
    m_notificationType = VersionUpdate; // Reuse VersionUpdate type for similar behavior

    // Set window title to "Thông báo"
    setWindowTitle("Thông báo");

    // Set warning icon
    m_iconLabel->setPixmap(style()->standardIcon(QStyle::SP_MessageBoxWarning).pixmap(32, 32));

    // Set title and message (removed "Ứng dụng sẽ đóng để bảo mật" line)
    m_titleLabel->setText("Phát hiện đăng nhập từ thiết bị khác");
    m_messageLabel->setText("Tài khoản đã được đăng nhập trên thiết bị khác.\n"
                           "Vui lòng đăng nhập lại nếu muốn tiếp tục sử dụng.");

    // Set dialog size - tăng chiều rộng lên 315px
    setFixedSize(315, 180);

    // Change button text to "Đóng"
    m_closeButton->setText("Đóng");
    m_closeButton->setMinimumWidth(0);

    // Show only close button (force logout - no other options)
    m_closeButton->show();
    m_downloadButton->hide();
    m_remindLaterButton->hide();
    m_upgradeButton->hide();

    // Make close button full width
    m_buttonLayout->setStretchFactor(m_closeButton, 1);

    // Set button layout margins
    m_buttonLayout->setContentsMargins(0, 15, 0, 0);
}

void NotificationDialog::setupAccountBlockedNotification()
{
    m_notificationType = VersionUpdate; // Reuse VersionUpdate type for similar behavior

    // Set window title to "Thông báo"
    setWindowTitle("Thông báo");

    // Set warning icon (same as new device detection)
    m_iconLabel->setPixmap(style()->standardIcon(QStyle::SP_MessageBoxWarning).pixmap(32, 32));

    // Set title and message according to user specification
    m_titleLabel->setText("Tài khoản bị khóa");
    m_messageLabel->setText("Tài khoản bị vô hiệu do vi phạm chính sách");

    // Set dialog size - same as new device dialog
    setFixedSize(315, 180);

    // Change button text to "Đóng"
    m_closeButton->setText("Đóng");
    m_closeButton->setMinimumWidth(0);

    // Show only close button (force logout - no other options)
    m_closeButton->show();
    m_downloadButton->hide();
    m_remindLaterButton->hide();
    m_upgradeButton->hide();

    // Make close button full width
    m_buttonLayout->setStretchFactor(m_closeButton, 1);

    // Set button layout margins
    m_buttonLayout->setContentsMargins(0, 15, 0, 0);
}

// REMOVED: setupBothNotifications - không sử dụng vì app hiển thị thông báo độc lập

void NotificationDialog::onUpgradeClicked()
{


    // Ẩn dialog ngay lập tức - user thấy dialog biến mất
    hide();



    // Emit signal sau khi đã ẩn dialog
    emit showPaymentFormRequested();



    // Delay delete để đảm bảo signal được xử lý hoàn toàn
    QTimer::singleShot(200, this, [this]() {

        accept();  // Proper cleanup

    });
}

void NotificationDialog::onDownloadClicked()
{

    emit downloadRequested();
    accept();
}

void NotificationDialog::onRemindLaterClicked()
{

    emit remindLaterRequested();
    accept();
}

void NotificationDialog::onCloseClicked()
{

    reject();
}
