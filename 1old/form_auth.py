"""
Module form_auth chứa các form đăng nhập và đăng ký
"""

from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                          QLineEdit, QPushButton, QMessageBox, QGroupBox, QCheckBox, QApplication, QDialog, QStyle, QGridLayout)
from PyQt5.QtCore import Qt, pyqtSignal, QSettings, QEvent
from PyQt5.QtGui import QCursor, QIcon, QFont
import re
import datetime
import logging
import hashlib
import app_style

from form_base import BaseForm, FormState
from supabase_client import SupabaseClient

# Thiết lập logging
logger = logging.getLogger(__name__)

class FormLoginWidget(BaseForm):
    """Widget form đăng nhập"""
    
    login_success = pyqtSignal(dict)  # Signal khi đăng nhập thành công
    login_failed = pyqtSignal(str)  # Signal khi đăng nhập thất bại
    switch_form = pyqtSignal(str)  # Signal yêu cầu chuyển form
    status_message = pyqtSignal(str)  # Signal gửi thông báo đến thanh trạng thái
    
    def __init__(self, parent=None, config=None, supabase_client=None):
        super().__init__(parent, config, supabase_client)
        self.settings = QSettings('AutoVideo', 'Login')
        self.setup_ui()
        self.load_saved_data()
        
        # Kết nối signals
        self.supabase.login_success.connect(self.on_login_success)
        self.supabase.login_failed.connect(self.handle_login_failed)
        self.switch_form.connect(self.reset_button)
        
    def hideEvent(self, event):
        """Reset nút khi form bị ẩn"""
        super().hideEvent(event)
        self.reset_button()
    
    def reset_button(self):
        """Reset trạng thái nút về mặc định"""
        self.login_button.setEnabled(True)
        self.login_button.setText("Đăng nhập")
        QApplication.processEvents()
        
    def focus_email(self):
        """Đặt focus vào ô email và di chuyển con trỏ đến cuối nội dung"""
        self.email_input.setFocus()
        if self.email_input.text():
            self.email_input.setCursorPosition(len(self.email_input.text()))
    
    def showEvent(self, event):
        """Xử lý khi form được hiển thị"""
        super().showEvent(event)
        self.focus_email()
    
    def load_saved_data(self):
        """Tải dữ liệu đã lưu"""
        email = self.settings.value('login/email', '')
        password = self.settings.value('login/password', '')
        if email:
            self.email_input.setText(email)
        if password:
            self.password_input.setText(password)
        self.focus_email()
        
    def save_data(self):
        """Lưu dữ liệu người dùng"""
        self.settings.setValue('login/email', self.email_input.text())
        self.settings.setValue('login/password', self.password_input.text())
        
    def setup_ui(self):
        """Thiết lập giao diện form đăng nhập"""
        # Layout chính
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 10, 20, 20)
        layout.setSpacing(20)
        
        # Form container
        form_container = QGroupBox()
        self.set_groupbox_style(form_container, "Đăng nhập")
        self.set_fixed_form_size(form_container)
        group_layout = QVBoxLayout(form_container)
        group_layout.setContentsMargins(20, 30, 20, 20)
        group_layout.setSpacing(20)
        
        # Form fields container
        form_layout = QVBoxLayout()
        form_layout.setSpacing(15)
        form_layout.setAlignment(Qt.AlignCenter)
        
        # Email input
        email_container = QHBoxLayout()
        email_container.addStretch(1)
        self.email_input = QLineEdit()
        self.email_input.setPlaceholderText("Email")
        self.email_input.setFixedWidth(app_style.get_input_width())
        self.email_input.setFixedHeight(app_style.get_input_height())
        self.email_input.setStyleSheet(app_style.get_input_stylesheet())
        # Kết nối sự kiện textChanged để xóa thông báo lỗi khi người dùng nhập lại
        self.email_input.textChanged.connect(self.clear_email_error)
        # Kết nối để kiểm tra trạng thái nút đăng nhập
        self.email_input.textChanged.connect(self.update_login_button_state)
        email_container.addWidget(self.email_input)
        email_container.addStretch(1)
        form_layout.addLayout(email_container)
        
        # Password input
        password_container = QHBoxLayout()
        password_container.addStretch(1)
        self.password_input = QLineEdit()
        self.password_input.setPlaceholderText("Mật khẩu")
        self.password_input.setEchoMode(QLineEdit.Password)
        self.password_input.setFixedWidth(app_style.get_input_width())
        self.password_input.setFixedHeight(app_style.get_input_height())
        self.password_input.setStyleSheet(app_style.get_input_stylesheet())
        # Kết nối để kiểm tra trạng thái nút đăng nhập
        self.password_input.textChanged.connect(self.update_login_button_state)
        password_container.addWidget(self.password_input)
        password_container.addStretch(1)
        form_layout.addLayout(password_container)
        
        # Thêm container cho các tùy chọn (quên mật khẩu và hiển thị mật khẩu)
        options_container = QHBoxLayout()
        options_container.addStretch(1)
        
        # Container chứa các tùy chọn
        options_widget = QWidget()
        options_widget.setFixedWidth(app_style.get_input_width())
        options_layout = QHBoxLayout(options_widget)
        options_layout.setContentsMargins(0, 0, 0, 0)
        options_layout.setSpacing(10)
        
        # Link "Quên mật khẩu?" (bên trái)
        self.forgot_link = QPushButton("Quên mật khẩu?")
        self.forgot_link.setFlat(True)
        self.forgot_link.setCursor(QCursor(Qt.PointingHandCursor))
        self.forgot_link.setStyleSheet(app_style.get_link_stylesheet())
        self.forgot_link.setFont(app_style.get_default_font())
        self.forgot_link.clicked.connect(lambda: self.switch_form.emit(FormState.FORGOT_PASSWORD))
        options_layout.addWidget(self.forgot_link, 0, Qt.AlignLeft)
        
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
        
        # Nút đăng nhập
        login_container = QHBoxLayout()
        login_container.setAlignment(Qt.AlignCenter)
        self.login_button = QPushButton("Đăng nhập")
        self.login_button.setFixedWidth(app_style.get_button_width())
        self.login_button.setFixedHeight(app_style.get_button_height())
        self.login_button.setStyleSheet(app_style.get_button_stylesheet())
        self.login_button.setFont(app_style.get_button_font())
        self.login_button.clicked.connect(self.on_login_clicked)
        # Mặc định nút đăng nhập sẽ bị disable cho đến khi cả hai trường đều có dữ liệu
        self.login_button.setEnabled(False)
        login_container.addWidget(self.login_button)
        group_layout.addLayout(login_container)
        
        # Link đăng ký
        register_container = QHBoxLayout()
        register_container.setSpacing(0)
        register_container.addStretch()
        register_text = QLabel("Chưa có tài khoản? ")
        register_container.addWidget(register_text)
        self.register_link = QPushButton("Đăng ký")
        self.register_link.setFlat(True)
        self.register_link.setCursor(QCursor(Qt.PointingHandCursor))
        self.register_link.setStyleSheet(app_style.get_link_stylesheet())
        self.register_link.setFont(app_style.get_default_font())
        self.register_link.clicked.connect(lambda: self.switch_form.emit(FormState.REGISTER))
        register_container.addWidget(self.register_link)
        register_container.addStretch()
        
        group_layout.addLayout(register_container)
        group_layout.addStretch(1)
        
        # Thêm group vào layout chính
        layout.addWidget(form_container)
        
        # Focus vào email
        self.email_input.setFocus()
        
        # Kiểm tra trạng thái ban đầu của nút đăng nhập
        self.update_login_button_state()
    
    def validate_form(self):
        """Kiểm tra dữ liệu đầu vào form đăng nhập"""
        # Kiểm tra email
        email = self.email_input.text().strip()
            
        # Kiểm tra định dạng email cơ bản
        if not re.match(r"[^@]+@[^@]+\.[^@]+", email):
            # Sử dụng cùng tiêu đề và thông báo với trường hợp email không tồn tại
            self.show_message_dialog("Email không tồn tại", "Email không tồn tại trong hệ thống!")
            return False
        
        # Kiểm tra nhà cung cấp email phải là các nhà cung cấp lớn
        major_providers = [
            "gmail.com", "yahoo.com", "yahoo.com.vn", "hotmail.com", 
            "outlook.com", "icloud.com", "aol.com", "msn.com", 
            "live.com", "me.com", "mac.com", "mail.com"
        ]
        
        domain = email.split('@')[-1].lower()
        if domain not in major_providers:
            # Sử dụng cùng tiêu đề và thông báo với trường hợp email không tồn tại
            self.show_message_dialog("Email không tồn tại", "Email không tồn tại trong hệ thống!")
            return False
        
        # Kiểm tra thêm độ dài email và các yêu cầu khác
        if len(email) > 50:
            # Sử dụng cùng tiêu đề và thông báo với trường hợp email không tồn tại
            self.show_message_dialog("Email không tồn tại", "Email không tồn tại trong hệ thống!")
            return False
            
        return True
    
    def on_login_success(self, user_data):
        """Xử lý khi đăng nhập thành công"""
        # Lưu dữ liệu trước khi đóng form
        self.save_data()
        # Phát signal đăng nhập thành công
        self.login_success.emit(user_data)
        
    def handle_login_failed(self, error_message):
        """Xử lý khi đăng nhập thất bại và hiển thị dialog tương ứng"""
        # Không còn gửi thông báo đến status bar
        self.reset_button()
        
        # Kiểm tra loại lỗi để xác định thông tin dialog phù hợp
        email = self.email_input.text().strip()
        error_message_lower = error_message.lower()
        is_unregistered_email = "email không tồn tại" in error_message_lower or "email does not exist" in error_message_lower
        is_wrong_password = (
            "sai mật khẩu" in error_message_lower or 
            "mật khẩu không chính xác" in error_message_lower or 
            "không chính xác" in error_message_lower or
            "incorrect password" in error_message_lower or
            "invalid login credentials" in error_message_lower or
            "invalid credentials" in error_message_lower
        )
        
        if is_unregistered_email:
            self.show_message_dialog("Email không tồn tại", "Email không tồn tại trong hệ thống!")
        elif is_wrong_password:
            self.show_message_dialog("Sai mật khẩu", "Mật khẩu không đúng.\nVui lòng thử lại!")
        else:
            self.show_message_dialog("Đăng nhập thất bại", error_message, 
                                   button_text="Đã hiểu")

    def _handle_register_click(self, dialog):
        """Xử lý khi nút đăng ký được nhấn"""
        dialog.accept()
        self.switch_form.emit(FormState.REGISTER)
        
    def _handle_forgot_password_click(self, dialog):
        """Xử lý khi nút quên mật khẩu được nhấn"""
        dialog.accept()
        self.switch_form.emit(FormState.FORGOT_PASSWORD)

    def on_login_clicked(self):
        """Xử lý khi nhấn nút đăng nhập"""
        email = self.email_input.text().strip()
        password = self.password_input.text()
        
        # Kiểm tra dữ liệu đầu vào
        if not self.validate_form():
            return
            
        # Disable nút đăng nhập và thay đổi văn bản
        self.login_button.setEnabled(False)
        self.login_button.setText("Đang đăng nhập...")
        QApplication.processEvents()
        
        # Lưu dữ liệu
        self.save_data()
        
        # Gọi API đăng nhập
        try:
            self.supabase.login(email, password)
        except Exception as e:
            self.reset_button()
            self.show_message_dialog("Lỗi đăng nhập", str(e))
    
    def show_password(self):
        """Hiển thị mật khẩu khi nhấn nút"""
        self.password_input.setEchoMode(QLineEdit.Normal)
        
    def hide_password(self):
        """Ẩn mật khẩu khi thả nút"""
        self.password_input.setEchoMode(QLineEdit.Password)

    def clear_email_error(self):
        """Xóa thông báo lỗi khi người dùng nhập lại email"""
        # Không còn gửi thông báo đến status bar và không thay đổi style
        pass
    
    def event(self, event):
        """Xử lý sự kiện phím Enter để đăng nhập"""
        if (event.type() == QEvent.KeyPress and 
            event.key() in [Qt.Key_Return, Qt.Key_Enter]):
            
            # Chỉ kích hoạt nút đăng nhập khi nút này đã được enable
            if self.login_button.isEnabled():
                self.login_button.click()
                return True
                
        return super().event(event)

    def show_message_dialog(self, title, message, button_text="OK", button_action=None, width=None, height=None):
        """
        Hiển thị dialog thông báo tùy chỉnh với nhiều tùy chọn
        
        Args:
            title (str): Tiêu đề dialog
            message (str): Nội dung thông báo
            button_text (str, optional): Văn bản trên nút (mặc định là "OK")
            button_action (function, optional): Hàm xử lý khi nhấn nút (nếu có)
            width (int, optional): Chiều rộng dialog (mặc định dựa vào loại dialog)
            height (int, optional): Chiều cao dialog (mặc định dựa vào loại dialog)
        """
        from PyQt5.QtWidgets import QPushButton
        
        # Sử dụng phương thức tạo dialog thống nhất
        dialog = self.create_error_dialog(self, title, message, button_text)
        
        # Nếu có button_action tùy chỉnh, gán cho nút
        if button_action:
            # Lấy nút từ dialog
            ok_button = None
            for child in dialog.children():
                if isinstance(child, QPushButton):
                    ok_button = child
                    break
            
            # Nếu tìm thấy nút, gán action
            if ok_button:
                # Xóa kết nối cũ
                ok_button.clicked.disconnect()
                # Thêm kết nối mới
                ok_button.clicked.connect(lambda: button_action(dialog))
        
        # Hiển thị dialog
        dialog.exec_()

    def reset_form(self):
        """Reset trạng thái form về mặc định"""
        # Khôi phục trạng thái nút đăng nhập
        self.login_button.setEnabled(True)
        self.login_button.setText("Đăng nhập")
        
        # Tải lại thông tin đã lưu
        self.load_saved_data()

    # Thêm phương thức mới để cập nhật trạng thái nút đăng nhập
    def update_login_button_state(self):
        """Cập nhật trạng thái nút đăng nhập dựa trên nội dung của các ô nhập"""
        email = self.email_input.text().strip()
        password = self.password_input.text()
        
        # Chỉ enable nút đăng nhập khi cả hai trường đều có dữ liệu
        self.login_button.setEnabled(bool(email) and bool(password))

class FormRegisterWidget(BaseForm):
    """Widget form đăng ký"""
    
    registration_completed = pyqtSignal(dict)  # Signal khi đăng ký thành công
    register_failed = pyqtSignal(str)  # Signal khi đăng ký thất bại
    switch_form = pyqtSignal(str)  # Signal yêu cầu chuyển form
    status_message = pyqtSignal(str)  # Signal gửi thông báo đến thanh trạng thái
    
    def __init__(self, parent=None, config=None, supabase_client=None):
        super().__init__(parent, config, supabase_client)
        self.settings = QSettings('AutoVideo', 'Register')
        self.last_registered_user = None
        self.setup_ui()
        
        # Kết nối signal từ SupabaseClient
        self.supabase.register_success.connect(self.on_register_success)
        self.supabase.register_failed.connect(self.on_register_failed)
        
        # Tải thông tin đã lưu (nếu có)
        self.load_saved_data()
        
        # Kết nối signal chuyển form để reset nút
        self.switch_form.connect(self.reset_button)
        
    def update_register_button_state(self):
        """Cập nhật trạng thái nút đăng ký dựa trên nội dung của tất cả các ô nhập"""
        email = self.email_input.text().strip()
        password = self.password_input.text()
        name = self.fullname_input.text().strip()
        phone = self.phone_input.text().strip()
        
        # Chỉ enable nút đăng ký khi tất cả các trường đều có dữ liệu
        self.register_button.setEnabled(bool(email) and bool(password) and bool(name) and bool(phone))
    
    def reset_button(self):
        """Reset trạng thái nút về mặc định"""
        self.register_button.setEnabled(True)
        self.register_button.setText("Đăng ký tài khoản")
        QApplication.processEvents()
        
    def focus_fullname(self):
        """Đặt focus vào ô họ tên và bôi đen nội dung"""
        self.fullname_input.setFocus()
        if self.fullname_input.text():
            self.fullname_input.selectAll()
            
    def focus_email(self):
        """Đặt focus vào ô email và bôi đen nội dung"""
        self.email_input.setFocus()
        if self.email_input.text():
            self.email_input.selectAll()
            
    def focus_phone(self):
        """Đặt focus vào ô số điện thoại và bôi đen nội dung"""
        self.phone_input.setFocus()
        if self.phone_input.text():
            self.phone_input.selectAll()
            
    def focus_password(self):
        """Đặt focus vào ô mật khẩu và bôi đen nội dung"""
        self.password_input.setFocus()
        if self.password_input.text():
            self.password_input.selectAll()
    
    def hideEvent(self, event):
        """Xử lý khi form bị ẩn"""
        super().hideEvent(event)
        self.reset_button()
        
    def showEvent(self, event):
        """Xử lý khi form được hiển thị"""
        super().showEvent(event)
        self.focus_fullname()
        
    def reset_form(self):
        """Reset trạng thái form đăng ký"""
        # Khôi phục trạng thái nút
        self.reset_button()
        
        # Tải lại dữ liệu đã lưu
        self.load_saved_data()
        
        # Focus vào ô đầu tiên
        self.focus_fullname()
    
    def load_saved_data(self):
        """Tải dữ liệu đã lưu"""
        email = self.settings.value('register/email', '')
        fullname = self.settings.value('register/fullname', '')
        phone = self.settings.value('register/phone', '')
        password = self.settings.value('register/password', '')
        
        if email:
            self.email_input.setText(email)
        if fullname:
            self.fullname_input.setText(fullname)
        if phone:
            self.phone_input.setText(phone)
        if password:
            self.password_input.setText(password)
            
    def save_data(self):
        """Lưu dữ liệu người dùng"""
        self.settings.setValue('register/email', self.email_input.text())
        self.settings.setValue('register/fullname', self.fullname_input.text())
        self.settings.setValue('register/phone', self.phone_input.text())
        self.settings.setValue('register/password', self.password_input.text())
        
    def setup_ui(self):
        """Thiết lập giao diện form đăng ký"""
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 10, 20, 20)
        layout.setSpacing(20)
        
        # Form container
        form_container = QGroupBox()
        self.set_groupbox_style(form_container, "Đăng ký")
        self.set_fixed_form_size(form_container)
        group_layout = QVBoxLayout(form_container)
        group_layout.setContentsMargins(20, 30, 20, 20)
        group_layout.setSpacing(20)
        
        # Form fields container
        form_layout = QVBoxLayout()
        form_layout.setSpacing(15)
        form_layout.setAlignment(Qt.AlignCenter)
        
        # Họ tên input
        fullname_container = QHBoxLayout()
        fullname_container.addStretch(1)
        self.fullname_input = QLineEdit()
        self.fullname_input.setPlaceholderText("Họ và tên")
        self.fullname_input.setFixedWidth(app_style.get_input_width())
        self.fullname_input.setFixedHeight(app_style.get_input_height())
        self.fullname_input.setStyleSheet(app_style.get_input_stylesheet())
        # Kết nối để cập nhật trạng thái nút đăng ký
        self.fullname_input.textChanged.connect(self.update_register_button_state)
        fullname_container.addWidget(self.fullname_input)
        fullname_container.addStretch(1)
        form_layout.addLayout(fullname_container)
        
        # Email input
        email_container = QHBoxLayout()
        email_container.addStretch(1)
        self.email_input = QLineEdit()
        self.email_input.setPlaceholderText("Email")
        self.email_input.setFixedWidth(app_style.get_input_width())
        self.email_input.setFixedHeight(app_style.get_input_height())
        self.email_input.setStyleSheet(app_style.get_input_stylesheet())
        # Kết nối sự kiện textChanged để xóa thông báo lỗi khi người dùng nhập lại
        self.email_input.textChanged.connect(self.clear_email_error)
        # Kết nối để cập nhật trạng thái nút đăng ký
        self.email_input.textChanged.connect(self.update_register_button_state)
        email_container.addWidget(self.email_input)
        email_container.addStretch(1)
        form_layout.addLayout(email_container)
        
        # Phone input
        phone_container = QHBoxLayout()
        phone_container.addStretch(1)
        self.phone_input = QLineEdit()
        self.phone_input.setPlaceholderText("Số điện thoại")
        self.phone_input.setFixedWidth(app_style.get_input_width())
        self.phone_input.setFixedHeight(app_style.get_input_height())
        self.phone_input.setStyleSheet(app_style.get_input_stylesheet())
        # Kết nối để cập nhật trạng thái nút đăng ký
        self.phone_input.textChanged.connect(self.update_register_button_state)
        phone_container.addWidget(self.phone_input)
        phone_container.addStretch(1)
        form_layout.addLayout(phone_container)
        
        # Password input
        password_container = QHBoxLayout()
        password_container.addStretch(1)
        self.password_input = QLineEdit()
        self.password_input.setEchoMode(QLineEdit.Password)
        self.password_input.setPlaceholderText("Mật khẩu")
        self.password_input.setFixedWidth(app_style.get_input_width())
        self.password_input.setFixedHeight(app_style.get_input_height())
        self.password_input.setStyleSheet(app_style.get_input_stylesheet())
        # Kết nối để cập nhật trạng thái nút đăng ký
        self.password_input.textChanged.connect(self.update_register_button_state)
        password_container.addWidget(self.password_input)
        password_container.addStretch(1)
        form_layout.addLayout(password_container)
        
        # Show password label (thay thế checkbox)
        show_password_container = QHBoxLayout()
        show_password_container.addStretch(1)
        
        # Container để giữ label với kích thước cố định
        show_password_widget = QWidget()
        show_password_widget.setFixedWidth(app_style.get_input_width())
        show_password_layout = QHBoxLayout(show_password_widget)
        show_password_layout.setContentsMargins(0, 0, 0, 0)
        
        # Spacer để đẩy label sang phải
        show_password_layout.addStretch()
        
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
        
        show_password_layout.addWidget(self.show_password_label, 0, Qt.AlignRight)
        show_password_container.addWidget(show_password_widget)
        show_password_container.addStretch(1)
        form_layout.addLayout(show_password_container)
        
        group_layout.addLayout(form_layout)
        
        # Nút đăng ký
        register_button_container = QHBoxLayout()
        register_button_container.setAlignment(Qt.AlignCenter)
        self.register_button = QPushButton("Đăng ký tài khoản")
        self.register_button.setFixedWidth(app_style.get_button_width())
        self.register_button.setFixedHeight(app_style.get_button_height())
        self.register_button.setStyleSheet(app_style.get_button_stylesheet())
        self.register_button.setFont(app_style.get_button_font())
        self.register_button.clicked.connect(self.on_register_clicked)
        # Mặc định nút đăng ký sẽ bị disable cho đến khi tất cả các trường đều có dữ liệu
        self.register_button.setEnabled(False)
        register_button_container.addWidget(self.register_button)
        group_layout.addLayout(register_button_container)
        
        # Link đăng nhập
        login_container = QHBoxLayout()
        login_container.setSpacing(0)
        login_container.addStretch()
        login_text = QLabel("Đã có tài khoản? ")
        login_container.addWidget(login_text)
        self.login_link = QPushButton("Đăng nhập")
        self.login_link.setFlat(True)
        self.login_link.setCursor(QCursor(Qt.PointingHandCursor))
        self.login_link.setStyleSheet(app_style.get_link_stylesheet())
        self.login_link.setFont(app_style.get_default_font())
        self.login_link.clicked.connect(lambda: self.switch_form.emit(FormState.LOGIN))
        login_container.addWidget(self.login_link)
        login_container.addStretch()
        
        group_layout.addLayout(login_container)
        group_layout.addStretch(1)
        
        # Thêm group vào layout chính
        layout.addWidget(form_container)
        
        # Focus vào họ tên
        self.fullname_input.setFocus()
        
        # Kiểm tra trạng thái ban đầu của nút đăng ký
        self.update_register_button_state()
    
    def clear_email_error(self):
        """Xóa thông báo lỗi email khi người dùng thay đổi email"""
        # Không còn gửi thông báo đến status bar và không thay đổi style
        pass
    
    def validate_form(self):
        """Kiểm tra dữ liệu form hợp lệ"""
        email = self.email_input.text().strip()
        password = self.password_input.text()
        name = self.fullname_input.text().strip()
        phone = self.phone_input.text().strip()
        
        # Kiểm tra họ tên
        if not name:
            return False, "Vui lòng nhập họ tên!", "fullname"
        if len(name) < 5:
            return False, "Tên không hợp lệ", "Họ và tên phải có ít nhất 5 ký tự!", "fullname"
            
        # Kiểm tra email 
        # Không cần kiểm tra email trống vì đã kiểm tra trong event()
        if not re.match(r"[^@]+@[^@]+\.[^@]+", email):
            return False, "Email không hợp lệ", "Email không đúng định dạng!", "email"
            
        # Kiểm tra nhà cung cấp email phải là các nhà cung cấp lớn
        major_providers = [
            "gmail.com", "yahoo.com", "yahoo.com.vn", "hotmail.com", 
            "outlook.com", "icloud.com", "aol.com", "msn.com", 
            "live.com", "me.com", "mac.com", "mail.com"
        ]
        
        domain = email.split('@')[-1].lower()
        if domain not in major_providers:
            return False, "Email không hợp lệ", "Email phải thuộc các nhà cung cấp lớn như Gmail, Yahoo, Outlook, Hotmail...", "email"
            
        if len(email) > 50:
            return False, "Email không hợp lệ", "Email không được vượt quá 50 ký tự!", "email"
            
        # Kiểm tra số điện thoại
        if not phone:
            return False, "Vui lòng nhập số điện thoại!", "phone"
        if not re.match(r"^[0-9]{10}$", phone):
            return False, "Số điện thoại không hợp lệ", "Số điện thoại phải có 10 chữ số!", "phone"
            
        # Kiểm tra mật khẩu
        if not password:
            return False, "Vui lòng nhập mật khẩu!", "password"
        if len(password) < 4:
            return False, "Mật khẩu không hợp lệ", "Mật khẩu phải có ít nhất 4 ký tự!", "password"
            
        return True, ""
        
    def on_register_clicked(self):
        """Xử lý khi nhấn nút đăng ký"""
        # Kiểm tra form
        validation_result = self.validate_form()
        is_valid = validation_result[0]
        
        if not is_valid:
            field_to_focus = None
            if len(validation_result) >= 3:
                # Có tiêu đề và nội dung chi tiết
                title = validation_result[1]
                message = validation_result[2]
                
                # Lấy trường cần focus nếu có
                if len(validation_result) >= 4:
                    field_to_focus = validation_result[3]
                    
                self.show_error_dialog(title, message, field_to_focus=field_to_focus)
            else:
                # Chỉ có thông báo đơn giản
                message = validation_result[1]
                
                # Lấy trường cần focus nếu có
                if len(validation_result) >= 3:
                    field_to_focus = validation_result[2]
                    
                self.show_error_dialog("Lỗi", message, field_to_focus=field_to_focus)
            return
            
        # Lấy thông tin từ form
        email = self.email_input.text().strip()
        password = self.password_input.text().strip()
        full_name = self.fullname_input.text().strip()
        phone = self.phone_input.text().strip()
        
        # Hiển thị trạng thái loading
        self.register_button.setEnabled(False)
        self.register_button.setText("Đang xử lý...")
        # Cập nhật giao diện ngay lập tức
        QApplication.processEvents()
        
        # Kiểm tra email và trạng thái tài khoản
        check_result = self._check_email_and_status(email)
        
        # Nếu check_result là False: email tồn tại và đã xác thực
        if check_result is False:
            # Hiển thị dialog thông báo email đã tồn tại
            self.show_error_dialog("Email đã tồn tại", "Email đã tồn tại trong hệ thống.\nVui lòng sử dụng email khác!", field_to_focus="email")
            return
            
        # Nếu check_result là dict: email tồn tại với trạng thái pending
        if isinstance(check_result, dict):
            user_data = check_result
            logger.info(f"Tiếp tục xác thực cho tài khoản pending: {email}")
            
            # Tạo và lưu mã OTP mới
            otp_code = self.supabase.otp.generate_otp()
            logger.debug(f"Đã tạo mã OTP mới: {otp_code}")
            self.supabase.otp.save_otp_to_user(user_data['id'], otp_code)
            
            # Gửi email OTP
            self.supabase.otp.send_otp(user_data['id'])
            logger.info(f"Đã gửi mã OTP đến email: {email}")
            
            # Cập nhật user_data thêm otp_code để form xác thực sử dụng
            user_data['otp_code'] = otp_code
            
            # Lưu thông tin người dùng
            self.last_registered_user = user_data
            logger.debug(f"Đã lưu user_data cho tài khoản pending: {user_data}")
            
            # Phát tín hiệu đăng ký thành công và chuyển sang form xác thực
            self.registration_completed.emit(user_data)
            self.switch_form.emit(FormState.VERIFY)
            
            # Khôi phục nút đăng ký
            self.register_button.setEnabled(True)
            self.register_button.setText("Đăng ký tài khoản")
            return
        
        # Nếu check_result là None: email chưa tồn tại, tiến hành đăng ký mới
        # Lưu dữ liệu mặc định
        self.save_data()
            
        # Gửi request đăng ký
        try:
            # Tạo dữ liệu đăng ký
            user_data = {
                "email": email,
                "password": password,
                "full_name": full_name,
                "phone": phone
            }
            
            # Đăng ký với API
            logger.debug(f"Đang đăng ký tài khoản mới: {email}")
            self.supabase.register(user_data)
            
        except Exception as e:
            logger.error(f"Lỗi khi đăng ký: {str(e)}")
            self.show_error_dialog("Lỗi đăng ký", f"Không thể đăng ký tài khoản: {str(e)}")

    def _check_email_and_status(self, email):
        """Kiểm tra email và trạng thái của tài khoản
        
        Returns:
            None: Nếu email không tồn tại hoặc đã cập nhật tài khoản pending
            user_data: Nếu email tồn tại với trạng thái 'pending'
            False: Nếu email tồn tại và không phải pending
        """
        try:
            user = self.supabase.user._get_user_by_email(email)
            if user is None:
                # Email không tồn tại
                return None
                
            # Email tồn tại, kiểm tra trạng thái
            if user.get('status') == 'pending':
                # Tài khoản đã đăng ký nhưng chưa xác thực
                # Trả về None để cho phép đăng ký lại (cập nhật tài khoản cũ)
                logger.info(f"Cho phép đăng ký lại với tài khoản pending: {email}")
                return None
            else:
                # Tài khoản đã đăng ký và đã xác thực
                logger.info(f"Tìm thấy tài khoản đã xác thực: {email}")
                return False
                
        except Exception as e:
            logger.error(f"Lỗi khi kiểm tra email và trạng thái: {str(e)}")
            return False

    def on_register_success(self, user_data):
        """Xử lý khi đăng ký thành công"""
        # Các dòng khôi phục nút đã được bỏ để giữ trạng thái "Đang xử lý..." cho đến khi chuyển form
        # self.register_button.setEnabled(True)
        # self.register_button.setText("Đăng ký tài khoản")
        
        # Kiểm tra xem user_data có ID hợp lệ không
        if not user_data.get('id'):
            logger.warning("Không có ID người dùng sau khi đăng ký thành công")
            
            # Truy vấn để lấy thông tin đầy đủ của người dùng
            fetched_user = self.supabase.user._get_user_by_email(user_data.get('email'))
            if fetched_user:
                user_data = fetched_user
                logger.debug(f"Đã lấy thông tin người dùng từ email: {user_data}")
            else:
                logger.error(f"Không tìm thấy người dùng với email: {user_data.get('email')}")
                # Khôi phục nút nếu có lỗi
                self.register_button.setEnabled(True)
                self.register_button.setText("Đăng ký tài khoản")
                return
        
        # Lưu mật khẩu vào user_data để sử dụng cho đăng nhập tự động sau khi xác thực
        user_data['password'] = self.password_input.text()
        
        # Tạo và lưu mã OTP
        otp_code = self.supabase.otp.generate_otp()
        logger.debug(f"Đã tạo mã OTP: {otp_code}")
        self.supabase.otp.save_otp_to_user(user_data['id'], otp_code)
        
        # Gửi email OTP
        self.supabase.otp.send_otp(user_data['id'])
        logger.info(f"Đã gửi mã OTP đến email: {user_data.get('email')}")
        
        # Cập nhật user_data thêm otp_code để form xác thực sử dụng
        user_data['otp_code'] = otp_code
        
        # Lưu thông tin người dùng đã đăng ký
        self.last_registered_user = user_data
        logger.debug(f"Đã lưu user_data trong FormRegisterWidget: {user_data}")
        
        # Phát tín hiệu đăng ký thành công
        self.registration_completed.emit(user_data)
        
        # Chuyển sang form xác thực OTP và khôi phục nút sau khi chuyển form
        self.switch_form.emit(FormState.VERIFY)
        
        # Khôi phục nút đăng ký sau khi chuyển form
        self.register_button.setEnabled(True)
        self.register_button.setText("Đăng ký tài khoản")

    def on_register_failed(self, error_message):
        """Xử lý khi đăng ký thất bại"""
        logger.error(f"Đăng ký thất bại: {error_message}")
        
        # Khôi phục nút đăng ký
        self.reset_button()
        
        # Hiển thị thông báo lỗi bằng dialog thống nhất thay vì QMessageBox
        self.show_error_dialog("Lỗi đăng ký", error_message)

    def show_password(self):
        """Hiển thị mật khẩu khi nhấn nút"""
        self.password_input.setEchoMode(QLineEdit.Normal)
        
    def hide_password(self):
        """Ẩn mật khẩu khi thả nút"""
        self.password_input.setEchoMode(QLineEdit.Password)
        
    def event(self, event):
        """Xử lý sự kiện phím Enter để đăng ký"""
        if (event.type() == QEvent.KeyPress and 
            event.key() in [Qt.Key_Return, Qt.Key_Enter]):
            
            # Chỉ kích hoạt nút đăng ký khi nút này đã được enable
            if self.register_button.isEnabled():
                self.register_button.click()
                return True
                
        return super().event(event)
        
    def show_error_dialog(self, title, message, button_text="OK", field_to_focus=None):
        """Hiển thị dialog lỗi với nút OK - đồng bộ với các form khác"""
        # Khôi phục trạng thái nút về mặc định
        self.register_button.setEnabled(True)
        self.register_button.setText("Đăng ký tài khoản")
        
        # Sử dụng phương thức tạo dialog thống nhất từ lớp cha
        dialog = self.create_error_dialog(self, title, message, button_text)
        dialog.exec_()
        
        # Focus vào trường có lỗi
        if field_to_focus:
            if field_to_focus == "fullname":
                self.focus_fullname()
            elif field_to_focus == "email":
                self.focus_email()
            elif field_to_focus == "phone":
                self.focus_phone()
            elif field_to_focus == "password":
                self.focus_password()