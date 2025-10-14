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

class OTPLineEdit(QLineEdit):
    def __init__(self, parent=None):
        super().__init__(parent)
        self.parent_widget = None
        self.index = 0
        
    def set_parent_widget(self, parent_widget, index):
        self.parent_widget = parent_widget
        self.index = index
        
    def keyPressEvent(self, event):
        # Gọi xử lý mặc định trước
        super().keyPressEvent(event)
        
        if not self.parent_widget:
            return
            
        # Lấy phím được nhấn
        key = event.key()
        
        # Xử lý Backspace - chuyển về ô trước khi ô hiện tại trống
        if key == Qt.Key_Backspace and not self.text() and self.index > 0:
            # Chuyển đến ô trước đó
            self.parent_widget.otp_inputs[self.index - 1].setFocus()
            self.parent_widget.otp_inputs[self.index - 1].selectAll()
            return
            
        # Xử lý mũi tên trái - điều hướng đến ô trước
        if key == Qt.Key_Left and self.index > 0:
            self.parent_widget.otp_inputs[self.index - 1].setFocus()
            self.parent_widget.otp_inputs[self.index - 1].selectAll()
            return
            
        # Xử lý mũi tên phải - điều hướng đến ô tiếp theo
        if key == Qt.Key_Right and self.index < len(self.parent_widget.otp_inputs) - 1:
            self.parent_widget.otp_inputs[self.index + 1].setFocus()
            self.parent_widget.otp_inputs[self.index + 1].selectAll()
            return
            
        # Xử lý phím số (0-9)
        if Qt.Key_0 <= key <= Qt.Key_9:
            # Đã nhập đủ và đang ở ô cuối cùng
            if self.index == len(self.parent_widget.otp_inputs) - 1:
                # Kiểm tra nếu tất cả các ô đã được điền đủ
                if self.parent_widget.check_all_filled():
                    # Tự động kích hoạt xác thực ngay lập tức
                    QTimer.singleShot(100, self.parent_widget.verify_button.click)
            return

class FormVerifyWidget(BaseForm):
    """Widget form xác thực OTP"""
    
    verification_completed = pyqtSignal(dict)  # Signal khi xác thực thành công
    verification_failed = pyqtSignal(str)  # Signal khi xác thực thất bại
    switch_form = pyqtSignal(str)  # Signal yêu cầu chuyển form
    status_message = pyqtSignal(str)  # Signal gửi thông báo đến thanh trạng thái
    
    def __init__(self, parent=None, config=None, supabase_client=None):
        super().__init__(parent, config, supabase_client)
        self.user_data = None  # Thông tin người dùng cần xác thực
        self.reset_password_flow = False  # Đánh dấu đây có phải là luồng đặt lại mật khẩu không
        self.register_flow = False  # Đánh dấu đây có phải là luồng đăng ký không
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
        
        # Xác định luồng xác thực dựa trên dữ liệu nhận được
        if user_data:
            # Đặt các cờ trạng thái về false ban đầu
            self.register_flow = False
            self.reset_password_flow = False
            
            # Xác định luồng đăng ký
            if ('activation_token' in user_data and user_data['activation_token']) or user_data.get('status') == 'pending':
                logger.debug("Xác định luồng xác thực đăng ký tài khoản")
                self.register_flow = True
            
            # Xác định luồng đặt lại mật khẩu
            if (('reset_token' in user_data and user_data['reset_token']) or 
                ('reset_password_token' in user_data and user_data['reset_password_token']) or
                user_data.get('is_resetting_password', False)):
                logger.debug("Xác định luồng xác thực đặt lại mật khẩu")
                self.reset_password_flow = True
                
            # Xác định luồng xác thực thiết bị mới
            if user_data.get('device_verification_required', False):
                logger.debug("Xác định luồng xác thực thiết bị mới")
                # Không cần cờ riêng vì sử dụng thuộc tính device_verification_required
                
            # Kiểm tra mã OTP
            if 'otp_code' not in user_data or not user_data['otp_code']:
                logger.warning("Không tìm thấy otp_code trong user_data")
        
        # Cập nhật tiêu đề form dựa trên luồng xác thực
        if self.reset_password_flow:
            self.setWindowTitle("Xác thực OTP - Đặt lại mật khẩu")
        elif self.register_flow:
            self.setWindowTitle("Xác thực OTP - Đăng ký tài khoản")
        elif user_data and user_data.get('device_verification_required', False):
            self.setWindowTitle("Xác thực OTP - Thiết bị mới")
        else:
            self.setWindowTitle("Xác thực OTP")
            
        # Cập nhật thông báo dựa trên luồng xác thực
        if user_data and 'email' in user_data:
            email = user_data['email']
            if self.reset_password_flow:
                self.info_label.setText(f"Mã xác thực đặt lại mật khẩu đã được gửi đến <b>{email}</b>")
            elif self.register_flow:
                self.info_label.setText(f"Để hoàn tất đăng ký, vui lòng nhập mã xác thực đã được gửi đến <b>{email}</b>")
            elif user_data.get('device_verification_required', False):
                self.info_label.setText(f"Để xác minh thiết bị mới, vui lòng nhập mã xác thực đã được gửi đến <b>{email}</b>")
            else:
                self.info_label.setText(f"Mã xác thực đã được gửi đến <b>{email}</b>")
            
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
            otp_input = OTPLineEdit()
            otp_input.setMaxLength(1)
            otp_input.setAlignment(Qt.AlignCenter)
            otp_input.setFixedWidth(otp_size)
            otp_input.setFixedHeight(otp_size)
            otp_input.setObjectName(f"otp_input_{i+1}")
            otp_input.setStyleSheet(app_style.get_otp_input_style())
            otp_input.set_parent_widget(self, i)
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
        
        # Nếu trống, không làm gì cả
        if not text:
            return
        
        # Xử lý nhập một ký tự
        # Tự động chuyển đến ô tiếp theo khi nhập một chữ số hợp lệ
        if text.isdigit():
            # Nếu không phải ô cuối cùng, chuyển đến ô tiếp theo
            if index < len(self.otp_inputs) - 1:
                self.otp_inputs[index + 1].setFocus()
                self.otp_inputs[index + 1].selectAll()
            
            # Kiểm tra nếu tất cả các ô đã điền đầy đủ
            if index == len(self.otp_inputs) - 1:  # Đang ở ô cuối cùng
                if self.check_all_filled() and not self.is_verifying:
                    # Kích hoạt xác thực ngay lập tức
                    logger.info("Tự động kích hoạt xác thực OTP")
                    QTimer.singleShot(100, self.verify_button.click)
        else:
            # Nếu không phải số, xóa và giữ focus tại ô hiện tại
            self.otp_inputs[index].setText("")
        
        # Cập nhật trạng thái nút xác thực dựa trên việc đã nhập đủ hay chưa
        self.verify_button.setEnabled(self.check_all_filled())
    
    def handle_paste(self, text, index):
        """Xử lý khi paste chuỗi số vào ô OTP"""
        # Lọc chỉ lấy các ký tự số
        digits = ''.join(filter(str.isdigit, text))
        
        # Giới hạn số ký tự theo số ô OTP
        digits = digits[:len(self.otp_inputs)]
        
        # Xóa tất cả các ô trước khi điền
        for input_field in self.otp_inputs:
            input_field.setText("")
        
        # Điền các chữ số vào các ô
        for i, digit in enumerate(digits):
            if i < len(self.otp_inputs):
                self.otp_inputs[i].setText(digit)
        
        # Đặt focus vào ô thích hợp
        if len(digits) < len(self.otp_inputs):
            # Nếu chưa nhập đủ, focus vào ô tiếp theo cần nhập
            self.otp_inputs[len(digits)].setFocus()
            self.otp_inputs[len(digits)].selectAll()
        else:
            # Nếu đã nhập đủ, focus vào ô cuối cùng
            self.otp_inputs[-1].setFocus()
            self.otp_inputs[-1].selectAll()
        
        # Kiểm tra nếu đã nhập đủ - tự động xác thực với độ trễ nhỏ
        if self.check_all_filled() and not self.is_verifying:
            # Kích hoạt xác thực sau một độ trễ nhỏ để tránh double-click
            logger.info("Tự động kích hoạt xác thực OTP sau paste")
            QTimer.singleShot(200, self.verify_button.click)
        
        # Cập nhật trạng thái nút xác thực
        self.verify_button.setEnabled(self.check_all_filled())
    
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
        otp = self.get_entered_otp()
        return len(otp) == 4 and otp.isdigit(), ""
    
    def on_verify_clicked(self):
        """Xử lý khi nhấn nút xác thực"""
        # QUAN TRỌNG: Kiểm tra nếu đang xác thực, không cho phép nhấn lại
        if self.is_verifying:
            logger.warning("[VERIFY] Đang xử lý yêu cầu xác thực, bỏ qua click trùng lặp")
            return
        
        # Đặt trạng thái đang xác thực
        self.is_verifying = True
        logger.info("[VERIFY] === BẮT ĐẦU XÁC THỰC OTP ===")
        
        try:
            # Lấy OTP từ 4 ô nhập
            otp = self.get_entered_otp()
            logger.info(f"[VERIFY] OTP đã nhập: '{otp}'")
            
            # Kiểm tra OTP có đủ 4 chữ số không
            if len(otp) != 4 or not otp.isdigit():
                logger.error(f"[VERIFY] OTP không hợp lệ: {otp}")
                self.show_error_dialog("Mã xác thực không hợp lệ", f"Vui lòng nhập đủ 4 chữ số OTP")
                self.is_verifying = False
                return
            
            # Kiểm tra OTP với mã lưu trữ trong data người dùng
            stored_otp = self.user_data.get('otp_code')
            logger.info(f"[VERIFY] OTP lưu trữ: '{stored_otp}'")
            logger.info(f"[VERIFY] So sánh: {otp} == {stored_otp} -> {otp == stored_otp}")
            
            if not stored_otp:
                logger.error(f"[VERIFY] KHÔNG TÌM THẤY OTP TRONG USER_DATA: {self.user_data}")
                self.show_error_dialog("Lỗi xác thực", "Không tìm thấy mã OTP để xác thực. Vui lòng thử lại!")
                self.is_verifying = False
                return
            
            if otp != stored_otp:
                logger.warning(f"[VERIFY] Mã OTP không khớp: nhập='{otp}', lưu='{stored_otp}'")
                self.show_error_dialog("Mã xác thực không đúng", "Vui lòng kiểm tra và thử lại!")
                self.is_verifying = False
                return
            
            logger.info(f"[VERIFY] OTP HỢP LỆ: '{otp}'")
            
            # Reset và làm sạch trạng thái hiển thị lỗi
            self.error_label.setText("")
            self.error_label.setVisible(False)
            for input_field in self.otp_inputs:
                input_field.setStyleSheet(app_style.get_otp_input_style())
            
            # Xác định và xử lý luồng xác thực
            
            # 1. Luồng đặt lại mật khẩu
            if self.reset_password_flow:
                logger.info("[VERIFY] Xác thực OTP cho quá trình đặt lại mật khẩu")
                self.verify_for_reset_password()
                self.is_verifying = False
                return
                
            # 2. Luồng xác thực thiết bị mới
            if self.user_data.get('device_verification_required', False):
                logger.info("[VERIFY] Xác thực OTP cho thiết bị mới")
                self.verify_device()
                self.is_verifying = False
                return
                
            # 3. Luồng đăng ký tài khoản
            if self.register_flow or self.user_data.get('status') == 'pending':
                logger.info("[VERIFY] Xác thực OTP cho tài khoản đăng ký mới")
                self.verify_for_registration()
                self.is_verifying = False
                return
                
            # Mặc định: xác thực OTP thông thường
            logger.info("[VERIFY] Xác thực OTP thông thường")
            verification_result = self.supabase.verify_otp(otp, self.user_data)
            logger.info(f"[VERIFY] Kết quả xác thực: {verification_result}")
            
            if verification_result:
                # Cập nhật thông tin người dùng
                updated_user = self.supabase.user._get_user_by_id(self.user_data.get('id'))
                logger.info(f"[VERIFY] Thông tin người dùng sau xác thực: {updated_user}")
                
                # Làm sạch dữ liệu OTP trước khi emit signal
                cleaned_user = self.clean_otp_data(updated_user or self.user_data)
                logger.info("[VERIFY] Đã làm sạch dữ liệu người dùng trước khi emit signal")
                
                # Phát signal xác thực thành công
                self.verification_completed.emit(cleaned_user)
                logger.info("[VERIFY] Đã phát signal verification_completed")
                
                logger.info("[VERIFY] Xác thực OTP thành công")
            else:
                logger.error("[VERIFY] Xác thực không thành công với server")
                self.show_error_dialog("Lỗi xác thực", "Xác thực không thành công. Vui lòng thử lại!")
                
        except Exception as e:
            logger.exception(f"[VERIFY] Lỗi khi xác thực OTP: {str(e)}")
            self.show_error_dialog("Lỗi", f"Đã xảy ra lỗi: {str(e)}")
        finally:
            # Reset trạng thái đang xác thực
            self.is_verifying = False
            logger.info("[VERIFY] === KẾT THÚC XÁC THỰC OTP ===")
    
    def verify_for_registration(self):
        """Xác thực OTP cho luồng đăng ký tài khoản"""
        try:
            logger.info("[REGISTER] Đang xác thực OTP cho luồng đăng ký tài khoản")
            
            # Thông tin người dùng cần thiết
            user_id = self.user_data.get('id')
            activation_token = self.user_data.get('activation_token')
            logger.info(f"[REGISTER] user_id={user_id}, activation_token={activation_token[:8] if activation_token else None}...")
            
            if not user_id or not activation_token:
                logger.error("[REGISTER] Thiếu thông tin user_id hoặc activation_token")
                self.show_error_dialog("Lỗi xác thực", "Thiếu thông tin xác thực tài khoản!")
                return
                
            # Xác thực tài khoản
            logger.info(f"[REGISTER] Gọi API verify_account với user_id={user_id}")
            verify_result = self.supabase.verify_account(user_id, activation_token)
            logger.info(f"[REGISTER] Kết quả xác thực tài khoản: {verify_result}")
            
            if verify_result:
                logger.info("[REGISTER] Xác thực tài khoản thành công")
                
                # Lấy thông tin người dùng đã cập nhật
                updated_user = self.supabase.user._get_user_by_id(user_id)
                logger.info(f"[REGISTER] Thông tin người dùng sau xác thực: {updated_user}")
                
                if not updated_user:
                    logger.error("[REGISTER] Không thể lấy thông tin người dùng sau khi xác thực")
                    self.show_error_dialog("Lỗi", "Không thể lấy thông tin người dùng sau khi xác thực")
                    return
                    
                # Thêm mật khẩu để đăng nhập tự động nếu có
                if 'password' in self.user_data:
                    updated_user['password'] = self.user_data['password']
                    logger.info("[REGISTER] Đã thêm mật khẩu vào thông tin người dùng để đăng nhập tự động")
                
                # Làm sạch dữ liệu OTP
                cleaned_user = self.clean_otp_data(updated_user)
                logger.info("[REGISTER] Đã làm sạch dữ liệu OTP")
                
                # Đánh dấu luồng đăng ký đã hoàn thành
                self.register_flow = False
                
                # Phát signal xác thực thành công
                logger.info("[REGISTER] Phát signal verification_completed")
                self.verification_completed.emit(cleaned_user)
                
                # Đăng nhập tự động nếu có mật khẩu
                if 'password' in cleaned_user and cleaned_user.get('email'):
                    try:
                        logger.info(f"[REGISTER] Thực hiện đăng nhập tự động với email {cleaned_user['email']}")
                        login_result = self.supabase.login(cleaned_user['email'], cleaned_user['password'])
                        if login_result:
                            logger.info("[REGISTER] Đăng nhập tự động thành công sau khi xác thực tài khoản")
                        else:
                            logger.warning("[REGISTER] Đăng nhập tự động thất bại sau khi xác thực tài khoản")
                            # Chuyển về form đăng nhập
                            self.switch_form.emit(FormState.LOGIN)
                    except Exception as e:
                        logger.error(f"[REGISTER] Lỗi khi đăng nhập tự động: {str(e)}")
                        # Chuyển về form đăng nhập
                        self.switch_form.emit(FormState.LOGIN)
                else:
                    # Chuyển về form đăng nhập
                    logger.info("[REGISTER] Chuyển về form đăng nhập")
                    self.switch_form.emit(FormState.LOGIN)
            else:
                logger.error("[REGISTER] Xác thực tài khoản thất bại")
                self.show_error_dialog("Lỗi", "Xác thực tài khoản thất bại!")
                
        except Exception as e:
            logger.exception(f"[REGISTER] Lỗi khi xác thực tài khoản: {str(e)}")
            self.show_error_dialog("Lỗi", f"Đã xảy ra lỗi: {str(e)}")
    
    def verify_device(self):
        """Xác thực thiết bị mới với OTP"""
        try:
            logger.info("[DEVICE] Đang xác thực OTP cho thiết bị mới")
            
            if not self.user_data:
                logger.error("[DEVICE] Không có thông tin người dùng để xác thực thiết bị")
                self.show_error_dialog("Lỗi xác thực", "Không có thông tin người dùng để xác thực thiết bị!")
                return
            
            # Gọi API xác thực thiết bị
            otp = self.get_entered_otp()
            logger.info(f"[DEVICE] Gọi API xác thực thiết bị với OTP: {otp}")
            result = self.supabase.otp.verify_device(otp, self.user_data)
            logger.info(f"[DEVICE] Kết quả xác thực thiết bị: {result}")
            
            if result:
                # Cập nhật thông tin người dùng
                updated_user = self.supabase.user._get_user_by_id(self.user_data.get('id'))
                logger.info(f"[DEVICE] Thông tin người dùng sau xác thực: {updated_user}")
                
                # Làm sạch dữ liệu OTP
                cleaned_user = self.clean_otp_data(updated_user or self.user_data)
                logger.info("[DEVICE] Đã làm sạch dữ liệu OTP")
                
                # Reset các biến trạng thái flow
                self.register_flow = False
                self.reset_password_flow = False
                
                # Phát signal xác thực thành công
                logger.info("[DEVICE] Phát signal verification_completed")
                self.verification_completed.emit(cleaned_user)
                logger.info("[DEVICE] Xác thực thiết bị thành công")
                
                # Không cần chuyển về form đăng nhập, đã đăng nhập rồi
                # Flow tự động tiếp tục sau khi verification_completed được xử lý
            else:
                logger.error("[DEVICE] Xác thực thiết bị thất bại")
                self.show_error_dialog("Lỗi xác thực", "Xác thực thiết bị không thành công. Vui lòng thử lại!")
            
        except Exception as e:
            logger.exception(f"[DEVICE] Lỗi khi xác thực thiết bị: {str(e)}")
            self.show_error_dialog("Lỗi xác thực", f"Đã xảy ra lỗi: {str(e)}")
    
    def verify_for_reset_password(self):
        """Xác thực OTP cho luồng đặt lại mật khẩu"""
        try:
            logger.info("[RESET] Đang xác thực OTP cho luồng đặt lại mật khẩu")
            
            if not self.user_data:
                logger.error("[RESET] Không có thông tin người dùng để xác thực")
                self.show_error_dialog("Lỗi xác thực", "Không có thông tin người dùng để xác thực!")
                return
            
            logger.debug(f"[RESET] Thông tin người dùng: {self.user_data.get('email', '')}")
            
            # Xác thực OTP thành công cho quá trình đặt lại mật khẩu
            logger.info("[RESET] Mã OTP hợp lệ, xác thực thành công cho luồng đặt lại mật khẩu")
            
            # Làm sạch dữ liệu OTP
            cleaned_user = self.clean_otp_data(self.user_data)
            logger.info("[RESET] Đã làm sạch dữ liệu OTP")
            
            # Lưu lại reset_password_flow để hệ thống biết cần điều hướng đến form reset password
            # nhưng reset register_flow trước khi emit signal
            self.register_flow = False
            
            # Phát signal để form chứa biết đã xác thực thành công
            logger.info("[RESET] Phát signal verification_completed")
            self.verification_completed.emit(cleaned_user)
            logger.debug("[RESET] Đã phát signal verification_completed")
            
            # Sau khi emit signal, chuyển sang form đặt lại mật khẩu
            from form_base import FormState
            logger.info("[RESET] Chuyển sang form đặt lại mật khẩu")
            self.switch_form.emit(FormState.RESET_PASSWORD)
            logger.info("[RESET] Đã chuyển sang form đặt lại mật khẩu")
            
        except Exception as e:
            logger.exception(f"[RESET] Lỗi khi xác thực OTP cho đặt lại mật khẩu: {str(e)}")
            self.show_error_dialog("Lỗi xác thực", f"Đã xảy ra lỗi: {str(e)}")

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
        otp = self.get_entered_otp()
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

    def on_back_clicked(self):
        """Xử lý khi nhấn nút "Quay lại"."""
        # Lưu trạng thái hiện tại
        was_reset_flow = self.reset_password_flow
        was_register_flow = self.register_flow
        
        # Luôn quay lại trang quên mật khẩu nếu đang trong luồng reset password
        if self.reset_password_flow:
            self.switch_form.emit(FormState.FORGOT_PASSWORD)
        # Luôn quay lại trang đăng ký nếu đang trong luồng đăng ký
        elif self.register_flow:
            self.switch_form.emit(FormState.REGISTER)
        else:
            self.switch_form.emit(FormState.LOGIN)
            
        # Reset các biến trạng thái sau khi đã chuyển form
        if was_reset_flow:
            self.reset_password_flow = False
        if was_register_flow:
            self.register_flow = False
            
        # Xóa nội dung các ô nhập OTP khi chuyển trang
        self.clear_otp_fields()

    def clear_otp_fields(self):
        """Xóa nội dung các ô nhập OTP"""
        for input_field in self.otp_inputs:
            input_field.clear()
            
    def get_entered_otp(self):
        """
        Lấy mã OTP mà người dùng đã nhập từ các ô input.
        """
        return ''.join(field.text() for field in self.otp_inputs).strip()

    def show_error_dialog(self, title, message, button_text="OK"):
        """Hiển thị dialog lỗi với nút OK"""
        # Tạo dialog bằng phương thức từ lớp cha
        dialog = self.create_error_dialog(self, title, message, button_text)
        
        # Hiển thị dialog
        dialog.exec_()
        
        # Focus vào ô đầu tiên sau khi dialog đóng
        QTimer.singleShot(100, self.focus_first_input)

    def hideEvent(self, event):
        """Xử lý khi form bị ẩn"""
        super().hideEvent(event)
        # Xóa nội dung các ô nhập OTP khi form bị ẩn
        self.clear_otp_fields() 

    def clean_otp_data(self, user_data):
        """
        Xóa mã OTP khỏi dữ liệu người dùng để tránh hiển thị popup xác thực sau khi đã xác thực thành công
        """
        if not user_data:
            return user_data
            
        # Tạo bản sao để không ảnh hưởng đến dữ liệu gốc
        cleaned_data = user_data.copy() if isinstance(user_data, dict) else user_data
        
        # Xóa các trường liên quan đến OTP
        if isinstance(cleaned_data, dict):
            if 'otp_code' in cleaned_data:
                logger.info("[CLEAN] Đã xóa otp_code khỏi dữ liệu người dùng")
                del cleaned_data['otp_code']
                
            # Đánh dấu đã xác thực OTP
            cleaned_data['otp_verified'] = True
            
            # Xóa cờ đánh dấu yêu cầu xác thực OTP
            if 'device_verification_required' in cleaned_data:
                logger.info("[CLEAN] Đã xóa device_verification_required khỏi dữ liệu người dùng")
                del cleaned_data['device_verification_required']
        
        return cleaned_data 