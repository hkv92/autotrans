/****************************************************************************
** Meta object code from reading C++ file 'authenticationservice.h'
**
** Created by: The Qt Meta Object Compiler version 69 (Qt 6.9.1)
**
** WARNING! All changes made in this file will be lost!
*****************************************************************************/

#include "../../../../src/authenticationservice.h"
#include <QtNetwork/QSslError>
#include <QtCore/qmetatype.h>

#include <QtCore/qtmochelpers.h>

#include <memory>


#include <QtCore/qxptype_traits.h>
#if !defined(Q_MOC_OUTPUT_REVISION)
#error "The header file 'authenticationservice.h' doesn't include <QObject>."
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
struct qt_meta_tag_ZN21AuthenticationServiceE_t {};
} // unnamed namespace

template <> constexpr inline auto AuthenticationService::qt_create_metaobjectdata<qt_meta_tag_ZN21AuthenticationServiceE_t>()
{
    namespace QMC = QtMocConstants;
    QtMocHelpers::StringRefStorage qt_stringData {
        "AuthenticationService",
        "loginSuccessful",
        "",
        "UserData",
        "userData",
        "loginFailed",
        "errorMessage",
        "registrationSuccessful",
        "registrationFailed",
        "googleUserExists",
        "googleUserNotExists",
        "email",
        "fullName",
        "googleAccountLimitExceeded",
        "otpSent",
        "otpSendFailed",
        "otpVerified",
        "otpVerificationFailed",
        "passwordResetSent",
        "message",
        "passwordResetFailed",
        "passwordUpdated",
        "userId",
        "passwordUpdateFailed",
        "profileUpdateSuccessful",
        "profileUpdateFailed",
        "onLoginCompleted",
        "onNormalAccountCreated",
        "onGoogleAccountCreated",
        "onGoogleUserDataReceived",
        "onGoogleUserCheckCompleted",
        "onGoogleUserByEmailReceived"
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
        // Signal 'registrationSuccessful'
        QtMocHelpers::SignalData<void(const UserData &)>(7, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'registrationFailed'
        QtMocHelpers::SignalData<void(const QString &)>(8, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'googleUserExists'
        QtMocHelpers::SignalData<void(const UserData &)>(9, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'googleUserNotExists'
        QtMocHelpers::SignalData<void(const QString &, const QString &)>(10, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 11 }, { QMetaType::QString, 12 },
        }}),
        // Signal 'googleAccountLimitExceeded'
        QtMocHelpers::SignalData<void(const QString &, const QString &)>(13, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 11 }, { QMetaType::QString, 12 },
        }}),
        // Signal 'otpSent'
        QtMocHelpers::SignalData<void(const UserData &)>(14, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'otpSendFailed'
        QtMocHelpers::SignalData<void(const QString &)>(15, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'otpVerified'
        QtMocHelpers::SignalData<void(const UserData &)>(16, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'otpVerificationFailed'
        QtMocHelpers::SignalData<void(const QString &)>(17, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'passwordResetSent'
        QtMocHelpers::SignalData<void(const QString &, const UserData &)>(18, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 19 }, { 0x80000000 | 3, 4 },
        }}),
        // Signal 'passwordResetFailed'
        QtMocHelpers::SignalData<void(const QString &)>(20, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'passwordUpdated'
        QtMocHelpers::SignalData<void(int)>(21, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::Int, 22 },
        }}),
        // Signal 'passwordUpdateFailed'
        QtMocHelpers::SignalData<void(const QString &)>(23, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Signal 'profileUpdateSuccessful'
        QtMocHelpers::SignalData<void(const UserData &)>(24, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'profileUpdateFailed'
        QtMocHelpers::SignalData<void(const QString &)>(25, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::QString, 6 },
        }}),
        // Slot 'onLoginCompleted'
        QtMocHelpers::SlotData<void()>(26, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onNormalAccountCreated'
        QtMocHelpers::SlotData<void()>(27, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onGoogleAccountCreated'
        QtMocHelpers::SlotData<void()>(28, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onGoogleUserDataReceived'
        QtMocHelpers::SlotData<void()>(29, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onGoogleUserCheckCompleted'
        QtMocHelpers::SlotData<void()>(30, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onGoogleUserByEmailReceived'
        QtMocHelpers::SlotData<void()>(31, 2, QMC::AccessPrivate, QMetaType::Void),
    };
    QtMocHelpers::UintData qt_properties {
    };
    QtMocHelpers::UintData qt_enums {
    };
    return QtMocHelpers::metaObjectData<AuthenticationService, qt_meta_tag_ZN21AuthenticationServiceE_t>(QMC::MetaObjectFlag{}, qt_stringData,
            qt_methods, qt_properties, qt_enums);
}
Q_CONSTINIT const QMetaObject AuthenticationService::staticMetaObject = { {
    QMetaObject::SuperData::link<QObject::staticMetaObject>(),
    qt_staticMetaObjectStaticContent<qt_meta_tag_ZN21AuthenticationServiceE_t>.stringdata,
    qt_staticMetaObjectStaticContent<qt_meta_tag_ZN21AuthenticationServiceE_t>.data,
    qt_static_metacall,
    nullptr,
    qt_staticMetaObjectRelocatingContent<qt_meta_tag_ZN21AuthenticationServiceE_t>.metaTypes,
    nullptr
} };

void AuthenticationService::qt_static_metacall(QObject *_o, QMetaObject::Call _c, int _id, void **_a)
{
    auto *_t = static_cast<AuthenticationService *>(_o);
    if (_c == QMetaObject::InvokeMetaMethod) {
        switch (_id) {
        case 0: _t->loginSuccessful((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 1: _t->loginFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 2: _t->registrationSuccessful((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 3: _t->registrationFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 4: _t->googleUserExists((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 5: _t->googleUserNotExists((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[2]))); break;
        case 6: _t->googleAccountLimitExceeded((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[2]))); break;
        case 7: _t->otpSent((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 8: _t->otpSendFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 9: _t->otpVerified((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 10: _t->otpVerificationFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 11: _t->passwordResetSent((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<UserData>>(_a[2]))); break;
        case 12: _t->passwordResetFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 13: _t->passwordUpdated((*reinterpret_cast< std::add_pointer_t<int>>(_a[1]))); break;
        case 14: _t->passwordUpdateFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 15: _t->profileUpdateSuccessful((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 16: _t->profileUpdateFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 17: _t->onLoginCompleted(); break;
        case 18: _t->onNormalAccountCreated(); break;
        case 19: _t->onGoogleAccountCreated(); break;
        case 20: _t->onGoogleUserDataReceived(); break;
        case 21: _t->onGoogleUserCheckCompleted(); break;
        case 22: _t->onGoogleUserByEmailReceived(); break;
        default: ;
        }
    }
    if (_c == QMetaObject::IndexOfMethod) {
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const UserData & )>(_a, &AuthenticationService::loginSuccessful, 0))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const QString & )>(_a, &AuthenticationService::loginFailed, 1))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const UserData & )>(_a, &AuthenticationService::registrationSuccessful, 2))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const QString & )>(_a, &AuthenticationService::registrationFailed, 3))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const UserData & )>(_a, &AuthenticationService::googleUserExists, 4))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const QString & , const QString & )>(_a, &AuthenticationService::googleUserNotExists, 5))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const QString & , const QString & )>(_a, &AuthenticationService::googleAccountLimitExceeded, 6))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const UserData & )>(_a, &AuthenticationService::otpSent, 7))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const QString & )>(_a, &AuthenticationService::otpSendFailed, 8))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const UserData & )>(_a, &AuthenticationService::otpVerified, 9))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const QString & )>(_a, &AuthenticationService::otpVerificationFailed, 10))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const QString & , const UserData & )>(_a, &AuthenticationService::passwordResetSent, 11))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const QString & )>(_a, &AuthenticationService::passwordResetFailed, 12))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(int )>(_a, &AuthenticationService::passwordUpdated, 13))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const QString & )>(_a, &AuthenticationService::passwordUpdateFailed, 14))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const UserData & )>(_a, &AuthenticationService::profileUpdateSuccessful, 15))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthenticationService::*)(const QString & )>(_a, &AuthenticationService::profileUpdateFailed, 16))
            return;
    }
}

const QMetaObject *AuthenticationService::metaObject() const
{
    return QObject::d_ptr->metaObject ? QObject::d_ptr->dynamicMetaObject() : &staticMetaObject;
}

void *AuthenticationService::qt_metacast(const char *_clname)
{
    if (!_clname) return nullptr;
    if (!strcmp(_clname, qt_staticMetaObjectStaticContent<qt_meta_tag_ZN21AuthenticationServiceE_t>.strings))
        return static_cast<void*>(this);
    return QObject::qt_metacast(_clname);
}

int AuthenticationService::qt_metacall(QMetaObject::Call _c, int _id, void **_a)
{
    _id = QObject::qt_metacall(_c, _id, _a);
    if (_id < 0)
        return _id;
    if (_c == QMetaObject::InvokeMetaMethod) {
        if (_id < 23)
            qt_static_metacall(this, _c, _id, _a);
        _id -= 23;
    }
    if (_c == QMetaObject::RegisterMethodArgumentMetaType) {
        if (_id < 23)
            *reinterpret_cast<QMetaType *>(_a[0]) = QMetaType();
        _id -= 23;
    }
    return _id;
}

// SIGNAL 0
void AuthenticationService::loginSuccessful(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 0, nullptr, _t1);
}

// SIGNAL 1
void AuthenticationService::loginFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 1, nullptr, _t1);
}

// SIGNAL 2
void AuthenticationService::registrationSuccessful(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 2, nullptr, _t1);
}

// SIGNAL 3
void AuthenticationService::registrationFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 3, nullptr, _t1);
}

// SIGNAL 4
void AuthenticationService::googleUserExists(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 4, nullptr, _t1);
}

// SIGNAL 5
void AuthenticationService::googleUserNotExists(const QString & _t1, const QString & _t2)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 5, nullptr, _t1, _t2);
}

// SIGNAL 6
void AuthenticationService::googleAccountLimitExceeded(const QString & _t1, const QString & _t2)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 6, nullptr, _t1, _t2);
}

// SIGNAL 7
void AuthenticationService::otpSent(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 7, nullptr, _t1);
}

// SIGNAL 8
void AuthenticationService::otpSendFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 8, nullptr, _t1);
}

// SIGNAL 9
void AuthenticationService::otpVerified(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 9, nullptr, _t1);
}

// SIGNAL 10
void AuthenticationService::otpVerificationFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 10, nullptr, _t1);
}

// SIGNAL 11
void AuthenticationService::passwordResetSent(const QString & _t1, const UserData & _t2)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 11, nullptr, _t1, _t2);
}

// SIGNAL 12
void AuthenticationService::passwordResetFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 12, nullptr, _t1);
}

// SIGNAL 13
void AuthenticationService::passwordUpdated(int _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 13, nullptr, _t1);
}

// SIGNAL 14
void AuthenticationService::passwordUpdateFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 14, nullptr, _t1);
}

// SIGNAL 15
void AuthenticationService::profileUpdateSuccessful(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 15, nullptr, _t1);
}

// SIGNAL 16
void AuthenticationService::profileUpdateFailed(const QString & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 16, nullptr, _t1);
}
QT_WARNING_POP
