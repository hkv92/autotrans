import json
import os
import logging
import sys
from PyQt5.QtCore import QObject, pyqtSignal, QTimer
import requests

# Import các module phụ thuộc
from supabase_auth import SupabaseAuth
from supabase_device import SupabaseDevice
from supabase_otp import SupabaseOTP
from supabase_account import SupabaseAccount
from supabase_utils import SupabaseUtils
from supabase_user import SupabaseUser

# Thiết lập logging
logging.basicConfig(
    level=logging.DEBUG,
    format='%(asctime)s - %(name)s - %(levelname)s - %(message)s',
    handlers=[
        logging.StreamHandler(sys.stdout)
    ]
)
logger = logging.getLogger('supabase_auth')

class SupabaseClient(QObject):
    """
    Module kết nối và tương tác với Supabase
    """
    # Các signal
    login_success = pyqtSignal(dict)
    login_failed = pyqtSignal(str)
    register_success = pyqtSignal(dict)
    register_failed = pyqtSignal(str)
    password_reset_sent = pyqtSignal(dict)
    password_reset_success = pyqtSignal(dict)
    password_reset_failed = pyqtSignal(str)
    logout_success = pyqtSignal()
    account_expired = pyqtSignal()
    otp_sent_success = pyqtSignal(dict)
    otp_sent_failed = pyqtSignal(str)
    otp_verify_success = pyqtSignal(dict)
    otp_verify_failed = pyqtSignal(str)
    
    def __init__(self, config=None):
        super().__init__()
        
        # Thông tin kết nối Supabase
        self.supabase_url = "https://nylczfmhigvzxcqvxqgk.supabase.co"
        self.supabase_key = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Im55bGN6Zm1oaWd2enhjcXZ4cWdrIiwicm9sZSI6ImFub24iLCJpYXQiOjE3NDQ2MDgyMzgsImV4cCI6MjA2MDE4NDIzOH0.SgMrnvy3aVBDXdHydUM3GHWkrxz_ZY_wt9LMJWCaMXo"
        
        # Thông tin config
        self.config = config
        
        # Đường dẫn lưu token
        self.auth_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'auth_token.json')
        
        # Thông tin người dùng hiện tại
        self.current_user = None
        self.current_device = None
        
        # Trạng thái xác thực và đăng nhập
        self.is_verified = False
        self.is_logged_in = False
        
        # Timer kiểm tra trạng thái tài khoản
        self.check_timer = QTimer()
        self.check_timer.timeout.connect(self.check_account_status)
        self.check_timer.setInterval(60000)  # Kiểm tra mỗi phút
        
        # Headers cho API requests
        self.headers = {
            "apikey": self.supabase_key,
            "Content-Type": "application/json"
        }
        
        # Khởi tạo các module con
        self.auth = SupabaseAuth(self)
        self.device = SupabaseDevice(self)
        self.otp = SupabaseOTP(self)
        self.account = SupabaseAccount(self)
        self.utils = SupabaseUtils(self)
        self.user = SupabaseUser(self)
        
        logger.info("SupabaseClient đã được khởi tạo")
        logger.debug(f"Supabase URL: {self.supabase_url}")
    
    # Phương thức proxy cho các chức năng từ module con
    # Các phương thức này chuyển tiếp cuộc gọi đến module tương ứng
    
    # Phương thức từ auth module
    def login(self, email, password):
        return self.auth.login(email, password)
    
    def logout(self):
        return self.auth.logout()
    
    def register(self, user_data):
        return self.auth.register(user_data)
    
    def reset_password_request(self, email):
        return self.auth.reset_password_request(email)
    
    def set_new_password(self, user_id, new_password):
        return self.auth.set_new_password(user_id, new_password)
    
    def check_token_valid(self):
        return self.auth.check_token_valid()
    
    def verify_account(self, user_id, activation_token):
        return self.auth.verify_account(user_id, activation_token)
    
    # Phương thức từ device module
    def register_device(self, user_id, device_info):
        return self.device.register_device(user_id, device_info)
    
    def update_device_activity(self, device_id=None):
        return self.device.update_device_activity(device_id)
    
    # Phương thức từ otp module
    def send_otp(self, user_id):
        return self.otp.send_otp(user_id)
    
    def verify_otp(self, otp, user_data):
        return self.otp.verify_otp(otp, user_data)
    
    def resend_otp(self, user_data):
        return self.otp.resend_otp(user_data)
    
    # Phương thức từ account module
    def check_account_status(self):
        return self.account.check_account_status()
    
    def get_subscription_days_left(self):
        return self.account.get_subscription_days_left()
    
    def upgrade_account(self, payment_data):
        return self.account.upgrade_account(payment_data)
    
    def activate_email_from_link(self, token):
        return self.account.activate_email_from_link(token)
    
    # Phương thức từ user module
    def set_verified(self, verified=True):
        return self.user.set_verified(verified)
    
    def set_logged_in(self, logged_in=True, user_data=None):
        return self.user.set_logged_in(logged_in, user_data)
    
    def get_config(self, key, default_value=None):
        """
        Lấy giá trị cấu hình từ bảng config trong Supabase
        
        Args:
            key (str): Khóa cấu hình cần lấy
            default_value: Giá trị mặc định nếu không tìm thấy
            
        Returns:
            str: Giá trị cấu hình
        """
        try:
            url = f"{self.supabase_url}/rest/v1/config?key=eq.{key}&select=value"
            response = requests.get(url, headers=self.headers)
            
            if response.status_code == 200 and response.json():
                # Trả về giá trị từ cấu hình
                return response.json()[0]['value']
            else:
                # Trả về giá trị mặc định nếu không tìm thấy
                return default_value
        except Exception as e:
            logger.error(f"Lỗi khi lấy cấu hình '{key}': {str(e)}")
            return default_value
    
    def debug_signal_types(self):
        """Phương thức kiểm tra kiểu của các signals"""
        logger.debug("Thông tin các signals của SupabaseClient:")
        logger.debug(f"password_reset_sent: {type(self.password_reset_sent)}")
        
        try:
            signal_info = str(self.password_reset_sent)
            logger.debug(f"password_reset_sent info: {signal_info}")
            
            # Kiểm tra các thuộc tính của signal nếu có
            if hasattr(self.password_reset_sent, "signature"):
                logger.debug(f"password_reset_sent signature: {self.password_reset_sent.signature}")
                
            if hasattr(self.password_reset_sent, "signal"):
                logger.debug(f"password_reset_sent signal: {self.password_reset_sent.signal}")
                
        except Exception as e:
            logger.warning(f"Không thể kiểm tra chi tiết signal: {str(e)}")
            
        return True 