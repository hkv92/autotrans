/********************************************************************************
** Form generated from reading UI file 'auth_register.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_AUTH_REGISTER_H
#define UI_AUTH_REGISTER_H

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

class Ui_RegisterForm
{
public:
    QVBoxLayout *verticalLayout;
    QVBoxLayout *formLayout;
    QVBoxLayout *fieldsLayout;
    QHBoxLayout *fullNameContainer;
    QSpacerItem *fullNameLeftSpacer;
    QLineEdit *fullNameEdit;
    QSpacerItem *fullNameRightSpacer;
    QHBoxLayout *emailContainer;
    QSpacerItem *emailLeftSpacer;
    QLineEdit *emailEdit;
    QSpacerItem *emailRightSpacer;
    QHBoxLayout *phoneContainer;
    QSpacerItem *phoneLeftSpacer;
    QLineEdit *phoneEdit;
    QSpacerItem *phoneRightSpacer;
    QVBoxLayout *passwordWithLinksGroup;
    QHBoxLayout *passwordContainer;
    QSpacerItem *passwordLeftSpacer;
    QLineEdit *passwordEdit;
    QSpacerItem *passwordRightSpacer;
    QHBoxLayout *showPasswordContainer;
    QSpacerItem *showPasswordLeftSpacer;
    QWidget *showPasswordWidget;
    QHBoxLayout *showPasswordLayout;
    QSpacerItem *showPasswordInnerSpacer;
    QPushButton *showPasswordButton;
    QSpacerItem *showPasswordRightSpacer;
    QHBoxLayout *buttonContainer;
    QPushButton *registerButton;
    QHBoxLayout *switchContainer;
    QSpacerItem *switchLeftSpacer;
    QLabel *switchLabel;
    QPushButton *loginButton;
    QSpacerItem *switchRightSpacer;
    QSpacerItem *verticalSpacer;

    void setupUi(QWidget *RegisterForm)
    {
        if (RegisterForm->objectName().isEmpty())
            RegisterForm->setObjectName("RegisterForm");
        RegisterForm->resize(320, 400);
        RegisterForm->setMinimumSize(QSize(320, 400));
        RegisterForm->setMaximumSize(QSize(320, 400));
        verticalLayout = new QVBoxLayout(RegisterForm);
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
        fullNameContainer = new QHBoxLayout();
        fullNameContainer->setObjectName("fullNameContainer");
        fullNameLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        fullNameContainer->addItem(fullNameLeftSpacer);

        fullNameEdit = new QLineEdit(RegisterForm);
        fullNameEdit->setObjectName("fullNameEdit");
        fullNameEdit->setMinimumSize(QSize(250, 0));

        fullNameContainer->addWidget(fullNameEdit);

        fullNameRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        fullNameContainer->addItem(fullNameRightSpacer);


        fieldsLayout->addLayout(fullNameContainer);

        emailContainer = new QHBoxLayout();
        emailContainer->setObjectName("emailContainer");
        emailLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        emailContainer->addItem(emailLeftSpacer);

        emailEdit = new QLineEdit(RegisterForm);
        emailEdit->setObjectName("emailEdit");
        emailEdit->setMinimumSize(QSize(250, 0));

        emailContainer->addWidget(emailEdit);

        emailRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        emailContainer->addItem(emailRightSpacer);


        fieldsLayout->addLayout(emailContainer);

        phoneContainer = new QHBoxLayout();
        phoneContainer->setObjectName("phoneContainer");
        phoneLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        phoneContainer->addItem(phoneLeftSpacer);

        phoneEdit = new QLineEdit(RegisterForm);
        phoneEdit->setObjectName("phoneEdit");
        phoneEdit->setMinimumSize(QSize(250, 0));

        phoneContainer->addWidget(phoneEdit);

        phoneRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        phoneContainer->addItem(phoneRightSpacer);


        fieldsLayout->addLayout(phoneContainer);

        passwordWithLinksGroup = new QVBoxLayout();
        passwordWithLinksGroup->setSpacing(8);
        passwordWithLinksGroup->setObjectName("passwordWithLinksGroup");
        passwordContainer = new QHBoxLayout();
        passwordContainer->setObjectName("passwordContainer");
        passwordLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        passwordContainer->addItem(passwordLeftSpacer);

        passwordEdit = new QLineEdit(RegisterForm);
        passwordEdit->setObjectName("passwordEdit");
        passwordEdit->setMinimumSize(QSize(250, 0));
        passwordEdit->setEchoMode(QLineEdit::Password);

        passwordContainer->addWidget(passwordEdit);

        passwordRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        passwordContainer->addItem(passwordRightSpacer);


        passwordWithLinksGroup->addLayout(passwordContainer);

        showPasswordContainer = new QHBoxLayout();
        showPasswordContainer->setSpacing(5);
        showPasswordContainer->setObjectName("showPasswordContainer");
        showPasswordLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        showPasswordContainer->addItem(showPasswordLeftSpacer);

        showPasswordWidget = new QWidget(RegisterForm);
        showPasswordWidget->setObjectName("showPasswordWidget");
        showPasswordWidget->setMinimumSize(QSize(250, 22));
        showPasswordLayout = new QHBoxLayout(showPasswordWidget);
        showPasswordLayout->setObjectName("showPasswordLayout");
        showPasswordLayout->setContentsMargins(0, 0, 0, 0);
        showPasswordInnerSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        showPasswordLayout->addItem(showPasswordInnerSpacer);

        showPasswordButton = new QPushButton(showPasswordWidget);
        showPasswordButton->setObjectName("showPasswordButton");
        showPasswordButton->setCursor(QCursor(Qt::CursorShape::PointingHandCursor));
        showPasswordButton->setFlat(true);

        showPasswordLayout->addWidget(showPasswordButton);


        showPasswordContainer->addWidget(showPasswordWidget);

        showPasswordRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        showPasswordContainer->addItem(showPasswordRightSpacer);


        passwordWithLinksGroup->addLayout(showPasswordContainer);


        fieldsLayout->addLayout(passwordWithLinksGroup);


        formLayout->addLayout(fieldsLayout);

        buttonContainer = new QHBoxLayout();
        buttonContainer->setObjectName("buttonContainer");
        registerButton = new QPushButton(RegisterForm);
        registerButton->setObjectName("registerButton");
        registerButton->setMinimumSize(QSize(250, 0));

        buttonContainer->addWidget(registerButton);


        formLayout->addLayout(buttonContainer);

        switchContainer = new QHBoxLayout();
        switchContainer->setSpacing(0);
        switchContainer->setObjectName("switchContainer");
        switchLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        switchContainer->addItem(switchLeftSpacer);

        switchLabel = new QLabel(RegisterForm);
        switchLabel->setObjectName("switchLabel");

        switchContainer->addWidget(switchLabel);

        loginButton = new QPushButton(RegisterForm);
        loginButton->setObjectName("loginButton");
        loginButton->setCursor(QCursor(Qt::CursorShape::PointingHandCursor));
        loginButton->setFlat(true);

        switchContainer->addWidget(loginButton);

        switchRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        switchContainer->addItem(switchRightSpacer);


        formLayout->addLayout(switchContainer);

        verticalSpacer = new QSpacerItem(0, 0, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        formLayout->addItem(verticalSpacer);


        verticalLayout->addLayout(formLayout);


        retranslateUi(RegisterForm);

        QMetaObject::connectSlotsByName(RegisterForm);
    } // setupUi

    void retranslateUi(QWidget *RegisterForm)
    {
        fullNameEdit->setPlaceholderText(QCoreApplication::translate("RegisterForm", "H\341\273\215 v\303\240 t\303\252n", nullptr));
        emailEdit->setPlaceholderText(QCoreApplication::translate("RegisterForm", "Email", nullptr));
        phoneEdit->setPlaceholderText(QCoreApplication::translate("RegisterForm", "S\341\273\221 \304\221i\341\273\207n tho\341\272\241i", nullptr));
        passwordEdit->setPlaceholderText(QCoreApplication::translate("RegisterForm", "M\341\272\255t kh\341\272\251u", nullptr));
        showPasswordButton->setText(QCoreApplication::translate("RegisterForm", "Hi\341\273\203n th\341\273\213 m\341\272\255t kh\341\272\251u", nullptr));
        registerButton->setText(QCoreApplication::translate("RegisterForm", "\304\220\304\203ng k\303\275 t\303\240i kho\341\272\243n", nullptr));
        switchLabel->setText(QCoreApplication::translate("RegisterForm", "\304\220\303\243 c\303\263 t\303\240i kho\341\272\243n? ", nullptr));
        loginButton->setText(QCoreApplication::translate("RegisterForm", "\304\220\304\203ng nh\341\272\255p", nullptr));
        (void)RegisterForm;
    } // retranslateUi

};

namespace Ui {
    class RegisterForm: public Ui_RegisterForm {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_AUTH_REGISTER_H
