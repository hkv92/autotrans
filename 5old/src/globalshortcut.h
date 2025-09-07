#ifndef GLOBALSHORTCUT_H
#define GLOBALSHORTCUT_H

#include <QObject>
#include <QString>
#include <QMap>
#include <QSet>
#include <windows.h>

class GlobalShortcut : public QObject
{
    Q_OBJECT

public:
    // Singleton pattern
    static GlobalShortcut* instance();
    ~GlobalShortcut();

    // Khởi tạo hook bàn phím
    bool initialize();
    
    // Cập nhật phím đặc biệt đã học (từ Learning Dialog)
    void updateLearnedKeys(const QMap<QString, DWORD> &learnedKeys);
    
    // Giải phóng hook bàn phím
    void cleanup();

signals:
    // Signal khi nhận/thả phím (cho MainWindow xử lý)
    void keyPressed(DWORD virtualKey);
    void keyReleased(DWORD virtualKey);

private:
    // Singleton instance
    static GlobalShortcut* m_instance;
    
    // Constructor riêng tư (singleton)
    GlobalShortcut(QObject* parent = nullptr);
    
    // Hook procedure (callback cho Windows)
    static LRESULT CALLBACK LowLevelKeyboardProc(
        int nCode, WPARAM wParam, LPARAM lParam);
    
    // Biến static
    static HHOOK s_keyboardHook;
    static bool s_isCtrlDown;
    static bool s_isShiftDown;
    static bool s_isAltDown;
    static bool s_isWinDown;
    
    // Danh sách phím đặc biệt đã học
    QMap<QString, DWORD> m_learnedKeys;
    
    // Bảng ánh xạ tên phím sang mã phím
    QMap<QString, DWORD> m_keyNameToCode;
    
    // Khởi tạo bảng ánh xạ tên phím
    void initKeyNameMap();
};

#endif // GLOBALSHORTCUT_H
