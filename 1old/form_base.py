"""
Module form_base chứa các lớp và enum cơ sở cho các form
"""

from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                           QStackedWidget, QGroupBox, QLineEdit, QPushButton)
from PyQt5.QtCore import Qt, pyqtSignal
from supabase_client import SupabaseClient
from PyQt5.QtGui import QFont, QCursor
import app_style

class FormState:
    """Enum cho các trạng thái form"""
    LOGIN = "login"
    REGISTER = "register"
    FORGOT_PASSWORD = "forgot_password"
    VERIFY = "verify"
    RESET_PASSWORD = "reset_password"

class FormContainer(QWidget):
    """Container chứa các form xác thực"""
    
    form_switched = pyqtSignal(str)  # Signal khi chuyển form, nhận tham số là chuỗi
    
    def __init__(self, parent=None, config=None):
        super().__init__(parent)
        self.parent = parent
        self.config = config if config else (parent.config if hasattr(parent, 'config') else None)
        
        # Thiết lập giao diện cơ bản
        self.setup_ui()
        
        # Khởi tạo biến trạng thái
        self.current_state = FormState.LOGIN
        
        # Kết nối signals
        # Đã chuyển vào _connect_signals trong lớp con
        
    def setup_ui(self):
        """Thiết lập giao diện"""
        # Layout chính
        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)  # Loại bỏ margins để các form ở đúng vị trí
        
        # Stack widget để chứa các form
        self.stack = QStackedWidget(self)
        layout.addWidget(self.stack)
        
        # Đặt kích thước cố định cho container, sử dụng giá trị từ app_style
        self.setFixedWidth(app_style.FORM_MIN_WIDTH + 80)  # Thêm padding cho container
        self.setMaximumHeight(app_style.FORM_MIN_HEIGHT + 200)  # Giảm từ 250 xuống 200
    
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
        elif target_state == FormState.RESET_PASSWORD:
            target_widget = self.reset_password_widget
            
        if target_widget:
            # Reset các trạng thái luồng xác thực nếu chuyển đến form không phải VERIFY
            if target_state != FormState.VERIFY and hasattr(self, 'verify_widget'):
                # Reset các trạng thái flow
                if hasattr(self.verify_widget, 'reset_password_flow'):
                    self.verify_widget.reset_password_flow = False
                if hasattr(self.verify_widget, 'register_flow'):
                    self.verify_widget.register_flow = False
            
            # Nếu chuyển sang form xác thực từ form đăng ký, truyền user_data
            if target_state == FormState.VERIFY and self.current_state == FormState.REGISTER:
                # Lấy user_data từ form đăng ký
                if hasattr(self.register_widget, 'last_registered_user'):
                    self.verify_widget.set_user_data(self.register_widget.last_registered_user)
                    # Đánh dấu đây là luồng đăng ký
                    self.verify_widget.register_flow = True
                    print(f"Đã truyền user_data sang form xác thực: {self.register_widget.last_registered_user}")
                    print("Đánh dấu đây là luồng xác thực từ đăng ký")
            
            # Nếu chuyển sang form xác thực từ form quên mật khẩu, truyền user_data
            elif target_state == FormState.VERIFY and self.current_state == FormState.FORGOT_PASSWORD:
                # Lấy user_data từ form quên mật khẩu
                if hasattr(self.forgot_password_widget, 'reset_user_data'):
                    self.verify_widget.set_user_data(self.forgot_password_widget.reset_user_data)
                    # Đánh dấu rằng đây là luồng đặt lại mật khẩu
                    self.verify_widget.reset_password_flow = True
                    print("Đã chuyển sang luồng xác thực OTP cho đặt lại mật khẩu")
                
            self.stack.setCurrentWidget(target_widget)
            self.current_state = target_state
            
        # Emit signal với giá trị chuỗi
        self.form_switched.emit(target_state)  # target_state đã là chuỗi từ FormState
        
    def on_registration_completed(self, user_data):
        """Xử lý khi đăng ký thành công"""
        print(f"Đăng ký thành công: {user_data}")
        
        # Kiểm tra dữ liệu người dùng
        if not user_data:
            print("Không nhận được dữ liệu người dùng sau khi đăng ký")
            return
            
        # Kiểm tra xem có ID người dùng không
        if not user_data.get('id'):
            print("Không có ID người dùng, không thể xác thực")
            return
            
        # Kiểm tra xem có activation_token không
        if 'activation_token' not in user_data or not user_data['activation_token']:
            print("Không có activation_token, lấy lại từ database")
            
            # Lấy thông tin đầy đủ từ database
            fetched_user = self.register_widget.supabase._get_user_by_id(user_data['id'])
            if fetched_user and 'activation_token' in fetched_user:
                user_data['activation_token'] = fetched_user['activation_token']
                print(f"Đã lấy activation_token từ database: {fetched_user['activation_token'][:8]}...")
            else:
                print("Không thể lấy activation_token từ database")
            
        # Đặt dữ liệu cho form xác thực
        self.verify_widget.set_user_data(user_data)
        
        # Đánh dấu đây là luồng đăng ký
        self.verify_widget.register_flow = True
        print("Đánh dấu đây là luồng xác thực từ đăng ký")
        
        # Chuyển sang form xác thực
        self.switch_form(FormState.VERIFY)
    
    def on_login_success(self, user_data):
        """Xử lý khi đăng nhập thành công"""
        # Kiểm tra xem có cần xác thực thiết bị không
        if user_data and user_data.get('device_verification_required', False):
            # Hiển thị form xác thực với dữ liệu người dùng
            self.verify_widget.set_user_data(user_data)
            # Chuyển sang form xác thực thiết bị
            self.switch_form(FormState.VERIFY)
    
    def on_status_message(self, message):
        """Xử lý signal status_message từ các form con"""
        # Chuyển tiếp thông báo đến main window nếu có thể
        parent = self.parent()
        if parent and hasattr(parent, 'show_status_message'):
            parent.show_status_message(message)
        else:
            # Nếu không thể chuyển tiếp, hiển thị bằng cách khác
            print(f"Status message: {message}")
    
    def on_verification_completed(self, user_data):
        """Xử lý khi xác thực thành công (tài khoản hoặc thiết bị)"""
        print(f"Xác thực thành công: {user_data.get('email', '')}")
        
        # Kiểm tra xem đây có phải là luồng đặt lại mật khẩu không
        if hasattr(self.verify_widget, 'reset_password_flow') and self.verify_widget.reset_password_flow:
            # Đặt dữ liệu cho form đặt lại mật khẩu
            self.reset_password_widget.set_user_data(user_data)
            # Chuyển sang form đặt lại mật khẩu
            self.switch_form(FormState.RESET_PASSWORD)
            # Reset lại trạng thái
            self.verify_widget.reset_password_flow = False
            return
        
        # Reset register_flow về false nếu đang là true
        if hasattr(self.verify_widget, 'register_flow') and self.verify_widget.register_flow:
            self.verify_widget.register_flow = False
            print("Đã reset register_flow về false sau khi xác thực thành công")
        
        # Phát lại signal login_success nếu có thông tin người dùng
        if user_data:
            # Thông báo đến ứng dụng rằng đăng nhập/đăng ký đã thành công
            self.login_widget.login_success.emit(user_data)
    
    def on_verify_otp_for_reset(self, user_data):
        """Xử lý khi cần xác thực OTP cho đặt lại mật khẩu"""
        print(f"Xử lý yêu cầu xác thực OTP cho đặt lại mật khẩu: {user_data.get('email', '')}")
        
        # Kiểm tra dữ liệu
        if not user_data:
            print("Không có dữ liệu người dùng")
            return
            
        if 'otp_code' not in user_data:
            print("Không có mã OTP trong dữ liệu người dùng")
            return
            
        # Đặt dữ liệu cho form xác thực
        print("Đặt dữ liệu người dùng cho form xác thực")
        self.verify_widget.set_user_data(user_data)
        
        # Đánh dấu đây là luồng đặt lại mật khẩu
        print("Đánh dấu đây là luồng đặt lại mật khẩu")
        self.verify_widget.reset_password_flow = True
        
        # Chuyển sang form xác thực
        print("Chuyển sang form xác thực OTP")
        self.switch_form(FormState.VERIFY)
    
    def on_reset_completed(self, user_data):
        """Xử lý khi đặt lại mật khẩu thành công"""
        print(f"Đặt lại mật khẩu thành công: {user_data.get('email', '')}")
        
        # Phát lại signal login_success nếu có thông tin người dùng
        if user_data:
            # Thông báo đến ứng dụng rằng đăng nhập đã thành công
            self.login_widget.login_success.emit(user_data)

class BaseForm(QWidget):
    """Lớp cơ sở cho các widget form"""

    def __init__(self, parent=None, config=None, supabase_client=None):
        super().__init__(parent)
        self.config = config if config else (parent.config if hasattr(parent, 'config') else None)
        self.supabase = supabase_client if supabase_client else SupabaseClient(self.config)
        
    def setup_ui(self):
        """Thiết lập giao diện - Phương thức sẽ được override bởi lớp con"""
        pass

    def set_groupbox_style(self, groupbox, title=None):
        """Thiết lập style chung cho QGroupBox"""
        if title:
            groupbox.setTitle(title)
            
        # Thiết lập font tiêu đề từ app_style
        groupbox.setFont(app_style.get_title_font())
            
        # Áp dụng style từ app_style
        groupbox.setStyleSheet(app_style.get_form_stylesheet())
        return groupbox
        
    def set_form_container_size(self, form_container):
        """Thiết lập kích thước cho form container theo app_style"""
        # Lấy kích thước từ app_style
        form_container.setMinimumWidth(app_style.get_form_min_width())
        form_container.setMinimumHeight(app_style.get_form_min_height())
        
        # Trả về form_container để có thể sử dụng trong chuỗi lệnh
        return form_container
        
    def set_fixed_form_size(self, form_container):
        """Thiết lập kích thước cố định cho form container"""
        form_container.setMinimumWidth(app_style.get_form_min_width())
        form_container.setMinimumHeight(app_style.get_form_min_height())
        
    def setup_standard_input(self, input_field, placeholder_text):
        """
        Thiết lập style và kích thước chuẩn cho các ô input
        
        Args:
            input_field (QLineEdit): Ô input cần thiết lập
            placeholder_text (str): Text hiển thị khi ô input trống
        """
        input_field.setPlaceholderText(placeholder_text)
        input_field.setFixedWidth(app_style.get_input_width())
        input_field.setFixedHeight(app_style.get_input_height())
        input_field.setStyleSheet(app_style.get_input_stylesheet())
        return input_field
    
    def create_standard_input_container(self, input_field, placeholder_text):
        """
        Tạo container chuẩn cho ô input với căn giữa
        
        Args:
            input_field (QLineEdit): Ô input cần đặt vào container
            placeholder_text (str): Text hiển thị khi ô input trống
            
        Returns:
            tuple: (container_layout, input_field)
        """
        container = QHBoxLayout()
        container.addStretch(1)
        
        self.setup_standard_input(input_field, placeholder_text)
        container.addWidget(input_field)
        
        container.addStretch(1)
        return container
    
    def create_standard_password_input(self, show_password_button=True):
        """
        Tạo ô nhập mật khẩu chuẩn
        
        Args:
            show_password_button (bool): Có tạo nút hiển thị mật khẩu không
            
        Returns:
            tuple: (container_layout, password_input, show_password_button)
        """
        password_input = QLineEdit()
        password_input.setEchoMode(QLineEdit.Password)
        
        container = self.create_standard_input_container(password_input, "Mật khẩu")
        
        # Nút hiển thị mật khẩu nếu cần
        show_button = None
        if show_password_button:
            # Thêm container cho nút hiển thị mật khẩu
            button_container = QHBoxLayout()
            button_container.addStretch(1)
            
            # Widget chứa nút với kích thước cố định
            button_widget = QWidget()
            button_widget.setFixedWidth(app_style.get_input_width())
            button_layout = QHBoxLayout(button_widget)
            button_layout.setContentsMargins(0, 0, 0, 0)
            button_layout.addStretch()
            
            # Tạo nút hiển thị mật khẩu
            show_button = QPushButton("Hiển thị mật khẩu")
            show_button.setFlat(True)
            show_button.setCursor(QCursor(Qt.PointingHandCursor))
            show_button.setStyleSheet(app_style.get_link_stylesheet())
            show_button.setFont(app_style.get_default_font())
            show_button.setFixedHeight(30)
            
            button_layout.addWidget(show_button, 0, Qt.AlignRight)
            button_container.addWidget(button_widget)
            button_container.addStretch(1)
            
        return container, password_input, show_button

    def create_error_dialog(self, parent, title, message, button_text="OK"):
        """Tạo dialog thông báo lỗi đồng nhất cho tất cả các form
        
        Args:
            parent: Widget cha của dialog
            title: Tiêu đề dialog
            message: Nội dung thông báo
            button_text: Văn bản trên nút (mặc định là "OK")
            
        Returns:
            Đối tượng QDialog đã được thiết lập
        """
        from PyQt5.QtWidgets import QDialog, QVBoxLayout, QLabel, QStyle, QPushButton, QHBoxLayout
        from PyQt5.QtCore import Qt
        from PyQt5.QtGui import QKeyEvent

        # Tạo lớp custom dialog với việc xử lý phím Enter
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
                self.setModal(True)
                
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
                # Ghi đè phương thức để xử lý phím Enter
                if event.key() in (Qt.Key_Return, Qt.Key_Enter):
                    # Chỉ chấp nhận phím Enter khi nút OK được kích hoạt
                    if self.action_button.isEnabled():
                        event.accept()  # Đánh dấu sự kiện đã được xử lý
                        self.accept()
                        return
                super().keyPressEvent(event)
        
        # Tạo dialog
        dialog = CustomErrorDialog(parent, title, message, button_text)
        return dialog

    def execute_dialog(self, dialog, disable_inputs=None):
        """
        Thực thi dialog và đảm bảo xử lý đúng cách các sự kiện
        
        Args:
            dialog: Dialog cần thực thi
            disable_inputs: Danh sách các input cần tạm vô hiệu hóa khi dialog hiển thị
            
        Returns:
            Kết quả trả về từ dialog
        """
        from PyQt5.QtCore import QTimer
        
        # Vô hiệu hóa tạm thời các input nếu có
        if disable_inputs:
            for input_field in disable_inputs:
                input_field.setEnabled(False)
        
        # Đặt lại focus cho nút OK sau một khoảng thời gian
        QTimer.singleShot(100, lambda: dialog.action_button.setFocus())
        
        # Thực thi dialog
        result = dialog.exec_()
        
        # Kích hoạt lại các input đã vô hiệu hóa
        if disable_inputs:
            for input_field in disable_inputs:
                input_field.setEnabled(True)
        
        return result 