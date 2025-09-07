/********************************************************************************
** Form generated from reading UI file 'auth_container.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_AUTH_CONTAINER_H
#define UI_AUTH_CONTAINER_H

#include <QtCore/QVariant>
#include <QtWidgets/QApplication>
#include <QtWidgets/QDialog>
#include <QtWidgets/QStackedWidget>
#include <QtWidgets/QVBoxLayout>

QT_BEGIN_NAMESPACE

class Ui_AuthContainer
{
public:
    QVBoxLayout *verticalLayout;
    QStackedWidget *stackedWidget;

    void setupUi(QDialog *AuthContainer)
    {
        if (AuthContainer->objectName().isEmpty())
            AuthContainer->setObjectName("AuthContainer");
        AuthContainer->resize(320, 400);
        AuthContainer->setMinimumSize(QSize(320, 400));
        AuthContainer->setMaximumSize(QSize(320, 400));
        AuthContainer->setModal(true);
        verticalLayout = new QVBoxLayout(AuthContainer);
        verticalLayout->setSpacing(0);
        verticalLayout->setObjectName("verticalLayout");
        verticalLayout->setContentsMargins(0, 0, 0, 0);
        stackedWidget = new QStackedWidget(AuthContainer);
        stackedWidget->setObjectName("stackedWidget");

        verticalLayout->addWidget(stackedWidget);


        retranslateUi(AuthContainer);

        stackedWidget->setCurrentIndex(0);


        QMetaObject::connectSlotsByName(AuthContainer);
    } // setupUi

    void retranslateUi(QDialog *AuthContainer)
    {
        AuthContainer->setWindowTitle(QCoreApplication::translate("AuthContainer", "\304\220\304\203ng nh\341\272\255p \304\221\341\273\203 s\341\273\255 d\341\273\245ng app", nullptr));
    } // retranslateUi

};

namespace Ui {
    class AuthContainer: public Ui_AuthContainer {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_AUTH_CONTAINER_H
