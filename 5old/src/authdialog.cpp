#include "authdialog.h"
#include "ui_auth_container.h"
#include "ui_auth_login.h"
#include "ui_auth_register.h"
#include "ui_auth_forgot.h"
#include "ui_auth_verify.h"
#include "ui_auth_reset.h"
#include "ui_auth_account.h"
#include "ui_auth_edit.h"
#include "ui_auth_password_confirm.h"
#include "ui_auth_google_complete.h"
#include "ui_auth_payment.h"
#include "ui_auth_about.h"
#include <iostream>
#include "thememanager.h"
#include "supabaseclient.h"
#include "authenticationservice.h"
#include "mainwindow.h"
#include "iconmanager.h"

#include <QMessageBox>
#include <QRegularExpression>
#include <QTimer>
#include <QToolButton>
#include <QApplication>
#include <QClipboard>
#include <QSettings>
#include <QRandomGenerator>
#include <QMetaObject>
#include <QDesktopServices>
#include <QUrl>
#include <QUrlQuery>
#include <QUuid>
#include <QJsonDocument>
#include <QJsonObject>
#include <QNetworkAccessManager>
#include <QNetworkRequest>
#include <QNetworkReply>
#include <QJsonDocument>
#include <QJsonObject>
#include <QtNetworkAuth>
#include <QOAuth2AuthorizationCodeFlow>
#include <QOAuthHttpServerReplyHandler>

AuthDialog::AuthDialog(QWidget *parent, LoginContext context)
    : QDialog(parent)
    , ui(new Ui::AuthContainer)
    , loginUI(new Ui::LoginForm)
    , registerUI(new Ui::RegisterForm)
    , forgotUI(new Ui::ForgotForm)
    , verifyUI(new Ui::VerifyForm)
    , resetUI(new Ui::ResetForm)
    , accountUI(new Ui::AccountForm)
    , editUI(new Ui::EditForm)
    , passwordConfirmUI(new Ui::PasswordConfirmForm)
    , googleCompleteUI(nullptr)
    , paymentUI(nullptr)
    , aboutUI(new Ui::AboutForm)
    , loginForm(nullptr)
    , registerForm(nullptr)
    , forgotForm(nullptr)
    , verifyForm(nullptr)
    , resetForm(nullptr)
    , accountForm(nullptr)
    , editForm(nullptr)
    , passwordConfirmForm(nullptr)
    , googleCompleteForm(nullptr)
    , paymentForm(nullptr)
    , aboutForm(nullptr)
    , m_currentState(FormState::LOGIN)
    , m_resendTimer(new QTimer(this))
    , m_resendCountdown(0)
    , m_supabaseClient(new SupabaseClient(this))
    , autoVerifyTimer(nullptr)
    , m_loginPasswordVisible(false)
    , m_registerPasswordVisible(false)
    , m_editPasswordVisible(false)
    , m_passwordConfirmVisible(false)
    , m_googleCompletePasswordVisible(false)
    , isVerifying(false)
    , m_waitingForFreshData(false)
    , m_registrationSignalEmitted(false)
    , m_googleOAuth(nullptr)
    , m_networkManager(new QNetworkAccessManager(this))
    , m_replyHandler(nullptr)
    , m_paymentCheckTimer(new QTimer(this))
    , m_paymentAmount(0)
    , m_paymentProcessed(false)
    // Form creation flags removed - now using QSet-based management
{


    // Initialize AuthContext (new state management system)
    m_authContext.reset();


    // Initialize form management system
    m_createdForms.clear();


    // Initialize management systems (Phase 4 & 5)
    m_timerManager.reset(new TimerManager(this));
    m_resourceManager.reset(new ResourceManager());


    ui->setupUi(this);

    // Set app icon cho AuthDialog
    QIcon appIcon(":/icon/autotrans.ico");
    setWindowIcon(appIcon);

    // Setup window with title bar for dragging (match 1old) - Non-modal for independent operation
    setWindowFlags(Qt::Window | Qt::WindowCloseButtonHint | Qt::WindowTitleHint);
    setModal(false);  // Allow interaction with main window


    setupUI();
    setupSupabaseConnections();
    setupGoogleOAuth();
    setupTheme();

    // CONDITIONAL TITLE: Set window title based on login context
    setWindowTitleByContext(context);

    // TIMER CONFLICT FIX: Tắt AuthDialog timer để tránh conflict với MainWindow timer
    if (m_supabaseClient) {
        m_supabaseClient->stopAccountCheckTimer();

        // Disconnect trialTimeUpdated signal để tránh immediate emission với cache data
        disconnect(m_supabaseClient, &SupabaseClient::trialTimeUpdated, this, &AuthDialog::onTrialTimeUpdated);
    }

    // Create essential forms like 2old (login + verify for registration flow)
    ensureFormCreated(FormState::LOGIN);
    ensureFormCreated(FormState::VERIFY_OTP);  // ← Create verify form early like 2old
    switchToForm(FormState::LOGIN);


}

AuthDialog::~AuthDialog()
{
    // OPTIMIZED: Final safety check only - main cleanup done in closeEvent
    m_isDestroying = true;

    try {
        if (m_supabaseClient) {
            disconnect(m_supabaseClient, nullptr, this, nullptr);
        }

        // Manual UI cleanup
        delete loginUI;
        delete registerUI;
        delete forgotUI;
        delete verifyUI;
        delete resetUI;
        delete accountUI;
        delete editUI;
        delete passwordConfirmUI;
        delete googleCompleteUI;
        delete paymentUI;
        delete aboutUI;
        delete ui;

    } catch (...) {
        // Silent fail in destructor
    }
}

void AuthDialog::reject()
{
    // OPTIMIZED: Use centralized cleanup
    performCriticalCleanup();
    QDialog::reject();
}

void AuthDialog::setupUI()
{
    // Set fixed size (updated to 320x400 for compact dialog after removing confirm password)
    setFixedSize(320, 400);

}

void AuthDialog::setupForms()
{
    // Legacy method - now handled by lazy loading

}

void AuthDialog::setupConnections()
{
    // Legacy method - now handled by individual form setup

}

void AuthDialog::setupSupabaseConnections()
{
    // PHASE 5 - CLEANUP: Connect AuthenticationService signals for login
    if (m_supabaseClient && m_supabaseClient->authenticationService()) {
        connect(m_supabaseClient->authenticationService(), &AuthenticationService::loginSuccessful,
                this, &AuthDialog::onSupabaseLoginSuccess);
        connect(m_supabaseClient->authenticationService(), &AuthenticationService::loginFailed,
                this, &AuthDialog::onSupabaseLoginFailed);

    }

    // Keep SupabaseClient connections for other operations (non-login)
    // connect(m_supabaseClient, &SupabaseClient::loginSuccessful, this, &AuthDialog::onSupabaseLoginSuccess); // MOVED to AuthenticationService
    // connect(m_supabaseClient, &SupabaseClient::loginFailed, this, &AuthDialog::onSupabaseLoginFailed); // MOVED to AuthenticationService
    connect(m_supabaseClient, &SupabaseClient::registerSuccessful, this, &AuthDialog::onSupabaseRegisterSuccess);
    connect(m_supabaseClient, &SupabaseClient::registerFailed, this, &AuthDialog::onSupabaseRegisterFailed);
    connect(m_supabaseClient, &SupabaseClient::otpVerifySuccessful, this, &AuthDialog::onSupabaseOTPVerifySuccess);
    connect(m_supabaseClient, &SupabaseClient::otpVerifyFailed, this, &AuthDialog::onSupabaseOTPVerifyFailed);
    connect(m_supabaseClient, &SupabaseClient::otpSentSuccessful, this, &AuthDialog::onSupabaseOTPSentSuccess);
    connect(m_supabaseClient, &SupabaseClient::otpSentFailed, this, &AuthDialog::onSupabaseOTPSentFailed);

    // PHASE 4 FIX: Connect AuthenticationService signals (for Google registration)
    if (m_supabaseClient && m_supabaseClient->authenticationService()) {

        connect(m_supabaseClient->authenticationService(), &AuthenticationService::registrationSuccessful,
                this, &AuthDialog::onSupabaseRegisterSuccess);
        // PHASE 5 - FIX: Connect registrationFailed for Normal registration error handling
        connect(m_supabaseClient->authenticationService(), &AuthenticationService::registrationFailed,
                this, &AuthDialog::onSupabaseRegisterFailed);

    } else {

    }

    // Connect forgot password signals (PHASE 3 - NEW: via AuthenticationService)
    connect(m_supabaseClient->authenticationService(), &AuthenticationService::passwordResetSent, this, &AuthDialog::onPasswordResetSent);
    connect(m_supabaseClient->authenticationService(), &AuthenticationService::passwordResetFailed, this, &AuthDialog::onPasswordResetFailed);

    // Connect profile update signals (PHASE 3 - NEW: via AuthenticationService)
    connect(m_supabaseClient->authenticationService(), &AuthenticationService::profileUpdateSuccessful, this, &AuthDialog::onProfileUpdateSuccessful);
    connect(m_supabaseClient->authenticationService(), &AuthenticationService::profileUpdateFailed, this, &AuthDialog::onProfileUpdateFailed);

    // Connect email validation signals
    connect(m_supabaseClient, &SupabaseClient::emailExists, this, &AuthDialog::onEmailExists);
    connect(m_supabaseClient, &SupabaseClient::emailAvailable, this, &AuthDialog::onEmailAvailable);
    connect(m_supabaseClient, &SupabaseClient::emailCheckFailed, this, &AuthDialog::onEmailCheckFailed);

    // Connect email change OTP signals
    connect(m_supabaseClient, &SupabaseClient::emailChangeOTPSent, this, &AuthDialog::onEmailChangeOTPSent);
    connect(m_supabaseClient, &SupabaseClient::emailChangeOTPFailed, this, &AuthDialog::onEmailChangeOTPFailed);

    // Connect trial time update signal
    connect(m_supabaseClient, &SupabaseClient::trialTimeUpdated, this, &AuthDialog::onTrialTimeUpdated);

    // Connect Google OAuth signals (PHASE 4 - NEW: via AuthenticationService)
    connect(m_supabaseClient->authenticationService(), &AuthenticationService::googleUserExists, this, &AuthDialog::onGoogleUserExists);
    connect(m_supabaseClient->authenticationService(), &AuthenticationService::googleUserNotExists, this, &AuthDialog::onGoogleUserNotExists);
    connect(m_supabaseClient->authenticationService(), &AuthenticationService::googleAccountLimitExceeded, this, &AuthDialog::onGoogleAccountLimitExceeded);
    // REMOVED: SupabaseClient::googleAccountLimitExceeded connection - now handled by AuthenticationService
    // REMOVED: Google registration now uses unified registerSuccessful signal

    // Connect Payment signals
    connect(m_supabaseClient, &SupabaseClient::paymentConfigLoaded, this, [this](int amount, const QString &bankName, const QString &accountNumber, const QString &accountOwner) {

        m_paymentAmount = amount;

        // Update payment UI with loaded config
        updatePaymentUI();

        // Now generate QR code since config is ready
        generatePaymentQR();

        // Start payment monitoring
        startPaymentMonitoring();
    });

    connect(m_supabaseClient, &SupabaseClient::paymentQRGenerated, this, [this](const QPixmap &qrCode) {


        // Record QR creation time for precise payment filtering
        m_qrCreationTime = QDateTime::currentDateTime();


        if (paymentUI && paymentUI->qrLabel) {
            paymentUI->qrLabel->setPixmap(qrCode.scaled(170, 170, Qt::KeepAspectRatio, Qt::SmoothTransformation));
        }
    });

    connect(m_supabaseClient, &SupabaseClient::paymentQRFailed, this, [this](const QString &errorMessage) {

        if (paymentUI && paymentUI->qrLabel) {
            paymentUI->qrLabel->setText("Lỗi tạo QR: " + errorMessage);
        }
    });

    connect(m_supabaseClient, &SupabaseClient::paymentSuccessful, this, [this]() {
        std::cout << "[PAYMENT] ===== PAYMENT SUCCESSFUL SIGNAL RECEIVED =====" << std::endl;

        // CRITICAL FIX: Check if payment already processed to prevent duplicates
        if (m_paymentProcessed) {
            std::cout << "[PAYMENT] WARNING: Payment already processed, ignoring duplicate signal" << std::endl;
            return;
        }

        std::cout << "[PAYMENT] User ID: " << m_userData.id << std::endl;
        std::cout << "[PAYMENT] Amount: " << m_paymentAmount << std::endl;
        std::cout << "[PAYMENT] Content: " << m_paymentContent.toStdString() << std::endl;

        // CRITICAL FIX: Stop payment monitoring immediately and set processed flag
        std::cout << "[PAYMENT] Stopping payment monitoring to prevent duplicates..." << std::endl;
        m_paymentProcessed = true;
        stopPaymentMonitoring();

        // Save payment record first
        if (m_userData.id > 0) {
            std::cout << "[PAYMENT] Saving payment record..." << std::endl;
            m_supabaseClient->savePaymentRecord(m_userData.id, m_paymentAmount, m_paymentContent, m_currentTransactionId);
        }
    });

    connect(m_supabaseClient, &SupabaseClient::paymentRecordSaved, this, [this]() {

        // Upgrade account after payment record is saved
        if (m_userData.id > 0) {
            m_supabaseClient->upgradeAccountToPro(m_userData.id);
        }
    });

    connect(m_supabaseClient, &SupabaseClient::paymentRecordFailed, this, [this](const QString &errorMessage) {

        // Still try to upgrade account even if record save fails
        if (m_userData.id > 0) {
            m_supabaseClient->upgradeAccountToPro(m_userData.id);
        }
    });

    connect(m_supabaseClient, &SupabaseClient::accountUpgraded, this, [this](const UserData &userData) {

        m_userData = userData;
        onPaymentSuccess();
    });

    connect(m_supabaseClient, &SupabaseClient::paymentFailed, this, [this](const QString &errorMessage) {

        if (paymentUI) {
            paymentUI->statusLabel->setText("❌ " + errorMessage);
            // paymentUI->checkPaymentButton->setText("Thử lại"); // Button removed
            // paymentUI->checkPaymentButton->setEnabled(true); // Button removed
        }
    });


}

void AuthDialog::setupTheme()
{
    // Apply ThemeManager CSS for color synchronization
    QString dialogCSS = ThemeManager::instance()->getDialogCSS();
    this->setStyleSheet(dialogCSS);

    // Connect to theme changes
    connect(ThemeManager::instance(), &ThemeManager::themeChanged, this, [this]() {
        QString dialogCSS = ThemeManager::instance()->getDialogCSS();
        this->setStyleSheet(dialogCSS);
        updateIconSizes(); // Update icon sizes when theme changes (may include font changes)

    });


}

void AuthDialog::updateIconSizes()
{
    // Update Google login button icon size based on current font
    if (isFormCreated(FormState::LOGIN) && loginUI && loginUI->googleLoginButton) {
        QFontMetrics fontMetrics(loginUI->googleLoginButton->font());
        int iconSize = fontMetrics.height() * 0.8;
        loginUI->googleLoginButton->setIconSize(QSize(iconSize, iconSize));

    }
}

void AuthDialog::switchToForm(FormState state)
{
    if (m_currentState == state) {
        return;
    }



    // THÊM MỚI: Clear tất cả form fields khi chuyển trang (Phương án 3)
    // CRITICAL: Don't clear if currently verifying OTP to prevent crash
    if (!isVerifying) {
        clearAllFormFields();
        resetAllFormStates();
    } else {

    }

    // Store previous state for clearing after switch (1old pattern)
    FormState previousState = m_currentState;

    // Set verify source flags based on transition (like 1old)
    if (state == FormState::VERIFY_OTP) {
        if (m_currentState == FormState::REGISTER) {
            isVerifyFromRegister = true;
            isVerifyFromForgotPassword = false;

        } else if (m_currentState == FormState::FORGOT_PASSWORD) {
            isVerifyFromForgotPassword = true;
            isVerifyFromRegister = false;

        } else {
            // Default case (from login or other)
            isVerifyFromRegister = false;
            isVerifyFromForgotPassword = false;

        }
    }

    m_currentState = state;

    // Ensure form is created before switching
    ensureFormCreated(state);

    // CRITICAL: Trigger validation AFTER form is created to set correct button states
    if (!isVerifying) {
        triggerFormValidation(state);

        // CRITICAL: Pre-fill edit form data AFTER clearing and validation
        if (state == FormState::EDIT_PROFILE) {
            prefillEditFormData();
        }
    }



    switch (state) {
        case FormState::LOGIN:
            ui->stackedWidget->setCurrentIndex(0);

            // Reset password visibility state when switching to login
            if (isFormCreated(FormState::LOGIN) && loginUI) {
                m_loginPasswordVisible = false;
                loginUI->passwordEdit->setEchoMode(QLineEdit::Password);
                loginUI->showPasswordButton->setText("Hiển thị mật khẩu");
            }
            break;
        case FormState::REGISTER:
            ui->stackedWidget->setCurrentIndex(1);

            // Reset password visibility state when switching to register
            if (isFormCreated(FormState::REGISTER) && registerUI) {
                m_registerPasswordVisible = false;
                registerUI->passwordEdit->setEchoMode(QLineEdit::Password);
                registerUI->showPasswordButton->setText("Hiển thị mật khẩu");

                // NO RESTORE NEEDED: Register form keeps its data during session navigation
            }
            break;
        case FormState::FORGOT_PASSWORD:
            ui->stackedWidget->setCurrentIndex(2);

            break;
        case FormState::VERIFY_OTP:
            // Find verify form index dynamically
            for (int i = 0; i < ui->stackedWidget->count(); ++i) {
                if (ui->stackedWidget->widget(i) == verifyForm) {
                    ui->stackedWidget->setCurrentIndex(i);

                    // Clear OTP fields invisibly for same-session navigation (security best practice)
                    // Use TimerManager for field clearing with enhanced safety
                    if (m_timerManager) {
                        m_timerManager->scheduleFieldClear([this]() {
                            // Enhanced safety check to prevent use-after-free crash
                            try {
                                // Check if object is being destroyed
                                if (m_isDestroying) {

                                    return;
                                }

                                if (isFormCreated(FormState::VERIFY_OTP) && verifyForm && verifyUI) {
                                    // CRITICAL: Clear focus from ALL OTP inputs before clearing text to prevent Qt crash
                                    QList<QLineEdit*> inputs = {verifyUI->otpInput1, verifyUI->otpInput2, verifyUI->otpInput3, verifyUI->otpInput4};
                                    for (QLineEdit* input : inputs) {
                                        if (input) {
                                            input->clearFocus();
                                        }
                                    }

                                    // Now safe to clear text with null checks
                                    if (verifyUI->otpInput1) verifyUI->otpInput1->clear();
                                    if (verifyUI->otpInput2) verifyUI->otpInput2->clear();
                                    if (verifyUI->otpInput3) verifyUI->otpInput3->clear();
                                    if (verifyUI->otpInput4) verifyUI->otpInput4->clear();

                                } else {

                                }
                            } catch (const std::exception& e) {

                            } catch (...) {

                            }
                        });
                    }


                    break;
                }
            }
            break;
        case FormState::RESET_PASSWORD:
            // Find reset form index dynamically
            for (int i = 0; i < ui->stackedWidget->count(); ++i) {
                if (ui->stackedWidget->widget(i) == resetForm) {
                    ui->stackedWidget->setCurrentIndex(i);

                    break;
                }
            }
            break;
        case FormState::ACCOUNT_INFO:
            // Find account form index dynamically
            for (int i = 0; i < ui->stackedWidget->count(); ++i) {
                if (ui->stackedWidget->widget(i) == accountForm) {
                    ui->stackedWidget->setCurrentIndex(i);

                    break;
                }
            }
            break;
        case FormState::EDIT_PROFILE:
            // Find edit form index dynamically
            for (int i = 0; i < ui->stackedWidget->count(); ++i) {
                if (ui->stackedWidget->widget(i) == editForm) {
                    ui->stackedWidget->setCurrentIndex(i);

                    break;
                }
            }
            break;
        case FormState::PASSWORD_CONFIRM:
            // Find password confirm form index dynamically
            for (int i = 0; i < ui->stackedWidget->count(); ++i) {
                if (ui->stackedWidget->widget(i) == passwordConfirmForm) {
                    ui->stackedWidget->setCurrentIndex(i);

                    // Clear password field invisibly for same-session navigation (security best practice)
                    // Use TimerManager for field clearing with enhanced safety
                    if (m_timerManager) {
                        m_timerManager->scheduleFieldClear([this]() {
                            // Enhanced safety check to prevent use-after-free crash
                            try {
                                // Check if object is being destroyed
                                if (m_isDestroying) {

                                    return;
                                }

                                if (isFormCreated(FormState::PASSWORD_CONFIRM) && passwordConfirmForm &&
                                    passwordConfirmUI && passwordConfirmUI->passwordEdit) {
                                    passwordConfirmUI->passwordEdit->clear();

                                } else {

                                }
                            } catch (const std::exception& e) {

                            } catch (...) {

                            }
                        });
                    }


                    break;
                }
            }
            break;
        case FormState::GOOGLE_COMPLETE_INFO:
            // Find google complete form index dynamically
            for (int i = 0; i < ui->stackedWidget->count(); ++i) {
                if (ui->stackedWidget->widget(i) == googleCompleteForm) {
                    ui->stackedWidget->setCurrentIndex(i);
                    break;
                }
            }
            break;
        case FormState::PAYMENT:
            // Find payment form index dynamically
            for (int i = 0; i < ui->stackedWidget->count(); ++i) {
                if (ui->stackedWidget->widget(i) == paymentForm) {
                    ui->stackedWidget->setCurrentIndex(i);
                    break;
                }
            }
            break;
        case FormState::ABOUT:
            // Find about form index dynamically
            for (int i = 0; i < ui->stackedWidget->count(); ++i) {
                if (ui->stackedWidget->widget(i) == aboutForm) {
                    ui->stackedWidget->setCurrentIndex(i);
                    break;
                }
            }
            break;

    }



    updateWindowTitle();

    // Use TimerManager for focus setting
    m_timerManager->scheduleFocusSet([this]() {
        focusFirstField();
    });

    // NO CLEARING in switchToForm - let hideEvent() handle it when forms are actually hidden
    // This ensures completely smooth transitions without any visible clearing



}

void AuthDialog::updateWindowTitle()
{
    switch (m_currentState) {
        case FormState::LOGIN:
            setWindowTitle("Đăng nhập để sử dụng app");
            break;
        case FormState::REGISTER:
            setWindowTitle("Đăng ký");
            break;
        case FormState::FORGOT_PASSWORD:
            setWindowTitle("Quên mật khẩu");
            break;
        case FormState::VERIFY_OTP:
            setWindowTitle("Xác thực OTP");
            break;
        case FormState::RESET_PASSWORD:
            setWindowTitle("Đặt lại mật khẩu");
            break;
        case FormState::ACCOUNT_INFO:
            setWindowTitle("Thông tin tài khoản");
            break;
        case FormState::EDIT_PROFILE:
            setWindowTitle("Sửa thông tin");
            break;
        case FormState::PASSWORD_CONFIRM:
            setWindowTitle("Xác nhận mật khẩu");
            break;
        case FormState::GOOGLE_COMPLETE_INFO:
            setWindowTitle("Hoàn tất đăng ký");
            break;
        case FormState::PAYMENT:
            setWindowTitle("Thanh toán");
            break;
        case FormState::ABOUT:
            setWindowTitle("Thông tin ứng dụng");
            break;
    }
}

// Form switching slots
void AuthDialog::switchToLogin() { switchToForm(FormState::LOGIN); }
void AuthDialog::switchToRegister() { switchToForm(FormState::REGISTER); }
void AuthDialog::switchToForgotPassword() { switchToForm(FormState::FORGOT_PASSWORD); }
void AuthDialog::switchToVerifyOTP() { switchToForm(FormState::VERIFY_OTP); }
void AuthDialog::switchToResetPassword() { switchToForm(FormState::RESET_PASSWORD); }

// Login form slots
void AuthDialog::onLoginClicked()
{



    if (!validateLoginForm()) {


        return;
    }

    QString email = loginUI->emailEdit->text().trimmed();
    QString password = loginUI->passwordEdit->text();





    setButtonLoading(loginUI->loginButton, true, "Đăng nhập");


    // Use AuthenticationService for real authentication (PHASE 5 - CLEANUP)


    m_supabaseClient->authenticationService()->loginWithEmail(email, password);

}

void AuthDialog::onLoginShowPasswordClicked()
{
    m_loginPasswordVisible = !m_loginPasswordVisible;

    if (m_loginPasswordVisible) {
        loginUI->passwordEdit->setEchoMode(QLineEdit::Normal);
        loginUI->showPasswordButton->setText("Ẩn mật khẩu");
    } else {
        loginUI->passwordEdit->setEchoMode(QLineEdit::Password);
        loginUI->showPasswordButton->setText("Hiển thị mật khẩu");
    }
}

void AuthDialog::onLoginFieldsChanged()
{
    if (!loginUI) return;

    QString email = loginUI->emailEdit->text().trimmed();
    QString password = loginUI->passwordEdit->text();

    // Enable login button only when both fields are filled
    bool fieldsValid = !email.isEmpty() && !password.isEmpty();
    loginUI->loginButton->setEnabled(fieldsValid);
}

// Register form slots
void AuthDialog::onRegisterClicked()
{


    // Reset registration tracking flags for new registration
    m_registrationSignalEmitted = false;
    m_waitingForFreshData = false;

    // Ensure register form is created before accessing UI elements
    ensureFormCreated(FormState::REGISTER);

    if (!validateRegisterForm()) {

        return;
    }

    QString fullName = registerUI->fullNameEdit->text().trimmed();
    QString email = registerUI->emailEdit->text().trimmed();
    QString password = registerUI->passwordEdit->text();
    QString phone = registerUI->phoneEdit->text().trimmed();



    setButtonLoading(registerUI->registerButton, true, "Đăng ký tài khoản");
    // Use AuthenticationService for real registration (PHASE 5 - CLEANUP)
    m_supabaseClient->authenticationService()->registerWithEmail(fullName, email, password, phone);
}

void AuthDialog::onRegisterShowPasswordClicked()
{
    ensureFormCreated(FormState::REGISTER);

    m_registerPasswordVisible = !m_registerPasswordVisible;

    if (m_registerPasswordVisible) {
        registerUI->passwordEdit->setEchoMode(QLineEdit::Normal);
        registerUI->showPasswordButton->setText("Ẩn mật khẩu");
    } else {
        registerUI->passwordEdit->setEchoMode(QLineEdit::Password);
        registerUI->showPasswordButton->setText("Hiển thị mật khẩu");
    }
}

void AuthDialog::focusFirstField()
{
    switch (m_currentState) {
        case FormState::LOGIN:
            if (loginUI && loginUI->emailEdit) {
                loginUI->emailEdit->setFocus();
            }
            break;
        case FormState::REGISTER:
            if (registerUI && registerUI->fullNameEdit) {
                registerUI->fullNameEdit->setFocus();
            }
            break;
        case FormState::FORGOT_PASSWORD:
            if (forgotUI && forgotUI->emailEdit) {
                forgotUI->emailEdit->setFocus();
            }
            break;
        case FormState::VERIFY_OTP:
            if (verifyUI && verifyUI->otpInput1) {
                verifyUI->otpInput1->setFocus();
            } else {

            }
            break;
        case FormState::RESET_PASSWORD:
            if (resetUI && resetUI->passwordEdit) {
                resetUI->passwordEdit->setFocus();
            }
            break;
        case FormState::EDIT_PROFILE:
            if (editUI && editUI->fullNameEdit) {
                editUI->fullNameEdit->setFocus();
            }
            break;
        case FormState::PASSWORD_CONFIRM:
            if (passwordConfirmUI && passwordConfirmUI->passwordEdit) {
                passwordConfirmUI->passwordEdit->setFocus();
            }
            break;
        case FormState::GOOGLE_COMPLETE_INFO:
            if (googleCompleteUI && googleCompleteUI->phoneEdit) {
                googleCompleteUI->phoneEdit->setFocus();
            }
            break;
    }
}

// Supabase callback methods
void AuthDialog::onSupabaseLoginSuccess(const UserData &userData)
{


    // Check if this is password confirmation flow using AuthContext
    if (m_authContext.needsPasswordConfirm() && m_authContext.currentFlow != AuthContext::NONE) {

        onPasswordVerificationSuccess(userData);
        return;
    }

    setButtonLoading(loginUI->loginButton, false, "Đăng nhập");


    // Login successful - no OTP verification needed for login
    {


        // Login successful - keep form data for user convenience

        // IMPORTANT: Set m_userData first before calling switchToAccountInfo
        m_userData = userData;

        // IMMEDIATE CACHE UPDATE: Save fresh login data to cache immediately
        if (m_supabaseClient) {
            m_supabaseClient->saveAuthToken(userData);
        }

        // Use switchToAccountInfo() method which has complete logic for:
        // - Trial time calculation and display
        // - Upgrade button show/hide
        // - Status display with proper styling
        // - All UI element updates
        switchToAccountInfo();

        // DIRECT ICON UPDATE - Independent of signal system

        if (parent()) {
            MainWindow* mainWindow = qobject_cast<MainWindow*>(parent());
            if (mainWindow && mainWindow->getIconManager()) {

                mainWindow->getIconManager()->setLoginIcon(userData);

            } else {

            }
        } else {

        }
        // Emit success signal to MainWindow
        emit loginSuccessful(userData);


        // IMPORTANT: Ensure ALL signal connections are established properly
        ensureMainWindowConnections();
    }
}

void AuthDialog::onSupabaseLoginFailed(const QString &errorMessage)
{
    // Supabase login failed
    // Login request failed from Supabase

    // Check if this is password confirmation flow using AuthContext
    if (m_authContext.needsPasswordConfirm() && m_authContext.currentFlow != AuthContext::NONE) {

        onPasswordVerificationFailed(errorMessage);
        return;
    }

    // No longer using login check for forgot password - handled directly by forgotPassword() method

    // Normal login failure handling
    setButtonLoading(loginUI->loginButton, false, "Đăng nhập");


    // LOGIN SECURITY: Generic error message - don't leak specific failure reason
    showMessage("Đăng nhập thất bại", "Email hoặc mật khẩu không chính xác");
    // Generic error message displayed to user for security
}

void AuthDialog::onSupabaseRegisterSuccess(const UserData &userData)
{


    // Save user data
    m_userData = userData;

    // UNIFIED: Detect registration type based on current form state
    if (m_currentState == FormState::REGISTER) {
        // Normal registration flow - needs OTP verification


        // Ensure register form exists before accessing UI
        ensureFormCreated(FormState::REGISTER);
        setButtonLoading(registerUI->registerButton, false, "Đăng ký tài khoản");
        // Switch to verify form FIRST (like 1old)
        switchToVerifyOTP();

        // Now safe to update UI after form is created
        ensureFormCreated(FormState::VERIFY_OTP);
        if (verifyUI->instructionLabel) {
            verifyUI->instructionLabel->setText(QString("Mã xác thực đã được gửi đến <b>%1</b>").arg(userData.email));
        }

        // PHASE 5 - CLEANUP: Use AuthenticationService for OTP operations
        m_supabaseClient->authenticationService()->sendOTP(userData);

    } else if (m_currentState == FormState::GOOGLE_COMPLETE_INFO) {
        // Google registration flow - direct to account info (no OTP needed)
        // Google registration - proceeding to account info

        // Set button back to normal state
        if (googleCompleteUI && googleCompleteUI->completeButton) {
            setButtonLoading(googleCompleteUI->completeButton, false, "Lưu");
        }

        // Switch to account info and update with user data
        switchToForm(FormState::ACCOUNT_INFO);
        updateAccountInfoWithUserData(userData);

        // Emit registration successful signal for PostAuthManager
        emitRegistrationSuccessfulSignal(userData, PostAuthManager::GOOGLE_REGISTER);
    }
}

void AuthDialog::onSupabaseRegisterFailed(const QString &errorMessage)
{
    // Supabase registration failed
    // Registration request failed from Supabase

    // FIXED: Cleanup pending account if registration failed after account creation
    if (!m_userData.email.isEmpty() && m_userData.status == "pending" && m_userData.id > 0) {

        if (m_supabaseClient) {
            m_supabaseClient->deletePendingAccount(m_userData.id, m_userData.email);
        }
        // Clear user data after cleanup
        m_userData = UserData();
    }

    // Check if this is Google complete form or regular register form
    if (m_currentState == FormState::GOOGLE_COMPLETE_INFO) {
        // Google complete form error
        ensureFormCreated(FormState::GOOGLE_COMPLETE_INFO);
        setButtonLoading(googleCompleteUI->completeButton, false, "Lưu");
        // Google complete button loading state cleared after error

        showMessage("Lỗi", errorMessage);
        // Google complete error message displayed to user
    } else {
        // Regular register form error
        ensureFormCreated(FormState::REGISTER);
        setButtonLoading(registerUI->registerButton, false, "Đăng ký tài khoản");
        // Register button loading state cleared after error

        showMessage("Đăng ký thất bại", errorMessage);
        // Registration error message displayed to user
    }
}

void AuthDialog::onSupabaseOTPVerifySuccess(const UserData &userData)
{
    // OTP verification successful

    // Reset verifying flag like 1old
    isVerifying = false;
    // Verifying flag reset

    // Reset verify source flags after successful verification
    isVerifyFromRegister = false;
    isVerifyFromForgotPassword = false;
    bool wasEmailChangeFlow = (m_authContext.currentFlow == AuthContext::EMAIL_CHANGE);


    // Check if this is email change flow
    if (wasEmailChangeFlow) {


        // Apply pending changes now that email is verified
        // This will switch to account info form inside applyPendingChanges()
        applyPendingChanges();

        // NO CLEARING - let hideEvent() handle it when form is actually hidden


        // Email change OTP verification completed - changes applied
        return;
    }

    // Check if this is forgot password flow
    if (!m_forgotPasswordEmail.isEmpty()) {


        // Switch to reset password form
        switchToResetPassword();

        // NO CLEARING - let hideEvent() handle it when form is actually hidden


        // Focus on password field
        if (resetUI && resetUI->passwordEdit) {
            resetUI->passwordEdit->setFocus();
        }

        // Forgot password OTP verification completed - switched to reset form
        return;
    }

    // Normal registration flow - UNIFIED with Google registration
    // Update user data
    m_userData = userData;
    // User data updated with verified information

    // FIX: Query fresh user data to get trial_start timestamp for trial time calculation
    if (userData.status == "trial" && !m_waitingForFreshData && userData.trialStartTimestamp.isEmpty() && m_supabaseClient) {

        m_waitingForFreshData = true;
        // Use loginWithVerifiedUser to get fresh data with trial_start timestamp
        m_supabaseClient->loginWithVerifiedUser(userData);
        return; // Exit here, will be called again with fresh data
    }

    // Check if this is fresh data response (prevent duplicate registration)
    if (m_waitingForFreshData) {

        m_waitingForFreshData = false;

        // Continue with registration completion but skip device registration (already done)
        completeNormalRegistrationFlow(userData);
        return;
    }

    // Reset flag and continue with normal flow (first time OTP verification)
    m_waitingForFreshData = false;
    completeNormalRegistrationFlow(userData);

    // OTP verification and registration flow completed
}

void AuthDialog::onSupabaseOTPVerifyFailed(const QString &errorMessage)
{



    // ======================== SỬA LỖI USE-AFTER-FREE ========================
    // Kiểm tra xem form verify và các thành phần UI của nó có còn tồn tại không.
    // Nếu không, có nghĩa là dialog đã bị đóng, ta không làm gì cả để tránh crash.
    if (!verifyForm || !isFormCreated(FormState::VERIFY_OTP)) {

        return;
    }
    // =====================================================================



    // Reset verifying flag like 1old
    isVerifying = false;



    showMessage("Lỗi xác thực", "Mã xác thực không đúng. Vui lòng thử lại!");

    // Clear OTP fields immediately for error case (1old pattern - user needs to retry)
    clearOtpFields();


    // Set focus to first input for retry
    if (verifyUI && verifyUI->otpInput1) {
        verifyUI->otpInput1->setFocus();

    }


}

void AuthDialog::onSupabaseOTPSentSuccess(const UserData &userData)
{
    try {

        // Simple button restore after 3 seconds
        QTimer::singleShot(3000, this, [this]() {
            if (this && verifyUI && verifyUI->resendButton) {
                verifyUI->resendButton->setEnabled(true);
                verifyUI->resendButton->setText("Gửi lại mã");
            }
        });



        // Step 3: Clear OTP fields for resend (user expects this)

        clearOtpFields();


        // Step 4: Set focus to first input

        if (verifyUI && verifyUI->otpInput1) {
            verifyUI->otpInput1->setFocus();

        } else {

        }



    } catch (const std::exception& e) {

    } catch (...) {

    }
}

void AuthDialog::onSupabaseOTPSentFailed(const QString &errorMessage)
{


    // Safety check for async callback
    if (!verifyForm || !isFormCreated(FormState::VERIFY_OTP)) {

        return;
    }

    showMessage("Gửi mã thất bại", errorMessage);
}

// Forgot password implementation
void AuthDialog::onForgotSendClicked()
{


    if (!forgotUI || !forgotUI->emailEdit) {

        return;
    }

    QString email = forgotUI->emailEdit->text().trimmed();

    // Validate email not empty
    if (email.isEmpty()) {
        showMessage("Lỗi", "Vui lòng nhập email!");
        return;
    }

    // Skip email format validation - only check existence in system

    // Store email for forgot password flow
    m_forgotPasswordEmail = email;

    // Use AuthenticationService for forgot password (PHASE 3 - NEW)

    m_supabaseClient->authenticationService()->forgotPassword(email);
}
void AuthDialog::onVerifyOtpChanged() { }
void AuthDialog::onVerifyBackClicked() {


    // FIXED: Cleanup pending account if user goes back from OTP during registration
    if (isVerifyFromRegister && !m_userData.email.isEmpty() && m_userData.status == "pending" && m_userData.id > 0) {

        if (m_supabaseClient) {
            m_supabaseClient->deletePendingAccount(m_userData.id, m_userData.email);
        }
        // Clear user data after cleanup
        m_userData = UserData();
    }

    // Smart back navigation based on source (like 1old)
    if (m_authContext.currentFlow == AuthContext::EMAIL_CHANGE) {

        switchToForm(FormState::EDIT_PROFILE);
    } else if (isVerifyFromForgotPassword) {

        switchToForm(FormState::FORGOT_PASSWORD);
    } else if (isVerifyFromRegister) {

        switchToForm(FormState::REGISTER);
    } else {

        switchToForm(FormState::LOGIN);
    }

    // NO CLEARING - let hideEvent() handle it when form is actually hidden

}
void AuthDialog::onVerifyResendClicked() {


    try {


        // Step 1: Validate UI components

        if (!verifyUI) {

            QMessageBox::critical(this, "Error", "verifyUI is NULL");
            return;
        }


        if (!verifyUI->resendButton) {

            QMessageBox::critical(this, "Error", "resendButton is NULL");
            return;
        }


        // Step 2: Validate user data


        if (m_userData.email.isEmpty()) {

            QMessageBox::critical(this, "Error", "Email data is empty");
            return;
        }


        // Step 3: Thread-safe button state change


        // Use QMetaObject::invokeMethod for thread-safe UI access
        QMetaObject::invokeMethod(this, [this]() {
            try {

                if (verifyUI && verifyUI->resendButton) {


                    // SKIP setEnabled(false) - test setText only
                    // verifyUI->resendButton->setEnabled(false);  // ← COMMENTED OUT



                    // Safe setText with explicit QString construction (capitalized)
                    QString buttonText = QString::fromUtf8("Đang gửi lại mã...");


                    // Check button validity again before setText
                    if (verifyUI->resendButton) {

                        verifyUI->resendButton->setText(buttonText);

                    } else {

                    }


                } else {

                }
            } catch (const std::exception& e) {

            } catch (...) {

            }
        }, Qt::QueuedConnection);



        // Step 4: Real OTP resend (like registration)


        // PHASE 5 - CLEANUP: Use AuthenticationService for OTP operations
        if (m_supabaseClient) {

            m_supabaseClient->authenticationService()->resendOTP(m_userData);

        } else {

            QMessageBox::critical(this, "Error", "Supabase client not available");
        }




    } catch (const std::exception& e) {

        QMessageBox::critical(this, "Exception", QString("Exception: %1").arg(e.what()));
    } catch (...) {

        QMessageBox::critical(this, "Exception", "Unknown exception occurred");
    }
}
void AuthDialog::onVerifyCompleted()
{


    // CRITICAL FIX: Remove blocking logic to prevent crash (from 0-note.md)
    // Allow verification to proceed even if isVerifying = true


    isVerifying = true;

    // Get OTP code like 1old
    QString otpCode = getFullOtpCode();


    // Simple validation - only check if it's 4 digits (auto-submit ensures this)
    if (otpCode.length() != 4 || !otpCode.contains(QRegularExpression("^[0-9]{4}$"))) {

        isVerifying = false;
        // This should not happen with auto-submit, but just in case
        return;
    }

    // Call Supabase verification like 1old (correct parameter order)


    try {
        if (!m_supabaseClient) {

            isVerifying = false;
            showMessage("Lỗi hệ thống", "Không thể kết nối đến máy chủ. Vui lòng thử lại!");
            return;
        }

        // Special handling for email change OTP verification
        if (m_authContext.currentFlow == AuthContext::EMAIL_CHANGE) {


            // For email change, we need to verify OTP using current user ID
            // because OTP was saved to current user, not the new email
            UserData currentUserData = m_supabaseClient->loadAuthToken();
            if (currentUserData.id <= 0) {

                isVerifying = false;
                showMessage("Lỗi", "Không thể xác định thông tin người dùng!");
                return;
            }


            // PHASE 5 - CLEANUP: Use AuthenticationService for OTP verification
            m_supabaseClient->authenticationService()->verifyOTP(otpCode, currentUserData);
        } else {
            // PHASE 5 - CLEANUP: Use AuthenticationService for OTP verification
            m_supabaseClient->authenticationService()->verifyOTP(otpCode, m_userData);
        }

    } catch (const std::exception& e) {

        isVerifying = false;
        showMessage("Lỗi hệ thống", "Đã xảy ra lỗi. Vui lòng thử lại!");
        return;
    } catch (...) {

        isVerifying = false;
        showMessage("Lỗi hệ thống", "Đã xảy ra lỗi không xác định. Vui lòng thử lại!");
        return;
    }

    // Simple: Wait for real OTP response, no force success needed
}
// Forgot password signal handlers
void AuthDialog::onPasswordResetSent(const QString &message, const UserData &userData)
{


    // Check if this is password update success (from reset form)
    if (m_currentState == FormState::RESET_PASSWORD && message.contains("cập nhật thành công")) {


        // Restore button state
        setButtonLoading(resetUI->resetButton, false, "Đặt lại mật khẩu");

        // Clear forgot password email
        m_forgotPasswordEmail.clear();

        // Show success message and switch to login
        showMessage("Thành công", "Mật khẩu đã được cập nhật thành công! Vui lòng đăng nhập với mật khẩu mới.");

        // Switch to login form
        switchToLogin();


        return;
    }

    // OTP sending success (from forgot form)


    // Store user data for OTP verification
    m_userData = userData;
    m_userData.isLoggedIn = false; // Not logged in yet, just for OTP verification

    // Switch to OTP verification for forgot password
    // Flag will be set automatically in switchToForm() based on current state
    switchToVerifyOTP();

    // Update instruction text for forgot password flow
    ensureFormCreated(FormState::VERIFY_OTP);
    if (verifyUI->instructionLabel) {
        verifyUI->instructionLabel->setText(QString("Mã xác thực đã được gửi đến <b>%1</b>").arg(m_forgotPasswordEmail));
    }

    // Setup OTP inputs and focus
    if (verifyUI) {
        setupOtpInputs();
        focusFirstOtpInput();
    }


}

void AuthDialog::onPasswordResetFailed(const QString &errorMessage)
{


    // Check if this is from password update (reset form) or OTP sending (forgot form)
    if (m_currentState == FormState::RESET_PASSWORD) {
        // Password update failed - stay on reset form, restore button
        setButtonLoading(resetUI->resetButton, false, "Đặt lại mật khẩu");
        showMessage("Lỗi", QString("Không thể cập nhật mật khẩu: %1").arg(errorMessage));
        return;
    }

    // OTP sending failed - clear email and switch back to forgot form
    m_forgotPasswordEmail.clear();
    switchToForgotPassword();

    // Show appropriate error message based on error type
    if (errorMessage.contains("not found", Qt::CaseInsensitive) ||
        errorMessage.contains("không tồn tại", Qt::CaseInsensitive) ||
        errorMessage.contains("does not exist", Qt::CaseInsensitive)) {
        // UPDATED: Use "Lỗi" title for consistency with other error messages
        showMessage("Lỗi", "Email không tồn tại trong hệ thống!");
    } else {
        showMessage("Lỗi", QString("Không thể gửi mã xác thực: %1").arg(errorMessage));
    }
}



void AuthDialog::onResetClicked()
{


    if (!resetUI || !resetUI->passwordEdit) {

        return;
    }

    QString newPassword = resetUI->passwordEdit->text();

    // Validate password
    if (newPassword.isEmpty()) {
        showMessage("Lỗi", "Vui lòng nhập mật khẩu mới!");
        return;
    }

    if (newPassword.length() < 4) {
        showMessage("Lỗi", "Mật khẩu phải có ít nhất 4 ký tự!");
        return;
    }

    // Set button loading state
    setButtonLoading(resetUI->resetButton, true, "Đang đặt lại...");

    // Call AuthenticationService to update password directly (after OTP verification) - PHASE 3 NEW
    if (m_supabaseClient && m_userData.id > 0) {

        // Use AuthenticationService for password update since OTP was already verified
        m_supabaseClient->authenticationService()->updatePassword(m_userData.id, newPassword);
    } else {

        setButtonLoading(resetUI->resetButton, false, "Đặt lại mật khẩu");
        showMessage("Lỗi", "Không thể đặt lại mật khẩu. Vui lòng thử lại!");
    }
}

void AuthDialog::onLogoutClicked()
{



    // Call logout from SupabaseClient
    if (m_supabaseClient) {

        m_supabaseClient->logout();
    }

    // Reset user data

    m_userData = UserData();

    // DIRECT ICON UPDATE - Independent of signal system

    if (parent()) {
        MainWindow* mainWindow = qobject_cast<MainWindow*>(parent());
        if (mainWindow && mainWindow->getIconManager()) {
            mainWindow->getIconManager()->setLogoutIcon();

        } else {

        }
    } else {

    }

    // ENSURE signal connections before emitting

    ensureMainWindowConnections();

    // Emit logout signal

    emit logoutRequested();

    // THAY ĐỔI: Về trang đăng nhập thay vì tắt dialog

    switchToForm(FormState::LOGIN);

    // LOGOUT TITLE FIX: Update title to "Đăng nhập" after logout (manual action)
    setWindowTitleByContext(LoginContext::MANUAL);

    // Clear ALL form fields and reset states after logout for complete security

    clearAllFormFields();
    resetAllFormStates();
    resetAllUIStates();



}

void AuthDialog::onEditProfileClicked()
{


    // Check account form data instead of m_userData

    if (isFormCreated(FormState::ACCOUNT_INFO) && accountUI) {

    } else {

    }

    switchToForm(FormState::EDIT_PROFILE);
}

// Edit form slots
void AuthDialog::onEditSaveClicked()
{


    // Validate form first
    if (!validateEditForm()) {

        return;
    }



    // NEW: Save pending data to AuthContext
    m_authContext.pending.fullName = editUI->fullNameEdit->text().trimmed();
    m_authContext.pending.email = editUI->emailEdit->text().trimmed();
    QString rawPhone = editUI->phoneEdit->text().trimmed();
    m_authContext.pending.phone = processPhoneNumber(rawPhone);
    m_authContext.pending.password = editUI->newPasswordEdit->text();

    // NEW: Determine flow type based on changes
    QString currentEmail = "";
    if (isFormCreated(FormState::ACCOUNT_INFO) && accountUI && accountUI->emailValue) {
        currentEmail = accountUI->emailValue->text();
    }

    bool hasEmailChange = (m_authContext.pending.email != currentEmail);
    bool hasPasswordChange = !m_authContext.pending.password.isEmpty();

    // Set appropriate flow type
    if (hasEmailChange && hasPasswordChange) {
        m_authContext.currentFlow = AuthContext::EMAIL_CHANGE; // Email change takes priority (needs OTP)
    } else if (hasEmailChange) {
        m_authContext.currentFlow = AuthContext::EMAIL_CHANGE;
    } else if (hasPasswordChange) {
        m_authContext.currentFlow = AuthContext::PASSWORD_CHANGE;
    } else {
        m_authContext.currentFlow = AuthContext::PROFILE_EDIT;
    }



    // Switch to password confirmation form
    switchToForm(FormState::PASSWORD_CONFIRM);
}

void AuthDialog::onEditBackClicked()
{


    switchToForm(FormState::ACCOUNT_INFO);

    // NO CLEARING - let hideEvent() handle it when form is actually hidden

}

void AuthDialog::onEditShowPasswordClicked()
{
    ensureFormCreated(FormState::EDIT_PROFILE);

    m_editPasswordVisible = !m_editPasswordVisible;

    if (m_editPasswordVisible) {
        editUI->newPasswordEdit->setEchoMode(QLineEdit::Normal);
        editUI->showPasswordButton->setText("Ẩn mật khẩu");
    } else {
        editUI->newPasswordEdit->setEchoMode(QLineEdit::Password);
        editUI->showPasswordButton->setText("Hiển thị mật khẩu");
    }
}

void AuthDialog::onEditFieldChanged()
{
    // Check if there are actual changes and enable/disable save button accordingly
    if (!editUI || !editUI->saveButton) return;

    // Get current values
    QString fullName = editUI->fullNameEdit ? editUI->fullNameEdit->text().trimmed() : "";
    QString email = editUI->emailEdit ? editUI->emailEdit->text().trimmed() : "";
    QString rawPhone = editUI->phoneEdit ? editUI->phoneEdit->text().trimmed() : "";
    QString phone = processPhoneNumber(rawPhone);
    QString newPassword = editUI->newPasswordEdit ? editUI->newPasswordEdit->text() : "";

    // Get original values from account form
    QString originalFullName = "";
    QString originalEmail = "";
    QString originalPhone = "";

    if (isFormCreated(FormState::ACCOUNT_INFO) && accountUI) {
        if (accountUI->nameValue) originalFullName = accountUI->nameValue->text();
        if (accountUI->emailValue) originalEmail = accountUI->emailValue->text();
        if (accountUI->phoneValue) originalPhone = accountUI->phoneValue->text();
    }

    // Check if any field has changed
    bool hasChanges = false;
    if (fullName != originalFullName) hasChanges = true;
    if (email != originalEmail) hasChanges = true;
    if (phone != originalPhone) hasChanges = true;
    if (!newPassword.isEmpty()) hasChanges = true;

    // CRITICAL: Check if required fields are filled (password is optional for edit)
    bool fieldsValid = !fullName.isEmpty() && !email.isEmpty() && !phone.isEmpty();
    // Note: newPassword can be empty (user doesn't want to change password)

    // Enable/disable save button based on BOTH changes AND field validation
    bool shouldEnable = hasChanges && fieldsValid;
    editUI->saveButton->setEnabled(shouldEnable);


}

// Password confirm form slots
void AuthDialog::onPasswordConfirmClicked()
{


    ensureFormCreated(FormState::PASSWORD_CONFIRM);

    QString currentPassword = passwordConfirmUI->passwordEdit->text();
    if (currentPassword.isEmpty()) {
        showMessage("Lỗi", "Vui lòng nhập mật khẩu hiện tại!");
        passwordConfirmUI->passwordEdit->setFocus();
        return;
    }

    // Get current email for password verification
    QString currentEmail = "";
    if (isFormCreated(FormState::ACCOUNT_INFO) && accountUI && accountUI->emailValue) {
        currentEmail = accountUI->emailValue->text();
    }

    if (currentEmail.isEmpty()) {
        showMessage("Lỗi", "Không thể xác định email hiện tại!");
        return;
    }



    // Password confirm flow is already indicated by AuthContext.needsPasswordConfirm()
    // No need to set additional flag

    // Disable confirm button during verification
    if (passwordConfirmUI->confirmButton) {
        passwordConfirmUI->confirmButton->setEnabled(false);
        passwordConfirmUI->confirmButton->setText("Đang xác nhận...");
    }

    // Use AuthenticationService to verify password (PHASE 5 - CLEANUP)
    if (m_supabaseClient) {
        m_supabaseClient->authenticationService()->loginWithEmail(currentEmail, currentPassword);
    }
}

void AuthDialog::onPasswordConfirmBackClicked()
{


    switchToForm(FormState::EDIT_PROFILE);

    // NO CLEARING - let hideEvent() handle it when form is actually hidden

}

void AuthDialog::onPasswordConfirmShowPasswordClicked()
{
    ensureFormCreated(FormState::PASSWORD_CONFIRM);

    m_passwordConfirmVisible = !m_passwordConfirmVisible;

    if (m_passwordConfirmVisible) {
        passwordConfirmUI->passwordEdit->setEchoMode(QLineEdit::Normal);
        passwordConfirmUI->showPasswordButton->setText("Ẩn mật khẩu");
    } else {
        passwordConfirmUI->passwordEdit->setEchoMode(QLineEdit::Password);
        passwordConfirmUI->showPasswordButton->setText("Hiển thị mật khẩu");
    }
}

// Google complete form slots
void AuthDialog::onGoogleCompleteClicked()
{
    // Google complete button clicked - Starting Google account completion

    // Ensure form is created before accessing UI elements
    ensureFormCreated(FormState::GOOGLE_COMPLETE_INFO);

    if (!validateGoogleCompleteForm()) {
        // Google complete form validation failed
        return;
    }

    QString fullName = googleCompleteUI->fullNameEdit->text().trimmed();
    QString email = googleCompleteUI->emailEdit->text().trimmed();
    QString password = googleCompleteUI->passwordEdit->text();
    QString phone = googleCompleteUI->phoneEdit->text().trimmed();

    // Google complete data collected

    setButtonLoading(googleCompleteUI->completeButton, true, "Lưu");
    // Google complete button set to loading state

    // Create Google account with supplementary info (PHASE 4 - NEW)
    // Creating Google account with supplementary info
    m_supabaseClient->authenticationService()->createGoogleAccountWithInfo(fullName, email, password, phone);
}

void AuthDialog::onGoogleCompleteBackClicked()
{
    // Google complete back button clicked - returning to login
    switchToForm(FormState::LOGIN);
}

void AuthDialog::onGoogleCompleteShowPasswordClicked()
{
    ensureFormCreated(FormState::GOOGLE_COMPLETE_INFO);

    m_googleCompletePasswordVisible = !m_googleCompletePasswordVisible;

    if (m_googleCompletePasswordVisible) {
        googleCompleteUI->passwordEdit->setEchoMode(QLineEdit::Normal);
        googleCompleteUI->showPasswordButton->setText("Ẩn mật khẩu");
    } else {
        googleCompleteUI->passwordEdit->setEchoMode(QLineEdit::Password);
        googleCompleteUI->showPasswordButton->setText("Hiển thị mật khẩu");
    }
}

// Password confirm flow handlers
void AuthDialog::onPasswordVerificationSuccess(const UserData &userData)
{


    // Update AuthContext verification state
    m_authContext.verification.passwordConfirmed = true;


    // Restore confirm button state
    if (passwordConfirmUI->confirmButton) {
        passwordConfirmUI->confirmButton->setEnabled(true);
        passwordConfirmUI->confirmButton->setText("Xác nhận");
    }

    // CRITICAL: Clear focus from password field before form switching to prevent Qt crash
    if (passwordConfirmUI && passwordConfirmUI->passwordEdit) {
        passwordConfirmUI->passwordEdit->clearFocus();

    }

    // Use AuthContext to determine next step
    if (m_authContext.needsOTP()) {

        proceedWithEmailChange();
    } else {

        applyPendingChanges();
    }

    // NO CLEARING - let hideEvent() handle it when form is actually hidden

}

void AuthDialog::onPasswordVerificationFailed(const QString &errorMessage)
{


    // Restore confirm button state
    if (passwordConfirmUI->confirmButton) {
        passwordConfirmUI->confirmButton->setEnabled(true);
        passwordConfirmUI->confirmButton->setText("Xác nhận");
    }

    // Show error message with same styling as login failed
    // PASSWORD CONFIRM CONTEXT: Can be specific since user is already logged in
    showMessage("Mật khẩu không đúng", "Mật khẩu hiện tại không chính xác. Vui lòng thử lại!");

    // Clear password field immediately for error case (1old pattern - user needs to retry)
    if (passwordConfirmUI && passwordConfirmUI->passwordEdit) {
        passwordConfirmUI->passwordEdit->clear();
        passwordConfirmUI->passwordEdit->setFocus();

    }
}

void AuthDialog::applyPendingChanges()
{


    // Get current user ID from account form or m_userData
    int userId = 0;
    if (isFormCreated(FormState::ACCOUNT_INFO) && accountUI) {
        // Try to get user ID from saved auth token
        UserData currentUserData = m_supabaseClient->loadAuthToken();
        userId = currentUserData.id;
    }

    if (userId <= 0) {

        showMessage("Lỗi", "Không thể xác định thông tin người dùng!");
        return;
    }



    // Call AuthenticationService to update profile using AuthContext data (PHASE 3 - NEW)
    m_supabaseClient->authenticationService()->updateProfile(userId, m_authContext.pending.fullName, m_authContext.pending.email,
                                                            m_authContext.pending.phone, m_authContext.pending.password);
}

void AuthDialog::proceedWithEmailChange()
{


    // Get current user ID
    int userId = 0;
    UserData currentUserData = m_supabaseClient->loadAuthToken();
    userId = currentUserData.id;

    if (userId <= 0) {

        showMessage("Lỗi", "Không thể xác định thông tin người dùng!");
        return;
    }



    // Send OTP to new email address using AuthContext data
    m_supabaseClient->sendEmailChangeOTP(userId, m_authContext.pending.email);
}

// Profile update signal handlers
void AuthDialog::onProfileUpdateSuccessful(const UserData &userData)
{


    // Update m_userData with new data
    m_userData = userData;


    // Ensure account form is created before updating
    ensureFormCreated(FormState::ACCOUNT_INFO);

    // Update account form display with new data
    if (isFormCreated(FormState::ACCOUNT_INFO) && accountUI) {

        if (accountUI->nameValue) {
            accountUI->nameValue->setText(userData.fullName);

        }
        if (accountUI->emailValue) {
            accountUI->emailValue->setText(userData.email);

        }
        if (accountUI->phoneValue) {
            accountUI->phoneValue->setText(userData.phone);

        }

        // Force UI refresh with multiple methods
        if (accountForm) {
            accountForm->update();
            accountForm->repaint();
            QApplication::processEvents();

        }

        // Additional force refresh with TimerManager
        m_timerManager->scheduleUIRefresh([this, userData]() {
            if (isFormCreated(FormState::ACCOUNT_INFO) && accountUI) {

                if (accountUI->nameValue) {
                    accountUI->nameValue->setText(userData.fullName);
                    accountUI->nameValue->repaint();
                }
                if (accountUI->emailValue) {
                    accountUI->emailValue->setText(userData.email);
                    accountUI->emailValue->repaint();
                }
                if (accountUI->phoneValue) {
                    accountUI->phoneValue->setText(userData.phone);
                    accountUI->phoneValue->repaint();
                }

            }
        });
    } else {

    }

    // Clear AuthContext data
    m_authContext.reset();




    // Return to account info FIRST (before any other UI operations)
    switchToForm(FormState::ACCOUNT_INFO);

    // Additional delay to ensure UI is fully updated
    m_timerManager->scheduleVerification([this, userData]() {

        if (isFormCreated(FormState::ACCOUNT_INFO) && accountUI) {

        }
    });

    // No need to emit signal - MainWindow will load fresh data from auth token

    // Show success message
    showMessage("Thành công", "Thông tin tài khoản đã được cập nhật!");
}

void AuthDialog::onProfileUpdateFailed(const QString &errorMessage)
{


    // Return to edit form to allow retry
    switchToForm(FormState::EDIT_PROFILE);

    // Show error message
    showMessage("Cập nhật thất bại", errorMessage);
}

// Email validation signal handlers
void AuthDialog::onEmailExists(const QString &email)
{


    // CORRECTED: When email EXISTS (duplicate) → Show "Email đã tồn tại"
    showMessage("Lỗi", "Email đã tồn tại trong hệ thống!");

    // Focus appropriate field based on current form
    if (m_currentState == FormState::EDIT_PROFILE && editUI && editUI->emailEdit) {
        editUI->emailEdit->setFocus();
        editUI->emailEdit->selectAll();
    } else if (m_currentState == FormState::REGISTER && registerUI && registerUI->emailEdit) {
        registerUI->emailEdit->setFocus();
        registerUI->emailEdit->selectAll();
    }
}

void AuthDialog::onEmailAvailable(const QString &email)
{


    // Email is available, continue with appropriate form validation
    // Determine which form initiated the email check
    if (m_currentState == FormState::EDIT_PROFILE) {
        continueEditFormValidation();
    } else if (m_currentState == FormState::REGISTER) {
        continueRegisterFormValidation();
    } else {

    }
}

void AuthDialog::onEmailCheckFailed(const QString &email, const QString &errorMessage)
{


    // Show error message
    showMessage("Lỗi kiểm tra email", errorMessage);

    if (editUI && editUI->emailEdit) {
        editUI->emailEdit->setFocus();
    }
}

// Email change OTP signal handlers
void AuthDialog::onEmailChangeOTPSent(const UserData &userData)
{


    // Set verify form source for email change using AuthContext
    isVerifyFromRegister = false;
    isVerifyFromForgotPassword = false;
    // isVerifyFromEmailChange = true; // Now using m_authContext.currentFlow == EMAIL_CHANGE

    // Switch to OTP verification form
    switchToForm(FormState::VERIFY_OTP);

    // Update verify form instruction text for email change
    ensureFormCreated(FormState::VERIFY_OTP);
    if (verifyUI && verifyUI->instructionLabel) {
        verifyUI->instructionLabel->setText(QString("Nhập mã xác thực được gửi đến\n%1").arg(userData.email));
    }

    // No notification message for email change OTP (as requested)
}

void AuthDialog::onEmailChangeOTPFailed(const QString &errorMessage)
{


    // Return to edit form to allow retry
    switchToForm(FormState::EDIT_PROFILE);

    // Show error message
    showMessage("Gửi mã xác thực thất bại", errorMessage);
}

// Public methods for external access
void AuthDialog::setUserData(const UserData &userData)
{
    m_userData = userData;

}

void AuthDialog::switchToAccountInfo()
{


    // UNIFIED TRIAL TIME: Keep monitoring active for real-time trial time updates
    // Don't pause monitoring when opening Account Info - we need real-time trial time updates
    // if (m_supabaseClient) {
    //     m_supabaseClient->pauseAllMonitoring();
    // }

    // Pause PostAuthManager timers
    MainWindow *mainWindow = qobject_cast<MainWindow*>(parent());
    if (mainWindow) {
        mainWindow->pausePostAuthManager();
    }

    switchToForm(FormState::ACCOUNT_INFO);

    // Update account info display ONLY if m_userData is valid
    if (accountUI && !m_userData.email.isEmpty()) {

        // Hiển thị thông tin cơ bản (không thay đổi)
        accountUI->nameValue->setText(m_userData.fullName);
        accountUI->emailValue->setText(m_userData.email);
        accountUI->phoneValue->setText(m_userData.phone);

        // CACHE ENHANCEMENT: Load cached data first for immediate display
        UserData cachedData = m_supabaseClient ? m_supabaseClient->getCachedAccountInfo() : m_userData;

        // IMMEDIATE DISPLAY: Show cached status with trial expiry logic
        if (!cachedData.status.isEmpty()) {
            if (cachedData.status == "pro") {
                accountUI->statusValue->setText("PRO");
                QString accentColor = ThemeManager::instance()->getAccentButtonColor().name();
                accountUI->statusValue->setStyleSheet(QString("font-weight: bold; color: %1;").arg(accentColor));
            } else if (cachedData.status == "trial") {
                // TRIAL EXPIRY CHECK: Calculate trial time to determine correct status
                if (!cachedData.trialStartTimestamp.isEmpty() && m_supabaseClient) {
                    qint64 cachedTrialTime = m_supabaseClient->calculateTrialSecondsLeft(cachedData.trialStartTimestamp);
                    if (cachedTrialTime <= 0) {
                        // Trial expired - show "Hết dùng thử"
                        accountUI->statusValue->setText("Hết dùng thử");
                        accountUI->statusValue->setStyleSheet("color: red; font-weight: bold;");
                    } else {
                        // Trial still active - show "Dùng thử"
                        accountUI->statusValue->setText("Dùng thử");
                        accountUI->statusValue->setStyleSheet("color: #0078d4; font-weight: bold;");
                    }
                } else {
                    // Fallback if no trial timestamp
                    accountUI->statusValue->setText("Dùng thử");
                    accountUI->statusValue->setStyleSheet("color: #0078d4; font-weight: bold;");
                }
            } else {
                accountUI->statusValue->setText("Hết dùng thử");
                accountUI->statusValue->setStyleSheet("color: red; font-weight: bold;");
            }
        } else {
            // Fallback to loading state if no cache
            accountUI->statusValue->setText("Đang tải...");
            accountUI->statusValue->setStyleSheet("color: #888; font-style: italic;");
        }

        // IMMEDIATE TRIAL TIME DISPLAY: Show cached trial time with expiry logic
        if (accountUI->trialTimeValue) {
            if (cachedData.status == "pro") {
                // PRO ACCOUNTS: Don't show any trial time (field will be hidden)
                accountUI->trialTimeValue->setText("");
                accountUI->trialTimeValue->setStyleSheet("");
            } else if (cachedData.status == "trial" && !cachedData.trialStartTimestamp.isEmpty() && m_supabaseClient) {
                qint64 cachedTrialTime = m_supabaseClient->calculateTrialSecondsLeft(cachedData.trialStartTimestamp);
                if (cachedTrialTime <= 0) {
                    // Trial expired - show 0 time
                    accountUI->trialTimeValue->setText("0 giây");
                    accountUI->trialTimeValue->setStyleSheet("color: red; font-weight: bold;");
                } else {
                    // Trial active - show remaining time
                    QString timeText = m_supabaseClient->formatSecondsToText(cachedTrialTime);
                    accountUI->trialTimeValue->setText(timeText);
                    accountUI->trialTimeValue->setStyleSheet(""); // Reset style
                }
            } else {
                // Default loading state for non-PRO accounts
                accountUI->trialTimeValue->setText("Đang tải...");
                accountUI->trialTimeValue->setStyleSheet("color: #888; font-style: italic;");
            }
        }

        // TRIAL FIELDS VISIBILITY: Show/hide based on trial status
        if (accountUI->trialTimeLabel && accountUI->trialTimeValue) {
            if (cachedData.status == "trial" && !cachedData.trialStartTimestamp.isEmpty() && m_supabaseClient) {
                qint64 cachedTrialTime = m_supabaseClient->calculateTrialSecondsLeft(cachedData.trialStartTimestamp);
                if (cachedTrialTime <= 0) {
                    // Trial expired - hide trial time fields (consistent with expired state)
                    accountUI->trialTimeLabel->setVisible(false);
                    accountUI->trialTimeValue->setVisible(false);
                } else {
                    // Trial active - show trial time fields
                    accountUI->trialTimeLabel->setVisible(true);
                    accountUI->trialTimeValue->setVisible(true);
                }
            } else {
                // PRO ACCOUNTS: Hide trial time fields completely
                if (cachedData.status == "pro") {
                    accountUI->trialTimeLabel->setVisible(false);
                    accountUI->trialTimeValue->setVisible(false);
                } else {
                    // Default: show fields for loading state (non-PRO accounts)
                    accountUI->trialTimeLabel->setVisible(true);
                    accountUI->trialTimeValue->setVisible(true);
                }
            }
        }

        // UPGRADE BUTTON VISIBILITY: Show/hide based on trial status
        if (accountUI->upgradeButton) {
            if (cachedData.status == "trial" && !cachedData.trialStartTimestamp.isEmpty() && m_supabaseClient) {
                qint64 cachedTrialTime = m_supabaseClient->calculateTrialSecondsLeft(cachedData.trialStartTimestamp);
                if (cachedTrialTime <= 0) {
                    // Trial expired - show upgrade button (user needs to upgrade)
                    accountUI->upgradeButton->setVisible(true);
                } else {
                    // Trial active - show upgrade button
                    accountUI->upgradeButton->setVisible(true);
                }
            } else {
                // PRO ACCOUNTS: Hide upgrade button completely
                if (cachedData.status == "pro") {
                    accountUI->upgradeButton->setVisible(false);
                } else {
                    // Default: show upgrade button (non-PRO accounts)
                    accountUI->upgradeButton->setVisible(true);
                }
            }
        }

        // BACKGROUND QUERY: Lấy data fresh từ database để verify và update cache
        if (m_supabaseClient && cachedData.id > 0) {
            // Trigger database query để lấy status và trial time chính xác (background update)
            m_supabaseClient->updateTrialTimeForUser(cachedData.id, cachedData.trialStartTimestamp);
        }
    } else {

    }
}

void AuthDialog::switchToPaymentForm()
{

    switchToPayment();  // Call private method
}

void AuthDialog::switchToAboutInfo()
{

    switchToForm(FormState::ABOUT);  // Call private method
}

bool AuthDialog::isLoggedIn() const
{
    return !m_userData.email.isEmpty();
}

// NEW: Form management helper method implementation
QStringList AuthDialog::getCreatedFormsList() const
{
    QStringList formNames;
    for (FormState state : m_createdForms) {
        switch (state) {
            case FormState::LOGIN: formNames << "LOGIN"; break;
            case FormState::REGISTER: formNames << "REGISTER"; break;
            case FormState::FORGOT_PASSWORD: formNames << "FORGOT_PASSWORD"; break;
            case FormState::VERIFY_OTP: formNames << "VERIFY_OTP"; break;
            case FormState::RESET_PASSWORD: formNames << "RESET_PASSWORD"; break;
            case FormState::ACCOUNT_INFO: formNames << "ACCOUNT_INFO"; break;
            case FormState::EDIT_PROFILE: formNames << "EDIT_PROFILE"; break;
            case FormState::PASSWORD_CONFIRM: formNames << "PASSWORD_CONFIRM"; break;
            case FormState::GOOGLE_COMPLETE_INFO: formNames << "GOOGLE_COMPLETE_INFO"; break;
            case FormState::PAYMENT: formNames << "PAYMENT"; break;
            case FormState::ABOUT: formNames << "ABOUT"; break;
        }
    }
    return formNames;
}

// ================================
// NEW: CENTRALIZED VALIDATION SYSTEM IMPLEMENTATION (Phase 3)
// ================================

AuthDialog::FormValidator::ValidationResult AuthDialog::FormValidator::validateEmail(const QString& email)
{
    if (email.isEmpty()) {
        return ValidationResult(false, "Email không được để trống!");
    }

    if (email.length() > 50) {
        return ValidationResult(false, "Email không được vượt quá 50 ký tự!");
    }

    // Check email format
    QRegularExpression emailRegex(R"(^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$)");
    if (!emailRegex.match(email).hasMatch()) {
        return ValidationResult(false, "Định dạng email không hợp lệ!");
    }

    // Check allowed domains
    if (!isValidEmailDomain(email)) {
        return ValidationResult(false, "Chỉ chấp nhận email từ Gmail, Hotmail hoặc Outlook!");
    }

    return ValidationResult(true);
}

AuthDialog::FormValidator::ValidationResult AuthDialog::FormValidator::validatePassword(const QString& password)
{
    if (password.isEmpty()) {
        return ValidationResult(false, "Mật khẩu không được để trống!");
    }

    if (password.length() < 4) {
        return ValidationResult(false, "Mật khẩu phải có ít nhất 4 ký tự!");
    }

    return ValidationResult(true);
}

AuthDialog::FormValidator::ValidationResult AuthDialog::FormValidator::validateFullName(const QString& name)
{
    if (name.isEmpty()) {
        return ValidationResult(false, "Họ tên không được để trống!");
    }

    if (name.length() < 5) {
        return ValidationResult(false, "Họ tên phải có ít nhất 5 ký tự!");
    }

    return ValidationResult(true);
}

AuthDialog::FormValidator::ValidationResult AuthDialog::FormValidator::validatePhone(const QString& phone)
{
    if (phone.isEmpty()) {
        return ValidationResult(false, "Số điện thoại không được để trống!");
    }

    QString processedPhone = processPhoneNumber(phone);

    // Check if it's exactly 10 digits after processing
    QRegularExpression phoneRegex(R"(^\d{10}$)");
    if (!phoneRegex.match(processedPhone).hasMatch()) {
        return ValidationResult(false, "Số điện thoại phải có đúng 10 chữ số!");
    }

    return ValidationResult(true);
}

QString AuthDialog::FormValidator::processPhoneNumber(const QString& rawPhone)
{
    QString phone = rawPhone.trimmed();

    // Remove all spaces and special characters
    phone = phone.remove(QRegularExpression(R"([^\d+])"));

    // Handle +84 prefix
    if (phone.startsWith("+84")) {
        phone = phone.mid(3); // Remove +84
        if (!phone.startsWith("0")) {
            phone = "0" + phone; // Add leading 0
        }
    } else if (phone.startsWith("84") && phone.length() > 10) {
        phone = phone.mid(2); // Remove 84
        if (!phone.startsWith("0")) {
            phone = "0" + phone; // Add leading 0
        }
    }

    return phone;
}

bool AuthDialog::FormValidator::isValidEmailDomain(const QString& email)
{
    QString domain = email.split("@").last().toLower();
    QStringList allowedDomains = {"gmail.com", "hotmail.com", "outlook.com"};
    return allowedDomains.contains(domain);
}

AuthDialog::FormValidator::ValidationResult AuthDialog::FormValidator::validateLoginData(const QString& email, const QString& password)
{
    // LOGIN FORM: Minimal validation for security - don't leak system requirements
    if (email.isEmpty()) {
        return ValidationResult(false, "Email không được để trống!");
    }

    if (password.isEmpty()) {
        return ValidationResult(false, "Mật khẩu không được để trống!");
    }

    return ValidationResult(true);
}

AuthDialog::FormValidator::ValidationResult AuthDialog::FormValidator::validateRegisterData(
    const QString& fullName, const QString& email, const QString& password, const QString& phone)
{
    // Validate full name
    ValidationResult nameResult = validateFullName(fullName);
    if (!nameResult.isValid) {
        return nameResult;
    }

    // Validate email
    ValidationResult emailResult = validateEmail(email);
    if (!emailResult.isValid) {
        return emailResult;
    }

    // Validate password
    ValidationResult passwordResult = validatePassword(password);
    if (!passwordResult.isValid) {
        return passwordResult;
    }

    // BỎ: Validate password confirmation (không còn trường confirm password)

    // Validate phone
    ValidationResult phoneResult = validatePhone(phone);
    if (!phoneResult.isValid) {
        return phoneResult;
    }

    return ValidationResult(true);
}

AuthDialog::FormValidator::ValidationResult AuthDialog::FormValidator::validateEditData(
    const QString& fullName, const QString& email, const QString& phone, const QString& newPassword)
{
    // Validate full name
    ValidationResult nameResult = validateFullName(fullName);
    if (!nameResult.isValid) {
        return nameResult;
    }

    // Validate email
    ValidationResult emailResult = validateEmail(email);
    if (!emailResult.isValid) {
        return emailResult;
    }

    // Validate phone
    ValidationResult phoneResult = validatePhone(phone);
    if (!phoneResult.isValid) {
        return phoneResult;
    }

    // Validate new password (if provided)
    if (!newPassword.isEmpty()) {
        ValidationResult passwordResult = validatePassword(newPassword);
        if (!passwordResult.isValid) {
            return passwordResult;
        }
    }

    return ValidationResult(true);
}

// ================================
// NEW: CENTRALIZED TIMER MANAGEMENT IMPLEMENTATION (Phase 4)
// ================================

TimerManager::TimerManager(QObject* parent) : m_parent(parent)
{

}

TimerManager::~TimerManager()
{
    cancelAll();

}

void TimerManager::scheduleOperation(TimerType type, std::function<void()> operation, int delayMs)
{
    // Cancel existing timer of same type
    cancelOperation(type);

    // Create new timer
    QTimer* timer = new QTimer(m_parent);
    timer->setSingleShot(true);

    // Connect operation
    QObject::connect(timer, &QTimer::timeout, [operation, timer, this, type]() {
        operation();

        // Clean up timer
        m_timers.remove(type);
        timer->deleteLater();


    });

    // Store timer
    m_timers[type] = timer;

    // Start timer
    timer->start(delayMs);


}

void TimerManager::cancelOperation(TimerType type)
{
    if (m_timers.contains(type)) {
        QTimer* timer = m_timers.take(type);
        timer->stop();
        timer->deleteLater();

    }
}

void TimerManager::cancelAll()
{
    for (auto it = m_timers.begin(); it != m_timers.end(); ++it) {
        it.value()->stop();
        it.value()->deleteLater();
    }
    m_timers.clear();

}

// ================================
// NEW: CENTRALIZED ERROR HANDLING IMPLEMENTATION (Phase 4)
// ================================

void ErrorHandler::showError(ErrorType type, const QString& message, QWidget* parent)
{
    QString title = getErrorTitle(type);
    QString formattedMessage = formatErrorMessage(type, message);
    QMessageBox::Icon icon = getErrorIcon(type);

    QMessageBox msgBox(parent);
    msgBox.setWindowTitle(title);
    msgBox.setText(formattedMessage);
    msgBox.setIcon(icon);
    msgBox.setStandardButtons(QMessageBox::Ok);
    msgBox.exec();


}

void ErrorHandler::showFieldError(const QString& message, QWidget* field, QWidget* parent)
{
    showError(VALIDATION, message, parent);

    // Focus the problematic field
    if (field) {
        field->setFocus();

    }
}

QString ErrorHandler::getLocalizedMessage(const QString& errorCode)
{
    // Map common error codes to Vietnamese messages
    static QHash<QString, QString> errorMap = {
        {"invalid_email", "Email không hợp lệ!"},
        {"invalid_password", "Mật khẩu không hợp lệ!"},
        {"invalid_phone", "Số điện thoại không hợp lệ!"},
        {"network_error", "Lỗi kết nối mạng!"},
        {"auth_failed", "Xác thực thất bại!"},
        {"server_error", "Lỗi máy chủ!"}
    };

    return errorMap.value(errorCode, errorCode);
}

QString ErrorHandler::formatErrorMessage(ErrorType type, const QString& message)
{
    switch (type) {
        case VALIDATION:
            return message;
        case NETWORK:
            return QString("Lỗi kết nối: %1").arg(message);
        case AUTH:
            return QString("Lỗi xác thực: %1").arg(message);
        case SYSTEM:
            return QString("Lỗi hệ thống: %1").arg(message);
        default:
            return message;
    }
}

QString ErrorHandler::getErrorTitle(ErrorType type)
{
    switch (type) {
        case VALIDATION: return "Lỗi nhập liệu";
        case NETWORK: return "Lỗi kết nối";
        case AUTH: return "Lỗi xác thực";
        case SYSTEM: return "Lỗi hệ thống";
        default: return "Lỗi";
    }
}

QMessageBox::Icon ErrorHandler::getErrorIcon(ErrorType type)
{
    switch (type) {
        case VALIDATION: return QMessageBox::Warning;
        case NETWORK: return QMessageBox::Critical;
        case AUTH: return QMessageBox::Warning;
        case SYSTEM: return QMessageBox::Critical;
        default: return QMessageBox::Information;
    }
}

// ================================
// NEW: CENTRALIZED RESOURCE MANAGEMENT IMPLEMENTATION (Phase 5)
// ================================

ResourceManager::~ResourceManager()
{
    cleanup();

}

void ResourceManager::cleanup()
{
    cleanupUI();
    cleanupWidgets();

}

void ResourceManager::cleanupUI()
{
    for (auto it = m_uiResources.begin(); it != m_uiResources.end(); ++it) {
        if (it.value()) {

            delete it.value();
        }
    }
    m_uiResources.clear();

}

void ResourceManager::cleanupWidgets()
{
    for (auto it = m_widgetResources.begin(); it != m_widgetResources.end(); ++it) {
        if (it.value()) {

            delete it.value();
        }
    }
    m_widgetResources.clear();

}

QStringList ResourceManager::getResourceNames() const
{
    QStringList names;
    names << m_uiResources.keys();
    names << m_widgetResources.keys();
    return names;
}
void AuthDialog::setupOtpInputs()
{


    // Step 1 + 2: Auto-advance + Backspace handling
    if (!verifyUI) {

        return;
    }

    // Additional safety checks
    if (!verifyUI->otpInput1 || !verifyUI->otpInput2 ||
        !verifyUI->otpInput3 || !verifyUI->otpInput4) {

        return;
    }

    try {
        // Setup each input with enhanced auto-submit
        if (verifyUI->otpInput1) {
            verifyUI->otpInput1->setMaxLength(1);
            verifyUI->otpInput1->setAlignment(Qt::AlignCenter);
            // No validator - handle digits in eventFilter like 1old
            verifyUI->otpInput1->installEventFilter(this);
            connect(verifyUI->otpInput1, &QLineEdit::textChanged, this, [this](const QString &text) {
                if (!text.isEmpty() && verifyUI->otpInput2) {
                    // Use QTimer::singleShot(0) to avoid focus conflict
                    QTimer::singleShot(0, this, [this]() {
                        if (verifyUI && verifyUI->otpInput2) {
                            verifyUI->otpInput2->setFocus();
                        }
                    });
                }
                // Don't check auto-submit here - only at last input
            });
            // Select all on focus
            connect(verifyUI->otpInput1, &QLineEdit::selectionChanged, this, [this]() {
                if (verifyUI->otpInput1->hasFocus()) {
                    verifyUI->otpInput1->selectAll();
                }
            });
        }

        if (verifyUI->otpInput2) {
            verifyUI->otpInput2->setMaxLength(1);
            verifyUI->otpInput2->setAlignment(Qt::AlignCenter);
            // No validator - handle digits in eventFilter like 1old
            verifyUI->otpInput2->installEventFilter(this);
            connect(verifyUI->otpInput2, &QLineEdit::textChanged, this, [this](const QString &text) {
                if (!text.isEmpty() && verifyUI->otpInput3) {
                    // Use QTimer::singleShot(0) to avoid focus conflict
                    QTimer::singleShot(0, this, [this]() {
                        if (verifyUI && verifyUI->otpInput3) {
                            verifyUI->otpInput3->setFocus();
                        }
                    });
                }
                // Don't check auto-submit here - only at last input
            });
            // Select all on focus
            connect(verifyUI->otpInput2, &QLineEdit::selectionChanged, this, [this]() {
                if (verifyUI->otpInput2->hasFocus()) {
                    verifyUI->otpInput2->selectAll();
                }
            });
        }

        if (verifyUI->otpInput3) {
            verifyUI->otpInput3->setMaxLength(1);
            verifyUI->otpInput3->setAlignment(Qt::AlignCenter);
            // No validator - handle digits in eventFilter like 1old
            verifyUI->otpInput3->installEventFilter(this);
            connect(verifyUI->otpInput3, &QLineEdit::textChanged, this, [this](const QString &text) {
                if (!text.isEmpty() && verifyUI->otpInput4) {
                    // Use QTimer::singleShot(0) to avoid focus conflict
                    QTimer::singleShot(0, this, [this]() {
                        if (verifyUI && verifyUI->otpInput4) {
                            verifyUI->otpInput4->setFocus();
                        }
                    });
                }
                // Don't check auto-submit here - only at last input
            });
            // Select all on focus
            connect(verifyUI->otpInput3, &QLineEdit::selectionChanged, this, [this]() {
                if (verifyUI->otpInput3->hasFocus()) {
                    verifyUI->otpInput3->selectAll();
                }
            });
        }

        if (verifyUI->otpInput4) {
            verifyUI->otpInput4->setMaxLength(1);
            verifyUI->otpInput4->setAlignment(Qt::AlignCenter);
            // No validator - handle digits in eventFilter like 1old
            verifyUI->otpInput4->installEventFilter(this);
            connect(verifyUI->otpInput4, &QLineEdit::textChanged, this, [this](const QString &text) {
                // Last input - check auto-submit when filled
                if (!text.isEmpty()) {
                    checkAndAutoSubmit(); // Check after every input
                }
            });
            // Select all on focus
            connect(verifyUI->otpInput4, &QLineEdit::selectionChanged, this, [this]() {
                if (verifyUI->otpInput4->hasFocus()) {
                    verifyUI->otpInput4->selectAll();
                }
            });
        }



    } catch (const std::exception& e) {

    } catch (...) {

    }
}
void AuthDialog::handleOtpTextChanged(const QString &text, int index)
{
    // Simplified - no complex logic that can crash

}

// Step 3: Auto-submit methods like 1old
bool AuthDialog::checkAllOtpFilled()
{
    // Check if all 4 OTP inputs are filled like 1old
    if (!verifyUI) return false;

    QString otp1 = verifyUI->otpInput1 ? verifyUI->otpInput1->text() : "";
    QString otp2 = verifyUI->otpInput2 ? verifyUI->otpInput2->text() : "";
    QString otp3 = verifyUI->otpInput3 ? verifyUI->otpInput3->text() : "";
    QString otp4 = verifyUI->otpInput4 ? verifyUI->otpInput4->text() : "";

    QString fullOtp = otp1 + otp2 + otp3 + otp4;
    bool isComplete = fullOtp.length() == 4 && fullOtp.contains(QRegularExpression("^[0-9]{4}$"));


    return isComplete;
}

QString AuthDialog::getFullOtpCode()
{
    // Get complete OTP code like 1old
    if (!verifyUI) return "";

    QString otp1 = verifyUI->otpInput1 ? verifyUI->otpInput1->text() : "";
    QString otp2 = verifyUI->otpInput2 ? verifyUI->otpInput2->text() : "";
    QString otp3 = verifyUI->otpInput3 ? verifyUI->otpInput3->text() : "";
    QString otp4 = verifyUI->otpInput4 ? verifyUI->otpInput4->text() : "";

    return otp1 + otp2 + otp3 + otp4;
}

void AuthDialog::checkAndAutoSubmit()
{
    // Step 5: Enhanced auto-submit with focus clearing to prevent crash
    if (checkAllOtpFilled() && !isVerifying) {

        isVerifying = true; // Set flag immediately to prevent multiple calls

        // CRITICAL: Clear focus from OTP inputs BEFORE verification to prevent crash
        if (verifyUI) {
            if (verifyUI->otpInput1 && verifyUI->otpInput1->hasFocus()) {
                verifyUI->otpInput1->clearFocus();

            }
            if (verifyUI->otpInput2 && verifyUI->otpInput2->hasFocus()) {
                verifyUI->otpInput2->clearFocus();

            }
            if (verifyUI->otpInput3 && verifyUI->otpInput3->hasFocus()) {
                verifyUI->otpInput3->clearFocus();

            }
            if (verifyUI->otpInput4 && verifyUI->otpInput4->hasFocus()) {
                verifyUI->otpInput4->clearFocus();

            }
        }

        // Auto-submit with delay
        QTimer::singleShot(200, this, [this]() {
            if (this && isVerifying && checkAllOtpFilled()) {
                onVerifyCompleted();
            } else {
                isVerifying = false;
            }
        });
    } else {

    }
}

void AuthDialog::clearOtpFields()
{


    // Enhanced safety checks to prevent segmentation fault
    if (!verifyUI || !verifyForm || !isFormCreated(FormState::VERIFY_OTP)) {

        return;
    }

    // Additional null pointer checks for each input
    if (!verifyUI->otpInput1 || !verifyUI->otpInput2 || !verifyUI->otpInput3 || !verifyUI->otpInput4) {

        return;
    }

    // Additional safety: Check if we can safely access the widgets
    try {
        // Try to access a property to verify widgets are still valid
        verifyUI->otpInput1->objectName();
        verifyUI->otpInput2->objectName();
        verifyUI->otpInput3->objectName();
        verifyUI->otpInput4->objectName();
    } catch (...) {

        return;
    }



    // ======================== FIX FOCUS CONFLICT ========================
    // CRITICAL: Clear focus from ALL inputs BEFORE clearing text
    // This prevents Qt crash when clearing focused widget
    QList<QLineEdit*> inputs = {
        verifyUI->otpInput1,
        verifyUI->otpInput2,
        verifyUI->otpInput3,
        verifyUI->otpInput4
    };

    // Step 1: Clear focus from all inputs first

    for (QLineEdit* input : inputs) {
        if (input) {
            input->clearFocus();
        }
    }

    // Step 2: Clear text from all inputs (now safe)

    for (QLineEdit* input : inputs) {
        if (input) {

            input->clear();
        }
    }

    // Set focus back to first input
    QTimer::singleShot(0, this, [this]() {
        if (verifyUI && verifyUI->otpInput1) {
            verifyUI->otpInput1->setFocus();
        }
    });
    // ================================================================


}

void AuthDialog::clearAllFormFields()
{
    // Clear all form fields silently

    try {
        // ===== LOGIN FORM =====
        if (isFormCreated(FormState::LOGIN) && loginUI) {
            if (loginUI->emailEdit) loginUI->emailEdit->clear();
            if (loginUI->passwordEdit) loginUI->passwordEdit->clear();

        }

        // ===== REGISTER FORM =====
        // SKIP: Register form manages its own data - only clear on dialog close
        // Register form data persists during session navigation (register → OTP → back)
        if (isFormCreated(FormState::REGISTER) && registerUI) {
            // No clearing - let register form keep data for session navigation
        }

        // ===== FORGOT FORM =====
        if (isFormCreated(FormState::FORGOT_PASSWORD) && forgotUI) {
            if (forgotUI->emailEdit) forgotUI->emailEdit->clear();

        }

        // ===== VERIFY FORM (OTP) =====
        // CRITICAL: Clear focus BEFORE clearing fields to prevent Qt focus crash
        if (isFormCreated(FormState::VERIFY_OTP) && verifyUI && !isVerifying) {
            // Step 1: Clear focus from all OTP inputs to prevent focus conflict
            if (verifyUI->otpInput1 && verifyUI->otpInput1->hasFocus()) {
                verifyUI->otpInput1->clearFocus();

            }
            if (verifyUI->otpInput2 && verifyUI->otpInput2->hasFocus()) {
                verifyUI->otpInput2->clearFocus();

            }
            if (verifyUI->otpInput3 && verifyUI->otpInput3->hasFocus()) {
                verifyUI->otpInput3->clearFocus();

            }
            if (verifyUI->otpInput4 && verifyUI->otpInput4->hasFocus()) {
                verifyUI->otpInput4->clearFocus();

            }

            // Step 2: Now safe to clear the fields
            if (verifyUI->otpInput1) verifyUI->otpInput1->clear();
            if (verifyUI->otpInput2) verifyUI->otpInput2->clear();
            if (verifyUI->otpInput3) verifyUI->otpInput3->clear();
            if (verifyUI->otpInput4) verifyUI->otpInput4->clear();

        } else if (isVerifying) {

        }

        // ===== RESET FORM =====
        if (isFormCreated(FormState::RESET_PASSWORD) && resetUI) {
            if (resetUI->passwordEdit) resetUI->passwordEdit->clear();

        }

        // ===== EDIT FORM =====
        // SPECIAL: Edit form fields are NOT cleared here to preserve user data for editing
        // Only password field is cleared for security, data fields are prefilled by prefillEditFormData()
        if (isFormCreated(FormState::EDIT_PROFILE) && editUI) {
            if (editUI->newPasswordEdit) editUI->newPasswordEdit->clear();

        }

        // ===== PASSWORD CONFIRM FORM =====
        if (isFormCreated(FormState::PASSWORD_CONFIRM) && passwordConfirmUI) {
            if (passwordConfirmUI->passwordEdit) passwordConfirmUI->passwordEdit->clear();

        }

        // ===== GOOGLE COMPLETE FORM =====
        if (isFormCreated(FormState::GOOGLE_COMPLETE_INFO) && googleCompleteUI) {
            if (googleCompleteUI->fullNameEdit) googleCompleteUI->fullNameEdit->clear();
            // Note: emailEdit is readonly from Google, but clear anyway for security
            if (googleCompleteUI->emailEdit) googleCompleteUI->emailEdit->clear();
            if (googleCompleteUI->phoneEdit) googleCompleteUI->phoneEdit->clear();
            if (googleCompleteUI->passwordEdit) googleCompleteUI->passwordEdit->clear();

        }

        // All form fields cleared

    } catch (const std::exception& e) {

    } catch (...) {

    }
}

void AuthDialog::resetAllFormStates()
{
    // Reset all form states silently

    // CRITICAL: Don't reset states if currently verifying OTP to prevent crash
    if (isVerifying) {

        return;
    }

    try {
        // ===== LOGIN FORM STATES =====
        if (isFormCreated(FormState::LOGIN) && loginUI) {
            if (loginUI->loginButton) loginUI->loginButton->setEnabled(false);
            // Reset password visibility
            m_loginPasswordVisible = false;
            if (loginUI->passwordEdit) loginUI->passwordEdit->setEchoMode(QLineEdit::Password);
            if (loginUI->showPasswordButton) loginUI->showPasswordButton->setText("Hiển thị mật khẩu");

        }

        // ===== REGISTER FORM STATES =====
        if (isFormCreated(FormState::REGISTER) && registerUI) {
            if (registerUI->registerButton) registerUI->registerButton->setEnabled(false);
            // Reset password visibility
            m_registerPasswordVisible = false;
            if (registerUI->passwordEdit) registerUI->passwordEdit->setEchoMode(QLineEdit::Password);
            if (registerUI->showPasswordButton) registerUI->showPasswordButton->setText("Hiển thị mật khẩu");

        }

        // ===== FORGOT FORM STATES =====
        if (isFormCreated(FormState::FORGOT_PASSWORD) && forgotUI) {
            if (forgotUI->sendButton) {
                forgotUI->sendButton->setEnabled(false); // Will be enabled by validation
                forgotUI->sendButton->setText("Gửi mã xác thực"); // Reset button text
            }

        }

        // ===== RESET FORM STATES =====
        if (isFormCreated(FormState::RESET_PASSWORD) && resetUI) {
            if (resetUI->resetButton) resetUI->resetButton->setEnabled(false);

        }

        // ===== EDIT FORM STATES =====
        if (isFormCreated(FormState::EDIT_PROFILE) && editUI) {
            if (editUI->saveButton) editUI->saveButton->setEnabled(false);
            if (editUI->newPasswordEdit) editUI->newPasswordEdit->setEchoMode(QLineEdit::Password);
            if (editUI->showPasswordButton) editUI->showPasswordButton->setText("Hiển thị mật khẩu");

        }

        // ===== PASSWORD CONFIRM FORM STATES =====
        if (isFormCreated(FormState::PASSWORD_CONFIRM) && passwordConfirmUI) {
            if (passwordConfirmUI->confirmButton) passwordConfirmUI->confirmButton->setEnabled(false);
            if (passwordConfirmUI->passwordEdit) passwordConfirmUI->passwordEdit->setEchoMode(QLineEdit::Password);
            if (passwordConfirmUI->showPasswordButton) passwordConfirmUI->showPasswordButton->setText("Hiển thị mật khẩu");

        }

        // ===== GOOGLE COMPLETE FORM STATES =====
        if (isFormCreated(FormState::GOOGLE_COMPLETE_INFO) && googleCompleteUI) {
            if (googleCompleteUI->completeButton) googleCompleteUI->completeButton->setEnabled(false);
            if (googleCompleteUI->passwordEdit) googleCompleteUI->passwordEdit->setEchoMode(QLineEdit::Password);
            if (googleCompleteUI->showPasswordButton) googleCompleteUI->showPasswordButton->setText("Hiển thị mật khẩu");

        }

        // All form states reset

    } catch (const std::exception& e) {

    } catch (...) {

    }
}

void AuthDialog::resetAllUIStates()
{


    // CRITICAL: Don't reset UI states if currently verifying OTP to prevent crash
    if (isVerifying) {

        return;
    }

    try {
        // Reset resend timer and countdown
        if (m_resendTimer) {
            m_resendTimer->stop();
            m_resendCountdown = 0;
        }

        // Reset user data
        m_userData = UserData();

        // Reset auth context
        m_authContext.reset();

        // Reset Google OAuth data
        m_googleUserEmail.clear();
        m_googleUserName.clear();



    } catch (const std::exception& e) {

    } catch (...) {

    }
}

void AuthDialog::triggerFormValidation(FormState state)
{


    try {
        switch (state) {
            case FormState::LOGIN:
                if (isFormCreated(FormState::LOGIN) && loginUI) {
                    // Trigger login validation by simulating textChanged
                    if (loginUI->emailEdit) {
                        emit loginUI->emailEdit->textChanged(loginUI->emailEdit->text());
                    }

                }
                break;

            case FormState::REGISTER:
                if (isFormCreated(FormState::REGISTER) && registerUI) {
                    // Trigger register validation
                    if (registerUI->emailEdit) {
                        emit registerUI->emailEdit->textChanged(registerUI->emailEdit->text());
                    }

                }
                break;

            case FormState::FORGOT_PASSWORD:
                if (isFormCreated(FormState::FORGOT_PASSWORD) && forgotUI) {
                    // CRITICAL: Trigger forgot validation to set correct button state
                    if (forgotUI->emailEdit) {
                        emit forgotUI->emailEdit->textChanged(forgotUI->emailEdit->text());
                    }

                }
                break;

            case FormState::RESET_PASSWORD:
                if (isFormCreated(FormState::RESET_PASSWORD) && resetUI) {
                    // CRITICAL: Trigger reset validation to set correct button state
                    if (resetUI->passwordEdit) {
                        emit resetUI->passwordEdit->textChanged(resetUI->passwordEdit->text());
                    }

                }
                break;

            case FormState::EDIT_PROFILE:
                if (isFormCreated(FormState::EDIT_PROFILE) && editUI) {
                    // Trigger edit validation
                    if (editUI->fullNameEdit) {
                        emit editUI->fullNameEdit->textChanged(editUI->fullNameEdit->text());
                    }

                }
                break;

            case FormState::PASSWORD_CONFIRM:
                if (isFormCreated(FormState::PASSWORD_CONFIRM) && passwordConfirmUI) {
                    // CRITICAL: Trigger password confirm validation to set correct button state
                    if (passwordConfirmUI->passwordEdit) {
                        emit passwordConfirmUI->passwordEdit->textChanged(passwordConfirmUI->passwordEdit->text());
                    }

                }
                break;

            case FormState::GOOGLE_COMPLETE_INFO:
                if (isFormCreated(FormState::GOOGLE_COMPLETE_INFO) && googleCompleteUI) {
                    // CRITICAL: Trigger Google complete validation to set correct button state
                    if (googleCompleteUI->phoneEdit) {
                        emit googleCompleteUI->phoneEdit->textChanged(googleCompleteUI->phoneEdit->text());
                    }

                }
                break;

            default:

                break;
        }

    } catch (const std::exception& e) {

    } catch (...) {

    }
}

void AuthDialog::prefillEditFormData()
{


    // Only prefill if edit form exists
    if (!isFormCreated(FormState::EDIT_PROFILE) || !editUI) {

        return;
    }

    try {
        // Get current user data from account form UI (most reliable source)
        QString currentFullName = "";
        QString currentEmail = "";
        QString currentPhone = "";

        if (isFormCreated(FormState::ACCOUNT_INFO) && accountUI) {
            if (accountUI->nameValue) {
                currentFullName = accountUI->nameValue->text();
            }
            if (accountUI->emailValue) {
                currentEmail = accountUI->emailValue->text();
            }
            if (accountUI->phoneValue) {
                currentPhone = accountUI->phoneValue->text();
            }
        }



        // Pre-fill the edit form fields (password fields always left empty for security)
        if (editUI->fullNameEdit) {
            editUI->fullNameEdit->setText(currentFullName);

        }
        if (editUI->emailEdit) {
            editUI->emailEdit->setText(currentEmail);

        }
        if (editUI->phoneEdit) {
            editUI->phoneEdit->setText(currentPhone);

        }
        // Password fields always left empty for security
        if (editUI->newPasswordEdit) {
            editUI->newPasswordEdit->clear();

        }



    } catch (const std::exception& e) {

    } catch (...) {

    }
}

// Simplified OTP methods - no complex logic
void AuthDialog::autoVerifyOtp() { }

void AuthDialog::clearOtpInputs()
{

    // Redirect to new comprehensive method
    clearAllFormFields();
}

void AuthDialog::focusFirstOtpInput()
{

    // Use QTimer::singleShot(0) to avoid focus conflict
    QTimer::singleShot(0, this, [this]() {
        if (verifyUI && verifyUI->otpInput1) {
            verifyUI->otpInput1->setFocus();
        }
    });
}
bool AuthDialog::isOtpComplete() { return false; }
QString AuthDialog::getOtpCode() { return ""; }
void AuthDialog::showOtpError(const QString &message)
{
    // Removed - using showMessage for consistency
    Q_UNUSED(message);
}
void AuthDialog::handleOtpPaste()
{
    // Step 4: Paste support like 1old
    QClipboard *clipboard = QApplication::clipboard();
    QString clipboardText = clipboard->text();



    // Filter only digits like 1old
    QString digits;
    for (QChar c : clipboardText) {
        if (c.isDigit()) {
            digits += c;
        }
    }



    // If no digits, do nothing
    if (digits.isEmpty()) {

        return;
    }

    // Limit to 4 digits like 1old
    digits = digits.left(4);

    // Fill inputs starting from first input like 1old
    QList<QLineEdit*> inputs = {
        verifyUI->otpInput1,
        verifyUI->otpInput2,
        verifyUI->otpInput3,
        verifyUI->otpInput4
    };

    // Clear all inputs first
    for (QLineEdit* input : inputs) {
        if (input) {
            input->clear();
        }
    }

    // Fill with digits
    for (int i = 0; i < digits.length() && i < inputs.size(); ++i) {
        if (inputs[i]) {
            inputs[i]->setText(QString(digits[i]));
        }
    }

    // Focus on last filled input like 1old
    int lastIndex = qMin(digits.length() - 1, inputs.size() - 1);
    if (lastIndex >= 0 && inputs[lastIndex]) {
        inputs[lastIndex]->setFocus();

    }


}

void AuthDialog::handleOtpPaste(const QString &text, int startIndex) { }
void AuthDialog::updateResendCountdown() { }
void AuthDialog::startResendCountdown()
{
    // Start countdown like 1old (5 seconds only after resend)
    m_resendCountdown = 5;
    if (verifyUI && verifyUI->resendButton) {
        verifyUI->resendButton->setText("Gửi lại mã");
        verifyUI->resendButton->setEnabled(false);
        m_resendTimer->start(1000); // Update every 1 second

    }
}

void AuthDialog::updateResendButton()
{
    if (m_resendCountdown > 0) {
        // Keep button disabled but don't show countdown on button text
        verifyUI->resendButton->setText("Gửi lại mã");
        verifyUI->resendButton->setEnabled(false);
        m_resendCountdown--;
    } else {
        verifyUI->resendButton->setText("Gửi lại mã");
        verifyUI->resendButton->setEnabled(true);
        m_resendTimer->stop();
    }
}
void AuthDialog::applyFormStyling()
{


    // Get theme colors from ThemeManager to match main window
    ThemeManager* themeManager = ThemeManager::instance();
    QString bgColor = themeManager->isDarkMode() ? "#1e1e1e" : "#e8e8e8";
    QString textColor = themeManager->isDarkMode() ? "#ffffff" : "#333333";
    QString borderColor = themeManager->isDarkMode() ? "#555555" : "#cccccc";
    QString inputBgColor = themeManager->isDarkMode() ? "#2d2d2d" : "#ffffff";

    // Apply dialog background to match main window
    QString dialogStyle = QString(R"(
        QDialog {
            background-color: %1;
        }
        QGroupBox {
            background-color: %1;
            color: %2;
            border: 1px solid %3;
            border-radius: 5px;
            margin-top: 10px;
            padding-top: 10px;
        }
        QGroupBox::title {
            color: %2;
            subcontrol-origin: margin;
            left: 10px;
            padding: 0 5px 0 5px;
        }
        QLineEdit {
            background-color: %4;
            color: %2;
            border: 1px solid %3;
            border-radius: 4px;
            padding: 8px;
        }
        QLineEdit:focus {
            border: 2px solid %5;  /* Primary color for focus - will be replaced */
            outline: none;
        }
        /* Hide all focus indicators for clean UI */
        QLineEdit:focus, QPushButton:focus, QWidget:focus {
            outline: none !important;
            border-style: solid !important;
        }
        /* OTP inputs styling */
        QLineEdit[objectName^="otpInput"] {
            font-weight: 900;
            font-size: 14px;
            text-align: center;
        }
        QPushButton {
            background-color: %6;  /* Primary color for buttons - will be replaced */
            color: white;
            border: none;
            border-radius: 4px;
            font-weight: bold;
        }
        QPushButton:hover {
            background-color: #3a56e4;
        }
        QPushButton:pressed {
            background-color: #1e40af;
        }
        QPushButton[flat="true"] {
            background-color: transparent;
            color: %2;
            border: none;
            text-decoration: none;
            padding: 0;
            font-weight: normal;
        }
        QPushButton[flat="true"]:hover {
            text-decoration: underline;
            color: %2;
        }
        QLabel {
            color: %2;
        }
    )").arg(bgColor, textColor, borderColor, inputBgColor,
             themeManager->getPrimaryButtonColor().name(),  // %5 - focus border color
             themeManager->getPrimaryButtonColor().name()); // %6 - button background color

    this->setStyleSheet(dialogStyle);

    // Form styling applied - synchronized with theme
}
bool AuthDialog::validateLoginForm()
{
    // Starting minimal login form validation for security

    // Ensure login form is created
    ensureFormCreated(FormState::LOGIN);

    QString email = loginUI->emailEdit->text().trimmed();
    QString password = loginUI->passwordEdit->text();

    // REMOVED: "Không được để trống" messages - button enable/disable handles this
    // Real-time validation through button states provides better UX and security
    // Don't show validation messages that could leak system requirements


    return true;
}

bool AuthDialog::validateRegisterForm()
{
    // Starting register form validation using FormValidator

    // Ensure register form is created
    ensureFormCreated(FormState::REGISTER);

    QString fullName = registerUI->fullNameEdit->text().trimmed();
    QString email = registerUI->emailEdit->text().trimmed();
    QString password = registerUI->passwordEdit->text();
    // BỎ: confirmPassword - không còn trường confirm password
    QString rawPhone = registerUI->phoneEdit->text().trimmed();

    // Process phone number using FormValidator
    QString phone = FormValidator::processPhoneNumber(rawPhone);

    // Update phone field with processed value
    if (phone != rawPhone) {
        registerUI->phoneEdit->setText(phone);
    }

    // REMOVED: "Vui lòng điền đầy đủ thông tin" message - button enable/disable handles this
    // Real-time validation through button states provides better UX than popup messages

    // Use centralized validator (bỏ confirmPassword parameter)
    FormValidator::ValidationResult result = FormValidator::validateRegisterData(
        fullName, email, password, phone);

    if (!result.isValid) {


        // Use ErrorHandler for consistent error display with smart field focusing
        QWidget* focusField = nullptr;
        if (result.errorMessage.contains("tên")) {
            focusField = registerUI->fullNameEdit;
        } else if (result.errorMessage.contains("Email")) {
            focusField = registerUI->emailEdit;
        } else if (result.errorMessage.contains("Mật khẩu")) {
            // BỎ: confirm password check - chỉ còn 1 trường password
            focusField = registerUI->passwordEdit;
        } else if (result.errorMessage.contains("điện thoại")) {
            focusField = registerUI->phoneEdit;
        }

        if (focusField) {
            ErrorHandler::showFieldError(result.errorMessage, focusField, this);
        } else {
            ErrorHandler::showError(ErrorHandler::VALIDATION, result.errorMessage, this);
        }

        // Validation failed
        return false;
    }

    // CRITICAL: Check if email already exists in system (duplicate check for register)


    // For register, we don't exclude any user (excludeUserId = -1)
    m_supabaseClient->checkEmailExists(email, -1);

    // Return false to prevent form submission until email check completes
    // The email check result will be handled by signal handlers

    return false;
}

bool AuthDialog::validateEditForm()
{


    // Ensure edit form is created
    ensureFormCreated(FormState::EDIT_PROFILE);

    QString fullName = editUI->fullNameEdit->text().trimmed();
    QString email = editUI->emailEdit->text().trimmed();
    QString newPassword = editUI->newPasswordEdit->text();
    QString rawPhone = editUI->phoneEdit->text().trimmed();

    // Process phone number (remove spaces, convert +84)
    QString phone = processPhoneNumber(rawPhone);

    // Update phone field with processed value
    if (phone != rawPhone) {
        editUI->phoneEdit->setText(phone);
    }

    // Get current data from account form to compare changes
    QString originalFullName = "";
    QString originalEmail = "";
    QString originalPhone = "";

    if (isFormCreated(FormState::ACCOUNT_INFO) && accountUI) {
        if (accountUI->nameValue) {
            originalFullName = accountUI->nameValue->text();
        }
        if (accountUI->emailValue) {
            originalEmail = accountUI->emailValue->text();
        }
        if (accountUI->phoneValue) {
            originalPhone = accountUI->phoneValue->text();
        }
    }

    // Check if any field has changed compared to account form data
    bool hasChanges = false;
    if (fullName != originalFullName) hasChanges = true;
    if (email != originalEmail) hasChanges = true;
    if (phone != originalPhone) hasChanges = true;
    if (!newPassword.isEmpty()) hasChanges = true;








    if (!hasChanges) {
        // Disable save button when no changes (no message needed)
        if (editUI->saveButton) {
            editUI->saveButton->setEnabled(false);
        }
        return false;
    }

    // Enable save button when there are changes
    if (editUI->saveButton) {
        editUI->saveButton->setEnabled(true);
    }

    // Validate full name if changed
    if (fullName != originalFullName) {
        if (fullName.isEmpty()) {
            showMessage("Lỗi", "Vui lòng nhập họ tên!");
            editUI->fullNameEdit->setFocus();
            return false;
        }
        if (fullName.length() < 5) {
            showMessage("Lỗi", "Họ và tên phải có ít nhất 5 ký tự!");
            editUI->fullNameEdit->setFocus();
            return false;
        }
    }

    // Validate email if changed
    if (email != originalEmail) {
        if (email.isEmpty()) {
            showMessage("Lỗi", "Vui lòng nhập địa chỉ email!");
            editUI->emailEdit->setFocus();
            return false;
        }

        // Use FormValidator for comprehensive email validation
        FormValidator::ValidationResult emailResult = FormValidator::validateEmail(email);
        if (!emailResult.isValid) {
            showMessage("Lỗi", emailResult.errorMessage);
            editUI->emailEdit->setFocus();
            return false;
        }

        // CRITICAL: Check if email already exists in system (duplicate check)
        // This is important for edit profile to prevent email conflicts


        // Get current user ID to exclude from duplicate check
        int currentUserId = 0;
        UserData currentUserData = m_supabaseClient->loadAuthToken();
        currentUserId = currentUserData.id;

        if (currentUserId > 0) {
            // Check email duplicate excluding current user
            m_supabaseClient->checkEmailExists(email, currentUserId);

            // Return false to prevent form submission until email check completes
            // The email check result will be handled by signal handlers
            // Email duplicate check initiated - waiting for result
            return false;
        } else {
            // Cannot determine current user ID for email check
            showMessage("Lỗi", "Không thể xác định thông tin người dùng hiện tại!");
            return false;
        }
    }

    // Validate phone if changed
    if (phone != originalPhone) {
        if (phone.isEmpty()) {
            showMessage("Lỗi", "Vui lòng nhập số điện thoại!");
            editUI->phoneEdit->setFocus();
            return false;
        }
        if (!isValidPhone(phone)) {
            showMessage("Lỗi", "Số điện thoại không hợp lệ!");
            editUI->phoneEdit->setFocus();
            return false;
        }
    }

    // Validate new password if provided
    if (!newPassword.isEmpty()) {
        if (newPassword.length() < 4) {
            showMessage("Lỗi", "Mật khẩu mới phải có ít nhất 4 ký tự!");
            editUI->newPasswordEdit->setFocus();
            return false;
        }
    }

    // Edit form validation passed successfully
    return true;
}

bool AuthDialog::validateGoogleCompleteForm()
{
    // Starting Google complete form validation using FormValidator

    // Ensure form is created
    ensureFormCreated(FormState::GOOGLE_COMPLETE_INFO);

    QString fullName = googleCompleteUI->fullNameEdit->text().trimmed();
    QString email = googleCompleteUI->emailEdit->text().trimmed();
    QString password = googleCompleteUI->passwordEdit->text();
    QString rawPhone = googleCompleteUI->phoneEdit->text().trimmed();

    // Process phone number using FormValidator
    QString phone = FormValidator::processPhoneNumber(rawPhone);

    // Update phone field with processed value
    if (phone != rawPhone) {
        googleCompleteUI->phoneEdit->setText(phone);
    }

    // REMOVED: "Vui lòng điền đầy đủ thông tin" message - button enable/disable handles this
    // Real-time validation through button states provides better UX than popup messages

    // Use centralized validator for phone and password (name and email are from Google)
    FormValidator::ValidationResult phoneResult = FormValidator::validatePhone(phone);
    if (!phoneResult.isValid) {
        // Google complete validation failed

        // Use ErrorHandler for consistent error display with smart field focusing
        QWidget* focusField = googleCompleteUI->phoneEdit;

        ErrorHandler::showFieldError(phoneResult.errorMessage, focusField, this);
        // Google complete validation failed
        return false;
    }

    FormValidator::ValidationResult passwordResult = FormValidator::validatePassword(password);
    if (!passwordResult.isValid) {
        // Google complete validation failed

        // Use ErrorHandler for consistent error display with smart field focusing
        QWidget* focusField = googleCompleteUI->passwordEdit;

        ErrorHandler::showFieldError(passwordResult.errorMessage, focusField, this);
        // Google complete validation failed
        return false;
    }

    // Google complete form validation passed successfully
    return true;
}

void AuthDialog::continueEditFormValidation()
{
    // Continuing edit form validation after email check

    // Ensure edit form is created
    ensureFormCreated(FormState::EDIT_PROFILE);

    QString fullName = editUI->fullNameEdit->text().trimmed();
    QString email = editUI->emailEdit->text().trimmed();
    QString newPassword = editUI->newPasswordEdit->text();
    QString rawPhone = editUI->phoneEdit->text().trimmed();

    // Process phone number (remove spaces, convert +84)
    QString phone = processPhoneNumber(rawPhone);

    // Update phone field with processed value
    if (phone != rawPhone) {
        editUI->phoneEdit->setText(phone);
    }

    // Get original data to compare changes
    QString originalFullName = "";
    QString originalEmail = "";
    QString originalPhone = "";

    if (isFormCreated(FormState::ACCOUNT_INFO) && accountUI) {
        if (accountUI->nameValue) originalFullName = accountUI->nameValue->text();
        if (accountUI->emailValue) originalEmail = accountUI->emailValue->text();
        if (accountUI->phoneValue) originalPhone = accountUI->phoneValue->text();
    }

    // Validate phone if changed (skip email since it's already validated)
    if (phone != originalPhone) {
        if (phone.isEmpty()) {
            showMessage("Lỗi", "Vui lòng nhập số điện thoại!");
            editUI->phoneEdit->setFocus();
            return;
        }
        if (!isValidPhone(phone)) {
            showMessage("Lỗi", "Số điện thoại không hợp lệ!");
            editUI->phoneEdit->setFocus();
            return;
        }
    }

    // Validate new password if provided
    if (!newPassword.isEmpty()) {
        if (newPassword.length() < 4) {
            showMessage("Lỗi", "Mật khẩu mới phải có ít nhất 4 ký tự!");
            editUI->newPasswordEdit->setFocus();
            return;
        }
    }

    // Edit form validation completed successfully - proceeding with save

    // All validation passed, proceed with save
    // Save pending data to AuthContext
    m_authContext.pending.fullName = fullName;
    m_authContext.pending.email = email;
    m_authContext.pending.phone = phone;
    m_authContext.pending.password = newPassword;

    // Determine flow type based on changes
    bool hasEmailChange = (email != originalEmail);
    bool hasPasswordChange = !newPassword.isEmpty();

    // Set appropriate flow type
    if (hasEmailChange && hasPasswordChange) {
        m_authContext.currentFlow = AuthContext::EMAIL_CHANGE; // Email change takes priority (needs OTP)
    } else if (hasEmailChange) {
        m_authContext.currentFlow = AuthContext::EMAIL_CHANGE;
    } else if (hasPasswordChange) {
        m_authContext.currentFlow = AuthContext::PASSWORD_CHANGE;
    } else {
        m_authContext.currentFlow = AuthContext::PROFILE_EDIT;
    }

    // AuthContext flow set to current flow
    // Switching to password confirmation

    // Switch to password confirmation form
    switchToForm(FormState::PASSWORD_CONFIRM);
}

void AuthDialog::continueRegisterFormValidation()
{
    // Continuing register form validation after email check

    // Ensure register form is created
    ensureFormCreated(FormState::REGISTER);

    QString fullName = registerUI->fullNameEdit->text().trimmed();
    QString email = registerUI->emailEdit->text().trimmed();
    QString password = registerUI->passwordEdit->text();
    QString phone = registerUI->phoneEdit->text().trimmed();

    // Register form validation completed successfully - proceeding with registration

    // All validation passed, proceed with registration
    setButtonLoading(registerUI->registerButton, true, "Đăng ký tài khoản");
    // Register button set to loading state

    // Use AuthenticationService for real registration (PHASE 5 - CLEANUP)
    // Sending registration request via AuthenticationService
    m_supabaseClient->authenticationService()->registerWithEmail(fullName, email, password, phone);
}

void AuthDialog::setButtonLoading(QPushButton *button, bool loading, const QString &text) {
    // Keep original text instead of showing "..."
    button->setText(text);
    button->setEnabled(!loading); // Disable button when loading
}
void AuthDialog::showMessage(const QString &title, const QString &message) {
    QMessageBox::information(this, title, message);
}

bool AuthDialog::isValidEmail(const QString &email)
{
    // LOGIN CONTEXT: Minimal validation - don't leak system requirements
    return !email.isEmpty();
}

bool AuthDialog::isValidPassword(const QString &password)
{
    // LOGIN CONTEXT: Minimal validation - don't leak system requirements
    return !password.isEmpty();
}

QString AuthDialog::processPhoneNumber(const QString &phone)
{
    QString processed = phone.trimmed();

    // Remove all spaces
    processed = processed.remove(' ');

    // Convert +84 prefix to 0
    if (processed.startsWith("+84")) {
        processed = "0" + processed.mid(3); // Remove +84, add 0
    }
    // Convert 84 prefix (without +) to 0
    else if (processed.startsWith("84") && processed.length() >= 11) {
        processed = "0" + processed.mid(2); // Remove 84, add 0
    }

    return processed;
}

bool AuthDialog::isValidPhone(const QString &phone)
{
    // Phone validation (like 1old - exactly 10 digits)
    QRegularExpression phoneRegex("^[0-9]{10}$");
    return phoneRegex.match(phone).hasMatch();
}
// Form data persistence methods
void AuthDialog::saveFormData()
{
    QSettings settings;
    settings.beginGroup("AuthDialog");

    // Save login form data if it exists
    if (isFormCreated(FormState::LOGIN) && loginUI) {
        QString loginEmail = loginUI->emailEdit->text();
        QString loginPassword = loginUI->passwordEdit->text();
        settings.setValue("login_email", loginEmail);
        settings.setValue("login_password", encodePassword(loginPassword));
    }

    // REMOVED: Register form data no longer saved to QSettings (session-only memory)
    // Register form now uses session-only memory storage instead of persistent QSettings

    // Save forgot password form data if it exists
    if (isFormCreated(FormState::FORGOT_PASSWORD) && forgotUI) {
        QString forgotEmail = forgotUI->emailEdit->text();
        settings.setValue("forgot_email", forgotEmail);
    }

    settings.endGroup();

    // Form data saved
}

void AuthDialog::loadFormData()
{
    // Data loading is now handled by individual form setup methods
    // This prevents loading data for forms that haven't been created yet
    // loadFormData() called - using lazy loading instead
}

// Lazy loading implementation
void AuthDialog::ensureFormCreated(FormState state)
{

    // NEW: Use QSet-based form management
    if (!isFormCreated(state)) {
        switch (state) {
            case FormState::LOGIN:
                // Creating LOGIN form (lazy loading)
                setupLoginForm();
                break;
            case FormState::REGISTER:
                // Creating REGISTER form (lazy loading)
                setupRegisterForm();
                break;
            case FormState::FORGOT_PASSWORD:
                // Creating FORGOT_PASSWORD form (lazy loading)
                setupForgotForm();
                break;
            case FormState::VERIFY_OTP:
                // Creating VERIFY_OTP form (lazy loading)
                setupVerifyForm();
                break;
            case FormState::RESET_PASSWORD:
                // Creating RESET_PASSWORD form (lazy loading)
                setupResetForm();
                break;
            case FormState::ACCOUNT_INFO:
                // Creating ACCOUNT_INFO form (lazy loading)
                setupAccountForm();
                break;
            case FormState::EDIT_PROFILE:
                // Creating EDIT_PROFILE form (lazy loading)
                setupEditForm();
                break;
            case FormState::PASSWORD_CONFIRM:
                // Creating PASSWORD_CONFIRM form (lazy loading)
                setupPasswordConfirmForm();
                break;
            case FormState::GOOGLE_COMPLETE_INFO:
                // Creating GOOGLE_COMPLETE_INFO form (lazy loading)
                setupGoogleCompleteForm();
                break;
            case FormState::PAYMENT:
                // Creating PAYMENT form (lazy loading)
                setupPaymentForm();
                break;
            case FormState::ABOUT:
                // Creating ABOUT form (lazy loading)
                setupAboutForm();
                break;
        }

        // Mark form as created
        markFormCreated(state);
        // Form created and marked
    } else {
        // Form already exists for this state
    }

    // Form creation check completed
}

void AuthDialog::setupLoginForm()
{
    if (isFormCreated(FormState::LOGIN)) {
        // Login form already created, skipping
        return;
    }

    // Creating login form with lazy loading

    // Create form widget
    loginForm = new QWidget();
    if (!loginForm) return;

    loginUI->setupUi(loginForm);



    // Add to stacked widget at index 0
    ui->stackedWidget->insertWidget(0, loginForm);
    // Login form added to stackedWidget at index 0

    // Setup connections
    // Setting up login form button connections

    // Check if buttons exist
    // Button existence check completed

    connect(loginUI->loginButton, &QPushButton::clicked, this, &AuthDialog::onLoginClicked);
    connect(loginUI->registerButton, &QPushButton::clicked, this, &AuthDialog::switchToRegister);
    connect(loginUI->forgotPasswordButton, &QPushButton::clicked, this, &AuthDialog::switchToForgotPassword);
    connect(loginUI->showPasswordButton, &QPushButton::clicked, this, &AuthDialog::onLoginShowPasswordClicked);

    // Connect field change signals for real-time validation
    connect(loginUI->emailEdit, &QLineEdit::textChanged, this, &AuthDialog::onLoginFieldsChanged);
    connect(loginUI->passwordEdit, &QLineEdit::textChanged, this, &AuthDialog::onLoginFieldsChanged);

    // Fix Enter key issue - Set login button as default
    loginUI->loginButton->setDefault(true);
    loginUI->loginButton->setAutoDefault(true);
    // Login button set as default for Enter key

    // Connect Google login button (now in same container as main login button)
    if (loginUI->googleLoginButton) {
        // Set Google icon with responsive size based on font metrics
        QIcon googleIcon(":/icon/google.png");
        loginUI->googleLoginButton->setIcon(googleIcon);

        // Calculate icon size based on current font metrics for true responsiveness
        QFontMetrics fontMetrics(loginUI->googleLoginButton->font());
        int iconSize = fontMetrics.height() * 0.8; // Icon slightly smaller than text height
        loginUI->googleLoginButton->setIconSize(QSize(iconSize, iconSize));

        // Keep center alignment (text already has spacing)
        // No additional padding needed since text has built-in spacing

        connect(loginUI->googleLoginButton, &QPushButton::clicked, this, &AuthDialog::onGoogleLoginClicked);
        // Google login button connected with font-based icon size
    } else {
        qCritical() << "[AuthDialog] CRITICAL: googleLoginButton is NULL!";
    }



    // Login form connections established

    // REMOVED: Auto-save form data (theo yêu cầu không lưu trường auth)
    // connect(loginUI->emailEdit, &QLineEdit::editingFinished, this, &AuthDialog::saveFormData);
    // connect(loginUI->passwordEdit, &QLineEdit::editingFinished, this, &AuthDialog::saveFormData);

    // REMOVED: Load saved data (theo yêu cầu không lưu trường auth)
    // QSettings settings;
    // settings.beginGroup("AuthDialog");
    // QString loginEmail = settings.value("login_email").toString();
    // QString loginPassword = decodePassword(settings.value("login_password").toString());
    // if (loginUI->emailEdit) loginUI->emailEdit->setText(loginEmail);
    // if (loginUI->passwordEdit) loginUI->passwordEdit->setText(loginPassword);
    // settings.endGroup();

    // Initialize login button state and password button text
    onLoginFieldsChanged();
    loginUI->showPasswordButton->setText("Hiển thị mật khẩu");

    // Login form data loaded

    // Form creation will be marked by ensureFormCreated()
    // Login form created and configured successfully
}

void AuthDialog::setupRegisterForm()
{
    if (isFormCreated(FormState::REGISTER)) return;

    // Creating register form with lazy loading

    try {
        // Create form widget
        registerForm = new QWidget();
        registerUI->setupUi(registerForm);

        // Add to stacked widget at index 1
        ui->stackedWidget->insertWidget(1, registerForm);
        // Register form added to stacked widget

        // Setup connections
        connect(registerUI->registerButton, &QPushButton::clicked, this, &AuthDialog::onRegisterClicked);
        connect(registerUI->loginButton, &QPushButton::clicked, this, &AuthDialog::switchToLogin);
        connect(registerUI->showPasswordButton, &QPushButton::clicked, this, &AuthDialog::onRegisterShowPasswordClicked);

        // Set register button as default for Enter key
        registerUI->registerButton->setDefault(true);
        registerUI->registerButton->setAutoDefault(true);
        // Register button set as default for Enter key

        // CRITICAL: Add validation to enable/disable register button
        auto validateRegisterFields = [this]() {
            if (registerUI && registerUI->registerButton) {
                QString fullName = registerUI->fullNameEdit ? registerUI->fullNameEdit->text().trimmed() : "";
                QString email = registerUI->emailEdit ? registerUI->emailEdit->text().trimmed() : "";
                QString phone = registerUI->phoneEdit ? registerUI->phoneEdit->text().trimmed() : "";
                QString password = registerUI->passwordEdit ? registerUI->passwordEdit->text() : "";

                bool isValid = !fullName.isEmpty() && !email.isEmpty() && !phone.isEmpty() && !password.isEmpty();
                registerUI->registerButton->setEnabled(isValid);
            }
        };

        // Connect validation to all fields
        connect(registerUI->fullNameEdit, &QLineEdit::textChanged, this, validateRegisterFields);
        connect(registerUI->emailEdit, &QLineEdit::textChanged, this, validateRegisterFields);
        connect(registerUI->phoneEdit, &QLineEdit::textChanged, this, validateRegisterFields);
        connect(registerUI->passwordEdit, &QLineEdit::textChanged, this, validateRegisterFields);

        // SESSION-ONLY: Real-time form data memory storage (no persistent storage)
        // Setting up memory-save connections for register form
        connect(registerUI->fullNameEdit, &QLineEdit::textChanged, this, &AuthDialog::saveRegisterFormDataToMemory);
        connect(registerUI->emailEdit, &QLineEdit::textChanged, this, &AuthDialog::saveRegisterFormDataToMemory);
        connect(registerUI->phoneEdit, &QLineEdit::textChanged, this, &AuthDialog::saveRegisterFormDataToMemory);
        connect(registerUI->passwordEdit, &QLineEdit::textChanged, this, &AuthDialog::saveRegisterFormDataToMemory);
        // Memory-save connections established for register form

        // Initial button state - disabled by default
        if (registerUI->registerButton) {
            registerUI->registerButton->setEnabled(false);
            // Initial register button disabled
        }

        // Initialize password button text
        if (registerUI->showPasswordButton) {
            registerUI->showPasswordButton->setText("Hiển thị mật khẩu");
            // Register password button text initialized
        }

        // BỎ: confirmPasswordEdit đã được xóa hoàn toàn khỏi UI

        // SESSION-RESTORE: Load register form data from memory (AFTER UI setup is complete)
        // Loading register form data from memory (after UI setup)
        loadRegisterFormDataFromMemory();

        // Validate fields after loading data to enable/disable button
        // Validating register fields after data restore
        validateRegisterFields();

        // Form creation will be marked by ensureFormCreated()
        // Register form created and configured successfully

    } catch (const std::exception& e) {
        // Exception in setupRegisterForm
        throw;
    } catch (...) {
        // Unknown exception in setupRegisterForm
        throw;
    }
}

void AuthDialog::setupForgotForm()
{
    if (isFormCreated(FormState::FORGOT_PASSWORD)) return;

    // Creating forgot form

    // Create form widget
    forgotForm = new QWidget();
    forgotUI->setupUi(forgotForm);

    // Add to stacked widget at index 2
    ui->stackedWidget->insertWidget(2, forgotForm);

    // Setup connections
    connect(forgotUI->sendButton, &QPushButton::clicked, this, &AuthDialog::onForgotSendClicked);
    connect(forgotUI->backButton, &QPushButton::clicked, this, &AuthDialog::switchToLogin);

    // Set send button as default for Enter key
    forgotUI->sendButton->setDefault(true);
    forgotUI->sendButton->setAutoDefault(true);
    // Send button set as default for Enter key

    // CRITICAL: Add email validation to enable/disable send button
    connect(forgotUI->emailEdit, &QLineEdit::textChanged, this, [this]() {
        if (forgotUI && forgotUI->sendButton && forgotUI->emailEdit) {
            QString email = forgotUI->emailEdit->text().trimmed();
            bool isValid = !email.isEmpty();
            forgotUI->sendButton->setEnabled(isValid);
    
        }
    });

    // REMOVED: Auto-save form data (theo yêu cầu không lưu trường auth)
    // connect(forgotUI->emailEdit, &QLineEdit::editingFinished, this, &AuthDialog::saveFormData);

    // REMOVED: Load saved data (theo yêu cầu không lưu trường auth)
    // QSettings settings;
    // settings.beginGroup("AuthDialog");
    // QString forgotEmail = settings.value("forgot_email").toString();
    // forgotUI->emailEdit->setText(forgotEmail);
    // settings.endGroup();

    // Initial button state - always disabled since no saved data
    if (forgotUI->sendButton) {
        forgotUI->sendButton->setEnabled(false);
        // Initial forgot send button disabled - no saved data
    }

    // Form creation will be marked by ensureFormCreated()
    // Forgot form created and configured
}

void AuthDialog::setupVerifyForm()
{
    if (isFormCreated(FormState::VERIFY_OTP)) return;

    // Creating verify form

    try {
        // Create form widget
        verifyForm = new QWidget();
        if (!verifyForm) {
            // ERROR: Failed to create verifyForm widget
            return;
        }

        // verifyUI already initialized in constructor - no need to create again

        verifyUI->setupUi(verifyForm);

        // Clear OTP fields for new session (security best practice)
        if (verifyUI->otpInput1) verifyUI->otpInput1->clear();
        if (verifyUI->otpInput2) verifyUI->otpInput2->clear();
        if (verifyUI->otpInput3) verifyUI->otpInput3->clear();
        if (verifyUI->otpInput4) verifyUI->otpInput4->clear();
        // OTP fields cleared for new session

        // Add to stacked widget (will get next available index)
        int verifyIndex = ui->stackedWidget->addWidget(verifyForm);
        // Verify form added at index

        // Setup connections with null checks
        if (verifyUI->backButton) {
            connect(verifyUI->backButton, &QPushButton::clicked, this, &AuthDialog::onVerifyBackClicked);
            // Set cursor pointer for flat button
            verifyUI->backButton->setCursor(Qt::PointingHandCursor);
        }
        if (verifyUI->resendButton) {
            connect(verifyUI->resendButton, &QPushButton::clicked, this, &AuthDialog::onVerifyResendClicked);
            // Set cursor pointer for flat button
            verifyUI->resendButton->setCursor(Qt::PointingHandCursor);
        }
        // verifyButton removed from UI - using auto-submit only
        // if (verifyUI->verifyButton) {
        //     connect(verifyUI->verifyButton, &QPushButton::clicked, this, &AuthDialog::onVerifyCompleted);
        // }

        // Setup resend timer connection (only once)
        if (m_resendTimer) {
            connect(m_resendTimer, &QTimer::timeout, this, &AuthDialog::updateResendButton);
        }

        // Enable resend button initially like 1old (no countdown on first load)
        if (verifyUI && verifyUI->resendButton) {
            verifyUI->resendButton->setEnabled(true);
            verifyUI->resendButton->setText("Gửi lại mã");
        }

        // Setup OTP inputs with error handling
        setupOtpInputs();

        // Form creation will be marked by ensureFormCreated()
        // Verify form created and configured successfully

    } catch (const std::exception& e) {
        // ERROR: Exception in setupVerifyForm
    } catch (...) {
        // ERROR: Unknown exception in setupVerifyForm
    }
}

void AuthDialog::setupResetForm()
{
    if (isFormCreated(FormState::RESET_PASSWORD)) return;

    // Creating reset form

    // Create form widget
    resetForm = new QWidget();
    resetUI->setupUi(resetForm);

    // Add to stacked widget at index 4
    ui->stackedWidget->insertWidget(4, resetForm);

    // Setup connections
    connect(resetUI->resetButton, &QPushButton::clicked, this, &AuthDialog::onResetClicked);
    connect(resetUI->backButton, &QPushButton::clicked, this, &AuthDialog::switchToLogin);

    // Set reset button as default for Enter key
    resetUI->resetButton->setDefault(true);
    resetUI->resetButton->setAutoDefault(true);
    // Reset button set as default for Enter key

    // CRITICAL: Add password validation to enable/disable reset button
    connect(resetUI->passwordEdit, &QLineEdit::textChanged, this, [this]() {
        if (resetUI && resetUI->resetButton && resetUI->passwordEdit) {
            QString password = resetUI->passwordEdit->text();
            bool isValid = !password.isEmpty() && password.length() >= 4; // Minimum 4 chars
            resetUI->resetButton->setEnabled(isValid);
            // Reset button enabled
        }
    });

    // Initial button state
    if (resetUI->resetButton && resetUI->passwordEdit) {
        QString password = resetUI->passwordEdit->text();
        resetUI->resetButton->setEnabled(!password.isEmpty() && password.length() >= 4);
        // Initial reset button state set
    }

    // Form creation will be marked by ensureFormCreated()
    // Reset form created and configured
}

void AuthDialog::setupAccountForm()
{
    if (isFormCreated(FormState::ACCOUNT_INFO)) return;

    // Creating account form

    try {
        // Create form widget
        accountForm = new QWidget();
        if (!accountForm) {
            // ERROR: Failed to create accountForm widget
            return;
        }

        accountUI->setupUi(accountForm);

        // Add to stacked widget
        int accountIndex = ui->stackedWidget->addWidget(accountForm);
        // Account form added at index

        // Setup connections
        // Nút quay lại đã bỏ trong UI, không cần xử lý



        // Connect edit button (now QToolButton)
        if (accountUI->editButton) {
            connect(accountUI->editButton, &QToolButton::clicked, this, &AuthDialog::onEditProfileClicked);
            // No keyboard focus - only mouse click
            accountUI->editButton->setFocusPolicy(Qt::NoFocus);
            accountUI->editButton->setToolTip("Sửa thông tin tài khoản");

            // Set icon image instead of emoji (using Qt resource path)
            QString editIconPath = ":/icon/edit.png";
            QIcon editIcon(editIconPath);
            accountUI->editButton->setIcon(editIcon);
            accountUI->editButton->setIconSize(QSize(16, 16)); // Scale down to 16x16 for optimal display
            accountUI->editButton->setText(""); // Remove emoji text

            // Icon-only styling for edit button with lift hover effect
            QString editStyle =
                "QToolButton {"
                "    background: transparent;"
                "    border: none;"
                "    padding: 6px;"
                "    border-radius: 12px;"
                "    margin-top: 2px;"
                "    margin-bottom: 4px;"
                "}"
                "QToolButton:hover {"
                "    margin-top: 0px;"
                "    margin-bottom: 6px;"
                "}";

            accountUI->editButton->setStyleSheet(editStyle);
            // Edit profile button configured with icon successfully
        }

        // Setup logout button (now QToolButton)
        if (accountUI->logoutButton) {
            accountUI->logoutButton->setFocusPolicy(Qt::NoFocus);
            accountUI->logoutButton->setToolTip("Đăng xuất");
            connect(accountUI->logoutButton, &QToolButton::clicked, this, &AuthDialog::onLogoutClicked);

            // Set icon image instead of emoji (using Qt resource path)
            QString logoutIconPath = ":/icon/shutdown.png";
            QIcon logoutIcon(logoutIconPath);
            accountUI->logoutButton->setIcon(logoutIcon);
            accountUI->logoutButton->setIconSize(QSize(16, 16)); // Scale down to 16x16 for optimal display
            accountUI->logoutButton->setText(""); // Remove emoji text

            // Icon-only styling for logout button with lift hover effect
            QString logoutStyle =
                "QToolButton {"
                "    background: transparent;"
                "    border: none;"
                "    padding: 6px;"
                "    border-radius: 12px;"
                "    margin-top: 2px;"
                "    margin-bottom: 4px;"
                "}"
                "QToolButton:hover {"
                "    margin-top: 0px;"
                "    margin-bottom: 6px;"
                "}";

            accountUI->logoutButton->setStyleSheet(logoutStyle);
            // Logout button configured with icon successfully
        }
        // Connect upgrade button
        if (accountUI->upgradeButton) {
            connect(accountUI->upgradeButton, &QPushButton::clicked, this, &AuthDialog::onUpgradeToProClicked);
            accountUI->upgradeButton->setFocusPolicy(Qt::NoFocus);
            // Upgrade button connected
        }





        // Form creation will be marked by ensureFormCreated()
        // Account form created and configured successfully

    } catch (const std::exception& e) {
        // ERROR: Exception in setupAccountForm
    } catch (...) {
        // ERROR: Unknown exception in setupAccountForm
    }
}

void AuthDialog::setupEditForm()
{
    if (isFormCreated(FormState::EDIT_PROFILE)) return;

    // Creating edit form

    try {
        // Create form widget
        editForm = new QWidget();
        if (!editForm) {
            // ERROR: Failed to create editForm widget
            return;
        }

        editUI->setupUi(editForm);

        // Add to stacked widget
        int editIndex = ui->stackedWidget->addWidget(editForm);
        // Edit form added at index

        // Setup connections
        if (editUI->saveButton) {
            connect(editUI->saveButton, &QPushButton::clicked, this, &AuthDialog::onEditSaveClicked);
            editUI->saveButton->setDefault(true);
            editUI->saveButton->setAutoDefault(true);
            // Disable save button initially - only enable when there are changes
            editUI->saveButton->setEnabled(false);
            // Save button disabled initially - will enable when changes detected
        }
        if (editUI->backButton) {
            connect(editUI->backButton, &QPushButton::clicked, this, &AuthDialog::onEditBackClicked);
        }
        if (editUI->showPasswordButton) {
            connect(editUI->showPasswordButton, &QPushButton::clicked, this, &AuthDialog::onEditShowPasswordClicked);
            editUI->showPasswordButton->setCursor(Qt::PointingHandCursor);
        }

        // Connect field changes to enable save button
        if (editUI->fullNameEdit) {
            connect(editUI->fullNameEdit, &QLineEdit::textChanged, this, &AuthDialog::onEditFieldChanged);
        }
        if (editUI->emailEdit) {
            connect(editUI->emailEdit, &QLineEdit::textChanged, this, &AuthDialog::onEditFieldChanged);
        }
        if (editUI->phoneEdit) {
            connect(editUI->phoneEdit, &QLineEdit::textChanged, this, &AuthDialog::onEditFieldChanged);
        }
        if (editUI->newPasswordEdit) {
            connect(editUI->newPasswordEdit, &QLineEdit::textChanged, this, &AuthDialog::onEditFieldChanged);
        }

        // REMOVED: Pre-fill logic moved to prefillEditFormData() function
        // This ensures data is prefilled every time user switches to edit form,
        // not just when form is created for the first time

        // Form creation will be marked by ensureFormCreated()
        // Edit form created and configured successfully

    } catch (const std::exception& e) {
        // ERROR: Exception in setupEditForm
    } catch (...) {
        // ERROR: Unknown exception in setupEditForm
    }
}

void AuthDialog::setupPasswordConfirmForm()
{
    if (isFormCreated(FormState::PASSWORD_CONFIRM)) return;

    // Creating password confirm form

    try {
        // Create form widget
        passwordConfirmForm = new QWidget();
        if (!passwordConfirmForm) {
            // ERROR: Failed to create passwordConfirmForm widget
            return;
        }

        passwordConfirmUI->setupUi(passwordConfirmForm);

        // Clear password field for new session (security best practice)
        if (passwordConfirmUI->passwordEdit) {
            passwordConfirmUI->passwordEdit->clear();
            // Password confirm field cleared for new session
        }

        // Add to stacked widget
        int passwordConfirmIndex = ui->stackedWidget->addWidget(passwordConfirmForm);
        // Password confirm form added at index

        // Setup connections
        if (passwordConfirmUI->confirmButton) {
            connect(passwordConfirmUI->confirmButton, &QPushButton::clicked, this, &AuthDialog::onPasswordConfirmClicked);
            passwordConfirmUI->confirmButton->setDefault(true);
            passwordConfirmUI->confirmButton->setAutoDefault(true);
        }
        if (passwordConfirmUI->backButton) {
            connect(passwordConfirmUI->backButton, &QPushButton::clicked, this, &AuthDialog::onPasswordConfirmBackClicked);
        }
        if (passwordConfirmUI->showPasswordButton) {
            connect(passwordConfirmUI->showPasswordButton, &QPushButton::clicked, this, &AuthDialog::onPasswordConfirmShowPasswordClicked);
            passwordConfirmUI->showPasswordButton->setCursor(Qt::PointingHandCursor);
        }

        // CRITICAL: Add password validation to enable/disable confirm button
        if (passwordConfirmUI->passwordEdit) {
            connect(passwordConfirmUI->passwordEdit, &QLineEdit::textChanged, this, [this]() {
                if (passwordConfirmUI && passwordConfirmUI->confirmButton && passwordConfirmUI->passwordEdit) {
                    QString password = passwordConfirmUI->passwordEdit->text();
                    bool isValid = !password.isEmpty();
                    passwordConfirmUI->confirmButton->setEnabled(isValid);
            
                }
            });
        }

        // Initial button state
        if (passwordConfirmUI->confirmButton) {
            passwordConfirmUI->confirmButton->setEnabled(false);
            // Initial password confirm button disabled
        }

        // Initialize password button text
        if (passwordConfirmUI->showPasswordButton) {
            passwordConfirmUI->showPasswordButton->setText("Hiển thị mật khẩu");
            // Password confirm show password button text initialized
        }

        // Form creation will be marked by ensureFormCreated()
        // Password confirm form created and configured successfully

    } catch (const std::exception& e) {
        // ERROR: Exception in setupPasswordConfirmForm
    } catch (...) {
        // ERROR: Unknown exception in setupPasswordConfirmForm
    }
}

void AuthDialog::setupGoogleCompleteForm()
{
    if (isFormCreated(FormState::GOOGLE_COMPLETE_INFO)) return;

    // Creating Google complete form

    try {
        // Create UI instance
        googleCompleteUI = new Ui::GoogleCompleteForm();
        if (!googleCompleteUI) {
            return;
        }

        // Create form widget
        googleCompleteForm = new QWidget();
        if (!googleCompleteForm) {
            return;
        }

        googleCompleteUI->setupUi(googleCompleteForm);

        // Add to stacked widget
        int googleCompleteIndex = ui->stackedWidget->addWidget(googleCompleteForm);

        // Setup connections
        if (googleCompleteUI->completeButton) {
            connect(googleCompleteUI->completeButton, &QPushButton::clicked, this, &AuthDialog::onGoogleCompleteClicked);

            // Set as default button for Enter key
            googleCompleteUI->completeButton->setDefault(true);
        }

        if (googleCompleteUI->backButton) {
            connect(googleCompleteUI->backButton, &QPushButton::clicked, this, &AuthDialog::onGoogleCompleteBackClicked);
        }

        // Setup show password functionality
        if (googleCompleteUI->showPasswordButton) {
            connect(googleCompleteUI->showPasswordButton, &QPushButton::clicked, this, &AuthDialog::onGoogleCompleteShowPasswordClicked);
            // No keyboard focus - only mouse click
            googleCompleteUI->showPasswordButton->setFocusPolicy(Qt::NoFocus);

        }

        // CRITICAL: Add validation to enable/disable complete button
        auto validateGoogleCompleteFields = [this]() {
            if (googleCompleteUI && googleCompleteUI->completeButton) {
                QString fullName = googleCompleteUI->fullNameEdit ? googleCompleteUI->fullNameEdit->text().trimmed() : "";
                QString phone = googleCompleteUI->phoneEdit ? googleCompleteUI->phoneEdit->text().trimmed() : "";
                QString password = googleCompleteUI->passwordEdit ? googleCompleteUI->passwordEdit->text() : "";

                // UPDATED: All fields are required (name, phone, password)
                // Email is from Google (pre-filled and disabled)
                bool isValid = !fullName.isEmpty() && !phone.isEmpty() && !password.isEmpty();
                googleCompleteUI->completeButton->setEnabled(isValid);
        
            }
        };

        // Connect validation to ALL required fields
        if (googleCompleteUI->fullNameEdit) {
            connect(googleCompleteUI->fullNameEdit, &QLineEdit::textChanged, this, validateGoogleCompleteFields);
        }
        if (googleCompleteUI->phoneEdit) {
            connect(googleCompleteUI->phoneEdit, &QLineEdit::textChanged, this, validateGoogleCompleteFields);
        }
        if (googleCompleteUI->passwordEdit) {
            connect(googleCompleteUI->passwordEdit, &QLineEdit::textChanged, this, validateGoogleCompleteFields);
        }

        // Initial button state
        if (googleCompleteUI->completeButton) {
            googleCompleteUI->completeButton->setEnabled(false);
        }

        // Initialize password button text
        if (googleCompleteUI->showPasswordButton) {
            googleCompleteUI->showPasswordButton->setText("Hiển thị mật khẩu");
        }

        // Form creation will be marked by ensureFormCreated()

    } catch (const std::exception& e) {
    } catch (...) {
    }
}

QString AuthDialog::encodePassword(const QString &password)
{
    if (password.isEmpty()) {
        return QString();
    }

    // Simple base64 encoding for basic obfuscation
    // Note: This is NOT secure encryption, just basic obfuscation
    return password.toUtf8().toBase64();
}

QString AuthDialog::decodePassword(const QString &encodedPassword)
{
    if (encodedPassword.isEmpty()) {
        return QString();
    }

    // Decode from base64
    return QString::fromUtf8(QByteArray::fromBase64(encodedPassword.toUtf8()));
}

bool AuthDialog::eventFilter(QObject *obj, QEvent *event)
{
    // Step 2 + 4: Backspace + Paste handling
    if (event->type() == QEvent::KeyPress) {
        QKeyEvent *keyEvent = static_cast<QKeyEvent*>(event);

        // Removed Enter key support - only auto-submit when complete

        // Handle Ctrl+V paste like 1old
        if (keyEvent->key() == Qt::Key_V && keyEvent->modifiers() & Qt::ControlModifier) {

            handleOtpPaste();
            return true;
        }

        // Handle Arrow keys navigation (Left/Right)
        if (keyEvent->key() == Qt::Key_Left || keyEvent->key() == Qt::Key_Right) {
            handleArrowKeyNavigation(keyEvent->key(), obj);
            return true;
        }

        // Handle Tab navigation
        if (keyEvent->key() == Qt::Key_Tab) {
            handleTabNavigation(obj);
            return true;
        }

        // Handle Enter key - submit when complete
        if (keyEvent->key() == Qt::Key_Return || keyEvent->key() == Qt::Key_Enter) {
            if (checkAllOtpFilled() && !isVerifying) {
                checkAndAutoSubmit();
            }
            return true;
        }

        if (keyEvent->key() == Qt::Key_Backspace) {
            // Fixed backspace handling with focus clearing
            if (!verifyUI) return QDialog::eventFilter(obj, event);

            // Find current input index
            int index = -1;
            if (obj == verifyUI->otpInput1) index = 0;
            else if (obj == verifyUI->otpInput2) index = 1;
            else if (obj == verifyUI->otpInput3) index = 2;
            else if (obj == verifyUI->otpInput4) index = 3;

            if (index == -1) return QDialog::eventFilter(obj, event);

            QList<QLineEdit*> inputs = {verifyUI->otpInput1, verifyUI->otpInput2, verifyUI->otpInput3, verifyUI->otpInput4};
            QString currentText = inputs[index]->text();

            // CRITICAL: Clear focus before clearing text to prevent crash
            if (!currentText.isEmpty()) {
                inputs[index]->clearFocus(); // Clear focus first
                inputs[index]->clear();      // Then clear text
            } else if (index > 0) {
                // Use QTimer::singleShot(0) for safe focus management
                QTimer::singleShot(0, this, [this, inputs, index]() {
                    if (inputs[index - 1]) {
                        inputs[index - 1]->clearFocus(); // Clear focus first
                        inputs[index - 1]->setText("");  // Then clear text
                        inputs[index - 1]->setFocus();   // Finally set focus
                    }
                });
            }
            return true;
        }

        // Handle digit keys from main keyboard only (numpad support removed due to Qt compatibility)
        bool isDigitKey = (keyEvent->key() >= Qt::Key_0 && keyEvent->key() <= Qt::Key_9);

        if (isDigitKey) {
            if (!verifyUI) return QDialog::eventFilter(obj, event);

            // Find current input index
            int index = -1;
            if (obj == verifyUI->otpInput1) index = 0;
            else if (obj == verifyUI->otpInput2) index = 1;
            else if (obj == verifyUI->otpInput3) index = 2;
            else if (obj == verifyUI->otpInput4) index = 3;

            if (index == -1) return QDialog::eventFilter(obj, event);

            QList<QLineEdit*> inputs = {verifyUI->otpInput1, verifyUI->otpInput2, verifyUI->otpInput3, verifyUI->otpInput4};

            // Set digit from main keyboard
            QString digit = QString(QChar(keyEvent->key()));
            inputs[index]->setText(digit);

            // Don't set focus here - textChanged signal will handle it
            // This avoids double focus calls that cause crash
            return true;
        }

        // Block ALL non-digit keys - comprehensive validation
        // Block uppercase letters (A-Z)
        if (keyEvent->key() >= Qt::Key_A && keyEvent->key() <= Qt::Key_Z) {
            return true; // Silent rejection
        }

        // Block special characters and symbols
        QList<int> blockedKeys = {
            Qt::Key_Space, Qt::Key_Exclam, Qt::Key_QuoteDbl, Qt::Key_NumberSign,
            Qt::Key_Dollar, Qt::Key_Percent, Qt::Key_Ampersand, Qt::Key_Apostrophe,
            Qt::Key_ParenLeft, Qt::Key_ParenRight, Qt::Key_Asterisk, Qt::Key_Plus,
            Qt::Key_Comma, Qt::Key_Minus, Qt::Key_Period, Qt::Key_Slash,
            Qt::Key_Colon, Qt::Key_Semicolon, Qt::Key_Less, Qt::Key_Equal,
            Qt::Key_Greater, Qt::Key_Question, Qt::Key_At, Qt::Key_BracketLeft,
            Qt::Key_Backslash, Qt::Key_BracketRight, Qt::Key_AsciiCircum,
            Qt::Key_Underscore, Qt::Key_QuoteLeft, Qt::Key_BraceLeft,
            Qt::Key_Bar, Qt::Key_BraceRight, Qt::Key_AsciiTilde
        };

        if (blockedKeys.contains(keyEvent->key())) {
            return true; // Silent rejection
        }

        // Block any other non-digit key (catch-all for safety)
        if (keyEvent->key() < Qt::Key_0 || keyEvent->key() > Qt::Key_9) {
            // Allow some control keys
            QList<int> allowedControlKeys = {
                Qt::Key_Backspace, Qt::Key_Delete, Qt::Key_Left, Qt::Key_Right,
                Qt::Key_Home, Qt::Key_End, Qt::Key_Tab, Qt::Key_Return, Qt::Key_Enter
            };

            if (!allowedControlKeys.contains(keyEvent->key())) {
                return true; // Silent rejection
            }
        }
    }

    return QDialog::eventFilter(obj, event);
}

bool AuthDialog::handleOtpKeyPress(QKeyEvent *event, int index)
{
    // Simplified - no complex key handling
    return false;
}

void AuthDialog::handleArrowKeyNavigation(int key, QObject *obj)
{
    if (!verifyUI) return;

    QList<QLineEdit*> inputs = {
        verifyUI->otpInput1,
        verifyUI->otpInput2,
        verifyUI->otpInput3,
        verifyUI->otpInput4
    };

    // Find current input index
    int currentIndex = -1;
    for (int i = 0; i < inputs.size(); ++i) {
        if (obj == inputs[i]) {
            currentIndex = i;
            break;
        }
    }

    if (currentIndex == -1) return;

    // Navigate based on arrow key
    if (key == Qt::Key_Left && currentIndex > 0) {
        inputs[currentIndex - 1]->setFocus();
        inputs[currentIndex - 1]->selectAll();
    } else if (key == Qt::Key_Right && currentIndex < inputs.size() - 1) {
        inputs[currentIndex + 1]->setFocus();
        inputs[currentIndex + 1]->selectAll();
    }
}

void AuthDialog::handleTabNavigation(QObject *obj)
{
    if (!verifyUI) return;

    QList<QLineEdit*> inputs = {
        verifyUI->otpInput1,
        verifyUI->otpInput2,
        verifyUI->otpInput3,
        verifyUI->otpInput4
    };

    // Find current input index
    int currentIndex = -1;
    for (int i = 0; i < inputs.size(); ++i) {
        if (obj == inputs[i]) {
            currentIndex = i;
            break;
        }
    }

    if (currentIndex == -1) return;

    // Move to next input or stay on last input
    if (currentIndex < inputs.size() - 1) {
        inputs[currentIndex + 1]->setFocus();
        inputs[currentIndex + 1]->selectAll();
    } else {
        // Last input - stay focused (verifyButton removed from UI)
        inputs[currentIndex]->setFocus();
        inputs[currentIndex]->selectAll();
    }
}

// ================================
// GOOGLE OAUTH IMPLEMENTATION
//
// Các function xử lý đăng nhập Google OAuth:
// - setupGoogleOAuth(): Khởi tạo OAuth client
// - onGoogleLoginClicked(): Xử lý khi click nút Google login
// - onGoogleAuthGranted(): Xử lý khi OAuth thành công
// - exchangeCodeForTokens(): Đổi auth code thành access token
// - getUserInfoFromGoogle(): Lấy thông tin user từ Google API
// ================================

void AuthDialog::setupGoogleOAuth()
{

    if (!m_networkManager) {
        qCritical() << "[OAuth] CRITICAL: m_networkManager is NULL!";
        return;
    }

    try {
        // Tạo OAuth2 flow object
        m_googleOAuth = new QOAuth2AuthorizationCodeFlow(m_networkManager);

        if (!m_googleOAuth) {
            qCritical() << "[OAuth] CRITICAL: Failed to create OAuth2 flow object!";
            return;
        }

        m_googleOAuth->setNetworkAccessManager(m_networkManager);

        // Thiết lập reply handler với port 8080 cố định
        m_replyHandler = new QOAuthHttpServerReplyHandler(8080, this);

        if (!m_replyHandler || !m_replyHandler->isListening()) {
            qCritical() << "[OAuth] CRITICAL: Failed to create reply handler on port 8080!";
            if (m_replyHandler) {
                delete m_replyHandler;
                m_replyHandler = nullptr;
            }
            return;
        }

        // Enhanced callback page with auto-close for errors
        QString callbackHtml = R"(
<!DOCTYPE html>
<html>
<head>
    <meta charset="utf-8">
    <title>OAuth</title>
    <style>
        body {
            font-family: 'Times New Roman', serif;
            display: flex;
            align-items: center;
            justify-content: center;
            height: 100vh;
            margin: 0;
        }
    </style>
</head>
<body>
    <p>Tắt tab và quay lại app!</p>
    <script>
        // Auto-close tab if OAuth was cancelled or has error
        const urlParams = new URLSearchParams(window.location.search);
        if (urlParams.has('error')) {
            setTimeout(() => {
                window.close();
            }, 1000);
        }
    </script>
</body>
</html>
        )";
        // Set default HTML
        m_replyHandler->setCallbackText(callbackHtml);



        // Connect reply handler signals
        connect(m_replyHandler, &QOAuthHttpServerReplyHandler::tokensReceived, this, [](const QVariantMap &tokens) {

        });

        connect(m_replyHandler, &QOAuthHttpServerReplyHandler::callbackReceived, this, [this](const QVariantMap &values) {


            // Check if this is a favicon request (ignore it)
            if (values.contains("path") && values["path"].toString().contains("favicon")) {
                return;
            }

            // Process the OAuth callback
            if (values.contains("code")) {
                QString authCode = values["code"].toString();
                exchangeCodeForTokens(authCode);
            } else if (values.contains("error")) {
                onGoogleAuthError(values["error"].toString(),
                                values.value("error_description", "").toString(),
                                QUrl());
            }
        });

        m_googleOAuth->setReplyHandler(m_replyHandler);

        // Load OAuth credentials from database
        QString clientId = m_supabaseClient->getGoogleAuthConfig("client_id", "");
        QString clientSecret = m_supabaseClient->getGoogleAuthConfig("client_secret", "");

        if (clientId.isEmpty() || clientSecret.isEmpty()) {
            qCritical() << "[OAuth] CRITICAL: Google OAuth credentials not found in database!";
            qCritical() << "[OAuth] Client ID:" << (clientId.isEmpty() ? "MISSING" : "SET");
            qCritical() << "[OAuth] Client Secret:" << (clientSecret.isEmpty() ? "MISSING" : "SET");
            return;
        }

        // Cấu hình OAuth endpoints và credentials
        m_googleOAuth->setAuthorizationUrl(QUrl("https://accounts.google.com/o/oauth2/auth"));
        m_googleOAuth->setTokenUrl(QUrl("https://oauth2.googleapis.com/token"));
        m_googleOAuth->setClientIdentifier(clientId);
        m_googleOAuth->setClientIdentifierSharedKey(clientSecret);

        // Thiết lập scopes
        QSet<QByteArray> scopes;
        scopes.insert("https://www.googleapis.com/auth/userinfo.email");
        scopes.insert("https://www.googleapis.com/auth/userinfo.profile");
        m_googleOAuth->setRequestedScopeTokens(scopes);

        // Connect signals
        connect(m_googleOAuth, &QOAuth2AuthorizationCodeFlow::granted, this, &AuthDialog::onGoogleAuthGranted);
        connect(m_googleOAuth, &QOAuth2AuthorizationCodeFlow::serverReportedErrorOccurred, this, &AuthDialog::onGoogleAuthError);



    } catch (const std::exception& e) {
        qCritical() << "[OAuth] EXCEPTION during setup:" << e.what();
        m_googleOAuth = nullptr;
    } catch (...) {
        qCritical() << "[OAuth] UNKNOWN EXCEPTION during setup";
        m_googleOAuth = nullptr;
    }
}

void AuthDialog::onGoogleLoginClicked()
{




    if (!m_googleOAuth) {
        qCritical() << "[OAuth] CRITICAL: m_googleOAuth is NULL!";
        QMessageBox::warning(this, "OAuth Error", "Google OAuth chưa được khởi tạo.");
        return;
    }

    // Load OAuth credentials from database
    QString clientId = m_supabaseClient->getGoogleAuthConfig("client_id", "");
    if (clientId.isEmpty()) {
        qCritical() << "[OAuth] CRITICAL: Google OAuth client_id not found in database!";
        QMessageBox::warning(this, "OAuth Error", "Không thể tải cấu hình Google OAuth từ database.");
        return;
    }

    // Tạo authorization URL
    int port = 8080;
    QUrl authUrl("https://accounts.google.com/o/oauth2/auth");
    QUrlQuery query;
    query.addQueryItem("client_id", clientId);
    query.addQueryItem("redirect_uri", QString("http://localhost:%1").arg(port));
    query.addQueryItem("response_type", "code");
    query.addQueryItem("scope", "https://www.googleapis.com/auth/userinfo.email https://www.googleapis.com/auth/userinfo.profile");
    query.addQueryItem("access_type", "offline");
    authUrl.setQuery(query);


    // Mở URL trong browser
    bool result = QDesktopServices::openUrl(authUrl);
    if (!result) {
        qCritical() << "[OAuth] Failed to open authorization URL";
        QMessageBox::warning(this, "OAuth Error", "Không thể mở trình duyệt để đăng nhập Google.");
        return;
    }

    // Gọi Qt OAuth grant() làm backup
    try {
        m_googleOAuth->grant();
    } catch (const std::exception& e) {
    }
}

void AuthDialog::onGoogleAuthGranted()
{
    getUserInfoFromGoogle();
}

void AuthDialog::exchangeCodeForTokens(const QString &authCode)
{

    // Chuẩn bị token exchange request
    int port = 8080;
    QUrl tokenUrl("https://oauth2.googleapis.com/token");
    QNetworkRequest request(tokenUrl);
    request.setHeader(QNetworkRequest::ContentTypeHeader, "application/x-www-form-urlencoded");

    // Load OAuth credentials from database
    QString clientId = m_supabaseClient->getGoogleAuthConfig("client_id", "");
    QString clientSecret = m_supabaseClient->getGoogleAuthConfig("client_secret", "");

    if (clientId.isEmpty() || clientSecret.isEmpty()) {
        qCritical() << "[OAuth] CRITICAL: Google OAuth credentials not found in database for token exchange!";
        return;
    }

    QUrlQuery postData;
    postData.addQueryItem("client_id", clientId);
    postData.addQueryItem("client_secret", clientSecret);
    postData.addQueryItem("code", authCode);
    postData.addQueryItem("grant_type", "authorization_code");
    postData.addQueryItem("redirect_uri", QString("http://localhost:%1").arg(port));

    // Send token exchange request
    auto reply = m_networkManager->post(request, postData.toString().toUtf8());

    connect(reply, &QNetworkReply::finished, [this, reply]() {
        if (reply->error() != QNetworkReply::NoError) {
            qCritical() << "[OAuth] Token exchange error:" << reply->errorString();
            onGoogleAuthError("token_exchange_failed", reply->errorString(), QUrl());
            reply->deleteLater();
            return;
        }

        const QByteArray data = reply->readAll();

        const QJsonDocument jsonDoc = QJsonDocument::fromJson(data);
        const QJsonObject jsonObj = jsonDoc.object();

        if (jsonObj.contains("access_token")) {
            QString accessToken = jsonObj.value("access_token").toString();

            // Set the token in the OAuth object
            m_googleOAuth->setToken(accessToken);

            // Emit granted signal manually
            onGoogleAuthGranted();
        } else {
            qCritical() << "[OAuth] No access token in response:" << jsonObj;
            onGoogleAuthError("no_access_token", "Token exchange succeeded but no access token received", QUrl());
        }

        reply->deleteLater();
    });
}

void AuthDialog::getUserInfoFromGoogle()
{

    QUrl userInfoUrl("https://www.googleapis.com/oauth2/v1/userinfo");

    // Create request with manual Authorization header (Qt 6 recommended approach)
    QNetworkRequest request(userInfoUrl);
    QString accessToken = m_googleOAuth->token();
    request.setRawHeader("Authorization", QString("Bearer %1").arg(accessToken).toUtf8());
    request.setHeader(QNetworkRequest::UserAgentHeader, "AutoTranslate/1.0");

    auto reply = m_networkManager->get(request);

    connect(reply, &QNetworkReply::finished, [this, reply]() {
        reply->deleteLater();

        if (reply->error() != QNetworkReply::NoError) {
            QMessageBox::warning(this, "OAuth Error", "Không thể lấy thông tin người dùng từ Google.");
            return;
        }

        const QByteArray data = reply->readAll();
        const QJsonDocument jsonDoc = QJsonDocument::fromJson(data);
        const QJsonObject userInfo = jsonDoc.object();

        QString email = userInfo["email"].toString();
        QString name = userInfo["name"].toString();
        QString picture = userInfo["picture"].toString();


        // Check if user exists first, if not, show Google complete form
        checkGoogleUserAndProceed(email, name);
    });
}

void AuthDialog::onGoogleAuthError(const QString &error, const QString &errorDescription, const QUrl &uri)
{
    Q_UNUSED(uri)
    qCritical() << "[OAuth] ===== GOOGLE AUTH ERROR SIGNAL RECEIVED =====";
    qCritical() << "[OAuth] Error:" << error;
    qCritical() << "[OAuth] Error Description:" << errorDescription;
    qCritical() << "[OAuth] URI:" << uri.toString();

    // Handle "access_denied" silently - user cancelled OAuth flow
    if (error == "access_denied") {
        // Stay on current form, allow user to retry if needed
        return;
    }

    // Show error dialog only for real errors (not user cancellation)
    QMessageBox::warning(this, "Google OAuth Error",
        QString("Lỗi đăng nhập Google:\n%1\n\nVui lòng thử lại hoặc sử dụng đăng nhập bằng email/password.")
        .arg(errorDescription.isEmpty() ? error : errorDescription));
}

void AuthDialog::checkGoogleUserAndProceed(const QString &email, const QString &name)
{

    // Store Google info for later use
    m_googleUserEmail = email;
    m_googleUserName = name;

    // Check if user exists by calling AuthenticationService (PHASE 4 - NEW)
    m_supabaseClient->authenticationService()->checkGoogleUserExists(email, name);
}

void AuthDialog::showGoogleCompleteForm(const QString &email, const QString &name)
{

    // Switch to Google complete form
    switchToForm(FormState::GOOGLE_COMPLETE_INFO);

    // Pre-fill the form with Google data
    if (googleCompleteUI) {
        // Set name and email from Google (name editable, email read-only)
        googleCompleteUI->fullNameEdit->setText(name);
        googleCompleteUI->emailEdit->setText(email);

        // Clear phone and password fields
        googleCompleteUI->phoneEdit->clear();
        googleCompleteUI->passwordEdit->clear();

        // Focus on phone field (first required field)
        googleCompleteUI->phoneEdit->setFocus();

    }
}

void AuthDialog::onGoogleUserExists(const UserData &userData)
{



    // User exists, login directly
    m_userData = userData;

    // IMMEDIATE CACHE UPDATE: Save fresh login data to cache immediately
    if (m_supabaseClient) {
        m_supabaseClient->saveAuthToken(userData);
    }

    // Switch to account info
    switchToForm(FormState::ACCOUNT_INFO);

    // Update account form with user data
    if (accountUI) {
        accountUI->nameValue->setText(userData.fullName);
        accountUI->emailValue->setText(userData.email);
        accountUI->phoneValue->setText(userData.phone);
    }

    // Emit login success to main window
    emit loginSuccessful(userData);
}

void AuthDialog::onGoogleUserNotExists(const QString &email, const QString &fullName)
{



    // Show Google complete form
    showGoogleCompleteForm(email, fullName);
}

void AuthDialog::onGoogleAccountLimitExceeded(const QString &email, const QString &fullName)
{



    // Show error message and stay on login form
    showMessage("Đăng nhập thất bại", "Thiết bị này đã đạt giới hạn tài khoản đăng ký cho phép!");

    // Stay on login form - don't proceed with registration
    switchToForm(FormState::LOGIN);
}

// REMOVED: onGoogleAccountCreated method - logic merged into unified onSupabaseRegisterSuccess





void AuthDialog::hideEvent(QHideEvent *event)
{
    // OPTIMIZED: Only clear sensitive data for security when dialog hidden
    try {
        clearAllFormFields();
        // CLEAR register form fields and memory when dialog is hidden (session-only requirement)
        clearRegisterFormOnDialogClose();
    } catch (...) {
        // Silent fail - security clearing should not prevent hide
    }

    QDialog::hideEvent(event);
}

void AuthDialog::closeEvent(QCloseEvent *event)
{

    try {
        performCriticalCleanup();
    } catch (...) {
        qCritical() << "[AuthDialog] Exception during cleanup - continuing close";
    }

    QDialog::closeEvent(event);
}

void AuthDialog::performCriticalCleanup()
{
    // OPTIMIZED: Single method for all critical cleanup operations

    // 1. Resume monitoring if paused (in case user closes during payment)
    if (m_supabaseClient) {
        m_supabaseClient->resumeAllMonitoring();
    }

    // 1b. Resume PostAuthManager timers if paused and disable payment mode
    MainWindow *mainWindow = qobject_cast<MainWindow*>(parent());
    if (mainWindow) {
        mainWindow->resumePostAuthManager();
        mainWindow->setPaymentMode(false);
    }

    // 2. Cancel email operations and disconnect signals
    if (m_supabaseClient) {
        m_supabaseClient->cancelEmailOperations();
        disconnect(m_supabaseClient, nullptr, this, nullptr);
    }

    // 3. Cancel timers
    if (m_timerManager) {
        m_timerManager->cancelAll();
    }

    // 4. Cleanup pending account
    if (!m_userData.email.isEmpty() && m_userData.status == "pending" && m_userData.id > 0) {
        if (m_supabaseClient) {
            m_supabaseClient->deletePendingAccount(m_userData.id, m_userData.email);
        }
    }

    // 5. Clear all form data
    clearAllFormFields();
    resetAllFormStates();
    resetAllUIStates();
}

void AuthDialog::ensureMainWindowConnections()
{

    if (!parent()) {
        return;
    }

    MainWindow* mainWindow = qobject_cast<MainWindow*>(parent());
    if (!mainWindow) {
        return;
    }


    // Disconnect any existing connections to avoid duplicates
    disconnect(this, &AuthDialog::loginSuccessful, mainWindow, &MainWindow::onLoginSuccessful);
    disconnect(this, &AuthDialog::logoutRequested, mainWindow, &MainWindow::onLogoutRequested);
    disconnect(this, &AuthDialog::registrationSuccessful, mainWindow, &MainWindow::onRegistrationSuccessful);

    // Reconnect ALL essential signals
    connect(this, &AuthDialog::loginSuccessful, mainWindow, &MainWindow::onLoginSuccessful);
    connect(this, &AuthDialog::logoutRequested, mainWindow, &MainWindow::onLogoutRequested);
    connect(this, &AuthDialog::registrationSuccessful, mainWindow, &MainWindow::onRegistrationSuccessful);

}

// ================================
// PAYMENT METHODS IMPLEMENTATION
// ================================

void AuthDialog::setupPaymentForm()
{
    if (isFormCreated(FormState::PAYMENT)) {
        return;
    }


    // Create payment form widget
    paymentForm = new QWidget();
    paymentUI = new Ui::AuthPayment();
    paymentUI->setupUi(paymentForm);

    // Add to container
    ui->stackedWidget->addWidget(paymentForm);

    // Payment form signals - buttons removed from UI

    // Setup payment timer
    connect(m_paymentCheckTimer, &QTimer::timeout, this, &AuthDialog::checkPaymentStatus);

}

void AuthDialog::switchToPayment()
{

    // PAUSE all monitoring before payment for focused execution
    if (m_supabaseClient) {
        m_supabaseClient->pauseAllMonitoring();
    }

    // Set payment mode and pause PostAuthManager
    MainWindow *mainWindow = qobject_cast<MainWindow*>(parent());
    if (mainWindow) {
        mainWindow->pausePostAuthManager();
        mainWindow->setPaymentMode(true);
    }

    ensureFormCreated(FormState::PAYMENT);
    switchToForm(FormState::PAYMENT);

    // Initialize payment when switching to form
    initializePayment();
}

void AuthDialog::onUpgradeToProClicked()
{

    // Check if user is already PRO
    if (m_userData.status == "PRO") {
        QMessageBox::information(this, "Thông báo", "Tài khoản của bạn đã là PRO!");
        return;
    }

    // Switch to payment form
    switchToPayment();
}

// Payment button handlers removed - buttons no longer exist in UI
/*
void AuthDialog::onCheckPaymentClicked()
{

    if (!paymentUI) return;

    // Update UI to show checking state
    paymentUI->checkPaymentButton->setText("Đang kiểm tra...");
    paymentUI->checkPaymentButton->setEnabled(false);
    paymentUI->statusLabel->setText("Đang kiểm tra thanh toán...");

    // Check payment status immediately
    checkPaymentStatus();
}

void AuthDialog::onPaymentCancelClicked()
{

    // Stop payment monitoring
    stopPaymentMonitoring();

    // Return to account form
    switchToForm(FormState::ACCOUNT_INFO);
}
*/

void AuthDialog::initializePayment()
{

    if (!paymentUI || !m_supabaseClient) {
        return;
    }

    // Reset payment processing flag for new payment
    m_paymentProcessed = false;
    std::cout << "[PAYMENT] Payment processing flag reset for new payment" << std::endl;

    // Generate payment content with app name + user ID (no timestamp needed)
    m_paymentContent = QString("autotrans%1").arg(m_userData.id);
    m_currentTransactionId = QUuid::createUuid().toString(QUuid::WithoutBraces);


    // Show loading state
    if (paymentUI->qrLabel) {
        paymentUI->qrLabel->setText("Đang tải cấu hình thanh toán...");
    }
    if (paymentUI->statusLabel) {
        paymentUI->statusLabel->setText("Đang khởi tạo thanh toán...");
    }

    // Load payment config first - QR will be generated when config is ready
    m_supabaseClient->loadPaymentConfig();
}

void AuthDialog::generatePaymentQR()
{

    if (!paymentUI) return;

    // Show loading state
    paymentUI->qrLabel->setText("Đang tạo QR code...");

    // Request QR generation from SupabaseClient
    if (m_supabaseClient) {
        m_supabaseClient->generatePaymentQR(m_paymentAmount, m_paymentContent);
    }
}

void AuthDialog::updatePaymentUI()
{

    if (!paymentUI) return;

    // Update payment content
    paymentUI->contentValue->setText(m_paymentContent);

    // Update price (will be loaded from config)
    paymentUI->priceLabel->setText(QString("Giá: %1 VND").arg(QLocale().toString(m_paymentAmount)));

    // Reset button states - buttons removed from UI
    // paymentUI->checkPaymentButton->setText("Kiểm tra thanh toán"); // Button removed
    // paymentUI->checkPaymentButton->setEnabled(true); // Button removed
    paymentUI->statusLabel->setText("Quét mã hoặc nhập đúng thông tin để thanh toán");
}

void AuthDialog::startPaymentMonitoring()
{
    std::cout << "[PAYMENT] ===== STARTING PAYMENT MONITORING =====" << std::endl;
    std::cout << "[PAYMENT] Content: " << m_paymentContent.toStdString() << std::endl;
    std::cout << "[PAYMENT] Amount: " << m_paymentAmount << std::endl;

    // Start timer to check payment every 3 seconds for faster response
    m_paymentCheckTimer->start(3000); // 3 seconds
    std::cout << "[PAYMENT] Payment monitoring started (3 second intervals)" << std::endl;

}

void AuthDialog::stopPaymentMonitoring()
{
    std::cout << "[PAYMENT] ===== STOPPING PAYMENT MONITORING =====" << std::endl;

    if (m_paymentCheckTimer->isActive()) {
        m_paymentCheckTimer->stop();
        std::cout << "[PAYMENT] Payment timer stopped successfully" << std::endl;
    } else {
        std::cout << "[PAYMENT] Payment timer was already stopped" << std::endl;
    }

    // Reset transaction data
    m_currentTransactionId.clear();
    m_paymentContent.clear();
    std::cout << "[PAYMENT] Transaction data cleared" << std::endl;
}

void AuthDialog::checkPaymentStatus()
{
    std::cout << "[PAYMENT] ===== CHECKING PAYMENT STATUS =====" << std::endl;
    std::cout << "[PAYMENT] Time: " << QDateTime::currentDateTime().toString().toStdString() << std::endl;

    if (!m_supabaseClient || m_paymentContent.isEmpty()) {
        std::cout << "[PAYMENT] ERROR: Missing supabase client or payment content" << std::endl;
        std::cout << "[PAYMENT] SupabaseClient: " << (m_supabaseClient ? "OK" : "NULL") << std::endl;
        std::cout << "[PAYMENT] Content: " << m_paymentContent.toStdString() << std::endl;
        return;
    }

    std::cout << "[PAYMENT] Requesting payment check from SupabaseClient..." << std::endl;
    // Request payment status check from SupabaseClient with QR creation time
    m_supabaseClient->checkPaymentStatus(m_paymentContent, m_paymentAmount, m_qrCreationTime);
}

void AuthDialog::onPaymentSuccess()
{

    // Stop monitoring
    stopPaymentMonitoring();

    // Update user data to pro (lowercase for consistency)
    m_userData.status = "pro";

    // IMMEDIATE CACHE UPDATE: Save updated PRO status to cache immediately
    if (m_supabaseClient) {
        m_supabaseClient->saveAuthToken(m_userData);
    }

    // Update user's last app version on payment success (account upgrade)
    if (m_userData.id > 0 && m_supabaseClient) {
        m_supabaseClient->updateUserLastVersion(m_userData.id);
    }

    // Update UI briefly
    if (paymentUI) {
        paymentUI->statusLabel->setText("✅ Thanh toán thành công!");
    }

    // No popup message - direct transition to account info

    // RESUME ALL MONITORING after payment success
    if (m_supabaseClient) {
        m_supabaseClient->resumeAllMonitoring();
    }

    // RESUME PostAuthManager timers and disable payment mode
    MainWindow *mainWindow = qobject_cast<MainWindow*>(parent());
    if (mainWindow) {
        mainWindow->resumePostAuthManager();
        mainWindow->setPaymentMode(false);
    }

    // Switch back to account form and refresh UI with updated status
    switchToAccountInfo();  // This method includes both form switch AND UI refresh

    // Emit signal to update main window
    emit loginSuccessful(m_userData);
}

void AuthDialog::onPaymentTimeout()
{

    // Stop monitoring
    stopPaymentMonitoring();

    // Update UI
    if (paymentUI) {
        paymentUI->statusLabel->setText("⏰ Hết thời gian chờ thanh toán");
        // paymentUI->checkPaymentButton->setText("Thử lại"); // Button removed
        // paymentUI->checkPaymentButton->setEnabled(true); // Button removed
    }

    QMessageBox::warning(this, "Hết thời gian", "Đã hết thời gian chờ thanh toán.\nVui lòng thử lại.");
}

// Register form session-only memory methods (no persistent storage)
void AuthDialog::saveRegisterFormDataToMemory()
{

    // Only save if register form exists and has data
    if (!isFormCreated(FormState::REGISTER) || !registerUI) {
        return;
    }

    // Save all register form fields to memory (no QSettings/Registry)
    m_registerFormMemory.fullName = registerUI->fullNameEdit ? registerUI->fullNameEdit->text().trimmed() : "";
    m_registerFormMemory.email = registerUI->emailEdit ? registerUI->emailEdit->text().trimmed() : "";
    m_registerFormMemory.phone = registerUI->phoneEdit ? registerUI->phoneEdit->text().trimmed() : "";
    m_registerFormMemory.password = registerUI->passwordEdit ? registerUI->passwordEdit->text() : "";

    // Form data saved to memory (session-only)

}

void AuthDialog::loadRegisterFormDataFromMemory()
{

    // Only load if register form exists
    if (!isFormCreated(FormState::REGISTER) || !registerUI) {
        return;
    }

    // Load data from memory (no QSettings/Registry)
    QString fullName = m_registerFormMemory.fullName;
    QString email = m_registerFormMemory.email;
    QString phone = m_registerFormMemory.phone;
    QString password = m_registerFormMemory.password;

    // Restore to form fields from memory
    if (registerUI->fullNameEdit) {
        registerUI->fullNameEdit->setText(fullName);
    }
    if (registerUI->emailEdit) {
        registerUI->emailEdit->setText(email);
    }
    if (registerUI->phoneEdit) {
        registerUI->phoneEdit->setText(phone);
    }
    if (registerUI->passwordEdit) {
        registerUI->passwordEdit->setText(password);
    }

    // Form data loaded from memory (session-only)

}

void AuthDialog::clearRegisterFormMemory()
{
    // Clear register form memory data
    m_registerFormMemory.clear();

    // Register form memory cleared
}

void AuthDialog::clearRegisterFormOnDialogClose()
{
    // Clear both register form fields AND memory when dialog is closed

    // Clear form fields
    if (isFormCreated(FormState::REGISTER) && registerUI) {
        if (registerUI->fullNameEdit) registerUI->fullNameEdit->clear();
        if (registerUI->emailEdit) registerUI->emailEdit->clear();
        if (registerUI->phoneEdit) registerUI->phoneEdit->clear();
        if (registerUI->passwordEdit) registerUI->passwordEdit->clear();
    }

    // Clear memory
    clearRegisterFormMemory();

    // Register form completely cleared on dialog close
}

// Unified registration helper methods
void AuthDialog::updateAccountInfoWithUserData(const UserData &userData)
{
    if (!accountUI) {
        return;
    }

    // Update account form with user data (extracted from onGoogleAccountCreated)
    accountUI->nameValue->setText(userData.fullName);
    accountUI->emailValue->setText(userData.email);
    accountUI->phoneValue->setText(userData.phone);

    // Display subscription status with full trial calculation
    QString statusText = "Dùng thử"; // Default
    bool showUpgradeButton = false;

    if (userData.status == "pro") {
        statusText = "PRO";  // Display uppercase
        QString accentColor = ThemeManager::instance()->getAccentButtonColor().name();
        accountUI->statusValue->setStyleSheet(QString("font-weight: bold; color: %1;").arg(accentColor));  // Centralized accent color (Phase 3.3)
        showUpgradeButton = false;
    } else if (userData.status == "trial") {
        statusText = "Dùng thử";
        accountUI->statusValue->setStyleSheet("color: #0078d4; font-weight: bold;"); // Màu xanh giống tab button cho "Dùng thử"
        showUpgradeButton = true;

        // UNIFIED TRIAL TIME: Use signal system instead of duplicate calculation
        if (!userData.trialStartTimestamp.isEmpty()) {
            statusText = "Dùng thử";  // Default status (will be updated by signal if expired)

            // Set placeholder until signal updates with real data
            if (accountUI->trialTimeValue) {
                accountUI->trialTimeValue->setText("Đang tải...");
            }

            // Trigger immediate trial time calculation and database update
            if (m_supabaseClient && userData.id > 0) {
                m_supabaseClient->updateTrialTimeForUser(userData.id, userData.trialStartTimestamp);
            }
        } else {
            // Handle case when trialStartTimestamp is empty
            statusText = "Dùng thử";  // Default status
            if (accountUI->trialTimeValue) {
                accountUI->trialTimeValue->setText("-");
            }
        }
    }

    accountUI->statusValue->setText(statusText);
    accountUI->upgradeButton->setVisible(showUpgradeButton);

    // PRO ACCOUNTS: Always hide trial time fields for PRO users
    if (accountUI->trialTimeLabel && accountUI->trialTimeValue) {
        if (userData.status == "pro") {
            // PRO accounts never show trial time
            accountUI->trialTimeLabel->setVisible(false);
            accountUI->trialTimeValue->setVisible(false);
        } else {
            // Trial accounts show trial time based on upgrade button visibility
            accountUI->trialTimeLabel->setVisible(showUpgradeButton);
            accountUI->trialTimeValue->setVisible(showUpgradeButton);
        }
    }

}

void AuthDialog::emitRegistrationSuccessfulSignal(const UserData &userData, PostAuthManager::AuthType authType)
{
    // DIRECT IconManager call for immediate icon update
    if (parent()) {
        MainWindow* mainWindow = qobject_cast<MainWindow*>(parent());
        if (mainWindow && mainWindow->getIconManager()) {
            mainWindow->getIconManager()->setLoginIcon(userData);
        } else {
        }
    } else {
    }

    // Ensure MainWindow connections before signal emission
    ensureMainWindowConnections();

    // Emit registration successful signal with AuthType
    emit registrationSuccessful(userData, authType);
}

void AuthDialog::completeNormalRegistrationFlow(const UserData &userData)
{

    // Update trial_time_remaining for Normal registration (now with fresh data)
    if (userData.status == "trial" && !userData.trialStartTimestamp.isEmpty() && m_supabaseClient) {
        m_supabaseClient->updateTrialTimeForUser(userData.id, userData.trialStartTimestamp);
    }

    // Switch to account info and emit registration signal (same as Google flow)

    // Switch to account info
    switchToForm(FormState::ACCOUNT_INFO);
    updateAccountInfoWithUserData(userData);

    // CRITICAL: Only emit registration signal if not already emitted (prevent duplicate device registration)
    if (!m_registrationSignalEmitted) {
        m_registrationSignalEmitted = true;

        // FIX: Resume monitoring after successful registration
        if (m_supabaseClient) {
            m_supabaseClient->resumeAllMonitoring();
        }

        // Emit registration successful signal for PostAuthManager (unified with Google)
        emitRegistrationSuccessfulSignal(userData, PostAuthManager::REGISTER);
    } else {
    }
}

void AuthDialog::onTrialTimeUpdated(qint64 secondsLeft)
{
    // UNIFIED TRIAL TIME: This is the ONLY place that updates trial time UI
    // Called from database timer updates to ensure UI-DB synchronization


    // Update UI if account info form is currently visible (remove trial status restriction for reset detection)
    if (m_currentState == FormState::ACCOUNT_INFO && accountUI &&
        !m_userData.email.isEmpty()) {


        // Update trial time display (works for both active and expired trials)
        if (accountUI->trialTimeValue) {
            if (secondsLeft > 0) {
                // CÒN trial: Hiển thị thời gian còn lại
                QString timeText = m_supabaseClient ? m_supabaseClient->formatSecondsToText(secondsLeft) : "N/A";
                accountUI->trialTimeValue->setText(timeText);
                accountUI->trialTimeValue->setStyleSheet(""); // Clear loading styling

                // Hiển thị dòng "Thời gian còn lại"
                if (accountUI->trialTimeLabel) {
                    accountUI->trialTimeLabel->setVisible(true);
                    accountUI->trialTimeValue->setVisible(true);
                }

                // Update status to "Dùng thử" for active trial
                if (accountUI->statusValue) {
                    accountUI->statusValue->setText("Dùng thử");
                    accountUI->statusValue->setStyleSheet("color: #0078d4; font-weight: bold;"); // Màu xanh giống tab button
                }

                // Hiển thị upgrade button cho trial account
                if (accountUI->upgradeButton) {
                    accountUI->upgradeButton->setVisible(true);
                }

            } else {
                // HẾT trial: Ẩn dòng "Thời gian còn lại"
                if (accountUI->trialTimeLabel) {
                    accountUI->trialTimeLabel->setVisible(false);
                    accountUI->trialTimeValue->setVisible(false);
                }

                // Update status text to "Hết dùng thử" với màu đỏ
                if (accountUI->statusValue) {
                    accountUI->statusValue->setText("Hết dùng thử");
                    accountUI->statusValue->setStyleSheet("color: #e81123; font-weight: bold;");
                }

                // Vẫn hiển thị upgrade button cho expired trial
                if (accountUI->upgradeButton) {
                    accountUI->upgradeButton->setVisible(true);
                }
            }
        }

        // Xử lý PRO account: Cần check m_userData.status để biết có phải PRO không
        if (m_userData.status == "pro") {
            if (accountUI->statusValue) {
                accountUI->statusValue->setText("PRO");
                QString accentColor = ThemeManager::instance()->getAccentButtonColor().name();
                accountUI->statusValue->setStyleSheet(QString("font-weight: bold; color: %1;").arg(accentColor));
            }

            // Ẩn trial time và upgrade button cho PRO
            if (accountUI->trialTimeLabel && accountUI->trialTimeValue) {
                accountUI->trialTimeLabel->setVisible(false);
                accountUI->trialTimeValue->setVisible(false);
            }
            if (accountUI->upgradeButton) {
                accountUI->upgradeButton->setVisible(false);
            }
        }
    } else {
    }
}

void AuthDialog::setupAboutForm()
{
    if (isFormCreated(FormState::ABOUT)) {
        return;
    }


    try {
        // Create form widget
        aboutForm = new QWidget();
        if (!aboutForm) {
            return;
        }

        aboutUI->setupUi(aboutForm);

        // Add to stacked widget
        int aboutIndex = ui->stackedWidget->addWidget(aboutForm);

        // Apply custom styling for About dialog elements
        applyAboutFormStyling();

    } catch (const std::exception& e) {
    } catch (...) {
    }
}

void AuthDialog::applyAboutFormStyling()
{
    if (!aboutUI || !aboutForm) {
        return;
    }

    // Apply centralized accent color to app name/version (Phase 3.3)
    QString accentColor = ThemeManager::instance()->getAccentButtonColor().name();
    if (aboutUI->appNameLabel) {
        aboutUI->appNameLabel->setStyleSheet(QString("font-weight: bold; color: %1;").arg(accentColor));
    }

    // Apply centralized accent color to email in contact label
    if (aboutUI->contactLabel) {
        QString contactText = aboutUI->contactLabel->text();
        // Make email accent color like app name/version
        contactText.replace("aiautotool@gmail.com",
                           QString("<span style='color: %1;'>aiautotool@gmail.com</span>").arg(accentColor));
        aboutUI->contactLabel->setText(contactText);
        aboutUI->contactLabel->setTextFormat(Qt::RichText);
    }

    // Apply green color and bold to features header only - "✨ Tính năng chính" line
    if (aboutUI->featuresLabel) {
        // Use green color (#4CAF50) and bold for header, keep content in default color with proper line breaks
        QString featuresText = aboutUI->featuresLabel->text();

        // Split text into header and content
        QStringList lines = featuresText.split('\n');
        if (!lines.isEmpty()) {
            // First line is header "✨ Tính năng chính:" - make it green and bold
            QString styledText = QString("<span style='color: #4CAF50; font-weight: bold;'>%1</span>").arg(lines[0]);

            // Add remaining lines with default color and proper line breaks
            for (int i = 1; i < lines.size(); i++) {
                if (!lines[i].trimmed().isEmpty()) {
                    styledText += "<br>" + lines[i];  // Use <br> for HTML line breaks
                }
            }

            // Enable rich text to support HTML formatting
            aboutUI->featuresLabel->setTextFormat(Qt::RichText);
            aboutUI->featuresLabel->setText(styledText);
        }
    }



}

void AuthDialog::setWindowTitleByContext(LoginContext context)
{
    switch (context) {
        case LoginContext::MANUAL:
            setWindowTitle("Đăng nhập");
            break;
        case LoginContext::REMINDER:
            setWindowTitle("Đăng nhập để sử dụng");
            break;
        case LoginContext::MANDATORY:
            setWindowTitle("Đăng nhập để sử dụng");
            break;
    }
}




