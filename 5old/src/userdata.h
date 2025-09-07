#ifndef USERDATA_H
#define USERDATA_H

#include <QString>

struct UserData {
    int id;
    QString fullName;
    QString email;
    QString phone;
    QString status;           // "pending", "trial", "pro"
    // REMOVED: expiryDate - PRO is lifetime activation, no expiry needed
    QString trialStartTimestamp; // For precise trial calculation
    QString lastLoginTime;    // For auto-logout time checking
    QString activationToken;
    QString resetToken;
    QString otpCode;
    QString password;         // For auto-login after verification
    bool isLoggedIn;
    bool deviceVerificationRequired;

    UserData() : id(0), isLoggedIn(false), deviceVerificationRequired(false) {}
};

#endif // USERDATA_H
