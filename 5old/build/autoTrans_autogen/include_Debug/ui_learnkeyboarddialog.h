/********************************************************************************
** Form generated from reading UI file 'learnkeyboarddialog.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_LEARNKEYBOARDDIALOG_H
#define UI_LEARNKEYBOARDDIALOG_H

#include <QtCore/QVariant>
#include <QtWidgets/QApplication>
#include <QtWidgets/QDialog>
#include <QtWidgets/QGridLayout>
#include <QtWidgets/QLabel>
#include <QtWidgets/QPushButton>
#include <QtWidgets/QVBoxLayout>
#include <QtWidgets/QWidget>

QT_BEGIN_NAMESPACE

class Ui_LearnKeyboardDialog
{
public:
    QVBoxLayout *verticalLayout;
    QWidget *widget;
    QVBoxLayout *verticalLayout_2;
    QGridLayout *gridLayout;
    QLabel *instructionLabel;
    QPushButton *cancelButton;

    void setupUi(QDialog *LearnKeyboardDialog)
    {
        if (LearnKeyboardDialog->objectName().isEmpty())
            LearnKeyboardDialog->setObjectName("LearnKeyboardDialog");
        LearnKeyboardDialog->resize(265, 210);
        LearnKeyboardDialog->setMinimumSize(QSize(265, 210));
        LearnKeyboardDialog->setMaximumSize(QSize(268, 210));
        LearnKeyboardDialog->setStyleSheet(QString::fromUtf8("font-family: \"Segoe UI\", Tahoma, Geneva, Verdana, sans-serif;"));
        LearnKeyboardDialog->setModal(true);
        verticalLayout = new QVBoxLayout(LearnKeyboardDialog);
        verticalLayout->setObjectName("verticalLayout");
        widget = new QWidget(LearnKeyboardDialog);
        widget->setObjectName("widget");
        verticalLayout_2 = new QVBoxLayout(widget);
        verticalLayout_2->setObjectName("verticalLayout_2");
        gridLayout = new QGridLayout();
        gridLayout->setSpacing(30);
        gridLayout->setObjectName("gridLayout");
        gridLayout->setContentsMargins(0, 0, 0, 0);
        instructionLabel = new QLabel(widget);
        instructionLabel->setObjectName("instructionLabel");
        QFont font;
        font.setFamilies({QString::fromUtf8("Segoe UI,Tahoma,Geneva,Verdana,sans-serif")});
        instructionLabel->setFont(font);
        instructionLabel->setStyleSheet(QString::fromUtf8(""));
        instructionLabel->setAlignment(Qt::AlignCenter);

        gridLayout->addWidget(instructionLabel, 0, 0, 1, 2);

        cancelButton = new QPushButton(widget);
        cancelButton->setObjectName("cancelButton");
        cancelButton->setFont(font);

        gridLayout->addWidget(cancelButton, 1, 0, 1, 2);


        verticalLayout_2->addLayout(gridLayout);


        verticalLayout->addWidget(widget);


        retranslateUi(LearnKeyboardDialog);

        QMetaObject::connectSlotsByName(LearnKeyboardDialog);
    } // setupUi

    void retranslateUi(QDialog *LearnKeyboardDialog)
    {
        instructionLabel->setText(QCoreApplication::translate("LearnKeyboardDialog", "H\303\243y nh\341\272\245n ph\303\255m Fn", nullptr));
        cancelButton->setText(QCoreApplication::translate("LearnKeyboardDialog", "H\341\273\247y", nullptr));
        (void)LearnKeyboardDialog;
    } // retranslateUi

};

namespace Ui {
    class LearnKeyboardDialog: public Ui_LearnKeyboardDialog {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_LEARNKEYBOARDDIALOG_H
