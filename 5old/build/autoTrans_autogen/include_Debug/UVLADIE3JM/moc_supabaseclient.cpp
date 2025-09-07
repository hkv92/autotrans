/****************************************************************************
** Meta object code from reading C++ file 'supabaseclient.h'
**
** Created by: The Qt Meta Object Compiler version 69 (Qt 6.9.1)
**
** WARNING! All changes made in this file will be lost!
*****************************************************************************/

#include "../../../../src/supabaseclient.h"
#include <QtNetwork/QSslError>
#include <QtCore/qmetatype.h>

#include <QtCore/qtmochelpers.h>

#include <memory>


#include <QtCore/qxptype_traits.h>
#if !defined(Q_MOC_OUTPUT_REVISION)
#error "The header file 'supabaseclient.h' doesn't include <QObject>."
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
struct qt_meta_tag_ZN14SupabaseClientE_t {};
} // unnamed namespace

template <> constexpr inline auto SupabaseClient::qt_create_metaobjectdata<qt_meta_tag_ZN14SupabaseClientE_t>()
{
    namespace QMC = QtMocConstants;
    QtMocHelpers::StringRefStorage qt_stringData {
        "SupabaseClient",
        "loginSuccessful",
        "",
        "UserData",
        "userData",
        "loginFailed",
        "errorMessage",
        "registerSuccessful",
        "registerFailed",
        "otpVerifySuccessful",
        "otpVerifyFailed",
        "otpSentSuccessful",
        "otpSentFailed",
        "passwordResetSent",
        "message",
        "passwordResetFailed",
        "profileUpdateSuccessful",
        "profileUpdateFailed",
        "emailChangeOTPSent",
        "emailChangeOTPFailed",
        "accountExpired",
        "versionUpdateAvailable",
        "currentVersion",
        "newVersion",
        "startupCheckCompleted",
        "loginRequired",
        "trialTimeUpdated",
        "secondsLeft",
        "deviceSessionExpired",
        "deviceSessionValidated",
        "newDeviceDetected",
        "accountBlocked",
        "emailExists",
        "email",
        "emailAvailable",
        "emailCheckFailed",
        "googleUserExists",
        "googleUserNotExists",
        "fullName",
        "googleAccountLimitExceeded",
        "googleAccountCreated",
        "paymentConfigLoaded",
        "amount",
        "bankName",
        "accountNumber",
        "accountOwner",
        "paymentQRGenerated",
        "qrCode",
        "paymentQRFailed",
        "paymentSuccessful",
        "paymentFailed",
        "paymentRecordSaved",
        "paymentRecordFailed",
        "accountUpgraded",
        "internetConnectionLost",
        "operation",
        "performStartupCheck",
        "checkAppVersion",
        "checkLoginStatus",
        "onNetworkReply",
        "onAccountCheckTimer",
        "onInternetCheckCompleted",
        "hasInternet",
        "onNetworkTimeoutTriggered"
    };

    QtMocHelpers::UintData qt_methods {
        // Signal 'loginSuccessful'
        QtMocHelpers::SignalData<void(const UserData &)>(1, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'loginFailed'
        QtMocHelpers::SignalData<void(const QString &)>(5, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'registerSuccessful'
        QtMocHelpers::SignalData<void(const UserData &)>(7, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'registerFailed'
        QtMocHelpers::SignalData<void(const QString &)>(8, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'otpVerifySuccessful'
        QtMocHelpers::SignalData<void(const UserData &)>(9, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'otpVerifyFailed'
        QtMocHelpers::SignalData<void(const QString &)>(10, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'otpSentSuccessful'
        QtMocHelpers::SignalData<void(const UserData &)>(11, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'otpSentFailed'
        QtMocHelpers::SignalData<void(const QString &)>(12, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'passwordResetSent'
        QtMocHelpers::SignalData<void(const QString &, const UserData &)>(13, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 14 }, { 0x80000000 | 3, 4 },
        }}),
        // Signal 'passwordResetFailed'
        QtMocHelpers::SignalData<void(const QString &)>(15, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'profileUpdateSuccessful'
        QtMocHelpers::SignalData<void(const UserData &)>(16, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'profileUpdateFailed'
        QtMocHelpers::SignalData<void(const QString &)>(17, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'emailChangeOTPSent'
        QtMocHelpers::SignalData<void(const UserData &)>(18, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'emailChangeOTPFailed'
        QtMocHelpers::SignalData<void(const QString &)>(19, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'accountExpired'
        QtMocHelpers::SignalData<void()>(20, 2, QMC::AccessPublic, QMetaType::Void),
        // Signal 'versionUpdateAvailable'
        QtMocHelpers::SignalData<void(const QString &, const QString &)>(21, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 22 }, { QMetaType::QString, 23 },
        }}),
        // Signal 'startupCheckCompleted'
        QtMocHelpers::SignalData<void()>(24, 2, QMC::AccessPublic, QMetaType::Void),
        // Signal 'loginRequired'
        QtMocHelpers::SignalData<void()>(25, 2, QMC::AccessPublic, QMetaType::Void),
        // Signal 'trialTimeUpdated'
        QtMocHelpers::SignalData<void(qint64)>(26, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::LongLong, 27 },
        }}),
        // Signal 'deviceSessionExpired'
        QtMocHelpers::SignalData<void()>(28, 2, QMC::AccessPublic, QMetaType::Void),
        // Signal 'deviceSessionValidated'
        QtMocHelpers::SignalData<void()>(29, 2, QMC::AccessPublic, QMetaType::Void),
        // Signal 'newDeviceDetected'
        QtMocHelpers::SignalData<void()>(30, 2, QMC::AccessPublic, QMetaType::Void),
        // Signal 'accountBlocked'
        QtMocHelpers::SignalData<void()>(31, 2, QMC::AccessPublic, QMetaType::Void),
        // Signal 'emailExists'
        QtMocHelpers::SignalData<void(const QString &)>(32, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 33 },
        }}),
        // Signal 'emailAvailable'
        QtMocHelpers::SignalData<void(const QString &)>(34, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 33 },
        }}),
        // Signal 'emailCheckFailed'
        QtMocHelpers::SignalData<void(const QString &, const QString &)>(35, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 33 }, { QMetaType::QString, 6 },
        }}),
        // Signal 'googleUserExists'
        QtMocHelpers::SignalData<void(const UserData &)>(36, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'googleUserNotExists'
        QtMocHelpers::SignalData<void(const QString &, const QString &)>(37, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 33 }, { QMetaType::QString, 38 },
        }}),
        // Signal 'googleAccountLimitExceeded'
        QtMocHelpers::SignalData<void(const QString &, const QString &)>(39, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 33 }, { QMetaType::QString, 38 },
        }}),
        // Signal 'googleAccountCreated'
        QtMocHelpers::SignalData<void(const UserData &)>(40, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'paymentConfigLoaded'
        QtMocHelpers::SignalData<void(int, const QString &, const QString &, const QString &)>(41, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::Int, 42 }, { QMetaType::QString, 43 }, { QMetaType::QString, 44 }, { QMetaType::QString, 45 },
        }}),
        // Signal 'paymentQRGenerated'
        QtMocHelpers::SignalData<void(const QPixmap &)>(46, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QPixmap, 47 },
        }}),
        // Signal 'paymentQRFailed'
        QtMocHelpers::SignalData<void(const QString &)>(48, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'paymentSuccessful'
        QtMocHelpers::SignalData<void()>(49, 2, QMC::AccessPublic, QMetaType::Void),
        // Signal 'paymentFailed'
        QtMocHelpers::SignalData<void(const QString &)>(50, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'paymentRecordSaved'
        QtMocHelpers::SignalData<void()>(51, 2, QMC::AccessPublic, QMetaType::Void),
        // Signal 'paymentRecordFailed'
        QtMocHelpers::SignalData<void(const QString &)>(52, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'accountUpgraded'
        QtMocHelpers::SignalData<void(const UserData &)>(53, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'internetConnectionLost'
        QtMocHelpers::SignalData<void(const QString &)>(54, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 55 },
        }}),
        // Slot 'performStartupCheck'
        QtMocHelpers::SlotData<void()>(56, 2, QMC::AccessPublic, QMetaType::Void),
        // Slot 'checkAppVersion'
        QtMocHelpers::SlotData<void()>(57, 2, QMC::AccessPublic, QMetaType::Void),
        // Slot 'checkLoginStatus'
        QtMocHelpers::SlotData<void()>(58, 2, QMC::AccessPublic, QMetaType::Void),
        // Slot 'onNetworkReply'
        QtMocHelpers::SlotData<void()>(59, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onAccountCheckTimer'
        QtMocHelpers::SlotData<void()>(60, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onInternetCheckCompleted'
        QtMocHelpers::SlotData<void(bool)>(61, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::Bool, 62 },
        }}),
        // Slot 'onNetworkTimeoutTriggered'
        QtMocHelpers::SlotData<void()>(63, 2, QMC::AccessPrivate, QMetaType::Void),
    };
    QtMocHelpers::UintData qt_properties {
    };
    QtMocHelpers::UintData qt_enums {
    };
    return QtMocHelpers::metaObjectData<SupabaseClient, qt_meta_tag_ZN14SupabaseClientE_t>(QMC::MetaObjectFlag{}, qt_stringData,
            qt_methods, qt_properties, qt_enums);
}
Q_CONSTINIT const QMetaObject SupabaseClient::staticMetaObject = { {
    QMetaObject::SuperData::link<QObject::staticMetaObject>(),
    qt_staticMetaObjectStaticContent<qt_meta_tag_ZN14SupabaseClientE_t>.stringdata,
    qt_staticMetaObjectStaticContent<qt_meta_tag_ZN14SupabaseClientE_t>.data,
    qt_static_metacall,
    nullptr,
    qt_staticMetaObjectRelocatingContent<qt_meta_tag_ZN14SupabaseClientE_t>.metaTypes,
    nullptr
} };

void SupabaseClient::qt_static_metacall(QObject *_o, QMetaObject::Call _c, int _id, void **_a)
{
    auto *_t = static_cast<SupabaseClient *>(_o);
    if (_c == QMetaObject::InvokeMetaMethod) {
        switch (_id) {
        case 0: _t->loginSuccessful((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 1: _t->loginFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 2: _t->registerSuccessful((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 3: _t->registerFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 4: _t->otpVerifySuccessful((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 5: _t->otpVerifyFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 6: _t->otpSentSuccessful((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 7: _t->otpSentFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 8: _t->passwordResetSent((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<UserData>>(_a[2]))); break;
        case 9: _t->passwordResetFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 10: _t->profileUpdateSuccessful((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 11: _t->profileUpdateFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 12: _t->emailChangeOTPSent((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 13: _t->emailChangeOTPFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 14: _t->accountExpired(); break;
        case 15: _t->versionUpdateAvailable((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[2]))); break;
        case 16: _t->startupCheckCompleted(); break;
        case 17: _t->loginRequired(); break;
        case 18: _t->trialTimeUpdated((*reinterpret_cast< std::add_pointer_t<qint64>>(_a[1]))); break;
        case 19: _t->deviceSessionExpired(); break;
        case 20: _t->deviceSessionValidated(); break;
        case 21: _t->newDeviceDetected(); break;
        case 22: _t->accountBlocked(); break;
        case 23: _t->emailExists((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 24: _t->emailAvailable((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 25: _t->emailCheckFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[2]))); break;
        case 26: _t->googleUserExists((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 27: _t->googleUserNotExists((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[2]))); break;
        case 28: _t->googleAccountLimitExceeded((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[2]))); break;
        case 29: _t->googleAccountCreated((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 30: _t->paymentConfigLoaded((*reinterpret_cast< std::add_pointer_t<int>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[2])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[3])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[4]))); break;
        case 31: _t->paymentQRGenerated((*reinterpret_cast< std::add_pointer_t<QPixmap>>(_a[1]))); break;
        case 32: _t->paymentQRFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 33: _t->paymentSuccessful(); break;
        case 34: _t->paymentFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 35: _t->paymentRecordSaved(); break;
        case 36: _t->paymentRecordFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 37: _t->accountUpgraded((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 38: _t->internetConnectionLost((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 39: _t->performStartupCheck(); break;
        case 40: _t->checkAppVersion(); break;
        case 41: _t->checkLoginStatus(); break;
        case 42: _t->onNetworkReply(); break;
        case 43: _t->onAccountCheckTimer(); break;
        case 44: _t->onInternetCheckCompleted((*reinterpret_cast< std::add_pointer_t<bool>>(_a[1]))); break;
        case 45: _t->onNetworkTimeoutTriggered(); break;
        default: ;
        }
    }
    if (_c == QMetaObject::IndexOfMethod) {
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const UserData & )>(_a, &SupabaseClient::loginSuccessful, 0))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::loginFailed, 1))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const UserData & )>(_a, &SupabaseClient::registerSuccessful, 2))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::registerFailed, 3))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const UserData & )>(_a, &SupabaseClient::otpVerifySuccessful, 4))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::otpVerifyFailed, 5))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const UserData & )>(_a, &SupabaseClient::otpSentSuccessful, 6))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::otpSentFailed, 7))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & , const UserData & )>(_a, &SupabaseClient::passwordResetSent, 8))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::passwordResetFailed, 9))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const UserData & )>(_a, &SupabaseClient::profileUpdateSuccessful, 10))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::profileUpdateFailed, 11))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const UserData & )>(_a, &SupabaseClient::emailChangeOTPSent, 12))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::emailChangeOTPFailed, 13))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)()>(_a, &SupabaseClient::accountExpired, 14))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & , const QString & )>(_a, &SupabaseClient::versionUpdateAvailable, 15))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)()>(_a, &SupabaseClient::startupCheckCompleted, 16))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)()>(_a, &SupabaseClient::loginRequired, 17))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(qint64 )>(_a, &SupabaseClient::trialTimeUpdated, 18))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)()>(_a, &SupabaseClient::deviceSessionExpired, 19))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)()>(_a, &SupabaseClient::deviceSessionValidated, 20))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)()>(_a, &SupabaseClient::newDeviceDetected, 21))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)()>(_a, &SupabaseClient::accountBlocked, 22))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::emailExists, 23))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::emailAvailable, 24))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & , const QString & )>(_a, &SupabaseClient::emailCheckFailed, 25))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const UserData & )>(_a, &SupabaseClient::googleUserExists, 26))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & , const QString & )>(_a, &SupabaseClient::googleUserNotExists, 27))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & , const QString & )>(_a, &SupabaseClient::googleAccountLimitExceeded, 28))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const UserData & )>(_a, &SupabaseClient::googleAccountCreated, 29))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(int , const QString & , const QString & , const QString & )>(_a, &SupabaseClient::paymentConfigLoaded, 30))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QPixmap & )>(_a, &SupabaseClient::paymentQRGenerated, 31))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::paymentQRFailed, 32))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)()>(_a, &SupabaseClient::paymentSuccessful, 33))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::paymentFailed, 34))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)()>(_a, &SupabaseClient::paymentRecordSaved, 35))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::paymentRecordFailed, 36))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const UserData & )>(_a, &SupabaseClient::accountUpgraded, 37))
            return;
        if (QtMocHelpers::indexOfMethod<void (SupabaseClient::*)(const QString & )>(_a, &SupabaseClient::internetConnectionLost, 38))
            return;
    }
}

const QMetaObject *SupabaseClient::metaObject() const
{
    return QObject::d_ptr->metaObject ? QObject::d_ptr->dynamicMetaObject() : &staticMetaObject;
}

void *SupabaseClient::qt_metacast(const char *_clname)
{
    if (!_clname) return nullptr;
    if (!strcmp(_clname, qt_staticMetaObjectStaticContent<qt_meta_tag_ZN14SupabaseClientE_t>.strings))
        return static_cast<void*>(this);
    return QObject::qt_metacast(_clname);
}

int SupabaseClient::qt_metacall(QMetaObject::Call _c, int _id, void **_a)
{
    _id = QObject::qt_metacall(_c, _id, _a);
    if (_id < 0)
        return _id;
    if (_c == QMetaObject::InvokeMetaMethod) {
        if (_id < 46)
            qt_static_metacall(this, _c, _id, _a);
        _id -= 46;
    }
    if (_c == QMetaObject::RegisterMethodArgumentMetaType) {
        if (_id < 46)
            *reinterpret_cast<QMetaType *>(_a[0]) = QMetaType();
        _id -= 46;
    }
    return _id;
}

// SIGNAL 0
void SupabaseClient::loginSuccessful(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 0, nullptr, _t1);
}

// SIGNAL 1
void SupabaseClient::loginFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 1, nullptr, _t1);
}

// SIGNAL 2
void SupabaseClient::registerSuccessful(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 2, nullptr, _t1);
}

// SIGNAL 3
void SupabaseClient::registerFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 3, nullptr, _t1);
}

// SIGNAL 4
void SupabaseClient::otpVerifySuccessful(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 4, nullptr, _t1);
}

// SIGNAL 5
void SupabaseClient::otpVerifyFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 5, nullptr, _t1);
}

// SIGNAL 6
void SupabaseClient::otpSentSuccessful(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 6, nullptr, _t1);
}

// SIGNAL 7
void SupabaseClient::otpSentFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 7, nullptr, _t1);
}

// SIGNAL 8
void SupabaseClient::passwordResetSent(const QString & _t1, const UserData & _t2)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 8, nullptr, _t1, _t2);
}

// SIGNAL 9
void SupabaseClient::passwordResetFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 9, nullptr, _t1);
}

// SIGNAL 10
void SupabaseClient::profileUpdateSuccessful(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 10, nullptr, _t1);
}

// SIGNAL 11
void SupabaseClient::profileUpdateFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 11, nullptr, _t1);
}

// SIGNAL 12
void SupabaseClient::emailChangeOTPSent(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 12, nullptr, _t1);
}

// SIGNAL 13
void SupabaseClient::emailChangeOTPFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 13, nullptr, _t1);
}

// SIGNAL 14
void SupabaseClient::accountExpired()
{
    QMetaObject::activate(this, &staticMetaObject, 14, nullptr);
}

// SIGNAL 15
void SupabaseClient::versionUpdateAvailable(const QString & _t1, const QString & _t2)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 15, nullptr, _t1, _t2);
}

// SIGNAL 16
void SupabaseClient::startupCheckCompleted()
{
    QMetaObject::activate(this, &staticMetaObject, 16, nullptr);
}

// SIGNAL 17
void SupabaseClient::loginRequired()
{
    QMetaObject::activate(this, &staticMetaObject, 17, nullptr);
}

// SIGNAL 18
void SupabaseClient::trialTimeUpdated(qint64 _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 18, nullptr, _t1);
}

// SIGNAL 19
void SupabaseClient::deviceSessionExpired()
{
    QMetaObject::activate(this, &staticMetaObject, 19, nullptr);
}

// SIGNAL 20
void SupabaseClient::deviceSessionValidated()
{
    QMetaObject::activate(this, &staticMetaObject, 20, nullptr);
}

// SIGNAL 21
void SupabaseClient::newDeviceDetected()
{
    QMetaObject::activate(this, &staticMetaObject, 21, nullptr);
}

// SIGNAL 22
void SupabaseClient::accountBlocked()
{
    QMetaObject::activate(this, &staticMetaObject, 22, nullptr);
}

// SIGNAL 23
void SupabaseClient::emailExists(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 23, nullptr, _t1);
}

// SIGNAL 24
void SupabaseClient::emailAvailable(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 24, nullptr, _t1);
}

// SIGNAL 25
void SupabaseClient::emailCheckFailed(const QString & _t1, const QString & _t2)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 25, nullptr, _t1, _t2);
}

// SIGNAL 26
void SupabaseClient::googleUserExists(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 26, nullptr, _t1);
}

// SIGNAL 27
void SupabaseClient::googleUserNotExists(const QString & _t1, const QString & _t2)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 27, nullptr, _t1, _t2);
}

// SIGNAL 28
void SupabaseClient::googleAccountLimitExceeded(const QString & _t1, const QString & _t2)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 28, nullptr, _t1, _t2);
}

// SIGNAL 29
void SupabaseClient::googleAccountCreated(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 29, nullptr, _t1);
}

// SIGNAL 30
void SupabaseClient::paymentConfigLoaded(int _t1, const QString & _t2, const QString & _t3, const QString & _t4)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 30, nullptr, _t1, _t2, _t3, _t4);
}

// SIGNAL 31
void SupabaseClient::paymentQRGenerated(const QPixmap & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 31, nullptr, _t1);
}

// SIGNAL 32
void SupabaseClient::paymentQRFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 32, nullptr, _t1);
}

// SIGNAL 33
void SupabaseClient::paymentSuccessful()
{
    QMetaObject::activate(this, &staticMetaObject, 33, nullptr);
}

// SIGNAL 34
void SupabaseClient::paymentFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 34, nullptr, _t1);
}

// SIGNAL 35
void SupabaseClient::paymentRecordSaved()
{
    QMetaObject::activate(this, &staticMetaObject, 35, nullptr);
}

// SIGNAL 36
void SupabaseClient::paymentRecordFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 36, nullptr, _t1);
}

// SIGNAL 37
void SupabaseClient::accountUpgraded(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 37, nullptr, _t1);
}

// SIGNAL 38
void SupabaseClient::internetConnectionLost(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 38, nullptr, _t1);
}
QT_WARNING_POP
