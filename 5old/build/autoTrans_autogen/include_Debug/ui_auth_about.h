/********************************************************************************
** Form generated from reading UI file 'auth_about.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_AUTH_ABOUT_H
#define UI_AUTH_ABOUT_H

#include <QtCore/QVariant>
#include <QtWidgets/QApplication>
#include <QtWidgets/QLabel>
#include <QtWidgets/QSpacerItem>
#include <QtWidgets/QVBoxLayout>
#include <QtWidgets/QWidget>

QT_BEGIN_NAMESPACE

class Ui_AboutForm
{
public:
    QVBoxLayout *verticalLayout;
    QVBoxLayout *formLayout;
    QLabel *appNameLabel;
    QLabel *descriptionLabel;
    QLabel *featuresLabel;
    QLabel *contactLabel;
    QSpacerItem *verticalSpacer;

    void setupUi(QWidget *AboutForm)
    {
        if (AboutForm->objectName().isEmpty())
            AboutForm->setObjectName("AboutForm");
        AboutForm->resize(320, 400);
        AboutForm->setMinimumSize(QSize(320, 400));
        AboutForm->setMaximumSize(QSize(320, 400));
        verticalLayout = new QVBoxLayout(AboutForm);
        verticalLayout->setSpacing(20);
        verticalLayout->setObjectName("verticalLayout");
        verticalLayout->setContentsMargins(20, 10, 20, 5);
        formLayout = new QVBoxLayout();
        formLayout->setSpacing(10);
        formLayout->setObjectName("formLayout");
        formLayout->setContentsMargins(8, 15, 8, 0);
        appNameLabel = new QLabel(AboutForm);
        appNameLabel->setObjectName("appNameLabel");
        QFont font;
        font.setPointSize(18);
        font.setBold(true);
        appNameLabel->setFont(font);
        appNameLabel->setAlignment(Qt::AlignLeading|Qt::AlignLeft|Qt::AlignTop);

        formLayout->addWidget(appNameLabel);

        descriptionLabel = new QLabel(AboutForm);
        descriptionLabel->setObjectName("descriptionLabel");
        QFont font1;
        font1.setPointSize(9);
        descriptionLabel->setFont(font1);
        descriptionLabel->setAlignment(Qt::AlignLeading|Qt::AlignLeft|Qt::AlignTop);
        descriptionLabel->setWordWrap(true);

        formLayout->addWidget(descriptionLabel);

        featuresLabel = new QLabel(AboutForm);
        featuresLabel->setObjectName("featuresLabel");
        featuresLabel->setFont(font1);
        featuresLabel->setAlignment(Qt::AlignLeading|Qt::AlignLeft|Qt::AlignTop);
        featuresLabel->setWordWrap(true);

        formLayout->addWidget(featuresLabel);

        contactLabel = new QLabel(AboutForm);
        contactLabel->setObjectName("contactLabel");
        contactLabel->setFont(font1);
        contactLabel->setAlignment(Qt::AlignLeading|Qt::AlignLeft|Qt::AlignTop);
        contactLabel->setWordWrap(true);

        formLayout->addWidget(contactLabel);

        verticalSpacer = new QSpacerItem(20, 40, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        formLayout->addItem(verticalSpacer);


        verticalLayout->addLayout(formLayout);


        retranslateUi(AboutForm);

        QMetaObject::connectSlotsByName(AboutForm);
    } // setupUi

    void retranslateUi(QWidget *AboutForm)
    {
        appNameLabel->setText(QCoreApplication::translate("AboutForm", "autoTrans Ver0.1", nullptr));
        descriptionLabel->setText(QCoreApplication::translate("AboutForm", "Tool d\341\273\213ch thu\341\272\255t t\341\273\261 \304\221\341\273\231ng \304\221a ng\303\264n ng\341\273\257", nullptr));
        featuresLabel->setText(QCoreApplication::translate("AboutForm", "\342\234\250 T\303\255nh n\304\203ng ch\303\255nh:\n"
"\n"
"\342\200\242 D\341\273\213ch thu\341\272\255t t\341\273\261 \304\221\341\273\231ng t\341\273\253 clipboard\n"
"\342\200\242 H\341\273\227 tr\341\273\243 ph\303\255m t\341\272\257t\n"
"\342\200\242 T\303\255ch h\341\273\243p Google D\341\273\213ch\n"
"\342\200\242 Giao di\341\273\207n th\303\242n thi\341\273\207n", nullptr));
        contactLabel->setText(QCoreApplication::translate("AboutForm", "M\341\273\215i th\303\264ng tin \304\221\303\263ng g\303\263p v\303\240 khi\341\272\277u n\341\272\241i xin vui l\303\262ng g\341\273\255i v\341\273\201 \304\221\341\273\213a ch\341\273\211 aiautotool@gmail.com. \304\220\341\273\231i ng\305\251 aiautotool s\341\272\275 ph\341\272\243n h\341\273\223i s\341\273\233m nh\341\272\245t c\303\263 th\341\273\203.", nullptr));
        (void)AboutForm;
    } // retranslateUi

};

namespace Ui {
    class AboutForm: public Ui_AboutForm {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_AUTH_ABOUT_H
