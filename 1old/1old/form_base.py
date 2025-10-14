"""
Module form_base chứa các lớp và enum cơ sở cho các form
"""

from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                           QStackedWidget, QGroupBox)
from PyQt5.QtCore import Qt, pyqtSignal
from supabase_client import SupabaseClient
from PyQt5.QtGui import QFont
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
        self.config = config
        self.supabase = SupabaseClient(self.config) if self.config else None
        self.current_state = FormState.LOGIN
        self.registering_user = None  # Lưu thông tin người dùng đang đăng ký
        self.setup_ui()
        
        # Đặt kích thước cố định cho container, sử dụng giá trị từ app_style
        self.setFixedWidth(app_style.FORM_MIN_WIDTH + 80)  # Thêm padding cho container
        self.setMaximumHeight(app_style.FORM_MIN_HEIGHT + 200)  # Giảm từ 250 xuống 200
    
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
            QWidget {
                background-color: white;
            }
            QGroupBox {
                border: 1px solid #ddd;
                border-radius: 8px;
                margin-top: 15px;
            }
            QGroupBox::title {
                subcontrol-origin: border;
                subcontrol-position: top center;
                padding: 0 10px;
                background-color: white;
                top: -0.5em;
                position: relative;
            }
            QLineEdit {
                padding: 8px;
                border: 1px solid #ddd;
                border-radius: 4px;
                min-height: 20px;
            }
            QPushButton:not([flat="true"]) {
                background-color: #4361ee;
                color: white;
                border: none;
                border-radius: 4px;
                padding: 8px;
                min-height: 36px;
                font-weight: bold;
            }
            QPushButton:not([flat="true"]):hover {
                background-color: #3a56e4;
            }
            QPushButton:not([flat="true"]):pressed {
                background-color: #1e40af;
            }
            QLabel {
                color: #333;
            }
            QCheckBox {
                spacing: 5px;
            }
            QCheckBox::indicator {
                width: 18px;
                height: 18px;
            }
        """)
    
    def switch_form(self, target_state):
        """Chuyển đổi giữa các form - Phương thức sẽ được override bởi lớp con"""
        self.form_switched.emit(target_state)
        
    def on_registration_completed(self, user_data):
        """Xử lý khi đăng ký thành công - Phương thức sẽ được override bởi lớp con"""
        pass

class BaseForm(QWidget):
    """Lớp cơ sở cho các widget form"""

    def __init__(self, parent=None, config=None):
        super().__init__(parent)
        self.config = config if config else (parent.config if hasattr(parent, 'config') else None)
        self.supabase = SupabaseClient(self.config)
        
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
        form_container.setFixedWidth(app_style.FORM_MIN_WIDTH + 60)  # Thêm margin để có thêm không gian cho nội dung
        form_container.setFixedHeight(app_style.FORM_MIN_HEIGHT + 60)  # Thêm nhiều margin hơn để đảm bảo đủ chiều cao
        return form_container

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