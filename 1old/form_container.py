"""
Module form_container chứa lớp FormContainer cho việc quản lý các form xác thực
"""

from PyQt5.QtWidgets import QWidget, QVBoxLayout, QStackedWidget
from PyQt5.QtCore import pyqtSignal

from form_base import FormState, FormContainer as BaseFormContainer

class FormContainer(BaseFormContainer):
    """Container chứa các form xác thực với các phương thức mở rộng"""
    
    def __init__(self, parent=None, config=None):
        super().__init__(parent, config)
        # Khởi tạo các thuộc tính để tránh lỗi
        self.login_widget = None
        self.register_widget = None
        self.forgot_password_widget = None
        self.verify_widget = None
        self.reset_password_widget = None
        
    def add_forms(self, login_widget, register_widget, forgot_password_widget, verify_widget, reset_password_widget):
        """Thêm các form vào container"""
        # Lưu các widget form
        self.login_widget = login_widget
        self.register_widget = register_widget
        self.forgot_password_widget = forgot_password_widget
        self.verify_widget = verify_widget
        self.reset_password_widget = reset_password_widget
        
        # Thêm các form vào stack
        self.stack.addWidget(self.login_widget)
        self.stack.addWidget(self.register_widget)
        self.stack.addWidget(self.forgot_password_widget)
        self.stack.addWidget(self.verify_widget)
        self.stack.addWidget(self.reset_password_widget)
        
    def _connect_signals(self):
        """Kết nối các signal giữa các form"""
        # Kết nối signal giữa các form
        
        # Xử lý signals từ form login
        self.login_widget.login_success.connect(self.on_login_success)
        self.login_widget.switch_form.connect(self.switch_form)
        self.login_widget.status_message.connect(self.on_status_message)
        
        # Xử lý signals từ form register
        self.register_widget.registration_completed.connect(self.on_registration_completed)
        self.register_widget.switch_form.connect(self.switch_form)
        self.register_widget.status_message.connect(self.on_status_message)
        
        # Xử lý signals từ form forgot password
        self.forgot_password_widget.verify_otp_for_reset.connect(self.on_verify_otp_for_reset)
        self.forgot_password_widget.switch_form.connect(self.switch_form)
        self.forgot_password_widget.status_message.connect(self.on_status_message)
        
        # Xử lý signals từ form verify
        self.verify_widget.verification_completed.connect(self.on_verification_completed)
        self.verify_widget.switch_form.connect(self.switch_form)
        self.verify_widget.status_message.connect(self.on_status_message)
        
        # Xử lý signals từ form reset password
        self.reset_password_widget.reset_completed.connect(self.on_reset_completed)
        self.reset_password_widget.switch_form.connect(self.switch_form)
        self.reset_password_widget.status_message.connect(self.on_status_message) 