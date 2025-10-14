"""
Module form_reset_password chứa widget xử lý đặt lại mật khẩu
"""

from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                          QLineEdit, QPushButton, QGroupBox, QCheckBox, QMessageBox)
from PyQt5.QtCore import Qt, pyqtSignal, QSettings
from PyQt5.QtGui import QCursor, QFont
import re
import datetime
import logging

import app_style
from form_base import BaseForm, FormState

# Thiết lập logging
logger = logging.getLogger(__name__)

class FormResetPasswordWidget(BaseForm):
    """Widget form đặt lại mật khẩu"""
    
    reset_completed = pyqtSignal(dict)  # Signal khi đặt lại mật khẩu thành công
    reset_failed = pyqtSignal(str)  # Signal khi đặt lại mật khẩu thất bại
    switch_form = pyqtSignal(str)  # Signal yêu cầu chuyển form
    status_message = pyqtSignal(str)  # Signal gửi thông báo đến thanh trạng thái
    
    def __init__(self, parent=None, config=None, supabase_client=None):
        super().__init__(parent, config, supabase_client)
        self.user_data = None  # Dữ liệu người dùng để đặt lại mật khẩu
        self.is_processing = False
        self.setup_ui()
        
    def setup_ui(self):
        """Thiết lập giao diện form đặt lại mật khẩu"""
        # Layout chính
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 10, 20, 20)
        layout.setSpacing(20)
        
        # Form container
        form_container = QGroupBox("Đặt lại mật khẩu")
        self.set_groupbox_style(form_container)
        self.set_fixed_form_size(form_container)
        group_layout = QVBoxLayout(form_container)
        group_layout.setContentsMargins(20, 30, 20, 20)
        group_layout.setSpacing(20)
        
        # Form fields container
        form_layout = QVBoxLayout()
        form_layout.setSpacing(15)
        form_layout.setAlignment(Qt.AlignCenter)
        
        # Password input
        password_container = QHBoxLayout()
        password_container.addStretch(1)
        self.password_input = QLineEdit()
        self.password_input.setPlaceholderText("Mật khẩu mới")
        self.password_input.setEchoMode(QLineEdit.Password)
        self.password_input.setFixedWidth(app_style.get_input_width())
        self.password_input.setStyleSheet(app_style.get_input_stylesheet())
        password_container.addWidget(self.password_input)
        password_container.addStretch(1)
        form_layout.addLayout(password_container)
        
        # Confirm password input
        confirm_container = QHBoxLayout()
        confirm_container.addStretch(1)
        self.confirm_input = QLineEdit()
        self.confirm_input.setPlaceholderText("Xác nhận mật khẩu")
        self.confirm_input.setEchoMode(QLineEdit.Password)
        self.confirm_input.setFixedWidth(app_style.get_input_width())
        self.confirm_input.setStyleSheet(app_style.get_input_stylesheet())
        confirm_container.addWidget(self.confirm_input)
        confirm_container.addStretch(1)
        form_layout.addLayout(confirm_container)
        
        # Thêm container cho các tùy chọn
        options_container = QHBoxLayout()
        options_container.addStretch(1)
        
        # Container chứa các tùy chọn
        options_widget = QWidget()
        options_widget.setFixedWidth(app_style.get_input_width())
        options_layout = QHBoxLayout(options_widget)
        options_layout.setContentsMargins(0, 0, 0, 0)
        options_layout.setSpacing(10)
        
        # Spacer để đẩy các phần tử ra hai bên
        options_layout.addStretch()
        
        # Tạo label hiển thị mật khẩu với hover
        self.show_password_label = QPushButton("Hiển thị mật khẩu")
        self.show_password_label.setFlat(True)
        self.show_password_label.setCursor(QCursor(Qt.PointingHandCursor))
        self.show_password_label.setStyleSheet(app_style.get_link_stylesheet())
        self.show_password_label.setFont(app_style.get_default_font())
        self.show_password_label.setFixedHeight(30)
        
        # Kết nối sự kiện pressed và released
        self.show_password_label.pressed.connect(self.show_password)
        self.show_password_label.released.connect(self.hide_password)
        
        options_layout.addWidget(self.show_password_label, 0, Qt.AlignRight)
        options_container.addWidget(options_widget)
        options_container.addStretch(1)
        form_layout.addLayout(options_container)
        
        group_layout.addLayout(form_layout)
        
        # Nút đặt lại mật khẩu
        button_container = QHBoxLayout()
        button_container.setAlignment(Qt.AlignCenter)
        self.reset_button = QPushButton("Đặt lại mật khẩu")
        self.reset_button.setFixedWidth(app_style.get_button_width())
        self.reset_button.setFixedHeight(app_style.get_button_height())
        self.reset_button.setStyleSheet(app_style.get_button_stylesheet())
        self.reset_button.setFont(app_style.get_button_font())
        self.reset_button.clicked.connect(self.on_reset_clicked)
        button_container.addWidget(self.reset_button)
        group_layout.addLayout(button_container)
        
        # Link trở về đăng nhập
        back_container = QHBoxLayout()
        back_container.setSpacing(0)
        back_container.addStretch()
        self.back_link = QPushButton("Quay lại đăng nhập")
        self.back_link.setFlat(True)
        self.back_link.setCursor(QCursor(Qt.PointingHandCursor))
        self.back_link.setStyleSheet(app_style.get_link_stylesheet())
        self.back_link.setFont(app_style.get_default_font())
        self.back_link.clicked.connect(lambda: self.switch_form.emit(FormState.LOGIN))
        back_container.addWidget(self.back_link)
        back_container.addStretch()
        
        group_layout.addLayout(back_container)
        group_layout.addStretch(1)
        
        # Thêm group vào layout chính
        layout.addWidget(form_container)
        
    def show_password(self):
        """Hiển thị mật khẩu"""
        self.password_input.setEchoMode(QLineEdit.Normal)
        self.confirm_input.setEchoMode(QLineEdit.Normal)
        
    def hide_password(self):
        """Ẩn mật khẩu"""
        self.password_input.setEchoMode(QLineEdit.Password)
        self.confirm_input.setEchoMode(QLineEdit.Password)
        
    def validate_form(self):
        """Kiểm tra tính hợp lệ của dữ liệu form"""
        password = self.password_input.text().strip()
        confirm = self.confirm_input.text().strip()
        
        # Kiểm tra mật khẩu đủ dài
        if len(password) < 6:
            self.show_error_dialog("Lỗi", "Mật khẩu phải có ít nhất 6 ký tự!", field_to_focus=self.password_input)
            return False
            
        # Kiểm tra mật khẩu và xác nhận khớp nhau
        if password != confirm:
            self.show_error_dialog("Lỗi", "Mật khẩu xác nhận không khớp!", field_to_focus=self.confirm_input)
            return False
            
        return True
        
    def set_user_data(self, user_data):
        """Đặt dữ liệu người dùng để đặt lại mật khẩu"""
        self.user_data = user_data
        
    def on_reset_clicked(self):
        """Xử lý khi nhấn nút đặt lại mật khẩu"""
        logger.debug("Đang xử lý yêu cầu đặt lại mật khẩu")
        
        # Tránh xử lý khi đang có yêu cầu khác
        if self.is_processing:
            logger.warning("Đang xử lý yêu cầu khác, bỏ qua")
            return
            
        # Kiểm tra dữ liệu người dùng
        if not self.user_data:
            logger.error("Không có dữ liệu người dùng để đặt lại mật khẩu")
            self.show_error_dialog("Lỗi", "Không có dữ liệu người dùng để đặt lại mật khẩu!")
            return
            
        # Kiểm tra form
        if not self.validate_form():
            logger.warning("Form không hợp lệ")
            return
            
        # Lấy thông tin từ form
        password = self.password_input.text().strip()
        
        # Đặt trạng thái xử lý
        self.is_processing = True
        self.reset_button.setEnabled(False)
        self.reset_button.setText("Đang xử lý...")
        
        try:
            # Lấy user_id từ dữ liệu người dùng
            user_id = self.user_data.get('id')
            
            if not user_id:
                logger.error("Không có ID người dùng để đặt lại mật khẩu")
                self.show_error_dialog("Lỗi", "Không có ID người dùng để đặt lại mật khẩu!")
                self.is_processing = False
                self.reset_button.setEnabled(True)
                self.reset_button.setText("Đặt lại mật khẩu")
                return
                
            # Thực hiện đặt lại mật khẩu
            result = self.supabase.set_new_password(user_id, password)
            
            if result:
                logger.info("Đặt lại mật khẩu thành công")
                
                # Hiển thị thông báo thành công
                dialog = self.create_error_dialog(
                    self,
                    "Thành công",
                    "Mật khẩu đã được đặt lại thành công!\nVui lòng đăng nhập lại bằng mật khẩu mới."
                )
                dialog.exec_()
                
                # Phát signal đã đặt lại mật khẩu thành công
                self.reset_completed.emit(self.user_data)
                
                # Chuyển về form đăng nhập
                self.switch_form.emit(FormState.LOGIN)
                
                # Reset form
                self.password_input.setText("")
                self.confirm_input.setText("")
            else:
                logger.error("Lỗi khi đặt lại mật khẩu")
                self.show_error_dialog("Lỗi", "Không thể đặt lại mật khẩu!\nVui lòng thử lại sau.")
        except Exception as e:
            logger.exception(f"Lỗi không xác định khi đặt lại mật khẩu: {str(e)}")
            self.show_error_dialog("Lỗi", f"Đã xảy ra lỗi: {str(e)}")
        finally:
            # Reset trạng thái
            self.is_processing = False
            self.reset_button.setEnabled(True)
            self.reset_button.setText("Đặt lại mật khẩu")
            
    def show_error_dialog(self, title, message, field_to_focus=None):
        """Hiển thị dialog thông báo lỗi và đặt focus cho field tương ứng"""
        dialog = self.create_error_dialog(self, title, message)
        dialog.exec_()
        
        # Đặt focus cho field tương ứng nếu có
        if field_to_focus:
            field_to_focus.setFocus() 