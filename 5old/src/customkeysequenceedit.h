#ifndef CUSTOMKEYSEQUENCEEDIT_H
#define CUSTOMKEYSEQUENCEEDIT_H

#include <QKeySequenceEdit>
#include <QKeySequence>
#include <QString>

class CustomKeySequenceEdit : public QKeySequenceEdit
{
    Q_OBJECT

public:
    explicit CustomKeySequenceEdit(QWidget *parent = nullptr);
    
    // Override để hiển thị "Fn" thay vì "F24"
    void setKeySequenceWithFn(const QString &sequence);
    QString getKeySequenceWithFn() const;

protected:
    // Override để hiển thị custom text
    void paintEvent(QPaintEvent *event) override;

private:
    QString customDisplayText;  // Text tùy chỉnh để hiển thị
    bool hasCustomText = false; // Flag để biết có custom text hay không
};

#endif // CUSTOMKEYSEQUENCEEDIT_H
