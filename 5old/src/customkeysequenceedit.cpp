#include "customkeysequenceedit.h"
#include <QPainter>
#include <QStyleOption>
#include <QStyle>

CustomKeySequenceEdit::CustomKeySequenceEdit(QWidget *parent)
    : QKeySequenceEdit(parent)
{
}

void CustomKeySequenceEdit::setKeySequenceWithFn(const QString &sequence)
{
    
    if (sequence.contains("Fn")) {
        // Hiển thị text tùy chỉnh với "Fn"
        customDisplayText = sequence;
        hasCustomText = true;
        
        // Set F24 vào QKeySequence để Qt không lỗi
        QString qtSequence = sequence;
        qtSequence.replace("Fn", "F24");
        setKeySequence(QKeySequence(qtSequence));
        
    } else {
        // Sequence bình thường
        hasCustomText = false;
        setKeySequence(QKeySequence(sequence));
    }
    
    update(); // Trigger repaint
}

QString CustomKeySequenceEdit::getKeySequenceWithFn() const
{
    if (hasCustomText) {
        return customDisplayText;
    } else {
        return keySequence().toString();
    }
}

void CustomKeySequenceEdit::paintEvent(QPaintEvent *event)
{
    if (hasCustomText) {
        // Vẽ custom text
        QPainter painter(this);
        painter.setRenderHint(QPainter::Antialiasing);
        
        // Lấy style để vẽ giống QKeySequenceEdit
        QStyleOption opt;
        opt.initFrom(this);
        
        // Vẽ background
        style()->drawPrimitive(QStyle::PE_PanelLineEdit, &opt, &painter, this);
        
        // Vẽ text
        QRect textRect = style()->subElementRect(QStyle::SE_LineEditContents, &opt, this);
        textRect.adjust(4, 0, -4, 0); // Padding
        
        painter.setPen(palette().text().color());
        painter.drawText(textRect, Qt::AlignLeft | Qt::AlignVCenter, customDisplayText);
        

    } else {
        // Sử dụng paint mặc định
        QKeySequenceEdit::paintEvent(event);
    }
}
