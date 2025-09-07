/********************************************************************************
** Form generated from reading UI file 'auth_reset.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_AUTH_RESET_H
#define UI_AUTH_RESET_H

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

class Ui_ResetForm
{
public:
    QVBoxLayout *verticalLayout;
    QVBoxLayout *formLayout;
    QLabel *instructionLabel;
    QVBoxLayout *fieldsLayout;
    QHBoxLayout *passwordContainer;
    QSpacerItem *passwordLeftSpacer;
    QLineEdit *passwordEdit;
    QSpacerItem *passwordRightSpacer;
    QVBoxLayout *verticalLayout_2;
    QHBoxLayout *buttonContainer;
    QPushButton *resetButton;
    QHBoxLayout *backContainer;
    QSpacerItem *backLeftSpacer;
    QPushButton *backButton;
    QSpacerItem *backRightSpacer;
    QSpacerItem *verticalSpacer;

    void setupUi(QWidget *ResetForm)
    {
        if (ResetForm->objectName().isEmpty())
            ResetForm->setObjectName("ResetForm");
        ResetForm->resize(320, 400);
        ResetForm->setMinimumSize(QSize(320, 400));
        ResetForm->setMaximumSize(QSize(320, 400));
        verticalLayout = new QVBoxLayout(ResetForm);
        verticalLayout->setSpacing(20);
        verticalLayout->setObjectName("verticalLayout");
        verticalLayout->setContentsMargins(20, 10, 20, 20);
        formLayout = new QVBoxLayout();
        formLayout->setSpacing(20);
        formLayout->setObjectName("formLayout");
        formLayout->setContentsMargins(12, 15, 12, 0);
        instructionLabel = new QLabel(ResetForm);
        instructionLabel->setObjectName("instructionLabel");
        instructionLabel->setAlignment(Qt::AlignCenter);
        instructionLabel->setWordWrap(true);

        formLayout->addWidget(instructionLabel);

        fieldsLayout = new QVBoxLayout();
        fieldsLayout->setSpacing(15);
        fieldsLayout->setObjectName("fieldsLayout");
        passwordContainer = new QHBoxLayout();
        passwordContainer->setObjectName("passwordContainer");
        passwordLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        passwordContainer->addItem(passwordLeftSpacer);

        passwordEdit = new QLineEdit(ResetForm);
        passwordEdit->setObjectName("passwordEdit");
        passwordEdit->setMinimumSize(QSize(250, 0));
        passwordEdit->setEchoMode(QLineEdit::Normal);

        passwordContainer->addWidget(passwordEdit);

        passwordRightSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        passwordContainer->addItem(passwordRightSpacer);


        fieldsLayout->addLayout(passwordContainer);


        formLayout->addLayout(fieldsLayout);

        verticalLayout_2 = new QVBoxLayout();
        verticalLayout_2->setSpacing(8);
        verticalLayout_2->setObjectName("verticalLayout_2");
        verticalLayout_2->setContentsMargins(0, 0, 0, 0);
        buttonContainer = new QHBoxLayout();
        buttonContainer->setObjectName("buttonContainer");
        resetButton = new QPushButton(ResetForm);
        resetButton->setObjectName("resetButton");
        resetButton->setMinimumSize(QSize(250, 0));

        buttonContainer->addWidget(resetButton);


        verticalLayout_2->addLayout(buttonContainer);

        backContainer = new QHBoxLayout();
        backContainer->setSpacing(0);
        backContainer->setObjectName("backContainer");
        backLeftSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        backContainer->addItem(backLeftSpacer);

        backButton = new QPushButton(ResetForm);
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


        retranslateUi(ResetForm);

        QMetaObject::connectSlotsByName(ResetForm);
    } // setupUi

    void retranslateUi(QWidget *ResetForm)
    {
        instructionLabel->setText(QCoreApplication::translate("ResetForm", "Nh\341\272\255p m\341\272\255t kh\341\272\251u m\341\273\233i cho t\303\240i kho\341\272\243n c\341\273\247a b\341\272\241n", nullptr));
        passwordEdit->setPlaceholderText(QCoreApplication::translate("ResetForm", "M\341\272\255t kh\341\272\251u m\341\273\233i", nullptr));
        resetButton->setText(QCoreApplication::translate("ResetForm", "\304\220\341\272\267t l\341\272\241i m\341\272\255t kh\341\272\251u", nullptr));
        backButton->setText(QCoreApplication::translate("ResetForm", "Quay l\341\272\241i \304\221\304\203ng nh\341\272\255p", nullptr));
        (void)ResetForm;
    } // retranslateUi

};

namespace Ui {
    class ResetForm: public Ui_ResetForm {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_AUTH_RESET_H
