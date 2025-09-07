#ifndef TEXTREPLACERINTERFACE_H
#define TEXTREPLACERINTERFACE_H

#include <QString>
#include <QLibrary>

class TextReplacerInterface {
public:
    /**
     * @brief Khởi tạo interface với DLL
     */
    static bool initialize();

    /**
     * @brief Giải phóng tài nguyên
     */
    static void cleanup();

    /**
     * @brief Kiểm tra xem có văn bản nào được chọn không
     * @return true nếu có văn bản được chọn, false nếu không
     */
    static bool hasSelectedText();

    /**
     * @brief Lấy văn bản đã chọn từ ứng dụng đang hoạt động
     * @return Chuỗi văn bản đã chọn, chuỗi rỗng nếu không có
     */
    static QString getSelectedText();

    /**
     * @brief Thay thế văn bản đã chọn trong ứng dụng đang hoạt động
     * @param replacementText Văn bản thay thế
     * @return true nếu thành công, false nếu thất bại
     */
    static bool replaceSelectedText(const QString& replacementText);

private:
    // Định nghĩa kiểu hàm cho các hàm trong DLL
    typedef int (*HasSelectedTextFunc)();
    typedef int (*GetSelectedTextFunc)(wchar_t*, int);
    typedef int (*ReplaceSelectedTextFunc)(const wchar_t*);

    // Con trỏ hàm
    static HasSelectedTextFunc hasSelectedTextFunc;
    static GetSelectedTextFunc getSelectedTextFunc;
    static ReplaceSelectedTextFunc replaceSelectedTextFunc;
    static QLibrary library;
    static bool initialized;
};

#endif // TEXTREPLACERINTERFACE_H 