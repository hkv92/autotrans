#include <QApplication>
#include <QDir>
#include <QTranslator>
#include <QLibraryInfo>

#include <QMessageBox>
#include <QStyleFactory>
#include <exception>
#include <signal.h>

#ifdef _WIN32
#include <Windows.h>
#include <io.h>
#include <fcntl.h>
#include <iostream>
#endif

#include "mainwindow.h"




// Global exception handler for crash protection
void globalExceptionHandler() {

    QMessageBox::critical(nullptr, "Fatal Error",
        "Application crashed due to uncaught exception.\nApplication will now exit.");
    std::abort();
}

// Signal handler for crashes (Windows)
void signalHandler(int signal) {

    QString signalName;
    switch(signal) {
        case SIGABRT: signalName = "SIGABRT (Abort)"; break;
        case SIGFPE: signalName = "SIGFPE (Floating Point Exception)"; break;
        case SIGILL: signalName = "SIGILL (Illegal Instruction)"; break;
        case SIGINT: signalName = "SIGINT (Interrupt)"; break;
        case SIGSEGV: signalName = "SIGSEGV (Segmentation Fault)"; break;
        case SIGTERM: signalName = "SIGTERM (Terminate)"; break;
        default: signalName = QString("Unknown Signal (%1)").arg(signal); break;
    }

    QMessageBox::critical(nullptr, "Fatal Error",
        QString("Application crashed with signal: %1\nApplication will now exit.").arg(signalName));
    std::abort();
}

int main(int argc, char *argv[])
{
#ifdef _WIN32
    // CONSOLE SETUP: Allocate console for debug output
    AllocConsole();

    // Redirect stdout, stdin, stderr to console
    FILE* pCout;
    FILE* pCin;
    FILE* pCerr;
    freopen_s(&pCout, "CONOUT$", "w", stdout);
    freopen_s(&pCin, "CONIN$", "r", stdin);
    freopen_s(&pCerr, "CONOUT$", "w", stderr);

    // Make cout, wcout, cin, wcin, wcerr, cerr, wclog and clog
    // point to console as well
    std::ios::sync_with_stdio(true);

    // Set console title
    SetConsoleTitle(L"autoTrans Debug Console");

    std::cout << "=== autoTrans Debug Console Started ===" << std::endl;
    std::cout << "Payment flow debugging enabled" << std::endl;
    std::cout << "========================================" << std::endl;
#endif

    // Setup crash protection FIRST
    std::set_terminate(globalExceptionHandler);
    signal(SIGABRT, signalHandler);
    signal(SIGFPE, signalHandler);
    signal(SIGILL, signalHandler);
    signal(SIGINT, signalHandler);
    signal(SIGSEGV, signalHandler);
    signal(SIGTERM, signalHandler);



    // Thiết lập thuộc tính ứng dụng
    QCoreApplication::setOrganizationName("autoTrans");
    QCoreApplication::setApplicationName("autoTrans");
    QCoreApplication::setApplicationVersion("ver0.1");

    // Tạo ứng dụng Qt
    QApplication app(argc, argv);

    // Set Fusion style for theme-independent checkbox with native checkmark
    app.setStyle("Fusion");




    // Thiết lập stylesheet (nếu cần)
    // QFile styleFile(":/styles/style.qss");
    // if (styleFile.open(QFile::ReadOnly)) {
    //     QString style = QLatin1String(styleFile.readAll());
    //     app.setStyleSheet(style);
    //     styleFile.close();
    // }

    // Tạo và hiển thị cửa sổ chính
    MainWindow mainWindow;
    mainWindow.show();

    // Khởi chạy vòng lặp sự kiện
    return app.exec();
} 