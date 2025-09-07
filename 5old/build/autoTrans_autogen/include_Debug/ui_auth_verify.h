/********************************************************************************
** Form generated from reading UI file 'auth_verify.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_AUTH_VERIFY_H
#define UI_AUTH_VERIFY_H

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

class Ui_VerifyForm
{
public:
    QVBoxLayout *verticalLayout;
    QVBoxLayout *formLayout;
    QLabel *instructionLabel;
    QHBoxLayout *otpContainer;
    QSpacerItem *horizontalSpacer_2;
    QLineEdit *otpInput1;
    QLineEdit *otpInput2;
    QLineEdit *otpInput3;
    QLineEdit *otpInput4;
    QSpacerItem *horizontalSpacer;
    QHBoxLayout *linksContainer;
    QSpacerItem *linksLeftSpacer;
    QWidget *linksWidget;
    QHBoxLayout *linksLayout;
    QPushButton *backButton;
    QSpacerItem *linksSpacer;
    QPushButton *resendButton;
    QSpacerItem *linksRightSpacer;
    QSpacerItem *verticalSpacer;

    void setupUi(QWidget *VerifyForm)
    {
        if (VerifyForm->objectName().isEmpty())
            VerifyForm->setObjectName("VerifyForm");
        VerifyForm->resize(320, 400);
        VerifyForm->setMinimumSize(QSize(320, 400));
        VerifyForm->setMaximumSize(QSize(320, 400));
        verticalLayout = new QVBoxLayout(VerifyForm);
        verticalLayout->setSpacing(20);
        verticalLayout->setObjectName("verticalLayout");
        verticalLayout->setContentsMargins(20, 10, 20, 20);
        formLayout = new QVBoxLayout();
        formLayout->setSpacing(15);
        formLayout->setObjectName("formLayout");
        formLayout->setContentsMargins(12, 15, 12, 0);
        instructionLabel = new QLabel(VerifyForm);
        instructionLabel->setObjectName("instructionLabel");
        instructionLabel->setAlignment(Qt::AlignCenter);
        instructionLabel->setWordWrap(true);

        formLayout->addWidget(instructionLabel);

        otpContainer = new QHBoxLayout();
        otpContainer->setSpacing(8);
        otpContainer->setObjectName("otpContainer");
        otpContainer->setContentsMargins(0, 0, 0, 0);
        horizontalSpacer_2 = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        otpContainer->addItem(horizontalSpacer_2);

        otpInput1 = new QLineEdit(VerifyForm);
        otpInput1->setObjectName("otpInput1");
        otpInput1->setMinimumSize(QSize(40, 40));
        otpInput1->setMaximumSize(QSize(40, 40));
        otpInput1->setMaxLength(1);
        otpInput1->setAlignment(Qt::AlignCenter);

        otpContainer->addWidget(otpInput1);

        otpInput2 = new QLineEdit(VerifyForm);
        otpInput2->setObjectName("otpInput2");
        otpInput2->setMinimumSize(QSize(40, 40));
        otpInput2->setMaximumSize(QSize(40, 40));
        otpInput2->setMaxLength(1);
        otpInput2->setAlignment(Qt::AlignCenter);

        otpContainer->addWidget(otpInput2);

        otpInput3 = new QLineEdit(VerifyForm);
        otpInput3->setObjectName("otpInput3");
        otpInput3->setMinimumSize(QSize(40, 40));
        otpInput3->setMaximumSize(QSize(40, 40));
        otpInput3->setMaxLength(1);
        otpInput3->setAlignment(Qt::AlignCenter);

        otpContainer->addWidget(otpInput3);

        otpInput4 = new QLineEdit(VerifyForm);
        otpInput4->setObjectName("otpInput4");
        otpInput4->setMinimumSize(QSize(40, 40));
        otpInput4->setMaximumSize(QSize(40, 40));
        otpInput4->setMaxLength(1);
        otpInput4->setAlignment(Qt::AlignCenter);

        otpContainer->addWidget(otpInput4);

        horizontalSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        otpContainer->addItem(horizontalSpacer);


        formLayout->addLayout(otpContainer);

        linksContainer = new QHBoxLayout();
        linksContainer->setObjectName("linksContainer");
        linksLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        linksContainer->addItem(linksLeftSpacer);

        linksWidget = new QWidget(VerifyForm);
        linksWidget->setObjectName("linksWidget");
        linksWidget->setMinimumSize(QSize(250, 30));
        linksWidget->setMaximumSize(QSize(250, 30));
        linksLayout = new QHBoxLayout(linksWidget);
        linksLayout->setSpacing(0);
        linksLayout->setObjectName("linksLayout");
        linksLayout->setContentsMargins(0, 0, 0, 0);
        backButton = new QPushButton(linksWidget);
        backButton->setObjectName("backButton");
        backButton->setCursor(QCursor(Qt::CursorShape::PointingHandCursor));
        backButton->setFlat(true);

        linksLayout->addWidget(backButton);

        linksSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        linksLayout->addItem(linksSpacer);

        resendButton = new QPushButton(linksWidget);
        resendButton->setObjectName("resendButton");
        resendButton->setCursor(QCursor(Qt::CursorShape::PointingHandCursor));
        resendButton->setFlat(true);

        linksLayout->addWidget(resendButton);


        linksContainer->addWidget(linksWidget);

        linksRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        linksContainer->addItem(linksRightSpacer);


        formLayout->addLayout(linksContainer);

        verticalSpacer = new QSpacerItem(0, 0, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        formLayout->addItem(verticalSpacer);


        verticalLayout->addLayout(formLayout);


        retranslateUi(VerifyForm);

        QMetaObject::connectSlotsByName(VerifyForm);
    } // setupUi

    void retranslateUi(QWidget *VerifyForm)
    {
        instructionLabel->setText(QCoreApplication::translate("VerifyForm", "Vui l\303\262ng nh\341\272\255p m\303\243 x\303\241c th\341\273\261c \304\221\306\260\341\273\243c g\341\273\255i \304\221\341\272\277n email c\341\273\247a b\341\272\241n", nullptr));
        backButton->setText(QCoreApplication::translate("VerifyForm", "Quay l\341\272\241i", nullptr));
        resendButton->setText(QCoreApplication::translate("VerifyForm", "G\341\273\255i l\341\272\241i m\303\243", nullptr));
        (void)VerifyForm;
    } // retranslateUi

};

namespace Ui {
    class VerifyForm: public Ui_VerifyForm {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_AUTH_VERIFY_H
