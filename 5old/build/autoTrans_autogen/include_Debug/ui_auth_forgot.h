/********************************************************************************
** Form generated from reading UI file 'auth_forgot.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_AUTH_FORGOT_H
#define UI_AUTH_FORGOT_H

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

class Ui_ForgotForm
{
public:
    QVBoxLayout *verticalLayout;
    QVBoxLayout *formLayout;
    QLabel *instructionLabel;
    QVBoxLayout *fieldsLayout;
    QHBoxLayout *emailContainer;
    QSpacerItem *emailLeftSpacer;
    QLineEdit *emailEdit;
    QSpacerItem *emailRightSpacer;
    QVBoxLayout *verticalLayout_2;
    QHBoxLayout *buttonContainer;
    QPushButton *sendButton;
    QHBoxLayout *backContainer;
    QSpacerItem *backLeftSpacer;
    QPushButton *backButton;
    QSpacerItem *backRightSpacer;
    QSpacerItem *verticalSpacer;

    void setupUi(QWidget *ForgotForm)
    {
        if (ForgotForm->objectName().isEmpty())
            ForgotForm->setObjectName("ForgotForm");
        ForgotForm->resize(320, 400);
        ForgotForm->setMinimumSize(QSize(320, 400));
        ForgotForm->setMaximumSize(QSize(320, 400));
        verticalLayout = new QVBoxLayout(ForgotForm);
        verticalLayout->setSpacing(20);
        verticalLayout->setObjectName("verticalLayout");
        verticalLayout->setContentsMargins(20, 10, 20, 20);
        formLayout = new QVBoxLayout();
        formLayout->setSpacing(20);
        formLayout->setObjectName("formLayout");
        formLayout->setContentsMargins(12, 15, 12, 0);
        instructionLabel = new QLabel(ForgotForm);
        instructionLabel->setObjectName("instructionLabel");
        instructionLabel->setAlignment(Qt::AlignCenter);
        instructionLabel->setWordWrap(true);

        formLayout->addWidget(instructionLabel);

        fieldsLayout = new QVBoxLayout();
        fieldsLayout->setSpacing(15);
        fieldsLayout->setObjectName("fieldsLayout");
        emailContainer = new QHBoxLayout();
        emailContainer->setObjectName("emailContainer");
        emailLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        emailContainer->addItem(emailLeftSpacer);

        emailEdit = new QLineEdit(ForgotForm);
        emailEdit->setObjectName("emailEdit");
        emailEdit->setMinimumSize(QSize(250, 0));

        emailContainer->addWidget(emailEdit);

        emailRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        emailContainer->addItem(emailRightSpacer);


        fieldsLayout->addLayout(emailContainer);


        formLayout->addLayout(fieldsLayout);

        verticalLayout_2 = new QVBoxLayout();
        verticalLayout_2->setSpacing(8);
        verticalLayout_2->setObjectName("verticalLayout_2");
        verticalLayout_2->setContentsMargins(-1, -1, -1, 0);
        buttonContainer = new QHBoxLayout();
        buttonContainer->setObjectName("buttonContainer");
        sendButton = new QPushButton(ForgotForm);
        sendButton->setObjectName("sendButton");
        sendButton->setMinimumSize(QSize(250, 0));

        buttonContainer->addWidget(sendButton);


        verticalLayout_2->addLayout(buttonContainer);

        backContainer = new QHBoxLayout();
        backContainer->setSpacing(0);
        backContainer->setObjectName("backContainer");
        backLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        backContainer->addItem(backLeftSpacer);

        backButton = new QPushButton(ForgotForm);
        backButton->setObjectName("backButton");
        backButton->setCursor(QCursor(Qt::CursorShape::PointingHandCursor));
        backButton->setFlat(true);

        backContainer->addWidget(backButton);

        backRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        backContainer->addItem(backRightSpacer);


        verticalLayout_2->addLayout(backContainer);


        formLayout->addLayout(verticalLayout_2);

        verticalSpacer = new QSpacerItem(0, 0, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        formLayout->addItem(verticalSpacer);


        verticalLayout->addLayout(formLayout);


        retranslateUi(ForgotForm);

        QMetaObject::connectSlotsByName(ForgotForm);
    } // setupUi

    void retranslateUi(QWidget *ForgotForm)
    {
        instructionLabel->setText(QCoreApplication::translate("ForgotForm", "Nh\341\272\255p email c\341\273\247a b\341\272\241n \304\221\341\273\203 nh\341\272\255n\n"
"m\303\243 x\303\241c th\341\273\261c \304\221\341\272\267t l\341\272\241i m\341\272\255t kh\341\272\251u", nullptr));
        emailEdit->setPlaceholderText(QCoreApplication::translate("ForgotForm", "Email", nullptr));
        sendButton->setText(QCoreApplication::translate("ForgotForm", "G\341\273\255i m\303\243 x\303\241c th\341\273\261c", nullptr));
        backButton->setText(QCoreApplication::translate("ForgotForm", "Quay l\341\272\241i \304\221\304\203ng nh\341\272\255p", nullptr));
        (void)ForgotForm;
    } // retranslateUi

};

namespace Ui {
    class ForgotForm: public Ui_ForgotForm {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_AUTH_FORGOT_H
