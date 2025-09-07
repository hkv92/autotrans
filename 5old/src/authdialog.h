#ifndef AUTHDIALOG_H
#define AUTHDIALOG_H

#include <QDialog>
#include <QMouseEvent>
#include <QCloseEvent>
#include <QPoint>
#include <QTimer>
#include <QDateTime>
#include <QRegularExpressionValidator>
#include <QMessageBox>
#include <QSet>
#include <QHash>
#include <functional>
#include <memory>
#include <QScopedPointer>
#include "userdata.h"
#include "postauthmanager.h"

QT_BEGIN_NAMESPACE
class QLineEdit;
class QPushButton;
class QTabWidget;
class QLabel;
class QTimer;
class QNetworkAccessManager;
class QNetworkReply;
class QOAuth2AuthorizationCodeFlow;
class QOAuthHttpServerReplyHandler;
QT_END_NAMESPACE

class SupabaseClient;

namespace Ui {
class AuthContainer;
class LoginForm;
class RegisterForm;
class ForgotForm;
class VerifyForm;
class ResetForm;
class AccountForm;
class EditForm;
class PasswordConfirmForm;
class GoogleCompleteForm;
class AuthPayment;
class AboutForm;
}

// UserData struct is now defined in userdata.h

enum class FormState {
    LOGIN,
    REGISTER,
    FORGOT_PASSWORD,
    VERIFY_OTP,
    RESET_PASSWORD,
    ACCOUNT_INFO,
    EDIT_PROFILE,
    PASSWORD_CONFIRM,
    GOOGLE_COMPLETE_INFO,
    PAYMENT,
    ABOUT
};

// Login context for conditional dialog titles
enum class LoginContext {
    MANUAL,     // User click login button → "Đăng nhập"
    REMINDER,   // Timer 10s reminder → "Đăng nhập để sử dụng"
    MANDATORY   // App startup required → "Đăng nhập để sử dụng"
};

// ================================
// NEW: CENTRALIZED TIMER MANAGEMENT (Phase 4 Optimization)
// ================================
class TimerManager {
public:
    enum TimerType {
        FIELD_CLEAR,        // Clear sensitive fields (password, OTP)
        UI_REFRESH,         // UI refresh operations
        FOCUS_SET,          // Focus management
        VERIFICATION,       // Final verification steps
        FORM_TRANSITION     // Form switching delays
    };

    TimerManager(QObject* parent = nullptr);
    ~TimerManager();

    void scheduleOperation(TimerType type, std::function<void()> operation, int delayMs = 0);
    void cancelOperation(TimerType type);
    void cancelAll();

    // Convenience methods for common operations
    void scheduleFieldClear(std::function<void()> operation) { scheduleOperation(FIELD_CLEAR, operation, 0); }
    void scheduleUIRefresh(std::function<void()> operation) { scheduleOperation(UI_REFRESH, operation, 100); }
    void scheduleFocusSet(std::function<void()> operation) { scheduleOperation(FOCUS_SET, operation, 100); }
    void scheduleVerification(std::function<void()> operation) { scheduleOperation(VERIFICATION, operation, 200); }

private:
    QHash<TimerType, QTimer*> m_timers;
    QObject* m_parent;
};

// ================================
// NEW: CENTRALIZED ERROR HANDLING (Phase 4 Optimization)
// ================================
class ErrorHandler {
public:
    enum ErrorType {
        VALIDATION,         // Form validation errors
        NETWORK,           // Network/API errors
        AUTH,              // Authentication errors
        SYSTEM             // System/internal errors
    };

    static void showError(ErrorType type, const QString& message, QWidget* parent = nullptr);
    static void showFieldError(const QString& message, QWidget* field, QWidget* parent = nullptr);
    static QString getLocalizedMessage(const QString& errorCode);
    static QString formatErrorMessage(ErrorType type, const QString& message);

private:
    static QString getErrorTitle(ErrorType type);
    static QMessageBox::Icon getErrorIcon(ErrorType type);
};

// ================================
// NEW: CENTRALIZED RESOURCE MANAGEMENT (Phase 5 Optimization)
// ================================
class ResourceManager {
public:
    ResourceManager() = default;
    ~ResourceManager();

    // UI Resource management
    template<typename T>
    void registerUI(T*& uiPtr, const QString& name) {
        if (uiPtr) {
            m_uiResources[name] = static_cast<QObject*>(uiPtr);
            qDebug() << "[ResourceManager] Registered UI:" << name;
        }
    }

    template<typename T>
    void registerWidget(T*& widgetPtr, const QString& name) {
        if (widgetPtr) {
            m_widgetResources[name] = static_cast<QWidget*>(widgetPtr);
            qDebug() << "[ResourceManager] Registered Widget:" << name;
        }
    }

    void cleanup();
    void cleanupUI();
    void cleanupWidgets();

    // Resource tracking
    int getUICount() const { return m_uiResources.size(); }
    int getWidgetCount() const { return m_widgetResources.size(); }
    QStringList getResourceNames() const;

private:
    QHash<QString, QObject*> m_uiResources;
    QHash<QString, QWidget*> m_widgetResources;
};

class AuthDialog : public QDialog
{
    Q_OBJECT

public:
    explicit AuthDialog(QWidget *parent = nullptr, LoginContext context = LoginContext::MANUAL);
    ~AuthDialog();

    // Public methods for external access
    void setUserData(const UserData &userData);
    void switchToAccountInfo();
    void switchToPaymentForm();  // Public method to switch to payment form
    void switchToAboutInfo();    // Public method to switch to about form
    bool isLoggedIn() const;
    void reject() override;

signals:
    void loginSuccessful(const UserData &userData);
    void registrationSuccessful(const UserData &userData, PostAuthManager::AuthType authType);
    void verificationCompleted(const UserData &userData);
    void logoutRequested();

public slots:
    // UNIFIED TRIAL TIME: Make onTrialTimeUpdated public for MainWindow forwarding
    void onTrialTimeUpdated(qint64 secondsLeft);

private slots:
    // Form switching slots
    void switchToLogin();
    void switchToRegister();
    void switchToForgotPassword();
    void switchToVerifyOTP();
    void switchToResetPassword();

    // Login form slots
    void onLoginClicked();
    void onLoginShowPasswordClicked();
    void onLoginFieldsChanged();

    // Register form slots
    void onRegisterClicked();
    void onRegisterShowPasswordClicked();

    // Forgot form slots
    void onForgotSendClicked();

    // Verify form slots
    void onVerifyOtpChanged();
    void onVerifyBackClicked();
    void onVerifyResendClicked();
    void onVerifyCompleted();

    // Reset form slots
    void onResetClicked();

    // Edit form slots
    void onEditSaveClicked();
    void onEditBackClicked();
    void onEditShowPasswordClicked();
    void onEditFieldChanged();

    // Password confirm form slots
    void onPasswordConfirmClicked();
    void onPasswordConfirmBackClicked();
    void onPasswordConfirmShowPasswordClicked();

    // Google complete form slots
    void onGoogleCompleteClicked();
    void onGoogleCompleteBackClicked();
    void onGoogleCompleteShowPasswordClicked();

    // Password confirm flow handlers
    void onPasswordVerificationSuccess(const UserData &userData);
    void onPasswordVerificationFailed(const QString &errorMessage);
    void applyPendingChanges();
    void proceedWithEmailChange();

    // Account form slots
    void onLogoutClicked();
    void onEditProfileClicked();
    void onUpgradeToProClicked();

    // Payment form slots
    // void onCheckPaymentClicked(); // Removed - button no longer exists
    // void onPaymentCancelClicked(); // Removed - button no longer exists
    void switchToPayment();

    // ================================
    // GOOGLE OAUTH SLOTS
    // ================================
    void onGoogleLoginClicked();
    void onGoogleAuthGranted();
    void onGoogleAuthError(const QString &error, const QString &errorDescription, const QUrl &uri);
    void onGoogleUserExists(const UserData &userData);
    void onGoogleUserNotExists(const QString &email, const QString &fullName);
    void onGoogleAccountLimitExceeded(const QString &email, const QString &fullName);
    // REMOVED: onGoogleAccountCreated - merged into unified onSupabaseRegisterSuccess

private:
    // Window title management
    void setWindowTitleByContext(LoginContext context);

    Ui::AuthContainer *ui;

    // Form UI instances
    Ui::LoginForm *loginUI;
    Ui::RegisterForm *registerUI;
    Ui::ForgotForm *forgotUI;
    Ui::VerifyForm *verifyUI;
    Ui::ResetForm *resetUI;
    Ui::AccountForm *accountUI;
    Ui::EditForm *editUI;
    Ui::PasswordConfirmForm *passwordConfirmUI;
    Ui::GoogleCompleteForm *googleCompleteUI;
    Ui::AuthPayment *paymentUI;
    Ui::AboutForm *aboutUI;

    // Form widgets
    QWidget *loginForm;
    QWidget *registerForm;
    QWidget *forgotForm;
    QWidget *verifyForm;
    QWidget *resetForm;
    QWidget *accountForm;
    QWidget *editForm;
    QWidget *passwordConfirmForm;
    QWidget *googleCompleteForm;
    QWidget *paymentForm;
    QWidget *aboutForm;

    // Current state
    FormState m_currentState;
    UserData m_userData;
    QTimer *m_resendTimer;
    int m_resendCountdown;

    // Authentication & Database
    SupabaseClient *m_supabaseClient;

    // Password visibility state
    bool m_loginPasswordVisible;
    bool m_registerPasswordVisible;
    bool m_editPasswordVisible;
    bool m_passwordConfirmVisible;
    bool m_googleCompletePasswordVisible;

    // Google OAuth Components
    QOAuth2AuthorizationCodeFlow *m_googleOAuth;
    QNetworkAccessManager *m_networkManager;
    QOAuthHttpServerReplyHandler *m_replyHandler;
    QString m_googleUserEmail;
    QString m_googleUserName;

    // Payment Components
    QTimer *m_paymentCheckTimer;
    QString m_currentTransactionId;
    QString m_paymentContent;
    int m_paymentAmount;
    QDateTime m_qrCreationTime;  // Track when QR code was created for precise payment filtering
    bool m_paymentProcessed;     // Flag to prevent duplicate payment processing

    // UI setup
    void setupUI();
    void setupForms();
    void setupConnections();
    void setupSupabaseConnections();
    void setupTheme();
    void updateIconSizes();
    void loadFormUI();

    // Lazy loading methods
    void ensureFormCreated(FormState state);
    void setupLoginForm();
    void setupRegisterForm();
    void setupForgotForm();
    void setupVerifyForm();
    void setupResetForm();
    void setupAccountForm();
    void setupEditForm();
    void setupPasswordConfirmForm();
    void setupGoogleCompleteForm();
    void setupPaymentForm();
    void setupAboutForm();
    void applyAboutFormStyling();

    // Form creation flags - REPLACED: Now using QSet-based management
    // bool loginFormCreated;        // → m_createdForms.contains(FormState::LOGIN)
    // bool registerFormCreated;     // → m_createdForms.contains(FormState::REGISTER)
    // bool forgotFormCreated;       // → m_createdForms.contains(FormState::FORGOT_PASSWORD)
    // bool verifyFormCreated;       // → m_createdForms.contains(FormState::VERIFY_OTP)
    // bool resetFormCreated;        // → m_createdForms.contains(FormState::RESET_PASSWORD)
    // bool accountFormCreated;      // → m_createdForms.contains(FormState::ACCOUNT_INFO)
    // bool editFormCreated;         // → m_createdForms.contains(FormState::EDIT_PROFILE)
    // bool passwordConfirmFormCreated; // → m_createdForms.contains(FormState::PASSWORD_CONFIRM)

    // NEW: QSet-based form management (cleaner and more maintainable)
    QSet<FormState> m_createdForms;

    // NEW: Centralized management systems (Phase 4 & 5)
    QScopedPointer<TimerManager> m_timerManager;
    QScopedPointer<ResourceManager> m_resourceManager;

    // Safety flag to prevent callbacks during destruction
    bool m_isDestroying = false;

    // ================================
    // NEW: CENTRALIZED VALIDATION SYSTEM (Phase 3 Optimization)
    // ================================
    struct FormValidator {
        struct ValidationResult {
            bool isValid = false;
            QString errorMessage;
            QWidget* focusWidget = nullptr;

            ValidationResult() = default;
            ValidationResult(bool valid, const QString& message = "", QWidget* widget = nullptr)
                : isValid(valid), errorMessage(message), focusWidget(widget) {}
        };

        // Individual field validators
        static ValidationResult validateEmail(const QString& email);
        static ValidationResult validatePassword(const QString& password);
        static ValidationResult validatePhone(const QString& phone);
        static ValidationResult validateFullName(const QString& name);

        // Form validators
        static ValidationResult validateLoginData(const QString& email, const QString& password);
        static ValidationResult validateRegisterData(const QString& fullName, const QString& email,
                                                   const QString& password, const QString& phone);
        static ValidationResult validateEditData(const QString& fullName, const QString& email,
                                               const QString& phone, const QString& newPassword);

        // Utility methods
        static QString processPhoneNumber(const QString& rawPhone);
        static bool isValidEmailDomain(const QString& email);
    };



    // Form switching
    void switchToForm(FormState state);
    void updateWindowTitle();

    // NEW: Form management helper methods
    bool isFormCreated(FormState state) const { return m_createdForms.contains(state); }
    void markFormCreated(FormState state) { m_createdForms.insert(state); }
    void clearFormCreated(FormState state) { m_createdForms.remove(state); }
    int getCreatedFormsCount() const { return m_createdForms.size(); }
    QStringList getCreatedFormsList() const;

    // Validation
    bool validateLoginForm();
    bool validateRegisterForm();
    bool validateForgotForm();
    bool validateVerifyForm();
    bool validateResetForm();
    bool validateEditForm();
    bool validateGoogleCompleteForm();
    void continueEditFormValidation(); // Continue validation after email check
    void continueRegisterFormValidation(); // Continue validation after email check
    bool isValidEmail(const QString &email);
    bool isValidPassword(const QString &password);
    bool isValidPhone(const QString &phone);
    QString processPhoneNumber(const QString &phone);

    // OTP handling like 1old
    void setupOtpInputs();
    void handleOtpInput(int index);
    void handleOtpPaste(const QString &text);
    void clearOtpInputs();  // DEPRECATED - redirects to clearAllFormFields()
    QString getOtpCode();
    void startResendTimer();
    void updateResendButton();
    void startResendCountdown();  // Like 1old countdown timer

    // Enhanced OTP handling like 1old
    void handleOtpTextChanged(const QString &text, int index);
    void autoVerifyOtp();
    void focusFirstOtpInput();
    bool isOtpComplete();
    void showOtpError(const QString &message);
    void handleOtpPaste(const QString &text, int startIndex);
    void updateResendCountdown();

    // Step 3: Auto-submit methods like 1old
    bool checkAllOtpFilled();
    QString getFullOtpCode();

    // Step 4: Paste support like 1old
    void handleOtpPaste();

    // Step 5: Enhanced auto-submit
    void checkAndAutoSubmit();
    void clearOtpFields();  // Keep for special OTP resend logic

    // NEW: Comprehensive form clearing system (Phương án 3)
    void clearAllFormFields();
    void resetAllFormStates();
    void resetAllUIStates();

    // OPTIMIZED: Centralized cleanup method
    void performCriticalCleanup();

    // NEW: Safe form validation triggering
    void triggerFormValidation(FormState state);

    // NEW: Pre-fill edit form with current user data
    void prefillEditFormData();

    // Signal connection management for reliable MainWindow communication
    void ensureMainWindowConnections();

    // Supabase authentication slots
    void onSupabaseLoginSuccess(const UserData &userData);
    void onSupabaseLoginFailed(const QString &errorMessage);
    void onSupabaseRegisterSuccess(const UserData &userData);
    void onSupabaseRegisterFailed(const QString &errorMessage);
    void onSupabaseOTPVerifySuccess(const UserData &userData);
    void onSupabaseOTPVerifyFailed(const QString &errorMessage);
    void onSupabaseOTPSentSuccess(const UserData &userData);
    void onSupabaseOTPSentFailed(const QString &errorMessage);

    // REMOVED: Trial time update slot - moved to public slots for MainWindow access
    // void onTrialTimeUpdated(qint64 secondsLeft);

    // Forgot password signal handlers
    void onPasswordResetSent(const QString &message, const UserData &userData);
    void onPasswordResetFailed(const QString &errorMessage);

    // Profile update signal handlers
    void onProfileUpdateSuccessful(const UserData &userData);
    void onProfileUpdateFailed(const QString &errorMessage);

    // Email validation signal handlers
    void onEmailExists(const QString &email);
    void onEmailAvailable(const QString &email);
    void onEmailCheckFailed(const QString &email, const QString &errorMessage);

    // Email change OTP signal handlers
    void onEmailChangeOTPSent(const UserData &userData);
    void onEmailChangeOTPFailed(const QString &errorMessage);

    // Form data persistence
    void saveFormData();
    void loadFormData();

    // Register form session-only memory (no persistent storage)
    void saveRegisterFormDataToMemory();
    void loadRegisterFormDataFromMemory();
    void clearRegisterFormMemory();
    void clearRegisterFormOnDialogClose();

    // Password encoding/decoding for security
    QString encodePassword(const QString &password);
    QString decodePassword(const QString &encodedPassword);

    // UI helpers
    void showMessage(const QString &title, const QString &message);
    void setButtonLoading(QPushButton *button, bool loading, const QString &normalText);
    void resetForms();
    void focusFirstField();
    void applyFormStyling();

    // ================================
    // GOOGLE OAUTH METHODS
    // ================================
    void setupGoogleOAuth();
    void getUserInfoFromGoogle();
    void exchangeCodeForTokens(const QString &authCode);
    void checkGoogleUserAndProceed(const QString &email, const QString &name);
    void showGoogleCompleteForm(const QString &email, const QString &name);

    // ================================
    // PAYMENT METHODS
    // ================================
    void initializePayment();
    void generatePaymentQR();
    void startPaymentMonitoring();
    void stopPaymentMonitoring();
    void checkPaymentStatus();
    void onPaymentSuccess();
    void onPaymentTimeout();
    void updatePaymentUI();

    // Unified registration helper methods
    void updateAccountInfoWithUserData(const UserData &userData);
    void emitRegistrationSuccessfulSignal(const UserData &userData, PostAuthManager::AuthType authType);
    void completeNormalRegistrationFlow(const UserData &userData);


private:
    // OTP handling variables like 1old
    QList<QLineEdit*> otpInputs;
    QTimer *autoVerifyTimer;
    // Timer variables already declared above as m_resendTimer and m_resendCountdown
    bool isVerifying;

    // Fresh data query tracking for normal registration
    bool m_waitingForFreshData;

    // Prevent duplicate registration signal emission
    bool m_registrationSignalEmitted;

    // Session-only register form data (memory storage)
    struct RegisterFormMemory {
        QString fullName;
        QString email;
        QString phone;
        QString password;

        void clear() {
            fullName.clear();
            email.clear();
            phone.clear();
            password.clear();
        }

        bool isEmpty() const {
            return fullName.isEmpty() && email.isEmpty() && phone.isEmpty() && password.isEmpty();
        }
    } m_registerFormMemory;

    // Forgot password flow
    QString m_forgotPasswordEmail;

    // Pending edit data (for password confirmation flow) - REMOVED: Now using m_authContext.pending
    // QString m_pendingFullName;     // → m_authContext.pending.fullName
    // QString m_pendingEmail;        // → m_authContext.pending.email
    // QString m_pendingPhone;        // → m_authContext.pending.phone
    // QString m_pendingNewPassword;  // → m_authContext.pending.password
    // bool m_hasEmailChange;         // → m_authContext.hasEmailChange()

    // Boolean flags to track verify form source (like 1old) - PARTIALLY REMOVED: Using m_authContext
    bool isVerifyFromRegister = false;        // Still needed for register flow
    bool isVerifyFromForgotPassword = false;  // Still needed for forgot password flow
    // bool isPasswordConfirmFlow = false;    // → m_authContext.needsPasswordConfirm()
    // bool isVerifyFromEmailChange = false;  // → m_authContext.currentFlow == EMAIL_CHANGE

    // ================================
    // NEW: UNIFIED AUTH CONTEXT (State Management Optimization)
    // ================================
    struct AuthContext {
        enum FlowType {
            NONE,           // Không có flow nào đang chạy
            LOGIN,          // Đang đăng nhập
            REGISTER,       // Đang đăng ký
            FORGOT_PASSWORD,// Quên mật khẩu
            PROFILE_EDIT,   // Sửa thông tin (không đổi email)
            EMAIL_CHANGE,   // Sửa thông tin có đổi email
            PASSWORD_CHANGE // Chỉ đổi mật khẩu
        };

        FlowType currentFlow = NONE;

        // Dữ liệu đang chờ xử lý
        struct PendingData {
            QString fullName, email, phone, password;
            void clear() { fullName = email = phone = password = ""; }
        } pending;

        // Trạng thái xác thực
        struct VerificationState {
            bool passwordConfirmed = false;
            bool otpVerified = false;
            void reset() { passwordConfirmed = otpVerified = false; }
        } verification;

        // Utility methods for cleaner logic
        bool needsPasswordConfirm() const {
            return currentFlow == PROFILE_EDIT || currentFlow == EMAIL_CHANGE || currentFlow == PASSWORD_CHANGE;
        }

        bool needsOTP() const {
            return currentFlow == REGISTER || currentFlow == EMAIL_CHANGE || currentFlow == FORGOT_PASSWORD;
        }

        bool hasEmailChange() const {
            return currentFlow == EMAIL_CHANGE;
        }

        void reset() {
            currentFlow = NONE;
            pending.clear();
            verification.reset();
        }

        QString getFlowName() const {
            switch (currentFlow) {
                case NONE: return "NONE";
                case LOGIN: return "LOGIN";
                case REGISTER: return "REGISTER";
                case FORGOT_PASSWORD: return "FORGOT_PASSWORD";
                case PROFILE_EDIT: return "PROFILE_EDIT";
                case EMAIL_CHANGE: return "EMAIL_CHANGE";
                case PASSWORD_CHANGE: return "PASSWORD_CHANGE";
                default: return "UNKNOWN";
            }
        }
    } m_authContext;

protected:
    // Event filter for advanced OTP key handling like 1old
    bool eventFilter(QObject *obj, QEvent *event) override;
    bool handleOtpKeyPress(QKeyEvent *event, int index);
    void handleArrowKeyNavigation(int key, QObject *obj);
    void handleTabNavigation(QObject *obj);

    // Hide event for smooth field clearing (1old pattern)
    void hideEvent(QHideEvent *event) override;

    // CRITICAL: Close event to prevent SMTP crashes
    void closeEvent(QCloseEvent *event) override;
};

#endif // AUTHDIALOG_H
