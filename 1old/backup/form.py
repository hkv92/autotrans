from PyQt5.QtWidgets import (QDialog, QVBoxLayout, QHBoxLayout, QLabel, 
                            QLineEdit, QPushButton, QMessageBox, QProgressBar, QApplication, QFrame, QMainWindow, QWidget)
from PyQt5.QtCore import Qt, pyqtSignal, QTimer, QDateTime
from PyQt5.QtGui import QIcon, QPixmap
import re
import datetime
import logging
import sys
from supabase import SupabaseClient

# Sử dụng logger với encoding utf-8
logger = logging.getLogger('auth_forms')

# Đảm bảo sử dụng encoding utf-8 cho logger
for handler in logging.root.handlers:
    if isinstance(handler, logging.FileHandler):
        handler.encoding = 'utf-8'

class LoginDialog(QDialog):
    """Dialog đăng nhập"""
    login_completed = pyqtSignal(dict)  # Signal khi đăng nhập thành công
    
    def __init__(self, parent=None):
        super().__init__(parent)
        logger.info("Khởi tạo LoginDialog")
        self.config = parent.config if parent else None
        self.supabase = SupabaseClient(self.config)
        self.setup_ui()
        
        # Kết nối signals
        self.supabase.login_success.connect(self.on_login_success)
        self.supabase.login_failed.connect(self.on_login_failed)
        
    def setup_ui(self):
        """Thiết lập giao diện dialog"""
        self.setWindowTitle("Đăng nhập autoVideo")
        self.setFixedSize(400, 300)
        self.setModal(True)
        self.setWindowFlags(Qt.Window | Qt.WindowCloseButtonHint)
        
        # Style cho dialog
        self.setStyleSheet("""
            QDialog {
                background-color: white;
                border: 1px solid #ccc;
                border-radius: 5px;
            }
            QLabel {
                font-size: 9px;
                min-width: 100px;
            }
            QLineEdit {
                padding: 5px;
                border: 1px solid #ccc;
                border-radius: 3px;
                font-size: 9px;
                min-width: 300px;
            }
            QPushButton {
                background-color: #4CAF50;
                color: white;
                border: none;
                padding: 8px 16px;
                font-size: 9px;
                border-radius: 4px;
                min-width: 300px;
            }
            QPushButton:hover {
                background-color: #45a049;
            }
            QPushButton#secondaryButton {
                background-color: transparent;
                color: #4CAF50;
                text-decoration: underline;
                border: none;
                padding: 4px;
                font-size: 9px;
            }
            QPushButton#secondaryButton:hover {
                color: #45a049;
            }
        """)
        
        # Layout chính
        layout = QVBoxLayout()
        layout.setSpacing(10)
        layout.setContentsMargins(20, 20, 20, 20)
        
        # Tiêu đề
        title_label = QLabel("Đăng nhập autoVideo")
        title_label.setAlignment(Qt.AlignCenter)
        title_label.setStyleSheet("font-size: 14px; font-weight: bold; margin-bottom: 10px;")
        layout.addWidget(title_label)
        
        # Trường Email
        email_layout = QHBoxLayout()
        email_label = QLabel("Email:")
        self.email_input = QLineEdit()
        self.email_input.setPlaceholderText("Nhập email của bạn")
        email_layout.addWidget(email_label)
        email_layout.addWidget(self.email_input)
        layout.addLayout(email_layout)
        
        # Trường Mật khẩu
        password_layout = QHBoxLayout()
        password_label = QLabel("Mật khẩu:")
        self.password_input = QLineEdit()
        self.password_input.setEchoMode(QLineEdit.Password)
        password_layout.addWidget(password_label)
        password_layout.addWidget(self.password_input)
        layout.addLayout(password_layout)
        
        # Nút đăng nhập
        self.login_button = QPushButton("Đăng nhập")
        self.login_button.clicked.connect(self.on_login_clicked)
        layout.addWidget(self.login_button)
        
        # Nút quay lại
        self.back_button = QPushButton("Quay lại đăng nhập")
        self.back_button.setObjectName("secondaryButton")
        self.back_button.clicked.connect(self.reject)
        layout.addWidget(self.back_button)
        
        self.setLayout(layout)
        
        # Focus vào trường email
        self.email_input.setFocus()
    
    def on_login_success(self, user_data):
        self.login_completed.emit(user_data)
        self.accept()
        
    def on_login_failed(self, error_message):
        QMessageBox.warning(self, "Đăng nhập thất bại", error_message)

    def on_login_clicked(self):
        email = self.email_input.text()
        password = self.password_input.text()
        self.supabase.login(email, password)

class ForgotPasswordDialog(QDialog):
    """Dialog quên mật khẩu"""
    
    def __init__(self, parent=None):
        super().__init__(parent)
        logger.info("Khởi tạo ForgotPasswordDialog")
        self.config = parent.config if parent else None
        self.supabase = SupabaseClient(self.config)
        self.setup_ui()
        
        # Kết nối signals
        self.supabase.password_reset_sent.connect(self.on_reset_sent)
        self.supabase.password_reset_failed.connect(self.on_reset_failed)
        
    def setup_ui(self):
        """Thiết lập giao diện dialog"""
        self.setWindowTitle("Khôi phục mật khẩu")
        self.setFixedSize(400, 200)
        self.setModal(True)
        
        # Layout chính
        layout = QVBoxLayout()
        layout.setSpacing(10)
        layout.setContentsMargins(20, 20, 20, 20)
        
        # Tiêu đề
        title_label = QLabel("Khôi phục mật khẩu")
        title_label.setAlignment(Qt.AlignCenter)
        title_label.setStyleSheet("font-size: 14px; font-weight: bold; margin-bottom: 10px;")
        layout.addWidget(title_label)
        
        # Trường Email
        email_layout = QHBoxLayout()
        email_label = QLabel("Email:")
        self.email_input = QLineEdit()
        self.email_input.setPlaceholderText("Nhập email của bạn")
        email_layout.addWidget(email_label)
        email_layout.addWidget(self.email_input)
        layout.addLayout(email_layout)
        
        # Nút gửi yêu cầu
        self.send_button = QPushButton("Gửi yêu cầu")
        self.send_button.clicked.connect(self.on_send_clicked)
        layout.addWidget(self.send_button)
        
        # Nút quay lại
        self.back_button = QPushButton("Quay lại đăng nhập")
        self.back_button.setObjectName("secondaryButton")
        self.back_button.clicked.connect(self.reject)
        layout.addWidget(self.back_button)
        
        self.setLayout(layout)
        
        # Focus vào trường email
        self.email_input.setFocus()
        
    def on_reset_sent(self, message):
        QMessageBox.information(self, "Thông báo", message)
        self.accept()
        
    def on_reset_failed(self, error_message):
        QMessageBox.warning(self, "Thất bại", error_message)

    def on_send_clicked(self):
        email = self.email_input.text()
        self.supabase.reset_password(email)

class RegistrationDialog(QDialog):
    """Dialog đăng ký dùng thử"""
    registration_completed = pyqtSignal(dict)  # Signal khi đăng ký thành công
    
    def __init__(self, parent=None):
        super().__init__(parent)
        logger.info("Khởi tạo RegistrationDialog")
        self.config = parent.config if parent else None
        self.supabase = SupabaseClient(self.config)
        self.user_data = {}
        self.setup_ui()
        
        # Kết nối signals
        self.supabase.register_success.connect(self.on_register_success)
        self.supabase.register_failed.connect(self.on_register_failed)
        
    def setup_ui(self):
        """Thiết lập giao diện dialog"""
        self.setWindowTitle("Đăng ký dùng thử")
        self.setFixedSize(400, 400)
        self.setModal(True)
        
        # Layout chính
        layout = QVBoxLayout()
        layout.setSpacing(10)
        layout.setContentsMargins(20, 20, 20, 20)
        
        # Tiêu đề
        title_label = QLabel("Đăng ký dùng thử")
        title_label.setAlignment(Qt.AlignCenter)
        title_label.setStyleSheet("font-size: 14px; font-weight: bold; margin-bottom: 10px;")
        layout.addWidget(title_label)
        
        # Các trường thông tin
        fields = [
            ("Họ tên:", "fullname_input", "Nhập họ tên của bạn"),
            ("Email:", "email_input", "Nhập email của bạn"),
            ("Số điện thoại:", "phone_input", "Nhập số điện thoại của bạn"),
            ("Mật khẩu:", "password_input", "Nhập mật khẩu của bạn"),
            ("Xác nhận mật khẩu:", "confirm_password_input", "Nhập lại mật khẩu của bạn")
        ]
        
        for label_text, input_name, placeholder in fields:
            field_layout = QHBoxLayout()
            label = QLabel(label_text)
            input_widget = QLineEdit()
            input_widget.setPlaceholderText(placeholder)
            if "password" in input_name:
                input_widget.setEchoMode(QLineEdit.Password)
            field_layout.addWidget(label)
            field_layout.addWidget(input_widget)
            setattr(self, input_name, input_widget)
            layout.addLayout(field_layout)
        
        # Nút đăng ký
        self.register_button = QPushButton("Đăng ký dùng thử")
        self.register_button.clicked.connect(self.on_register_clicked)
        layout.addWidget(self.register_button)
        
        # Nút quay lại
        self.back_button = QPushButton("Quay lại đăng nhập")
        self.back_button.setObjectName("secondaryButton")
        self.back_button.clicked.connect(self.reject)
        layout.addWidget(self.back_button)
        
        self.setLayout(layout)
        
        # Focus vào trường đầu tiên
        self.fullname_input.setFocus()
    
    def on_register_success(self, user_data):
        self.registration_completed.emit(user_data)
        self.accept()
            
    def on_register_failed(self, error_message):
        QMessageBox.warning(self, "Thất bại", error_message)

    def on_register_clicked(self):
        user_data = {
            "fullname": self.fullname_input.text(),
            "email": self.email_input.text(),
            "phone": self.phone_input.text(),
            "password": self.password_input.text(),
            "confirm_password": self.confirm_password_input.text()
        }
        self.supabase.register(user_data)