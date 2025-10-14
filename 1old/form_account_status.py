"""
Module form_account_status chứa widget hiển thị thông tin tài khoản và trạng thái đăng ký
"""

from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                          QPushButton, QGroupBox, QMessageBox)
from PyQt5.QtCore import Qt, pyqtSignal, QTimer
import app_style
from form_base import BaseForm
from datetime import datetime

class AccountStatusWidget(BaseForm):
    """Widget hiển thị thông tin tài khoản và trạng thái đăng ký"""
    
    logout_requested = pyqtSignal()
    upgrade_requested = pyqtSignal()
    edit_profile_requested = pyqtSignal()  # Signal mới khi người dùng muốn sửa thông tin cá nhân
    
    def __init__(self, parent=None, config=None, supabase_client=None):
        super().__init__(parent, config, supabase_client)
        self.user_data = None
        self.setup_ui()
        self.timer = None
        self.expiry_date = None
        
    def setup_ui(self):
        """Thiết lập giao diện"""
        # Đặt kích thước cố định cho widget chính 
        custom_width = app_style.get_form_min_width() + 80  # Tăng thêm 80px
        self.setFixedWidth(custom_width)
        
        # Layout chính
        layout = QVBoxLayout(self)
        layout.setContentsMargins(10, 10, 10, 20)  # Giảm margin để tăng không gian cho nội dung
        layout.setSpacing(20)
        
        # Container
        container = QGroupBox("Thông tin tài khoản")
        self.set_groupbox_style(container)
        
        # KHÔNG sử dụng set_fixed_form_size vì chúng ta muốn điều chỉnh kích thước thủ công
        # Thay vào đó, thiết lập kích thước cố định trực tiếp
        container.setFixedWidth(custom_width - 20)  # Trừ đi margin
        
        container_layout = QVBoxLayout(container)
        container_layout.setContentsMargins(20, 30, 20, 20)
        container_layout.setSpacing(20)
        
        # Thông tin người dùng
        self.user_info_layout = QVBoxLayout()
        self.user_info_layout.setSpacing(10)
        
        # Tên người dùng
        name_layout = QHBoxLayout()
        name_label = QLabel("Họ tên:")
        name_label.setFixedWidth(120)  # Tăng từ 100 lên 120px
        name_label.setStyleSheet(f"font-weight: bold; color: {app_style.TEXT_COLOR}; padding-right: 10px;")
        name_layout.addWidget(name_label)
        self.name_value = QLabel("")
        self.name_value.setAlignment(Qt.AlignLeft | Qt.AlignVCenter)
        self.name_value.setStyleSheet(f"color: {app_style.TEXT_COLOR};")
        name_layout.addWidget(self.name_value)
        self.user_info_layout.addLayout(name_layout)
        
        # Email
        email_layout = QHBoxLayout()
        email_label = QLabel("Email:")
        email_label.setFixedWidth(120)  # Tăng từ 100 lên 120px
        email_label.setStyleSheet(f"font-weight: bold; color: {app_style.TEXT_COLOR}; padding-right: 10px;")
        email_layout.addWidget(email_label)
        self.email_value = QLabel("")
        self.email_value.setAlignment(Qt.AlignLeft | Qt.AlignVCenter)
        self.email_value.setStyleSheet(f"color: {app_style.TEXT_COLOR};")
        email_layout.addWidget(self.email_value)
        self.user_info_layout.addLayout(email_layout)
        
        # Thêm spacer
        self.user_info_layout.addSpacing(10)
        
        # Thông tin đăng ký
        sub_layout = QHBoxLayout()
        sub_label = QLabel("Gói dịch vụ:")
        sub_label.setFixedWidth(120)  # Tăng từ 100 lên 120px
        sub_label.setStyleSheet(f"font-weight: bold; color: {app_style.TEXT_COLOR}; padding-right: 10px;")
        sub_layout.addWidget(sub_label)
        self.sub_value = QLabel("")
        self.sub_value.setAlignment(Qt.AlignLeft | Qt.AlignVCenter)
        self.sub_value.setStyleSheet(f"color: {app_style.TEXT_COLOR};")
        sub_layout.addWidget(self.sub_value)
        self.user_info_layout.addLayout(sub_layout)
        
        # Thời hạn
        expiry_layout = QHBoxLayout()
        expiry_label = QLabel("Thời hạn:")
        expiry_label.setFixedWidth(120)  # Tăng từ 100 lên 120px
        expiry_label.setStyleSheet(f"font-weight: bold; color: {app_style.TEXT_COLOR}; padding-right: 10px;")
        expiry_layout.addWidget(expiry_label)
        self.expiry_value = QLabel("")
        self.expiry_value.setAlignment(Qt.AlignLeft | Qt.AlignVCenter)
        self.expiry_value.setStyleSheet(f"color: {app_style.TEXT_COLOR};")
        expiry_layout.addWidget(self.expiry_value)
        self.user_info_layout.addLayout(expiry_layout)
        
        # Thêm layout thông tin người dùng vào container
        container_layout.addLayout(self.user_info_layout)
        
        # Thêm spacer
        container_layout.addStretch(1)
        
        # Nút nâng cấp lớn và ở giữa
        upgrade_layout = QHBoxLayout()
        upgrade_layout.setAlignment(Qt.AlignCenter)
        
        self.upgrade_button = QPushButton("Nâng cấp")
        self.upgrade_button.setFixedWidth(int(custom_width * 0.7))  # 70% chiều rộng form
        self.upgrade_button.setFixedHeight(app_style.BUTTON_HEIGHT + 6)  # Tăng chiều cao
        self.upgrade_button.setFont(app_style.get_button_font())
        self.upgrade_button.setStyleSheet(app_style.get_button_stylesheet())
        self.upgrade_button.clicked.connect(self.on_upgrade_clicked)
        upgrade_layout.addWidget(self.upgrade_button)
        container_layout.addLayout(upgrade_layout)
        
        # Thêm spacer nhỏ giữa các nút
        container_layout.addSpacing(10)
        
        # Các nút hover cùng hàng
        buttons_layout = QHBoxLayout()
        buttons_layout.setSpacing(0)  # Bỏ khoảng cách giữa các phần tử
        
        # Nút thay đổi thông tin (kiểu hover) - bên trái
        self.edit_profile_button = QPushButton("Thay đổi thông tin")
        self.edit_profile_button.setFlat(True)  # Tạo nút kiểu hover
        self.edit_profile_button.setCursor(Qt.PointingHandCursor)
        self.edit_profile_button.setStyleSheet(app_style.get_link_stylesheet())
        self.edit_profile_button.clicked.connect(self.on_edit_profile_clicked)
        buttons_layout.addWidget(self.edit_profile_button, 0, Qt.AlignLeft)
        
        # Spacer giữa hai nút để đẩy chúng về hai bên
        buttons_layout.addStretch(1)
        
        # Nút đăng xuất (kiểu hover) - bên phải
        self.logout_button = QPushButton("Đăng xuất")
        self.logout_button.setFlat(True)  # Tạo nút kiểu hover
        self.logout_button.setCursor(Qt.PointingHandCursor)
        self.logout_button.setStyleSheet(app_style.get_link_stylesheet())
        self.logout_button.clicked.connect(self.on_logout_clicked)
        buttons_layout.addWidget(self.logout_button, 0, Qt.AlignRight)
        
        # Thêm buttons layout vào container
        container_layout.addLayout(buttons_layout)
        
        # Thêm container vào layout chính
        layout.addWidget(container)
        
    def on_upgrade_clicked(self):
        """Xử lý khi nhấn nút nâng cấp"""
        self.upgrade_requested.emit()
        
    def on_edit_profile_clicked(self):
        """Xử lý khi nhấn nút thay đổi thông tin"""
        self.edit_profile_requested.emit()
        
    def on_logout_clicked(self):
        """Xử lý khi nhấn nút đăng xuất"""
        self.logout_requested.emit()
        
    def set_user_data(self, user_data):
        """Cập nhật thông tin người dùng"""
        self.user_data = user_data
        self.update_display()
        
    def clear_user_data(self):
        """Xóa thông tin người dùng"""
        self.user_data = None
        self.name_value.setText("")
        self.email_value.setText("")
        self.sub_value.setText("")
        self.expiry_value.setText("")
        
    def update_display(self):
        """Cập nhật hiển thị thông tin"""
        if not self.user_data:
            return
            
        # Cập nhật thông tin người dùng
        self.name_value.setText(self.user_data.get('full_name', ''))
        self.email_value.setText(self.user_data.get('email', ''))
        
        # Cập nhật thông tin đăng ký
        subscription_type = self.user_data.get('status', '')
        
        # Format subscription type
        if subscription_type == 'trial':
            sub_text = "Dùng thử"
            self.sub_value.setStyleSheet(f"color: {app_style.WARNING_COLOR}; font-weight: bold;")
        elif subscription_type == 'premium':
            sub_text = "Premium"
            self.sub_value.setStyleSheet(f"color: {app_style.SUCCESS_COLOR}; font-weight: bold;")
        else:
            sub_text = "Hết hạn"
            self.sub_value.setStyleSheet(f"color: {app_style.ERROR_COLOR}; font-weight: bold;")
            
        self.sub_value.setText(sub_text)
        
        # Format expiry date
        expiry_date_str = self.user_data.get('subscription_end_date', '')
        if expiry_date_str:
            try:
                # Parse date from ISO format
                if 'T' in expiry_date_str:
                    self.expiry_date = datetime.fromisoformat(expiry_date_str.replace('Z', '+00:00'))
                else:
                    self.expiry_date = datetime.fromisoformat(expiry_date_str)
                
                # Tạo timer cập nhật thời gian đếm ngược mỗi giây
                if self.timer is None:
                    self.timer = QTimer(self)
                    self.timer.timeout.connect(self.update_countdown)
                    self.timer.start(1000)  # Cập nhật mỗi giây
                
                # Cập nhật hiển thị ban đầu
                self.update_countdown()
                
            except Exception as e:
                print(f"Lỗi khi parse date: {str(e)}")
                expiry_text = expiry_date_str
                self.expiry_value.setStyleSheet(f"color: {app_style.TEXT_COLOR};")
                self.expiry_value.setText(expiry_text)
        else:
            expiry_text = "Không có thông tin"
            self.expiry_value.setStyleSheet(f"color: {app_style.TEXT_COLOR};")
            self.expiry_value.setText(expiry_text)
            
        # Hiển thị/ẩn nút nâng cấp dựa trên loại subscription
        self.upgrade_button.setVisible(subscription_type != 'premium') 
        
    def update_countdown(self):
        """Cập nhật đếm ngược thời gian theo thời gian thực"""
        if not self.expiry_date:
            return
            
        now = datetime.now()
        if self.expiry_date > now:
            # Tính toán thời gian còn lại
            time_delta = self.expiry_date - now
            # Tính ngày, giờ, phút, giây
            days = time_delta.days
            seconds = time_delta.seconds
            hours = seconds // 3600
            minutes = (seconds % 3600) // 60
            seconds = seconds % 60
            
            # Xây dựng chuỗi hiển thị với quy tắc ẩn từ trái sang phải
            countdown_parts = []
            
            # Ngày được hiển thị nếu > 0
            if days > 0:
                countdown_parts.append(f"{days} ngày")
                countdown_parts.append(f"{hours} giờ")
                countdown_parts.append(f"{minutes} phút")
                countdown_parts.append(f"{seconds} giây")
            # Nếu ngày = 0, giờ được hiển thị nếu > 0
            elif hours > 0:
                countdown_parts.append(f"{hours} giờ")
                countdown_parts.append(f"{minutes} phút")
                countdown_parts.append(f"{seconds} giây")
            # Nếu ngày = 0 và giờ = 0, phút được hiển thị nếu > 0
            elif minutes > 0:
                countdown_parts.append(f"{minutes} phút")
                countdown_parts.append(f"{seconds} giây")
            # Nếu tất cả đều = 0, chỉ hiển thị giây
            else:
                countdown_parts.append(f"{seconds} giây")
                
            # Nối các phần lại với nhau
            countdown_text = " ".join(countdown_parts)
            
            self.expiry_value.setStyleSheet(f"color: {app_style.SUCCESS_COLOR};")
            
            # Nếu sắp hết hạn (còn dưới 7 ngày), đổi màu thành màu cảnh báo
            if days <= 7:
                self.expiry_value.setStyleSheet(f"color: {app_style.WARNING_COLOR}; font-weight: bold;")
        else:
            countdown_text = "Đã hết hạn"
            self.expiry_value.setStyleSheet(f"color: {app_style.ERROR_COLOR}; font-weight: bold;")
            
        self.expiry_value.setText(countdown_text) 