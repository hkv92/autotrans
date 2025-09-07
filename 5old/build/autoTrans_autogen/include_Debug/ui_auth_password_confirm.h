/********************************************************************************
** Form generated from reading UI file 'auth_password_confirm.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_AUTH_PASSWORD_CONFIRM_H
#define UI_AUTH_PASSWORD_CONFIRM_H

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

class Ui_PasswordConfirmForm
{
public:
    QVBoxLayout *verticalLayout;
    QVBoxLayout *formLayout;
    QVBoxLayout *fieldsLayout;
    QLabel *instructionLabel;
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
    QVBoxLayout *buttonContainer;
    QHBoxLayout *confirmButtonContainer;
    QSpacerItem *confirmButtonLeftSpacer;
    QPushButton *confirmButton;
    QSpacerItem *confirmButtonRightSpacer;
    QHBoxLayout *backButtonContainer;
    QSpacerItem *backButtonLeftSpacer;
    QPushButton *backButton;
    QSpacerItem *backButtonRightSpacer;
    QSpacerItem *verticalSpacer;

    void setupUi(QWidget *PasswordConfirmForm)
    {
        if (PasswordConfirmForm->objectName().isEmpty())
            PasswordConfirmForm->setObjectName("PasswordConfirmForm");
        PasswordConfirmForm->resize(320, 450);
        PasswordConfirmForm->setMinimumSize(QSize(320, 450));
        PasswordConfirmForm->setMaximumSize(QSize(320, 450));
        verticalLayout = new QVBoxLayout(PasswordConfirmForm);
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
        instructionLabel = new QLabel(PasswordConfirmForm);
        instructionLabel->setObjectName("instructionLabel");
        instructionLabel->setAlignment(Qt::AlignCenter);
        instructionLabel->setWordWrap(true);

        fieldsLayout->addWidget(instructionLabel);

        passwordWithLinksGroup = new QVBoxLayout();
        passwordWithLinksGroup->setSpacing(8);
        passwordWithLinksGroup->setObjectName("passwordWithLinksGroup");
        passwordContainer = new QHBoxLayout();
        passwordContainer->setSpacing(5);
        passwordContainer->setObjectName("passwordContainer");
        passwordLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        passwordContainer->addItem(passwordLeftSpacer);

        passwordEdit = new QLineEdit(PasswordConfirmForm);
        passwordEdit->setObjectName("passwordEdit");
        passwordEdit->setMinimumSize(QSize(250, 0));
        passwordEdit->setMaximumSize(QSize(250, 36));
        passwordEdit->setEchoMode(QLineEdit::Password);

        passwordContainer->addWidget(passwordEdit);

        passwordRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        passwordContainer->addItem(passwordRightSpacer);


        passwordWithLinksGroup->addLayout(passwordContainer);

        showPasswordContainer = new QHBoxLayout();
        showPasswordContainer->setObjectName("showPasswordContainer");
        showPasswordLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        showPasswordContainer->addItem(showPasswordLeftSpacer);

        showPasswordWidget = new QWidget(PasswordConfirmForm);
        showPasswordWidget->setObjectName("showPasswordWidget");
        showPasswordWidget->setMinimumSize(QSize(250, 30));
        showPasswordWidget->setMaximumSize(QSize(250, 30));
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

        buttonContainer = new QVBoxLayout();
        buttonContainer->setSpacing(8);
        buttonContainer->setObjectName("buttonContainer");
        confirmButtonContainer = new QHBoxLayout();
        confirmButtonContainer->setObjectName("confirmButtonContainer");
        confirmButtonLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        confirmButtonContainer->addItem(confirmButtonLeftSpacer);

        confirmButton = new QPushButton(PasswordConfirmForm);
        confirmButton->setObjectName("confirmButton");
        confirmButton->setMinimumSize(QSize(250, 0));
        confirmButton->setMaximumSize(QSize(250, 36));

        confirmButtonContainer->addWidget(confirmButton);

        confirmButtonRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        confirmButtonContainer->addItem(confirmButtonRightSpacer);


        buttonContainer->addLayout(confirmButtonContainer);

        backButtonContainer = new QHBoxLayout();
        backButtonContainer->setObjectName("backButtonContainer");
        backButtonLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        backButtonContainer->addItem(backButtonLeftSpacer);

        backButton = new QPushButton(PasswordConfirmForm);
        backButton->setObjectName("backButton");
        backButton->setCursor(QCursor(Qt::CursorShape::PointingHandCursor));
        backButton->setFlat(true);

        backButtonContainer->addWidget(backButton);

        backButtonRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        backButtonContainer->addItem(backButtonRightSpacer);


        buttonContainer->addLayout(backButtonContainer);


        formLayout->addLayout(buttonContainer);

        verticalSpacer = new QSpacerItem(0, 0, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        formLayout->addItem(verticalSpacer);


        verticalLayout->addLayout(formLayout);


        retranslateUi(PasswordConfirmForm);

        QMetaObject::connectSlotsByName(PasswordConfirmForm);
    } // setupUi

    void retranslateUi(QWidget *PasswordConfirmForm)
    {
        instructionLabel->setText(QCoreApplication::translate("PasswordConfirmForm", "Nh\341\272\255p m\341\272\255t kh\341\272\251u hi\341\273\207n t\341\272\241i \304\221\341\273\203\n"
"x\303\241c nh\341\272\255n thay \304\221\341\273\225i", nullptr));
        passwordEdit->setPlaceholderText(QCoreApplication::translate("PasswordConfirmForm", "M\341\272\255t kh\341\272\251u hi\341\273\207n t\341\272\241i", nullptr));
        showPasswordButton->setText(QCoreApplication::translate("PasswordConfirmForm", "Hi\341\273\203n th\341\273\213 m\341\272\255t kh\341\272\251u", nullptr));
        confirmButton->setText(QCoreApplication::translate("PasswordConfirmForm", "X\303\241c nh\341\272\255n", nullptr));
        backButton->setText(QCoreApplication::translate("PasswordConfirmForm", "Quay l\341\272\241i", nullptr));
        (void)PasswordConfirmForm;
    } // retranslateUi

};

namespace Ui {
    class PasswordConfirmForm: public Ui_PasswordConfirmForm {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_AUTH_PASSWORD_CONFIRM_H
