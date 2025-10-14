"""
Module for the profile OTP verification form.
This form is shown when the user updates their email or password and needs to verify their identity.
"""
from PyQt5.QtWidgets import (
    QWidget, QVBoxLayout, QHBoxLayout, QLabel, QPushButton,
    QLineEdit, QSpacerItem, QSizePolicy, QMessageBox, QGroupBox
)
from PyQt5.QtCore import Qt, QTimer, pyqtSignal, QEvent, pyqtSlot
from PyQt5.QtGui import QCursor, QKeyEvent

import re
import logging

import app_style
from form_base import BaseForm
from loading_overlay import LoadingOverlay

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

class FormProfileOTPWidget(BaseForm):
    """Form for OTP verification when updating profile information."""
    
    verification_completed = pyqtSignal(dict)  # Signal khi xác thực thành công (nhận dict thông tin)
    verification_failed = pyqtSignal(str)  # Signal khi xác thực thất bại
    switch_to_edit_profile = pyqtSignal()
    status_message = pyqtSignal(str, str)
    switch_to_profile = pyqtSignal()
    switch_to_dashboard = pyqtSignal()
    
    # Định nghĩa hằng số
    OTP_LENGTH = 4
    
    def __init__(self, parent=None, config=None, supabase_client=None):
        super().__init__(parent, config, supabase_client)
        self.user_data = None
        self.update_data = None
        self.otp_code = None
        self.countdown_timer = None
        self.remaining_time = 60  # 60 seconds wait between resends
        self.is_verifying = False  # Flag to indicate verification in progress
        
        # Initialize loading overlay
        self.loading_overlay = LoadingOverlay(self)
        
        # Set up UI after initializing loading_overlay
        self.setup_ui()
        
    def setup_ui(self):
        """Set up the user interface."""
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 10, 20, 20)
        layout.setSpacing(20)
        
        # Form container
        form_container = QGroupBox("Xác thực mã OTP")
        self.set_groupbox_style(form_container)
        
        # Thiết lập kích thước cố định chứ không phải tối thiểu
        custom_width = app_style.get_form_min_width() + 80  # Tăng thêm 80px
        form_container.setFixedWidth(custom_width)
        
        group_layout = QVBoxLayout(form_container)
        group_layout.setContentsMargins(20, 30, 20, 20)
        group_layout.setSpacing(20)
        
        # Title and description
        title_label = QLabel("Xác thực thay đổi thông tin")
        title_label.setStyleSheet(f"font-weight: bold; color: {app_style.TEXT_COLOR}; font-size: 14px;")
        title_label.setAlignment(Qt.AlignCenter)
        group_layout.addWidget(title_label)
        
        # Description
        self.description_label = QLabel("Chúng tôi đã gửi mã xác thực đến email của bạn.\nVui lòng nhập mã OTP để hoàn tất quá trình cập nhật thông tin.")
        self.description_label.setStyleSheet(f"color: {app_style.TEXT_COLOR};")
        self.description_label.setAlignment(Qt.AlignCenter)
        self.description_label.setWordWrap(True)
        group_layout.addWidget(self.description_label)
        
        # Error message
        self.error_label = QLabel("")
        self.error_label.setStyleSheet(app_style.get_error_style())
        self.error_label.setAlignment(Qt.AlignCenter)
        self.error_label.setVisible(False)
        group_layout.addWidget(self.error_label)
        
        # OTP input container
        otp_layout = QHBoxLayout()
        otp_layout.setAlignment(Qt.AlignCenter)
        otp_layout.setSpacing(10)
        
        # Get OTP input size from app_style
        otp_size = app_style.get_otp_input_size()  # Or use a fixed value: 50
        
        # Create separate OTP input fields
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
        
        # Connect events to OTP input fields
        self.setup_otp_inputs()
        
        # Verify container
        verify_container = QHBoxLayout()
        verify_container.setAlignment(Qt.AlignCenter)
        
        self.verify_button = QPushButton("Xác thực")
        self.verify_button.setFixedWidth(120)
        self.verify_button.setFixedHeight(app_style.BUTTON_HEIGHT)
        self.verify_button.setStyleSheet(app_style.get_button_stylesheet())
        self.verify_button.clicked.connect(self.on_verify_clicked)
        self.verify_button.setEnabled(False)  # Disable ban đầu
        verify_container.addWidget(self.verify_button)
        
        group_layout.addLayout(verify_container)
        
        # Links container
        links_container = QHBoxLayout()
        links_container.setContentsMargins(0, 0, 0, 0)
        
        # Container to hold both buttons
        links_inner_container = QWidget()
        links_inner_container.setFixedWidth(app_style.get_input_width())  # Same size as input
        links_inner_layout = QHBoxLayout(links_inner_container)
        links_inner_layout.setContentsMargins(0, 0, 0, 0)
        links_inner_layout.setSpacing(0)
        
        # Back button (left)
        self.back_button = QPushButton("Quay lại")
        self.back_button.setFlat(True)
        self.back_button.setCursor(QCursor(Qt.PointingHandCursor))
        self.back_button.setStyleSheet(app_style.get_link_stylesheet())
        self.back_button.clicked.connect(self.on_back_clicked)
        links_inner_layout.addWidget(self.back_button, 0, Qt.AlignLeft)
        
        # Spacer to push send button to the right
        links_inner_layout.addStretch()
        
        # Send button (right)
        self.resend_button = QPushButton("Gửi lại mã")
        self.resend_button.setFlat(True)
        self.resend_button.setCursor(QCursor(Qt.PointingHandCursor))
        self.resend_button.setStyleSheet(app_style.get_link_stylesheet())
        self.resend_button.clicked.connect(self.on_resend_clicked)
        self.resend_button.setEnabled(False)  # Vô hiệu hóa ban đầu
        links_inner_layout.addWidget(self.resend_button, 0, Qt.AlignRight)
        
        # Countdown label
        self.countdown_label = QLabel("")
        self.countdown_label.setStyleSheet(f"color: {app_style.TEXT_COLOR};")
        links_inner_layout.addWidget(self.countdown_label, 0, Qt.AlignRight)
        
        # Add container to main layout with centered alignment
        links_container.setAlignment(Qt.AlignCenter)
        links_container.addWidget(links_inner_container)
        
        group_layout.addLayout(links_container)
        
        # Add stretch to push content up
        group_layout.addStretch(1)
        
        # Add form to main layout
        layout.addWidget(form_container)
        
    def setup_otp_inputs(self):
        """Set up events for OTP input fields"""
        for i, input_field in enumerate(self.otp_inputs):
            # Handle when a character is entered into an OTP field
            input_field.textChanged.connect(lambda text, idx=i: self.handle_text_changed(text, idx))
            
            # Add focus handling
            input_field.focusInEvent = lambda event, idx=i: self.handle_focus_in(event, idx)
    
    def handle_focus_in(self, event, index):
        """Handle when an OTP field gets focus"""
        # Call original method
        QLineEdit.focusInEvent(self.otp_inputs[index], event)
        
        # Select all text in the field when focusing
        self.otp_inputs[index].selectAll()
    
    def handle_text_changed(self, text, index):
        """Xử lý khi nội dung OTP thay đổi"""
        # Strip whitespace if any
        text = text.strip()
        
        # Clear error message and restore styles of fields when user re-enters
        self.error_label.setText("")
        self.error_label.setVisible(False)
        
        for input_field in self.otp_inputs:
            input_field.setStyleSheet(app_style.get_otp_input_style())
        
        # Check if this is a paste operation with multiple characters
        if len(text) > 1:
            self.handle_paste(text, index)
            return
            
        # If empty, do nothing
        if not text:
            return
            
        # Handle single character input
        # Auto-advance to next input when a valid digit is entered
        if text.isdigit():
            # If this is not the last input, move to next
            if index < len(self.otp_inputs) - 1:
                self.otp_inputs[index + 1].setFocus()
                self.otp_inputs[index + 1].selectAll()
            
            # Kiểm tra nếu tất cả các ô đã điền đầy đủ
            if index == len(self.otp_inputs) - 1:  # Đang ở ô cuối cùng
                if self.check_all_filled():
                    # Kích hoạt xác thực ngay lập tức
                    logger.info("Tự động kích hoạt xác thực OTP")
                    QTimer.singleShot(100, self.verify_button.click)
        else:
            # Not a digit, clear and stay in this field
            self.otp_inputs[index].setText("")
        
        # Enable/disable verify button based on completeness
        self.verify_button.setEnabled(self.check_all_filled())
    
    def handle_paste(self, text, index):
        """Handle when user pastes text into OTP field"""
        # Strip all non-digits
        digits = ''.join(filter(str.isdigit, text))
        
        # Only use first 4 digits or fewer
        digits = digits[:4]
        
        # Clear all fields first
        for input_field in self.otp_inputs:
            input_field.setText("")
        
        # Fill in available digits
        for i, digit in enumerate(digits):
            if i < len(self.otp_inputs):
                self.otp_inputs[i].setText(digit)
        
        # Set focus to appropriate field
        if len(digits) < len(self.otp_inputs):
            # If we have fewer than 4 digits, focus the next empty field
            self.otp_inputs[len(digits)].setFocus()
            self.otp_inputs[len(digits)].selectAll()
        else:
            # If we have filled all fields, focus the last one
            self.otp_inputs[-1].setFocus()
            self.otp_inputs[-1].selectAll()
            
        # Kiểm tra nếu đã nhập đủ - tự động xác thực với độ trễ nhỏ
        if self.check_all_filled():
            # Kích hoạt xác thực sau một độ trễ nhỏ để tránh double-click
            logger.info("Tự động kích hoạt xác thực OTP sau paste")
            QTimer.singleShot(200, self.verify_button.click)
                
        # Enable/disable verify button based on completeness
        self.verify_button.setEnabled(self.check_all_filled())
    
    def check_all_filled(self):
        """Check if all OTP fields are filled"""
        otp = self.get_entered_otp()
        return len(otp) == 4 and otp.isdigit()
    
    def show_error(self, message):
        """Show error message and highlight OTP fields"""
        self.error_label.setText(message)
        self.error_label.setVisible(True)
        
        # Highlight OTP fields by changing style
        error_style = app_style.get_otp_input_error_style()
        for input_field in self.otp_inputs:
            input_field.setStyleSheet(error_style)
    
    def focus_first_input(self):
        """Set focus to the first field"""
        if self.otp_inputs and len(self.otp_inputs) > 0:
            self.otp_inputs[0].setFocus()
            self.otp_inputs[0].selectAll()
            
    def showEvent(self, event):
        """Handle when form is shown"""
        super().showEvent(event)
        # Ensure UI is rendered before focusing
        QTimer.singleShot(100, self.focus_first_input)
        
    @pyqtSlot()
    def on_verify_clicked(self):
        """
        Handle OTP verification button click.
        Validates the OTP input and sends verification request.
        """
        logger.info("[VERIFY] Verify button clicked")
        
        # Hide any previous error messages
        self.hide_error()
        
        # Get the entered OTP
        otp_code = self.get_entered_otp()
        
        # Check if all 4 digits are entered
        if len(otp_code) != self.OTP_LENGTH or not otp_code.isdigit():
            logger.error(f"[VERIFY] Chưa nhập đủ {self.OTP_LENGTH} số OTP")
            self.error_label.setText(f"Vui lòng nhập đủ {self.OTP_LENGTH} số OTP")
            self.error_label.setVisible(True)
            return
        
        # Disable verify button and show loading state
        self.setVerifyButtonEnabled(False)
        self.show_loading("Đang xác thực mã OTP...")
        
        # Lưu trữ OTP vào user_data nếu chưa có
        # Một số trường hợp OTP từ server
        if 'otp_code' not in self.user_data and otp_code:
            self.user_data['otp_code'] = otp_code
        
        # Get update type from user data
        update_type = self.user_data.get('update_type', 'unknown')
        logger.info(f"[VERIFY] Processing {update_type} verification")
        
        try:
            # Prepare request data based on update type
            request_data = {
                'otp': otp_code,
                'user_id': self.user_data.get('user_id', '')
            }
            
            if update_type == 'email':
                request_data['new_email'] = self.user_data.get('new_email', '')
            elif update_type == 'phone':
                request_data['phone'] = self.user_data.get('phone', '')
            elif update_type == 'profile':
                request_data['email'] = self.user_data.get('email', '')
            
            # Sử dụng phương thức handle_verification chung
            # nếu có OTP trong user_data
            if 'otp_code' in self.user_data and self.user_data['otp_code']:
                verification_result = self.handle_verification()
                if verification_result:
                    logger.info("[VERIFY] Local OTP verification successful")
                    return
            
            # Nếu không, sử dụng verify_otp từ server
            verification_result = self.supabase.verify_otp(
                otp_code, 
                {'id': request_data['user_id']}
            )
            
            if verification_result:
                self.on_verify_success(verification_result)
            else:
                self.on_verify_error("Mã xác thực không đúng. Vui lòng thử lại!")
            
        except Exception as e:
            logger.error(f"Error preparing verification request: {str(e)}")
            self.show_error(f"Có lỗi xảy ra: {str(e)}")
            self.hide_loading()
            self.setVerifyButtonEnabled(True)
        
    def on_resend_clicked(self):
        """
        Xử lý khi người dùng nhấn nút gửi lại mã OTP.
        """
        logger.info("Đang gửi lại mã OTP")
        self.show_loading("Đang gửi lại mã...")
        
        try:
            # Lấy thông tin người dùng
            user_id = self.user_data.get('user_id', '')
            update_type = self.user_data.get('update_type', 'unknown')
            
            if not user_id:
                raise ValueError("Không tìm thấy thông tin người dùng")
            
            # Gửi lại OTP dựa trên loại cập nhật
            result = False
            
            if update_type == 'email':
                # Gửi OTP đến email mới
                new_email = self.user_data.get('new_email', '')
                if new_email:
                    otp_code = self.supabase.otp.generate_otp()
                    self.supabase.otp.save_otp_to_user(user_id, otp_code)
                    
                    from email_sender import send_verification_otp
                    user_name = self.user_data.get('full_name', '')
                    result = send_verification_otp(new_email, user_name, otp_code)
                    logger.info(f"Đã gửi lại OTP đến email mới: {new_email}")
            else:
                # Sử dụng phương thức resend_otp thông thường
                result = self.supabase.resend_otp({'id': user_id})
                logger.info(f"Đã gửi lại OTP cho user_id: {user_id}")
            
            if result:
                # Gửi lại OTP thành công
                self.hide_loading()
                self.status_message.emit("success", "Đã gửi lại mã xác thực!")
                
                # Bắt đầu đếm ngược
                self.start_countdown()
                
                # Xóa các ô OTP hiện tại
                self.clear_otp_fields()
            else:
                # Gửi lại OTP thất bại
                self.hide_loading()
                error_msg = "Không thể gửi lại mã xác thực. Vui lòng thử lại sau!"
                self.status_message.emit("error", error_msg)
                self.show_error(error_msg)
        except Exception as e:
            logger.exception(f"Lỗi khi gửi lại OTP: {str(e)}")
            self.hide_loading()
            error_msg = f"Lỗi khi gửi lại mã: {str(e)}"
            self.status_message.emit("error", error_msg)
            self.show_error(error_msg)
        
    def clear_otp_fields(self):
        """Clear OTP field contents"""
        for input_field in self.otp_inputs:
            input_field.clear()
        self.focus_first_input()
        
    def on_back_clicked(self):
        """Handle when user clicks back button"""
        logger.info("Returning to edit profile form")
        self.stop_timer()
        self.clear_otp_fields()
        self.switch_to_edit_profile.emit()
        
    def set_verification_data(self, data):
        """
        Set the verification data needed for OTP verification.
        
        Args:
            data (dict): Data needed for verification including update_type, email, etc.
        """
        logger.debug(f"Set verification data: {data}")
        
        # Save data for verification process
        self.user_data = data
        
        # Determine update type from data
        update_type = data.get('update_type', 'unknown')
        
        # Update window title and display information based on update type
        if update_type == 'email':
            self.setWindowTitle("Xác thực OTP - Thay đổi email")
            email = data.get('new_email', '')
            self.description_label.setText(f"Mã xác thực đã được gửi đến <b>{email}</b>.\nVui lòng kiểm tra và nhập mã OTP bên dưới.")
        elif update_type == 'phone':
            self.setWindowTitle("Xác thực OTP - Thay đổi số điện thoại")
            phone = data.get('phone', '')
            self.description_label.setText(f"Mã xác thực đã được gửi đến số điện thoại <b>{phone}</b>.\nVui lòng kiểm tra và nhập mã OTP bên dưới.")
        elif update_type == 'profile':
            self.setWindowTitle("Xác thực OTP - Cập nhật hồ sơ")
            email = data.get('email', '')
            self.description_label.setText(f"Mã xác thực đã được gửi đến <b>{email}</b>.\nVui lòng kiểm tra và nhập mã OTP bên dưới.")
        else:
            self.setWindowTitle("Xác thực OTP")
            email = data.get('email', '')
            if email:
                self.description_label.setText(f"Mã xác thực đã được gửi đến <b>{email}</b>.\nVui lòng kiểm tra và nhập mã OTP bên dưới.")
            else:
                self.description_label.setText("Vui lòng nhập mã OTP đã được gửi đến thiết bị của bạn.")
        
        # Clear OTP input fields
        self.clear_otp_fields()
        
        # Focus on the first input field
        self.focus_first_input()
        
        # Start countdown timer
        self.start_countdown()
        
    def start_countdown(self):
        """Start countdown"""
        self.remaining_time = 60  # 60 seconds
        self.update_countdown_label()
        
        # Disable send button
        self.resend_button.setEnabled(False)
        
        # Create timer if not already created
        if not self.countdown_timer:
            self.countdown_timer = QTimer(self)
            self.countdown_timer.timeout.connect(self.update_countdown)
            
        # Start timer
        self.countdown_timer.start(1000)  # 1 second interval
        
    def update_countdown(self):
        """Update countdown"""
        self.remaining_time -= 1
        self.update_countdown_label()
        
        if self.remaining_time <= 0:
            # Stop timer
            self.countdown_timer.stop()
            # Trigger send button
            self.resend_button.setEnabled(True)
            # Hide countdown label
            self.countdown_label.setText("")
            
    def update_countdown_label(self):
        """Update countdown display"""
        if self.remaining_time > 0:
            self.countdown_label.setText(f"({self.remaining_time}s)")
            # Disable send button
            self.resend_button.setEnabled(False)
        else:
            self.countdown_label.setText("")
            # Trigger send button
            self.resend_button.setEnabled(True)
            
    def show_error_dialog(self, title, message):
        """Show error dialog"""
        dialog = self.create_error_dialog(self, title, message)
        dialog.exec_()
        
    def show_message_dialog(self, title, message):
        """Show notification dialog"""
        dialog = self.create_error_dialog(self, title, message, "OK")
        dialog.exec_()
        
    def stop_timer(self):
        """Stop countdown"""
        if self.countdown_timer and self.countdown_timer.isActive():
            self.countdown_timer.stop()
        logger.debug("Stopped OTP countdown")

    def handle_verification(self):
        """
        Process OTP verification when user completes input.
        Validates OTP and emits verification_completed signal with result.
        """
        logger.info("Starting OTP verification process")
        
        # Get entered OTP
        otp_code = self.get_entered_otp()
        
        # Kiểm tra độ dài OTP
        if len(otp_code) != self.OTP_LENGTH or not otp_code.isdigit():
            logger.error(f"[VERIFY] OTP không hợp lệ: {otp_code}")
            self.show_error(f"Vui lòng nhập đủ {self.OTP_LENGTH} chữ số OTP")
            return False
        
        # Get update type from user_data
        update_type = self.user_data.get('update_type', 'unknown')
        logger.debug(f"Processing verification for update_type: {update_type}")
        
        # Kiểm tra OTP với mã lưu trữ
        stored_otp = self.user_data.get('otp_code')
        if not stored_otp:
            logger.error(f"[VERIFY] Không tìm thấy OTP trong dữ liệu: {self.user_data}")
            self.show_error("Không tìm thấy mã OTP để xác thực")
            return False
            
        if otp_code != stored_otp:
            logger.warning(f"[VERIFY] Mã OTP không khớp: nhập='{otp_code}', lưu='{stored_otp}'")
            self.show_error("Mã xác thực không chính xác")
            return False
        
        logger.info(f"[VERIFY] OTP hợp lệ: {otp_code}")
        
        try:
            # Prepare verification data
            verification_data = {
                'otp_code': otp_code,
                'update_type': update_type
            }
            
            # Add additional data based on update type
            if update_type == 'email':
                verification_data['new_email'] = self.user_data.get('new_email', '')
                verification_data['user_id'] = self.user_data.get('user_id', '')
            elif update_type == 'phone':
                verification_data['phone'] = self.user_data.get('phone', '')
                verification_data['user_id'] = self.user_data.get('user_id', '')
            elif update_type == 'profile':
                verification_data['email'] = self.user_data.get('email', '')
                verification_data['user_id'] = self.user_data.get('user_id', '')
                verification_data['profile_data'] = self.user_data.get('profile_data', {})
                
            # Làm sạch dữ liệu OTP trước khi emit signal
            clean_verification_data = self.clean_otp_data(verification_data)
            logger.info("[CLEAN] Đã làm sạch dữ liệu trước khi emit signal")
                
            # Show loading indicator
            self.show_loading("Đang xác thực mã OTP...")
            
            # Emit signal with verification data
            self.verification_completed.emit(clean_verification_data)
            
            return True
            
        except Exception as e:
            logger.error(f"Error during OTP verification: {str(e)}")
            self.show_error(f"Lỗi xác thực: {str(e)}")
            
            # Chuẩn bị dữ liệu lỗi
            error_data = {
                "error": str(e), 
                "update_type": update_type,
                "success": False
            }
            
            # Emit signal với dữ liệu lỗi
            self.verification_failed.emit(str(e))
            self.hide_loading()
            return False

    def on_verify_error(self, error):
        """
        Handle OTP verification error response.
        """
        logger.error(f"OTP verification failed: {error}")
        self.hide_loading()
        self.setVerifyButtonEnabled(True)
        
        # Hiển thị thông báo lỗi
        error_message = "Xác thực thất bại"
        if isinstance(error, str):
            error_message = error
        
        self.show_error(error_message)
        
        # Phát tín hiệu lỗi nếu cần
        self.verification_failed.emit(error_message)
        
        # Hiển thị thông báo trạng thái
        self.status_message.emit("error", error_message)

    def on_verify_success(self, response):
        """
        Handle successful OTP verification response.
        """
        logger.info("OTP verification successful")
        self.hide_loading()
        
        # Process response based on update type
        update_type = self.user_data.get('update_type', 'unknown')
        
        try:
            # Thực hiện cập nhật dữ liệu nếu cần
            user_id = self.user_data.get('user_id', '')
            update_result = None
            
            if update_type == 'email':
                new_email = self.user_data.get('new_email', '')
                if new_email:
                    # Cập nhật email mới
                    update_result = self.supabase.update_profile(user_id, {'email': new_email})
                    logger.info(f"Email updated to: {new_email}")
                    
            elif update_type == 'phone':
                phone = self.user_data.get('phone', '')
                if phone:
                    # Cập nhật số điện thoại
                    update_result = self.supabase.update_profile(user_id, {'phone': phone})
                    logger.info(f"Phone updated to: {phone}")
                    
            elif update_type == 'profile':
                profile_data = self.user_data.get('profile_data', {})
                if profile_data:
                    # Cập nhật thông tin hồ sơ
                    update_result = self.supabase.update_profile(user_id, profile_data)
                    logger.info("Profile updated successfully")
            
            # Làm sạch dữ liệu OTP trước khi emit signal
            clean_user_data = self.clean_otp_data(self.user_data)
            logger.info("[CLEAN] Đã làm sạch dữ liệu người dùng trước khi emit signal")
            
            # Phát tín hiệu thành công
            verification_data = {
                'update_type': update_type,
                'user_data': clean_user_data
            }
            
            if update_result:
                verification_data['update_result'] = update_result
            
            self.verification_completed.emit(verification_data)
            
            # Hiển thị thông báo trạng thái
            success_message = "Xác thực thành công"
            if update_type == 'email':
                success_message = "Email đã được cập nhật thành công"
            elif update_type == 'phone':
                success_message = "Số điện thoại đã được cập nhật thành công"
            elif update_type == 'profile':
                success_message = "Hồ sơ đã được cập nhật thành công"
            
            self.status_message.emit("success", success_message)
            
            # Chuyển hướng sau một khoảng thời gian ngắn
            QTimer.singleShot(1500, self.handle_navigation_after_success)
            
        except Exception as e:
            logger.error(f"Error processing verification success: {str(e)}")
            self.show_error(f"Lỗi xử lý kết quả: {str(e)}")
            self.setVerifyButtonEnabled(True)
            
    def handle_navigation_after_success(self):
        """
        Xử lý điều hướng sau khi xác thực thành công.
        """
        update_type = self.user_data.get('update_type', 'unknown')
        
        if update_type in ['email', 'phone', 'profile']:
            # Quay lại form chỉnh sửa hồ sơ
            logger.info("Chuyển về form chỉnh sửa hồ sơ")
            self.switch_to_edit_profile.emit()
        else:
            # Mặc định quay về form trước đó
            logger.info("Quay lại form trước đó")
            self.switch_to_edit_profile.emit()
            
    def get_entered_otp(self):
        """
        Get the OTP entered by the user from input fields.
        """
        otp = ''.join(input_field.text() for input_field in self.otp_inputs)
        return otp.strip()
        
    def setVerifyButtonEnabled(self, enabled):
        """
        Enable or disable the verify button.
        """
        self.verify_button.setEnabled(enabled)
        
    def show_loading(self, message="Đang xử lý..."):
        """
        Hiển thị trạng thái đang tải với thông báo.
        """
        if hasattr(self, 'loading_overlay'):
            if hasattr(self.loading_overlay, 'setText'):
                self.loading_overlay.setText(message)
                self.loading_overlay.show()
            else:
                # Hỗ trợ cả hai phiên bản của loading_overlay
                self.loading_overlay.show_loading(message)
                
    def hide_loading(self):
        """
        Ẩn trạng thái đang tải.
        """
        if hasattr(self, 'loading_overlay'):
            if hasattr(self.loading_overlay, 'hide'):
                self.loading_overlay.hide()
            else:
                # Hỗ trợ cả hai phiên bản của loading_overlay
                self.loading_overlay.hide_loading()
        
    def show_error(self, message):
        """
        Display error message.
        """
        self.error_label.setText(message)
        self.error_label.setVisible(True)
        
    def hide_error(self):
        """
        Hide error message.
        """
        self.error_label.setVisible(False)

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