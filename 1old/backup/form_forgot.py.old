"""
Module form_forgot chứa form quên mật khẩu
"""

from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                           QLineEdit, QPushButton, QMessageBox, QGroupBox,
                           QDialog, QApplication, QStyle)
from PyQt5.QtCore import Qt, pyqtSignal, QSettings, QTimer
from PyQt5.QtGui import QCursor, QFont
import re
import logging
import datetime
import requests
from PyQt5.QtCore import QEvent
from PyQt5.QtWidgets import QApplication

from form_base import BaseForm, FormState
from supabase_client import SupabaseClient
import app_style

# Thiết lập logging
logger = logging.getLogger(__name__)

class FormForgotPasswordWidget(BaseForm):
    """Widget form quên mật khẩu"""
    
    reset_completed = pyqtSignal()  # Signal khi gửi yêu cầu thành công
    switch_form = pyqtSignal(str)  # Signal yêu cầu chuyển form
    status_message = pyqtSignal(str)  # Signal gửi thông báo đến thanh trạng thái
    verify_otp_requested = pyqtSignal(dict)  # Signal khi cần xác thực OTP cho reset password
    
    def __init__(self, parent=None, config=None):
        super().__init__(parent, config)
        self.settings = QSettings('AutoVideo', 'ForgotPassword')
        self.reset_user_data = None
        
        # Kết nối đến SupabaseClient
        self.supabase = SupabaseClient()
        
        self.setup_ui()
        
        # Cài đặt event filter cho input email
        self.email_input.installEventFilter(self)
        
        # Tải dữ liệu đã lưu
        self.load_saved_data()
        
        # Kết nối signal chuyển form để reset nút
        self.switch_form.connect(self.reset_form)
        
    def focus_email(self):
        """Đặt focus vào ô email và bôi đen tất cả nội dung trong ô"""
        self.email_input.setFocus()
        if self.email_input.text():
            self.email_input.selectAll()
            
    def reset_button(self):
        """Reset trạng thái nút về mặc định"""
        self.send_button.setEnabled(True)
        self.send_button.setText("Gửi yêu cầu")
        QApplication.processEvents()
        
    def reset_form(self):
        """Reset toàn bộ form về trạng thái mặc định"""
        self.reset_button()
        self.load_saved_data()
        self.focus_email()
        
    def showEvent(self, event):
        """Xử lý khi form được hiển thị"""
        super().showEvent(event)
        self.reset_form()
        # Thêm delay ngắn để đảm bảo UI đã được hiển thị trước khi focus
        QTimer.singleShot(100, self.focus_email)
        
    def hideEvent(self, event):
        """Xử lý khi form bị ẩn"""
        super().hideEvent(event)
        self.reset_form()
        
    def load_saved_data(self):
        """Tải dữ liệu đã lưu"""
        email = self.settings.value('forgot/email', '')
        if email:
            self.email_input.setText(email)
            
    def save_data(self):
        """Lưu dữ liệu người dùng"""
        self.settings.setValue('forgot/email', self.email_input.text())
        
    def setup_ui(self):
        """Thiết lập giao diện form quên mật khẩu"""
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 10, 20, 20)
        layout.setSpacing(20)
        
        # Form container
        form_container = QGroupBox()
        self.set_groupbox_style(form_container, "Quên mật khẩu")
        self.set_fixed_form_size(form_container)
        
        group_layout = QVBoxLayout(form_container)
        group_layout.setContentsMargins(20, 30, 20, 20)
        group_layout.setSpacing(20)
        
        # Thông báo hướng dẫn
        info_label = QLabel("Nhập email của bạn để nhận hướng dẫn khôi phục mật khẩu")
        info_label.setWordWrap(True)
        info_label.setAlignment(Qt.AlignCenter)
        info_label.setFont(app_style.get_default_font())
        group_layout.addWidget(info_label)
        
        # Form fields container - giống form đăng nhập
        form_layout = QVBoxLayout()
        form_layout.setSpacing(15)
        form_layout.setAlignment(Qt.AlignCenter)
        
        # Email input
        email_container = QHBoxLayout()
        email_container.setAlignment(Qt.AlignCenter)
        self.email_input = QLineEdit()
        self.email_input.setPlaceholderText("Email")
        self.email_input.setFixedWidth(app_style.get_input_width())
        self.email_input.setMinimumHeight(app_style.get_input_height())
        self.email_input.setStyleSheet(app_style.get_input_stylesheet())
        self.email_input.setFont(app_style.get_default_font())
        self.email_input.setAlignment(Qt.AlignCenter)  # Căn giữa nội dung trong ô nhập liệu
        email_container.addWidget(self.email_input)
        form_layout.addLayout(email_container)
        
        group_layout.addLayout(form_layout)
        
        # Nút gửi yêu cầu - giống với nút đăng nhập
        send_button_container = QHBoxLayout()
        send_button_container.setAlignment(Qt.AlignCenter)
        self.send_button = QPushButton("Gửi yêu cầu")
        self.send_button.setFixedWidth(app_style.get_button_width())
        self.send_button.setFixedHeight(app_style.get_button_height())
        self.send_button.setStyleSheet(app_style.get_button_stylesheet())
        self.send_button.setFont(app_style.get_button_font())
        self.send_button.clicked.connect(self.on_send_clicked)
        send_button_container.addWidget(self.send_button)
        group_layout.addLayout(send_button_container)
        
        # Link quay lại - sử dụng cách căn lề giống form xác thực OTP
        back_container = QHBoxLayout()
        back_container.setContentsMargins(0, 0, 0, 0)
        back_container.setAlignment(Qt.AlignCenter)
        
        # Container để giữ nút với chiều rộng cố định
        links_inner_container = QWidget()
        links_inner_container.setFixedWidth(app_style.get_input_width())
        links_inner_layout = QHBoxLayout(links_inner_container)
        links_inner_layout.setContentsMargins(0, 0, 0, 0)
        links_inner_layout.setSpacing(0)
        
        # Nút quay lại (căn giữa)
        self.back_link = QPushButton("Quay lại")
        self.back_link.setFlat(True)
        self.back_link.setCursor(QCursor(Qt.PointingHandCursor))
        self.back_link.setStyleSheet(app_style.get_link_stylesheet())
        self.back_link.setFont(app_style.get_default_font())
        self.back_link.clicked.connect(lambda: self.switch_form.emit(FormState.LOGIN))
        
        # Căn giữa nút
        links_inner_layout.addStretch(1)
        links_inner_layout.addWidget(self.back_link, 0, Qt.AlignCenter)
        links_inner_layout.addStretch(1)
        
        # Thêm container vào layout
        back_container.addWidget(links_inner_container)
        group_layout.addLayout(back_container)
        group_layout.addStretch(1)  # Thêm stretch để nội dung được đẩy lên trên
        
        # Thêm group vào layout chính
        layout.addWidget(form_container)
        
        # Focus vào email
        self.email_input.setFocus()
    
    def show_error_dialog(self, title, message, button_text="OK"):
        """Hiển thị dialog lỗi tùy chỉnh giống với dialog ở trang đăng nhập"""
        from PyQt5.QtWidgets import QDialog, QVBoxLayout, QLabel, QStyle, QPushButton, QHBoxLayout
        from PyQt5.QtCore import Qt
        from PyQt5.QtGui import QKeyEvent
        
        # Reset nút gửi yêu cầu về trạng thái mặc định trước khi hiển thị dialog
        self.reset_button()
        
        # Xử lý tiêu đề và thông báo mặc định
        if not title:
            title = "Email không tồn tại"
        
        # Xử lý nội dung thông báo mặc định
        if not message:
            message = "Email không tồn tại trong hệ thống!"
        
        # Tạo lớp dialog để xử lý phím Enter
        class CustomErrorDialog(QDialog):
            def __init__(self, parent, title, message, button_text):
                super().__init__(parent)
                
                # Lấy thông số dialog từ app_style
                dialog_dimensions = app_style.get_dialog_dimensions()
                dialog_paddings = app_style.get_dialog_paddings()
                
                # Thiết lập cửa sổ
                self.setWindowFlags(Qt.Window | Qt.WindowCloseButtonHint | Qt.WindowTitleHint)
                self.setWindowTitle(title)
                self.setWindowIcon(parent.style().standardIcon(QStyle.SP_MessageBoxWarning))
                self.setFixedWidth(dialog_dimensions["min_width"])
                self.setFixedHeight(dialog_dimensions["min_height"])
                self.setStyleSheet(app_style.get_dialog_error_stylesheet())
                
                # Layout chính
                main_layout = QVBoxLayout(self)
                main_layout.setContentsMargins(dialog_paddings["left"], dialog_paddings["top"], 
                                             dialog_paddings["right"], dialog_paddings["bottom"])
                main_layout.setSpacing(dialog_paddings["spacing"])
                
                # Thêm message label
                message_label = QLabel(message, self)
                message_label.setStyleSheet(f"color: {app_style.TEXT_COLOR};")
                message_label.setAlignment(Qt.AlignCenter)
                message_label.setWordWrap(True)
                message_label.setFont(app_style.get_dialog_content_font())
                main_layout.addWidget(message_label)
                
                # Thêm nút OK
                button_layout = QHBoxLayout()
                button_layout.setAlignment(Qt.AlignCenter)
                button_layout.setContentsMargins(0, 0, 0, 0)
                
                # Tạo nút
                self.action_button = QPushButton(button_text, self)
                self.action_button.setCursor(Qt.PointingHandCursor)
                self.action_button.setFixedWidth(app_style.get_dialog_ok_button_width())
                self.action_button.setFixedHeight(app_style.get_button_height())
                self.action_button.setStyleSheet(app_style.get_button_stylesheet())
                self.action_button.setFont(app_style.get_button_font())
                self.action_button.setAutoDefault(True)
                self.action_button.setDefault(True)
                self.action_button.setFocus()
                
                # Thêm nút vào layout
                button_layout.addWidget(self.action_button)
                
                # Thêm layout nút vào layout chính
                main_layout.addLayout(button_layout)
                
                # Kết nối sự kiện cho nút
                self.action_button.clicked.connect(self.accept)
            
            def keyPressEvent(self, event):
                """Xử lý phím Enter"""
                if event.key() in (Qt.Key_Return, Qt.Key_Enter):
                    self.accept()
                    return
                super().keyPressEvent(event)
        
        # Tạo và hiển thị dialog
        dialog = CustomErrorDialog(self, title, message, button_text)
        dialog.exec_()
            
    def reset_password_directly(self, email):
        """Thực hiện trực tiếp quá trình đặt lại mật khẩu"""
        try:
            logger.info(f"Đang xử lý yêu cầu đặt lại mật khẩu trực tiếp cho email: {email}")
            
            # Kiểm tra email tồn tại - sử dụng user._get_user_by_email
            user = self.supabase.user._get_user_by_email(email)
            if not user:
                logger.error(f"Email không tồn tại: {email}")
                # Email không tồn tại - trả về False để on_send_clicked hiển thị thông báo
                return False
            
            logger.debug(f"Tìm thấy tài khoản: {user['email']} (ID: {user['id']})")
            
            # Tạo mã OTP mới - gọi trực tiếp từ SupabaseClient
            otp_code = self.supabase.otp.generate_otp()
            logger.debug(f"Đã tạo mã OTP mới: {otp_code}")
            
            # Lưu OTP vào thông tin người dùng - gọi trực tiếp từ SupabaseClient
            save_result = self.supabase.otp.save_otp_to_user(user['id'], otp_code)
            if not save_result:
                logger.error("Không thể lưu mã OTP")
                self.show_error_dialog("Lỗi", "Không thể lưu mã xác thực!")
                return False
            
            # Gửi email OTP - gọi trực tiếp từ SupabaseClient
            send_result = self.supabase.otp.send_otp(user['id'])
            if not send_result:
                logger.error("Không thể gửi mã xác thực")
                self.show_error_dialog("Lỗi", "Không thể gửi mã xác thực!")
                return False
            
            # Đánh dấu user đang trong quá trình reset mật khẩu
            update_data = {
                "is_resetting_password": True,
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            update_url = f"{self.supabase.supabase_url}/rest/v1/users?id=eq.{user['id']}"
            update_response = requests.patch(update_url, headers=self.supabase.headers, json=update_data)
            
            if update_response.status_code not in [200, 204]:
                logger.error(f"Lỗi cập nhật trạng thái: {update_response.status_code}")
                self.show_error_dialog("Lỗi", "Không thể cập nhật trạng thái tài khoản!")
                return False
            
            # Thêm OTP vào thông tin người dùng
            user['otp_code'] = otp_code
            
            # Lưu thông tin để chuyển sang form nhập OTP
            logger.debug("Lưu dữ liệu người dùng và chuẩn bị chuyển sang form nhập OTP")
            self.reset_user_data = user
            
            # Phát signal và chuyển sang form xác thực OTP
            logger.debug("Phát signal verify_otp_requested")
            self.verify_otp_requested.emit(user)
            
            # Reset nút gửi yêu cầu về trạng thái mặc định
            self.send_button.setEnabled(True)
            self.send_button.setText("Gửi yêu cầu")
            
            # Đảm bảo UI được cập nhật ngay lập tức
            QApplication.processEvents()
            
            # Đã bỏ dialog thông báo mã xác thực đã được gửi
            # Chỉ phát signal để chuyển sang màn hình nhập OTP
            
            return user
        
        except Exception as e:
            logger.exception(f"Lỗi khi xử lý yêu cầu đặt lại mật khẩu trực tiếp: {str(e)}")
            self.show_error_dialog("Lỗi", f"Đã xảy ra lỗi: {str(e)}")
            return False
            
    def on_send_clicked(self):
        """Xử lý khi nhấn nút gửi yêu cầu"""
        email = self.email_input.text().strip()
        
        # Kiểm tra email
        if not email:
            self.show_error_dialog("Email không hợp lệ", "Vui lòng nhập email!")
            self.focus_email()
            return
            
        if not re.match(r'^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$', email):
            self.show_error_dialog("Email không hợp lệ", "Email không đúng định dạng.\nVui lòng kiểm tra và thử lại!")
            self.focus_email()
            return
            
        # Hiển thị trạng thái loading
        self.send_button.setEnabled(False)
        self.send_button.setText("Đang xử lý...")
        QApplication.processEvents()
        
        # Lưu email đã nhập
        self.save_data()
        
        # Gọi API reset password
        try:
            result = self.reset_password_directly(email)
            if not result:
                self.show_error_dialog("", "")  # Sử dụng thông báo mặc định
        except Exception as e:
            self.reset_button()
            self.show_error_dialog("Lỗi", str(e))

    def eventFilter(self, obj, event):
        """Lọc sự kiện từ các ô nhập email"""
        # Xử lý phím Enter khi được nhấn trong ô email
        if (event.type() == QEvent.KeyPress and
            event.key() in (Qt.Key_Return, Qt.Key_Enter) and
            obj == self.email_input):
            self.send_button.click()
            return True
            
        return super().eventFilter(obj, event)

    def event(self, event):
        """Xử lý sự kiện phím Enter để gửi yêu cầu"""
        if (event.type() == QEvent.KeyPress and 
            event.key() in [Qt.Key_Return, Qt.Key_Enter] and
            QApplication.focusWidget() == self.email_input):
            self.send_button.click()
            return True
        return super().event(event)