"""
Module form_reset chứa form đặt mật khẩu mới
"""

from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                           QLineEdit, QPushButton, QMessageBox, QGroupBox, QApplication)
from PyQt5.QtCore import Qt, pyqtSignal, QSettings, QEvent, QTimer
from PyQt5.QtGui import QCursor, QKeyEvent, QFont
import logging
import re
import datetime
import app_style

from form_base import BaseForm, FormState
from supabase_client import SupabaseClient

# Thiết lập logging
logger = logging.getLogger(__name__)

class FormResetPasswordWidget(BaseForm):
    """Widget form đặt mật khẩu mới"""
    
    reset_completed = pyqtSignal(dict)  # Signal khi đặt mật khẩu thành công
    switch_form = pyqtSignal(str)  # Signal yêu cầu chuyển form
    status_message = pyqtSignal(str)  # Signal gửi thông báo đến thanh trạng thái
    
    def __init__(self, parent=None, config=None):
        super().__init__(parent, config)
        self.user_data = None  # Thông tin người dùng đang reset mật khẩu
        self.setup_ui()
        
        # Kết nối signal chuyển form để reset form
        self.switch_form.connect(self.reset_form_state)
        
    def focus_password_input(self):
        """Đặt focus vào ô nhập mật khẩu"""
        if hasattr(self, 'password_input'):
            self.password_input.setFocus()
            self.password_input.selectAll()
            
    def reset_button_state(self):
        """Reset trạng thái nút về mặc định"""
        if hasattr(self, 'save_button'):
            self.save_button.setEnabled(True)
            self.save_button.setText("Đặt mật khẩu mới")
            QApplication.processEvents()
            
    def reset_form_state(self):
        """Reset trạng thái form về mặc định"""
        if hasattr(self, 'password_input'):
            self.password_input.clear()
            self.reset_button_state()
            # Delay focus để đảm bảo UI đã được cập nhật
            QTimer.singleShot(100, self.focus_password_input)
    
    def showEvent(self, event):
        """Xử lý khi form được hiển thị"""
        super().showEvent(event)
        self.reset_form_state()
        
    def hideEvent(self, event):
        """Xử lý khi form bị ẩn"""
        super().hideEvent(event)
        self.reset_form_state()
    
    def set_user_data(self, user_data):
        """Đặt thông tin người dùng đang reset mật khẩu"""
        self.user_data = user_data
        
        # Hiển thị email người dùng
        if user_data and 'email' in user_data:
            self.info_label.setText(f"Đặt mật khẩu mới cho tài khoản <b>{user_data['email']}</b>")
            
        # Reset form và focus vào ô mật khẩu
        self.reset_form_state()
    
    def setup_ui(self):
        """Thiết lập giao diện form đặt mật khẩu mới"""
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 10, 20, 20)
        layout.setSpacing(20)
        
        # Form container
        form_container = QGroupBox()
        self.set_groupbox_style(form_container, "Đặt lại mật khẩu")
        self.set_fixed_form_size(form_container)
        
        group_layout = QVBoxLayout(form_container)
        group_layout.setContentsMargins(20, 30, 20, 20)
        group_layout.setSpacing(20)
        
        # Thông báo hướng dẫn
        self.info_label = QLabel("Đặt mật khẩu mới cho tài khoản của bạn")
        self.info_label.setWordWrap(True)
        self.info_label.setAlignment(Qt.AlignCenter)
        self.info_label.setFont(app_style.get_default_font())
        group_layout.addWidget(self.info_label)
        
        # Form fields container
        form_layout = QVBoxLayout()
        form_layout.setSpacing(10)  # Giảm spacing
        
        # Password input - sắp xếp như trong form_auth.py
        password_container = QHBoxLayout()
        password_container.addStretch(1)
        self.password_input = QLineEdit()
        self.password_input.setEchoMode(QLineEdit.Normal)  # Luôn hiển thị mật khẩu
        self.password_input.setPlaceholderText("Mật khẩu mới")
        self.password_input.setFixedWidth(app_style.get_input_width())
        self.password_input.setMinimumHeight(app_style.get_input_height())
        self.password_input.setStyleSheet(app_style.get_input_stylesheet())
        self.password_input.setFont(app_style.get_default_font())
        password_container.addWidget(self.password_input)
        password_container.addStretch(1)
        form_layout.addLayout(password_container)
        
        group_layout.addLayout(form_layout)
        
        # Nút đặt mật khẩu - sắp xếp như trong form_auth.py
        save_button_container = QHBoxLayout()
        save_button_container.setAlignment(Qt.AlignCenter)
        self.save_button = QPushButton("Đặt mật khẩu mới")
        self.save_button.setFixedWidth(app_style.get_button_width())
        self.save_button.setFixedHeight(app_style.get_button_height())
        self.save_button.setStyleSheet(app_style.get_button_stylesheet())
        self.save_button.setFont(app_style.get_button_font())
        self.save_button.clicked.connect(self.on_save_clicked)
        save_button_container.addWidget(self.save_button)
        group_layout.addLayout(save_button_container)
        
        # Thêm nút Quay lại
        back_button_container = QHBoxLayout()
        back_button_container.setAlignment(Qt.AlignCenter)
        self.back_button = QPushButton("Quay lại")
        self.back_button.setFlat(True)
        self.back_button.setCursor(QCursor(Qt.PointingHandCursor))
        self.back_button.setFixedWidth(app_style.get_button_width())
        self.back_button.setStyleSheet(app_style.get_link_stylesheet())
        self.back_button.setFont(app_style.get_default_font())
        self.back_button.clicked.connect(lambda: self.switch_form.emit(FormState.FORGOT_PASSWORD))
        back_button_container.addWidget(self.back_button)
        group_layout.addLayout(back_button_container)
        
        # Thêm spacer để đẩy nội dung lên trên
        group_layout.addStretch(1)
        
        # Thêm group vào layout chính
        layout.addWidget(form_container)
        
        # Cài đặt event filter cho form
        self.installEventFilter(self)
    
    def eventFilter(self, obj, event):
        """Xử lý sự kiện cho form"""
        if event.type() == QEvent.KeyPress:
            # Kiểm tra xem có phải sự kiện phím không
            key_event = QKeyEvent(event)
            # Kiểm tra nếu là phím Enter (cả Enter chính và Enter phụ)
            if key_event.key() in [Qt.Key_Return, Qt.Key_Enter]:
                # Kiểm tra focus hiện tại có phải là input mật khẩu không
                focused_widget = QApplication.focusWidget()
                if focused_widget == self.password_input:
                    self.on_save_clicked()
                    return True
        return super().eventFilter(obj, event)
    
    def validate_form(self):
        """Kiểm tra dữ liệu form hợp lệ"""
        password = self.password_input.text()
        
        # Kiểm tra mật khẩu
        if not password:
            return False, "Vui lòng nhập mật khẩu mới!"
        if len(password) < 4:
            return False, "Mật khẩu phải có ít nhất 4 ký tự!"
            
        return True, ""
    
    def on_save_clicked(self):
        """Xử lý khi nhấn nút đặt mật khẩu mới"""
        if not self.user_data:
            self.show_error_dialog("Lỗi", "Không có thông tin người dùng!")
            return
            
        # Kiểm tra form
        is_valid, message = self.validate_form()
        if not is_valid:
            self.show_error_dialog("Lỗi", message)
            self.focus_password_input()
            return
            
        # Disable nút và thay đổi text
        self.save_button.setEnabled(False)
        self.save_button.setText("Đang xử lý...")
        QApplication.processEvents()
        
        try:
            # Xử lý đặt mật khẩu mới
            password = self.password_input.text()
            user_id = self.user_data.get('id')
            result = self.supabase.set_new_password(user_id, password)
            
            if result:
                # Lưu thông tin đăng nhập
                email = self.user_data.get('email')
                login_credentials = {'email': email, 'password': password} if email else None
                
                # Gửi thông báo thành công đến status bar
                self.status_message.emit("Đặt mật khẩu mới thành công!")
                
                # Đảm bảo UI được cập nhật
                QApplication.processEvents()
                
                # Delay một chút để UI kịp cập nhật
                QTimer.singleShot(100, lambda: self._handle_reset_success(result, login_credentials))
            else:
                self.show_error_dialog("Lỗi", "Không thể đặt mật khẩu mới!")
                self.reset_button_state()
                self.focus_password_input()
                
        except Exception as e:
            self.reset_button_state()
            self.show_error_dialog("Lỗi", str(e))
            self.focus_password_input()
            
    def _handle_reset_success(self, result, login_credentials):
        """Xử lý sau khi đặt mật khẩu thành công"""
        try:
            # Phát signal đặt mật khẩu thành công
            self.reset_completed.emit(result)
            
            # Đảm bảo UI được cập nhật
            QApplication.processEvents()
            
            # Nếu có thông tin đăng nhập
            if login_credentials and login_credentials['email'] and login_credentials['password']:
                # Thử đăng nhập
                login_result = self.supabase.login(
                    login_credentials['email'],
                    login_credentials['password']
                )
                
                if login_result:
                    # Đăng nhập thành công
                    logger.info("Đăng nhập tự động thành công sau khi đổi mật khẩu")
                    return
                    
            # Nếu không đăng nhập được hoặc không có thông tin đăng nhập
            logger.info("Chuyển về form đăng nhập sau khi đổi mật khẩu")
            self.switch_form.emit(FormState.LOGIN)
            
        except Exception as e:
            logger.error(f"Lỗi khi xử lý sau đổi mật khẩu: {str(e)}")
            self.switch_form.emit(FormState.LOGIN)

    def show_error_dialog(self, title, message, button_text="OK"):
        """Hiển thị dialog lỗi với nút OK"""
        # Sử dụng phương thức tạo dialog thống nhất
        dialog = self.create_error_dialog(self, title, message, button_text)
        dialog.exec_()
