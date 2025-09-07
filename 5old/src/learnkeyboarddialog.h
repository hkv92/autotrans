#ifndef LEARNKEYBOARDDIALOG_H
#define LEARNKEYBOARDDIALOG_H

#include <QDialog>
#include <QTimer>
#include <QKeyEvent>
#include <QMouseEvent>
#include <QDateTime>
#include <QVector>
#include <QDebug>

#ifdef Q_OS_WIN
#include <windows.h>
#endif

QT_BEGIN_NAMESPACE
namespace Ui { class LearnKeyboardDialog; }
QT_END_NAMESPACE

// Cấu trúc thông tin phím học được - SIMPLIFIED
struct KeyLearningInfo {
    QString keyName;          // Tên phím (Fn)
    DWORD virtualKey;         // Virtual key code từ Qt Events
    DWORD scanCode;          // Scan code
    bool withCtrl;           // Có Ctrl không
    bool withShift;          // Có Shift không
    bool withAlt;            // Có Alt không
    bool withWin;            // Có Win không
    bool isWorking;          // Phím có hoạt động không
    qint64 timestamp;        // Thời gian học

    KeyLearningInfo() : virtualKey(0), scanCode(0), withCtrl(false),
                       withShift(false), withAlt(false), withWin(false),
                       isWorking(false), timestamp(0) {}
};

// Cấu trúc template phím đã học
struct LearnedKeyboardTemplate {
    QString machineModel;                    // Model máy tính
    QVector<KeyLearningInfo> learnedKeys;   // Danh sách phím đã học
    qint64 createdTime;                     // Thời gian tạo
    QString templateName;                   // Tên template

    LearnedKeyboardTemplate() : createdTime(0) {}
};

class LearnKeyboardDialog : public QDialog
{
    Q_OBJECT

public:
    LearnKeyboardDialog(QWidget *parent = nullptr);
    ~LearnKeyboardDialog();

signals:
    // Signal khi hoàn thành học
    void learningCompleted(const LearnedKeyboardTemplate &template_);

    // Signal khi hủy
    void learningCancelled();

protected:
    // Override để bắt key events (Qt Events Only)
    void keyPressEvent(QKeyEvent *event) override;
    bool eventFilter(QObject *obj, QEvent *event) override;
    void showEvent(QShowEvent *event) override;  // Thêm để ensure focus

    // Mouse events cho dragging
    void mousePressEvent(QMouseEvent *event) override;
    void mouseMoveEvent(QMouseEvent *event) override;
    void mouseReleaseEvent(QMouseEvent *event) override;

public slots:
    // Slot để nhận phím từ global hook (MainWindow)
    void onGlobalKeyPressed(DWORD virtualKey);

private slots:
    // Xử lý nút hủy
    void onCancelClicked();

    // Timeout handling
    void onListeningTimeout();

private:
    Ui::LearnKeyboardDialog *ui;

    // Danh sách phím cần học
    struct KeyToLearn {
        QString name;           // "Fn"
        QString instruction;    // "Nhấn phím Fn"
        QString hint;          // Gợi ý thêm
    };

    QVector<KeyToLearn> keysToLearn;    // Danh sách phím cần học
    int currentKeyIndex;                 // Index phím hiện tại

    // Timer cho timeout
    QTimer *listeningTimer;

    // Template đang học
    LearnedKeyboardTemplate currentTemplate;

    // Biến cho việc di chuyển dialog
    bool dragging = false;
    QPoint dragPosition;

    // Các hàm tiện ích
    void initializeKeysToLearn();       // Khởi tạo danh sách phím cần học
    void startLearningCurrentKey();     // Bắt đầu học phím hiện tại
    void processKeyPress(QKeyEvent *event); // Xử lý phím được nhấn
    void moveToNextKey();               // Chuyển sang phím tiếp theo
    void updateUI();                    // Cập nhật giao diện
    void finishLearning();              // Hoàn thành học
    void saveKeyInfo(const KeyLearningInfo &keyInfo); // Lưu thông tin phím
    KeyLearningInfo createKeyInfo(QKeyEvent *event); // Tạo KeyLearningInfo từ Qt event
    QString getMachineModel();          // Lấy model máy tính
    void setupCustomTitleBarStyle();    // Thiết lập style cho custom title bar
    void setupNativeWidgets();          // Thiết lập height cho buttons
    void applyLinkStyleToButtons();     // Apply AuthDialog link style to cancel button
    void applyWindowsRounding();        // Apply Windows 11 rounded corners (real, not CSS)

    // Debug helpers
    bool hasGrab() const { return keyboardGrabber() == this; }
};

#endif // LEARNKEYBOARDDIALOG_H
