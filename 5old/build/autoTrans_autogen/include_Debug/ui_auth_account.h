/********************************************************************************
** Form generated from reading UI file 'auth_account.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_AUTH_ACCOUNT_H
#define UI_AUTH_ACCOUNT_H

#include <QtCore/QVariant>
#include <QtWidgets/QApplication>
#include <QtWidgets/QFormLayout>
#include <QtWidgets/QHBoxLayout>
#include <QtWidgets/QLabel>
#include <QtWidgets/QPushButton>
#include <QtWidgets/QSpacerItem>
#include <QtWidgets/QToolButton>
#include <QtWidgets/QVBoxLayout>
#include <QtWidgets/QWidget>

QT_BEGIN_NAMESPACE

class Ui_AccountForm
{
public:
    QVBoxLayout *verticalLayout;
    QVBoxLayout *formLayout;
    QVBoxLayout *verticalLayout_2;
    QFormLayout *infoLayout;
    QLabel *nameLabel;
    QLabel *nameValue;
    QLabel *emailLabel;
    QLabel *emailValue;
    QLabel *phoneLabel;
    QLabel *phoneValue;
    QLabel *statusLabel;
    QLabel *statusValue;
    QLabel *trialTimeLabel;
    QLabel *trialTimeValue;
    QPushButton *upgradeButton;
    QSpacerItem *verticalSpacer;
    QHBoxLayout *buttonLayout;
    QSpacerItem *buttonLeftSpacer;
    QToolButton *editButton;
    QToolButton *logoutButton;

    void setupUi(QWidget *AccountForm)
    {
        if (AccountForm->objectName().isEmpty())
            AccountForm->setObjectName("AccountForm");
        AccountForm->resize(320, 400);
        AccountForm->setMinimumSize(QSize(320, 400));
        AccountForm->setMaximumSize(QSize(320, 400));
        verticalLayout = new QVBoxLayout(AccountForm);
        verticalLayout->setSpacing(20);
        verticalLayout->setObjectName("verticalLayout");
        verticalLayout->setContentsMargins(20, 10, 20, 5);
        formLayout = new QVBoxLayout();
        formLayout->setSpacing(20);
        formLayout->setObjectName("formLayout");
        formLayout->setContentsMargins(8, 15, 8, 0);
        verticalLayout_2 = new QVBoxLayout();
        verticalLayout_2->setObjectName("verticalLayout_2");
        infoLayout = new QFormLayout();
        infoLayout->setObjectName("infoLayout");
        infoLayout->setHorizontalSpacing(10);
        infoLayout->setVerticalSpacing(15);
        nameLabel = new QLabel(AccountForm);
        nameLabel->setObjectName("nameLabel");

        infoLayout->setWidget(0, QFormLayout::ItemRole::LabelRole, nameLabel);

        nameValue = new QLabel(AccountForm);
        nameValue->setObjectName("nameValue");
        nameValue->setWordWrap(true);

        infoLayout->setWidget(0, QFormLayout::ItemRole::FieldRole, nameValue);

        emailLabel = new QLabel(AccountForm);
        emailLabel->setObjectName("emailLabel");

        infoLayout->setWidget(1, QFormLayout::ItemRole::LabelRole, emailLabel);

        emailValue = new QLabel(AccountForm);
        emailValue->setObjectName("emailValue");
        emailValue->setWordWrap(true);

        infoLayout->setWidget(1, QFormLayout::ItemRole::FieldRole, emailValue);

        phoneLabel = new QLabel(AccountForm);
        phoneLabel->setObjectName("phoneLabel");

        infoLayout->setWidget(2, QFormLayout::ItemRole::LabelRole, phoneLabel);

        phoneValue = new QLabel(AccountForm);
        phoneValue->setObjectName("phoneValue");
        phoneValue->setWordWrap(true);

        infoLayout->setWidget(2, QFormLayout::ItemRole::FieldRole, phoneValue);

        statusLabel = new QLabel(AccountForm);
        statusLabel->setObjectName("statusLabel");

        infoLayout->setWidget(3, QFormLayout::ItemRole::LabelRole, statusLabel);

        statusValue = new QLabel(AccountForm);
        statusValue->setObjectName("statusValue");

        infoLayout->setWidget(3, QFormLayout::ItemRole::FieldRole, statusValue);

        trialTimeLabel = new QLabel(AccountForm);
        trialTimeLabel->setObjectName("trialTimeLabel");

        infoLayout->setWidget(4, QFormLayout::ItemRole::LabelRole, trialTimeLabel);

        trialTimeValue = new QLabel(AccountForm);
        trialTimeValue->setObjectName("trialTimeValue");

        infoLayout->setWidget(4, QFormLayout::ItemRole::FieldRole, trialTimeValue);


        verticalLayout_2->addLayout(infoLayout);

        upgradeButton = new QPushButton(AccountForm);
        upgradeButton->setObjectName("upgradeButton");
        upgradeButton->setVisible(false);

        verticalLayout_2->addWidget(upgradeButton);

        verticalSpacer = new QSpacerItem(20, 0, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::MinimumExpanding);

        verticalLayout_2->addItem(verticalSpacer);

        buttonLayout = new QHBoxLayout();
        buttonLayout->setSpacing(0);
        buttonLayout->setObjectName("buttonLayout");
        buttonLayout->setContentsMargins(-1, -1, -1, 10);
        buttonLeftSpacer = new QSpacerItem(200, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        buttonLayout->addItem(buttonLeftSpacer);

        editButton = new QToolButton(AccountForm);
        editButton->setObjectName("editButton");
        editButton->setToolButtonStyle(Qt::ToolButtonIconOnly);
        editButton->setAutoRaise(true);

        buttonLayout->addWidget(editButton);

        logoutButton = new QToolButton(AccountForm);
        logoutButton->setObjectName("logoutButton");
        logoutButton->setToolButtonStyle(Qt::ToolButtonIconOnly);
        logoutButton->setAutoRaise(true);

        buttonLayout->addWidget(logoutButton);


        verticalLayout_2->addLayout(buttonLayout);


        formLayout->addLayout(verticalLayout_2);


        verticalLayout->addLayout(formLayout);


        retranslateUi(AccountForm);

        QMetaObject::connectSlotsByName(AccountForm);
    } // setupUi

    void retranslateUi(QWidget *AccountForm)
    {
        nameLabel->setText(QCoreApplication::translate("AccountForm", "H\341\273\215 t\303\252n:", nullptr));
        nameValue->setStyleSheet(QCoreApplication::translate("AccountForm", "font-weight: bold;", nullptr));
        nameValue->setText(QCoreApplication::translate("AccountForm", "-", nullptr));
        emailLabel->setText(QCoreApplication::translate("AccountForm", "Email:", nullptr));
        emailValue->setStyleSheet(QCoreApplication::translate("AccountForm", "font-weight: bold;", nullptr));
        emailValue->setText(QCoreApplication::translate("AccountForm", "-", nullptr));
        phoneLabel->setText(QCoreApplication::translate("AccountForm", "Phone:", nullptr));
        phoneValue->setStyleSheet(QCoreApplication::translate("AccountForm", "font-weight: bold;", nullptr));
        phoneValue->setText(QCoreApplication::translate("AccountForm", "-", nullptr));
        statusLabel->setText(QCoreApplication::translate("AccountForm", "T\303\240i kho\341\272\243n:", nullptr));
        statusValue->setStyleSheet(QCoreApplication::translate("AccountForm", "font-weight: bold; color: green;", nullptr));
        statusValue->setText(QCoreApplication::translate("AccountForm", "\304\220\303\243 x\303\241c th\341\273\261c", nullptr));
        trialTimeLabel->setText(QCoreApplication::translate("AccountForm", "Th\341\273\235i gian c\303\262n l\341\272\241i:", nullptr));
        trialTimeValue->setStyleSheet(QCoreApplication::translate("AccountForm", "font-weight: bold; color: #ff9800;", nullptr));
        trialTimeValue->setText(QCoreApplication::translate("AccountForm", "-", nullptr));
        upgradeButton->setStyleSheet(QCoreApplication::translate("AccountForm", "QPushButton {\n"
"    background-color: #ff9800;\n"
"    color: white;\n"
"    border: none;\n"
"    padding: 12px 24px;\n"
"    border-radius: 6px;\n"
"    font-weight: bold;\n"
"}\n"
"QPushButton:hover {\n"
"    background-color: #f57c00;\n"
"}\n"
"QPushButton:pressed {\n"
"    background-color: #ef6c00;\n"
"}", nullptr));
        upgradeButton->setText(QCoreApplication::translate("AccountForm", "\360\237\224\245 N\303\242ng c\341\272\245p PRO", nullptr));
        editButton->setText(QCoreApplication::translate("AccountForm", "\342\234\217\357\270\217", nullptr));
        logoutButton->setText(QCoreApplication::translate("AccountForm", "\342\233\224", nullptr));
        (void)AccountForm;
    } // retranslateUi

};

namespace Ui {
    class AccountForm: public Ui_AccountForm {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_AUTH_ACCOUNT_H
