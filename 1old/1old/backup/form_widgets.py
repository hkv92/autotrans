from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                            QLineEdit, QPushButton, QMessageBox, QStackedWidget,
                            QFrame, QApplication, QFormLayout, QGroupBox, QCheckBox, QDialog)
from PyQt5.QtCore import Qt, pyqtSignal, QTimer, QSettings
from PyQt5.QtGui import QIcon, QPixmap
import re
import logging
from supabase import SupabaseClient
import datetime
import requests
import hashlib

# Thiết lập logging
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

class FormState:
    """Enum cho các trạng thái form"""
    LOGIN = "login"
    REGISTER = "register"
    FORGOT_PASSWORD = "forgot_password"
    VERIFY = "verify"

class FormContainer(QWidget):
    """Container chứa các form xác thực"""
    
    form_switched = pyqtSignal(str)  # Signal khi chuyển form, nhận tham số là chuỗi
    
    def __init__(self, parent=None, config=None):
        super().__init__(parent)
        self.config = config
        self.supabase = SupabaseClient(self.config)
        self.current_state = FormState.LOGIN
        self.settings = QSettings('AutoVideo', 'Login')
        self.registering_user = None  # Lưu thông tin người dùng đang đăng ký
        self.setup_ui()
        self.init_forms()
        
        # Đặt kích thước cố định cho container
        self.setFixedWidth(400)
        self.setMaximumHeight(450)
    
    def setup_ui(self):
        """Thiết lập giao diện chính"""
        # Layout chính
        self.main_layout = QVBoxLayout(self)
        self.main_layout.setContentsMargins(0, 0, 0, 0)  # Bỏ margins
        self.main_layout.setSpacing(0)  # Bỏ spacing
        
        # StackedWidget để chứa các form
        self.stack = QStackedWidget()
        self.main_layout.addWidget(self.stack)
        
        # Thêm stretch để đẩy nội dung lên trên
        self.main_layout.addStretch(1)
        
        self.setStyleSheet("""
            QWidget#form_container {
                background-color: white;
                border: 1px solid #ddd;
                border-radius: 8px;
            }
            QLineEdit {
                padding: 8px;
                border: 1px solid #ddd;
                border-radius: 4px;
                min-height: 20px;
            }
            QPushButton:not([flat="true"]) {
                padding: 12px;
                background-color: #4361ee;
                color: white;
                border: none;
                border-radius: 6px;
                min-height: 36px;
                font-weight: bold;
            }
            QPushButton:not([flat="true"]):hover {
                background-color: #3a56e4;
            }
            QPushButton:not([flat="true"]):pressed {
                background-color: #1e40af;
            }
            QGroupBox {
                border: none;
                font-weight: bold;
                font-size: 16px;
            }
            QGroupBox::title {
                font-weight: bold;
                font-size: 16px;
            }
        """)
    
    def init_forms(self):
        """Khởi tạo các form con"""
        print("Đang khởi tạo các form con")
        # Khởi tạo các form với config
        self.login_widget = FormLoginWidget(self, config=self.config)
        self.register_widget = FormRegisterWidget(self, config=self.config)
        self.forgot_password_widget = FormForgotPasswordWidget(self, config=self.config)
        self.verify_widget = FormVerifyWidget(self, config=self.config)
        
        # Thêm các form vào stack
        self.stack.addWidget(self.login_widget)
        self.stack.addWidget(self.register_widget)
        self.stack.addWidget(self.forgot_password_widget)
        self.stack.addWidget(self.verify_widget)
        
        # Kết nối signals
        self._connect_form_signals()
        print("Đã khởi tạo xong các form con")
    
    def _connect_form_signals(self):
        """Kết nối các signals của form"""
        # Login form signals
        self.login_widget.switch_form.connect(self.switch_form)
        
        # Register form signals
        self.register_widget.switch_form.connect(self.switch_form)
        self.register_widget.registration_completed.connect(self.on_registration_completed)
        
        # Forgot password form signals
        self.forgot_password_widget.switch_form.connect(self.switch_form)
        
        # Verify form signals
        self.verify_widget.switch_form.connect(self.switch_form)
    
    def switch_form(self, target_state):
        """Chuyển đổi giữa các form"""
        if target_state == self.current_state:
            return
            
        # Chuyển đổi form
        target_widget = None
        if target_state == FormState.LOGIN:
            target_widget = self.login_widget
        elif target_state == FormState.REGISTER:
            target_widget = self.register_widget
        elif target_state == FormState.FORGOT_PASSWORD:
            target_widget = self.forgot_password_widget
        elif target_state == FormState.VERIFY:
            target_widget = self.verify_widget
            
        if target_widget:
            # Nếu chuyển sang form xác thực từ form đăng ký, truyền user_data
            if target_state == FormState.VERIFY and self.current_state == FormState.REGISTER:
                # Lấy user_data từ form đăng ký
                if hasattr(self.register_widget, 'last_registered_user'):
                    self.verify_widget.set_user_data(self.register_widget.last_registered_user)
                    print(f"Đã truyền user_data sang form xác thực: {self.register_widget.last_registered_user}")
                
            self.stack.setCurrentWidget(target_widget)
            self.current_state = target_state
            
        # Emit signal với giá trị chuỗi
        self.form_switched.emit(target_state)  # target_state đã là chuỗi từ FormState

    def on_registration_completed(self, user_data):
        """Xử lý khi đăng ký thành công"""
        # Lưu thông tin người dùng
        self.registering_user = user_data
        print(f"Đã lưu user_data trong FormContainer: {user_data}")
        
        # Đặt dữ liệu này cho form xác thực
        self.verify_widget.set_user_data(user_data)
        print(f"Đã đặt user_data cho FormVerifyWidget: {user_data}")

class FormLoginWidget(QWidget):
    """Widget form đăng nhập"""
    
    login_success = pyqtSignal(dict)  # Signal khi đăng nhập thành công
    login_failed = pyqtSignal(str)  # Signal khi đăng nhập thất bại
    switch_form = pyqtSignal(str)  # Signal yêu cầu chuyển form
    
    def __init__(self, parent=None, config=None):
        super().__init__(parent)
        self.config = config if config else (parent.config if hasattr(parent, 'config') else None)
        self.supabase = SupabaseClient(self.config)
        self.settings = QSettings('AutoVideo', 'Login')
        self.setup_ui()
        self.load_saved_data()
        
        # Kết nối signals
        self.supabase.login_success.connect(self.on_login_success)
        self.supabase.login_failed.connect(self.on_login_failed)
        
    def load_saved_data(self):
        """Tải dữ liệu đã lưu"""
        email = self.settings.value('login/email', '')
        password = self.settings.value('login/password', '')
        if email:
            self.email_input.setText(email)
        if password:
            self.password_input.setText(password)
        
    def save_data(self):
        """Lưu dữ liệu người dùng"""
        self.settings.setValue('login/email', self.email_input.text())
        self.settings.setValue('login/password', self.password_input.text())
        
    def setup_ui(self):
        """Thiết lập giao diện form đăng nhập"""
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 10, 20, 20)
        layout.setSpacing(20)
        
        # Form container
        form_container = QGroupBox("Đăng nhập")
        form_container.setStyleSheet("""
            QGroupBox {
                font-weight: bold;
                font-size: 16px;
            }
        """)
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
        self.email_input.setFixedWidth(300)
        email_container.addWidget(self.email_input)
        email_container.addStretch(1)
        form_layout.addLayout(email_container)
        
        # Password input
        password_container = QHBoxLayout()
        password_container.addStretch(1)
        self.password_input = QLineEdit()
        self.password_input.setPlaceholderText("Mật khẩu")
        self.password_input.setEchoMode(QLineEdit.Password)
        self.password_input.setFixedWidth(300)
        password_container.addWidget(self.password_input)
        password_container.addStretch(1)
        form_layout.addLayout(password_container)
        
        # Container for checkbox and forgot password
        actions_container = QHBoxLayout()
        actions_container.addStretch(1)
        
        # Create a fixed width container for both checkbox and forgot link
        actions_widget = QWidget()
        actions_widget.setFixedWidth(300)
        actions_widget_layout = QHBoxLayout(actions_widget)
        actions_widget_layout.setContentsMargins(0, 0, 0, 0)
        actions_widget_layout.setSpacing(0)  # Giảm khoảng cách giữa các thành phần
        
        # Show password checkbox (left)
        self.show_password_cb = QCheckBox("Hiển thị mật khẩu")
        self.show_password_cb.stateChanged.connect(self.toggle_password_visibility)
        actions_widget_layout.addWidget(self.show_password_cb, 0, Qt.AlignLeft)
        
        # Add stretch to push forgot password to right
        actions_widget_layout.addStretch()
        
        # Forgot password link (right)
        self.forgot_link = QPushButton("Quên mật khẩu?")
        self.forgot_link.setFlat(True)
        self.forgot_link.setCursor(Qt.PointingHandCursor)
        self.forgot_link.setStyleSheet("""
            QPushButton {
                background-color: transparent;
                color: black;
                border: none;
                text-align: right;
                padding: 0;
            }
            QPushButton:hover {
                text-decoration: underline;
            }
        """)
        self.forgot_link.clicked.connect(lambda: self.switch_form.emit(FormState.FORGOT_PASSWORD))
        actions_widget_layout.addWidget(self.forgot_link, 0, Qt.AlignRight)
        
        actions_container.addWidget(actions_widget)
        actions_container.addStretch(1)
        form_layout.addLayout(actions_container)
        
        group_layout.addLayout(form_layout)
        
        # Nút đăng nhập
        login_container = QHBoxLayout()
        login_container.setAlignment(Qt.AlignCenter)
        self.login_button = QPushButton("Đăng nhập")
        self.login_button.setFixedWidth(300)
        self.login_button.setFixedHeight(36)
        self.login_button.setStyleSheet("""
            QPushButton {
                background-color: #4361ee;
                color: white;
                border: none;
                border-radius: 4px;
                padding: 8px;
                font-weight: bold;
            }
            QPushButton:hover {
                background-color: #3a56e4;
            }
            QPushButton:pressed {
                background-color: #1e40af;
            }
        """)
        self.login_button.clicked.connect(self.on_login_clicked)
        login_container.addWidget(self.login_button)
        group_layout.addLayout(login_container)
        
        # Link đăng ký
        register_container = QHBoxLayout()
        register_container.setSpacing(0)
        register_container.addStretch()
        register_text = QLabel("Chưa có tài khoản?")
        register_container.addWidget(register_text)
        self.register_link = QPushButton("Đăng ký")
        self.register_link.setFlat(True)
        self.register_link.setCursor(Qt.PointingHandCursor)
        self.register_link.setStyleSheet("""
            QPushButton {
                background-color: transparent;
                color: black;
                border: none;
                text-align: left;
                padding: 0 0 0 5px;
            }
            QPushButton:hover {
                text-decoration: underline;
            }
        """)
        self.register_link.clicked.connect(lambda: self.switch_form.emit(FormState.REGISTER))
        register_container.addWidget(self.register_link)
        register_container.addStretch()
        
        group_layout.addLayout(register_container)
        group_layout.addStretch(1)
        
        # Thêm group vào layout chính
        layout.addWidget(form_container)
        
        # Focus vào email
        self.email_input.setFocus()
        
    def validate_form(self):
        """Kiểm tra dữ liệu form"""
        email = self.email_input.text().strip()
        password = self.password_input.text().strip()
        
        logger.debug(f"Đang xác thực form đăng nhập: {email}")
        
        # Kiểm tra Email
        if not email:
            logger.warning("Lỗi đăng nhập: Email trống")
            QMessageBox.warning(self, "Lỗi", "Vui lòng nhập email")
            self.email_input.setFocus()
            return False
            
        if not re.match(r'^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$', email):
            logger.warning(f"Lỗi đăng nhập: Email không hợp lệ ({email})")
            QMessageBox.warning(self, "Lỗi", "Email không hợp lệ")
            self.email_input.setFocus()
            return False
            
        # Kiểm tra Mật khẩu
        if not password:
            logger.warning("Lỗi đăng nhập: Mật khẩu trống")
            QMessageBox.warning(self, "Lỗi", "Vui lòng nhập mật khẩu")
            self.password_input.setFocus()
            return False
        
        logger.debug("Form đăng nhập hợp lệ")    
        return True
        
    def on_login_clicked(self):
        """Xử lý khi nhấn nút đăng nhập"""
        if self.validate_form():
            # Lưu dữ liệu trước khi đăng nhập
            self.save_data()
            
            # Hiển thị thông báo đang đăng nhập
            QApplication.setOverrideCursor(Qt.WaitCursor)
            self.login_button.setEnabled(False)
            self.login_button.setText("Đang đăng nhập...")
            
            # Lấy dữ liệu form
            email = self.email_input.text().strip()
            password = self.password_input.text().strip()
            
            logger.info(f"Gửi yêu cầu đăng nhập tới Supabase: {email}")
            # Gọi API đăng nhập
            self.supabase.login(email, password)
            
    def on_login_success(self, user_data):
        """Xử lý khi đăng nhập thành công"""
        QApplication.restoreOverrideCursor()
        self.login_button.setEnabled(True)
        self.login_button.setText("Đăng nhập")
        
        logger.info(f"Đăng nhập thành công: {user_data.get('email')}")
        self.login_success.emit(user_data)
        
    def on_login_failed(self, error_message):
        """Xử lý khi đăng nhập thất bại"""
        QApplication.restoreOverrideCursor()
        self.login_button.setEnabled(True)
        self.login_button.setText("Đăng nhập")
        
        logger.error(f"Lỗi đăng nhập: {error_message}")
        self.login_failed.emit(error_message)
        QMessageBox.warning(self, "Lỗi đăng nhập", error_message) 

    def toggle_password_visibility(self, state):
        if state == Qt.Checked:
            self.password_input.setEchoMode(QLineEdit.Normal)
        else:
            self.password_input.setEchoMode(QLineEdit.Password)

class FormRegisterWidget(QWidget):
    """Widget form đăng ký"""
    
    registration_completed = pyqtSignal(dict)  # Signal khi đăng ký thành công
    register_failed = pyqtSignal(str)  # Signal khi đăng ký thất bại
    switch_form = pyqtSignal(str)  # Signal yêu cầu chuyển form
    
    def __init__(self, parent=None, config=None):
        super().__init__(parent)
        self.config = config if config else (parent.config if hasattr(parent, 'config') else None)
        self.supabase = SupabaseClient(self.config)
        self.settings = QSettings('AutoVideo', 'Register')
        self.last_registered_user = None  # Lưu thông tin người dùng vừa đăng ký
        self.setup_ui()
        self.load_saved_data()
        
        # Kết nối signals
        self.supabase.register_success.connect(self.on_register_success)
        self.supabase.register_failed.connect(self.on_register_failed)
        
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
            self.confirm_password_input.setText(password)
            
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
        form_container = QGroupBox("Đăng ký tài khoản")
        form_container.setStyleSheet("""
            QGroupBox {
                font-weight: bold;
                font-size: 16px;
            }
        """)
        group_layout = QVBoxLayout(form_container)
        group_layout.setContentsMargins(20, 30, 20, 20)
        group_layout.setSpacing(20)
        
        # Form fields container
        form_layout = QVBoxLayout()
        form_layout.setSpacing(15)
        form_layout.setAlignment(Qt.AlignCenter)
        
        # Fullname input
        fullname_container = QHBoxLayout()
        fullname_container.addStretch(1)
        self.fullname_input = QLineEdit()
        self.fullname_input.setPlaceholderText("Họ và tên")
        self.fullname_input.setFixedWidth(300)
        fullname_container.addWidget(self.fullname_input)
        fullname_container.addStretch(1)
        form_layout.addLayout(fullname_container)
        
        # Email input
        email_container = QHBoxLayout()
        email_container.addStretch(1)
        self.email_input = QLineEdit()
        self.email_input.setPlaceholderText("Email")
        self.email_input.setFixedWidth(300)
        email_container.addWidget(self.email_input)
        email_container.addStretch(1)
        form_layout.addLayout(email_container)
        
        # Phone input
        phone_container = QHBoxLayout()
        phone_container.addStretch(1)
        self.phone_input = QLineEdit()
        self.phone_input.setPlaceholderText("Số điện thoại")
        self.phone_input.setFixedWidth(300)
        phone_container.addWidget(self.phone_input)
        phone_container.addStretch(1)
        form_layout.addLayout(phone_container)
        
        # Password input
        password_container = QHBoxLayout()
        password_container.addStretch(1)
        self.password_input = QLineEdit()
        self.password_input.setPlaceholderText("Mật khẩu")
        self.password_input.setEchoMode(QLineEdit.Password)
        self.password_input.setFixedWidth(300)
        password_container.addWidget(self.password_input)
        password_container.addStretch(1)
        form_layout.addLayout(password_container)
        
        # Confirm password input
        confirm_password_container = QHBoxLayout()
        confirm_password_container.addStretch(1)
        self.confirm_password_input = QLineEdit()
        self.confirm_password_input.setPlaceholderText("Xác nhận mật khẩu")
        self.confirm_password_input.setEchoMode(QLineEdit.Password)
        self.confirm_password_input.setFixedWidth(300)
        confirm_password_container.addWidget(self.confirm_password_input)
        confirm_password_container.addStretch(1)
        form_layout.addLayout(confirm_password_container)
        
        # Show password checkbox
        show_password_container = QHBoxLayout()
        show_password_container.addStretch(1)
        
        checkbox_widget = QWidget()
        checkbox_widget.setFixedWidth(300)
        checkbox_layout = QHBoxLayout(checkbox_widget)
        checkbox_layout.setContentsMargins(0, 0, 0, 0)
        
        self.show_password_cb = QCheckBox("Hiển thị mật khẩu")
        self.show_password_cb.stateChanged.connect(self.toggle_password_visibility)
        checkbox_layout.addWidget(self.show_password_cb, 0, Qt.AlignLeft)
        checkbox_layout.addStretch()
        
        show_password_container.addWidget(checkbox_widget)
        show_password_container.addStretch(1)
        form_layout.addLayout(show_password_container)
        
        group_layout.addLayout(form_layout)
        
        # Nút đăng ký
        register_button_container = QHBoxLayout()
        register_button_container.setAlignment(Qt.AlignCenter)
        self.register_button = QPushButton("Đăng ký tài khoản")
        self.register_button.setFixedWidth(300)
        self.register_button.setFixedHeight(36)
        self.register_button.setStyleSheet("""
            QPushButton {
                background-color: #4361ee;
                color: white;
                border: none;
                border-radius: 4px;
                padding: 8px;
                font-weight: bold;
            }
            QPushButton:hover {
                background-color: #3a56e4;
            }
            QPushButton:pressed {
                background-color: #1e40af;
            }
        """)
        self.register_button.clicked.connect(self.on_register_clicked)
        register_button_container.addWidget(self.register_button)
        group_layout.addLayout(register_button_container)
        
        # Link đăng nhập
        login_container = QHBoxLayout()
        login_container.setSpacing(0)
        login_container.addStretch()
        login_text = QLabel("Đã có tài khoản?")
        login_container.addWidget(login_text)
        self.login_link = QPushButton("Đăng nhập")
        self.login_link.setFlat(True)
        self.login_link.setCursor(Qt.PointingHandCursor)
        self.login_link.setStyleSheet("""
            QPushButton {
                background-color: transparent;
                color: black;
                border: none;
                text-align: left;
                padding: 0 0 0 5px;
            }
            QPushButton:hover {
                text-decoration: underline;
            }
        """)
        self.login_link.clicked.connect(lambda: self.switch_form.emit(FormState.LOGIN))
        login_container.addWidget(self.login_link)
        login_container.addStretch()
        
        group_layout.addLayout(login_container)
        group_layout.addStretch(1)
        
        # Thêm group vào layout chính
        layout.addWidget(form_container)
        
        # Focus vào họ tên
        self.fullname_input.setFocus()
        
    def validate_form(self):
        """Kiểm tra dữ liệu form hợp lệ"""
        email = self.email_input.text().strip()
        password = self.password_input.text()
        confirm = self.confirm_password_input.text()
        name = self.fullname_input.text().strip()
        phone = self.phone_input.text().strip()
        
        # Kiểm tra email
        if not email:
            QMessageBox.warning(self, "Lỗi", "Vui lòng nhập email")
            return False
        if not re.match(r"[^@]+@[^@]+\.[^@]+", email):
            QMessageBox.warning(self, "Lỗi", "Email không hợp lệ")
            return False
            
        # Kiểm tra mật khẩu
        if not password:
            QMessageBox.warning(self, "Lỗi", "Vui lòng nhập mật khẩu")
            return False
        if len(password) < 6:
            QMessageBox.warning(self, "Lỗi", "Mật khẩu phải có ít nhất 6 ký tự")
            return False
        if password != confirm:
            QMessageBox.warning(self, "Lỗi", "Mật khẩu xác nhận không khớp")
            return False
            
        # Kiểm tra họ tên
        if not name:
            QMessageBox.warning(self, "Lỗi", "Vui lòng nhập họ tên")
            return False
            
        # Kiểm tra số điện thoại
        if not phone:
            QMessageBox.warning(self, "Lỗi", "Vui lòng nhập số điện thoại")
            return False
        if not re.match(r"^[0-9]{10}$", phone):
            QMessageBox.warning(self, "Lỗi", "Số điện thoại không hợp lệ")
            return False
            
        return True
        
    def on_register_clicked(self):
        """Xử lý khi nhấn nút đăng ký"""
        if self.validate_form():
            try:
                # Lưu dữ liệu trước khi đăng ký
                self.save_data()
                
                # Disable nút đăng ký và hiển thị trạng thái loading
                self.register_button.setEnabled(False)
                self.register_button.setText("Đang đăng ký...")
                
                # Lấy dữ liệu từ form
                email = self.email_input.text().strip()
                password = self.password_input.text()
                full_name = self.fullname_input.text().strip()
                phone = self.phone_input.text().strip()
                
                # In thông tin debug
                print(f"Attempting to register with email: {email}")
                
                # Kiểm tra trùng email trước khi đăng ký
                existing_user = self.supabase._get_user_by_email(email)
                if existing_user:
                    print(f"Email {email} already exists")
                    self.register_button.setEnabled(True)
                    self.register_button.setText("Đăng ký tài khoản")
                    QMessageBox.warning(self, "Lỗi đăng ký", "Email này đã tồn tại trong hệ thống")
                    return
                
                print(f"Email check passed: {email} is not registered")
                
                # Tạo mã băm cho mật khẩu để debug
                hashed_password = hashlib.sha256(password.encode()).hexdigest()
                print(f"Password hash generated: {hashed_password[:5]}...{hashed_password[-5:]}")
                
                # Chuẩn bị dữ liệu đăng ký đầy đủ
                current_time = datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S")
                one_year_later = (datetime.datetime.now() + datetime.timedelta(days=365)).strftime("%Y-%m-%d %H:%M:%S")
                
                user_data = {
                    "email": email,
                    "password": password,  # SupabaseClient sẽ mã hóa
                    "full_name": full_name,
                    "phone": phone
                }
                
                print(f"Prepared user data for registration: {user_data}")
                
                # Gọi phương thức register của SupabaseClient
                print("Calling supabase.register()")
                result = self.supabase.register(user_data)
                
                print(f"Registration result: {result}")
                
                if result:
                    # Đăng ký thành công
                    print(f"Successfully registered user: {email}")
                    
                    # Lấy thông tin người dùng đã đăng ký
                    fetched_user = self.supabase._get_user_by_email(email)
                    if fetched_user:
                        print(f"Retrieved user data after registration: User ID {fetched_user['id']}")
                        
                        # Tạo và lưu mã OTP
                        otp_code = self.supabase.generate_otp()
                        print(f"Generated OTP: {otp_code}")
                        self.supabase.save_otp_to_user(fetched_user['id'], otp_code)
                        print(f"Saved OTP to user {fetched_user['id']}")
                        
                        # Gửi email OTP
                        self.supabase.send_otp(fetched_user['id'])
                        print(f"Sent OTP email to {email}")
                        
                        # Hiển thị thông báo
                        QMessageBox.information(
                            self,
                            "Đăng ký thành công",
                            f"Tài khoản {email} đã được tạo thành công. Vui lòng nhập mã xác thực 4 chữ số đã được gửi đến email của bạn."
                        )
                        
                        # Khôi phục trạng thái nút đăng ký
                        self.register_button.setEnabled(True)
                        self.register_button.setText("Đăng ký tài khoản")
                        
                        # Chuyển sang form xác thực OTP với dữ liệu người dùng
                        self.on_register_success(fetched_user)
                    else:
                        print(f"Could not retrieve user after registration: {email}")
                        self.register_button.setEnabled(True)
                        self.register_button.setText("Đăng ký tài khoản")
                        QMessageBox.warning(self, "Lỗi sau đăng ký", "Tài khoản đã được tạo nhưng không thể lấy thông tin người dùng.")
                else:
                    # Đăng ký thất bại
                    print(f"Registration failed for email: {email}")
                    self.register_button.setEnabled(True)
                    self.register_button.setText("Đăng ký tài khoản")
                    QMessageBox.warning(self, "Lỗi đăng ký", f"Không thể đăng ký tài khoản. Vui lòng kiểm tra lại thông tin.")
            
            except Exception as e:
                print(f"Exception during registration: {str(e)}")
                self.register_button.setEnabled(True)
                self.register_button.setText("Đăng ký tài khoản")
                error_message = f"Lỗi không xác định: {str(e)}"
                print(f"Lỗi khi đăng ký: {error_message}")
                self.register_failed.emit(error_message)
                QMessageBox.warning(self, "Lỗi đăng ký", error_message)
        
    def on_register_success(self, user_data):
        """Xử lý khi đăng ký thành công"""
        self.register_button.setEnabled(True)
        self.register_button.setText("Đăng ký tài khoản")
        
        # Lưu thông tin người dùng đã đăng ký
        self.last_registered_user = user_data
        print(f"Đã lưu user_data trong FormRegisterWidget: {user_data}")
        
        # Phát tín hiệu đăng ký thành công
        self.registration_completed.emit(user_data)
        
        # Chuyển sang form xác thực OTP
        self.switch_form.emit(FormState.VERIFY)
        
    def on_register_failed(self, error_message):
        """Xử lý khi đăng ký thất bại"""
        self.register_button.setEnabled(True)
        self.register_button.setText("Đăng ký tài khoản")
        self.register_failed.emit(error_message)
        QMessageBox.warning(self, "Lỗi đăng ký", 
                          f"Không thể đăng ký tài khoản: {error_message}")

    def toggle_password_visibility(self, state):
        if state == Qt.Checked:
            self.password_input.setEchoMode(QLineEdit.Normal)
            self.confirm_password_input.setEchoMode(QLineEdit.Normal)
        else:
            self.password_input.setEchoMode(QLineEdit.Password)
            self.confirm_password_input.setEchoMode(QLineEdit.Password)

class FormForgotPasswordWidget(QWidget):
    """Widget form quên mật khẩu"""
    
    reset_completed = pyqtSignal()  # Signal khi gửi yêu cầu thành công
    switch_form = pyqtSignal(str)  # Signal yêu cầu chuyển form
    
    def __init__(self, parent=None, config=None):
        super().__init__(parent)
        self.config = config if config else (parent.config if hasattr(parent, 'config') else None)
        self.supabase = SupabaseClient(self.config)
        self.settings = QSettings('AutoVideo', 'ForgotPassword')
        self.setup_ui()
        self.load_saved_data()
        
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
        form_container = QGroupBox("Khôi phục mật khẩu")
        form_container.setStyleSheet("""
            QGroupBox {
                font-weight: bold;
                font-size: 16px;
            }
        """)
        group_layout = QVBoxLayout(form_container)
        group_layout.setContentsMargins(20, 30, 20, 20)
        group_layout.setSpacing(20)
        
        # Thông báo hướng dẫn
        info_label = QLabel("Nhập email của bạn để nhận hướng dẫn khôi phục mật khẩu")
        info_label.setWordWrap(True)
        info_label.setAlignment(Qt.AlignCenter)
        group_layout.addWidget(info_label)
        
        # Form fields container
        form_layout = QVBoxLayout()
        form_layout.setSpacing(15)
        form_layout.setAlignment(Qt.AlignCenter)
        
        # Email input
        email_container = QHBoxLayout()
        email_container.addStretch(1)
        self.email_input = QLineEdit()
        self.email_input.setPlaceholderText("Email")
        self.email_input.setFixedWidth(300)
        email_container.addWidget(self.email_input)
        email_container.addStretch(1)
        form_layout.addLayout(email_container)
        
        group_layout.addLayout(form_layout)
        
        # Nút gửi yêu cầu
        send_button_container = QHBoxLayout()
        send_button_container.setAlignment(Qt.AlignCenter)
        self.send_button = QPushButton("Gửi yêu cầu")
        self.send_button.setFixedWidth(300)
        self.send_button.setFixedHeight(36)
        self.send_button.setStyleSheet("""
            QPushButton {
                background-color: #4361ee;
                color: white;
                border: none;
                border-radius: 4px;
                padding: 8px;
                font-weight: bold;
            }
            QPushButton:hover {
                background-color: #3a56e4;
            }
            QPushButton:pressed {
                background-color: #1e40af;
            }
        """)
        self.send_button.clicked.connect(self.on_send_clicked)
        send_button_container.addWidget(self.send_button)
        group_layout.addLayout(send_button_container)
        
        # Link quay lại
        back_container = QHBoxLayout()
        back_container.setSpacing(0)
        back_container.addStretch()
        self.back_link = QPushButton("Quay lại đăng nhập?")
        self.back_link.setFlat(True)
        self.back_link.setCursor(Qt.PointingHandCursor)
        self.back_link.setStyleSheet("""
            QPushButton {
                background-color: transparent;
                color: black;
                border: none;
                text-align: left;
                padding: 0;
            }
            QPushButton:hover {
                text-decoration: underline;
            }
        """)
        self.back_link.clicked.connect(lambda: self.switch_form.emit(FormState.LOGIN))
        back_container.addWidget(self.back_link)
        back_container.addStretch()
        
        group_layout.addLayout(back_container)
        group_layout.addStretch(1)
        
        # Thêm group vào layout chính
        layout.addWidget(form_container)
        
        # Focus vào email
        self.email_input.setFocus()
        
    def validate_form(self):
        """Kiểm tra dữ liệu form"""
        email = self.email_input.text().strip()
        
        if not email:
            QMessageBox.warning(self, "Lỗi", "Vui lòng nhập email")
            self.email_input.setFocus()
            return False
            
        if not re.match(r'^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$', email):
            QMessageBox.warning(self, "Lỗi", "Email không hợp lệ")
            self.email_input.setFocus()
            return False
            
        return True
        
    def on_send_clicked(self):
        """Xử lý khi nhấn nút gửi yêu cầu"""
        if self.validate_form():
            # Lưu dữ liệu trước khi gửi yêu cầu
            self.save_data()
            
            # Hiển thị thông báo đang xử lý
            QApplication.setOverrideCursor(Qt.WaitCursor)
            self.send_button.setEnabled(False)
            self.send_button.setText("Đang gửi yêu cầu...")
            
            try:
                # Gọi API reset password
                email = self.email_input.text().strip()
                success = self.supabase.reset_password(email)
                
                if success:
                    self.on_reset_sent()
                else:
                    self.on_reset_failed("Không thể gửi yêu cầu khôi phục mật khẩu")
            except Exception as e:
                self.on_reset_failed(str(e))
            
    def on_reset_sent(self):
        """Xử lý khi gửi yêu cầu thành công"""
        QApplication.restoreOverrideCursor()
        self.send_button.setEnabled(True)
        self.send_button.setText("Gửi yêu cầu")
        
        QMessageBox.information(
            self,
            "Thành công",
            "Hướng dẫn khôi phục mật khẩu đã được gửi đến email của bạn"
        )
        
        self.reset_completed.emit()
        self.switch_form.emit(FormState.LOGIN)
        
    def on_reset_failed(self, error_message):
        """Xử lý khi gửi yêu cầu thất bại"""
        QApplication.restoreOverrideCursor()
        self.send_button.setEnabled(True)
        self.send_button.setText("Gửi yêu cầu")
        
        QMessageBox.warning(self, "Lỗi", error_message)

class FormVerifyWidget(QWidget):
    """Widget form xác thực OTP"""
    
    verify_completed = pyqtSignal(dict)  # Signal khi xác thực thành công
    switch_form = pyqtSignal(str)  # Signal yêu cầu chuyển form
    
    def __init__(self, parent=None, config=None, user_data=None):
        super().__init__(parent)
        self.config = config if config else (parent.config if hasattr(parent, 'config') else None)
        self.supabase = SupabaseClient(self.config)
        self.user_data = user_data
        print(f"Form xác thực OTP được khởi tạo với user_data: {str(user_data)}")
        self.setup_ui()
        
        # Kết nối signals
        self.supabase.otp_verify_success.connect(self.on_otp_verify_success)
        self.supabase.otp_verify_failed.connect(self.on_otp_verify_failed)
        self.supabase.otp_sent_success.connect(self.on_otp_sent_success)
        self.supabase.otp_sent_failed.connect(self.on_otp_sent_failed)
    
    def set_user_data(self, user_data):
        """Cập nhật thông tin người dùng"""
        self.user_data = user_data
        print(f"Đã cập nhật user_data trong FormVerifyWidget: {str(user_data)}")
    
    def on_otp_sent_success(self, user_data):
        """Xử lý khi gửi OTP thành công"""
        QApplication.restoreOverrideCursor()
        self.resend_button.setEnabled(False)
        
        # Khởi động lại timer
        self.countdown = 60
        self.timer.start(1000)
        
        # Cập nhật user_data nếu cần
        if not self.user_data and user_data:
            self.user_data = user_data
            
        QMessageBox.information(
            self,
            "Thành công",
            "Đã gửi lại mã xác thực đến email của bạn"
        )
    
    def on_otp_sent_failed(self, error_message):
        """Xử lý khi gửi OTP thất bại"""
        QApplication.restoreOverrideCursor()
        self.resend_button.setEnabled(True)
        
        QMessageBox.warning(
            self,
            "Lỗi",
            f"Không thể gửi lại mã xác thực: {error_message}"
        )
        
    def setup_ui(self):
        """Thiết lập giao diện form xác thực OTP"""
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 10, 20, 20)
        layout.setSpacing(20)
        
        # Form container
        form_container = QGroupBox("Xác thực OTP")
        form_container.setStyleSheet("""
            QGroupBox {
                font-weight: bold;
                font-size: 16px;
            }
        """)
        group_layout = QVBoxLayout(form_container)
        group_layout.setContentsMargins(20, 30, 20, 20)
        group_layout.setSpacing(20)
        
        # Thông báo hướng dẫn
        info_label = QLabel("Nhập mã OTP 4 chữ số đã được gửi đến email của bạn")
        info_label.setWordWrap(True)
        info_label.setAlignment(Qt.AlignCenter)
        group_layout.addWidget(info_label)
        
        # OTP input fields
        otp_layout = QHBoxLayout()
        otp_layout.setSpacing(10)
        otp_layout.setAlignment(Qt.AlignCenter)
        
        self.otp_inputs = []
        for i in range(4):  # Sử dụng 4 ô nhập thay vì 6
            otp_input = QLineEdit()
            otp_input.setMaxLength(1)
            otp_input.setFixedSize(40, 40)
            otp_input.setAlignment(Qt.AlignCenter)
            otp_input.textChanged.connect(lambda text, index=i: self.on_digit_changed(text, index))
            self.otp_inputs.append(otp_input)
            otp_layout.addWidget(otp_input)
            
        group_layout.addLayout(otp_layout)
        
        # Timer và nút gửi lại
        timer_container = QHBoxLayout()
        timer_container.setAlignment(Qt.AlignCenter)
        
        self.timer_label = QLabel()
        timer_container.addWidget(self.timer_label)
        
        self.resend_button = QPushButton("Gửi lại mã")
        self.resend_button.clicked.connect(self.resend_otp)
        self.resend_button.setEnabled(False)
        timer_container.addWidget(self.resend_button)
        
        group_layout.addLayout(timer_container)
        
        # Nút xác thực
        self.verify_button = QPushButton("Xác thực")
        self.verify_button.setFixedHeight(36)
        self.verify_button.setStyleSheet("""
            QPushButton {
                background-color: #4361ee;
                color: white;
                border: none;
                border-radius: 4px;
                padding: 8px;
                font-weight: bold;
            }
            QPushButton:hover {
                background-color: #3a56e4;
            }
            QPushButton:pressed {
                background-color: #1e40af;
            }
        """)
        self.verify_button.clicked.connect(self.verify_otp)
        group_layout.addWidget(self.verify_button)
        
        # Link quay lại
        back_container = QHBoxLayout()
        back_container.setSpacing(0)
        back_container.addStretch()
        self.back_link = QPushButton("Quay lại đăng nhập?")
        self.back_link.setFlat(True)
        self.back_link.setCursor(Qt.PointingHandCursor)
        self.back_link.setStyleSheet("""
            QPushButton {
                background-color: transparent;
                color: black;
                border: none;
                text-align: left;
                padding: 0;
            }
            QPushButton:hover {
                text-decoration: underline;
            }
        """)
        self.back_link.clicked.connect(lambda: self.switch_form.emit(FormState.LOGIN))
        back_container.addWidget(self.back_link)
        back_container.addStretch()
        
        group_layout.addLayout(back_container)
        group_layout.addStretch(1)
        
        # Thêm group vào layout chính
        layout.addWidget(form_container)
        
        # Focus vào ô đầu tiên
        self.otp_inputs[0].setFocus()
        
        # Khởi động timer
        self.countdown = 60
        self.timer = QTimer()
        self.timer.timeout.connect(self.update_timer)
        self.timer.start(1000)
        self.update_timer()
        
    def update_timer(self):
        """Cập nhật hiển thị thời gian chờ"""
        if self.countdown > 0:
            self.timer_label.setText(f"Gửi lại mã sau {self.countdown}s")
            self.countdown -= 1
        else:
            self.timer_label.setText("")
            self.resend_button.setEnabled(True)
            self.timer.stop()
            
    def on_digit_changed(self, text, index):
        """Xử lý khi nhập số"""
        if text and index < len(self.otp_inputs) - 1:
            self.otp_inputs[index + 1].setFocus()
            
    def verify_otp(self):
        """Xác thực mã OTP"""
        otp = ''.join(input.text() for input in self.otp_inputs)
        
        if len(otp) != 4:  # Kiểm tra 4 chữ số thay vì 6
            QMessageBox.warning(self, "Lỗi", "Vui lòng nhập đủ 4 số")
            return
            
        if not otp.isdigit():
            QMessageBox.warning(self, "Lỗi", "Mã OTP chỉ được chứa số")
            return
            
        # Hiển thị thông báo đang xử lý
        QApplication.setOverrideCursor(Qt.WaitCursor)
        self.verify_button.setEnabled(False)
        self.verify_button.setText("Đang xác thực...")
        
        # Gọi API xác thực OTP
        if not self.user_data:
            QApplication.restoreOverrideCursor()
            self.verify_button.setEnabled(True)
            self.verify_button.setText("Xác thực")
            print(f"Lỗi: Không có thông tin người dùng trong FormVerifyWidget")
            
            # Thử tìm user theo email từ form đăng ký
            if hasattr(self.parent(), 'register_widget') and hasattr(self.parent().register_widget, 'email_input'):
                email = self.parent().register_widget.email_input.text().strip()
                if email:
                    user = self.supabase._get_user_by_email(email)
                    if user:
                        self.user_data = user
                        print(f"Đã tìm thấy user_data từ email: {user}")
                        # Thử lại xác thực với dữ liệu đã tìm được
                        self.supabase.verify_otp(otp, self.user_data)
            return
            
            QMessageBox.warning(self, "Lỗi", 
                               "Không có thông tin người dùng để xác thực. Vui lòng quay lại đăng nhập và thử lại.")
            return
            
        # Nếu có thông tin người dùng, gọi API xác thực
        print(f"Đang xác thực OTP cho user: {self.user_data}")
        self.supabase.verify_otp(otp, self.user_data)
        
    def resend_otp(self):
        """Gửi lại mã OTP"""
        # Kiểm tra nếu không có user_data
        if not self.user_data:
            print("Không có thông tin người dùng để gửi lại OTP")
            
            # Thử tìm user_data từ parent hoặc form đăng ký
            if hasattr(self.parent(), 'registering_user') and self.parent().registering_user:
                self.user_data = self.parent().registering_user
                print(f"Đã lấy user_data từ FormContainer: {self.user_data}")
            elif hasattr(self.parent(), 'register_widget') and hasattr(self.parent().register_widget, 'last_registered_user'):
                self.user_data = self.parent().register_widget.last_registered_user
                print(f"Đã lấy user_data từ FormRegisterWidget: {self.user_data}")
            else:
                # Thử tìm user theo email từ form đăng ký
                if hasattr(self.parent(), 'register_widget') and hasattr(self.parent().register_widget, 'email_input'):
                    email = self.parent().register_widget.email_input.text().strip()
                    if email:
                        user = self.supabase._get_user_by_email(email)
                        if user:
                            self.user_data = user
                            print(f"Đã tìm thấy user_data từ email: {user}")
            
            # Nếu vẫn không tìm thấy user_data
            if not self.user_data:
                QMessageBox.warning(self, "Lỗi", "Không có thông tin người dùng để gửi lại mã OTP")
                return
        
        # Hiển thị thông báo đang xử lý
        QApplication.setOverrideCursor(Qt.WaitCursor)
        self.resend_button.setEnabled(False)
        
        # Reset timer
        self.countdown = 60
        self.timer.start(1000)
        
        # Gọi API gửi lại OTP
        self.supabase.resend_otp(self.user_data)
        
    def on_otp_verify_success(self, user_data):
        """Xử lý khi xác thực thành công"""
        QApplication.restoreOverrideCursor()
        self.verify_button.setEnabled(True)
        self.verify_button.setText("Xác thực")
        
        QMessageBox.information(
            self,
            "Thành công",
            "Xác thực tài khoản thành công"
        )
        
        self.verify_completed.emit(user_data)
        self.switch_form.emit(FormState.LOGIN)
        
    def on_otp_verify_failed(self, error_message):
        """Xử lý khi xác thực thất bại"""
        QApplication.restoreOverrideCursor()
        self.verify_button.setEnabled(True)
        self.verify_button.setText("Xác thực")
        
        QMessageBox.warning(self, "Lỗi", error_message)
        
        # Clear các ô input
        for input in self.otp_inputs:
            input.clear()
        self.otp_inputs[0].setFocus()

class AccountStatusWidget(QWidget):
    """Widget hiển thị trạng thái tài khoản"""
    
    account_expired = pyqtSignal()  # Signal khi tài khoản hết hạn
    
    def __init__(self, parent=None):
        super().__init__(parent)
        self.user_data = None
        self.setup_ui()
        
        # Timer để cập nhật trạng thái
        self.update_timer = QTimer()
        self.update_timer.timeout.connect(self.update_status)
        self.update_timer.start(60000)  # Cập nhật mỗi phút
        
    def setup_ui(self):
        """Thiết lập giao diện"""
        layout = QHBoxLayout(self)
        layout.setContentsMargins(10, 5, 10, 5)
        
        # Avatar hoặc icon
        self.avatar_label = QLabel()
        self.avatar_label.setFixedSize(32, 32)
        self.avatar_label.setStyleSheet("""
            QLabel {
                background-color: #ddd;
                border-radius: 16px;
            }
        """)
        layout.addWidget(self.avatar_label)
        
        # Thông tin tài khoản
        info_layout = QVBoxLayout()
        
        self.name_label = QLabel("Chưa đăng nhập")
        self.name_label.setStyleSheet("font-weight: bold;")
        info_layout.addWidget(self.name_label)
        
        self.status_label = QLabel("")
        self.status_label.setStyleSheet("color: #666;")
        info_layout.addWidget(self.status_label)
        
        layout.addLayout(info_layout)
        layout.addStretch()
        
        # Nút đăng xuất
        self.logout_button = QPushButton("Đăng xuất")
        self.logout_button.setVisible(False)
        self.logout_button.setStyleSheet("""
            QPushButton {
                background-color: transparent;
                color: #666;
                border: none;
                padding: 5px 10px;
            }
            QPushButton:hover {
                color: #333;
                text-decoration: underline;
            }
        """)
        layout.addWidget(self.logout_button)
        
    def set_user(self, user_data):
        """Cập nhật thông tin người dùng"""
        self.user_data = user_data
        
        if user_data:
            # Hiển thị thông tin người dùng
            self.name_label.setText(user_data.get('name', 'Không có tên'))
            
            # Cập nhật trạng thái
            self.update_status()
            
            # Hiển thị nút đăng xuất
            self.logout_button.setVisible(True)
        else:
            # Reset về trạng thái chưa đăng nhập
            self.name_label.setText("Chưa đăng nhập")
            self.status_label.setText("")
            self.logout_button.setVisible(False)
            
        # Cập nhật style dựa trên trạng thái
        self.update_style()
        
    def update_status(self):
        """Cập nhật hiển thị trạng thái tài khoản"""
        if not self.user_data:
            return
            
        status = self.user_data.get('status', '')
        expiry = self.user_data.get('subscription_end_date', '')
        
        if status == "trial":
            # Tính số ngày còn lại
            if expiry:
                try:
                    expiry_date = datetime.datetime.strptime(expiry, "%Y-%m-%d").date()
                    today = datetime.date.today()
                    days_left = (expiry_date - today).days
                    
                    if days_left > 0:
                        self.status_label.setText(f"Dùng thử (còn {days_left} ngày)")
                    else:
                        self.status_label.setText("Tài khoản đã hết hạn")
                        self.account_expired.emit()
                except:
                    self.status_label.setText("Dùng thử")
            else:
                self.status_label.setText("Dùng thử")
                
        elif status == "premium":
            if expiry:
                try:
                    expiry_date = datetime.datetime.strptime(expiry, "%Y-%m-%d").date()
                    today = datetime.date.today()
                    days_left = (expiry_date - today).days
                    
                    if days_left > 0:
                        self.status_label.setText(f"Premium (còn {days_left} ngày)")
                    else:
                        self.status_label.setText("Tài khoản đã hết hạn")
                        self.account_expired.emit()
                except:
                    self.status_label.setText("Premium")
            else:
                self.status_label.setText("Premium")
                
        elif status == "expired":
            self.status_label.setText("Tài khoản đã hết hạn")
            self.account_expired.emit()
            
        else:
            self.status_label.setText("Chưa kích hoạt")
            
        # Cập nhật style
        self.update_style()
        
    def update_style(self):
        """Cập nhật style dựa trên trạng thái"""
        if not self.user_data:
            self.setStyleSheet("""
                QWidget {
                    background-color: #f5f5f5;
                    border: 1px solid #ddd;
                    border-radius: 4px;
                }
            """)
            return
            
        status = self.user_data.get('status', '')
        
        if status == "premium":
            self.setStyleSheet("""
                QWidget {
                    background-color: #e8f5e9;
                    border: 1px solid #81c784;
                    border-radius: 4px;
                }
            """)
        elif status == "trial":
            self.setStyleSheet("""
                QWidget {
                    background-color: #fff3e0;
                    border: 1px solid #ffb74d;
                    border-radius: 4px;
                }
            """)
        elif status == "expired":
            self.setStyleSheet("""
                QWidget {
                    background-color: #ffebee;
                    border: 1px solid #e57373;
                    border-radius: 4px;
                }
            """)

class FormDialogBase(QDialog):
    """Lớp cơ sở cho các dialog form"""
    
    def __init__(self, parent=None, config=None):
        super().__init__(parent)
        self.config = config
        self.current_form = None
        self.last_form = None
        self.setup_ui()
        self.user_data = None  # Dữ liệu người dùng
        
    def setup_ui(self):
        """Thiết lập giao diện chung"""
        # Cài đặt cơ bản cho dialog
        self.setMinimumSize(450, 550)
        self.setWindowTitle("Đăng nhập")
        
        # Layout chính
        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)
        layout.setSpacing(0)
        
        # Widget form
        self.form_container = QStackedWidget()
        layout.addWidget(self.form_container)
        
        # Tạo các widget form
        self.login_widget = FormLoginWidget(self, self.config)
        self.register_widget = FormRegisterWidget(self, self.config)
        self.forgot_password_widget = FormForgotPasswordWidget(self, self.config)
        self.verify_widget = FormVerifyWidget(self, self.config)
        
        # Thêm các widget vào container
        self.form_container.addWidget(self.login_widget)
        self.form_container.addWidget(self.register_widget)
        self.form_container.addWidget(self.forgot_password_widget)
        self.form_container.addWidget(self.verify_widget)
        
        # Kết nối signals
        self.login_widget.switch_form.connect(self.switch_form)
        self.register_widget.switch_form.connect(self.switch_form)
        self.forgot_password_widget.switch_form.connect(self.switch_form)
        self.verify_widget.switch_form.connect(self.switch_form)
        
        self.login_widget.login_success.connect(self.on_login_success)
        self.register_widget.registration_completed.connect(self.on_registration_completed)
        self.verify_widget.verify_completed.connect(self.on_verification_completed)
        
        # Mặc định hiển thị form đăng nhập
        self.switch_form(FormState.LOGIN)
        
    def switch_form(self, form_name):
        """Chuyển đổi giữa các form"""
        self.last_form = self.current_form
        self.current_form = form_name
        
        if form_name == FormState.LOGIN:
            self.form_container.setCurrentWidget(self.login_widget)
            self.setWindowTitle("Đăng nhập")
        elif form_name == FormState.REGISTER:
            self.form_container.setCurrentWidget(self.register_widget)
            self.setWindowTitle("Đăng ký")
        elif form_name == FormState.FORGOT_PASSWORD:
            self.form_container.setCurrentWidget(self.forgot_password_widget)
            self.setWindowTitle("Quên mật khẩu")
        elif form_name == FormState.VERIFY:
            # Đảm bảo widget xác thực có dữ liệu người dùng
            if self.user_data:
                self.verify_widget.set_user_data(self.user_data)
            self.form_container.setCurrentWidget(self.verify_widget)
            self.setWindowTitle("Xác thực tài khoản")
            
    def on_login_success(self, user_data):
        """Xử lý khi đăng nhập thành công"""
        self.accept()
        
    def on_registration_completed(self, user_data):
        """Xử lý khi đăng ký thành công"""
        self.user_data = user_data
        print(f"Đã lưu user_data trong FormDialogBase: {user_data}")
        self.switch_form(FormState.VERIFY)
        
    def on_verification_completed(self, user_data):
        """Xử lý khi xác thực thành công"""
        QMessageBox.information(
            self,
            "Thành công",
            "Tài khoản đã được xác thực thành công. Vui lòng đăng nhập để tiếp tục."
        )
        self.switch_form(FormState.LOGIN) 