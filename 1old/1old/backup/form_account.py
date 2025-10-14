"""
Module form_account chứa widget trạng thái tài khoản
"""

from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                           QPushButton, QFrame, QGroupBox, QSpacerItem, QSizePolicy, QMessageBox)
from PyQt5.QtCore import Qt, pyqtSignal
from PyQt5.QtGui import QIcon, QPixmap, QCursor, QFont
import logging
import datetime
import app_style

# Thiết lập logging
logger = logging.getLogger(__name__)

class AccountStatusWidget(QWidget):
    """Widget hiển thị trạng thái tài khoản và thông tin đăng nhập"""
    
    logout_requested = pyqtSignal()  # Signal khi yêu cầu đăng xuất
    upgrade_requested = pyqtSignal()  # Signal khi yêu cầu nâng cấp
    
    def __init__(self, parent=None):
        super().__init__(parent)
        self.user_data = None
        
        # Định nghĩa các màu sắc riêng cho widget này
        self.PRIMARY_COLOR = app_style.PRIMARY_COLOR
        self.SUCCESS_COLOR = app_style.SUCCESS_COLOR
        self.ERROR_COLOR = app_style.ERROR_COLOR
        self.LIGHT_TEXT_COLOR = app_style.LIGHT_TEXT_COLOR
        self.BG_COLOR = "#FFFFFF"
        self.LIGHT_BG_COLOR = "#F8F9FA"
        
        self.setup_ui()
        
    def get_account_header_stylesheet(self):
        """Trả về stylesheet cho phần header tài khoản"""
        return f"""
            QGroupBox {{
                background-color: {self.LIGHT_BG_COLOR};
                border-radius: 8px;
                border: 1px solid #E0E0E0;
                margin-top: 10px;
            }}
            QGroupBox::title {{
                subcontrol-origin: margin;
                left: 20px;
                padding: 0 5px;
            }}
        """
    
    def get_account_info_stylesheet(self):
        """Trả về stylesheet cho phần thông tin tài khoản"""
        return f"""
            QGroupBox {{
                background-color: {self.BG_COLOR};
                border-radius: 8px;
                border: 1px solid #E0E0E0;
                margin-top: 10px;
            }}
            QGroupBox::title {{
                subcontrol-origin: margin;
                left: 20px;
                padding: 0 5px;
            }}
        """
    
    def get_upgrade_button_stylesheet(self):
        """Trả về stylesheet cho nút nâng cấp"""
        return f"""
            QPushButton {{
                background-color: {self.PRIMARY_COLOR};
                color: white;
                border: none;
                border-radius: 4px;
                padding: 8px 16px;
                font-weight: bold;
            }}
            QPushButton:hover {{
                background-color: #0056b3;
            }}
            QPushButton:pressed {{
                background-color: #003d82;
            }}
        """
    
    def get_logout_button_stylesheet(self):
        """Trả về stylesheet cho nút đăng xuất"""
        return f"""
            QPushButton {{
                background-color: {self.ERROR_COLOR};
                color: white;
                border: none;
                border-radius: 4px;
                padding: 8px 16px;
                font-weight: bold;
            }}
            QPushButton:hover {{
                background-color: #c82333;
            }}
            QPushButton:pressed {{
                background-color: #a71d2a;
            }}
        """
        
    def setup_ui(self):
        """Thiết lập giao diện widget"""
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 20, 20, 20)
        layout.setSpacing(20)
        
        # KHỐI TRÊN CÙNG - Tiêu đề tài khoản và đếm ngược
        self.account_header = QGroupBox()
        self.account_header.setStyleSheet(self.get_account_header_stylesheet())
        header_layout = QVBoxLayout(self.account_header)
        header_layout.setContentsMargins(20, 20, 20, 20)
        header_layout.setSpacing(10)
        
        # Tiêu đề tài khoản
        self.account_type_label = QLabel("Tài khoản dùng thử")
        self.account_type_label.setStyleSheet(f"""
            font-weight: bold;
            font-size: 18px;
            color: {self.PRIMARY_COLOR};
        """)
        self.account_type_label.setAlignment(Qt.AlignCenter)
        self.account_type_label.setFont(app_style.get_header_font())
        header_layout.addWidget(self.account_type_label)
        
        # Đếm ngược số ngày dùng thử
        self.countdown_label = QLabel("Còn lại: 7 ngày")
        self.countdown_label.setStyleSheet(f"""
            font-size: 16px;
            color: {self.LIGHT_TEXT_COLOR};
        """)
        self.countdown_label.setAlignment(Qt.AlignCenter)
        self.countdown_label.setFont(app_style.get_default_font())
        header_layout.addWidget(self.countdown_label)
        
        layout.addWidget(self.account_header)
        
        # KHỐI DƯỚI - Thông tin người dùng và nút tương tác
        self.account_info = QGroupBox()
        self.account_info.setStyleSheet(self.get_account_info_stylesheet())
        # Thiết lập SizePolicy để widget chiếm toàn bộ không gian có sẵn
        self.account_info.setSizePolicy(QSizePolicy.Expanding, QSizePolicy.Expanding)
        
        info_layout = QHBoxLayout(self.account_info)
        info_layout.setContentsMargins(20, 20, 20, 20)
        info_layout.setSpacing(30)
        
        # PHẦN TRÁI - Thông tin người dùng
        user_info_container = QVBoxLayout()
        user_info_container.setSpacing(15)
        
        # Họ tên
        self.name_label = QLabel("Họ tên: Chưa đăng nhập")
        self.name_label.setFont(app_style.get_default_font())
        user_info_container.addWidget(self.name_label)
        
        # Email
        self.email_label = QLabel("Email: Chưa đăng nhập")
        self.email_label.setFont(app_style.get_default_font())
        user_info_container.addWidget(self.email_label)
        
        # Số điện thoại
        self.phone_label = QLabel("Số điện thoại: Chưa đăng nhập")
        self.phone_label.setFont(app_style.get_default_font())
        user_info_container.addWidget(self.phone_label)
        
        # Thêm stretch để đẩy nội dung lên trên
        user_info_container.addStretch(1)
        
        # Thêm vào layout chính
        info_layout.addLayout(user_info_container, 2)  # Tỷ lệ 2
        
        # PHẦN PHẢI - Các nút tương tác
        button_container = QVBoxLayout()
        button_container.setSpacing(15)
        button_container.setAlignment(Qt.AlignCenter)
        
        # Nút nâng cấp lên bản Pro
        self.upgrade_button = QPushButton("Nâng cấp bản Pro")
        self.upgrade_button.setCursor(QCursor(Qt.PointingHandCursor))
        self.upgrade_button.setStyleSheet(self.get_upgrade_button_stylesheet())
        self.upgrade_button.setFont(app_style.get_button_font())
        self.upgrade_button.setFixedWidth(150)
        self.upgrade_button.setFixedHeight(36)
        self.upgrade_button.clicked.connect(self.on_upgrade_clicked)
        button_container.addWidget(self.upgrade_button)
        
        # Nút đăng xuất
        self.logout_button = QPushButton("Đăng xuất")
        self.logout_button.setCursor(QCursor(Qt.PointingHandCursor))
        self.logout_button.setStyleSheet(self.get_logout_button_stylesheet())
        self.logout_button.setFont(app_style.get_button_font())
        self.logout_button.setFixedWidth(150)
        self.logout_button.setFixedHeight(36)
        self.logout_button.clicked.connect(self.on_logout_clicked)
        button_container.addWidget(self.logout_button)
        
        # Thêm stretch để đẩy nội dung lên trên
        button_container.addStretch(1)
        
        # Thêm vào layout chính
        info_layout.addLayout(button_container, 1)  # Tỷ lệ 1
        
        layout.addWidget(self.account_info)
        
        # Thiết lập SizePolicy cho widget chính để nó mở rộng hoàn toàn
        self.setSizePolicy(QSizePolicy.Expanding, QSizePolicy.Expanding)
        
    def set_user_data(self, user_data):
        """Cập nhật dữ liệu người dùng"""
        self.user_data = user_data
        
        # Cập nhật thông tin hiển thị
        if user_data:
            # Kiểm tra loại tài khoản và cập nhật header
            account_type = user_data.get('status', 'pending')
            
            if account_type == 'premium':
                # Tài khoản Pro
                self.account_type_label.setText("Tài khoản Pro")
                self.account_type_label.setStyleSheet(f"""
                    font-weight: bold;
                    font-size: 18px;
                    color: {self.SUCCESS_COLOR};  /* Màu xanh lá đậm */
                """)
                self.countdown_label.setVisible(False)
                
                # Ẩn nút nâng cấp khi là tài khoản Pro
                self.upgrade_button.setVisible(False)
                
            elif account_type == 'trial':
                # Tài khoản dùng thử
                self.account_type_label.setText("Tài khoản dùng thử")
                self.account_type_label.setStyleSheet(f"""
                    font-weight: bold;
                    font-size: 18px;
                    color: {self.PRIMARY_COLOR};  /* Màu xanh */
                """)
                
                # Tính số ngày còn lại
                days_left = 0
                try:
                    # Lấy ngày hết hạn
                    expiry_date = user_data.get('subscription_end_date')
                    if expiry_date:
                        if isinstance(expiry_date, str):
                            expiry_date = datetime.datetime.fromisoformat(expiry_date.replace('Z', '+00:00'))
                        
                        # Tính số ngày còn lại
                        today = datetime.datetime.now()
                        delta = expiry_date - today
                        days_left = max(0, delta.days)
                except Exception as e:
                    logger.error(f"Lỗi khi tính số ngày còn lại: {e}")
                    days_left = 0
                
                # Hiển thị số ngày còn lại
                self.countdown_label.setText(f"Còn lại: {days_left} ngày")
                self.countdown_label.setVisible(True)
                
                # Hiển thị nút nâng cấp
                self.upgrade_button.setVisible(True)
                
            else:
                # Tài khoản hết hạn hoặc trạng thái khác
                self.account_type_label.setText("Tài khoản hết hạn")
                self.account_type_label.setStyleSheet(f"""
                    font-weight: bold;
                    font-size: 18px;
                    color: {self.ERROR_COLOR};  /* Màu đỏ */
                """)
                self.countdown_label.setVisible(False)
                
                # Hiển thị nút nâng cấp
                self.upgrade_button.setVisible(True)
            
            # Cập nhật thông tin người dùng
            name = user_data.get('full_name', 'Không có')
            self.name_label.setText(f"Họ tên: {name}")
            
            email = user_data.get('email', 'Không có')
            self.email_label.setText(f"Email: {email}")
            
            phone = user_data.get('phone', 'Không có')
            self.phone_label.setText(f"Số điện thoại: {phone}")
            
        else:
            # Reset thông tin
            self.account_type_label.setText("Chưa đăng nhập")
            self.countdown_label.setVisible(False)
            self.name_label.setText("Họ tên: Chưa đăng nhập")
            self.email_label.setText("Email: Chưa đăng nhập")
            self.phone_label.setText("Số điện thoại: Chưa đăng nhập")
            self.upgrade_button.setVisible(False)
            
    def clear_user_data(self):
        """Xóa dữ liệu người dùng"""
        self.user_data = None
        self.account_type_label.setText("Chưa đăng nhập")
        self.countdown_label.setVisible(False)
        self.name_label.setText("Họ tên: Chưa đăng nhập")
        self.email_label.setText("Email: Chưa đăng nhập")
        self.phone_label.setText("Số điện thoại: Chưa đăng nhập")
        self.upgrade_button.setVisible(False)
        
    def on_logout_clicked(self):
        """Xử lý khi nhấn nút đăng xuất"""
        # Hiển thị dialog xác nhận
        reply = QMessageBox.question(
            self, 
            'Xác nhận đăng xuất',
            'Bạn có chắc chắn muốn đăng xuất?',
            QMessageBox.Yes | QMessageBox.No,
            QMessageBox.No
        )
        
        if reply == QMessageBox.Yes:
            # Phát signal đăng xuất
            self.logout_requested.emit()
            
    def on_upgrade_clicked(self):
        """Xử lý khi nhấn nút nâng cấp"""
        # Phát signal nâng cấp
        self.upgrade_requested.emit() 