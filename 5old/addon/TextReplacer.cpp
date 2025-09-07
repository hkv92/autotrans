#include "TextReplacer.h"
#include <windows.h>

// Định nghĩa hàm để lấy thông tin về cửa sổ và control đang hoạt động
BOOL GetFocusedControlInfo(HWND* hwndFocus, DWORD* processId, HWND* hwndActive) {
    // Lấy cửa sổ đang hoạt động
    *hwndActive = GetForegroundWindow();
    if (!*hwndActive) {
        return FALSE;
    }

    // Lấy process ID của cửa sổ đang hoạt động
    GetWindowThreadProcessId(*hwndActive, processId);
    
    // Lấy control đang focus
    *hwndFocus = GetFocus();
    if (!*hwndFocus) {
        // Nếu không lấy được control focus, sử dụng cửa sổ đang hoạt động
        *hwndFocus = *hwndActive;
    }
    
    return TRUE;
}

// Hàm lấy văn bản từ clipboard
BOOL GetTextFromClipboard(wchar_t* buffer, int bufferSize, int* textLength) {
    if (!OpenClipboard(NULL)) {
        return FALSE;
    }
    
    HANDLE hData = GetClipboardData(CF_UNICODETEXT);
    if (!hData) {
        CloseClipboard();
        return FALSE;
    }
    
    wchar_t* clipboardText = (wchar_t*)GlobalLock(hData);
    if (!clipboardText) {
        CloseClipboard();
        return FALSE;
    }
    
    // Sao chép văn bản từ clipboard vào buffer
    *textLength = (int)wcslen(clipboardText);
    if (*textLength >= bufferSize) {
        *textLength = bufferSize - 1;
    }
    
    wcsncpy(buffer, clipboardText, *textLength);
    buffer[*textLength] = L'\0';
    
    GlobalUnlock(hData);
    CloseClipboard();
    return TRUE;
}

// Hàm kiểm tra xem có văn bản nào được chọn không
TEXT_REPLACER_API int HasSelectedText() {
    HWND hwndFocus, hwndActive;
    DWORD processId;
    
    if (!GetFocusedControlInfo(&hwndFocus, &processId, &hwndActive)) {
        return 0;
    }
    
    // Kiểm tra xem control có phải là edit control không
    wchar_t className[256];
    GetClassNameW(hwndFocus, className, 256);
    
    // Kiểm tra cho các loại edit control phổ biến
    if (_wcsicmp(className, L"Edit") == 0 || 
        _wcsicmp(className, L"RichEdit") == 0 || 
        _wcsicmp(className, L"RichEdit20W") == 0 ||
        _wcsicmp(className, L"RichEdit20A") == 0) {
        
        DWORD start = 0, end = 0;
        SendMessage(hwndFocus, EM_GETSEL, (WPARAM)&start, (LPARAM)&end);
        return (start != end) ? 1 : 0;
    }
    
    // Đối với các control khác, thử kiểm tra clipboard
    // Gửi Ctrl+C để sao chép văn bản đã chọn vào clipboard
    INPUT inputs[4] = {};
    
    // Nhấn Ctrl
    inputs[0].type = INPUT_KEYBOARD;
    inputs[0].ki.wVk = VK_CONTROL;
    
    // Nhấn C
    inputs[1].type = INPUT_KEYBOARD;
    inputs[1].ki.wVk = 'C';
    
    // Thả C
    inputs[2].type = INPUT_KEYBOARD;
    inputs[2].ki.wVk = 'C';
    inputs[2].ki.dwFlags = KEYEVENTF_KEYUP;
    
    // Thả Ctrl
    inputs[3].type = INPUT_KEYBOARD;
    inputs[3].ki.wVk = VK_CONTROL;
    inputs[3].ki.dwFlags = KEYEVENTF_KEYUP;
    
    SendInput(4, inputs, sizeof(INPUT));
    
    // Chờ một chút để clipboard được cập nhật
    Sleep(100);
    
    // Kiểm tra clipboard
    if (!OpenClipboard(NULL)) {
        return 0;
    }
    
    HANDLE hData = GetClipboardData(CF_UNICODETEXT);
    CloseClipboard();
    
    return hData ? 1 : 0;
}

// Hàm lấy văn bản đã chọn
TEXT_REPLACER_API int GetSelectedText(wchar_t* buffer, int bufferSize) {
    if (!buffer || bufferSize <= 0) {
        return -1;
    }
    
    HWND hwndFocus, hwndActive;
    DWORD processId;
    
    if (!GetFocusedControlInfo(&hwndFocus, &processId, &hwndActive)) {
        return -1;
    }
    
    // Kiểm tra loại control
    wchar_t className[256];
    GetClassNameW(hwndFocus, className, 256);
    
    // Xử lý cho các loại edit control
    if (_wcsicmp(className, L"Edit") == 0 || 
        _wcsicmp(className, L"RichEdit") == 0 || 
        _wcsicmp(className, L"RichEdit20W") == 0 ||
        _wcsicmp(className, L"RichEdit20A") == 0) {
        
        DWORD start = 0, end = 0;
        SendMessage(hwndFocus, EM_GETSEL, (WPARAM)&start, (LPARAM)&end);
        
        if (start == end) {
            buffer[0] = L'\0';
            return 0;
        }
        
        // Lấy toàn bộ văn bản
        int textLength = GetWindowTextLengthW(hwndFocus);
        if (textLength <= 0) {
            buffer[0] = L'\0';
            return 0;
        }
        
        wchar_t* tempBuffer = new wchar_t[textLength + 1];
        GetWindowTextW(hwndFocus, tempBuffer, textLength + 1);
        
        // Sao chép phần văn bản được chọn
        int selectedLength = (int)(end - start);
        if (selectedLength >= bufferSize) {
            selectedLength = bufferSize - 1;
        }
        
        wcsncpy(buffer, tempBuffer + start, selectedLength);
        buffer[selectedLength] = L'\0';
        
        delete[] tempBuffer;
        return selectedLength;
    }
    
    // Đối với các control khác, thử lấy từ clipboard
    int textLength = 0;
    if (GetTextFromClipboard(buffer, bufferSize, &textLength)) {
        return textLength;
    }
    
    // Nếu không thể lấy từ clipboard, thử gửi Ctrl+C và lấy lại
    INPUT inputs[4] = {};
    
    // Nhấn Ctrl
    inputs[0].type = INPUT_KEYBOARD;
    inputs[0].ki.wVk = VK_CONTROL;
    
    // Nhấn C
    inputs[1].type = INPUT_KEYBOARD;
    inputs[1].ki.wVk = 'C';
    
    // Thả C
    inputs[2].type = INPUT_KEYBOARD;
    inputs[2].ki.wVk = 'C';
    inputs[2].ki.dwFlags = KEYEVENTF_KEYUP;
    
    // Thả Ctrl
    inputs[3].type = INPUT_KEYBOARD;
    inputs[3].ki.wVk = VK_CONTROL;
    inputs[3].ki.dwFlags = KEYEVENTF_KEYUP;
    
    SendInput(4, inputs, sizeof(INPUT));
    
    // Chờ một chút để clipboard được cập nhật
    Sleep(100);
    
    // Thử lấy từ clipboard lần nữa
    if (GetTextFromClipboard(buffer, bufferSize, &textLength)) {
        return textLength;
    }
    
    buffer[0] = L'\0';
    return 0;
}

// Hàm thay thế văn bản đã chọn
TEXT_REPLACER_API int ReplaceSelectedText(const wchar_t* replacementText) {
    if (!replacementText) {
        return 0;
    }
    
    HWND hwndFocus, hwndActive;
    DWORD processId;
    
    if (!GetFocusedControlInfo(&hwndFocus, &processId, &hwndActive)) {
        return 0;
    }
    
    // Kiểm tra loại control
    wchar_t className[256];
    GetClassNameW(hwndFocus, className, 256);
    
    // Xử lý cho các loại edit control
    if (_wcsicmp(className, L"Edit") == 0 || 
        _wcsicmp(className, L"RichEdit") == 0 || 
        _wcsicmp(className, L"RichEdit20W") == 0 ||
        _wcsicmp(className, L"RichEdit20A") == 0) {
        
        DWORD start = 0, end = 0;
        SendMessage(hwndFocus, EM_GETSEL, (WPARAM)&start, (LPARAM)&end);
        
        if (start == end) {
            return 0;
        }
        
        // Thay thế văn bản được chọn
        SendMessageW(hwndFocus, EM_REPLACESEL, TRUE, (LPARAM)replacementText);
        return 1;
    }
    
    // Đối với các control khác, thử sử dụng clipboard và phím tắt
    // Đặt văn bản thay thế vào clipboard
    if (!OpenClipboard(NULL)) {
        return 0;
    }
    
    EmptyClipboard();
    
    size_t len = wcslen(replacementText);
    HGLOBAL hMem = GlobalAlloc(GMEM_MOVEABLE, (len + 1) * sizeof(wchar_t));
    if (!hMem) {
        CloseClipboard();
        return 0;
    }
    
    wchar_t* pMem = (wchar_t*)GlobalLock(hMem);
    wcscpy(pMem, replacementText);
    GlobalUnlock(hMem);
    
    SetClipboardData(CF_UNICODETEXT, hMem);
    CloseClipboard();
    
    // Gửi Ctrl+V để dán văn bản
    INPUT inputs[4] = {};
    
    // Nhấn Ctrl
    inputs[0].type = INPUT_KEYBOARD;
    inputs[0].ki.wVk = VK_CONTROL;
    
    // Nhấn V
    inputs[1].type = INPUT_KEYBOARD;
    inputs[1].ki.wVk = 'V';
    
    // Thả V
    inputs[2].type = INPUT_KEYBOARD;
    inputs[2].ki.wVk = 'V';
    inputs[2].ki.dwFlags = KEYEVENTF_KEYUP;
    
    // Thả Ctrl
    inputs[3].type = INPUT_KEYBOARD;
    inputs[3].ki.wVk = VK_CONTROL;
    inputs[3].ki.dwFlags = KEYEVENTF_KEYUP;
    
    SendInput(4, inputs, sizeof(INPUT));
    
    return 1;
} 