/****************************************************************************
** Meta object code from reading C++ file 'mainwindow.h'
**
** Created by: The Qt Meta Object Compiler version 69 (Qt 6.9.1)
**
** WARNING! All changes made in this file will be lost!
*****************************************************************************/

#include "../../../../src/mainwindow.h"
#include <QtNetwork/QSslError>
#include <QtGui/qtextcursor.h>
#include <QtCore/qmetatype.h>

#include <QtCore/qtmochelpers.h>

#include <memory>


#include <QtCore/qxptype_traits.h>
#if !defined(Q_MOC_OUTPUT_REVISION)
#error "The header file 'mainwindow.h' doesn't include <QObject>."
#elif Q_MOC_OUTPUT_REVISION != 69
#error "This file was generated using the moc from 6.9.1. It"
#error "cannot be used with the include files from this version of Qt."
#error "(The moc has changed too much.)"
#endif

#ifndef Q_CONSTINIT
#define Q_CONSTINIT
#endif

QT_WARNING_PUSH
QT_WARNING_DISABLE_DEPRECATED
QT_WARNING_DISABLE_GCC("-Wuseless-cast")
namespace {
struct qt_meta_tag_ZN10MainWindowE_t {};
} // unnamed namespace

template <> constexpr inline auto MainWindow::qt_create_metaobjectdata<qt_meta_tag_ZN10MainWindowE_t>()
{
    namespace QMC = QtMocConstants;
    QtMocHelpers::StringRefStorage qt_stringData {
        "MainWindow",
        "globalKeyPressed",
        "",
        "DWORD",
        "virtualKey",
        "onLogoutRequested",
        "onLoginSuccessful",
        "UserData",
        "userData",
        "onRegistrationSuccessful",
        "PostAuthManager::AuthType",
        "authType",
        "onClipboardChanged",
        "onAutoTranslateToggled",
        "checked",
        "onTargetLanguageChanged",
        "language",
        "onSecondLanguageChanged",
        "onRememberPositionToggled",
        "onPopupTimeoutChanged",
        "seconds",
        "onPopupWidthChanged",
        "width",
        "validateAndApplyPopupWidth",
        "onPopupWidthChangedFromResize",
        "onTranslateShortcutChanged",
        "shortcut",
        "onReplaceShortcutChanged",
        "onFontChanged",
        "fontFamily",
        "onFontWeightChanged",
        "fontWeight",
        "onFontSizeChanged",
        "fontSize",
        "onLearnKeyboardClicked",
        "onLearnKeyboardCompleted",
        "LearnedKeyboardTemplate",
        "template_",
        "onLearnKeyboardCancelled",
        "onGlobalKeyPressedForShortcutEdit",
        "toggleTheme",
        "onMinimizeClicked",
        "onCloseClicked",
        "onUserButtonClicked",
        "onInfoButtonClicked",
        "setupTitleBarHoverEffects",
        "onTranslatePageClicked",
        "onInterfacePageClicked",
        "onPopupPageClicked",
        "onShortcutPageClicked",
        "onSystemPageClicked",
        "translateSelectedText",
        "translateAndReplaceSelectedText",
        "handlePostLoginActions",
        "onAccountExpired",
        "onVersionUpdateAvailable",
        "currentVersion",
        "newVersion",
        "onVersionCheckCompleted",
        "onTrialCheckCompleted",
        "onUpgradeRequested",
        "onDownloadRequested",
        "onRemindLaterRequested",
        "onVersionUpdateDialogClosed",
        "performSerializedNotificationChecks",
        "checkAppVersion",
        "checkAppVersionForNonLoggedUsers",
        "performTrialCheck",
        "checkAndShowNotifications",
        "showVersionUpdateDialog",
        "showTrialExpiredDialog",
        "showNewDeviceLogoutDialog",
        "showAccountBlockedDialog",
        "checkExistingDeviceSession",
        "onDeviceSessionExpired",
        "onDeviceSessionValidated",
        "onNewDeviceDetected",
        "onAccountBlocked",
        "showMandatoryAuthDialog",
        "onLoginRequired",
        "onTrialTimeUpdated",
        "secondsLeft",
        "onInternetConnectionLost",
        "operation",
        "showInternetConnectionDialog",
        "startAccountCheckTimerIfLoggedIn",
        "onSystemTrayActivated",
        "QSystemTrayIcon::ActivationReason",
        "reason",
        "showFromSystemTray",
        "hideToSystemTray",
        "onTrayExitRequested",
        "saveSettings",
        "loadSettings",
        "handleTranslationResponse",
        "QNetworkReply*",
        "reply",
        "handleLanguageDetectionResponse"
    };

    QtMocHelpers::UintData qt_methods {
        // Signal 'globalKeyPressed'
        QtMocHelpers::SignalData<void(DWORD)>(1, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Slot 'onLogoutRequested'
        QtMocHelpers::SlotData<void()>(5, 2, QMC::AccessPublic, QMetaType::Void),
        // Slot 'onLoginSuccessful'
        QtMocHelpers::SlotData<void(const UserData &)>(6, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 7, 8 },
        }}),
        // Slot 'onRegistrationSuccessful'
        QtMocHelpers::SlotData<void(const UserData &, PostAuthManager::AuthType)>(9, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 7, 8 }, { 0x80000000 | 10, 11 },
        }}),
        // Slot 'onClipboardChanged'
        QtMocHelpers::SlotData<void()>(12, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onAutoTranslateToggled'
        QtMocHelpers::SlotData<void(bool)>(13, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::Bool, 14 },
        }}),
        // Slot 'onTargetLanguageChanged'
        QtMocHelpers::SlotData<void(const QString &)>(15, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::QString, 16 },
        }}),
        // Slot 'onSecondLanguageChanged'
        QtMocHelpers::SlotData<void(const QString &)>(17, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::QString, 16 },
        }}),
        // Slot 'onRememberPositionToggled'
        QtMocHelpers::SlotData<void(bool)>(18, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::Bool, 14 },
        }}),
        // Slot 'onPopupTimeoutChanged'
        QtMocHelpers::SlotData<void(int)>(19, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::Int, 20 },
        }}),
        // Slot 'onPopupWidthChanged'
        QtMocHelpers::SlotData<void(int)>(21, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::Int, 22 },
        }}),
        // Slot 'validateAndApplyPopupWidth'
        QtMocHelpers::SlotData<void()>(23, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onPopupWidthChangedFromResize'
        QtMocHelpers::SlotData<void(int)>(24, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::Int, 22 },
        }}),
        // Slot 'onTranslateShortcutChanged'
        QtMocHelpers::SlotData<void(const QString &)>(25, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::QString, 26 },
        }}),
        // Slot 'onReplaceShortcutChanged'
        QtMocHelpers::SlotData<void(const QString &)>(27, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::QString, 26 },
        }}),
        // Slot 'onFontChanged'
        QtMocHelpers::SlotData<void(const QString &)>(28, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::QString, 29 },
        }}),
        // Slot 'onFontWeightChanged'
        QtMocHelpers::SlotData<void(const QString &)>(30, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::QString, 31 },
        }}),
        // Slot 'onFontSizeChanged'
        QtMocHelpers::SlotData<void(int)>(32, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::Int, 33 },
        }}),
        // Slot 'onLearnKeyboardClicked'
        QtMocHelpers::SlotData<void()>(34, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onLearnKeyboardCompleted'
        QtMocHelpers::SlotData<void(const LearnedKeyboardTemplate &)>(35, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { 0x80000000 | 36, 37 },
        }}),
        // Slot 'onLearnKeyboardCancelled'
        QtMocHelpers::SlotData<void()>(38, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onGlobalKeyPressedForShortcutEdit'
        QtMocHelpers::SlotData<void(DWORD)>(39, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Slot 'toggleTheme'
        QtMocHelpers::SlotData<void()>(40, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onMinimizeClicked'
        QtMocHelpers::SlotData<void()>(41, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onCloseClicked'
        QtMocHelpers::SlotData<void()>(42, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onUserButtonClicked'
        QtMocHelpers::SlotData<void()>(43, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onInfoButtonClicked'
        QtMocHelpers::SlotData<void()>(44, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'setupTitleBarHoverEffects'
        QtMocHelpers::SlotData<void()>(45, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onTranslatePageClicked'
        QtMocHelpers::SlotData<void()>(46, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onInterfacePageClicked'
        QtMocHelpers::SlotData<void()>(47, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onPopupPageClicked'
        QtMocHelpers::SlotData<void()>(48, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onShortcutPageClicked'
        QtMocHelpers::SlotData<void()>(49, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onSystemPageClicked'
        QtMocHelpers::SlotData<void()>(50, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'translateSelectedText'
        QtMocHelpers::SlotData<void()>(51, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'translateAndReplaceSelectedText'
        QtMocHelpers::SlotData<void()>(52, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'handlePostLoginActions'
        QtMocHelpers::SlotData<void()>(53, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onAccountExpired'
        QtMocHelpers::SlotData<void()>(54, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onVersionUpdateAvailable'
        QtMocHelpers::SlotData<void(const QString &, const QString &)>(55, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::QString, 56 }, { QMetaType::QString, 57 },
        }}),
        // Slot 'onVersionCheckCompleted'
        QtMocHelpers::SlotData<void()>(58, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onTrialCheckCompleted'
        QtMocHelpers::SlotData<void()>(59, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onUpgradeRequested'
        QtMocHelpers::SlotData<void()>(60, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onDownloadRequested'
        QtMocHelpers::SlotData<void()>(61, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onRemindLaterRequested'
        QtMocHelpers::SlotData<void()>(62, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onVersionUpdateDialogClosed'
        QtMocHelpers::SlotData<void()>(63, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'performSerializedNotificationChecks'
        QtMocHelpers::SlotData<void()>(64, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'checkAppVersion'
        QtMocHelpers::SlotData<void()>(65, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'checkAppVersionForNonLoggedUsers'
        QtMocHelpers::SlotData<void()>(66, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'performTrialCheck'
        QtMocHelpers::SlotData<void()>(67, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'checkAndShowNotifications'
        QtMocHelpers::SlotData<void()>(68, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'showVersionUpdateDialog'
        QtMocHelpers::SlotData<void()>(69, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'showTrialExpiredDialog'
        QtMocHelpers::SlotData<void()>(70, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'showNewDeviceLogoutDialog'
        QtMocHelpers::SlotData<void()>(71, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'showAccountBlockedDialog'
        QtMocHelpers::SlotData<void()>(72, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'checkExistingDeviceSession'
        QtMocHelpers::SlotData<void()>(73, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onDeviceSessionExpired'
        QtMocHelpers::SlotData<void()>(74, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onDeviceSessionValidated'
        QtMocHelpers::SlotData<void()>(75, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onNewDeviceDetected'
        QtMocHelpers::SlotData<void()>(76, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onAccountBlocked'
        QtMocHelpers::SlotData<void()>(77, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'showMandatoryAuthDialog'
        QtMocHelpers::SlotData<void()>(78, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onLoginRequired'
        QtMocHelpers::SlotData<void()>(79, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onTrialTimeUpdated'
        QtMocHelpers::SlotData<void(qint64)>(80, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::LongLong, 81 },
        }}),
        // Slot 'onInternetConnectionLost'
        QtMocHelpers::SlotData<void(const QString &)>(82, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::QString, 83 },
        }}),
        // Slot 'showInternetConnectionDialog'
        QtMocHelpers::SlotData<void()>(84, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'startAccountCheckTimerIfLoggedIn'
        QtMocHelpers::SlotData<void()>(85, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onSystemTrayActivated'
        QtMocHelpers::SlotData<void(QSystemTrayIcon::ActivationReason)>(86, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { 0x80000000 | 87, 88 },
        }}),
        // Slot 'showFromSystemTray'
        QtMocHelpers::SlotData<void()>(89, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'hideToSystemTray'
        QtMocHelpers::SlotData<void()>(90, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onTrayExitRequested'
        QtMocHelpers::SlotData<void()>(91, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'saveSettings'
        QtMocHelpers::SlotData<void()>(92, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'loadSettings'
        QtMocHelpers::SlotData<void()>(93, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'handleTranslationResponse'
        QtMocHelpers::SlotData<void(QNetworkReply *)>(94, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { 0x80000000 | 95, 96 },
        }}),
        // Slot 'handleLanguageDetectionResponse'
        QtMocHelpers::SlotData<void(QNetworkReply *)>(97, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { 0x80000000 | 95, 96 },
        }}),
    };
    QtMocHelpers::UintData qt_properties {
    };
    QtMocHelpers::UintData qt_enums {
    };
    return QtMocHelpers::metaObjectData<MainWindow, qt_meta_tag_ZN10MainWindowE_t>(QMC::MetaObjectFlag{}, qt_stringData,
            qt_methods, qt_properties, qt_enums);
}
Q_CONSTINIT const QMetaObject MainWindow::staticMetaObject = { {
    QMetaObject::SuperData::link<QMainWindow::staticMetaObject>(),
    qt_staticMetaObjectStaticContent<qt_meta_tag_ZN10MainWindowE_t>.stringdata,
    qt_staticMetaObjectStaticContent<qt_meta_tag_ZN10MainWindowE_t>.data,
    qt_static_metacall,
    nullptr,
    qt_staticMetaObjectRelocatingContent<qt_meta_tag_ZN10MainWindowE_t>.metaTypes,
    nullptr
} };

void MainWindow::qt_static_metacall(QObject *_o, QMetaObject::Call _c, int _id, void **_a)
{
    auto *_t = static_cast<MainWindow *>(_o);
    if (_c == QMetaObject::InvokeMetaMethod) {
        switch (_id) {
        case 0: _t->globalKeyPressed((*reinterpret_cast< std::add_pointer_t<DWORD>>(_a[1]))); break;
        case 1: _t->onLogoutRequested(); break;
        case 2: _t->onLoginSuccessful((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 3: _t->onRegistrationSuccessful((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<PostAuthManager::AuthType>>(_a[2]))); break;
        case 4: _t->onClipboardChanged(); break;
        case 5: _t->onAutoTranslateToggled((*reinterpret_cast< std::add_pointer_t<bool>>(_a[1]))); break;
        case 6: _t->onTargetLanguageChanged((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 7: _t->onSecondLanguageChanged((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 8: _t->onRememberPositionToggled((*reinterpret_cast< std::add_pointer_t<bool>>(_a[1]))); break;
        case 9: _t->onPopupTimeoutChanged((*reinterpret_cast< std::add_pointer_t<int>>(_a[1]))); break;
        case 10: _t->onPopupWidthChanged((*reinterpret_cast< std::add_pointer_t<int>>(_a[1]))); break;
        case 11: _t->validateAndApplyPopupWidth(); break;
        case 12: _t->onPopupWidthChangedFromResize((*reinterpret_cast< std::add_pointer_t<int>>(_a[1]))); break;
        case 13: _t->onTranslateShortcutChanged((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 14: _t->onReplaceShortcutChanged((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 15: _t->onFontChanged((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 16: _t->onFontWeightChanged((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 17: _t->onFontSizeChanged((*reinterpret_cast< std::add_pointer_t<int>>(_a[1]))); break;
        case 18: _t->onLearnKeyboardClicked(); break;
        case 19: _t->onLearnKeyboardCompleted((*reinterpret_cast< std::add_pointer_t<LearnedKeyboardTemplate>>(_a[1]))); break;
        case 20: _t->onLearnKeyboardCancelled(); break;
        case 21: _t->onGlobalKeyPressedForShortcutEdit((*reinterpret_cast< std::add_pointer_t<DWORD>>(_a[1]))); break;
        case 22: _t->toggleTheme(); break;
        case 23: _t->onMinimizeClicked(); break;
        case 24: _t->onCloseClicked(); break;
        case 25: _t->onUserButtonClicked(); break;
        case 26: _t->onInfoButtonClicked(); break;
        case 27: _t->setupTitleBarHoverEffects(); break;
        case 28: _t->onTranslatePageClicked(); break;
        case 29: _t->onInterfacePageClicked(); break;
        case 30: _t->onPopupPageClicked(); break;
        case 31: _t->onShortcutPageClicked(); break;
        case 32: _t->onSystemPageClicked(); break;
        case 33: _t->translateSelectedText(); break;
        case 34: _t->translateAndReplaceSelectedText(); break;
        case 35: _t->handlePostLoginActions(); break;
        case 36: _t->onAccountExpired(); break;
        case 37: _t->onVersionUpdateAvailable((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[2]))); break;
        case 38: _t->onVersionCheckCompleted(); break;
        case 39: _t->onTrialCheckCompleted(); break;
        case 40: _t->onUpgradeRequested(); break;
        case 41: _t->onDownloadRequested(); break;
        case 42: _t->onRemindLaterRequested(); break;
        case 43: _t->onVersionUpdateDialogClosed(); break;
        case 44: _t->performSerializedNotificationChecks(); break;
        case 45: _t->checkAppVersion(); break;
        case 46: _t->checkAppVersionForNonLoggedUsers(); break;
        case 47: _t->performTrialCheck(); break;
        case 48: _t->checkAndShowNotifications(); break;
        case 49: _t->showVersionUpdateDialog(); break;
        case 50: _t->showTrialExpiredDialog(); break;
        case 51: _t->showNewDeviceLogoutDialog(); break;
        case 52: _t->showAccountBlockedDialog(); break;
        case 53: _t->checkExistingDeviceSession(); break;
        case 54: _t->onDeviceSessionExpired(); break;
        case 55: _t->onDeviceSessionValidated(); break;
        case 56: _t->onNewDeviceDetected(); break;
        case 57: _t->onAccountBlocked(); break;
        case 58: _t->showMandatoryAuthDialog(); break;
        case 59: _t->onLoginRequired(); break;
        case 60: _t->onTrialTimeUpdated((*reinterpret_cast< std::add_pointer_t<qint64>>(_a[1]))); break;
        case 61: _t->onInternetConnectionLost((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 62: _t->showInternetConnectionDialog(); break;
        case 63: _t->startAccountCheckTimerIfLoggedIn(); break;
        case 64: _t->onSystemTrayActivated((*reinterpret_cast< std::add_pointer_t<QSystemTrayIcon::ActivationReason>>(_a[1]))); break;
        case 65: _t->showFromSystemTray(); break;
        case 66: _t->hideToSystemTray(); break;
        case 67: _t->onTrayExitRequested(); break;
        case 68: _t->saveSettings(); break;
        case 69: _t->loadSettings(); break;
        case 70: _t->handleTranslationResponse((*reinterpret_cast< std::add_pointer_t<QNetworkReply*>>(_a[1]))); break;
        case 71: _t->handleLanguageDetectionResponse((*reinterpret_cast< std::add_pointer_t<QNetworkReply*>>(_a[1]))); break;
        default: ;
        }
    }
    if (_c == QMetaObject::RegisterMethodArgumentMetaType) {
        switch (_id) {
        default: *reinterpret_cast<QMetaType *>(_a[0]) = QMetaType(); break;
        case 70:
            switch (*reinterpret_cast<int*>(_a[1])) {
            default: *reinterpret_cast<QMetaType *>(_a[0]) = QMetaType(); break;
            case 0:
                *reinterpret_cast<QMetaType *>(_a[0]) = QMetaType::fromType< QNetworkReply* >(); break;
            }
            break;
        case 71:
            switch (*reinterpret_cast<int*>(_a[1])) {
            default: *reinterpret_cast<QMetaType *>(_a[0]) = QMetaType(); break;
            case 0:
                *reinterpret_cast<QMetaType *>(_a[0]) = QMetaType::fromType< QNetworkReply* >(); break;
            }
            break;
        }
    }
    if (_c == QMetaObject::IndexOfMethod) {
        if (QtMocHelpers::indexOfMethod<void (MainWindow::*)(DWORD )>(_a, &MainWindow::globalKeyPressed, 0))
            return;
    }
}

const QMetaObject *MainWindow::metaObject() const
{
    return QObject::d_ptr->metaObject ? QObject::d_ptr->dynamicMetaObject() : &staticMetaObject;
}

void *MainWindow::qt_metacast(const char *_clname)
{
    if (!_clname) return nullptr;
    if (!strcmp(_clname, qt_staticMetaObjectStaticContent<qt_meta_tag_ZN10MainWindowE_t>.strings))
        return static_cast<void*>(this);
    return QMainWindow::qt_metacast(_clname);
}

int MainWindow::qt_metacall(QMetaObject::Call _c, int _id, void **_a)
{
    _id = QMainWindow::qt_metacall(_c, _id, _a);
    if (_id < 0)
        return _id;
    if (_c == QMetaObject::InvokeMetaMethod) {
        if (_id < 72)
            qt_static_metacall(this, _c, _id, _a);
        _id -= 72;
    }
    if (_c == QMetaObject::RegisterMethodArgumentMetaType) {
        if (_id < 72)
            qt_static_metacall(this, _c, _id, _a);
        _id -= 72;
    }
    return _id;
}

// SIGNAL 0
void MainWindow::globalKeyPressed(DWORD _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 0, nullptr, _t1);
}
QT_WARNING_POP
