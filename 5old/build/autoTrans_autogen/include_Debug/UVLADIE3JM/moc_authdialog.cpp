/****************************************************************************
** Meta object code from reading C++ file 'authdialog.h'
**
** Created by: The Qt Meta Object Compiler version 69 (Qt 6.9.1)
**
** WARNING! All changes made in this file will be lost!
*****************************************************************************/

#include "../../../../src/authdialog.h"
#include <QtCore/qmetatype.h>

#include <QtCore/qtmochelpers.h>

#include <memory>


#include <QtCore/qxptype_traits.h>
#if !defined(Q_MOC_OUTPUT_REVISION)
#error "The header file 'authdialog.h' doesn't include <QObject>."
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
struct qt_meta_tag_ZN10AuthDialogE_t {};
} // unnamed namespace

template <> constexpr inline auto AuthDialog::qt_create_metaobjectdata<qt_meta_tag_ZN10AuthDialogE_t>()
{
    namespace QMC = QtMocConstants;
    QtMocHelpers::StringRefStorage qt_stringData {
        "AuthDialog",
        "loginSuccessful",
        "",
        "UserData",
        "userData",
        "registrationSuccessful",
        "PostAuthManager::AuthType",
        "authType",
        "verificationCompleted",
        "logoutRequested",
        "onTrialTimeUpdated",
        "secondsLeft",
        "switchToLogin",
        "switchToRegister",
        "switchToForgotPassword",
        "switchToVerifyOTP",
        "switchToResetPassword",
        "onLoginClicked",
        "onLoginShowPasswordClicked",
        "onLoginFieldsChanged",
        "onRegisterClicked",
        "onRegisterShowPasswordClicked",
        "onForgotSendClicked",
        "onVerifyOtpChanged",
        "onVerifyBackClicked",
        "onVerifyResendClicked",
        "onVerifyCompleted",
        "onResetClicked",
        "onEditSaveClicked",
        "onEditBackClicked",
        "onEditShowPasswordClicked",
        "onEditFieldChanged",
        "onPasswordConfirmClicked",
        "onPasswordConfirmBackClicked",
        "onPasswordConfirmShowPasswordClicked",
        "onGoogleCompleteClicked",
        "onGoogleCompleteBackClicked",
        "onGoogleCompleteShowPasswordClicked",
        "onPasswordVerificationSuccess",
        "onPasswordVerificationFailed",
        "errorMessage",
        "applyPendingChanges",
        "proceedWithEmailChange",
        "onLogoutClicked",
        "onEditProfileClicked",
        "onUpgradeToProClicked",
        "switchToPayment",
        "onGoogleLoginClicked",
        "onGoogleAuthGranted",
        "onGoogleAuthError",
        "error",
        "errorDescription",
        "uri",
        "onGoogleUserExists",
        "onGoogleUserNotExists",
        "email",
        "fullName",
        "onGoogleAccountLimitExceeded"
    };

    QtMocHelpers::UintData qt_methods {
        // Signal 'loginSuccessful'
        QtMocHelpers::SignalData<void(const UserData &)>(1, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'registrationSuccessful'
        QtMocHelpers::SignalData<void(const UserData &, PostAuthManager::AuthType)>(5, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 }, { 0x80000000 | 6, 7 },
        }}),
        // Signal 'verificationCompleted'
        QtMocHelpers::SignalData<void(const UserData &)>(8, 2, QMC::AccessPublic, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Signal 'logoutRequested'
        QtMocHelpers::SignalData<void()>(9, 2, QMC::AccessPublic, QMetaType::Void),
        // Slot 'onTrialTimeUpdated'
        QtMocHelpers::SlotData<void(qint64)>(10, 2, QMC::AccessPublic, QMetaType::Void, {{
            { QMetaType::LongLong, 11 },
        }}),
        // Slot 'switchToLogin'
        QtMocHelpers::SlotData<void()>(12, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'switchToRegister'
        QtMocHelpers::SlotData<void()>(13, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'switchToForgotPassword'
        QtMocHelpers::SlotData<void()>(14, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'switchToVerifyOTP'
        QtMocHelpers::SlotData<void()>(15, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'switchToResetPassword'
        QtMocHelpers::SlotData<void()>(16, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onLoginClicked'
        QtMocHelpers::SlotData<void()>(17, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onLoginShowPasswordClicked'
        QtMocHelpers::SlotData<void()>(18, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onLoginFieldsChanged'
        QtMocHelpers::SlotData<void()>(19, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onRegisterClicked'
        QtMocHelpers::SlotData<void()>(20, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onRegisterShowPasswordClicked'
        QtMocHelpers::SlotData<void()>(21, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onForgotSendClicked'
        QtMocHelpers::SlotData<void()>(22, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onVerifyOtpChanged'
        QtMocHelpers::SlotData<void()>(23, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onVerifyBackClicked'
        QtMocHelpers::SlotData<void()>(24, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onVerifyResendClicked'
        QtMocHelpers::SlotData<void()>(25, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onVerifyCompleted'
        QtMocHelpers::SlotData<void()>(26, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onResetClicked'
        QtMocHelpers::SlotData<void()>(27, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onEditSaveClicked'
        QtMocHelpers::SlotData<void()>(28, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onEditBackClicked'
        QtMocHelpers::SlotData<void()>(29, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onEditShowPasswordClicked'
        QtMocHelpers::SlotData<void()>(30, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onEditFieldChanged'
        QtMocHelpers::SlotData<void()>(31, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onPasswordConfirmClicked'
        QtMocHelpers::SlotData<void()>(32, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onPasswordConfirmBackClicked'
        QtMocHelpers::SlotData<void()>(33, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onPasswordConfirmShowPasswordClicked'
        QtMocHelpers::SlotData<void()>(34, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onGoogleCompleteClicked'
        QtMocHelpers::SlotData<void()>(35, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onGoogleCompleteBackClicked'
        QtMocHelpers::SlotData<void()>(36, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onGoogleCompleteShowPasswordClicked'
        QtMocHelpers::SlotData<void()>(37, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onPasswordVerificationSuccess'
        QtMocHelpers::SlotData<void(const UserData &)>(38, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Slot 'onPasswordVerificationFailed'
        QtMocHelpers::SlotData<void(const QString &)>(39, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::QString, 40 },
        }}),
        // Slot 'applyPendingChanges'
        QtMocHelpers::SlotData<void()>(41, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'proceedWithEmailChange'
        QtMocHelpers::SlotData<void()>(42, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onLogoutClicked'
        QtMocHelpers::SlotData<void()>(43, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onEditProfileClicked'
        QtMocHelpers::SlotData<void()>(44, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onUpgradeToProClicked'
        QtMocHelpers::SlotData<void()>(45, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'switchToPayment'
        QtMocHelpers::SlotData<void()>(46, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onGoogleLoginClicked'
        QtMocHelpers::SlotData<void()>(47, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onGoogleAuthGranted'
        QtMocHelpers::SlotData<void()>(48, 2, QMC::AccessPrivate, QMetaType::Void),
        // Slot 'onGoogleAuthError'
        QtMocHelpers::SlotData<void(const QString &, const QString &, const QUrl &)>(49, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::QString, 50 }, { QMetaType::QString, 51 }, { QMetaType::QUrl, 52 },
        }}),
        // Slot 'onGoogleUserExists'
        QtMocHelpers::SlotData<void(const UserData &)>(53, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { 0x80000000 | 3, 4 },
        }}),
        // Slot 'onGoogleUserNotExists'
        QtMocHelpers::SlotData<void(const QString &, const QString &)>(54, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::QString, 55 }, { QMetaType::QString, 56 },
        }}),
        // Slot 'onGoogleAccountLimitExceeded'
        QtMocHelpers::SlotData<void(const QString &, const QString &)>(57, 2, QMC::AccessPrivate, QMetaType::Void, {{
            { QMetaType::QString, 55 }, { QMetaType::QString, 56 },
        }}),
    };
    QtMocHelpers::UintData qt_properties {
    };
    QtMocHelpers::UintData qt_enums {
    };
    return QtMocHelpers::metaObjectData<AuthDialog, qt_meta_tag_ZN10AuthDialogE_t>(QMC::MetaObjectFlag{}, qt_stringData,
            qt_methods, qt_properties, qt_enums);
}
Q_CONSTINIT const QMetaObject AuthDialog::staticMetaObject = { {
    QMetaObject::SuperData::link<QDialog::staticMetaObject>(),
    qt_staticMetaObjectStaticContent<qt_meta_tag_ZN10AuthDialogE_t>.stringdata,
    qt_staticMetaObjectStaticContent<qt_meta_tag_ZN10AuthDialogE_t>.data,
    qt_static_metacall,
    nullptr,
    qt_staticMetaObjectRelocatingContent<qt_meta_tag_ZN10AuthDialogE_t>.metaTypes,
    nullptr
} };

void AuthDialog::qt_static_metacall(QObject *_o, QMetaObject::Call _c, int _id, void **_a)
{
    auto *_t = static_cast<AuthDialog *>(_o);
    if (_c == QMetaObject::InvokeMetaMethod) {
        switch (_id) {
        case 0: _t->loginSuccessful((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 1: _t->registrationSuccessful((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<PostAuthManager::AuthType>>(_a[2]))); break;
        case 2: _t->verificationCompleted((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 3: _t->logoutRequested(); break;
        case 4: _t->onTrialTimeUpdated((*reinterpret_cast< std::add_pointer_t<qint64>>(_a[1]))); break;
        case 5: _t->switchToLogin(); break;
        case 6: _t->switchToRegister(); break;
        case 7: _t->switchToForgotPassword(); break;
        case 8: _t->switchToVerifyOTP(); break;
        case 9: _t->switchToResetPassword(); break;
        case 10: _t->onLoginClicked(); break;
        case 11: _t->onLoginShowPasswordClicked(); break;
        case 12: _t->onLoginFieldsChanged(); break;
        case 13: _t->onRegisterClicked(); break;
        case 14: _t->onRegisterShowPasswordClicked(); break;
        case 15: _t->onForgotSendClicked(); break;
        case 16: _t->onVerifyOtpChanged(); break;
        case 17: _t->onVerifyBackClicked(); break;
        case 18: _t->onVerifyResendClicked(); break;
        case 19: _t->onVerifyCompleted(); break;
        case 20: _t->onResetClicked(); break;
        case 21: _t->onEditSaveClicked(); break;
        case 22: _t->onEditBackClicked(); break;
        case 23: _t->onEditShowPasswordClicked(); break;
        case 24: _t->onEditFieldChanged(); break;
        case 25: _t->onPasswordConfirmClicked(); break;
        case 26: _t->onPasswordConfirmBackClicked(); break;
        case 27: _t->onPasswordConfirmShowPasswordClicked(); break;
        case 28: _t->onGoogleCompleteClicked(); break;
        case 29: _t->onGoogleCompleteBackClicked(); break;
        case 30: _t->onGoogleCompleteShowPasswordClicked(); break;
        case 31: _t->onPasswordVerificationSuccess((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 32: _t->onPasswordVerificationFailed((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1]))); break;
        case 33: _t->applyPendingChanges(); break;
        case 34: _t->proceedWithEmailChange(); break;
        case 35: _t->onLogoutClicked(); break;
        case 36: _t->onEditProfileClicked(); break;
        case 37: _t->onUpgradeToProClicked(); break;
        case 38: _t->switchToPayment(); break;
        case 39: _t->onGoogleLoginClicked(); break;
        case 40: _t->onGoogleAuthGranted(); break;
        case 41: _t->onGoogleAuthError((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[2])),(*reinterpret_cast< std::add_pointer_t<QUrl>>(_a[3]))); break;
        case 42: _t->onGoogleUserExists((*reinterpret_cast< std::add_pointer_t<UserData>>(_a[1]))); break;
        case 43: _t->onGoogleUserNotExists((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[2]))); break;
        case 44: _t->onGoogleAccountLimitExceeded((*reinterpret_cast< std::add_pointer_t<QString>>(_a[1])),(*reinterpret_cast< std::add_pointer_t<QString>>(_a[2]))); break;
        default: ;
        }
    }
    if (_c == QMetaObject::IndexOfMethod) {
        if (QtMocHelpers::indexOfMethod<void (AuthDialog::*)(const UserData & )>(_a, &AuthDialog::loginSuccessful, 0))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthDialog::*)(const UserData & , PostAuthManager::AuthType )>(_a, &AuthDialog::registrationSuccessful, 1))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthDialog::*)(const UserData & )>(_a, &AuthDialog::verificationCompleted, 2))
            return;
        if (QtMocHelpers::indexOfMethod<void (AuthDialog::*)()>(_a, &AuthDialog::logoutRequested, 3))
            return;
    }
}

const QMetaObject *AuthDialog::metaObject() const
{
    return QObject::d_ptr->metaObject ? QObject::d_ptr->dynamicMetaObject() : &staticMetaObject;
}

void *AuthDialog::qt_metacast(const char *_clname)
{
    if (!_clname) return nullptr;
    if (!strcmp(_clname, qt_staticMetaObjectStaticContent<qt_meta_tag_ZN10AuthDialogE_t>.strings))
        return static_cast<void*>(this);
    return QDialog::qt_metacast(_clname);
}

int AuthDialog::qt_metacall(QMetaObject::Call _c, int _id, void **_a)
{
    _id = QDialog::qt_metacall(_c, _id, _a);
    if (_id < 0)
        return _id;
    if (_c == QMetaObject::InvokeMetaMethod) {
        if (_id < 45)
            qt_static_metacall(this, _c, _id, _a);
        _id -= 45;
    }
    if (_c == QMetaObject::RegisterMethodArgumentMetaType) {
        if (_id < 45)
            *reinterpret_cast<QMetaType *>(_a[0]) = QMetaType();
        _id -= 45;
    }
    return _id;
}

// SIGNAL 0
void AuthDialog::loginSuccessful(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 0, nullptr, _t1);
}

// SIGNAL 1
void AuthDialog::registrationSuccessful(const UserData & _t1, PostAuthManager::AuthType _t2)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 1, nullptr, _t1, _t2);
}

// SIGNAL 2
void AuthDialog::verificationCompleted(const UserData & _t1)
{
    QMetaObject::activate<void>(this, &staticMetaObject, 2, nullptr, _t1);
}

// SIGNAL 3
void AuthDialog::logoutRequested()
{
    QMetaObject::activate(this, &staticMetaObject, 3, nullptr);
}
QT_WARNING_POP
