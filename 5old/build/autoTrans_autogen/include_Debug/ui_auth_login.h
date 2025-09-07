/********************************************************************************
** Form generated from reading UI file 'auth_login.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_AUTH_LOGIN_H
#define UI_AUTH_LOGIN_H

#include <QtCore/QVariant>
#include <QtWidgets/QApplication>
#include <QtWidgets/QHBoxLayout>
#include <QtWidgets/QLabel>
#include <QtWidgets/QLineEdit>
#include <QtWidgets/QPushButton>
#include <QtWidgets/QSpacerItem>
#include <QtWidgets/QVBoxLayout>
#include <QtWidgets/QWidget>

QT_BEGIN_NAMESPACE

class Ui_LoginForm
{
public:
    QVBoxLayout *verticalLayout;
    QVBoxLayout *formLayout;
    QVBoxLayout *fieldsLayout;
    QHBoxLayout *emailContainer;
    QLineEdit *emailEdit;
    QVBoxLayout *passwordWithLinksGroup;
    QHBoxLayout *passwordContainer;
    QLineEdit *passwordEdit;
    QHBoxLayout *optionsContainer;
    QWidget *optionsWidget;
    QHBoxLayout *optionsLayout;
    QPushButton *forgotPasswordButton;
    QSpacerItem *optionsSpacer;
    QPushButton *showPasswordButton;
    QVBoxLayout *buttonContainer;
    QPushButton *loginButton;
    QPushButton *googleLoginButton;
    QHBoxLayout *switchContainer;
    QSpacerItem *switchLeftSpacer;
    QLabel *switchLabel;
    QPushButton *registerButton;
    QSpacerItem *switchRightSpacer;
    QSpacerItem *verticalSpacer;

    void setupUi(QWidget *LoginForm)
    {
        if (LoginForm->objectName().isEmpty())
            LoginForm->setObjectName("LoginForm");
        LoginForm->resize(320, 400);
        LoginForm->setMinimumSize(QSize(320, 400));
        LoginForm->setMaximumSize(QSize(320, 400));
        verticalLayout = new QVBoxLayout(LoginForm);
        verticalLayout->setSpacing(20);
        verticalLayout->setObjectName("verticalLayout");
        verticalLayout->setContentsMargins(20, 10, 20, 20);
        formLayout = new QVBoxLayout();
        formLayout->setSpacing(20);
        formLayout->setObjectName("formLayout");
        formLayout->setContentsMargins(12, 15, 12, 0);
        fieldsLayout = new QVBoxLayout();
        fieldsLayout->setSpacing(15);
        fieldsLayout->setObjectName("fieldsLayout");
        emailContainer = new QHBoxLayout();
        emailContainer->setObjectName("emailContainer");
        emailEdit = new QLineEdit(LoginForm);
        emailEdit->setObjectName("emailEdit");
        emailEdit->setMinimumSize(QSize(250, 0));

        emailContainer->addWidget(emailEdit);


        fieldsLayout->addLayout(emailContainer);

        passwordWithLinksGroup = new QVBoxLayout();
        passwordWithLinksGroup->setSpacing(8);
        passwordWithLinksGroup->setObjectName("passwordWithLinksGroup");
        passwordContainer = new QHBoxLayout();
        passwordContainer->setObjectName("passwordContainer");
        passwordEdit = new QLineEdit(LoginForm);
        passwordEdit->setObjectName("passwordEdit");
        passwordEdit->setMinimumSize(QSize(250, 0));
        passwordEdit->setEchoMode(QLineEdit::Password);

        passwordContainer->addWidget(passwordEdit);


        passwordWithLinksGroup->addLayout(passwordContainer);

        optionsContainer = new QHBoxLayout();
        optionsContainer->setObjectName("optionsContainer");
        optionsWidget = new QWidget(LoginForm);
        optionsWidget->setObjectName("optionsWidget");
        optionsWidget->setMinimumSize(QSize(250, 30));
        optionsLayout = new QHBoxLayout(optionsWidget);
        optionsLayout->setSpacing(10);
        optionsLayout->setObjectName("optionsLayout");
        optionsLayout->setContentsMargins(0, 0, 0, 0);
        forgotPasswordButton = new QPushButton(optionsWidget);
        forgotPasswordButton->setObjectName("forgotPasswordButton");
        forgotPasswordButton->setCursor(QCursor(Qt::CursorShape::PointingHandCursor));
        forgotPasswordButton->setFlat(true);

        optionsLayout->addWidget(forgotPasswordButton);

        optionsSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        optionsLayout->addItem(optionsSpacer);

        showPasswordButton = new QPushButton(optionsWidget);
        showPasswordButton->setObjectName("showPasswordButton");
        showPasswordButton->setCursor(QCursor(Qt::CursorShape::PointingHandCursor));
        showPasswordButton->setFlat(true);

        optionsLayout->addWidget(showPasswordButton);


        optionsContainer->addWidget(optionsWidget);


        passwordWithLinksGroup->addLayout(optionsContainer);


        fieldsLayout->addLayout(passwordWithLinksGroup);


        formLayout->addLayout(fieldsLayout);

        buttonContainer = new QVBoxLayout();
        buttonContainer->setSpacing(10);
        buttonContainer->setObjectName("buttonContainer");
        loginButton = new QPushButton(LoginForm);
        loginButton->setObjectName("loginButton");
        loginButton->setMinimumSize(QSize(250, 0));

        buttonContainer->addWidget(loginButton);

        googleLoginButton = new QPushButton(LoginForm);
        googleLoginButton->setObjectName("googleLoginButton");
        googleLoginButton->setMinimumSize(QSize(250, 0));
        QFont font;
        font.setBold(false);
        googleLoginButton->setFont(font);
        googleLoginButton->setIconSize(QSize(10, 10));

        buttonContainer->addWidget(googleLoginButton);


        formLayout->addLayout(buttonContainer);

        switchContainer = new QHBoxLayout();
        switchContainer->setSpacing(0);
        switchContainer->setObjectName("switchContainer");
        switchLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        switchContainer->addItem(switchLeftSpacer);

        switchLabel = new QLabel(LoginForm);
        switchLabel->setObjectName("switchLabel");
        QFont font1;
        font1.setPointSize(8);
        switchLabel->setFont(font1);

        switchContainer->addWidget(switchLabel);

        registerButton = new QPushButton(LoginForm);
        registerButton->setObjectName("registerButton");
        registerButton->setCursor(QCursor(Qt::CursorShape::PointingHandCursor));
        registerButton->setFlat(true);

        switchContainer->addWidget(registerButton);

        switchRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        switchContainer->addItem(switchRightSpacer);


        formLayout->addLayout(switchContainer);

        verticalSpacer = new QSpacerItem(0, 0, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        formLayout->addItem(verticalSpacer);


        verticalLayout->addLayout(formLayout);


        retranslateUi(LoginForm);

        QMetaObject::connectSlotsByName(LoginForm);
    } // setupUi

    void retranslateUi(QWidget *LoginForm)
    {
        emailEdit->setPlaceholderText(QCoreApplication::translate("LoginForm", "Email", nullptr));
        passwordEdit->setPlaceholderText(QCoreApplication::translate("LoginForm", "M\341\272\255t kh\341\272\251u", nullptr));
        forgotPasswordButton->setText(QCoreApplication::translate("LoginForm", "Qu\303\252n m\341\272\255t kh\341\272\251u?", nullptr));
        showPasswordButton->setText(QCoreApplication::translate("LoginForm", "Hi\341\273\203n th\341\273\213 m\341\272\255t kh\341\272\251u", nullptr));
        loginButton->setText(QCoreApplication::translate("LoginForm", "\304\220\304\203ng nh\341\272\255p", nullptr));
        googleLoginButton->setStyleSheet(QCoreApplication::translate("LoginForm", "QPushButton {\n"
"    background-color: #ffffff;\n"
"    color: #333333;\n"
"    border: 1px solid #dadce0;\n"
"    border-radius: 4px;\n"
"    font-weight: normal;\n"
"}\n"
"QPushButton:hover {\n"
"    background-color: #f8f9fa;\n"
"    border-color: #dadce0;\n"
"}\n"
"QPushButton:pressed {\n"
"    background-color: #f1f3f4;\n"
"}", nullptr));
        googleLoginButton->setText(QCoreApplication::translate("LoginForm", "  Ti\341\272\277p t\341\273\245c v\341\273\233i Google", nullptr));
        switchLabel->setText(QCoreApplication::translate("LoginForm", "Ch\306\260a c\303\263 t\303\240i kho\341\272\243n? ", nullptr));
        registerButton->setText(QCoreApplication::translate("LoginForm", "\304\220\304\203ng k\303\275", nullptr));
        (void)LoginForm;
    } // retranslateUi

};

namespace Ui {
    class LoginForm: public Ui_LoginForm {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_AUTH_LOGIN_H
