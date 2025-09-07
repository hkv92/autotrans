#ifndef TEXT_REPLACER_H
#define TEXT_REPLACER_H

#ifdef TEXT_REPLACER_EXPORTS
#define TEXT_REPLACER_API __declspec(dllexport)
#else
#define TEXT_REPLACER_API __declspec(dllimport)
#endif

#ifdef __cplusplus
extern "C" {
#endif

/**
 * @brief Thay thế văn bản đã chọn trong ứng dụng đang hoạt động
 * @param replacementText Văn bản thay thế
 * @return 1 nếu thành công, 0 nếu thất bại
 */
TEXT_REPLACER_API int ReplaceSelectedText(const wchar_t* replacementText);

/**
 * @brief Lấy văn bản đã chọn từ ứng dụng đang hoạt động
 * @param buffer Buffer để lưu văn bản
 * @param bufferSize Kích thước của buffer
 * @return Số ký tự đã sao chép vào buffer, -1 nếu thất bại
 */
TEXT_REPLACER_API int GetSelectedText(wchar_t* buffer, int bufferSize);

/**
 * @brief Kiểm tra xem có văn bản nào được chọn không
 * @return 1 nếu có văn bản được chọn, 0 nếu không
 */
TEXT_REPLACER_API int HasSelectedText();

#ifdef __cplusplus
}
#endif

#endif // TEXT_REPLACER_H 