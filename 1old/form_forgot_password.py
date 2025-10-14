"""
Module form_forgot_password chứa widget xử lý quên mật khẩu
"""

from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                          QLineEdit, QPushButton, QGroupBox, QMessageBox, QDialog, QApplication)
from PyQt5.QtCore import Qt, pyqtSignal, QEvent, QTimer
from PyQt5.QtGui import QCursor, QFont
import re
import logging

import app_style
from form_base import BaseForm, FormState
from loading_overlay import LoadingOverlay

# Thiết lập logging
logger = logging.getLogger(__name__)

class FormForgotPasswordWidget(BaseForm):
    """Widget form quên mật khẩu"""
    
    verify_otp_for_reset = pyqtSignal(dict)  # Signal khi cần xác thực OTP cho đặt lại mật khẩu
    switch_form = pyqtSignal(str)  # Signal yêu cầu chuyển form
    status_message = pyqtSignal(str)  # Signal gửi thông báo đến thanh trạng thái
    
    def __init__(self, parent=None, config=None, supabase_client=None):
        super().__init__(parent, config, supabase_client)
        self.reset_user_data = None
        self.is_processing = False
        
        # Khởi tạo loading overlay
        self.loading_overlay = LoadingOverlay(self)
        
        self.setup_ui()
        
    def update_button_state(self):
        """Cập nhật trạng thái nút gửi yêu cầu dựa trên nội dung của ô email"""
        email = self.email_input.text().strip()
        
        # Chỉ enable nút khi ô email đã được điền
        self.submit_button.setEnabled(bool(email))
        
    def setup_ui(self):
        """Thiết lập giao diện form quên mật khẩu"""
        # Layout chính
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 10, 20, 20)
        layout.setSpacing(20)
        
        # Form container
        form_container = QGroupBox("Quên mật khẩu")
        self.set_groupbox_style(form_container)
        self.set_fixed_form_size(form_container)
        group_layout = QVBoxLayout(form_container)
        group_layout.setContentsMargins(20, 30, 20, 20)
        group_layout.setSpacing(20)
        
        # Form fields container
        form_layout = QVBoxLayout()
        form_layout.setSpacing(15)
        form_layout.setAlignment(Qt.AlignCenter)
        
        # Thông báo
        info_container = QHBoxLayout()
        info_container.addStretch(1)
        info_label = QLabel("Nhập email đã đăng ký để nhận mã xác thực")
        info_label.setStyleSheet(f"color: {app_style.TEXT_COLOR};")
        info_label.setFont(app_style.get_default_font())
        info_label.setAlignment(Qt.AlignCenter)
        info_label.setWordWrap(True)
        info_label.setFixedWidth(app_style.get_input_width())
        info_container.addWidget(info_label)
        info_container.addStretch(1)
        form_layout.addLayout(info_container)
        
        # Email input
        email_container = QHBoxLayout()
        email_container.addStretch(1)
        self.email_input = QLineEdit()
        self.email_input.setPlaceholderText("Email")
        self.email_input.setFixedWidth(app_style.get_input_width())
        self.email_input.setStyleSheet(app_style.get_input_stylesheet())
        # Kết nối để cập nhật trạng thái nút gửi yêu cầu
        self.email_input.textChanged.connect(self.update_button_state)
        # Kết nối xử lý phím Enter trong ô email
        self.email_input.returnPressed.connect(self.on_enter_pressed)
        email_container.addWidget(self.email_input)
        email_container.addStretch(1)
        form_layout.addLayout(email_container)
        
        # Thêm thông báo lỗi
        self.error_label = QLabel("")
        self.error_label.setStyleSheet(app_style.get_error_style())
        self.error_label.setAlignment(Qt.AlignCenter)
        self.error_label.setWordWrap(True)
        self.error_label.setVisible(False)
        group_layout.addWidget(self.error_label)
        
        # Thêm form layout vào group layout
        group_layout.addLayout(form_layout)
        
        # Nút gửi yêu cầu
        submit_container = QHBoxLayout()
        submit_container.setAlignment(Qt.AlignCenter)
        self.submit_button = QPushButton("Gửi yêu cầu")
        self.submit_button.setFixedWidth(app_style.get_button_width())
        self.submit_button.setFixedHeight(app_style.get_button_height())
        self.submit_button.setStyleSheet(app_style.get_button_stylesheet())
        self.submit_button.setFont(app_style.get_button_font())
        self.submit_button.clicked.connect(self.on_submit_clicked)
        # Mặc định nút gửi yêu cầu sẽ bị disable cho đến khi ô email được điền
        self.submit_button.setEnabled(False)
        submit_container.addWidget(self.submit_button)
        group_layout.addLayout(submit_container)
        
        # Quay lại đăng nhập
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
        
        # Focus vào ô email và kiểm tra trạng thái nút
        self.email_input.setFocus()
        self.update_button_state()
        
    def validate_email(self, email):
        """Kiểm tra email hợp lệ"""
        # Kiểm tra định dạng email
        email_pattern = r'^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$'
        return re.match(email_pattern, email) is not None
        
    def on_enter_pressed(self):
        """Xử lý khi nhấn Enter trong ô email"""
        if self.submit_button.isEnabled() and not self.is_processing:
            self.on_submit_clicked()

    def showEvent(self, event):
        """Xử lý khi form được hiển thị"""
        super().showEvent(event)
        # Khôi phục trạng thái nút
        self.reset_button_state()
        # Focus vào ô email
        QTimer.singleShot(100, self.email_input.setFocus)

    def hideEvent(self, event):
        """Xử lý khi form bị ẩn đi"""
        super().hideEvent(event)
        # Khôi phục trạng thái nút
        self.reset_button_state()

    def reset_button_state(self):
        """Khôi phục trạng thái nút về ban đầu"""
        self.is_processing = False
        self.submit_button.setText("Gửi yêu cầu")
        # Cập nhật trạng thái enable/disable dựa trên nội dung email
        self.update_button_state()
        # Ẩn overlay nếu đang hiển thị
        if hasattr(self, 'loading_overlay'):
            if hasattr(self.loading_overlay, 'hide'):
                self.loading_overlay.hide()
            elif hasattr(self.loading_overlay, 'hide_loading'):
                self.loading_overlay.hide_loading()

    def show_error(self, message):
        """Hiển thị thông báo lỗi trực tiếp trên form"""
        self.error_label.setText(message)
        self.error_label.setVisible(True)

    def hide_error(self):
        """Ẩn thông báo lỗi"""
        self.error_label.setVisible(False)

    def on_submit_clicked(self):
        """Xử lý khi nhấn nút gửi yêu cầu đặt lại mật khẩu"""
        # Tránh xử lý khi đang có yêu cầu khác
        if self.is_processing:
            return
            
        # Xóa thông báo lỗi cũ nếu có
        self.hide_error()
            
        # Lấy email từ form
        email = self.email_input.text().strip()
        
        # Kiểm tra định dạng email
        if not self.validate_email(email):
            self.show_error("Email không hợp lệ!")
            return
            
        # Hiển thị trạng thái đang xử lý
        self.is_processing = True
        
        # Cập nhật giao diện nút
        self.submit_button.setText("Đang gửi yêu cầu...")
        self.submit_button.setEnabled(False)
        
        # Đảm bảo UI được cập nhật ngay lập tức
        QApplication.processEvents()
        
        # Hiển thị loading overlay
        if hasattr(self, 'loading_overlay'):
            if hasattr(self.loading_overlay, 'show'):
                self.loading_overlay.show()
            elif hasattr(self.loading_overlay, 'show_loading'):
                self.loading_overlay.show_loading("Đang gửi yêu cầu...")
        
        # Kết nối signal từ supabase client
        if hasattr(self.supabase, 'password_reset_error'):
            self.supabase.password_reset_error.connect(self.handle_reset_error)
        if hasattr(self.supabase, 'password_reset_failed'):
            self.supabase.password_reset_failed.connect(self.handle_reset_error)
            
        try:
            # Gửi yêu cầu đặt lại mật khẩu
            user_data = self.supabase.reset_password_request(email)
            
            if user_data:
                # Lưu thông tin người dùng
                self.reset_user_data = user_data
                
                # Ẩn loading overlay
                if hasattr(self, 'loading_overlay'):
                    if hasattr(self.loading_overlay, 'hide'):
                        self.loading_overlay.hide()
                    elif hasattr(self.loading_overlay, 'hide_loading'):
                        self.loading_overlay.hide_loading()
                
                # Phát signal để chuyển đến màn hình xác thực OTP
                self.verify_otp_for_reset.emit(user_data)
            else:
                # Hiển thị thông báo lỗi
                self.show_error("Không thể gửi yêu cầu đặt lại mật khẩu!")
                # Khôi phục trạng thái nút
                self.reset_button_state()
        except Exception as e:
            logger.exception(f"Lỗi khi gửi yêu cầu đặt lại mật khẩu: {str(e)}")
            self.show_error(f"Đã xảy ra lỗi: {str(e)}")
            # Khôi phục trạng thái nút
            self.reset_button_state()
        finally:
            # Ngắt kết nối signal
            if hasattr(self.supabase, 'password_reset_error'):
                try:
                    self.supabase.password_reset_error.disconnect(self.handle_reset_error)
                except:
                    pass
            if hasattr(self.supabase, 'password_reset_failed'):
                try:
                    self.supabase.password_reset_failed.disconnect(self.handle_reset_error)
                except:
                    pass

    def handle_reset_error(self, error_message):
        """Xử lý lỗi từ quá trình đặt lại mật khẩu"""
        # Hiển thị thông báo lỗi
        self.show_error(error_message)
        # Phát tín hiệu đến thanh trạng thái
        self.status_message.emit(f"Lỗi: {error_message}")
        # Khôi phục trạng thái nút
        self.reset_button_state() 