"""
Module form_edit_profile chứa form chỉnh sửa thông tin tài khoản người dùng
"""

from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                          QLineEdit, QPushButton, QMessageBox, QGroupBox,
                          QCheckBox, QApplication, QDialog, QStyle, QGridLayout)
from PyQt5.QtCore import Qt, pyqtSignal

import re
import logging
import hashlib
import app_style
from datetime import datetime

from form_base import BaseForm
from loading_overlay import LoadingOverlay

# Thiết lập logging
logger = logging.getLogger(__name__)

class FormEditProfileWidget(BaseForm):
    """Widget form chỉnh sửa thông tin người dùng"""
    
    profile_updated = pyqtSignal(dict)  # Signal báo khi cập nhật hồ sơ thành công
    update_failed = pyqtSignal(str)  # Signal báo khi cập nhật hồ sơ thất bại
    show_otp_verification = pyqtSignal(dict)  # Signal yêu cầu hiển thị form xác thực OTP
    switch_to_account = pyqtSignal()  # Signal yêu cầu chuyển về màn hình tài khoản
    status_message = pyqtSignal(str, str)  # Signal gửi thông báo trạng thái (message, type)
    
    def __init__(self, parent=None, config=None, supabase_client=None):
        super().__init__(parent, config, supabase_client)
        self.update_data = None
        self.user_data = None
        self.is_verifying = False  # Thêm biến theo dõi trạng thái xác thực
        self.setup_ui()
        
        # Khởi tạo loading overlay
        self.loading_overlay = LoadingOverlay(self)
        
    def setup_ui(self):
        """Thiết lập giao diện form chỉnh sửa thông tin"""
        # Layout chính
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 10, 20, 20)
        layout.setSpacing(20)
        
        # Form container
        form_container = QGroupBox()
        self.set_groupbox_style(form_container, "Cập nhật thông tin")
        
        # Thiết lập kích thước cố định
        custom_width = app_style.get_form_min_width() + 80  # Tăng thêm 80px
        form_container.setFixedWidth(custom_width)
        
        group_layout = QVBoxLayout(form_container)
        group_layout.setContentsMargins(20, 30, 20, 20)
        group_layout.setSpacing(20)
        
        # Form fields container
        form_layout = QVBoxLayout()
        form_layout.setSpacing(15)
        form_layout.setAlignment(Qt.AlignCenter)
        
        # Họ tên input
        name_container = QHBoxLayout()
        name_container.addStretch(1)
        self.name_input = QLineEdit()
        self.name_input.setPlaceholderText("Họ và tên")
        self.name_input.setFixedWidth(app_style.get_input_width())
        self.name_input.setFixedHeight(app_style.get_input_height())
        self.name_input.setStyleSheet(app_style.get_input_stylesheet())
        name_container.addWidget(self.name_input)
        name_container.addStretch(1)
        form_layout.addLayout(name_container)
        
        # Số điện thoại input
        phone_container = QHBoxLayout()
        phone_container.addStretch(1)
        self.phone_input = QLineEdit()
        self.phone_input.setPlaceholderText("Số điện thoại")
        self.phone_input.setFixedWidth(app_style.get_input_width())
        self.phone_input.setFixedHeight(app_style.get_input_height())
        self.phone_input.setStyleSheet(app_style.get_input_stylesheet())
        phone_container.addWidget(self.phone_input)
        phone_container.addStretch(1)
        form_layout.addLayout(phone_container)
        
        # Email input
        email_container = QHBoxLayout()
        email_container.addStretch(1)
        self.email_input = QLineEdit()
        self.email_input.setPlaceholderText("Email")
        self.email_input.setFixedWidth(app_style.get_input_width())
        self.email_input.setFixedHeight(app_style.get_input_height())
        self.email_input.setStyleSheet(app_style.get_input_stylesheet())
        email_container.addWidget(self.email_input)
        email_container.addStretch(1)
        form_layout.addLayout(email_container)
        
        # Thêm layout form vào group_layout
        group_layout.addLayout(form_layout)
        
        # Nút cập nhật (to và ở giữa)
        update_button_container = QHBoxLayout()
        update_button_container.setAlignment(Qt.AlignCenter)
        self.update_button = QPushButton("Cập nhật")
        self.update_button.setFixedWidth(app_style.get_button_width())
        self.update_button.setFixedHeight(app_style.get_button_height())
        self.update_button.setStyleSheet(app_style.get_button_stylesheet())
        self.update_button.setFont(app_style.get_button_font())
        self.update_button.clicked.connect(self.on_update_clicked)
        update_button_container.addWidget(self.update_button)
        group_layout.addLayout(update_button_container)
        
        # Container cho hai nút hover (Quay lại và Thay đổi mật khẩu)
        hover_buttons_container = QHBoxLayout()
        
        # Nút quay lại (kiểu hover) - căn trái
        self.back_button = QPushButton("Quay lại")
        self.back_button.setFlat(True)
        self.back_button.setCursor(Qt.PointingHandCursor)
        self.back_button.setStyleSheet(app_style.get_link_stylesheet())
        self.back_button.clicked.connect(self.on_back_clicked)
        hover_buttons_container.addWidget(self.back_button, 0, Qt.AlignLeft)
        
        # Thêm space giữa hai nút
        hover_buttons_container.addStretch(1)
        
        # Nút thay đổi mật khẩu (kiểu hover) - căn phải
        self.change_password_button = QPushButton("Thay đổi mật khẩu")
        self.change_password_button.setFlat(True)
        self.change_password_button.setCursor(Qt.PointingHandCursor)
        self.change_password_button.setStyleSheet(app_style.get_link_stylesheet())
        self.change_password_button.clicked.connect(self.on_change_password_clicked)
        hover_buttons_container.addWidget(self.change_password_button, 0, Qt.AlignRight)
        
        group_layout.addLayout(hover_buttons_container)
        
        # Thêm stretch để đẩy nội dung lên trên
        group_layout.addStretch(1)
        
        # Thêm form vào layout chính
        layout.addWidget(form_container)
        
        # Kết nối Enter key với nút cập nhật
        self.name_input.returnPressed.connect(self.update_button.click)
        self.phone_input.returnPressed.connect(self.update_button.click)
        self.email_input.returnPressed.connect(self.update_button.click)
        
    def set_user_data(self, user_data):
        """Cập nhật thông tin người dùng hiện tại"""
        self.user_data = user_data
        self.update_display()
        
        # Vô hiệu hóa nút cập nhật ban đầu vì chưa có thay đổi
        self.update_button.setEnabled(False)
        
        # Kết nối sự kiện thay đổi text để kiểm tra và kích hoạt nút
        self.name_input.textChanged.connect(self.check_for_changes)
        self.phone_input.textChanged.connect(self.check_for_changes)
        self.email_input.textChanged.connect(self.check_for_changes)
        
    def update_display(self):
        """Cập nhật hiển thị thông tin"""
        if not self.user_data:
            return
            
        # Điền thông tin vào form
        self.name_input.setText(self.user_data.get('full_name', ''))
        self.phone_input.setText(self.user_data.get('phone', ''))
        self.email_input.setText(self.user_data.get('email', ''))
        
    def validate_form(self):
        """Kiểm tra dữ liệu đầu vào form"""
        name = self.name_input.text().strip()
        email = self.email_input.text().strip()
        phone = self.phone_input.text().strip()
        
        # Kiểm tra họ tên
        if not name:
            self.show_error_dialog("Vui lòng nhập họ tên!", "Họ tên không được để trống")
            self.name_input.setFocus()
            return False
        if len(name) < 5:
            self.show_error_dialog("Tên không hợp lệ", "Họ và tên phải có ít nhất 5 ký tự!")
            self.name_input.setFocus()
            return False
            
        # Kiểm tra email 
        if not re.match(r"[^@]+@[^@]+\.[^@]+", email):
            self.show_error_dialog("Email không hợp lệ", "Email không đúng định dạng!")
            self.email_input.setFocus()
            return False
            
        # Kiểm tra nhà cung cấp email phải là các nhà cung cấp lớn
        major_providers = [
            "gmail.com", "yahoo.com", "yahoo.com.vn", "hotmail.com", 
            "outlook.com", "icloud.com", "aol.com", "msn.com", 
            "live.com", "me.com", "mac.com", "mail.com"
        ]
        
        domain = email.split('@')[-1].lower()
        if domain not in major_providers:
            self.show_error_dialog("Email không hợp lệ", "Email phải thuộc các nhà cung cấp lớn như Gmail, Yahoo, Outlook, Hotmail...")
            self.email_input.setFocus()
            return False
            
        if len(email) > 50:
            self.show_error_dialog("Email không hợp lệ", "Email không được vượt quá 50 ký tự!")
            self.email_input.setFocus()
            return False
            
        # Kiểm tra số điện thoại
        if not phone:
            self.show_error_dialog("Vui lòng nhập số điện thoại!", "Số điện thoại không được để trống")
            self.phone_input.setFocus()
            return False
        if not re.match(r"^0\d{9}$", phone):
            self.show_error_dialog("Số điện thoại không hợp lệ", "Số điện thoại phải có 10 chữ số, bắt đầu bằng số 0!")
            self.phone_input.setFocus()
            return False
            
        return True
        
    def on_update_clicked(self):
        """Xử lý sự kiện khi người dùng nhấn nút cập nhật"""
        logger.info("Đang xử lý cập nhật thông tin")
        
        # Validate form
        if not self.validate_form():
            return
            
        # Xác thực mật khẩu trước khi cập nhật
        self.verify_password_for_update()
        
    def update_profile(self, update_data):
        """
        Cập nhật thông tin người dùng
        
        Args:
            update_data (dict): Dữ liệu cập nhật
        """
        logger.info("Đang cập nhật thông tin người dùng")
        self.loading_overlay.show_loading("Đang cập nhật thông tin...")
        
        try:
            # Chuẩn bị dữ liệu cập nhật
            user_id = update_data['user_id']
            profile_data = {}
            
            # Thêm các thông tin cập nhật nếu có
            if update_data.get('full_name'):
                profile_data['full_name'] = update_data['full_name']
                
            if update_data.get('phone'):
                profile_data['phone'] = update_data['phone']
                
            if update_data.get('email'):
                profile_data['email'] = update_data['email']
                
            if update_data.get('password'):
                profile_data['password'] = update_data['password']
            
            # Gọi API cập nhật thông tin người dùng
            result = self.supabase.update_profile(user_id, profile_data)
            
            if result:
                logger.info("Cập nhật thông tin người dùng thành công")
                self.loading_overlay.hide_loading()
                # Phát signal thông báo đã cập nhật thông tin
                self.profile_updated.emit(result)
            else:
                logger.error("Cập nhật thông tin người dùng thất bại")
                self.loading_overlay.hide_loading()
                self.show_error_dialog("Cập nhật thất bại", "Cập nhật thông tin thất bại. Vui lòng thử lại!")
        except Exception as e:
            logger.exception(f"Lỗi khi cập nhật thông tin người dùng: {str(e)}")
            self.loading_overlay.hide_loading()
            self.show_error_dialog("Lỗi", f"Đã xảy ra lỗi khi cập nhật thông tin: {str(e)}")
    
    def on_back_clicked(self):
        """Xử lý sự kiện khi người dùng nhấn nút quay lại"""
        logger.info("Quay lại trang thông tin tài khoản")
        self.switch_to_account.emit()
        
    def show_error_dialog(self, title, message):
        """Hiển thị dialog lỗi"""
        dialog = self.create_error_dialog(self, title, message)
        dialog.exec_()
        
    def show_message_dialog(self, title, message):
        """Hiển thị dialog thông báo"""
        dialog = self.create_error_dialog(self, title, message, "OK")
        dialog.exec_()

    def on_change_password_clicked(self):
        """Xử lý sự kiện khi người dùng nhấn nút thay đổi mật khẩu"""
        logger.info("Hiển thị form thay đổi mật khẩu")
        self.show_password_change_dialog()
        
    def show_password_change_dialog(self):
        """Hiển thị dialog thay đổi mật khẩu"""
        # Kiểm tra trạng thái xác thực
        if self.is_verifying:
            logger.warning("Đang trong quá trình xác thực, bỏ qua yêu cầu mới")
            return
            
        # Tạo dialog
        dialog = self.create_error_dialog(self, "Thay đổi mật khẩu", "Vui lòng nhập thông tin để thay đổi mật khẩu")
        
        # Lấy nút OK từ dialog
        ok_button = dialog.action_button
        # Vô hiệu hóa nút OK ban đầu
        ok_button.setEnabled(False)
        
        # Lấy layout chính
        main_layout = dialog.layout()
        
        # Tạo layout cho các ô nhập liệu
        inputs_layout = QVBoxLayout()
        inputs_layout.setSpacing(10)
        
        # Mật khẩu cũ
        old_password_container = QHBoxLayout()
        old_password_container.addStretch(1)
        old_password_input = QLineEdit(dialog)
        old_password_input.setPlaceholderText("Mật khẩu hiện tại")
        old_password_input.setEchoMode(QLineEdit.Password)  # Ẩn hiển thị mật khẩu
        old_password_input.setFixedWidth(app_style.get_input_width())
        old_password_input.setFixedHeight(app_style.get_input_height())
        old_password_input.setStyleSheet(app_style.get_input_stylesheet())
        old_password_container.addWidget(old_password_input)
        old_password_container.addStretch(1)
        inputs_layout.addLayout(old_password_container)
        
        # Mật khẩu mới
        new_password_container = QHBoxLayout()
        new_password_container.addStretch(1)
        new_password_input = QLineEdit(dialog)
        new_password_input.setPlaceholderText("Mật khẩu mới")
        new_password_input.setEchoMode(QLineEdit.Password)  # Ẩn hiển thị mật khẩu
        new_password_input.setFixedWidth(app_style.get_input_width())
        new_password_input.setFixedHeight(app_style.get_input_height())
        new_password_input.setStyleSheet(app_style.get_input_stylesheet())
        new_password_container.addWidget(new_password_input)
        new_password_container.addStretch(1)
        inputs_layout.addLayout(new_password_container)
        
        # Hàm để kiểm tra và kích hoạt nút OK
        def validate_inputs():
            old_pwd = old_password_input.text().strip()
            new_pwd = new_password_input.text().strip()
            # Kích hoạt nút OK chỉ khi cả hai ô đều có dữ liệu và khác nhau
            ok_button.setEnabled(len(old_pwd) > 0 and len(new_pwd) >= 4 and old_pwd != new_pwd)
        
        # Kết nối sự kiện textChanged của cả hai input
        old_password_input.textChanged.connect(validate_inputs)
        new_password_input.textChanged.connect(validate_inputs)
        
        # Chèn layout nhập liệu vào layout chính
        main_layout.insertLayout(main_layout.count() - 1, inputs_layout)
        
        # Đặt focus vào ô mật khẩu cũ
        old_password_input.setFocus()
        
        # Lưu lại phương thức accept gốc
        original_accept = dialog.accept
        original_reject = dialog.reject
        
        # Ghi đè phương thức accept
        def on_accept():
            old_password = old_password_input.text().strip()
            new_password = new_password_input.text().strip()
            
            # Đánh dấu đang trong quá trình xác thực
            self.is_verifying = True    
            
            # Hiển thị loading
            self.loading_overlay.show_loading("Đang xác thực mật khẩu...")
            
            # Đóng dialog bằng phương thức gốc
            original_accept()
            
            # Gọi API xác thực mật khẩu và cập nhật
            try:
                # Verify mật khẩu cũ
                verify_result = self.supabase.user.verify_password(self.user_data['id'], old_password)
                
                if not verify_result:
                    self.loading_overlay.hide_loading()
                    self.is_verifying = False  # Reset trạng thái trước khi hiện dialog lỗi
                    
                    # Tạo và hiển thị dialog lỗi
                    error_dialog = self.create_error_dialog(self, "Lỗi xác thực", "Mật khẩu hiện tại không chính xác")
                    error_dialog.exec_()
                    
                    # Hiển thị lại dialog thay đổi mật khẩu và focus vào ô mật khẩu cũ
                    self.show_password_change_dialog()
                    return
                    
                # Chuẩn bị dữ liệu cập nhật
                update_data = {
                    'user_id': self.user_data['id'],
                    'password': new_password,
                    'requires_otp': False  # Không cần OTP vì đã xác thực mật khẩu
                }
                
                # Thực hiện cập nhật
                result = self.supabase.update_profile(self.user_data['id'], {'password': new_password})
                
                if result:
                    self.loading_overlay.hide_loading()
                    self.show_message_dialog("Thành công", "Đã thay đổi mật khẩu thành công")
                else:
                    self.loading_overlay.hide_loading()
                    self.show_error_dialog("Lỗi", "Không thể thay đổi mật khẩu. Vui lòng thử lại!")
                    
            except Exception as e:
                logger.exception(f"Lỗi khi thay đổi mật khẩu: {str(e)}")
                self.loading_overlay.hide_loading()
                self.show_error_dialog("Lỗi", f"Đã xảy ra lỗi khi thay đổi mật khẩu: {str(e)}")
            finally:
                # Đảm bảo luôn reset trạng thái xác thực nếu chưa được reset trong các xử lý lỗi
                if self.is_verifying:
                    self.is_verifying = False
        
        def on_reject():
            # Đảm bảo trạng thái xác thực được reset khi đóng dialog bằng nút X hoặc ESC
            self.is_verifying = False
            # Gọi phương thức reject gốc để đóng dialog
            original_reject()
        
        # Ghi đè phương thức accept và reject của dialog
        dialog.accept = on_accept
        dialog.reject = on_reject
        
        # Kết nối Enter key
        old_password_input.returnPressed.connect(lambda: new_password_input.setFocus())
        new_password_input.returnPressed.connect(lambda: ok_button.click() if ok_button.isEnabled() else None)
        
        # Hiển thị dialog
        dialog.exec_()
        
    def verify_password_for_update(self):
        """Xác thực mật khẩu trước khi cập nhật thông tin"""
        name_changed = self.user_data.get('full_name', '') != self.name_input.text().strip()
        phone_changed = self.user_data.get('phone', '') != self.phone_input.text().strip()
        email_changed = self.user_data.get('email', '') != self.email_input.text().strip()
        
        # Nếu chỉ thay đổi tên hoặc số điện thoại
        if (name_changed or phone_changed) and not email_changed:
            return self.show_password_verification_dialog(with_email=False)
            
        # Nếu có thay đổi email
        if email_changed:
            return self.show_password_verification_dialog(with_email=True)
            
        return False
        
    def show_password_verification_dialog(self, with_email=False):
        """Hiển thị dialog xác thực mật khẩu để cập nhật thông tin"""
        # Kiểm tra trạng thái xác thực
        if self.is_verifying:
            logger.warning("Đang trong quá trình xác thực, bỏ qua yêu cầu mới")
            return False
            
        # Tạo thông báo
        message = "Vui lòng nhập mật khẩu để xác nhận"
        
        # Tự tạo dialog thay vì sử dụng create_error_dialog
        from PyQt5.QtWidgets import QDialog, QVBoxLayout, QLabel, QPushButton, QStyle, QHBoxLayout
        from PyQt5.QtCore import Qt
        
        dialog = QDialog(self)
        dialog.setWindowFlags(Qt.Window | Qt.WindowCloseButtonHint | Qt.WindowTitleHint)
        dialog.setWindowTitle("Xác nhận thay đổi")
        dialog.setWindowIcon(self.style().standardIcon(QStyle.SP_MessageBoxWarning))
        
        # Lấy thông số dialog từ app_style
        dialog_dimensions = app_style.get_dialog_dimensions()
        dialog_paddings = app_style.get_dialog_paddings()
        
        dialog.setFixedWidth(dialog_dimensions["min_width"])
        dialog.setFixedHeight(dialog_dimensions["min_height"])
        dialog.setStyleSheet(app_style.get_dialog_error_stylesheet())
        dialog.setModal(True)
        
        # Layout chính
        main_layout = QVBoxLayout(dialog)
        main_layout.setContentsMargins(dialog_paddings["left"], dialog_paddings["top"], 
                                     dialog_paddings["right"], dialog_paddings["bottom"])
        main_layout.setSpacing(dialog_paddings["spacing"])
        
        # Thêm message label
        message_label = QLabel(message, dialog)
        message_label.setStyleSheet(f"color: {app_style.TEXT_COLOR};")
        message_label.setAlignment(Qt.AlignCenter)
        message_label.setWordWrap(True)
        message_label.setFont(app_style.get_dialog_content_font())
        main_layout.addWidget(message_label)
        
        # Thêm input mật khẩu
        password_container = QHBoxLayout()
        password_container.addStretch(1)
        
        # Tạo input mật khẩu
        password_input = QLineEdit(dialog)
        password_input.setEchoMode(QLineEdit.Password)
        password_input.setPlaceholderText("Mật khẩu")
        password_input.setFixedWidth(app_style.get_input_width())
        password_input.setFixedHeight(app_style.get_input_height())
        password_input.setStyleSheet(app_style.get_input_stylesheet())
        
        password_container.addWidget(password_input)
        password_container.addStretch(1)
        
        main_layout.addLayout(password_container)
        
        # Thêm nút OK
        button_layout = QHBoxLayout()
        button_layout.setAlignment(Qt.AlignCenter)
        button_layout.setContentsMargins(0, 0, 0, 0)
        
        # Tạo nút OK
        ok_button = QPushButton("OK", dialog)
        ok_button.setCursor(Qt.PointingHandCursor)
        ok_button.setFixedWidth(app_style.get_dialog_ok_button_width())
        ok_button.setFixedHeight(app_style.get_button_height())
        ok_button.setStyleSheet(app_style.get_button_stylesheet())
        ok_button.setFont(app_style.get_button_font())
        ok_button.setEnabled(False)  # Vô hiệu hóa ban đầu
        
        button_layout.addWidget(ok_button)
        main_layout.addLayout(button_layout)
        
        # Kết nối sự kiện textChanged để kiểm tra và kích hoạt nút OK
        password_input.textChanged.connect(lambda text: ok_button.setEnabled(len(text.strip()) > 0))
        
        # Đặt focus vào ô nhập mật khẩu
        password_input.setFocus()
        
        # Biến để lưu kết quả
        result = {'success': False, 'password': ''}
        
        # Sử dụng biến để theo dõi dialog đã được chấp nhận hay chưa
        is_accepted = [False]
        
        # Định nghĩa xử lý khi chấp nhận
        def on_accept():
            if is_accepted[0]:
                return  # Tránh thực hiện lại logic nếu đã thực hiện

            password = password_input.text().strip()
            if not password or not ok_button.isEnabled():
                return
                
            # Đánh dấu đã chấp nhận
            is_accepted[0] = True
            
            # Đánh dấu đang trong quá trình xác thực
            self.is_verifying = True
            
            # Hiển thị loading
            self.loading_overlay.show_loading("Đang xác thực mật khẩu...")
            
            # Đóng dialog
            dialog.done(QDialog.Accepted)
            
            # Verify mật khẩu
            try:
                verify_result = self.supabase.user.verify_password(self.user_data['id'], password)
                
                if verify_result:
                    result['success'] = True
                    result['password'] = password
                    
                    # Xử lý cập nhật
                    self.process_update_after_verification(with_email, password)
                else:
                    self.loading_overlay.hide_loading()
                    
                    # Reset trạng thái
                    self.is_verifying = False
                    
                    # Tạo và hiển thị dialog lỗi
                    error_dialog = self.create_error_dialog(self, "Lỗi xác thực", "Mật khẩu không chính xác")
                    error_dialog.exec_()
                    
                    # Hiển thị lại dialog xác thực
                    self.show_password_verification_dialog(with_email)
                    
            except Exception as e:
                logger.exception(f"Lỗi khi xác thực mật khẩu: {str(e)}")
                self.loading_overlay.hide_loading()
                self.is_verifying = False
                self.show_error_dialog("Lỗi", f"Đã xảy ra lỗi khi xác thực: {str(e)}")
            finally:
                if self.is_verifying:
                    self.is_verifying = False
        
        def on_reject():
            # Đảm bảo trạng thái xác thực được reset khi đóng dialog bằng nút X hoặc ESC
            self.is_verifying = False
            
            # Đánh dấu dialog đã được xử lý
            is_accepted[0] = True
            
            # Đóng dialog
            dialog.done(QDialog.Rejected)
        
        # Ghi đè phương thức keyPressEvent của dialog
        original_keypress = dialog.keyPressEvent
        
        def custom_keypress(event):
            if event.key() in (Qt.Key_Return, Qt.Key_Enter):
                if ok_button.isEnabled() and not is_accepted[0]:
                    ok_button.click()
                    event.accept()
                    return
            original_keypress(event)
            
        dialog.keyPressEvent = custom_keypress
        
        # Kết nối sự kiện 
        ok_button.clicked.connect(on_accept)
        dialog.finished.connect(lambda: setattr(self, 'is_verifying', False))
        
        # Ghi đè phương thức accept và reject
        dialog.accept = on_accept
        dialog.reject = on_reject
        
        # Kết nối Enter key với input mật khẩu 
        password_input.returnPressed.connect(lambda: ok_button.click() if ok_button.isEnabled() and not is_accepted[0] else None)
        
        # Hiển thị dialog
        dialog.exec_()
        
        return result['success']
        
    def process_update_after_verification(self, with_email, password):
        """Tiếp tục quy trình cập nhật sau khi xác thực mật khẩu"""
        # Cập nhật dữ liệu
        name = self.name_input.text().strip()
        phone = self.phone_input.text().strip()
        email = self.email_input.text().strip() if with_email else None
        
        # Tạo dữ liệu cập nhật
        self.update_data = {
            'user_id': self.user_data['id'],
            'full_name': name,
            'phone': phone,
            'email': email,
            'password': None,  # Không cập nhật mật khẩu
            'requires_otp': with_email  # Cần OTP nếu thay đổi email
        }
        
        # Nếu cần xác thực OTP cho email
        if with_email:
            logger.info(f"Cần xác thực OTP cho cập nhật email: {email}")
            
            try:
                # Lưu email cũ và email mới
                original_email = self.user_data.get('email')
                new_email = email
                
                # Tạo mã OTP
                otp_code = self.supabase.otp.generate_otp()
                logger.info(f"Đã tạo mã OTP: {otp_code} cho email mới: {new_email}")
                
                # Lưu OTP vào database
                result = self.supabase.otp.save_otp_to_user(self.user_data['id'], otp_code)
                if not result:
                    logger.error("Không thể lưu mã OTP")
                    self.loading_overlay.hide_loading()
                    self.show_error_dialog("Lỗi", "Không thể tạo mã xác thực. Vui lòng thử lại sau.")
                    return
                
                # Gửi OTP trực tiếp đến email mới bằng phương thức riêng
                from email_sender import send_verification_otp
                user_name = self.user_data.get('full_name', name)
                
                # Gửi OTP đến email mới
                send_result = False
                max_retries = 3
                retry_count = 0
                
                while retry_count < max_retries and not send_result:
                    retry_count += 1
                    logger.info(f"Lần thử {retry_count}: Gửi OTP đến email mới {new_email}")
                    try:
                        send_result = send_verification_otp(new_email, user_name, otp_code)
                    except Exception as e:
                        logger.exception(f"Lỗi khi gửi OTP đến email mới lần {retry_count}: {str(e)}")
                        
                    if send_result:
                        logger.info(f"Đã gửi OTP thành công tới email mới {new_email} sau {retry_count} lần thử")
                        break
                    else:
                        logger.warning(f"Không thể gửi OTP tới email mới trong lần thử {retry_count}")
                        
                # Lưu cả email cũ và email mới vào update_data để sử dụng sau khi xác thực
                self.update_data['original_email'] = original_email
                self.update_data['new_email'] = new_email
                
                if send_result:
                    logger.info(f"Đã gửi mã OTP cho xác thực cập nhật email đến email mới: {new_email}")
                    self.loading_overlay.hide_loading()
                    self.show_otp_verification.emit(self.update_data)
                else:
                    logger.error("Không thể gửi mã OTP đến email mới")
                    self.loading_overlay.hide_loading()
                    self.show_error_dialog("Lỗi gửi mã xác thực", "Không thể gửi mã xác thực đến email mới. Vui lòng kiểm tra lại email hoặc thử lại sau!")
                    
            except Exception as e:
                logger.exception(f"Lỗi khi gửi mã OTP: {str(e)}")
                self.loading_overlay.hide_loading()
                self.show_error_dialog("Lỗi", f"Lỗi khi gửi mã xác thực: {str(e)}")
        else:
            # Nếu không cần xác thực OTP, cập nhật trực tiếp
            logger.info("Không cần xác thực OTP, cập nhật trực tiếp")
            self.update_profile(self.update_data)
            
    def show_otp_verification_form(self):
        """Hiển thị form xác thực OTP (Phương thức cũ, giữ lại để tương thích)"""
        logger.info("Phương thức show_otp_verification_form không còn được sử dụng")

    def check_for_changes(self):
        """Kiểm tra xem có thay đổi thông tin nào không và kích hoạt nút tương ứng"""
        if not self.user_data:
            return
            
        # Lấy dữ liệu gốc
        original_name = self.user_data.get('full_name', '')
        original_phone = self.user_data.get('phone', '')
        original_email = self.user_data.get('email', '')
        
        # Lấy dữ liệu hiện tại từ form
        current_name = self.name_input.text().strip()
        current_phone = self.phone_input.text().strip()
        current_email = self.email_input.text().strip()
        
        # Kiểm tra xem có thay đổi không
        has_changes = (
            current_name != original_name or
            current_phone != original_phone or
            current_email != original_email
        )
        
        # Kiểm tra thêm tính hợp lệ của dữ liệu
        is_valid = (
            len(current_name) >= 5 and
            re.match(r"^0\d{9}$", current_phone) is not None and
            re.match(r"[^@]+@[^@]+\.[^@]+", current_email) is not None
        )
        
        # Kích hoạt nút chỉ khi có thay đổi và dữ liệu hợp lệ
        self.update_button.setEnabled(has_changes and is_valid) 