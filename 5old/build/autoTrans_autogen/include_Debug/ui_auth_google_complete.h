/********************************************************************************
** Form generated from reading UI file 'auth_google_complete.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_AUTH_GOOGLE_COMPLETE_H
#define UI_AUTH_GOOGLE_COMPLETE_H

#include <QtCore/QVariant>
#include <QtWidgets/QApplication>
#include <QtWidgets/QHBoxLayout>
#include <QtWidgets/QLineEdit>
#include <QtWidgets/QPushButton>
#include <QtWidgets/QSpacerItem>
#include <QtWidgets/QVBoxLayout>
#include <QtWidgets/QWidget>

QT_BEGIN_NAMESPACE

class Ui_GoogleCompleteForm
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
    QVBoxLayout *verticalLayout_3;
    QHBoxLayout *buttonContainer;
    QPushButton *completeButton;
    QHBoxLayout *switchContainer;
    QSpacerItem *switchLeftSpacer;
    QPushButton *backButton;
    QSpacerItem *switchRightSpacer;
    QSpacerItem *verticalSpacer;

    void setupUi(QWidget *GoogleCompleteForm)
    {
        if (GoogleCompleteForm->objectName().isEmpty())
            GoogleCompleteForm->setObjectName("GoogleCompleteForm");
        GoogleCompleteForm->resize(320, 400);
        GoogleCompleteForm->setMinimumSize(QSize(320, 400));
        GoogleCompleteForm->setMaximumSize(QSize(320, 400));
        verticalLayout = new QVBoxLayout(GoogleCompleteForm);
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

        fullNameEdit = new QLineEdit(GoogleCompleteForm);
        fullNameEdit->setObjectName("fullNameEdit");
        fullNameEdit->setMinimumSize(QSize(250, 0));
        fullNameEdit->setReadOnly(false);

        fullNameContainer->addWidget(fullNameEdit);

        fullNameRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        fullNameContainer->addItem(fullNameRightSpacer);


        fieldsLayout->addLayout(fullNameContainer);

        emailContainer = new QHBoxLayout();
        emailContainer->setObjectName("emailContainer");
        emailLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        emailContainer->addItem(emailLeftSpacer);

        emailEdit = new QLineEdit(GoogleCompleteForm);
        emailEdit->setObjectName("emailEdit");
        emailEdit->setMinimumSize(QSize(250, 0));
        emailEdit->setFocusPolicy(Qt::NoFocus);
        emailEdit->setReadOnly(true);

        emailContainer->addWidget(emailEdit);

        emailRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        emailContainer->addItem(emailRightSpacer);


        fieldsLayout->addLayout(emailContainer);

        phoneContainer = new QHBoxLayout();
        phoneContainer->setObjectName("phoneContainer");
        phoneLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        phoneContainer->addItem(phoneLeftSpacer);

        phoneEdit = new QLineEdit(GoogleCompleteForm);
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

        passwordEdit = new QLineEdit(GoogleCompleteForm);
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

        showPasswordWidget = new QWidget(GoogleCompleteForm);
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

        verticalLayout_3 = new QVBoxLayout();
        verticalLayout_3->setSpacing(8);
        verticalLayout_3->setObjectName("verticalLayout_3");
        verticalLayout_3->setContentsMargins(0, 0, 0, 0);
        buttonContainer = new QHBoxLayout();
        buttonContainer->setObjectName("buttonContainer");
        completeButton = new QPushButton(GoogleCompleteForm);
        completeButton->setObjectName("completeButton");
        completeButton->setMinimumSize(QSize(250, 0));

        buttonContainer->addWidget(completeButton);


        verticalLayout_3->addLayout(buttonContainer);

        switchContainer = new QHBoxLayout();
        switchContainer->setSpacing(0);
        switchContainer->setObjectName("switchContainer");
        switchLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        switchContainer->addItem(switchLeftSpacer);

        backButton = new QPushButton(GoogleCompleteForm);
        backButton->setObjectName("backButton");
        backButton->setCursor(QCursor(Qt::CursorShape::PointingHandCursor));
        backButton->setFlat(true);

        switchContainer->addWidget(backButton);

        switchRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        switchContainer->addItem(switchRightSpacer);


        verticalLayout_3->addLayout(switchContainer);


        formLayout->addLayout(verticalLayout_3);

        verticalSpacer = new QSpacerItem(0, 0, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        formLayout->addItem(verticalSpacer);


        verticalLayout->addLayout(formLayout);


        retranslateUi(GoogleCompleteForm);

        QMetaObject::connectSlotsByName(GoogleCompleteForm);
    } // setupUi

    void retranslateUi(QWidget *GoogleCompleteForm)
    {
        fullNameEdit->setPlaceholderText(QCoreApplication::translate("GoogleCompleteForm", "H\341\273\215 v\303\240 t\303\252n", nullptr));
        emailEdit->setPlaceholderText(QCoreApplication::translate("GoogleCompleteForm", "Email", nullptr));
        phoneEdit->setPlaceholderText(QCoreApplication::translate("GoogleCompleteForm", "S\341\273\221 \304\221i\341\273\207n tho\341\272\241i", nullptr));
        passwordEdit->setPlaceholderText(QCoreApplication::translate("GoogleCompleteForm", "M\341\272\255t kh\341\272\251u", nullptr));
        showPasswordButton->setText(QCoreApplication::translate("GoogleCompleteForm", "Hi\341\273\203n th\341\273\213 m\341\272\255t kh\341\272\251u", nullptr));
        completeButton->setText(QCoreApplication::translate("GoogleCompleteForm", "L\306\260u", nullptr));
        backButton->setText(QCoreApplication::translate("GoogleCompleteForm", "Quay l\341\272\241i \304\221\304\203ng nh\341\272\255p", nullptr));
        (void)GoogleCompleteForm;
    } // retranslateUi

};

namespace Ui {
    class GoogleCompleteForm: public Ui_GoogleCompleteForm {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_AUTH_GOOGLE_COMPLETE_H
