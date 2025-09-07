#include "globalshortcut.h"

// Khởi tạo biến static
GlobalShortcut* GlobalShortcut::m_instance = nullptr;
HHOOK GlobalShortcut::s_keyboardHook = NULL;
bool GlobalShortcut::s_isCtrlDown = false;
bool GlobalShortcut::s_isShiftDown = false;
bool GlobalShortcut::s_isAltDown = false;
bool GlobalShortcut::s_isWinDown = false;

// Singleton instance
GlobalShortcut* GlobalShortcut::instance()
{
    if (!m_instance) {
        m_instance = new GlobalShortcut();
    }
    return m_instance;
}

GlobalShortcut::GlobalShortcut(QObject* parent)
    : QObject(parent)
{
    initKeyNameMap();

}

GlobalShortcut::~GlobalShortcut()
{
    cleanup();
}

void GlobalShortcut::initKeyNameMap()
{
    // Function keys
    m_keyNameToCode["F1"] = VK_F1;
    m_keyNameToCode["F2"] = VK_F2;
    m_keyNameToCode["F3"] = VK_F3;
    m_keyNameToCode["F4"] = VK_F4;
    m_keyNameToCode["F5"] = VK_F5;
    m_keyNameToCode["F6"] = VK_F6;
    m_keyNameToCode["F7"] = VK_F7;
    m_keyNameToCode["F8"] = VK_F8;
    m_keyNameToCode["F9"] = VK_F9;
    m_keyNameToCode["F10"] = VK_F10;
    m_keyNameToCode["F11"] = VK_F11;
    m_keyNameToCode["F12"] = VK_F12;
    
    // Letter keys
    for (int i = 0; i < 26; ++i) {
        QString letter = QString(QChar('A' + i));
        m_keyNameToCode[letter] = 'A' + i;
    }
    
    // Modifier keys
    m_keyNameToCode["Ctrl"] = VK_CONTROL;
    m_keyNameToCode["Shift"] = VK_SHIFT;
    m_keyNameToCode["Alt"] = VK_MENU;
    m_keyNameToCode["Win"] = VK_LWIN;
}

bool GlobalShortcut::initialize()
{

    
    if (s_keyboardHook != NULL) {

        return true;
    }
    
    // Thiết lập hook bàn phím cấp thấp
    s_keyboardHook = SetWindowsHookEx(
        WH_KEYBOARD_LL,
        GlobalShortcut::LowLevelKeyboardProc,
        GetModuleHandle(NULL),
        0
    );
    
    if (s_keyboardHook == NULL) {

        return false;
    }
    

    return true;
}

void GlobalShortcut::updateLearnedKeys(const QMap<QString, DWORD> &learnedKeys)
{


    // Merge learned keys với standard keys
    m_learnedKeys = learnedKeys;

    for (auto it = learnedKeys.begin(); it != learnedKeys.end(); ++it) {

    }


}

LRESULT CALLBACK GlobalShortcut::LowLevelKeyboardProc(int nCode, WPARAM wParam, LPARAM lParam)
{
    if (nCode < 0) {
        return CallNextHookEx(s_keyboardHook, nCode, wParam, lParam);
    }
    
    KBDLLHOOKSTRUCT* kbStruct = (KBDLLHOOKSTRUCT*)lParam;
    DWORD vkCode = kbStruct->vkCode;
    
    // Xử lý tất cả phím qua Windows Hook
    bool isKeyDown = (wParam == WM_KEYDOWN || wParam == WM_SYSKEYDOWN);
    
    if (m_instance) {
        if (isKeyDown) {
            emit m_instance->keyPressed(vkCode);
        } else {
            emit m_instance->keyReleased(vkCode);
        }
    }
    
    return CallNextHookEx(s_keyboardHook, nCode, wParam, lParam);
}

void GlobalShortcut::cleanup()
{
    if (s_keyboardHook != NULL) {
        UnhookWindowsHookEx(s_keyboardHook);
        s_keyboardHook = NULL;
    }
    
    m_learnedKeys.clear();
    
    // Reset modifier states
    s_isCtrlDown = false;
    s_isShiftDown = false;
    s_isAltDown = false;
    s_isWinDown = false;
    

}
