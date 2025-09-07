#ifndef POPUPWINDOW_H
#define POPUPWINDOW_H

#include <QDialog>
#include <QTimer>
#include <QPoint>
#include <QSettings>

#ifdef Q_OS_WIN
#include <windows.h>
#include <windowsx.h>
#endif

QT_BEGIN_NAMESPACE
namespace Ui { class PopupWindow; }
QT_END_NAMESPACE

class PopupWindow : public QDialog
{
    Q_OBJECT

public:
    explicit PopupWindow(QWidget *parent = nullptr);
    ~PopupWindow();

    // Đặt nội dung hiển thị
    void setTexts(const QString &originalText, const QString &translatedText);

    // Đặt thời gian tự động đóng
    void setTimeout(int seconds);

    // Đặt nhớ vị trí
    void setRememberPosition(bool remember);

    // Đồng bộ màu nền với cửa sổ chính
    void syncStyleWithParent();

    // Áp dụng theme từ ThemeManager
    void applyTheme();

    // Đặt width popup
    void setPopupWidth(int width);

signals:
    void positionChanged(const QPoint &position);
    void widthChanged(int width);

public slots:
    void closePopup();

private slots:
    void onCopyClicked();
    void onLockClicked();
    void onPinClicked();

protected:
    void showEvent(QShowEvent *event) override;
    void closeEvent(QCloseEvent *event) override;
    void mousePressEvent(QMouseEvent *event) override;
    void mouseMoveEvent(QMouseEvent *event) override;
    void mouseReleaseEvent(QMouseEvent *event) override;
    void resizeEvent(QResizeEvent *event) override;

#ifdef Q_OS_WIN
    bool nativeEvent(const QByteArray &eventType, void *message, qintptr *result) override;
#endif

private:
    Ui::PopupWindow *ui;
    QTimer *closeTimer;
    QSettings *settings;
    bool rememberPosition;
    int timeoutSeconds;

    // Biến cho việc di chuyển cửa sổ
    bool dragging;
    QPoint dragPosition;

    // Simple resize cho cạnh trái/phải
    bool resizing;
    int resizeStartX;
    int resizeStartWidth;
    static const int RESIZE_MARGIN = 8;  // 8px margin để detect resize

#ifdef Q_OS_WIN
    // Native resize support
    static const int BORDER_WIDTH = 3;   // Resize border width in pixels (giảm từ 5 xuống 3)
    static const int CORNER_SIZE = 10;   // Corner area size for diagonal resize
    int getHitTestResult(const QPoint &pos);
#endif

    // Pin functionality
    bool isPinned;
    bool isApplyingPinFlags;  // Flag để tránh load lại vị trí khi toggle pin
    bool flagsNeedUpdate;     // Flag để defer window flags update
    void updatePinIcon();
    void applyWindowFlags();
    void loadPinState();
    void savePinState();

    // Copy & Lock functionality
    bool isTextSelectionLocked;
    void updateLockIcon();
    void updateTextSelectionMode();
    void showCopyFeedback();
    void loadLockState();
    void saveLockState();



    // Lưu và tải vị trí
    void savePosition();
    void loadPosition();

    // Auto height functionality
    void adjustHeightToContent();

    // Simple resize functionality
    bool isOnLeftOrRightEdge(const QPoint &pos) const;
    void updateResizeCursor(const QPoint &pos);

    // Windows API rounded corners with resize compatibility
    void applyWindowsRounding();
};

#endif // POPUPWINDOW_H