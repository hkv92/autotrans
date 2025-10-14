"""
Module form_verify chứa form xác thực OTP
"""

from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                           QLineEdit, QPushButton, QMessageBox, QGroupBox, QApplication)
from PyQt5.QtCore import Qt, pyqtSignal, QTimer, QSettings, QEvent
from PyQt5.QtGui import QCursor, QKeySequence, QFont
import logging
import re
import sys

from form_base import BaseForm, FormState
from supabase_client import SupabaseClient
import app_style

# Thiết lập logging
logger = logging.getLogger(__name__)

class FormVerifyWidget(BaseForm):
    """Widget form xác thực OTP"""
    
    verification_completed = pyqtSignal(dict)  # Signal khi xác thực thành công
    switch_form = pyqtSignal(str)  # Signal yêu cầu chuyển form
    status_message = pyqtSignal(str)  # Signal gửi thông báo đến thanh trạng thái
    
    def __init__(self, parent=None, config=None):
        super().__init__(parent, config)
        self.user_data = None  # Thông tin người dùng cần xác thực
        self.reset_password_flow = False  # Đánh dấu đây có phải là luồng đặt lại mật khẩu không
        self.countdown = 0  # Đếm ngược thời gian chờ gửi lại OTP
        self.timer = QTimer(self)
        self.timer.timeout.connect(self.update_countdown)
        self.is_verifying = False  # QUAN TRỌNG: Biến đánh dấu để tránh xác thực trùng lặp
        self.setup_ui()
        
    def focus_first_input(self):
        """Đặt focus vào ô nhập đầu tiên"""
        if hasattr(self, 'otp_inputs') and len(self.otp_inputs) > 0:
            self.otp_inputs[0].setFocus()
            self.otp_inputs[0].selectAll()

    def showEvent(self, event):
        """Xử lý khi form được hiển thị"""
        super().showEvent(event)
        # Để đảm bảo UI đã được render trước khi focus
        QTimer.singleShot(100, self.focus_first_input)
        
    def set_user_data(self, user_data):
        """Đặt thông tin người dùng cần xác thực"""
        self.user_data = user_data
        logger.debug(f"Đã nhận user_data trong FormVerifyWidget: {user_data}")
        
        # Kiểm tra xem user_data có chứa các token và otp_code không
        if user_data:
            # Kiểm tra các loại token khác nhau
            has_token = False
            if 'activation_token' in user_data and user_data['activation_token']:
                logger.debug(f"Đã tìm thấy activation_token: {user_data['activation_token'][:8]}...")
                has_token = True
            if 'reset_token' in user_data and user_data['reset_token']:
                logger.debug(f"Đã tìm thấy reset_token: {user_data['reset_token'][:8]}...")
                has_token = True
            if 'reset_password_token' in user_data and user_data['reset_password_token']:
                logger.debug(f"Đã tìm thấy reset_password_token: {user_data['reset_password_token'][:8]}...")
                has_token = True
            
            if not has_token:
                logger.warning("Không tìm thấy token nào trong user_data (activation_token, reset_token, reset_password_token)")
            
            if 'otp_code' not in user_data or not user_data['otp_code']:
                logger.warning("Không tìm thấy otp_code trong user_data")
        
        # Hiển thị email người dùng
        if user_data and 'email' in user_data:
            self.info_label.setText(f"Mã xác thực đã được gửi đến <b>{user_data['email']}</b>")
            
        # Xóa các ô nhập OTP để không hiển thị giá trị cũ
        for input_field in self.otp_inputs:
            input_field.clear()
        
        # Focus vào ô đầu tiên sau khi dữ liệu đã được thiết lập
        self.focus_first_input()
        
        # Bắt đầu đếm ngược
        self.start_countdown()
        
    def setup_ui(self):
        """Thiết lập giao diện form xác thực OTP"""
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 10, 20, 20)
        layout.setSpacing(20)
        
        # Form container
        form_container = QGroupBox()
        self.set_groupbox_style(form_container, "Xác thực OTP")
        self.set_fixed_form_size(form_container)
        
        group_layout = QVBoxLayout(form_container)
        group_layout.setContentsMargins(20, 30, 20, 20)
        group_layout.setSpacing(20)
        
        # Thông báo hướng dẫn với email
        self.info_label = QLabel("Vui lòng nhập mã xác thực được gửi đến email của bạn")
        self.info_label.setWordWrap(True)
        self.info_label.setAlignment(Qt.AlignCenter)
        self.info_label.setFont(app_style.get_default_font())
        group_layout.addWidget(self.info_label)
        
        # OTP input fields
        otp_layout = QHBoxLayout()
        otp_layout.setSpacing(10)
        otp_layout.setAlignment(Qt.AlignCenter)
        
        # Lấy kích thước ô OTP từ app_style
        otp_size = app_style.get_otp_input_size()
        
        self.otp_inputs = []
        for i in range(4):
            otp_input = QLineEdit()
            otp_input.setMaxLength(1)
            otp_input.setAlignment(Qt.AlignCenter)
            otp_input.setFixedWidth(otp_size)
            otp_input.setFixedHeight(otp_size)
            otp_input.setObjectName(f"otp_input_{i+1}")
            otp_input.setStyleSheet(app_style.get_otp_input_style())
            self.otp_inputs.append(otp_input)
            otp_layout.addWidget(otp_input)
            
        group_layout.addLayout(otp_layout)
        
        # Thêm label thông báo lỗi
        self.error_label = QLabel("")
        self.error_label.setStyleSheet(app_style.get_error_style())
        self.error_label.setAlignment(Qt.AlignCenter)
        self.error_label.setVisible(False)  # Ban đầu ẩn đi
        group_layout.addWidget(self.error_label)
        
        # Ẩn nút Xác thực, thay vào đó tạo nút không hiển thị để có thể sử dụng trong code
        self.verify_button = QPushButton("Xác thực")
        self.verify_button.setVisible(False)  # Ẩn nút xác thực
        self.verify_button.setStyleSheet(app_style.get_button_stylesheet())
        self.verify_button.setFont(app_style.get_button_font())
        self.verify_button.clicked.connect(self.on_verify_clicked)
        
        # Timer container 
        timer_container = QHBoxLayout()
        timer_container.setAlignment(Qt.AlignCenter)
        
        # Timer label (ẩn)
        self.timer_label = QLabel()
        self.timer_label.setVisible(False)
        timer_container.addWidget(self.timer_label)
        
        group_layout.addLayout(timer_container)
        
        # Link Quay lại đăng nhập (bên trái) và Gửi lại mã (bên phải)
        links_container = QHBoxLayout()
        links_container.setContentsMargins(0, 0, 0, 0)
        
        # Container để giữ cả hai nút
        links_inner_container = QWidget()
        links_inner_container.setFixedWidth(app_style.get_input_width())  # Cùng kích thước với input
        links_inner_layout = QHBoxLayout(links_inner_container)
        links_inner_layout.setContentsMargins(0, 0, 0, 0)
        links_inner_layout.setSpacing(0)
        
        # Link quay lại đăng nhập (bên trái)
        self.back_link = QPushButton("Quay lại")
        self.back_link.setFlat(True)
        self.back_link.setCursor(QCursor(Qt.PointingHandCursor))
        self.back_link.setStyleSheet(app_style.get_link_stylesheet())
        self.back_link.setFont(app_style.get_default_font())
        self.back_link.clicked.connect(self.on_back_clicked)
        links_inner_layout.addWidget(self.back_link, 0, Qt.AlignLeft)
        
        # Spacer để đẩy nút gửi lại mã sang phải
        links_inner_layout.addStretch()
        
        # Nút gửi lại mã (bên phải)
        self.resend_button = QPushButton("Gửi lại mã")
        self.resend_button.setFlat(True)
        self.resend_button.setCursor(QCursor(Qt.PointingHandCursor))
        self.resend_button.setStyleSheet(app_style.get_link_stylesheet())
        self.resend_button.setFont(app_style.get_default_font())
        self.resend_button.clicked.connect(self.on_resend_clicked)
        self.resend_button.setEnabled(False)
        links_inner_layout.addWidget(self.resend_button, 0, Qt.AlignRight)
        
        # Thêm container vào layout chính với căn giữa
        links_container.setAlignment(Qt.AlignCenter)
        links_container.addWidget(links_inner_container)
        group_layout.addLayout(links_container)
        group_layout.addStretch(1)
        
        # Thêm group vào layout chính
        layout.addWidget(form_container)
        
        # Setup sự kiện cho các ô nhập OTP
        self.setup_otp_inputs()
    
    def setup_otp_inputs(self):
        """Thiết lập sự kiện cho các ô nhập OTP"""
        for i, input_field in enumerate(self.otp_inputs):
            # Xử lý khi nhập một ký tự vào ô OTP
            input_field.textChanged.connect(lambda text, idx=i: self.handle_text_changed(text, idx))
            
            # Xử lý khi nhấn phím
            input_field.keyPressEvent = lambda event, idx=i: self.handle_key_press(event, idx)
            
            # Thêm xử lý sự kiện paste
            input_field.focusInEvent = lambda event, idx=i: self.handle_focus_in(event, idx)
    
    def handle_focus_in(self, event, index):
        """Xử lý khi một ô nhận focus"""
        # Gọi phương thức gốc
        QLineEdit.focusInEvent(self.otp_inputs[index], event)
        
        # Chọn toàn bộ text trong ô khi focus vào
        self.otp_inputs[index].selectAll()
    
    def handle_text_changed(self, text, index):
        """Xử lý khi nội dung ô OTP thay đổi"""
        # Xóa khoảng trắng nếu có
        text = text.strip()
        
        # Xóa thông báo lỗi và khôi phục style của các ô khi người dùng nhập lại
        # Ẩn error_label để không chiếm không gian
        self.error_label.setText("")
        self.error_label.setVisible(False)
        
        for input_field in self.otp_inputs:
            input_field.setStyleSheet(app_style.get_otp_input_style())
        
        # Kiểm tra nếu đây là thao tác paste số nhiều ký tự
        if len(text) > 1:
            self.handle_paste(text, index)
            return
        
        if text:
            # Chỉ lấy ký tự cuối cùng và đảm bảo là ký tự số
            if text[-1:].isdigit():
                # Luôn ghi đè với ký tự mới nhất
                self.otp_inputs[index].setText(text[-1:])
                
                # Nếu đã nhập một ký tự và không phải ô cuối cùng, chuyển focus đến ô tiếp theo
                if index < len(self.otp_inputs) - 1:
                    self.otp_inputs[index + 1].setFocus()
                # QUAN TRỌNG: Tránh kích hoạt tự động ở đây để ngăn double-click
                # Đã di chuyển logic kích hoạt tự động vào sự kiện handle_key_press
            else:
                # Nếu không phải số, xóa ký tự đó
                self.otp_inputs[index].clear()
    
    def handle_paste(self, text, index):
        """Xử lý khi paste chuỗi số vào ô OTP"""
        # Lọc chỉ lấy các ký tự số
        digits = ''.join(filter(str.isdigit, text))
        
        # Nếu không có ký tự số nào, không làm gì cả
        if not digits:
            return
        
        # Giới hạn số lượng ký tự theo số ô
        digits = digits[:len(self.otp_inputs)]
        
        # Điền các ký tự vào các ô, bắt đầu từ ô thứ nhất
        for i, digit in enumerate(digits):
            self.otp_inputs[i].setText(digit)
        
        # QUAN TRỌNG: Tránh tự động xác thực tại đây để ngăn double-click
        # Focus vào ô cuối cùng sau khi paste
        if self.otp_inputs and digits:
            self.otp_inputs[min(len(digits) - 1, len(self.otp_inputs) - 1)].setFocus()
    
    def handle_key_press(self, event, index):
        """Xử lý khi nhấn phím trong ô OTP"""
        # Lấy mã phím và text hiện tại của các ô
        key = event.key()
        current_text = self.otp_inputs[index].text()
        
        # Xử lý phím Backspace
        if key == Qt.Key_Backspace:
            # Nếu ô hiện tại đã có text, xóa nó
            if current_text:
                self.otp_inputs[index].clear()
            # Nếu ô hiện tại trống và không phải ô đầu tiên, chuyển focus đến ô trước đó
            elif index > 0:
                self.otp_inputs[index - 1].setFocus()
                self.otp_inputs[index - 1].setText("")
            return
        
        # Xử lý các phím số (0-9)
        if Qt.Key_0 <= key <= Qt.Key_9:
            # Luôn ghi đè khi nhập số mới
            digit = chr(key)
            self.otp_inputs[index].setText(digit)
            
            # Sau khi ghi đè, chuyển focus đến ô tiếp theo nếu có
            if index < len(self.otp_inputs) - 1:
                self.otp_inputs[index + 1].setFocus()
            elif index == len(self.otp_inputs) - 1:
                # Nếu là ô cuối, kiểm tra đã nhập đủ chưa
                if self.check_all_filled() and not self.is_verifying:
                    # Chỉ kích hoạt nút khi đã nhập đủ và không đang trong quá trình xác thực
                    print("[DEBUG] Tự động kích hoạt xác thực")
                    QTimer.singleShot(100, self.verify_button.click)
            return
        
        # Xử lý phím Enter - chỉ kích hoạt khi đã nhập đủ 4 số
        if key in (Qt.Key_Return, Qt.Key_Enter):
            if self.check_all_filled() and not self.is_verifying:
                # Chỉ kích hoạt nút khi đã nhập đủ và không đang trong quá trình xác thực
                print("[DEBUG] Kích hoạt xác thực qua phím Enter")
                QTimer.singleShot(100, self.verify_button.click)
            return
        
        # Xử lý phím Tab
        if key == Qt.Key_Tab:
            # Chuyển đến ô tiếp theo
            if index < len(self.otp_inputs) - 1:
                self.otp_inputs[index + 1].setFocus()
            else:
                self.verify_button.setFocus()
            return
        
        # Xử lý các phím mũi tên
        if key == Qt.Key_Left and index > 0:
            self.otp_inputs[index - 1].setFocus()
            return
            
        if key == Qt.Key_Right and index < len(self.otp_inputs) - 1:
            self.otp_inputs[index + 1].setFocus()
            return
            
        # Các phím khác như Shift, Ctrl, Alt
        if key in (Qt.Key_Shift, Qt.Key_Control, Qt.Key_Alt, Qt.Key_Meta):
            QLineEdit.keyPressEvent(self.otp_inputs[index], event)
            return
            
        # Ngăn các ký tự không phải số
        event.ignore()
    
    def start_countdown(self):
        """Bắt đầu đếm ngược thời gian chờ gửi lại OTP"""
        self.countdown = 5  # Giảm xuống 5 giây
        self.update_resend_button_text()
        self.resend_button.setEnabled(False)
        self.timer.start(1000)  # Cập nhật mỗi 1 giây
    
    def update_countdown(self):
        """Cập nhật đếm ngược thời gian"""
        self.countdown -= 1
        self.update_resend_button_text()
        
        if self.countdown <= 0:
            self.timer.stop()
            self.timer_label.setText("")
            self.resend_button.setEnabled(True)
    
    def update_resend_button_text(self):
        """Cập nhật text của bộ đếm thời gian - đã ẩn thông báo đếm ngược"""
        # Không hiển thị thông báo đếm ngược nữa
        self.timer_label.setText("")
    
    def validate_form(self):
        """Kiểm tra nội dung form xác thực"""
        # Lấy OTP từ 4 ô nhập
        otp = ''.join(input.text() for input in self.otp_inputs)
        
        # Kiểm tra OTP
        if len(otp) != 4:
            return False, "Vui lòng nhập đủ 4 số!"
            
        if not otp.isdigit():
            return False, "Mã xác thực chỉ được chứa số!"
            
        return True, ""
    
    def on_verify_clicked(self):
        """Xử lý khi nhấn nút xác thực"""
        # QUAN TRỌNG: Ngăn chặn xác thực trùng lặp
        if self.is_verifying:
            print("[DEBUG] Đã chặn xác thực trùng lặp")
            return
            
        try:
            # Đánh dấu đang trong quá trình xác thực
            self.is_verifying = True
            
            # Kiểm tra xem có phải là luồng đặt lại mật khẩu hay không
            if self.reset_password_flow:
                self.verify_for_reset_password()
                return
            
            # Kiểm tra xem có cần xác thực thiết bị không
            if self.user_data and self.user_data.get('device_verification_required', False):
                self.verify_device()
                return
                
            if not self.user_data:
                self.show_error_dialog("Lỗi xác thực", "Không có thông tin người dùng để xác thực")
                return
                
            # Lấy OTP từ 4 ô nhập
            otp = ''.join(input.text() for input in self.otp_inputs)
            
            # Kiểm tra OTP
            if len(otp) != 4:
                self.show_error_dialog("Mã OTP không hợp lệ", "Vui lòng nhập đủ 4 số cho mã xác thực!")
                return
                
            if not otp.isdigit():
                self.show_error_dialog("Mã OTP không hợp lệ", "Mã xác thực chỉ được chứa số.\nVui lòng kiểm tra và thử lại!")
                return
                
            # Kiểm tra OTP với mã lưu trong data người dùng
            stored_otp = self.user_data.get('otp_code')
            
            if otp != stored_otp:
                logger.warning(f"Mã OTP không khớp: nhập={otp}, lưu={stored_otp}")
                self.show_error_dialog("Mã OTP không hợp lệ", "Mã xác thực không đúng.\nVui lòng kiểm tra và thử lại!")
                return
            
            # Gọi API xác thực
            try:
                user_id = self.user_data.get('id')
                
                # Kiểm tra xem có phải quy trình đặt lại mật khẩu không trước khi tìm token
                reset_token = self.user_data.get('reset_token')
                reset_password_token = self.user_data.get('reset_password_token')
                
                if reset_token or reset_password_token:
                    logger.info("Phát hiện token reset, chuyển qua verify_for_reset_password")
                    self.reset_password_flow = True
                    self.verify_for_reset_password()
                    return
                
                # Lấy token xác thực từ user_data thay vì sử dụng OTP trực tiếp
                activation_token = self.user_data.get('activation_token')
                
                if not activation_token:
                    logger.warning("Không tìm thấy activation_token cho tài khoản này")
                    self.show_error_dialog("Lỗi xác thực", "Không tìm thấy token xác thực cho tài khoản này!")
                    return
                
                # Gọi hàm xác thực với token xác thực
                self.supabase.auth.verify_account(user_id, activation_token)
                
                # Lấy thông tin người dùng hiện tại từ cơ sở dữ liệu
                updated_user = self.supabase.user._get_user_by_id(user_id)
                
                # Kiểm tra trạng thái tài khoản sau khi xác thực
                if updated_user and updated_user.get('status') in ['trial', 'premium']:
                    # Xác thực thành công - trạng thái tài khoản đã thay đổi
                    self.verification_completed.emit(updated_user)
                    
                    # Thay vì chuyển về form đăng nhập, tự động đăng nhập luôn
                    email = updated_user.get('email')
                    password = self.user_data.get('password')  # Lấy mật khẩu từ user_data ban đầu
                    
                    if email and password:
                        # Gọi hàm đăng nhập
                        login_result = self.supabase.auth.login(email, password)
                        if login_result:
                            # Đăng nhập thành công, không cần chuyển về form đăng nhập
                            return
                    
                    # Nếu không đăng nhập được (không có password hoặc đăng nhập thất bại), chuyển về form đăng nhập
                    self.switch_form.emit(FormState.LOGIN)
                else:
                    # Trạng thái chưa thay đổi, xác thực không thành công
                    self.show_error_dialog("Lỗi xác thực", "Xác thực tài khoản không thành công!")
                
            except Exception as e:
                self.show_error_dialog("Lỗi xác thực", f"Đã xảy ra lỗi: {str(e)}")
        finally:
            # QUAN TRỌNG: Đảm bảo reset biến đánh dấu trong mọi trường hợp
            self.is_verifying = False
    
    def on_resend_clicked(self):
        """Xử lý khi nhấn nút gửi lại mã"""
        if not self.user_data:
            QMessageBox.warning(self, "Lỗi", "Không có thông tin người dùng để gửi lại mã")
            return
            
        # Disable nút gửi lại và thay đổi text
        self.resend_button.setEnabled(False)
        self.resend_button.setText("Đang gửi lại mã...")
        
        # Cập nhật giao diện ngay lập tức
        QApplication.processEvents()
        
        # Gọi API gửi lại mã
        try:
            user_id = self.user_data.get('id')
            
            # Tạo mã OTP mới
            otp_code = self.supabase.otp.generate_otp()
            self.supabase.otp.save_otp_to_user(user_id, otp_code)
            
            # Gửi email OTP
            result = self.supabase.otp.send_otp(user_id)
            
            if result:
                # Cập nhật mã OTP mới vào user_data
                self.user_data['otp_code'] = otp_code
                
                # Khôi phục text của nút
                self.resend_button.setText("Gửi lại mã")
                
                # Đợi một chút trước khi bắt đầu timer
                QTimer.singleShot(1000, lambda: self._start_countdown_and_restore_button(5))
            else:
                # Khôi phục text và trạng thái nút
                self.resend_button.setText("Gửi lại mã")
                self.resend_button.setEnabled(True)
                
                QMessageBox.warning(
                    self, 
                    "Gửi lại mã thất bại",
                    "Không thể gửi lại mã xác thực. Vui lòng thử lại sau."
                )
                
        except Exception as e:
            # Khôi phục text và trạng thái nút
            self.resend_button.setText("Gửi lại mã")
            self.resend_button.setEnabled(True)
            
            QMessageBox.warning(self, "Lỗi", f"Đã xảy ra lỗi: {str(e)}")
    
    def _start_countdown_and_restore_button(self, seconds):
        """Khởi động timer đếm ngược"""
        # Xóa mã OTP hiện tại
        for input_field in self.otp_inputs:
            input_field.clear()
        
        # Focus vào ô đầu tiên
        self.focus_first_input()
        
        # Bắt đầu đếm ngược
        self.countdown = seconds
        self.update_resend_button_text()
        self.timer.start(1000)
    
    def check_all_filled(self):
        """Kiểm tra xem đã nhập đủ 4 số chưa"""
        otp = ''.join(input.text() for input in self.otp_inputs)
        return len(otp) == 4 and otp.isdigit()
        
    def show_error(self, message):
        """Hiển thị thông báo lỗi và đánh dấu các ô input"""
        # Đặt thông báo lỗi
        self.error_label.setText(message)
        self.error_label.setVisible(True)
        
        # Đánh dấu tất cả các ô OTP bằng viền đỏ
        for input_field in self.otp_inputs:
            input_field.setStyleSheet(app_style.get_otp_error_style())
        
        # Focus vào ô đầu tiên và xóa nội dung
        self.clear_otp_fields()
        self.focus_first_input()

    def verify_device(self, user_data=None):
        """Xác thực thiết bị mới với OTP"""
        # QUAN TRỌNG: Không cần kiểm tra is_verifying ở đây vì đã kiểm tra trong on_verify_clicked
        
        if user_data:
            self.user_data = user_data
            
        if not self.user_data:
            self.show_error_dialog("Lỗi xác thực", "Không có thông tin người dùng để xác thực thiết bị!")
            return
            
        # Lấy OTP từ 4 ô nhập
        otp = ''.join(input.text() for input in self.otp_inputs)
        
        # Kiểm tra OTP
        if len(otp) != 4:
            self.show_error_dialog("Mã OTP không hợp lệ", "Vui lòng nhập đủ 4 số cho mã xác thực!")
            return
            
        if not otp.isdigit():
            self.show_error_dialog("Mã OTP không hợp lệ", "Mã xác thực chỉ được chứa số.\nVui lòng kiểm tra và thử lại!")
            return
            
        # Kiểm tra OTP với mã lưu trong data người dùng
        stored_otp = self.user_data.get('otp_code')
        
        if otp != stored_otp:
            self.show_error_dialog("Mã OTP không hợp lệ", "Mã xác thực không đúng.\nVui lòng kiểm tra và thử lại!")
            return
        
        # Gọi API xác thực thiết bị
        try:
            # Gọi hàm xác thực thiết bị
            result = self.supabase.otp.verify_device(otp, self.user_data)
            
            if result:
                # Cập nhật thông tin người dùng
                updated_user = self.supabase.user._get_user_by_id(self.user_data.get('id'))
                
                # Phát signal xác thực thành công
                self.verification_completed.emit(updated_user)
                
                # Đã đăng nhập thành công và xác thực thiết bị thành công
                # Không cần chuyển về form đăng nhập nữa, đã đăng nhập rồi
                return
            else:
                self.show_error_dialog("Lỗi xác thực", "Xác thực thiết bị không thành công!")
                return
            
        except Exception as e:
            self.show_error_dialog("Lỗi xác thực", f"Đã xảy ra lỗi: {str(e)}")
            return
    
    def verify_for_reset_password(self):
        """Xác thực OTP cho luồng đặt lại mật khẩu"""
        # QUAN TRỌNG: Không cần kiểm tra is_verifying ở đây vì đã kiểm tra trong on_verify_clicked
        
        logger.info("Đang xác thực OTP cho luồng đặt lại mật khẩu")
        
        if not self.user_data:
            logger.error("Không có thông tin người dùng để xác thực")
            self.show_error_dialog("Lỗi xác thực", "Không có thông tin người dùng để xác thực!")
            return
        
        logger.debug(f"Thông tin người dùng: {self.user_data.get('email', '')}")
        
        # Lấy OTP từ 4 ô nhập
        otp = ''.join(input.text() for input in self.otp_inputs)
        logger.debug(f"Mã OTP đã nhập: {otp}")
        
        # Kiểm tra OTP
        if len(otp) != 4:
            logger.warning("OTP không đủ 4 ký tự")
            self.show_error_dialog("Mã OTP không hợp lệ", "Vui lòng nhập đủ 4 số cho mã xác thực!")
            return
        
        if not otp.isdigit():
            logger.warning("OTP chứa ký tự không phải số")
            self.show_error_dialog("Mã OTP không hợp lệ", "Mã xác thực chỉ được chứa số.\nVui lòng kiểm tra và thử lại!")
            return
        
        # Kiểm tra OTP với mã lưu trong data người dùng
        stored_otp = self.user_data.get('otp_code')
        logger.debug(f"Mã OTP lưu trong dữ liệu: {stored_otp}")
        
        if otp != stored_otp:
            logger.warning(f"Mã OTP không khớp: nhập={otp}, lưu={stored_otp}")
            self.show_error_dialog("Mã OTP không hợp lệ", "Mã xác thực không đúng.\nVui lòng kiểm tra và thử lại!")
            return
        
        logger.info("Mã OTP hợp lệ, xác thực thành công cho luồng đặt lại mật khẩu")
        
        # Xác thực OTP thành công cho quá trình đặt lại mật khẩu
        try:
            # Không cần kiểm tra token, chỉ cần OTP khớp là đủ
            logger.debug("Phát signal verification_completed với dữ liệu người dùng hiện tại")
            self.verification_completed.emit(self.user_data)
            logger.debug("Đã phát signal verification_completed")
            
        except Exception as e:
            logger.exception(f"Lỗi khi xác thực OTP cho đặt lại mật khẩu: {str(e)}")
            self.show_error_dialog("Lỗi xác thực", f"Đã xảy ra lỗi: {str(e)}")

    def on_back_clicked(self):
        """Xử lý khi nhấn nút "Quay lại"."""
        # Luôn quay lại trang quên mật khẩu nếu đang trong luồng reset password
        if self.reset_password_flow:
            self.switch_form.emit(FormState.FORGOT_PASSWORD)
        else:
            self.switch_form.emit(FormState.LOGIN)
        # Xóa nội dung các ô nhập OTP khi chuyển trang
        self.clear_otp_fields()

    def clear_otp_fields(self):
        """Xóa nội dung các ô nhập OTP"""
        for input_field in self.otp_inputs:
            input_field.clear()

    def show_error_dialog(self, title, message, button_text="OK"):
        """Hiển thị dialog lỗi với nút OK"""
        # Tạo dialog bằng phương thức từ lớp cha
        dialog = self.create_error_dialog(self, title, message, button_text)
        
        # Vô hiệu hóa các ô input OTP tạm thời
        for input_field in self.otp_inputs:
            input_field.setEnabled(False)
        
        # Hiển thị dialog
        dialog.exec_()
        
        # Kích hoạt lại các ô input
        for input_field in self.otp_inputs:
            input_field.setEnabled(True)
        
        # Focus vào ô đầu tiên sau khi dialog đóng
        QTimer.singleShot(100, self.focus_first_input)

    def hideEvent(self, event):
        """Xử lý khi form bị ẩn"""
        super().hideEvent(event)
        # Xóa nội dung các ô nhập OTP khi form bị ẩn
        self.clear_otp_fields()

    def event(self, event):
        """Xử lý sự kiện toàn cục"""
        # Kiểm tra xem có phải sự kiện paste không
        if event.type() == QEvent.KeyPress and event.matches(QKeySequence.Paste):
            # Lấy nội dung clipboard
            clipboard = QApplication.clipboard()
            text = clipboard.text()
            
            # Xử lý paste
            if text:
                self.handle_paste(text, 0)  # Bắt đầu paste từ ô đầu tiên
                return True
                
        return super().event(event) 