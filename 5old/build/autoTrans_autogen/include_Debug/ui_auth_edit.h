/********************************************************************************
** Form generated from reading UI file 'auth_edit.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_AUTH_EDIT_H
#define UI_AUTH_EDIT_H

#include <QtCore/QVariant>
#include <QtWidgets/QApplication>
#include <QtWidgets/QHBoxLayout>
#include <QtWidgets/QLineEdit>
#include <QtWidgets/QPushButton>
#include <QtWidgets/QSpacerItem>
#include <QtWidgets/QVBoxLayout>
#include <QtWidgets/QWidget>

QT_BEGIN_NAMESPACE

class Ui_EditForm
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
    QHBoxLayout *newPasswordContainer;
    QSpacerItem *newPasswordLeftSpacer;
    QLineEdit *newPasswordEdit;
    QSpacerItem *newPasswordRightSpacer;
    QHBoxLayout *showPasswordContainer;
    QSpacerItem *showPasswordLeftSpacer;
    QWidget *showPasswordWidget;
    QHBoxLayout *showPasswordLayout;
    QSpacerItem *showPasswordInnerSpacer;
    QPushButton *showPasswordButton;
    QSpacerItem *showPasswordRightSpacer;
    QVBoxLayout *buttonContainer;
    QHBoxLayout *saveButtonContainer;
    QSpacerItem *saveButtonLeftSpacer;
    QPushButton *saveButton;
    QSpacerItem *saveButtonRightSpacer;
    QHBoxLayout *backButtonContainer;
    QSpacerItem *backButtonLeftSpacer;
    QPushButton *backButton;
    QSpacerItem *backButtonRightSpacer;
    QSpacerItem *verticalSpacer;

    void setupUi(QWidget *EditForm)
    {
        if (EditForm->objectName().isEmpty())
            EditForm->setObjectName("EditForm");
        EditForm->resize(320, 400);
        EditForm->setMinimumSize(QSize(320, 400));
        EditForm->setMaximumSize(QSize(320, 400));
        verticalLayout = new QVBoxLayout(EditForm);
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

        fullNameEdit = new QLineEdit(EditForm);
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

        emailEdit = new QLineEdit(EditForm);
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

        phoneEdit = new QLineEdit(EditForm);
        phoneEdit->setObjectName("phoneEdit");
        phoneEdit->setMinimumSize(QSize(250, 0));

        phoneContainer->addWidget(phoneEdit);

        phoneRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        phoneContainer->addItem(phoneRightSpacer);


        fieldsLayout->addLayout(phoneContainer);

        passwordWithLinksGroup = new QVBoxLayout();
        passwordWithLinksGroup->setSpacing(8);
        passwordWithLinksGroup->setObjectName("passwordWithLinksGroup");
        newPasswordContainer = new QHBoxLayout();
        newPasswordContainer->setObjectName("newPasswordContainer");
        newPasswordLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        newPasswordContainer->addItem(newPasswordLeftSpacer);

        newPasswordEdit = new QLineEdit(EditForm);
        newPasswordEdit->setObjectName("newPasswordEdit");
        newPasswordEdit->setMinimumSize(QSize(250, 0));
        newPasswordEdit->setEchoMode(QLineEdit::Password);

        newPasswordContainer->addWidget(newPasswordEdit);

        newPasswordRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        newPasswordContainer->addItem(newPasswordRightSpacer);


        passwordWithLinksGroup->addLayout(newPasswordContainer);

        showPasswordContainer = new QHBoxLayout();
        showPasswordContainer->setSpacing(5);
        showPasswordContainer->setObjectName("showPasswordContainer");
        showPasswordLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        showPasswordContainer->addItem(showPasswordLeftSpacer);

        showPasswordWidget = new QWidget(EditForm);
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

        buttonContainer = new QVBoxLayout();
        buttonContainer->setSpacing(8);
        buttonContainer->setObjectName("buttonContainer");
        saveButtonContainer = new QHBoxLayout();
        saveButtonContainer->setObjectName("saveButtonContainer");
        saveButtonLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        saveButtonContainer->addItem(saveButtonLeftSpacer);

        saveButton = new QPushButton(EditForm);
        saveButton->setObjectName("saveButton");
        saveButton->setMinimumSize(QSize(250, 0));

        saveButtonContainer->addWidget(saveButton);

        saveButtonRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        saveButtonContainer->addItem(saveButtonRightSpacer);


        buttonContainer->addLayout(saveButtonContainer);

        backButtonContainer = new QHBoxLayout();
        backButtonContainer->setObjectName("backButtonContainer");
        backButtonLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        backButtonContainer->addItem(backButtonLeftSpacer);

        backButton = new QPushButton(EditForm);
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


        retranslateUi(EditForm);

        QMetaObject::connectSlotsByName(EditForm);
    } // setupUi

    void retranslateUi(QWidget *EditForm)
    {
        fullNameEdit->setPlaceholderText(QCoreApplication::translate("EditForm", "H\341\273\215 v\303\240 t\303\252n", nullptr));
        emailEdit->setPlaceholderText(QCoreApplication::translate("EditForm", "Email", nullptr));
        phoneEdit->setPlaceholderText(QCoreApplication::translate("EditForm", "S\341\273\221 \304\221i\341\273\207n tho\341\272\241i", nullptr));
        newPasswordEdit->setPlaceholderText(QCoreApplication::translate("EditForm", "M\341\272\255t kh\341\272\251u m\341\273\233i (\304\221\341\273\203 tr\341\273\221ng n\341\272\277u kh\303\264ng \304\221\341\273\225i)", nullptr));
        showPasswordButton->setText(QCoreApplication::translate("EditForm", "Hi\341\273\203n th\341\273\213 m\341\272\255t kh\341\272\251u", nullptr));
        saveButton->setText(QCoreApplication::translate("EditForm", "L\306\260u", nullptr));
        backButton->setText(QCoreApplication::translate("EditForm", "Quay l\341\272\241i", nullptr));
        (void)EditForm;
    } // retranslateUi

};

namespace Ui {
    class EditForm: public Ui_EditForm {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_AUTH_EDIT_H
