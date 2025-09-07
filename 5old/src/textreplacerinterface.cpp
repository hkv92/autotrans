#include "textreplacerinterface.h"
#include <QDir>
#include <windows.h>

// Khởi tạo các biến static
TextReplacerInterface::HasSelectedTextFunc TextReplacerInterface::hasSelectedTextFunc = nullptr;
TextReplacerInterface::GetSelectedTextFunc TextReplacerInterface::getSelectedTextFunc = nullptr;
TextReplacerInterface::ReplaceSelectedTextFunc TextReplacerInterface::replaceSelectedTextFunc = nullptr;
QLibrary TextReplacerInterface::library;
bool TextReplacerInterface::initialized = false;

bool TextReplacerInterface::initialize() {
    if (initialized) {

        return true;
    }

    // Mảng các đường dẫn có thể chứa DLL
    QStringList possiblePaths = {
        QDir::currentPath() + "/TextReplacer.dll",
        QDir::currentPath() + "/addon/TextReplacer.dll",
        QDir::currentPath() + "/build/Debug/TextReplacer.dll",
        QDir::currentPath() + "/build/Release/TextReplacer.dll",
        QDir::currentPath() + "/build/bin/Debug/TextReplacer.dll",
        QDir::currentPath() + "/build/bin/Release/TextReplacer.dll",
        // Thêm đường dẫn tuyệt đối
        "D:/BUIL APP/APP/autoTranslate_all/autoTranslate/build/Debug/TextReplacer.dll",
        "D:/BUIL APP/APP/autoTranslate_all/autoTranslate/build/bin/Debug/TextReplacer.dll",
        "D:/BUIL APP/APP/autoTranslate_all/autoTranslate/bin/Debug/TextReplacer.dll"
    };
    
    // Lặp qua các đường dẫn có thể
    bool loaded = false;
    QString loadedPath;
    
    for (const QString& path : possiblePaths) {

        library.setFileName(path);
        
        if (library.load()) {
            loaded = true;
            loadedPath = path;
            break;
        }
    }
    
    if (!loaded) {

        return false;
    }
    


    // Lấy các hàm từ DLL
    hasSelectedTextFunc = reinterpret_cast<HasSelectedTextFunc>(library.resolve("HasSelectedText"));
    getSelectedTextFunc = reinterpret_cast<GetSelectedTextFunc>(library.resolve("GetSelectedText"));
    replaceSelectedTextFunc = reinterpret_cast<ReplaceSelectedTextFunc>(library.resolve("ReplaceSelectedText"));

    if (!hasSelectedTextFunc) {

    }
    
    if (!getSelectedTextFunc) {

    }
    
    if (!replaceSelectedTextFunc) {

    }

    if (!hasSelectedTextFunc || !getSelectedTextFunc || !replaceSelectedTextFunc) {

        library.unload();
        return false;
    }

    initialized = true;

    return true;
}

void TextReplacerInterface::cleanup() {
    if (initialized) {
        library.unload();
        hasSelectedTextFunc = nullptr;
        getSelectedTextFunc = nullptr;
        replaceSelectedTextFunc = nullptr;
        initialized = false;
    }
}

bool TextReplacerInterface::hasSelectedText() {
    if (!initialized) {

        return false;
    }
    
    if (!hasSelectedTextFunc) {

        return false;
    }
    
    bool result = hasSelectedTextFunc();

    return result;
}

QString TextReplacerInterface::getSelectedText() {
    if (!initialized) {

        return QString();
    }
    
    if (!getSelectedTextFunc) {

        return QString();
    }
    
    WCHAR buffer[4096] = {0};
    if (getSelectedTextFunc(buffer, 4096)) {
        QString result = QString::fromWCharArray(buffer);

        return result;
    } else {

        return QString();
    }
}

bool TextReplacerInterface::replaceSelectedText(const QString &text) {
    if (!initialized) {

        return false;
    }
    
    if (!replaceSelectedTextFunc) {

        return false;
    }
    
    std::wstring wstr = text.toStdWString();
    bool result = replaceSelectedTextFunc(wstr.c_str());
    
    if (result) {

    } else {

    }
    
    return result;
} 