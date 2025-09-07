/********************************************************************************
** Form generated from reading UI file 'popupwindow.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_POPUPWINDOW_H
#define UI_POPUPWINDOW_H

#include <QtCore/QVariant>
#include <QtWidgets/QApplication>
#include <QtWidgets/QDialog>
#include <QtWidgets/QHBoxLayout>
#include <QtWidgets/QPushButton>
#include <QtWidgets/QSpacerItem>
#include <QtWidgets/QTextEdit>
#include <QtWidgets/QVBoxLayout>
#include <QtWidgets/QWidget>

QT_BEGIN_NAMESPACE

class Ui_PopupWindow
{
public:
    QVBoxLayout *verticalLayout;
    QWidget *contentWidget;
    QVBoxLayout *contentLayout;
    QTextEdit *textEdit;
    QWidget *customTitleBar;
    QHBoxLayout *titleBarLayout;
    QSpacerItem *horizontalSpacer;
    QPushButton *copyButton;
    QPushButton *lockButton;
    QPushButton *pinButton;
    QPushButton *closeButton;

    void setupUi(QDialog *PopupWindow)
    {
        if (PopupWindow->objectName().isEmpty())
            PopupWindow->setObjectName("PopupWindow");
        PopupWindow->resize(429, 200);
        PopupWindow->setStyleSheet(QString::fromUtf8("font-family: \"Segoe UI\", Tahoma, Geneva, Verdana, sans-serif;"));
        verticalLayout = new QVBoxLayout(PopupWindow);
        verticalLayout->setSpacing(0);
        verticalLayout->setObjectName("verticalLayout");
        verticalLayout->setContentsMargins(0, 0, 0, 0);
        contentWidget = new QWidget(PopupWindow);
        contentWidget->setObjectName("contentWidget");
        contentLayout = new QVBoxLayout(contentWidget);
        contentLayout->setSpacing(5);
        contentLayout->setObjectName("contentLayout");
        contentLayout->setContentsMargins(5, 5, 5, 5);
        textEdit = new QTextEdit(contentWidget);
        textEdit->setObjectName("textEdit");
        QFont font;
        font.setFamilies({QString::fromUtf8("Segoe UI,Tahoma,Geneva,Verdana,sans-serif")});
        textEdit->setFont(font);

        contentLayout->addWidget(textEdit);


        verticalLayout->addWidget(contentWidget);

        customTitleBar = new QWidget(PopupWindow);
        customTitleBar->setObjectName("customTitleBar");
        customTitleBar->setMinimumSize(QSize(0, 20));
        customTitleBar->setMaximumSize(QSize(16777215, 20));
        titleBarLayout = new QHBoxLayout(customTitleBar);
        titleBarLayout->setSpacing(2);
        titleBarLayout->setObjectName("titleBarLayout");
        titleBarLayout->setContentsMargins(2, 1, 2, 1);
        horizontalSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        titleBarLayout->addItem(horizontalSpacer);

        copyButton = new QPushButton(customTitleBar);
        copyButton->setObjectName("copyButton");
        copyButton->setMinimumSize(QSize(18, 18));
        copyButton->setMaximumSize(QSize(18, 18));

        titleBarLayout->addWidget(copyButton);

        lockButton = new QPushButton(customTitleBar);
        lockButton->setObjectName("lockButton");
        lockButton->setMinimumSize(QSize(18, 18));
        lockButton->setMaximumSize(QSize(18, 18));

        titleBarLayout->addWidget(lockButton);

        pinButton = new QPushButton(customTitleBar);
        pinButton->setObjectName("pinButton");
        pinButton->setMinimumSize(QSize(18, 18));
        pinButton->setMaximumSize(QSize(18, 18));

        titleBarLayout->addWidget(pinButton);

        closeButton = new QPushButton(customTitleBar);
        closeButton->setObjectName("closeButton");
        closeButton->setMinimumSize(QSize(18, 18));
        closeButton->setMaximumSize(QSize(18, 18));

        titleBarLayout->addWidget(closeButton);


        verticalLayout->addWidget(customTitleBar);


        retranslateUi(PopupWindow);

        QMetaObject::connectSlotsByName(PopupWindow);
    } // setupUi

    void retranslateUi(QDialog *PopupWindow)
    {
        PopupWindow->setWindowTitle(QCoreApplication::translate("PopupWindow", "K\341\272\277t qu\341\272\243 d\341\273\213ch", nullptr));
#if QT_CONFIG(tooltip)
        copyButton->setToolTip(QCoreApplication::translate("PopupWindow", "Copy to\303\240n b\341\273\231 v\304\203n b\341\272\243n", nullptr));
#endif // QT_CONFIG(tooltip)
        copyButton->setText(QCoreApplication::translate("PopupWindow", "\360\237\223\213", nullptr));
#if QT_CONFIG(tooltip)
        lockButton->setToolTip(QCoreApplication::translate("PopupWindow", "Kh\303\263a \304\221\341\273\203 tr\303\241nh ch\341\273\215n nh\341\272\247m text", nullptr));
#endif // QT_CONFIG(tooltip)
        lockButton->setText(QCoreApplication::translate("PopupWindow", "\360\237\224\223", nullptr));
#if QT_CONFIG(tooltip)
        pinButton->setToolTip(QCoreApplication::translate("PopupWindow", "Ghim popup lu\303\264n hi\341\273\203n th\341\273\213 tr\303\252n c\303\271ng", nullptr));
#endif // QT_CONFIG(tooltip)
        pinButton->setText(QCoreApplication::translate("PopupWindow", "\360\237\223\214", nullptr));
#if QT_CONFIG(tooltip)
        closeButton->setToolTip(QCoreApplication::translate("PopupWindow", "\304\220\303\263ng popup", nullptr));
#endif // QT_CONFIG(tooltip)
        closeButton->setText(QCoreApplication::translate("PopupWindow", "\342\234\225", nullptr));
    } // retranslateUi

};

namespace Ui {
    class PopupWindow: public Ui_PopupWindow {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_POPUPWINDOW_H
