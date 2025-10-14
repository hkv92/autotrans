"""
Module form chứa các thành phần liên quan đến giao diện form
"""

import logging

# Import từ form_base
from form_base import FormState, FormContainer, BaseForm

# Import từ form_auth
from form_auth import FormLoginWidget, FormRegisterWidget

# Import từ form_forgot
from form_forgot import FormForgotPasswordWidget

# Import từ form_verify
from form_verify import FormVerifyWidget

# Import từ form_reset
from form_reset import FormResetPasswordWidget

# Import từ activate_acc
from activate_acc import AccountStatusWidget

# Thiết lập logging
logger = logging.getLogger(__name__)

# Tạo lớp kết hợp các form thành một container hoàn chỉnh
class FormContainerImpl(FormContainer):
    """Container đầy đủ cho tất cả các form xác thực"""
    
    def __init__(self, parent=None, config=None):
        super().__init__(parent, config)
        self.init_forms()
    
    def init_forms(self):
        """Khởi tạo các form con"""
        logger.debug("Đang khởi tạo các form con")
        # Khởi tạo các form với config
        self.login_widget = FormLoginWidget(self, config=self.config)
        self.register_widget = FormRegisterWidget(self, config=self.config)
        self.forgot_password_widget = FormForgotPasswordWidget(self, config=self.config)
        self.verify_widget = FormVerifyWidget(self, config=self.config)
        self.reset_password_widget = FormResetPasswordWidget(self, config=self.config)
        
        # Thêm các form vào stack
        self.stack.addWidget(self.login_widget)
        self.stack.addWidget(self.register_widget)
        self.stack.addWidget(self.forgot_password_widget)
        self.stack.addWidget(self.verify_widget)
        self.stack.addWidget(self.reset_password_widget)
        
        # Kết nối signals
        self._connect_form_signals()
        logger.debug("Đã khởi tạo xong các form con")
    
    def _connect_form_signals(self):
        """Kết nối các signals của form"""
        # Login form signals
        self.login_widget.switch_form.connect(self.switch_form)
        self.login_widget.login_success.connect(self.on_login_success)
        
        # Register form signals
        self.register_widget.switch_form.connect(self.switch_form)
        self.register_widget.registration_completed.connect(self.on_registration_completed)
        
        # Forgot password form signals
        self.forgot_password_widget.switch_form.connect(self.switch_form)
        self.forgot_password_widget.verify_otp_requested.connect(lambda user_data: self.on_verify_otp_for_reset(user_data))
        
        # Verify form signals
        self.verify_widget.switch_form.connect(self.switch_form)
        self.verify_widget.verification_completed.connect(self.on_verification_completed)
        
        # Reset password form signals
        self.reset_password_widget.reset_completed.connect(self.on_reset_completed)
        self.reset_password_widget.switch_form.connect(self.switch_form)
        self.reset_password_widget.status_message.connect(self.on_status_message)
        
        # Kết nối signal status_message từ tất cả các form con
        self.login_widget.status_message.connect(self.on_status_message)
        self.register_widget.status_message.connect(self.on_status_message)
        self.forgot_password_widget.status_message.connect(self.on_status_message)
        self.verify_widget.status_message.connect(self.on_status_message)
    
    def on_registration_completed(self, user_data):
        """Xử lý khi đăng ký thành công"""
        logger.info(f"Đăng ký thành công: {user_data}")
        
        # Kiểm tra dữ liệu người dùng
        if not user_data:
            logger.error("Không nhận được dữ liệu người dùng sau khi đăng ký")
            return
            
        # Kiểm tra xem có ID người dùng không
        if not user_data.get('id'):
            logger.warning("Không có ID người dùng, không thể xác thực")
            return
            
        # Kiểm tra xem có activation_token không
        if 'activation_token' not in user_data or not user_data['activation_token']:
            logger.warning("Không có activation_token, lấy lại từ database")
            
            # Lấy thông tin đầy đủ từ database
            fetched_user = self.register_widget.supabase._get_user_by_id(user_data['id'])
            if fetched_user and 'activation_token' in fetched_user:
                user_data['activation_token'] = fetched_user['activation_token']
                logger.debug(f"Đã lấy activation_token từ database: {fetched_user['activation_token'][:8]}...")
            else:
                logger.error("Không thể lấy activation_token từ database")
            
        # Đặt dữ liệu cho form xác thực
        self.verify_widget.set_user_data(user_data)
        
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
        if hasattr(self.parent(), 'show_status_message'):
            self.parent().show_status_message(message)
        else:
            # Nếu không thể chuyển tiếp, hiển thị bằng cách khác
            print(f"Status message: {message}")
    
    def on_verification_completed(self, user_data):
        """Xử lý khi xác thực thành công (tài khoản hoặc thiết bị)"""
        logger.info(f"Xác thực thành công: {user_data.get('email', '')}")
        
        # Kiểm tra xem đây có phải là luồng đặt lại mật khẩu không
        if hasattr(self.verify_widget, 'reset_password_flow') and self.verify_widget.reset_password_flow:
            # Đặt dữ liệu cho form đặt lại mật khẩu
            self.reset_password_widget.set_user_data(user_data)
            # Chuyển sang form đặt lại mật khẩu
            self.switch_form(FormState.RESET_PASSWORD)
            # Reset lại trạng thái
            self.verify_widget.reset_password_flow = False
            return
        
        # Phát lại signal login_success nếu có thông tin người dùng
        if user_data:
            # Thông báo đến ứng dụng rằng đăng nhập/đăng ký đã thành công
            self.login_widget.login_success.emit(user_data)
    
    def on_verify_otp_for_reset(self, user_data):
        """Xử lý khi cần xác thực OTP cho đặt lại mật khẩu"""
        logger.info(f"Xử lý yêu cầu xác thực OTP cho đặt lại mật khẩu: {user_data.get('email', '')}")
        logger.debug(f"Dữ liệu người dùng nhận được: {user_data}")
        
        # Kiểm tra dữ liệu
        if not user_data:
            logger.error("Không có dữ liệu người dùng")
            return
            
        if 'otp_code' not in user_data:
            logger.error("Không có mã OTP trong dữ liệu người dùng")
            return
            
        # Đặt dữ liệu cho form xác thực
        logger.debug("Đặt dữ liệu người dùng cho form xác thực")
        self.verify_widget.set_user_data(user_data)
        
        # Đánh dấu đây là luồng đặt lại mật khẩu
        logger.debug("Đánh dấu đây là luồng đặt lại mật khẩu")
        self.verify_widget.reset_password_flow = True
        
        # Chuyển sang form xác thực
        logger.debug("Chuyển sang form xác thực OTP")
        self.switch_form(FormState.VERIFY)
    
    def on_reset_completed(self, user_data):
        """Xử lý khi đặt lại mật khẩu thành công"""
        logger.info(f"Đặt lại mật khẩu thành công: {user_data.get('email', '')}")
        
        # Phát lại signal login_success nếu có thông tin người dùng
        if user_data:
            # Thông báo đến ứng dụng rằng đăng nhập đã thành công
            self.login_widget.login_success.emit(user_data)
    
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
            # Nếu chuyển sang form xác thực từ form đăng ký, truyền user_data
            if target_state == FormState.VERIFY and self.current_state == FormState.REGISTER:
                # Lấy user_data từ form đăng ký
                if hasattr(self.register_widget, 'last_registered_user'):
                    self.verify_widget.set_user_data(self.register_widget.last_registered_user)
                    logger.debug(f"Đã truyền user_data sang form xác thực: {self.register_widget.last_registered_user}")
            
            # Nếu chuyển sang form xác thực từ form quên mật khẩu, truyền user_data
            elif target_state == FormState.VERIFY and self.current_state == FormState.FORGOT_PASSWORD:
                # Lấy user_data từ form quên mật khẩu
                if hasattr(self.forgot_password_widget, 'reset_user_data'):
                    self.verify_widget.set_user_data(self.forgot_password_widget.reset_user_data)
                    # Đánh dấu rằng đây là luồng đặt lại mật khẩu
                    self.verify_widget.reset_password_flow = True
                    logger.debug("Đã chuyển sang luồng xác thực OTP cho đặt lại mật khẩu")
                
            self.stack.setCurrentWidget(target_widget)
            self.current_state = target_state
            
        # Emit signal với giá trị chuỗi
        self.form_switched.emit(target_state)  # target_state đã là chuỗi từ FormState

# Sửa lại alias của FormContainer để sử dụng FormContainerImpl
FormContainer = FormContainerImpl 