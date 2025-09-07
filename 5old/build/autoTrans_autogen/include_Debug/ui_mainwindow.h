/********************************************************************************
** Form generated from reading UI file 'mainwindow.ui'
**
** Created by: Qt User Interface Compiler version 6.9.1
**
** WARNING! All changes made in this file will be lost when recompiling UI file!
********************************************************************************/

#ifndef UI_MAINWINDOW_H
#define UI_MAINWINDOW_H

#include <QtCore/QVariant>
#include <QtGui/QIcon>
#include <QtWidgets/QApplication>
#include <QtWidgets/QCheckBox>
#include <QtWidgets/QComboBox>
#include <QtWidgets/QGridLayout>
#include <QtWidgets/QHBoxLayout>
#include <QtWidgets/QKeySequenceEdit>
#include <QtWidgets/QLabel>
#include <QtWidgets/QMainWindow>
#include <QtWidgets/QPushButton>
#include <QtWidgets/QSlider>
#include <QtWidgets/QSpacerItem>
#include <QtWidgets/QSpinBox>
#include <QtWidgets/QStackedWidget>
#include <QtWidgets/QVBoxLayout>
#include <QtWidgets/QWidget>

QT_BEGIN_NAMESPACE

class Ui_MainWindow
{
public:
    QWidget *centralwidget;
    QVBoxLayout *verticalLayout;
    QHBoxLayout *titleBarLayout;
    QLabel *titleLabel;
    QSpacerItem *titleSpacer;
    QPushButton *infoButton;
    QPushButton *themeDropdownButton;
    QPushButton *userButton;
    QPushButton *minimizeButton;
    QPushButton *closeButton;
    QVBoxLayout *pageContainerLayout;
    QHBoxLayout *buttonBarLayout;
    QPushButton *translatePageButton;
    QPushButton *interfacePageButton;
    QPushButton *popupPageButton;
    QPushButton *shortcutPageButton;
    QPushButton *systemPageButton;
    QStackedWidget *stackedWidget;
    QWidget *translatePage;
    QVBoxLayout *verticalLayout_2;
    QGridLayout *gridLayout;
    QComboBox *secondLanguageCombo;
    QLabel *label;
    QSpacerItem *verticalSpacer;
    QCheckBox *autoTranslateCheckbox;
    QLabel *label_2;
    QComboBox *targetLanguageCombo;
    QSpacerItem *horizontalSpacer_3;
    QWidget *interfacePage;
    QVBoxLayout *verticalLayout_3;
    QGridLayout *gridLayout_2;
    QComboBox *font;
    QLabel *label_9;
    QSlider *horizontalSlider;
    QSpacerItem *verticalSpacer_2;
    QComboBox *ngon_ngu;
    QLabel *label_4;
    QLabel *label_5;
    QComboBox *do_dam;
    QLabel *label_7;
    QSpacerItem *horizontalSpacer_2;
    QWidget *popupPage;
    QVBoxLayout *verticalLayout_4;
    QGridLayout *gridLayout_3;
    QLabel *cho_giay;
    QCheckBox *rememberPositionCheckbox;
    QSpacerItem *verticalSpacer_3;
    QLabel *chieu_dai;
    QSpinBox *popupWidthSpin;
    QSpinBox *popupTimeoutSpin;
    QSpacerItem *horizontalSpacer_6;
    QWidget *shortcutPage;
    QVBoxLayout *verticalLayout_5;
    QGridLayout *gridLayout_4;
    QKeySequenceEdit *translateShortcutEdit;
    QLabel *label_8;
    QSpacerItem *verticalSpacer_4;
    QKeySequenceEdit *replaceShortcutEdit;
    QLabel *label_6;
    QPushButton *learnKeyboardButton;
    QSpacerItem *horizontalSpacer;
    QWidget *systemPage;
    QVBoxLayout *verticalLayout_6;
    QGridLayout *gridLayout_5;
    QCheckBox *startupCheckbox;
    QSpacerItem *verticalSpacer_6;
    QSpacerItem *bottomSpacer;

    void setupUi(QMainWindow *MainWindow)
    {
        if (MainWindow->objectName().isEmpty())
            MainWindow->setObjectName("MainWindow");
        MainWindow->setWindowModality(Qt::NonModal);
        MainWindow->resize(420, 233);
        MainWindow->setMinimumSize(QSize(420, 153));
        MainWindow->setMaximumSize(QSize(420, 432));
        MainWindow->setAnimated(true);
        MainWindow->setTabShape(QTabWidget::Rounded);
        MainWindow->setDockOptions(QMainWindow::AllowTabbedDocks|QMainWindow::AnimatedDocks);
        centralwidget = new QWidget(MainWindow);
        centralwidget->setObjectName("centralwidget");
        centralwidget->setMinimumSize(QSize(420, 175));
        centralwidget->setMaximumSize(QSize(420, 328));
        verticalLayout = new QVBoxLayout(centralwidget);
        verticalLayout->setSpacing(0);
        verticalLayout->setObjectName("verticalLayout");
        verticalLayout->setContentsMargins(0, 0, 0, 0);
        titleBarLayout = new QHBoxLayout();
        titleBarLayout->setSpacing(0);
        titleBarLayout->setObjectName("titleBarLayout");
        titleBarLayout->setContentsMargins(8, 0, 0, 0);
        titleLabel = new QLabel(centralwidget);
        titleLabel->setObjectName("titleLabel");
        QFont font1;
        font1.setPointSize(9);
        titleLabel->setFont(font1);
        titleLabel->setAlignment(Qt::AlignLeading|Qt::AlignLeft|Qt::AlignVCenter);

        titleBarLayout->addWidget(titleLabel);

        titleSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        titleBarLayout->addItem(titleSpacer);

        infoButton = new QPushButton(centralwidget);
        infoButton->setObjectName("infoButton");
        infoButton->setMinimumSize(QSize(32, 32));
        infoButton->setMaximumSize(QSize(32, 32));
        QIcon icon;
        icon.addFile(QString::fromUtf8(":/icon/info.png"), QSize(), QIcon::Mode::Normal, QIcon::State::Off);
        infoButton->setIcon(icon);
        infoButton->setIconSize(QSize(12, 12));
        infoButton->setFlat(true);

        titleBarLayout->addWidget(infoButton);

        themeDropdownButton = new QPushButton(centralwidget);
        themeDropdownButton->setObjectName("themeDropdownButton");
        themeDropdownButton->setMinimumSize(QSize(32, 32));
        themeDropdownButton->setMaximumSize(QSize(32, 32));
        QFont font2;
        font2.setPointSize(12);
        themeDropdownButton->setFont(font2);
        themeDropdownButton->setFlat(true);

        titleBarLayout->addWidget(themeDropdownButton);

        userButton = new QPushButton(centralwidget);
        userButton->setObjectName("userButton");
        userButton->setMinimumSize(QSize(32, 32));
        userButton->setMaximumSize(QSize(32, 32));
        userButton->setFont(font2);
        userButton->setFlat(true);

        titleBarLayout->addWidget(userButton);

        minimizeButton = new QPushButton(centralwidget);
        minimizeButton->setObjectName("minimizeButton");
        minimizeButton->setMinimumSize(QSize(32, 32));
        minimizeButton->setMaximumSize(QSize(32, 32));
        minimizeButton->setFont(font2);
        minimizeButton->setFlat(true);

        titleBarLayout->addWidget(minimizeButton);

        closeButton = new QPushButton(centralwidget);
        closeButton->setObjectName("closeButton");
        closeButton->setMinimumSize(QSize(32, 32));
        closeButton->setMaximumSize(QSize(32, 32));
        closeButton->setFont(font2);
        closeButton->setFlat(true);

        titleBarLayout->addWidget(closeButton);


        verticalLayout->addLayout(titleBarLayout);

        pageContainerLayout = new QVBoxLayout();
        pageContainerLayout->setSpacing(0);
        pageContainerLayout->setObjectName("pageContainerLayout");
        pageContainerLayout->setContentsMargins(0, 0, 0, 0);
        buttonBarLayout = new QHBoxLayout();
        buttonBarLayout->setSpacing(0);
        buttonBarLayout->setObjectName("buttonBarLayout");
        buttonBarLayout->setContentsMargins(0, 0, 0, 0);
        translatePageButton = new QPushButton(centralwidget);
        translatePageButton->setObjectName("translatePageButton");
        QFont font3;
        font3.setPointSize(10);
        translatePageButton->setFont(font3);
        translatePageButton->setCheckable(true);
        translatePageButton->setChecked(true);

        buttonBarLayout->addWidget(translatePageButton);

        interfacePageButton = new QPushButton(centralwidget);
        interfacePageButton->setObjectName("interfacePageButton");
        interfacePageButton->setFont(font3);
        interfacePageButton->setCheckable(true);

        buttonBarLayout->addWidget(interfacePageButton);

        popupPageButton = new QPushButton(centralwidget);
        popupPageButton->setObjectName("popupPageButton");
        popupPageButton->setFont(font3);
        popupPageButton->setCheckable(true);

        buttonBarLayout->addWidget(popupPageButton);

        shortcutPageButton = new QPushButton(centralwidget);
        shortcutPageButton->setObjectName("shortcutPageButton");
        shortcutPageButton->setFont(font3);
        shortcutPageButton->setCheckable(true);

        buttonBarLayout->addWidget(shortcutPageButton);

        systemPageButton = new QPushButton(centralwidget);
        systemPageButton->setObjectName("systemPageButton");
        systemPageButton->setFont(font3);
        systemPageButton->setCheckable(true);

        buttonBarLayout->addWidget(systemPageButton);


        pageContainerLayout->addLayout(buttonBarLayout);

        stackedWidget = new QStackedWidget(centralwidget);
        stackedWidget->setObjectName("stackedWidget");
        stackedWidget->setMinimumSize(QSize(398, 231));
        translatePage = new QWidget();
        translatePage->setObjectName("translatePage");
        verticalLayout_2 = new QVBoxLayout(translatePage);
        verticalLayout_2->setObjectName("verticalLayout_2");
        gridLayout = new QGridLayout();
        gridLayout->setObjectName("gridLayout");
        gridLayout->setHorizontalSpacing(20);
        gridLayout->setVerticalSpacing(5);
        gridLayout->setContentsMargins(50, 2, 50, 10);
        secondLanguageCombo = new QComboBox(translatePage);
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->addItem(QString());
        secondLanguageCombo->setObjectName("secondLanguageCombo");
        secondLanguageCombo->setFont(font3);

        gridLayout->addWidget(secondLanguageCombo, 2, 2, 1, 1);

        label = new QLabel(translatePage);
        label->setObjectName("label");
        label->setFont(font3);

        gridLayout->addWidget(label, 1, 0, 1, 1);

        verticalSpacer = new QSpacerItem(0, 20, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        gridLayout->addItem(verticalSpacer, 3, 0, 1, 1);

        autoTranslateCheckbox = new QCheckBox(translatePage);
        autoTranslateCheckbox->setObjectName("autoTranslateCheckbox");
        autoTranslateCheckbox->setFont(font3);
        autoTranslateCheckbox->setChecked(true);

        gridLayout->addWidget(autoTranslateCheckbox, 0, 0, 1, 3);

        label_2 = new QLabel(translatePage);
        label_2->setObjectName("label_2");
        label_2->setFont(font3);

        gridLayout->addWidget(label_2, 2, 0, 1, 1);

        targetLanguageCombo = new QComboBox(translatePage);
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->addItem(QString());
        targetLanguageCombo->setObjectName("targetLanguageCombo");
        targetLanguageCombo->setFont(font3);

        gridLayout->addWidget(targetLanguageCombo, 1, 2, 1, 1);

        horizontalSpacer_3 = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        gridLayout->addItem(horizontalSpacer_3, 2, 1, 1, 1);


        verticalLayout_2->addLayout(gridLayout);

        stackedWidget->addWidget(translatePage);
        interfacePage = new QWidget();
        interfacePage->setObjectName("interfacePage");
        verticalLayout_3 = new QVBoxLayout(interfacePage);
        verticalLayout_3->setObjectName("verticalLayout_3");
        gridLayout_2 = new QGridLayout();
        gridLayout_2->setObjectName("gridLayout_2");
        gridLayout_2->setHorizontalSpacing(20);
        gridLayout_2->setVerticalSpacing(5);
        gridLayout_2->setContentsMargins(50, 2, 50, 10);
        font = new QComboBox(interfacePage);
        font->addItem(QString());
        font->addItem(QString());
        font->addItem(QString());
        font->addItem(QString());
        font->addItem(QString());
        font->addItem(QString());
        font->setObjectName("font");

        gridLayout_2->addWidget(font, 1, 2, 1, 1);

        label_9 = new QLabel(interfacePage);
        label_9->setObjectName("label_9");
        label_9->setFont(font3);

        gridLayout_2->addWidget(label_9, 2, 0, 1, 1);

        horizontalSlider = new QSlider(interfacePage);
        horizontalSlider->setObjectName("horizontalSlider");
        horizontalSlider->setMinimum(0);
        horizontalSlider->setMaximum(6);
        horizontalSlider->setPageStep(1);
        horizontalSlider->setValue(3);
        horizontalSlider->setOrientation(Qt::Horizontal);

        gridLayout_2->addWidget(horizontalSlider, 2, 2, 1, 1);

        verticalSpacer_2 = new QSpacerItem(0, 40, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        gridLayout_2->addItem(verticalSpacer_2, 4, 0, 1, 1);

        ngon_ngu = new QComboBox(interfacePage);
        ngon_ngu->addItem(QString());
        ngon_ngu->addItem(QString());
        ngon_ngu->addItem(QString());
        ngon_ngu->setObjectName("ngon_ngu");
        ngon_ngu->setFont(font3);

        gridLayout_2->addWidget(ngon_ngu, 0, 2, 1, 1);

        label_4 = new QLabel(interfacePage);
        label_4->setObjectName("label_4");
        label_4->setFont(font3);

        gridLayout_2->addWidget(label_4, 1, 0, 1, 1);

        label_5 = new QLabel(interfacePage);
        label_5->setObjectName("label_5");
        label_5->setFont(font3);

        gridLayout_2->addWidget(label_5, 3, 0, 1, 1);

        do_dam = new QComboBox(interfacePage);
        do_dam->addItem(QString());
        do_dam->addItem(QString());
        do_dam->setObjectName("do_dam");
        do_dam->setFont(font3);

        gridLayout_2->addWidget(do_dam, 3, 2, 1, 1);

        label_7 = new QLabel(interfacePage);
        label_7->setObjectName("label_7");
        label_7->setFont(font3);

        gridLayout_2->addWidget(label_7, 0, 0, 1, 1);

        horizontalSpacer_2 = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        gridLayout_2->addItem(horizontalSpacer_2, 0, 1, 1, 1);


        verticalLayout_3->addLayout(gridLayout_2);

        stackedWidget->addWidget(interfacePage);
        popupPage = new QWidget();
        popupPage->setObjectName("popupPage");
        verticalLayout_4 = new QVBoxLayout(popupPage);
        verticalLayout_4->setObjectName("verticalLayout_4");
        gridLayout_3 = new QGridLayout();
        gridLayout_3->setObjectName("gridLayout_3");
        gridLayout_3->setHorizontalSpacing(20);
        gridLayout_3->setVerticalSpacing(5);
        gridLayout_3->setContentsMargins(50, 2, 50, 10);
        cho_giay = new QLabel(popupPage);
        cho_giay->setObjectName("cho_giay");
        cho_giay->setFont(font3);

        gridLayout_3->addWidget(cho_giay, 1, 0, 1, 1);

        rememberPositionCheckbox = new QCheckBox(popupPage);
        rememberPositionCheckbox->setObjectName("rememberPositionCheckbox");
        rememberPositionCheckbox->setFont(font3);
        rememberPositionCheckbox->setChecked(true);

        gridLayout_3->addWidget(rememberPositionCheckbox, 0, 0, 1, 3);

        verticalSpacer_3 = new QSpacerItem(20, 40, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        gridLayout_3->addItem(verticalSpacer_3, 3, 0, 1, 1);

        chieu_dai = new QLabel(popupPage);
        chieu_dai->setObjectName("chieu_dai");
        chieu_dai->setFont(font3);

        gridLayout_3->addWidget(chieu_dai, 2, 0, 1, 1);

        popupWidthSpin = new QSpinBox(popupPage);
        popupWidthSpin->setObjectName("popupWidthSpin");
        popupWidthSpin->setFont(font3);
        popupWidthSpin->setMinimum(1);
        popupWidthSpin->setMaximum(9999);
        popupWidthSpin->setValue(400);

        gridLayout_3->addWidget(popupWidthSpin, 2, 2, 1, 1);

        popupTimeoutSpin = new QSpinBox(popupPage);
        popupTimeoutSpin->setObjectName("popupTimeoutSpin");
        popupTimeoutSpin->setMinimumSize(QSize(0, 0));
        popupTimeoutSpin->setBaseSize(QSize(0, 0));
        popupTimeoutSpin->setFont(font3);
        popupTimeoutSpin->setMinimum(0);
        popupTimeoutSpin->setMaximum(9999);
        popupTimeoutSpin->setValue(10);

        gridLayout_3->addWidget(popupTimeoutSpin, 1, 2, 1, 1);

        horizontalSpacer_6 = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        gridLayout_3->addItem(horizontalSpacer_6, 2, 1, 1, 1);


        verticalLayout_4->addLayout(gridLayout_3);

        stackedWidget->addWidget(popupPage);
        shortcutPage = new QWidget();
        shortcutPage->setObjectName("shortcutPage");
        verticalLayout_5 = new QVBoxLayout(shortcutPage);
        verticalLayout_5->setObjectName("verticalLayout_5");
        gridLayout_4 = new QGridLayout();
        gridLayout_4->setObjectName("gridLayout_4");
        gridLayout_4->setHorizontalSpacing(20);
        gridLayout_4->setVerticalSpacing(5);
        gridLayout_4->setContentsMargins(50, 2, 50, 10);
        translateShortcutEdit = new QKeySequenceEdit(shortcutPage);
        translateShortcutEdit->setObjectName("translateShortcutEdit");
        translateShortcutEdit->setFont(font3);

        gridLayout_4->addWidget(translateShortcutEdit, 0, 2, 1, 1);

        label_8 = new QLabel(shortcutPage);
        label_8->setObjectName("label_8");
        label_8->setFont(font3);

        gridLayout_4->addWidget(label_8, 1, 0, 1, 1);

        verticalSpacer_4 = new QSpacerItem(20, 40, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        gridLayout_4->addItem(verticalSpacer_4, 3, 0, 1, 1);

        replaceShortcutEdit = new QKeySequenceEdit(shortcutPage);
        replaceShortcutEdit->setObjectName("replaceShortcutEdit");
        replaceShortcutEdit->setFont(font3);

        gridLayout_4->addWidget(replaceShortcutEdit, 1, 2, 1, 1);

        label_6 = new QLabel(shortcutPage);
        label_6->setObjectName("label_6");
        label_6->setFont(font3);

        gridLayout_4->addWidget(label_6, 0, 0, 1, 1);

        learnKeyboardButton = new QPushButton(shortcutPage);
        learnKeyboardButton->setObjectName("learnKeyboardButton");

        gridLayout_4->addWidget(learnKeyboardButton, 2, 0, 1, 3);

        horizontalSpacer = new QSpacerItem(40, 20, QSizePolicy::Policy::Expanding, QSizePolicy::Policy::Minimum);

        gridLayout_4->addItem(horizontalSpacer, 0, 1, 1, 1);


        verticalLayout_5->addLayout(gridLayout_4);

        stackedWidget->addWidget(shortcutPage);
        systemPage = new QWidget();
        systemPage->setObjectName("systemPage");
        verticalLayout_6 = new QVBoxLayout(systemPage);
        verticalLayout_6->setObjectName("verticalLayout_6");
        gridLayout_5 = new QGridLayout();
        gridLayout_5->setObjectName("gridLayout_5");
        gridLayout_5->setContentsMargins(50, -1, 50, -1);
        startupCheckbox = new QCheckBox(systemPage);
        startupCheckbox->setObjectName("startupCheckbox");
        startupCheckbox->setFont(font3);

        gridLayout_5->addWidget(startupCheckbox, 0, 0, 1, 1);

        verticalSpacer_6 = new QSpacerItem(20, 40, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        gridLayout_5->addItem(verticalSpacer_6, 1, 0, 1, 1);


        verticalLayout_6->addLayout(gridLayout_5);

        stackedWidget->addWidget(systemPage);

        pageContainerLayout->addWidget(stackedWidget);

        bottomSpacer = new QSpacerItem(20, 20, QSizePolicy::Policy::Minimum, QSizePolicy::Policy::Expanding);

        pageContainerLayout->addItem(bottomSpacer);


        verticalLayout->addLayout(pageContainerLayout);

        MainWindow->setCentralWidget(centralwidget);

        retranslateUi(MainWindow);

        stackedWidget->setCurrentIndex(0);


        QMetaObject::connectSlotsByName(MainWindow);
    } // setupUi

    void retranslateUi(QMainWindow *MainWindow)
    {
        MainWindow->setWindowTitle(QCoreApplication::translate("MainWindow", "autoTrans", nullptr));
        titleLabel->setText(QCoreApplication::translate("MainWindow", "autoTrans", nullptr));
        infoButton->setText(QString());
        themeDropdownButton->setStyleSheet(QString());
        themeDropdownButton->setText(QCoreApplication::translate("MainWindow", "\360\237\252\204", nullptr));
        userButton->setStyleSheet(QString());
        userButton->setText(QCoreApplication::translate("MainWindow", "\342\230\260", nullptr));
        minimizeButton->setStyleSheet(QString());
        minimizeButton->setText(QCoreApplication::translate("MainWindow", "\342\210\222", nullptr));
        closeButton->setStyleSheet(QString());
        closeButton->setText(QCoreApplication::translate("MainWindow", "\342\234\225", nullptr));
        translatePageButton->setText(QCoreApplication::translate("MainWindow", "D\341\273\213ch", nullptr));
        interfacePageButton->setText(QCoreApplication::translate("MainWindow", "Giao di\341\273\207n", nullptr));
        popupPageButton->setText(QCoreApplication::translate("MainWindow", "Popup", nullptr));
        shortcutPageButton->setText(QCoreApplication::translate("MainWindow", "Ph\303\255m t\341\272\257t", nullptr));
        systemPageButton->setText(QCoreApplication::translate("MainWindow", "H\341\273\207 th\341\273\221ng", nullptr));
        secondLanguageCombo->setItemText(0, QCoreApplication::translate("MainWindow", "Ti\341\272\277ng Anh", nullptr));
        secondLanguageCombo->setItemText(1, QCoreApplication::translate("MainWindow", "Ti\341\272\277ng Vi\341\273\207t", nullptr));
        secondLanguageCombo->setItemText(2, QCoreApplication::translate("MainWindow", "Trung(Gi\341\272\243n th\341\273\203)", nullptr));
        secondLanguageCombo->setItemText(3, QCoreApplication::translate("MainWindow", "Trung(Ph\341\273\223n th\341\273\203)", nullptr));
        secondLanguageCombo->setItemText(4, QCoreApplication::translate("MainWindow", "Nh\341\272\255t", nullptr));
        secondLanguageCombo->setItemText(5, QCoreApplication::translate("MainWindow", "H\303\240n Qu\341\273\221c", nullptr));
        secondLanguageCombo->setItemText(6, QCoreApplication::translate("MainWindow", "\304\220\341\273\251c", nullptr));
        secondLanguageCombo->setItemText(7, QCoreApplication::translate("MainWindow", "Ph\303\241p", nullptr));
        secondLanguageCombo->setItemText(8, QCoreApplication::translate("MainWindow", "Hindi", nullptr));
        secondLanguageCombo->setItemText(9, QCoreApplication::translate("MainWindow", "L\303\240o", nullptr));
        secondLanguageCombo->setItemText(10, QCoreApplication::translate("MainWindow", "Campuchia", nullptr));
        secondLanguageCombo->setItemText(11, QCoreApplication::translate("MainWindow", "Th\303\241i Lan", nullptr));
        secondLanguageCombo->setItemText(12, QCoreApplication::translate("MainWindow", "Nga", nullptr));
        secondLanguageCombo->setItemText(13, QCoreApplication::translate("MainWindow", "\341\272\242 R\341\272\255p", nullptr));
        secondLanguageCombo->setItemText(14, QCoreApplication::translate("MainWindow", "T\303\242y Ban Nha", nullptr));
        secondLanguageCombo->setItemText(15, QCoreApplication::translate("MainWindow", "B\341\273\223 \304\220\303\240o Nha", nullptr));

        label->setText(QCoreApplication::translate("MainWindow", "Ng\303\264n ng\341\273\257 ch\303\255nh:", nullptr));
        autoTranslateCheckbox->setText(QCoreApplication::translate("MainWindow", "D\341\273\213ch t\341\273\261 \304\221\341\273\231ng", nullptr));
        label_2->setText(QCoreApplication::translate("MainWindow", "Ng\303\264n ng\341\273\257 ph\341\273\245:", nullptr));
        targetLanguageCombo->setItemText(0, QCoreApplication::translate("MainWindow", "Ti\341\272\277ng Vi\341\273\207t", nullptr));
        targetLanguageCombo->setItemText(1, QCoreApplication::translate("MainWindow", "Ti\341\272\277ng Anh", nullptr));
        targetLanguageCombo->setItemText(2, QCoreApplication::translate("MainWindow", "Trung(Gi\341\272\243n th\341\273\203)", nullptr));
        targetLanguageCombo->setItemText(3, QCoreApplication::translate("MainWindow", "Trung(Ph\341\273\223n th\341\273\203)", nullptr));
        targetLanguageCombo->setItemText(4, QCoreApplication::translate("MainWindow", "Nh\341\272\255t", nullptr));
        targetLanguageCombo->setItemText(5, QCoreApplication::translate("MainWindow", "H\303\240n Qu\341\273\221c", nullptr));
        targetLanguageCombo->setItemText(6, QCoreApplication::translate("MainWindow", "\304\220\341\273\251c", nullptr));
        targetLanguageCombo->setItemText(7, QCoreApplication::translate("MainWindow", "Ph\303\241p", nullptr));
        targetLanguageCombo->setItemText(8, QCoreApplication::translate("MainWindow", "Hindi", nullptr));
        targetLanguageCombo->setItemText(9, QCoreApplication::translate("MainWindow", "L\303\240o", nullptr));
        targetLanguageCombo->setItemText(10, QCoreApplication::translate("MainWindow", "Campuchia", nullptr));
        targetLanguageCombo->setItemText(11, QCoreApplication::translate("MainWindow", "Th\303\241i Lan", nullptr));
        targetLanguageCombo->setItemText(12, QCoreApplication::translate("MainWindow", "Nga", nullptr));
        targetLanguageCombo->setItemText(13, QCoreApplication::translate("MainWindow", "\341\272\242 R\341\272\255p", nullptr));
        targetLanguageCombo->setItemText(14, QCoreApplication::translate("MainWindow", "T\303\242y Ban Nha", nullptr));
        targetLanguageCombo->setItemText(15, QCoreApplication::translate("MainWindow", "B\341\273\223 \304\220\303\240o Nha", nullptr));

        font->setItemText(0, QCoreApplication::translate("MainWindow", "Segoe Ul", nullptr));
        font->setItemText(1, QCoreApplication::translate("MainWindow", "Arial", nullptr));
        font->setItemText(2, QCoreApplication::translate("MainWindow", "Calibri", nullptr));
        font->setItemText(3, QCoreApplication::translate("MainWindow", "Tahoma", nullptr));
        font->setItemText(4, QCoreApplication::translate("MainWindow", "Times New Roman", nullptr));
        font->setItemText(5, QCoreApplication::translate("MainWindow", "Verdana", nullptr));

        label_9->setText(QCoreApplication::translate("MainWindow", "C\341\273\241 ch\341\273\257", nullptr));
        ngon_ngu->setItemText(0, QCoreApplication::translate("MainWindow", "Auto", nullptr));
        ngon_ngu->setItemText(1, QCoreApplication::translate("MainWindow", "Ti\341\272\277ng Vi\341\273\207t", nullptr));
        ngon_ngu->setItemText(2, QCoreApplication::translate("MainWindow", "Ti\341\272\277ng Anh", nullptr));

        label_4->setText(QCoreApplication::translate("MainWindow", "Font:", nullptr));
        label_5->setText(QCoreApplication::translate("MainWindow", "\304\220\341\273\231 \304\221\341\272\255m:", nullptr));
        do_dam->setItemText(0, QCoreApplication::translate("MainWindow", "M\341\272\267c \304\221\341\273\213nh", nullptr));
        do_dam->setItemText(1, QCoreApplication::translate("MainWindow", "\304\220\341\272\255m", nullptr));

        label_7->setText(QCoreApplication::translate("MainWindow", "Ng\303\264n ng\341\273\257:", nullptr));
        cho_giay->setText(QCoreApplication::translate("MainWindow", "Ch\341\273\235(gi\303\242y):", nullptr));
        rememberPositionCheckbox->setText(QCoreApplication::translate("MainWindow", "Nh\341\273\233 v\341\273\213 tr\303\255 popup", nullptr));
        chieu_dai->setText(QCoreApplication::translate("MainWindow", "Chi\341\273\201u d\303\240i:", nullptr));
        translateShortcutEdit->setKeySequence(QCoreApplication::translate("MainWindow", "Ctrl+Q", nullptr));
        label_8->setText(QCoreApplication::translate("MainWindow", "Ph\303\255m t\341\272\257t thay th\341\272\277:", nullptr));
        replaceShortcutEdit->setKeySequence(QCoreApplication::translate("MainWindow", "Ctrl+Shift+Q", nullptr));
        label_6->setText(QCoreApplication::translate("MainWindow", "Ph\303\255m t\341\272\257t d\341\273\213ch:", nullptr));
        learnKeyboardButton->setText(QCoreApplication::translate("MainWindow", "H\341\273\215c ph\303\255m Fn", nullptr));
        startupCheckbox->setText(QCoreApplication::translate("MainWindow", "Kh\341\273\237i \304\221\341\273\231ng c\303\271ng Windows", nullptr));
    } // retranslateUi

};

namespace Ui {
    class MainWindow: public Ui_MainWindow {};
} // namespace Ui

QT_END_NAMESPACE

#endif // UI_MAINWINDOW_H
