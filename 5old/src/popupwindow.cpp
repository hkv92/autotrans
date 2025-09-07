#include "popupwindow.h"
#include "ui_popupwindow.h"
#include "thememanager.h"
#include "mainwindow.h"

#include <QScreen>
#include <QMouseEvent>
#include <QShowEvent>
#include <QCloseEvent>
#include <QApplication>
#include <QPalette>
#include <QColor>
#include <QClipboard>
#include <QTimer>
#include <QSettings>

#ifdef Q_OS_WIN
#include <windows.h>
#include <dwmapi.h>
#include <windowsx.h>
#endif

PopupWindow::PopupWindow(QWidget *parent)
    : QDialog(parent)
    , ui(new Ui::PopupWindow)
    , rememberPosition(true)
    , timeoutSeconds(10)
    , dragging(false)
    , resizing(false)
    , resizeStartX(0)
    , resizeStartWidth(0)
    , isPinned(false)  // Initialize pin state
    , isTextSelectionLocked(true)  // Will be overridden by loadLockState()
    , isApplyingPinFlags(false)  // Khởi tạo flag để tránh reload position
{

    ui->setupUi(this);

    // Set app icon cho PopupWindow
    QIcon appIcon(":/icon/autotrans.ico");
    setWindowIcon(appIcon);

    // Thiết lập cửa sổ với custom title bar
    setWindowFlags(Qt::Dialog | Qt::FramelessWindowHint);

    // Apply Windows API rounded corners with resize compatibility
    applyWindowsRounding();

    // Khởi tạo settings TRƯỚC KHI sử dụng
    settings = new QSettings("AutoTranslate", "AutoTranslate", this);

    // Khởi tạo timer đóng tự động
    closeTimer = new QTimer(this);
    connect(closeTimer, &QTimer::timeout, this, &PopupWindow::closePopup);

    // Kết nối tất cả buttons
    connect(ui->copyButton, &QPushButton::clicked, this, &PopupWindow::onCopyClicked);
    connect(ui->lockButton, &QPushButton::clicked, this, &PopupWindow::onLockClicked);
    connect(ui->pinButton, &QPushButton::clicked, this, &PopupWindow::onPinClicked);
    connect(ui->closeButton, &QPushButton::clicked, this, &PopupWindow::closePopup);

    // Initialize pin state (SAU KHI settings đã được khởi tạo)
    loadPinState();
    updatePinIcon();
    // Note: applyWindowFlags() sẽ được gọi trong showEvent()

    // Initialize lock state (SAU KHI settings đã được khởi tạo)
    loadLockState();
    updateLockIcon();
    updateTextSelectionMode();

    // Kết nối với ThemeManager để tự động cập nhật theme
    connect(ThemeManager::instance(), &ThemeManager::themeChanged, this, &PopupWindow::applyTheme);

    // Áp dụng theme hiện tại
    applyTheme();

    // Đảm bảo QTextEdit word wrap để tránh horizontal scroll
    ui->textEdit->setWordWrapMode(QTextOption::WrapAtWordBoundaryOrAnywhere);
    ui->textEdit->setLineWrapMode(QTextEdit::WidgetWidth);

    // Set size constraints for resize
    setMinimumSize(100, 20);  // Min height 20px như yêu cầu
    setMaximumSize(1200, 600);  // Max height 600px như yêu cầu

    // Enable mouse tracking cho resize cursor
    setMouseTracking(true);

    // Note: QSizeGrip không tương thích với FramelessWindowHint
    // Implement simple custom resize cho cạnh trái/phải


}

PopupWindow::~PopupWindow()
{
    delete ui;
}

void PopupWindow::setTexts(const QString &originalText, const QString &translatedText)
{


    try {
        // Chỉ hiển thị bản dịch (sử dụng textEdit thay vì translatedTextEdit)
        ui->textEdit->setText(translatedText);

        // Force adjust height after text is set - use QTimer to ensure it happens after show
        QTimer::singleShot(0, this, [this]() {
            adjustHeightToContent();

        });


    } catch (const std::exception& e) {

    }
}

void PopupWindow::setTimeout(int seconds)
{
    timeoutSeconds = seconds;
}

void PopupWindow::setRememberPosition(bool remember)
{
    rememberPosition = remember;
}

void PopupWindow::setPopupWidth(int width)
{
    // Clamp width trong range: 100-1200
    int clampedWidth = qBound(100, width, 1200);

    if (this->width() != clampedWidth) {
        resize(clampedWidth, height());

    }
}

void PopupWindow::closePopup()
{
    // Dừng timer và đóng cửa sổ
    closeTimer->stop();
    close();
}

void PopupWindow::showEvent(QShowEvent *event)
{
    QDialog::showEvent(event);

    // Re-apply Windows API rounded corners every time dialog shows (fix for reuse issue)
    applyWindowsRounding();

    // Apply window flags for pin state (chỉ khi popup được hiển thị)
    Qt::WindowFlags flags = Qt::Dialog | Qt::FramelessWindowHint;  // Khôi phục frameless cho custom design
    if (isPinned) {
        flags |= Qt::WindowStaysOnTopHint;

    }

    // Set flags and ensure window remains visible
    if (windowFlags() != flags) {
        setWindowFlags(flags);
        // MUST call show() after setWindowFlags() to make window visible again
        show();

    }

    // Chỉ load vị trí nếu không phải đang trong quá trình toggle pin
    // (isApplyingPinFlags sẽ được set trong applyWindowFlags)
    if (!isApplyingPinFlags) {
        // Nếu được cấu hình nhớ vị trí, tải vị trí đã lưu
        if (rememberPosition) {
            loadPosition();
        } else {
            // Hiển thị tại vị trí con trỏ chuột
            QPoint cursorPos = QCursor::pos();

            // Offset một chút để không che con trỏ
            cursorPos.setX(cursorPos.x() + 10);
            cursorPos.setY(cursorPos.y() + 10);

            // Đảm bảo popup không ra ngoài màn hình
            QScreen *screen = QApplication::primaryScreen();
            QRect screenGeometry = screen->availableGeometry();

            // Điều chỉnh nếu popup sẽ ra ngoài màn hình
            if (cursorPos.x() + width() > screenGeometry.right()) {
                cursorPos.setX(screenGeometry.right() - width());
            }
            if (cursorPos.y() + height() > screenGeometry.bottom()) {
                cursorPos.setY(screenGeometry.bottom() - height());
            }

            // Đảm bảo không âm
            if (cursorPos.x() < screenGeometry.left()) {
                cursorPos.setX(screenGeometry.left());
            }
            if (cursorPos.y() < screenGeometry.top()) {
                cursorPos.setY(screenGeometry.top());
            }

            move(cursorPos);

        }
    }

    // Bắt đầu timer nếu có cấu hình thời gian đóng và lớn hơn 0
    if (timeoutSeconds > 0) {
        closeTimer->start(timeoutSeconds * 1000); // Chuyển giây thành mili giây
    } else {
        // Dừng timer nếu đang chạy
        if (closeTimer->isActive()) {
            closeTimer->stop();
        }
    }
}

void PopupWindow::closeEvent(QCloseEvent *event)
{
    // Nếu đã cấu hình nhớ vị trí, lưu vị trí hiện tại
    if (rememberPosition) {
        savePosition();
    }

    // Dừng timer trước khi đóng
    closeTimer->stop();

    QDialog::closeEvent(event);
}

void PopupWindow::mousePressEvent(QMouseEvent *event)
{
#ifdef Q_OS_WIN
    // Let Windows handle resize through nativeEvent
    QDialog::mousePressEvent(event);
    return;
#endif

    // Original drag and resize code for non-Windows platforms
    if (event->button() == Qt::LeftButton) {
        // Check for resize first
        if (isOnLeftOrRightEdge(event->pos())) {
            resizing = true;
            resizeStartX = event->globalPosition().toPoint().x();
            resizeStartWidth = width();
            event->accept();

            return;
        }

        // Cho phép drag từ title bar (giờ ở bottom) hoặc content area
        QWidget *clickedWidget = childAt(event->pos());

        // Allow drag from title bar (bottom)
        bool canDragFromTitleBar = (clickedWidget == ui->customTitleBar ||
            (clickedWidget && clickedWidget->parent() == ui->customTitleBar));

        // Allow drag from content area (including disabled textEdit)
        bool canDragFromContent = false;

        if (clickedWidget == ui->contentWidget ||
            (clickedWidget && clickedWidget->parent() == ui->contentWidget)) {
            canDragFromContent = true;
        }

        // SPECIAL CASE: Handle textEdit for locked mode (allow drag when locked)
        if (clickedWidget == ui->textEdit ||
            (clickedWidget && clickedWidget->parent() == ui->textEdit)) {
            // Allow drag from textEdit when locked, normal behavior when unlocked
            if (isTextSelectionLocked) {
                canDragFromContent = true;

            }
        }

        // Don't allow drag from buttons
        bool isButton = (clickedWidget == ui->copyButton ||
                        clickedWidget == ui->lockButton ||
                        clickedWidget == ui->pinButton ||
                        clickedWidget == ui->closeButton);

        if ((canDragFromTitleBar || canDragFromContent) && !isButton) {
            dragging = true;
            dragPosition = event->globalPosition().toPoint() - frameGeometry().topLeft();
            event->accept();

        }
    }
}

void PopupWindow::mouseMoveEvent(QMouseEvent *event)
{
#ifdef Q_OS_WIN
    // Let Windows handle resize through nativeEvent
    QDialog::mouseMoveEvent(event);
    return;
#endif

    // Original drag and resize code for non-Windows platforms
    if (event->buttons() & Qt::LeftButton) {
        if (resizing) {
            // Perform resize
            int currentX = event->globalPosition().toPoint().x();
            int deltaX = currentX - resizeStartX;
            int newWidth = resizeStartWidth + deltaX;

            // Clamp width trong range: 100-1200
            newWidth = qBound(100, newWidth, 1200);

            // Apply resize
            resize(newWidth, height());
            event->accept();
        } else if (dragging) {
            // Perform drag
            move(event->globalPosition().toPoint() - dragPosition);



            event->accept();
        }
    } else {
        // Update cursor when hovering (no buttons pressed)
        updateResizeCursor(event->pos());
    }
}

void PopupWindow::mouseReleaseEvent(QMouseEvent *event)
{
#ifdef Q_OS_WIN
    // Let Windows handle resize through nativeEvent
    QDialog::mouseReleaseEvent(event);
    return;
#endif

    // Original code for non-Windows platforms
    if (event->button() == Qt::LeftButton) {
        if (resizing) {
            resizing = false;

            // Emit signal để update input trong MainWindow
            emit widthChanged(width());

            // Save position nếu remember position enabled
            if (rememberPosition) {
                savePosition();
            }


            event->accept();
        } else if (dragging) {
            dragging = false;

            // Save position nếu remember position enabled
            if (rememberPosition) {
                savePosition();
            }

            event->accept();
        }
    }
}

void PopupWindow::resizeEvent(QResizeEvent *event)
{
    // Call parent implementation first
    QDialog::resizeEvent(event);

    // Get new width
    int newWidth = event->size().width();

    // Only emit signal if width actually changed and is in valid range
    if (newWidth != event->oldSize().width() && newWidth >= 100 && newWidth <= 1200) {

        emit widthChanged(newWidth);
    }
}

void PopupWindow::savePosition()
{
    // Lưu vị trí hiện tại vào settings
    settings->setValue("popupWindowPosition", pos());
    settings->sync();

}

void PopupWindow::loadPosition()
{
    // Tải vị trí đã lưu từ settings
    QPoint savedPos = settings->value("popupWindowPosition", QPoint()).toPoint();

    // Kiểm tra nếu vị trí hợp lệ
    if (!savedPos.isNull()) {
        // Kiểm tra xem vị trí có nằm trong màn hình hiện tại không
        QScreen *screen = QApplication::primaryScreen();
        QRect screenGeometry = screen->availableGeometry();

        if (screenGeometry.contains(savedPos)) {
            move(savedPos);

        } else {
            // Nếu vị trí nằm ngoài màn hình, đặt cửa sổ ở giữa màn hình
            int x = (screenGeometry.width() - width()) / 2;
            int y = (screenGeometry.height() - height()) / 2;
            move(x, y);

        }
    } else {
        // Không có vị trí đã lưu, đặt cửa sổ ở giữa màn hình
        QScreen *screen = QApplication::primaryScreen();
        QRect geometry = screen->availableGeometry();
        int x = (geometry.width() - width()) / 2;
        int y = (geometry.height() - height()) / 2;
        move(x, y);
    }
}

void PopupWindow::syncStyleWithParent()
{
    // Lấy màu nền từ parent window (MainWindow)
    if (parentWidget()) {
        QPalette parentPalette = parentWidget()->palette();
        QColor backgroundColor = parentPalette.color(QPalette::Window);
        QColor textColor = parentPalette.color(QPalette::WindowText);

        // Tạo stylesheet cho popup window với custom title bar
        QString popupStyle = QString(
            "QDialog {"
            "    background-color: %1;"
            "    color: %2;"
            "    font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;"
            "    border: 1px solid #ccc;"
            "}"
            "QWidget#customTitleBar {"
            "    background-color: %1;"
            "    border-bottom: 1px solid #ccc;"
            "}"

            "QPushButton#closeButton {"
            "    background-color: transparent;"
            "    border: none;"
            "    color: %2;"
            "    font-size: 14px;"
            "    font-weight: bold;"
            "}"
            "QPushButton#closeButton:hover {"
            "    background-color: #e81123;"
            "    color: white;"
            "}"
        ).arg(backgroundColor.name(), textColor.name());

        // Tạo stylesheet cho QTextEdit với màu nền nhạt hơn một chút
        QColor editBackgroundColor = backgroundColor.lighter(105); // Nhạt hơn 5%
        QColor borderColor = parentPalette.color(QPalette::Mid);

        QString textEditStyle = QString(
            "QTextEdit {"
            "    background-color: %1;"
            "    border: 1px solid %2;"
            "    padding: 5px;"
            "    color: %3;"
            "    selection-background-color: %4;"
            "}"
        ).arg(editBackgroundColor.name(),
              borderColor.name(),
              textColor.name(),
              parentPalette.color(QPalette::Highlight).name());

        // Áp dụng stylesheet
        this->setStyleSheet(popupStyle);
        ui->textEdit->setStyleSheet(textEditStyle);
    } else {
        // Fallback nếu không có parent
        this->setStyleSheet(
            "QDialog {"
            "    background-color: #f0f0f0;"
            "    color: #333;"
            "    font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;"
            "    border: 1px solid #ccc;"
            "}"
            "QWidget#customTitleBar {"
            "    background-color: #f0f0f0;"
            "    border-bottom: 1px solid #ccc;"
            "}"

            "QPushButton#closeButton {"
            "    background-color: transparent;"
            "    border: none;"
            "    color: #333;"
            "    font-size: 14px;"
            "    font-weight: bold;"
            "}"
            "QPushButton#closeButton:hover {"
            "    background-color: #e81123;"
            "    color: white;"
            "}"
        );

        ui->textEdit->setStyleSheet(
            "QTextEdit {"
            "    background-color: #e8e8e8;"
            "    border: 1px solid #ccc;"
            "    padding: 5px;"
            "    color: #111;"
            "}"
        );
    }
}

void PopupWindow::applyTheme()
{
    // SIMPLE LOGIC - Lấy màu từ ThemeManager (single source of truth)
    QColor bgColor = ThemeManager::instance()->getBackgroundColor();
    QColor textColor = ThemeManager::instance()->getTextColor();

    // SEAMLESS DESIGN - Popup như một khối đồng nhất với rounded corners
    this->setStyleSheet(QString(
        "QDialog {"
        "    background-color: %1;"
        "    color: %2;"
        "    border: 1px solid %3;"
        "    border-radius: 8px;"
        "}"
        "QWidget#customTitleBar {"
        "    background-color: %4;"  // ← DARKER BACKGROUND FOR ACCENT (updated index)
        "    border: none;"
        "}"
        "QWidget#contentWidget {"
        "    background-color: %1;"  // ← CÙNG MÀU NỀN
        "    border: none;"
        "}"

        "QPushButton#copyButton {"
        "    background-color: transparent;"
        "    border: none;"
        "    color: %2;"
        "    font-size: 12px;"
        "    margin-top: 2px;"
        "    margin-bottom: 2px;"
        "    border-radius: 4px;"
        "}"
        "QPushButton#copyButton:hover {"
        "    background-color: rgba(255, 255, 255, 0.1);"
        "    margin-top: 0px;"
        "    margin-bottom: 4px;"
        "}"
        "QPushButton#lockButton {"
        "    background-color: transparent;"
        "    border: none;"
        "    color: %2;"
        "    font-size: 12px;"
        "    margin-top: 2px;"
        "    margin-bottom: 2px;"
        "    border-radius: 4px;"
        "}"
        "QPushButton#lockButton:hover {"
        "    background-color: rgba(255, 255, 255, 0.1);"
        "    margin-top: 0px;"
        "    margin-bottom: 4px;"
        "}"
        "QPushButton#pinButton {"
        "    background-color: transparent;"
        "    border: none;"
        "    color: %2;"
        "    font-size: 12px;"
        "    margin-top: 2px;"
        "    margin-bottom: 2px;"
        "    border-radius: 4px;"
        "}"
        "QPushButton#pinButton:hover {"
        "    background-color: rgba(255, 255, 255, 0.1);"
        "    margin-top: 0px;"
        "    margin-bottom: 4px;"
        "}"
        "QPushButton#closeButton {"
        "    background-color: transparent;"
        "    border: none;"
        "    color: %2;"
        "    font-size: 14px;"
        "    font-weight: bold;"
        "    margin-top: 2px;"
        "    margin-bottom: 2px;"
        "    border-radius: 4px;"
        "}"
        "QPushButton#closeButton:hover {"
        "    background-color: #e81123;"
        "    color: white;"
        "    margin-top: 0px;"
        "    margin-bottom: 4px;"
        "}"
        "QTextEdit {"
        "    background-color: %1;"  // ← CÙNG MÀU NỀN VỚI POPUP
        "    color: %2;"
        "    border: none;"  // ← BỎ VIỀN CONTAINER
        "    padding-top: 0px;"     // ← TOP: 0px - chạm sát cạnh trên
        "    padding-left: 0px;"    // ← LEFT: 0px - chạm sát cạnh trái
        "    padding-right: 0px;"   // ← RIGHT: 0px - chạm sát cạnh phải
        "    padding-bottom: 4px;"  // ← BOTTOM: 4px - khoảng cách với title bar
        "    selection-background-color: %5;"  // ← UPDATED INDEX
        "}"
        "QTextEdit:disabled {"
        "    background-color: %1;"  // ← SAME BACKGROUND WHEN DISABLED
        "    color: %2;"
        "    border: none;"
        "    padding-top: 0px;"
        "    padding-left: 0px;"
        "    padding-right: 0px;"
        "    padding-bottom: 4px;"
        "    selection-background-color: %5;"
        "}"
    ).arg(bgColor.name())                                                    // %1 - Main background
     .arg(textColor.name())                                                  // %2 - Text color
     .arg(ThemeManager::instance()->isDarkMode() ? "#3f3f46" : "#cccccc")   // %3 - Border color (consistent with LearnKeyboardDialog)
     .arg(ThemeManager::instance()->isDarkMode() ?
          bgColor.darker(120).name() : bgColor.darker(110).name())          // %4 - Darker title bar
     .arg(ThemeManager::instance()->isDarkMode() ? "#264f78" : ThemeManager::instance()->getPrimaryButtonColor().name())); // %5 - Centralized primary color (Phase 3.3)


}

// ================================
// PIN FUNCTIONALITY
// ================================

void PopupWindow::onPinClicked()
{


    isPinned = !isPinned;
    savePinState();
    updatePinIcon();
    applyWindowFlags();


}

void PopupWindow::updatePinIcon()
{
    if (isPinned) {
        ui->pinButton->setText("📍");  // Round pushpin - pinned
        ui->pinButton->setToolTip("Bỏ ghim popup");
    } else {
        ui->pinButton->setText("📌");  // Pin - unpinned
        ui->pinButton->setToolTip("Ghim popup luôn hiển thị trên cùng");
    }
}

void PopupWindow::applyWindowFlags()
{
    try {
        // Set flag để showEvent biết đang trong quá trình apply pin flags
        isApplyingPinFlags = true;

        // Save current state before changing flags
        bool wasVisible = isVisible();
        QPoint currentPos = pos();
        QSize currentSize = size();

        Qt::WindowFlags flags = Qt::Dialog | Qt::FramelessWindowHint;

        if (isPinned) {
            flags |= Qt::WindowStaysOnTopHint;  // Always on top

        } else {

        }

        // Apply new flags
        setWindowFlags(flags);

        // Restore window state if it was visible
        if (wasVisible) {
            // Restore position and size
            move(currentPos);
            resize(currentSize);

            // Show window again
            show();

            // Ensure window is raised and activated
            raise();
            activateWindow();


        }

        // Reset flag sau khi xong
        isApplyingPinFlags = false;
    } catch (const std::exception& e) {

        isApplyingPinFlags = false;
    }
}

void PopupWindow::loadPinState()
{
    if (settings) {
        isPinned = settings->value("popup_pinned", false).toBool();

    } else {
        isPinned = false;  // Default unpinned
    }
}

void PopupWindow::savePinState()
{
    if (settings) {
        settings->setValue("popup_pinned", isPinned);

    }
}

void PopupWindow::loadLockState()
{
    if (settings) {
        isTextSelectionLocked = settings->value("popup_locked", true).toBool();

    } else {
        isTextSelectionLocked = true;  // Default locked
    }
}

void PopupWindow::saveLockState()
{
    if (settings) {
        settings->setValue("popup_locked", isTextSelectionLocked);

    }
}

// ================================
// COPY & LOCK FUNCTIONALITY
// ================================

void PopupWindow::onCopyClicked()
{


    // Get all text from textEdit
    QString allText = ui->textEdit->toPlainText();

    if (!allText.isEmpty()) {
        // Get MainWindow reference to temporarily disable clipboard monitoring
        MainWindow* mainWindow = qobject_cast<MainWindow*>(parent());

        if (mainWindow) {
            // Temporarily disable clipboard monitoring to prevent translation loop
            mainWindow->setClipboardMonitoringEnabled(false);

        }

        // Copy to clipboard
        QClipboard *clipboard = QApplication::clipboard();
        clipboard->setText(allText);

        // Show feedback popup
        showCopyFeedback();



        if (mainWindow) {
            // Re-enable clipboard monitoring after 100ms delay
            QTimer::singleShot(100, [mainWindow]() {
                mainWindow->setClipboardMonitoringEnabled(true);

            });
        }
    } else {

    }
}

void PopupWindow::onLockClicked()
{


    // Toggle lock state
    isTextSelectionLocked = !isTextSelectionLocked;

    // Save state to settings
    saveLockState();

    // Update UI
    updateLockIcon();
    updateTextSelectionMode();


}

void PopupWindow::updateLockIcon()
{
    if (isTextSelectionLocked) {
        ui->lockButton->setText("🔒");  // Locked
        ui->lockButton->setToolTip("Mở khóa để chọn text");
    } else {
        ui->lockButton->setText("🔓");  // Unlocked
        ui->lockButton->setToolTip("Khoá để di chuyển");
    }
}

void PopupWindow::updateTextSelectionMode()
{
    if (isTextSelectionLocked) {
        // DISABLE SELECTION but KEEP SCROLL: Only disable text interaction, not the widget
        ui->textEdit->setTextInteractionFlags(Qt::NoTextInteraction);
        ui->textEdit->setCursor(Qt::ArrowCursor);


    } else {
        // ENABLE: Normal text interaction
        ui->textEdit->setTextInteractionFlags(Qt::TextSelectableByMouse | Qt::TextSelectableByKeyboard);
        ui->textEdit->setCursor(Qt::IBeamCursor);


    }
}

void PopupWindow::showCopyFeedback()
{
    // Simple debug message instead of popup

}



// ================================
// AUTO HEIGHT FUNCTIONALITY
// ================================

void PopupWindow::adjustHeightToContent()
{
    // Get layout components
    int titleBarHeight = ui->customTitleBar->height();
    int contentMargins = ui->contentLayout->contentsMargins().top() + ui->contentLayout->contentsMargins().bottom();

    // Calculate available width for text
    int availableWidth = width() - ui->contentLayout->contentsMargins().left() - ui->contentLayout->contentsMargins().right();

    // Get text content height
    QTextDocument *doc = ui->textEdit->document();
    doc->setTextWidth(availableWidth);
    int contentHeight = static_cast<int>(doc->size().height());

    // Calculate total required height
    int requiredHeight = contentHeight + contentMargins + titleBarHeight + 10;

    // Apply constraints: min 20px, max 600px
    int minHeight = 20;
    int maxHeight = 600;
    int finalHeight = qBound(minHeight, requiredHeight, maxHeight);

    // Simple: Always allow scroll when needed, QTextEdit handles it automatically
    ui->textEdit->setVerticalScrollBarPolicy(Qt::ScrollBarAsNeeded);
    ui->textEdit->setHorizontalScrollBarPolicy(Qt::ScrollBarAlwaysOff);

    // Apply new height - QTextEdit will scroll if content doesn't fit
    resize(width(), finalHeight);


}

// ================================
// SIMPLE RESIZE FUNCTIONALITY
// ================================

bool PopupWindow::isOnLeftOrRightEdge(const QPoint &pos) const
{
    int windowWidth = width();

    // Debug info


    // Check left edge
    if (pos.x() <= RESIZE_MARGIN) {

        return true;
    }

    // Check right edge
    if (pos.x() >= windowWidth - RESIZE_MARGIN) {

        return true;
    }


    return false;
}

void PopupWindow::updateResizeCursor(const QPoint &pos)
{
    if (isOnLeftOrRightEdge(pos)) {
        setCursor(Qt::SizeHorCursor);  // ↔ cursor
    } else {
        setCursor(Qt::ArrowCursor);    // Normal cursor
    }
}

// ================================
// WINDOWS NATIVE RESIZE
// ================================

#ifdef Q_OS_WIN

bool PopupWindow::nativeEvent(const QByteArray &eventType, void *message, qintptr *result)
{
    if (eventType != "windows_generic_MSG")
        return QDialog::nativeEvent(eventType, message, result);

    MSG *msg = static_cast<MSG*>(message);

    switch (msg->message) {
    case WM_NCHITTEST: {
        // Get mouse position in screen coordinates
        int screenX = GET_X_LPARAM(msg->lParam);
        int screenY = GET_Y_LPARAM(msg->lParam);

        // Get window position in screen coordinates
        RECT windowRect;
        GetWindowRect((HWND)winId(), &windowRect);

        // Calculate position relative to window (in physical pixels)
        int physicalX = screenX - windowRect.left;
        int physicalY = screenY - windowRect.top;

        // Get actual DPI scaling
        // Method 1: Compare Qt size with Windows size
        int windowWidth = windowRect.right - windowRect.left;
        int qtWidth = this->width();
        qreal dpiScale = (qreal)windowWidth / (qreal)qtWidth;

        // Convert to logical pixels (Qt coordinates)
        int logicalX = qRound(physicalX / dpiScale);
        int logicalY = qRound(physicalY / dpiScale);

        QPoint localPos(logicalX, logicalY);

        // Validate position is within bounds
        if (localPos.x() < 0 || localPos.x() >= this->width() ||
            localPos.y() < 0 || localPos.y() >= this->height()) {
            // Position is outside window, let Windows handle it
            return QDialog::nativeEvent(eventType, message, result);
        }

        // Debug output


        // Get hit test result
        int hitTest = getHitTestResult(localPos);

        if (hitTest != HTNOWHERE && hitTest != HTCLIENT) {
            *result = hitTest;

            return true;
        }
        break;
    }
    }

    return QDialog::nativeEvent(eventType, message, result);
}

int PopupWindow::getHitTestResult(const QPoint &pos)
{
    // Use Qt's geometry - it knows the correct logical coordinates
    int width = this->width();
    int height = this->height();

    // Debug output


    // Check if text is locked and we're clicking on the text area
    // If locked, the entire text area becomes draggable
    if (isTextSelectionLocked) {
        QWidget *child = childAt(pos);
        if (child == ui->textEdit || (child && child->parent() == ui->textEdit)) {

            return HTCAPTION;  // Make text area draggable when locked
        }
    }

    // Check if we're in the title bar area (bottom 20px)
    // But exclude the very bottom edge for resize
    if (pos.y() > height - 20 && pos.y() < height - BORDER_WIDTH) {
        // Check if we're on a button
        QWidget *child = childAt(pos);
        if (child && (child->objectName() == "copyButton" ||
                     child->objectName() == "lockButton" ||
                     child->objectName() == "pinButton" ||
                     child->objectName() == "closeButton")) {
            return HTCLIENT;
        }
        return HTCAPTION;
    }

    // Edge detection with clear boundaries
    // Using <= and >= for inclusive boundaries
    bool onLeft = pos.x() >= 0 && pos.x() <= BORDER_WIDTH;
    bool onRight = pos.x() >= (width - BORDER_WIDTH - 1) && pos.x() < width;
    bool onTop = pos.y() >= 0 && pos.y() <= BORDER_WIDTH;
    bool onBottom = pos.y() >= (height - BORDER_WIDTH - 1) && pos.y() < height;

    // Debug edge detection
    if (onLeft || onRight || onTop || onBottom) {

    }

    // Corners (priority)
    const int CORNER = 10;
    if (onTop && onLeft && pos.x() < CORNER && pos.y() < CORNER) {
        return HTTOPLEFT;
    }
    if (onTop && onRight && pos.x() > width - CORNER && pos.y() < CORNER) {
        return HTTOPRIGHT;
    }
    if (onBottom && onLeft && pos.x() < CORNER && pos.y() > height - CORNER) {
        return HTBOTTOMLEFT;
    }
    if (onBottom && onRight && pos.x() > width - CORNER && pos.y() > height - CORNER) {
        return HTBOTTOMRIGHT;
    }

    // Edges
    if (onTop) return HTTOP;
    if (onBottom) return HTBOTTOM;
    if (onLeft) return HTLEFT;
    if (onRight) return HTRIGHT;

    // Client area
    return HTCLIENT;
}

#endif

// ================================
// WINDOWS API ROUNDED CORNERS
// ================================

void PopupWindow::applyWindowsRounding()
{
#ifdef Q_OS_WIN
    // Apply Windows 11 rounded corners using DWM API (conditional approach)
    HWND hwnd = reinterpret_cast<HWND>(winId());
    if (hwnd) {
        // Define the corner preference enum values
        enum DWM_WINDOW_CORNER_PREFERENCE {
            DWMWCP_DEFAULT = 0,
            DWMWCP_DONOTROUND = 1,
            DWMWCP_ROUND = 2,
            DWMWCP_ROUNDSMALL = 3
        };

        // Set rounded corners (same as LearnKeyboardDialog)
        DWM_WINDOW_CORNER_PREFERENCE preference = DWMWCP_ROUND;
        HRESULT hr = DwmSetWindowAttribute(hwnd,
                                         33, // DWMWA_WINDOW_CORNER_PREFERENCE
                                         &preference,
                                         sizeof(preference));

        if (SUCCEEDED(hr)) {

        } else {

        }
    } else {

    }
#else

#endif
} // Q_OS_WIN