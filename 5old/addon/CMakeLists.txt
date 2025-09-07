cmake_minimum_required(VERSION 3.16)
project(TextReplacer)

# Định nghĩa để biên dịch DLL
add_definitions(-DTEXT_REPLACER_EXPORTS)

# Tạo thư viện động
add_library(TextReplacer SHARED
    TextReplacer.cpp
    TextReplacer.h
)

# Thiết lập thuộc tính cho DLL
set_target_properties(TextReplacer PROPERTIES
    RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/bin"
)

# Thêm thư viện Windows
target_link_libraries(TextReplacer user32) 