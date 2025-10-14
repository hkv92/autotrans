import json
import os
import logging
import sys
from PyQt5.QtCore import QObject, pyqtSignal, QTimer
from PyQt5.QtWidgets import QApplication, QMainWindow
import requests
import time
from supabase import create_client, Client

# Import các module phụ thuộc
from _supabase_auth import SupabaseAuth
from supabase_device import SupabaseDevice
from supabase_otp import SupabaseOTP
from supabase_account import SupabaseAccount
from supabase_utils import SupabaseUtils
from supabase_user import SupabaseUser

# Thiết lập logging
# Xóa bỏ logging.basicConfig để tránh ghi đè cấu hình global
logger = logging.getLogger('autoVideo')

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
    password_reset_error = pyqtSignal(str)  # Thêm signal cho lỗi khi đặt lại mật khẩu
    logout_success = pyqtSignal(bool)  # True nếu là đăng xuất bị động, False nếu là chủ động
    account_expired = pyqtSignal()
    otp_sent_success = pyqtSignal(dict)
    otp_sent_failed = pyqtSignal(str)
    otp_verify_success = pyqtSignal(dict)
    otp_verify_failed = pyqtSignal(str)
    device_logged_out = pyqtSignal()  # Signal khi phát hiện active_device_id thay đổi
    connection_error = pyqtSignal(str)  # Signal cho lỗi kết nối
    
    def __init__(self, config=None):
        super().__init__()
        
        # Sử dụng dotenv để đọc biến môi trường từ file .env
        try:
            from dotenv import load_dotenv
            import os
            load_dotenv()  # Đọc file .env
            
            # Lấy URL và Key từ biến môi trường hoặc từ config nếu có
            self.supabase_url = os.environ.get("SUPABASE_URL", config.get("supabase_url", "") if config else "")
            self.supabase_key = os.environ.get("SUPABASE_KEY", config.get("supabase_api_key", "") if config else "")
            
            if not self.supabase_url or not self.supabase_key:
                logger.warning("Không tìm thấy Supabase URL hoặc Key trong biến môi trường hoặc config")
                if config and "supabase_url" in config and "supabase_api_key" in config:
                    self.supabase_url = config["supabase_url"]
                    self.supabase_key = config["supabase_api_key"]
                    logger.info("Sử dụng Supabase URL và Key từ config")
        except ImportError:
            logger.warning("Không thể import dotenv, sử dụng config trực tiếp")
            if config and "supabase_url" in config and "supabase_api_key" in config:
                self.supabase_url = config["supabase_url"]
                self.supabase_key = config["supabase_api_key"]
        
        # Khởi tạo client Supabase
        self.supabase = create_client(self.supabase_url, self.supabase_key)
        
        # Biến theo dõi trạng thái
        self.monitor_timer = QTimer()
        self.monitor_timer.timeout.connect(self._check_device_status)
        self.monitoring_user_id = None
        self.monitoring_device_id = None
        self.is_monitoring_active = False
        self.mismatch_count = 0
        
        # Biến theo dõi Realtime
        self.realtime_subscription = None
        self.is_realtime_active = False
        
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
            "Authorization": f"Bearer {self.supabase_key}",
            "Content-Type": "application/json",
            "Prefer": "return=minimal"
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
    
    def logout(self, is_passive=False):
        return self.auth.logout(is_passive)
    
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
    
    def update_profile(self, user_id, update_data):
        return self.user.update_user_profile(user_id, update_data)
    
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

    def setup_realtime_monitoring(self, user_id, current_device_id):
        """
        Thiết lập theo dõi realtime thay đổi trong bảng users,
        cụ thể là active_device_id của người dùng
        
        Args:
            user_id: ID của người dùng cần theo dõi
            current_device_id: ID của thiết bị hiện tại
            
        Returns:
            bool: True nếu thiết lập thành công, False nếu thất bại
        """
        try:
            # Dừng subscription hiện tại nếu có
            self.teardown_realtime_monitoring()
            
            # Lưu thông tin theo dõi
            self.monitoring_user_id = user_id
            self.monitoring_device_id = str(current_device_id).strip()
            
            logger.info(f"Bắt đầu thiết lập theo dõi realtime cho user_id={user_id}, device_id={self.monitoring_device_id}")
            
            # Thiết lập theo dõi realtime
            try:
                # Tạo channel để theo dõi bảng users với filter theo user_id
                channel = self.supabase.channel('schema-db-changes')
                logger.debug(f"Đã tạo channel 'schema-db-changes' cho realtime")
                
                # Thiết lập subscription với filter theo user_id
                channel.on(
                    'postgres_changes',
                    {
                        'event': 'UPDATE',
                        'schema': 'public',
                        'table': 'users',
                        'filter': f"id=eq.{user_id}"
                    },
                    lambda payload: self._handle_user_update(payload)
                ).subscribe()
                
                # Lưu subscription để có thể hủy sau này
                self.realtime_subscription = channel
                self.is_realtime_active = True
                
                logger.info(f"REALTIME MONITORING - Đã thiết lập cho user ID: {user_id} với device ID: {self.monitoring_device_id}")
                
                # Thiết lập polling backup với thời gian kiểm tra ngắn (5 giây)
                self.setup_device_monitoring(user_id, current_device_id)
                
                return True
                
            except Exception as e:
                logger.error(f"Lỗi khi thiết lập theo dõi realtime: {str(e)}")
                logger.error("Chuyển sang phương thức polling dự phòng")
                # Nếu thiết lập Realtime thất bại, sử dụng phương pháp polling thay thế
                return self.setup_device_monitoring(user_id, current_device_id)
            
        except Exception as e:
            logger.error(f"Exception khi thiết lập theo dõi realtime: {str(e)}")
            logger.error("Chuyển sang phương thức polling dự phòng")
            # Nếu thiết lập Realtime thất bại, sử dụng phương pháp polling thay thế
            return self.setup_device_monitoring(user_id, current_device_id)

    def teardown_realtime_monitoring(self):
        """Dừng theo dõi realtime thay đổi active_device_id"""
        try:
            if self.realtime_subscription:
                self.realtime_subscription.unsubscribe()
                self.realtime_subscription = None
                
            self.is_realtime_active = False
            logger.info("Đã dừng theo dõi realtime active_device_id")
        except Exception as e:
            logger.error(f"Lỗi khi dừng theo dõi realtime active_device_id: {str(e)}")
    
    def _handle_user_update(self, payload):
        """
        Xử lý sự kiện khi nhận được thay đổi từ Supabase Realtime
        
        Args:
            payload: Dữ liệu từ Supabase Realtime
        """
        try:
            logger.debug(f"REALTIME EVENT - Nhận được cập nhật: {payload}")
            
            # Kiểm tra xem payload có chứa thông tin cần thiết không
            if not payload or 'new' not in payload:
                logger.warning("REALTIME EVENT - Payload không hợp lệ, thiếu thông tin 'new'")
                return
                
            # Lấy active_device_id mới
            new_data = payload.get('new', {})
            active_device_id = new_data.get('active_device_id')
            
            # So sánh với thiết bị hiện tại
            if not active_device_id:
                logger.debug("REALTIME EVENT - active_device_id từ server là None/null, bỏ qua")
                return
                
            current_device_id = str(self.monitoring_device_id).strip()
            active_device_id = str(active_device_id).strip()
            
            logger.debug(f"REALTIME EVENT - So sánh device IDs - Server: {active_device_id}")
            logger.debug(f"REALTIME EVENT - Thiết bị hiện tại: {current_device_id}")
            
            # Kiểm tra nếu active_device_id khác với thiết bị hiện tại
            if active_device_id != current_device_id:
                logger.info("REALTIME EVENT - Phát hiện thay đổi active_device_id:")
                logger.info(f"REALTIME EVENT - Thiết bị trên server: '{active_device_id}'")
                logger.info(f"REALTIME EVENT - Thiết bị hiện tại: '{current_device_id}'")
                
                # Hủy subscription để không nhận thêm thông báo
                self.teardown_realtime_monitoring()
                
                # Phát signal thông báo đăng xuất
                logger.info("REALTIME EVENT - Phát tín hiệu device_logged_out")
                self.device_logged_out.emit()
            else:
                logger.debug("REALTIME EVENT - active_device_id khớp với thiết bị hiện tại, không cần hành động")
            
        except Exception as e:
            logger.error(f"REALTIME EVENT - Lỗi khi xử lý sự kiện: {str(e)}")
    
    def setup_device_monitoring(self, user_id, current_device_id):
        """
        Thiết lập kiểm tra định kỳ thay đổi active_device_id của user
        
        Args:
            user_id: ID của người dùng cần theo dõi
            current_device_id: ID của thiết bị hiện tại
            
        Returns:
            bool: True nếu thiết lập thành công, False nếu thất bại
        """
        try:
            # Dừng timer hiện tại nếu có
            if self.monitor_timer.isActive():
                self.monitor_timer.stop()
                logger.debug("Đã dừng timer kiểm tra hiện tại")
                
            # Lưu thông tin theo dõi
            self.monitoring_user_id = user_id
            self.monitoring_device_id = str(current_device_id).strip()
            
            # Biến đếm số lần phát hiện không khớp liên tiếp
            self.mismatch_count = 0
            
            # Thiết lập timer mới với tần suất 30 giây
            self.monitor_timer.setInterval(30000)  # Kiểm tra mỗi 30 giây
            self.monitor_timer.start()
            
            self.is_monitoring_active = True
            logger.info(f"POLLING MONITORING - Đã thiết lập kiểm tra định kỳ (30s) cho user ID: {user_id} với device ID: {self.monitoring_device_id}")
            return True
            
        except Exception as e:
            logger.error(f"Lỗi khi thiết lập kiểm tra active_device_id: {str(e)}")
            return False
    
    def stop_device_monitoring(self):
        """Dừng kiểm tra định kỳ thay đổi active_device_id"""
        try:
            if self.monitor_timer.isActive():
                self.monitor_timer.stop()
                
            self.is_monitoring_active = False
            logger.info("Đã dừng kiểm tra định kỳ active_device_id")
        except Exception as e:
            logger.error(f"Lỗi khi dừng kiểm tra active_device_id: {str(e)}")
    
    def stop_all_monitoring(self):
        """Dừng tất cả các phương thức theo dõi active_device_id"""
        self.stop_device_monitoring()
        self.teardown_realtime_monitoring()
        logger.info("Đã dừng tất cả phương thức theo dõi active_device_id")
    
    def _check_device_status(self):
        """
        Kiểm tra định kỳ xem active_device_id có thay đổi không
        """
        try:
            # Kiểm tra xem có đủ thông tin cần thiết không
            if not self.monitoring_user_id or not self.monitoring_device_id:
                logger.warning("POLLING CHECK - Không có thông tin cần thiết để kiểm tra active_device_id")
                return
                
            # Gọi API lấy thông tin người dùng hiện tại
            url = f"{self.supabase_url}/rest/v1/users?id=eq.{self.monitoring_user_id}&select=active_device_id"
            logger.debug(f"POLLING CHECK - Gọi API kiểm tra active_device_id cho user {self.monitoring_user_id}")
            response = requests.get(url, headers=self.headers)
            
            if response.status_code != 200 or not response.json():
                logger.warning(f"POLLING CHECK - Không thể lấy thông tin active_device_id: {response.status_code}")
                return
                
            # Lấy active_device_id hiện tại
            user_data = response.json()[0]
            active_device_id = user_data.get('active_device_id')
            
            # Đảm bảo active_device_id từ response là chuỗi để so sánh
            current_device_id = str(self.monitoring_device_id).strip()
            
            # Log thông tin chi tiết để debug
            logger.debug(f"POLLING CHECK - IDs - Từ server: {active_device_id} ({type(active_device_id).__name__})")
            logger.debug(f"POLLING CHECK - Thiết bị hiện tại: {current_device_id} ({type(current_device_id).__name__})")
            
            # Nếu không có active_device_id trên server, không cần đăng xuất
            if not active_device_id:
                # Reset biến đếm nếu active_device_id là None/null
                self.mismatch_count = 0
                logger.debug("POLLING CHECK - active_device_id từ server là None/null, reset mismatch_count=0")
                return
                
            # Chuyển active_device_id về chuỗi để so sánh chuẩn xác
            active_device_id = str(active_device_id).strip()
            
            # Kiểm tra nếu active_device_id khớp với thiết bị hiện tại
            if active_device_id == current_device_id:
                # Reset biến đếm nếu tìm thấy khớp
                if self.mismatch_count > 0:
                    logger.debug(f"POLLING CHECK - active_device_id khớp, reset mismatch_count từ {self.mismatch_count} về 0")
                self.mismatch_count = 0
                return
            
            # Nếu không khớp, tăng biến đếm
            self.mismatch_count += 1
            logger.info(f"POLLING CHECK - Phát hiện device ID không khớp ({self.mismatch_count}/3):")
            logger.info(f"POLLING CHECK - Thiết bị trên server: '{active_device_id}'")
            logger.info(f"POLLING CHECK - Thiết bị hiện tại: '{current_device_id}'")
            
            # Kiểm tra thêm lần nữa để tránh false positive
            if not active_device_id or not current_device_id:
                logger.warning("POLLING CHECK - Một trong hai device ID là rỗng, có thể là lỗi server. Bỏ qua.")
                self.mismatch_count = 0
                return
                
            # Chỉ đăng xuất sau khi phát hiện không khớp 3 lần liên tiếp
            if self.mismatch_count >= 3:
                logger.info(f"POLLING CHECK - Phát hiện device ID không khớp liên tục {self.mismatch_count} lần. Đăng xuất...")
                
                # Dừng timer kiểm tra
                self.monitor_timer.stop()
                
                # Phát signal thông báo đăng xuất
                logger.info("POLLING CHECK - Phát tín hiệu device_logged_out")
                self.device_logged_out.emit()
                
        except Exception as e:
            logger.error(f"POLLING CHECK - Lỗi khi kiểm tra thay đổi active_device_id: {str(e)}") 