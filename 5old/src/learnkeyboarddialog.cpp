#include "learnkeyboarddialog.h"
#include "ui_learnkeyboarddialog.h"
#include "globalshortcut.h"
#include "thememanager.h"

#include <QApplication>
#include <QKeyEvent>
#include <QMouseEvent>

#ifdef Q_OS_WIN
#include <windows.h>
#include <dwmapi.h>
#pragma comment(lib, "dwmapi.lib")
#endif

LearnKeyboardDialog::LearnKeyboardDialog(QWidget *parent)
    : QDialog(parent)
    , ui(new Ui::LearnKeyboardDialog)
    , currentKeyIndex(0)
{
    ui->setupUi(this);

    // Set app icon cho LearnKeyboardDialog
    QIcon appIcon(":/icon/autotrans.ico");
    setWindowIcon(appIcon);

    // Thiết lập dialog không có tiêu đề (frameless)
    setWindowFlags(Qt::Dialog | Qt::FramelessWindowHint);
    // KHÔNG dùng WA_TranslucentBackground để tránh viền trong suốt
    setFixedSize(size());

    // Apply Windows 11 rounded corners (real, not CSS)
    applyWindowsRounding();

    // Khởi tạo timer
    listeningTimer = new QTimer(this);
    listeningTimer->setSingleShot(true);
    connect(listeningTimer, &QTimer::timeout, this, &LearnKeyboardDialog::onListeningTimeout);

    // Kết nối cancel button only (removed skip button)
    connect(ui->cancelButton, &QPushButton::clicked, this, &LearnKeyboardDialog::onCancelClicked);

    // Kết nối với ThemeManager để tự động cập nhật theme
    connect(ThemeManager::instance(), &ThemeManager::themeChanged, this, &LearnKeyboardDialog::setupCustomTitleBarStyle);
    connect(ThemeManager::instance(), &ThemeManager::themeChanged, this, &LearnKeyboardDialog::applyLinkStyleToButtons);
    connect(ThemeManager::instance(), &ThemeManager::themeChanged, this, &LearnKeyboardDialog::updateUI);

    // Áp dụng custom styling cho title bar
    setupCustomTitleBarStyle();

    // Setup native widget styling cho buttons (32px height)
    setupNativeWidgets();

    // Cho phép drag qua instructionLabel - text không block mouse events
    ui->instructionLabel->setAttribute(Qt::WA_TransparentForMouseEvents, true);



    // Thiết lập để nhận key events
    setFocusPolicy(Qt::StrongFocus);
    installEventFilter(this);

    // Khởi tạo template
    currentTemplate.machineModel = getMachineModel();
    currentTemplate.createdTime = QDateTime::currentMSecsSinceEpoch();
    currentTemplate.templateName = QString("Custom Template - %1").arg(currentTemplate.machineModel);

    // Khởi tạo danh sách phím cần học
    initializeKeysToLearn();

    // Bắt đầu học phím đầu tiên
    startLearningCurrentKey();

    // Focus sẽ được setup trong showEvent


}

void LearnKeyboardDialog::setupCustomTitleBarStyle()
{
    // Apply NotificationDialog-style CSS for consistency
    QString bgColor = ThemeManager::instance()->isDarkMode() ? "#1e1e1e" : "#e8e8e8";
    QString textColor = ThemeManager::instance()->isDarkMode() ? "#ffffff" : "#333333";
    QString borderColor = ThemeManager::instance()->isDarkMode() ? "#3f3f46" : "#cccccc";

    QString notificationStyle = QString(
        "QDialog {"
        "    background-color: %1;"
        "    color: %2;"
        "    border: 1px solid %3;"
        "    border-radius: 8px;"
        "    font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;"
        "}"
        "QLabel {"
        "    color: %2;"
        "    background-color: transparent;"
        "    border: none;"
        "}"
    ).arg(bgColor, textColor, borderColor);

    this->setStyleSheet(notificationStyle);


}

void LearnKeyboardDialog::mousePressEvent(QMouseEvent *event)
{
    if (event->button() == Qt::LeftButton) {
        // Cho phép drag từ bất kỳ đâu trên dialog (vì không có tiêu đề)
        dragging = true;
        dragPosition = event->globalPosition().toPoint() - frameGeometry().topLeft();
        event->accept();

    }
}

void LearnKeyboardDialog::mouseMoveEvent(QMouseEvent *event)
{
    if (event->buttons() & Qt::LeftButton && dragging) {
        move(event->globalPosition().toPoint() - dragPosition);
        event->accept();
    }
}

void LearnKeyboardDialog::mouseReleaseEvent(QMouseEvent *event)
{
    if (event->button() == Qt::LeftButton) {
        dragging = false;
        event->accept();
    }
}

LearnKeyboardDialog::~LearnKeyboardDialog()
{
    // **RELEASE KEYBOARD khi đóng dialog**
    releaseKeyboard();


    delete ui;
}

void LearnKeyboardDialog::initializeKeysToLearn()
{
    keysToLearn.clear();

    // Chỉ học phím Fn
    keysToLearn.append({"Fn", "Nhấn phím Fn", "Phím đặc biệt của laptop - thường ở góc trái dưới"});


}

void LearnKeyboardDialog::startLearningCurrentKey()
{


    if (currentKeyIndex >= keysToLearn.size()) {

        finishLearning();
        return;
    }

    const KeyToLearn &currentKey = keysToLearn[currentKeyIndex];



    // Cập nhật UI
    updateUI();

    // Thiết lập timeout cho phím đặc biệt như Fn (10 giây)
    if (currentKey.name == "Fn") {
        listeningTimer->stop(); // Dừng timer cũ nếu có
        listeningTimer->start(10000); // 10 giây timeout cho Fn

    } else {
        listeningTimer->stop(); // Dừng timer cho phím bình thường
    }


}

void LearnKeyboardDialog::updateUI()
{
    if (currentKeyIndex >= keysToLearn.size()) return;

    const KeyToLearn &currentKey = keysToLearn[currentKeyIndex];

    // Format text với layout ngắt dòng: "Hãy nhấn phím" trên, "Fn" to ở dưới
    QString accentColor = ThemeManager::instance()->getAccentButtonColor().name();
    QString formattedText = QString(
        "<div style='text-align: center;'>"
        "<div style='font-size: 16px; font-weight: bold; margin-bottom: 10px;'>"
        "Hãy nhấn phím"
        "</div>"
        "<div style='font-size: 50px; font-weight: bold; color: %1;'>"
        "Fn"
        "</div>"
        "</div>"
    ).arg(accentColor);

    ui->instructionLabel->setText(formattedText);


}

void LearnKeyboardDialog::keyPressEvent(QKeyEvent *event)
{


    // Test với bất kỳ phím nào
    processKeyPress(event);

    // Prevent default handling
    event->accept();
}

bool LearnKeyboardDialog::eventFilter(QObject *obj, QEvent *event)
{
    if (event->type() == QEvent::KeyPress) {
        QKeyEvent *keyEvent = static_cast<QKeyEvent*>(event);

        processKeyPress(keyEvent);
        return true; // Consume event
    }
    return QDialog::eventFilter(obj, event);
}

void LearnKeyboardDialog::processKeyPress(QKeyEvent *event)
{


    if (currentKeyIndex >= keysToLearn.size()) {

        return;
    }

    const QString currentKeyName = keysToLearn[currentKeyIndex].name;



    // Kiểm tra phím đặc biệt như Fn
    uint32_t vk = event->nativeVirtualKey();

    // Xử lý phím Fn đặc biệt (VK = 255)
    if (currentKeyName == "Fn") {
        if (vk == 255 || vk == 0xFF) {


            // Tạo thông tin phím cho Fn
            KeyLearningInfo keyInfo = createKeyInfo(event);
            keyInfo.keyName = currentKeyName;
            keyInfo.isWorking = true;

            // Lưu vào template
            saveKeyInfo(keyInfo);



            // Chuyển sang phím tiếp theo sau 1 giây
            QTimer::singleShot(1000, this, &LearnKeyboardDialog::moveToNextKey);
            return;
        } else {

            return; // Chờ phím Fn đúng
        }
    }

    // Xử lý các phím bình thường khác
    // Tạo thông tin phím từ Qt event
    KeyLearningInfo keyInfo = createKeyInfo(event);
    keyInfo.keyName = currentKeyName;
    keyInfo.isWorking = true;



    // Lưu vào template
    saveKeyInfo(keyInfo);



    // Chuyển sang phím tiếp theo sau 1 giây
    QTimer::singleShot(1000, this, &LearnKeyboardDialog::moveToNextKey);
}

KeyLearningInfo LearnKeyboardDialog::createKeyInfo(QKeyEvent *event)
{
    KeyLearningInfo info;

    info.virtualKey = event->nativeVirtualKey();
    info.scanCode = event->nativeScanCode();
    info.timestamp = QDateTime::currentMSecsSinceEpoch();



    // Kiểm tra modifiers
    Qt::KeyboardModifiers mods = event->modifiers();
    info.withCtrl = mods & Qt::ControlModifier;
    info.withShift = mods & Qt::ShiftModifier;
    info.withAlt = mods & Qt::AltModifier;
    info.withWin = mods & Qt::MetaModifier;



    return info;
}

void LearnKeyboardDialog::saveKeyInfo(const KeyLearningInfo &keyInfo)
{
    currentTemplate.learnedKeys.append(keyInfo);

}

void LearnKeyboardDialog::moveToNextKey()
{

    currentKeyIndex++;

    startLearningCurrentKey();
}

// Skip functionality removed - only cancel button remains

void LearnKeyboardDialog::onCancelClicked()
{
    // Hủy trực tiếp không cần thông báo


    // **RELEASE KEYBOARD khi cancel**
    releaseKeyboard();


    emit learningCancelled();
    reject();
}

void LearnKeyboardDialog::onListeningTimeout()
{
    // Không có timeout - method này không được gọi

}

void LearnKeyboardDialog::finishLearning()
{


    for (const auto &key : currentTemplate.learnedKeys) {

    }

    emit learningCompleted(currentTemplate);
    accept();
}

QString LearnKeyboardDialog::getMachineModel()
{
    return "Custom Computer";
}

void LearnKeyboardDialog::setupNativeWidgets()
{


    // Apply link style to cancel button only
    applyLinkStyleToButtons();

    // Bỏ default button behavior để không có viền xanh
    ui->cancelButton->setDefault(false);
    ui->cancelButton->setAutoDefault(false);


}

void LearnKeyboardDialog::applyLinkStyleToButtons()
{
    // Apply link style to cancel button only (skip button removed)


    // Get theme colors
    QString textColor = ThemeManager::instance()->getTextColor().name();

    // Link style CSS - hover chỉ có gạch chân, không đổi màu
    QString linkStyle = QString(
        "QPushButton {"
        "    background-color: transparent;"
        "    border: none;"
        "    color: %1;"
        "    font-weight: normal;"
        "    text-decoration: none;"
        "    padding: 8px 16px;"
        "}"
        "QPushButton:hover {"
        "    text-decoration: underline;"
        "    color: %1;"  // Giữ nguyên màu text, không đổi màu
        "}"
        "QPushButton:pressed {"
        "    color: %1;"  // Giữ nguyên màu text
        "}"
    ).arg(textColor);

    // Apply to cancel button only
    ui->cancelButton->setStyleSheet(linkStyle);

    // Set flat property for link appearance
    ui->cancelButton->setFlat(true);


}

void LearnKeyboardDialog::applyWindowsRounding()
{
#ifdef Q_OS_WIN
    // Apply Windows 11 rounded corners using DWM API (same as MainWindow)
    HWND hwnd = reinterpret_cast<HWND>(winId());
    if (hwnd) {
        // Define the corner preference enum values
        enum DWM_WINDOW_CORNER_PREFERENCE {
            DWMWCP_DEFAULT = 0,
            DWMWCP_DONOTROUND = 1,
            DWMWCP_ROUND = 2,
            DWMWCP_ROUNDSMALL = 3
        };

        // Set rounded corners (same as MainWindow)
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

// Skip functionality removed - methods deleted

void LearnKeyboardDialog::showEvent(QShowEvent *event)
{
    QDialog::showEvent(event);

    // Chờ dialog hiển thị hoàn toàn rồi mới grab keyboard
    QTimer::singleShot(100, this, [this]() {
        grabKeyboard();
        setFocus();
        activateWindow();
        raise();


    });


}

void LearnKeyboardDialog::onGlobalKeyPressed(DWORD virtualKey)
{


    if (currentKeyIndex >= keysToLearn.size()) {
        return;
    }

    const QString currentKeyName = keysToLearn[currentKeyIndex].name;

    // Chỉ xử lý phím Fn từ global hook
    if (currentKeyName == "Fn" && virtualKey == 255) {


        // Tạo KeyLearningInfo cho phím Fn
        KeyLearningInfo keyInfo;
        keyInfo.keyName = "Fn";
        keyInfo.virtualKey = virtualKey;
        keyInfo.scanCode = 0; // Không có scan code từ global hook
        keyInfo.withCtrl = false;
        keyInfo.withShift = false;
        keyInfo.withAlt = false;
        keyInfo.withWin = false;
        keyInfo.isWorking = true;
        keyInfo.timestamp = QDateTime::currentMSecsSinceEpoch();

        // Lưu vào template
        saveKeyInfo(keyInfo);



        // Chuyển sang phím tiếp theo sau 1 giây
        QTimer::singleShot(1000, this, &LearnKeyboardDialog::moveToNextKey);
    }
}
