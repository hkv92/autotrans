/********************************************************************************
** Form generated from reading UI file 'auth_payment.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_AUTH_PAYMENT_H
#define UI_AUTH_PAYMENT_H

#include <QtCore/QVariant>
#include <QtWidgets/QApplication>
#include <QtWidgets/QFormLayout>
#include <QtWidgets/QGroupBox>
#include <QtWidgets/QLabel>
#include <QtWidgets/QVBoxLayout>
#include <QtWidgets/QWidget>

QT_BEGIN_NAMESPACE

class Ui_AuthPayment
{
public:
    QVBoxLayout *verticalLayout;
    QLabel *priceLabel;
    QLabel *qrLabel;
    QGroupBox *bankInfoGroup;
    QFormLayout *formLayout;
    QLabel *bankNameLabel;
    QLabel *bankNameValue;
    QLabel *accountLabel;
    QLabel *accountValue;
    QLabel *ownerLabel;
    QLabel *ownerValue;
    QLabel *contentLabel;
    QLabel *contentValue;
    QLabel *statusLabel;

    void setupUi(QWidget *AuthPayment)
    {
        if (AuthPayment->objectName().isEmpty())
            AuthPayment->setObjectName("AuthPayment");
        AuthPayment->resize(320, 400);
        verticalLayout = new QVBoxLayout(AuthPayment);
        verticalLayout->setSpacing(12);
        verticalLayout->setObjectName("verticalLayout");
        verticalLayout->setContentsMargins(8, 15, 8, 25);
        priceLabel = new QLabel(AuthPayment);
        priceLabel->setObjectName("priceLabel");
        priceLabel->setAlignment(Qt::AlignCenter);

        verticalLayout->addWidget(priceLabel);

        qrLabel = new QLabel(AuthPayment);
        qrLabel->setObjectName("qrLabel");
        qrLabel->setMinimumSize(QSize(170, 170));
        qrLabel->setMaximumSize(QSize(170, 170));
        qrLabel->setAlignment(Qt::AlignCenter);

        verticalLayout->addWidget(qrLabel, 0, Qt::AlignCenter);

        bankInfoGroup = new QGroupBox(AuthPayment);
        bankInfoGroup->setObjectName("bankInfoGroup");
        formLayout = new QFormLayout(bankInfoGroup);
        formLayout->setObjectName("formLayout");
        bankNameLabel = new QLabel(bankInfoGroup);
        bankNameLabel->setObjectName("bankNameLabel");

        formLayout->setWidget(0, QFormLayout::ItemRole::LabelRole, bankNameLabel);

        bankNameValue = new QLabel(bankInfoGroup);
        bankNameValue->setObjectName("bankNameValue");

        formLayout->setWidget(0, QFormLayout::ItemRole::FieldRole, bankNameValue);

        accountLabel = new QLabel(bankInfoGroup);
        accountLabel->setObjectName("accountLabel");

        formLayout->setWidget(1, QFormLayout::ItemRole::LabelRole, accountLabel);

        accountValue = new QLabel(bankInfoGroup);
        accountValue->setObjectName("accountValue");

        formLayout->setWidget(1, QFormLayout::ItemRole::FieldRole, accountValue);

        ownerLabel = new QLabel(bankInfoGroup);
        ownerLabel->setObjectName("ownerLabel");

        formLayout->setWidget(2, QFormLayout::ItemRole::LabelRole, ownerLabel);

        ownerValue = new QLabel(bankInfoGroup);
        ownerValue->setObjectName("ownerValue");

        formLayout->setWidget(2, QFormLayout::ItemRole::FieldRole, ownerValue);

        contentLabel = new QLabel(bankInfoGroup);
        contentLabel->setObjectName("contentLabel");

        formLayout->setWidget(3, QFormLayout::ItemRole::LabelRole, contentLabel);

        contentValue = new QLabel(bankInfoGroup);
        contentValue->setObjectName("contentValue");

        formLayout->setWidget(3, QFormLayout::ItemRole::FieldRole, contentValue);


        verticalLayout->addWidget(bankInfoGroup);

        statusLabel = new QLabel(AuthPayment);
        statusLabel->setObjectName("statusLabel");
        statusLabel->setAlignment(Qt::AlignCenter);

        verticalLayout->addWidget(statusLabel);


        retranslateUi(AuthPayment);

        QMetaObject::connectSlotsByName(AuthPayment);
    } // setupUi

    void retranslateUi(QWidget *AuthPayment)
    {
        AuthPayment->setWindowTitle(QCoreApplication::translate("AuthPayment", "Thanh to\303\241n PRO", nullptr));
        priceLabel->setText(QCoreApplication::translate("AuthPayment", "Gi\303\241: 199,000 VND", nullptr));
        priceLabel->setStyleSheet(QCoreApplication::translate("AuthPayment", "font-size: 14px; font-weight: bold; color: #FF9800;", nullptr));
        qrLabel->setText(QCoreApplication::translate("AuthPayment", "\304\220ang t\341\272\241o QR code...", nullptr));
        qrLabel->setStyleSheet(QCoreApplication::translate("AuthPayment", "border: 1px solid #ccc; background-color: #f9f9f9;", nullptr));
        bankInfoGroup->setTitle(QCoreApplication::translate("AuthPayment", "Th\303\264ng tin chuy\341\273\203n kho\341\272\243n", nullptr));
        bankInfoGroup->setStyleSheet(QCoreApplication::translate("AuthPayment", "QGroupBox::title { color: #888; }", nullptr));
        bankNameLabel->setText(QCoreApplication::translate("AuthPayment", "Ng\303\242n h\303\240ng:", nullptr));
        bankNameValue->setText(QCoreApplication::translate("AuthPayment", "Ng\303\242n H\303\240ng OCB", nullptr));
        bankNameValue->setStyleSheet(QCoreApplication::translate("AuthPayment", "font-weight: bold;", nullptr));
        accountLabel->setText(QCoreApplication::translate("AuthPayment", "S\341\273\221 t\303\240i kho\341\272\243n:", nullptr));
        accountValue->setText(QCoreApplication::translate("AuthPayment", "SEP221292", nullptr));
        accountValue->setStyleSheet(QCoreApplication::translate("AuthPayment", "font-weight: bold;", nullptr));
        ownerLabel->setText(QCoreApplication::translate("AuthPayment", "Ch\341\273\247 t\303\240i kho\341\272\243n:", nullptr));
        ownerValue->setText(QCoreApplication::translate("AuthPayment", "NGUY\341\273\204N L\303\212 THU\341\272\246N", nullptr));
        ownerValue->setStyleSheet(QCoreApplication::translate("AuthPayment", "font-weight: bold;", nullptr));
        contentLabel->setText(QCoreApplication::translate("AuthPayment", "N\341\273\231i dung:", nullptr));
        contentValue->setText(QCoreApplication::translate("AuthPayment", "autotrans123456", nullptr));
        contentValue->setStyleSheet(QCoreApplication::translate("AuthPayment", "font-weight: bold; color: #f44336;", nullptr));
        statusLabel->setText(QCoreApplication::translate("AuthPayment", "Qu\303\251t m\303\243 ho\341\272\267c nh\341\272\255p \304\221\303\272ng th\303\264ng tin \304\221\341\273\203 thanh to\303\241n", nullptr));
        statusLabel->setStyleSheet(QCoreApplication::translate("AuthPayment", "color: #888; font-size: 12px;", nullptr));
    } // retranslateUi

};

namespace Ui {
    class AuthPayment: public Ui_AuthPayment {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_AUTH_PAYMENT_H
