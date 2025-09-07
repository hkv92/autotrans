cmake_minimum_required(VERSION 3.14)

project(autoTrans VERSION 0.1 LANGUAGES CXX)

# Force use Qt 6.9.1
set(CMAKE_PREFIX_PATH "C:/Qt/6.9.1/msvc2022_64" CACHE PATH "Qt installation path")

set(CMAKE_INCLUDE_CURRENT_DIR ON)
set(CMAKE_AUTOMOC ON)
set(CMAKE_AUTORCC ON)
set(CMAKE_AUTOUIC ON)
set(CMAKE_AUTOUIC_SEARCH_PATHS ${CMAKE_SOURCE_DIR}/ui)

# Yêu cầu C++17
set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# Tìm Qt packages
find_package(QT NAMES Qt6 Qt5 REQUIRED COMPONENTS Core Gui Widgets Network NetworkAuth)
find_package(Qt${QT_VERSION_MAJOR} REQUIRED COMPONENTS Core Gui Widgets Network NetworkAuth)

# File UI
set(UI_FILES
    ui/mainwindow.ui
    ui/popupwindow.ui
    ui/learnkeyboarddialog.ui
    ui/auth_container.ui
    ui/auth_login.ui
    ui/auth_register.ui
    ui/auth_forgot.ui
    ui/auth_verify.ui
    ui/auth_reset.ui
    ui/auth_account.ui
    ui/auth_edit.ui
    ui/auth_password_confirm.ui
    ui/auth_google_complete.ui
    ui/auth_payment.ui
    ui/auth_about.ui
)

# File nguồn
set(PROJECT_SOURCES
    src/main.cpp
    src/mainwindow.h
    src/mainwindow.cpp
    src/popupwindow.h
    src/popupwindow.cpp
    src/learnkeyboarddialog.h
    src/learnkeyboarddialog.cpp
    src/textreplacerinterface.h
    src/textreplacerinterface.cpp
    src/globalshortcut.h
    src/globalshortcut.cpp
    src/thememanager.h
    src/thememanager.cpp
    src/authdialog.h
    src/authdialog.cpp
    src/supabaseclient.h
    src/supabaseclient.cpp
    src/authenticationservice.h
    src/authenticationservice.cpp
    src/globalemail.h
    src/globalemail.cpp
    src/smtpclient.h
    src/smtpclient.cpp
    src/userdata.h

    src/hardwarefingerprint.h
    src/hardwarefingerprint.cpp
    src/authmanager.h
    src/authmanager.cpp
    src/devicemanager.h
    src/devicemanager.cpp
    src/notificationdialog.h
    src/notificationdialog.cpp
    src/postauthmanager.h
    src/postauthmanager.cpp
    src/iconmanager.h
    src/iconmanager.cpp
    src/internetchecker.h
    src/internetchecker.cpp
)

# Tạo resource file nếu cần
qt_add_resources(PROJECT_SOURCES src/resources.qrc)

# Tạo ứng dụng
if(${QT_VERSION_MAJOR} GREATER_EQUAL 6)
    qt_add_executable(autoTrans
        MANUAL_FINALIZATION
        ${PROJECT_SOURCES}
        ${UI_FILES}
    )
else()
    add_executable(autoTrans
        ${PROJECT_SOURCES}
        ${UI_FILES}
    )
endif()

# Set app icon cho Windows
if(WIN32)
    set_target_properties(autoTrans PROPERTIES
        WIN32_EXECUTABLE TRUE
        LINK_FLAGS "/SUBSYSTEM:WINDOWS"
    )

    # Tạo resource file cho Windows icon
    configure_file(
        "${CMAKE_SOURCE_DIR}/icon/autotrans.ico"
        "${CMAKE_BINARY_DIR}/autotrans.ico"
        COPYONLY
    )
endif()

# Link thư viện Qt và Windows
target_link_libraries(autoTrans PRIVATE
    Qt${QT_VERSION_MAJOR}::Core
    Qt${QT_VERSION_MAJOR}::Gui
    Qt${QT_VERSION_MAJOR}::Widgets
    Qt${QT_VERSION_MAJOR}::Network
    Qt${QT_VERSION_MAJOR}::NetworkAuth
    user32
    dwmapi
)

# Finalize cho Qt6
if(QT_VERSION_MAJOR EQUAL 6)
    qt_finalize_executable(autoTrans)
endif()

# Thêm thư mục con addon
add_subdirectory(addon)