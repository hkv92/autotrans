import json
import os
import uuid
import hashlib
import platform
import socket
import time
import datetime
import requests
import logging
import sys
import random
from PyQt5.QtCore import QObject, pyqtSignal, QTimer
from email_sender import send_verification_otp

# Thiết lập logging
logging.basicConfig(
    level=logging.DEBUG,
    format='%(asctime)s - %(name)s - %(levelname)s - %(message)s',
    handlers=[
        logging.FileHandler('app_auth.log', encoding='utf-8'),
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
    password_reset_sent = pyqtSignal()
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
        
        logger.info("SupabaseClient đã được khởi tạo")
        logger.debug(f"Supabase URL: {self.supabase_url}")
    
    def set_verified(self, verified=True):
        """Đặt trạng thái xác thực cho người dùng"""
        self.is_verified = verified
        logger.info(f"Đã đặt trạng thái xác thực: {verified}")
        return self.is_verified
    
    def set_logged_in(self, logged_in=True, user_data=None):
        """Đặt trạng thái đăng nhập cho người dùng"""
        self.is_logged_in = logged_in
        
        if logged_in and user_data:
            # Cập nhật thông tin người dùng hiện tại
            self.current_user = user_data
            # Lưu token để đăng nhập tự động
            self._save_auth_token(user_data)
            # Bắt đầu kiểm tra trạng thái tài khoản
            self.check_timer.start()
            
        logger.info(f"Đã đặt trạng thái đăng nhập: {logged_in} cho user: {user_data.get('email') if user_data else None}")
        return self.is_logged_in
    
    def _get_device_info(self):
        """Lấy thông tin thiết bị hiện tại"""
        hostname = socket.gethostname()
        ip_address = socket.gethostbyname(hostname)
        device_id = str(uuid.uuid5(uuid.NAMESPACE_DNS, hostname))
        
        return {
            "device_id": device_id,
            "device_name": hostname,
            "os_info": f"{platform.system()} {platform.version()}",
            "ip_address": ip_address
        }
    
    def _hash_password(self, password):
        """Mã hóa mật khẩu với SHA-256"""
        return hashlib.sha256(password.encode()).hexdigest()
    
    def _save_auth_token(self, user_data):
        """Lưu token xác thực vào file cục bộ"""
        try:
            with open(self.auth_path, 'w') as f:
                json.dump(user_data, f)
            return True
        except Exception as e:
            print(f"Lỗi khi lưu token: {e}")
            return False
    
    def _load_auth_token(self):
        """Đọc token xác thực từ file cục bộ"""
        try:
            if os.path.exists(self.auth_path):
                with open(self.auth_path, 'r') as f:
                    return json.load(f)
            return None
        except Exception as e:
            print(f"Lỗi khi đọc token: {e}")
            return None
    
    def _delete_auth_token(self):
        """Xóa file token xác thực"""
        try:
            if os.path.exists(self.auth_path):
                os.remove(self.auth_path)
            return True
        except Exception as e:
            print(f"Lỗi khi xóa token: {e}")
            return False
    
    def check_internet_connection(self):
        """Kiểm tra kết nối internet"""
        try:
            requests.get("https://www.google.com", timeout=5)
            return True
        except:
            return False
    
    def check_token_valid(self):
        """Kiểm tra token xác thực còn hạn không"""
        user_data = self._load_auth_token()
        if not user_data:
            return False
        
        # Lấy thông tin user từ Supabase để kiểm tra tính hợp lệ của token
        user_id = user_data.get('id')
        if not user_id:
            return False
        
        logger.info(f"Kiểm tra token cho user ID: {user_id}")
        
        response = self._get_user_by_id(user_id)
        if not response:
            return False
        
        # Kiểm tra trạng thái người dùng
        if response.get('status') not in ['trial', 'premium']:
            logger.warning(f"Trạng thái người dùng không hợp lệ: {response.get('status')}")
            return False
        
        # Cập nhật thông tin người dùng
        self.current_user = response
        
        # Kiểm tra thiết bị
        device_info = self._get_device_info()
        logger.info(f"Kiểm tra thiết bị: {device_info['device_id']} cho user ID: {user_id}")
        
        self.current_device = self._get_active_device(user_id, device_info['device_id'])
        
        # Nếu không tìm thấy thiết bị hoạt động, đăng ký thiết bị mới
        if not self.current_device:
            logger.info(f"Không tìm thấy thiết bị hoạt động, đăng ký thiết bị mới: {device_info['device_id']}")
            result = self.register_device(user_id, device_info)
            if result:
                # Đọc lại thông tin thiết bị sau khi đăng ký
                self.current_device = self._get_active_device(user_id, device_info['device_id'])
                logger.info(f"Đã đăng ký thiết bị mới thành công: {device_info['device_id']}")
            else:
                logger.error(f"Không thể đăng ký thiết bị mới: {device_info['device_id']}")
        else:
            logger.info(f"Đã tìm thấy thiết bị hoạt động: {device_info['device_id']}")
            # Cập nhật thời gian hoạt động của thiết bị
            self.update_device_activity()
        
        # Bắt đầu kiểm tra trạng thái tài khoản
        self.check_timer.start()
        
        return True
    
    def _get_user_by_id(self, user_id):
        """Lấy thông tin người dùng theo ID"""
        try:
            # Đảm bảo user_id là số nguyên khi truy vấn
            if isinstance(user_id, str):
                try:
                    user_id = int(user_id)
                except ValueError:
                    logger.error("ID người dùng không hợp lệ")
                    return None
                    
            url = f"{self.supabase_url}/rest/v1/users?id=eq.{user_id}&select=*"
            response = requests.get(url, headers=self.headers)
            
            if response.status_code == 200 and response.json():
                return response.json()[0]
            return None
        except Exception as e:
            logger.error(f"Lỗi khi lấy thông tin người dùng: {e}")
            return None
    
    def _get_user_by_email(self, email):
        """Lấy thông tin người dùng theo email"""
        try:
            url = f"{self.supabase_url}/rest/v1/users?email=eq.{email}&select=*"
            response = requests.get(url, headers=self.headers)
            
            if response.status_code == 200 and response.json():
                return response.json()[0]
            return None
        except Exception as e:
            print(f"Lỗi khi lấy thông tin người dùng: {e}")
            return None
    
    def _get_active_device(self, user_id, device_id):
        """Lấy thông tin thiết bị đang hoạt động"""
        try:
            url = f"{self.supabase_url}/rest/v1/devices?user_id=eq.{user_id}&device_id=eq.{device_id}&is_active=eq.true&select=*"
            response = requests.get(url, headers=self.headers)
            
            if response.status_code == 200 and response.json():
                return response.json()[0]
            return None
        except Exception as e:
            print(f"Lỗi khi lấy thông tin thiết bị: {e}")
            return None
    
    def _get_device_by_id(self, device_id):
        """Lấy thông tin thiết bị theo device_id"""
        try:
            url = f"{self.supabase_url}/rest/v1/devices?device_id=eq.{device_id}&select=*"
            response = requests.get(url, headers=self.headers)
            
            if response.status_code == 200 and response.json():
                return response.json()[0]
            return None
        except Exception as e:
            logger.error(f"Lỗi khi lấy thông tin thiết bị: {e}")
            return None
    
    def login(self, email, password):
        """Đăng nhập với email và mật khẩu"""
        try:
            logger.info(f"Đang thực hiện đăng nhập với email: {email}")
            
            # Kiểm tra kết nối internet
            if not self.check_internet_connection():
                error_msg = "Không có kết nối internet"
                logger.error(error_msg)
                self.login_failed.emit(error_msg)
                return
                
            logger.debug("Kết nối internet OK")
            
            # Lấy thông tin người dùng theo email
            user = self._get_user_by_email(email)
            if not user:
                error_msg = "Email không tồn tại"
                logger.error(f"Đăng nhập thất bại: {error_msg}")
                self.login_failed.emit(error_msg)
                return
                
            logger.debug(f"Tìm thấy người dùng với email: {email}")
            
            # Kiểm tra mật khẩu
            hashed_password = self._hash_password(password)
            logger.debug(f"Password hash được tạo: {hashed_password[:5]}...")
            
            if user['password'] != hashed_password:
                error_msg = "Mật khẩu không đúng"
                logger.error(f"Đăng nhập thất bại: {error_msg}")
                self.login_failed.emit(error_msg)
                return
                
            logger.debug("Mật khẩu chính xác")
            
            # Kiểm tra trạng thái tài khoản
            status = user['status']
            logger.debug(f"Trạng thái tài khoản: {status}")
            
            if status == "pending":
                error_msg = "Tài khoản chưa được xác thực"
                logger.error(f"Đăng nhập thất bại: {error_msg}")
                self.login_failed.emit(error_msg)
                return
            
            # Lấy thông tin thiết bị hiện tại
            device_info = self._get_device_info()
            logger.debug(f"Thông tin thiết bị: {device_info['device_name']} ({device_info['device_id']})")
            
            # Kiểm tra thiết bị đang hoạt động
            active_devices = self._get_all_active_devices(user['id'])
            logger.debug(f"Số thiết bị đang hoạt động: {len(active_devices)}")
            
            # Đăng xuất các thiết bị khác
            for device in active_devices:
                if device['device_id'] != device_info['device_id']:
                    logger.debug(f"Hủy kích hoạt thiết bị: {device['device_name']}")
                    self._deactivate_device(device['id'])
            
            # Đăng ký thiết bị hiện tại
            self.register_device(user['id'], device_info)
            
            # Lưu thông tin đăng nhập
            self._save_auth_token(user)
            logger.debug("Đã lưu token xác thực")
            
            # Cập nhật thông tin người dùng hiện tại
            self.current_user = user
            
            # Bắt đầu kiểm tra trạng thái tài khoản
            self.check_timer.start()
            
            # Phát signal thành công
            logger.info(f"Đăng nhập thành công: {email} (ID: {user['id']})")
            self.login_success.emit(user)
            
        except Exception as e:
            error_msg = f"Lỗi đăng nhập: {str(e)}"
            logger.exception(error_msg)
            self.login_failed.emit(error_msg)
    
    def _get_all_active_devices(self, user_id):
        """Lấy tất cả thiết bị đang hoạt động của người dùng"""
        try:
            url = f"{self.supabase_url}/rest/v1/devices?user_id=eq.{user_id}&is_active=eq.true&select=*"
            response = requests.get(url, headers=self.headers)
            
            if response.status_code == 200:
                return response.json()
            return []
        except Exception as e:
            print(f"Lỗi khi lấy thiết bị hoạt động: {e}")
            return []
    
    def _deactivate_device(self, device_id):
        """Hủy kích hoạt thiết bị"""
        try:
            url = f"{self.supabase_url}/rest/v1/devices?id=eq.{device_id}"
            data = {
                "is_active": False,
                "updated_at": datetime.datetime.now().isoformat()
            }
            response = requests.patch(url, headers=self.headers, json=data)
            
            return response.status_code == 204
        except Exception as e:
            print(f"Lỗi khi hủy kích hoạt thiết bị: {e}")
            return False
    
    def register(self, user_data):
        """
        Đăng ký tài khoản mới
        
        Args:
            user_data (dict): Dictionary chứa thông tin người dùng với các key:
                - email: Email đăng ký
                - password: Mật khẩu
                - full_name: Họ tên
                - phone: Số điện thoại
        
        Returns:
            dict hoặc False: Thông tin người dùng nếu đăng ký thành công, False nếu thất bại
        """
        try:
            # Kiểm tra kết nối internet
            if not self.check_internet_connection():
                error_msg = "Không có kết nối internet"
                logger.error(error_msg)
                self.register_failed.emit(error_msg)
                return False
                
            # Validate dữ liệu đầu vào
            email = user_data.get('email', '').strip()
            password = user_data.get('password', '').strip()
            full_name = user_data.get('full_name', user_data.get('fullname', '')).strip()
            phone = user_data.get('phone', '').strip()
            
            # Log dữ liệu gửi đi (ẩn mật khẩu)
            masked_data = user_data.copy()
            if 'password' in masked_data:
                masked_data['password'] = '********'
            logger.debug(f"Dữ liệu đăng ký: {masked_data}")
            
            # Kiểm tra email và password (bắt buộc)
            if not email or not password:
                error_msg = "Email và mật khẩu là bắt buộc"
                logger.error(error_msg)
                self.register_failed.emit(error_msg)
                return False
                
            # Các thông tin khác có thể không bắt buộc
            missing_fields = []
            if not full_name:
                missing_fields.append("họ tên")
            if not phone:
                missing_fields.append("số điện thoại")
                
            if missing_fields:
                error_msg = f"Thiếu thông tin: {', '.join(missing_fields)}"
                logger.error(error_msg)
                self.register_failed.emit(error_msg)
                return False
                
            # Kiểm tra email đã tồn tại chưa
            existing_user = self._get_user_by_email(email)
            if existing_user:
                # Nếu tài khoản đã tồn tại và không ở trạng thái 'pending', báo lỗi
                if existing_user.get('status') != 'pending':
                    error_msg = "Email này đã được đăng ký"
                    logger.error(error_msg)
                    self.register_failed.emit(error_msg)
                    return False
                else:
                    # Nếu tài khoản tồn tại và ở trạng thái 'pending', cập nhật thông tin và gửi lại email xác thực
                    logger.info(f"Tài khoản đã tồn tại ở trạng thái pending: {email}")
                    
                    # Cập nhật thông tin nếu có thay đổi
                    update_data = {}
                    if full_name and full_name != existing_user.get('full_name', ''):
                        update_data['full_name'] = full_name
                    if phone and phone != existing_user.get('phone', ''):
                        update_data['phone'] = phone
                    
                    # Cập nhật mật khẩu nếu được cung cấp
                    if password:
                        update_data['password'] = self._hash_password(password)
                    
                    # Tạo activation_token mới
                    activation_token = self._hash_password(f"{email}:{datetime.datetime.now().isoformat()}")
                    update_data['activation_token'] = activation_token
                    update_data['updated_at'] = datetime.datetime.now().isoformat()
                    
                    # Cập nhật dữ liệu nếu có thay đổi
                    if update_data:
                        user_id = existing_user.get('id')
                        url = f"{self.supabase_url}/rest/v1/users?id=eq.{user_id}"
                        response = requests.patch(url, headers=self.headers, json=update_data)
                        
                        if response.status_code in [200, 204]:
                            logger.info(f"Đã cập nhật thông tin tài khoản pending: {email}")
                            # Cập nhật thông tin trong existing_user
                            existing_user.update(update_data)
                            # Đảm bảo activation_token được trả về
                            existing_user['activation_token'] = activation_token
                        else:
                            logger.error(f"Lỗi khi cập nhật tài khoản pending: {email}, status: {response.status_code}")
                    else:
                        # Đảm bảo activation_token được trả về ngay cả khi không cập nhật
                        existing_user['activation_token'] = existing_user.get('activation_token', activation_token)
                    
                    # Emit signal thành công
                    self.register_success.emit(existing_user)
                    return existing_user
                
            # Mã hóa mật khẩu
            hashed_password = self._hash_password(password)
            
            # Tạo activation_token
            activation_token = self._hash_password(f"{email}:{datetime.datetime.now().isoformat()}")
            
            # Tạo dữ liệu đăng ký
            register_data = {
                "email": email,
                "password": hashed_password,
                "full_name": full_name,  # Đúng tên cột trong bảng
                "phone": phone,
                "status": "pending",  # Thay đổi thành 'pending' thay vì 'trial'
                "subscription_type": "trial",
                "created_at": datetime.datetime.now().isoformat(),
                "updated_at": datetime.datetime.now().isoformat(),
                "subscription_start_date": datetime.datetime.now().isoformat(),
                "subscription_end_date": (datetime.datetime.now() + datetime.timedelta(days=7)).isoformat(),
                "activation_token": activation_token
            }
            
            logger.debug(f"Dữ liệu gửi đến API: {register_data}")
            
            # Gọi API đăng ký
            url = f"{self.supabase_url}/rest/v1/users"
            response = requests.post(url, headers=self.headers, json=register_data)
            
            logger.debug(f"Mã trạng thái phản hồi: {response.status_code}")
            logger.debug(f"Nội dung phản hồi: {response.text[:200]}...")
            
            if response.status_code == 201:
                # Đăng ký thành công
                try:
                    new_user = None
                    
                    if response.text and response.text.strip():
                        new_user = response.json()
                        logger.debug(f"Dữ liệu người dùng từ phản hồi API: {new_user}")
                    
                    # Nếu phản hồi không có thông tin đầy đủ hoặc không có ID, truy vấn lại
                    if not new_user or 'id' not in new_user:
                        # Lấy thông tin người dùng vừa đăng ký
                        fetched_user = self._get_user_by_email(email)
                        if fetched_user:
                            new_user = fetched_user
                            logger.debug(f"Đã lấy thông tin người dùng từ database: {new_user}")
                        else:
                            # Sử dụng dữ liệu đăng ký nếu không tìm thấy thông tin từ database
                            new_user = register_data.copy()
                            new_user['id'] = 0  # ID tạm thời
                            logger.warning("Không thể lấy thông tin người dùng từ database, sử dụng dữ liệu tạm thời")
                    
                    # Đảm bảo activation_token được trả về
                    if 'activation_token' not in new_user or not new_user['activation_token']:
                        new_user['activation_token'] = activation_token
                        logger.debug("Đã thêm activation_token vào dữ liệu người dùng")
                    
                    logger.info(f"Đăng ký thành công cho email: {email}")
                    
                    # Emit signal thành công
                    self.register_success.emit(new_user)
                    return new_user
                    
                except Exception as e:
                    logger.warning(f"Đăng ký thành công nhưng có lỗi khi xử lý phản hồi: {str(e)}")
                    # Tạo user_data với thông tin cơ bản và activation_token
                    result_data = {
                        "email": email,
                        "full_name": full_name,
                        "phone": phone,
                        "activation_token": activation_token
                    }
                    
                    # Lấy ID người dùng nếu có thể
                    fetched_user = self._get_user_by_email(email)
                    if fetched_user:
                        result_data['id'] = fetched_user['id']
                    
                    # Emit signal thành công
                    self.register_success.emit(result_data)
                    return result_data
                    
            else:
                # Xử lý lỗi chi tiết
                try:
                    error_data = response.json() if response.text else {"message": "Lỗi không xác định"}
                    error_msg = error_data.get("message", "Lỗi không xác định")
                except:
                    error_msg = f"Lỗi khi đăng ký: {response.status_code}"
                    
                logger.error(error_msg)
                self.register_failed.emit(error_msg)
                return False
                
        except Exception as e:
            error_msg = f"Lỗi khi đăng ký: {str(e)}"
            logger.exception(error_msg)
            self.register_failed.emit(error_msg)
            return False
    
    def register_device(self, user_id, device_info):
        """
        Đăng ký thiết bị mới cho người dùng
        
        Args:
            user_id: ID của người dùng
            device_info: Dictionary chứa thông tin thiết bị
        
        Returns:
            bool: True nếu đăng ký thành công, False nếu thất bại
        """
        try:
            # Kiểm tra kết nối internet
            if not self.check_internet_connection():
                logger.error("Không có kết nối internet khi đăng ký thiết bị")
                return False
            
            # Kiểm tra thiết bị đã tồn tại chưa
            existing_device = self._get_active_device(user_id, device_info['device_id'])
            if existing_device:
                # Thiết bị đã tồn tại, cập nhật thời gian hoạt động
                logger.debug(f"Thiết bị đã tồn tại, cập nhật thời gian hoạt động: {device_info['device_id']}")
                self.update_device_activity(existing_device['id'])
                return True
            
            # Tạo dữ liệu thiết bị mới
            device_data = {
                "user_id": str(user_id),
                "device_id": device_info['device_id'],
                "device_name": device_info['device_name'],
                "os_info": device_info['os_info'],
                "ip_address": device_info['ip_address'],
                "is_active": "true",
                "last_active_at": datetime.datetime.now().isoformat(),
                "created_at": datetime.datetime.now().isoformat(),
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            logger.debug(f"Dữ liệu thiết bị: {device_data}")
            
            # Gọi API đăng ký thiết bị
            url = f"{self.supabase_url}/rest/v1/devices"
            response = requests.post(url, headers=self.headers, json=device_data)
            
            if response.status_code == 201:
                logger.info(f"Đăng ký thiết bị thành công: {device_info['device_name']}")
                return True
            else:
                logger.error(f"Lỗi khi đăng ký thiết bị: {response.status_code} - {response.text}")
                return False
        
        except Exception as e:
            logger.error(f"Lỗi khi đăng ký thiết bị: {str(e)}")
            return False
        
    def update_device_activity(self, device_id=None):
        """Cập nhật thời gian hoạt động của thiết bị"""
        try:
            if not device_id and self.current_device:
                device_id = self.current_device['id']
            
            if not device_id:
                logger.warning("Không có ID thiết bị để cập nhật thời gian hoạt động")
                return False
            
            # Cập nhật thời gian hoạt động
            url = f"{self.supabase_url}/rest/v1/devices?id=eq.{device_id}"
            data = {
                "last_active_at": datetime.datetime.now().isoformat(),
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            response = requests.patch(url, headers=self.headers, json=data)
            
            if response.status_code == 204:
                logger.debug(f"Đã cập nhật thời gian hoạt động cho thiết bị ID: {device_id}")
                return True
            else:
                logger.error(f"Lỗi khi cập nhật thời gian hoạt động: {response.status_code}")
                return False
            
        except Exception as e:
            logger.error(f"Lỗi khi cập nhật thời gian hoạt động thiết bị: {str(e)}")
            return False
    
    def generate_otp(self):
        """Tạo mã OTP ngẫu nhiên 4 chữ số"""
        return str(random.randint(1000, 9999))  # 4 chữ số
    
    def save_otp_to_user(self, user_id, otp_code):
        """Lưu mã OTP vào thông tin người dùng"""
        try:
            # Tính thời gian hết hạn (10 phút sau)
            expiry_time = (datetime.datetime.now() + datetime.timedelta(minutes=10)).isoformat()
            
            # Cập nhật thông tin người dùng
            url = f"{self.supabase_url}/rest/v1/users?id=eq.{user_id}"
            data = {
                "otp_code": otp_code,
                "otp_expiry": expiry_time,
                "resend_count": "0",  # Reset số lần gửi lại
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            response = requests.patch(url, headers=self.headers, json=data)
            
            if response.status_code == 204:
                logger.info(f"Đã lưu mã OTP cho người dùng ID: {user_id}")
                return True
            else:
                logger.error(f"Lỗi khi lưu mã OTP: {response.status_code}")
                return False
            
        except Exception as e:
            logger.error(f"Lỗi khi lưu mã OTP: {str(e)}")
            return False
        
    def send_otp(self, user_id):
        """Gửi mã OTP qua email"""
        try:
            # Lấy thông tin người dùng
            user = self._get_user_by_id(user_id)
            if not user:
                logger.error(f"Không tìm thấy người dùng ID: {user_id}")
                return False
            
            # Kiểm tra mã OTP
            otp_code = user.get('otp_code')
            if not otp_code:
                logger.error(f"Người dùng không có mã OTP: {user_id}")
                return False
            
            # Gửi email
            email = user.get('email')
            name = user.get('full_name', email)
            
            # Sử dụng module gửi email
            from email_sender import send_verification_otp
            result = send_verification_otp(email, name, otp_code)
            
            if result:
                logger.info(f"Đã gửi mã OTP đến email: {email}")
                
                # Cập nhật số lần gửi
                resend_count = int(user.get('resend_count', '0')) + 1
                self.update_resend_count(user_id, resend_count)
                
                # Emit signal thành công
                self.otp_sent_success.emit(user)
                return True
            else:
                logger.error(f"Không thể gửi email OTP đến: {email}")
                self.otp_sent_failed.emit("Không thể gửi email")
                return False
            
        except Exception as e:
            error_msg = f"Lỗi khi gửi OTP: {str(e)}"
            logger.error(error_msg)
            self.otp_sent_failed.emit(error_msg)
            return False
        
    def update_resend_count(self, user_id, count):
        """Cập nhật số lần gửi lại OTP"""
        try:
            url = f"{self.supabase_url}/rest/v1/users?id=eq.{user_id}"
            data = {
                "resend_count": str(count),
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            response = requests.patch(url, headers=self.headers, json=data)
            
            if response.status_code == 204:
                logger.debug(f"Đã cập nhật số lần gửi lại OTP: {count}")
                return True
            else:
                logger.error(f"Lỗi khi cập nhật số lần gửi lại OTP: {response.status_code}")
                return False
            
        except Exception as e:
            logger.error(f"Lỗi khi cập nhật số lần gửi lại OTP: {str(e)}")
            return False
    
    def verify_account(self, user_id, activation_token):
        """Xác thực tài khoản"""
        try:
            logger.info(f"Đang xác thực tài khoản: {user_id}")
            logger.debug(f"Token kích hoạt: {activation_token[:8]}...")
            
            # Kiểm tra kết nối internet
            if not self.check_internet_connection():
                error_msg = "Không có kết nối internet"
                logger.error(error_msg)
                return False
                
            logger.debug("Kết nối internet OK")
            
            # Tìm user với ID - Đảm bảo ID là số nguyên
            try:
                # Cố gắng chuyển đổi user_id thành số nguyên nếu đó là chuỗi
                if isinstance(user_id, str):
                    user_id = int(user_id)
            except ValueError:
                error_msg = "ID người dùng không hợp lệ"
                logger.error(f"Xác thực thất bại: {error_msg}")
                return False
            
            url = f"{self.supabase_url}/rest/v1/users?id=eq.{user_id}&select=*"
            response = requests.get(url, headers=self.headers)
            logger.debug(f"API response code cho get user: {response.status_code}")
            logger.debug(f"API response: {response.text[:100]}...")
            
            if response.status_code != 200 or not response.json():
                error_msg = "Không tìm thấy tài khoản"
                logger.error(f"Xác thực thất bại: {error_msg}")
                return False
                
            user = response.json()[0]
            logger.debug(f"Tìm thấy tài khoản: {user['email']}")
            logger.debug(f"Trạng thái tài khoản: {user['status']}")
            logger.debug(f"Token xác thực từ DB: {user['activation_token'][:8]}... vs {activation_token[:8]}...")
            
            # Kiểm tra token
            if user['activation_token'] != activation_token:
                error_msg = "Token xác thực không hợp lệ"
                logger.error(f"Xác thực thất bại: {error_msg}")
                return False
                
            logger.debug("Token xác thực hợp lệ")
            
            # Nếu đã xác thực rồi
            if user['status'] != 'pending':
                logger.info("Tài khoản đã được xác thực trước đó")
                return True
                
            # Cập nhật trạng thái tài khoản
            timestamp = datetime.datetime.now().isoformat()
            today = datetime.date.today().isoformat()
            end_date = (datetime.date.today() + datetime.timedelta(days=7)).isoformat()
            
            update_data = {
                "status": "trial",
                "activation_token": None,  # Xóa token sau khi xác thực
                "subscription_type": "trial",
                "subscription_start_date": today,
                "subscription_end_date": end_date,
                "updated_at": timestamp
            }
            
            update_url = f"{self.supabase_url}/rest/v1/users?id=eq.{user_id}"
            update_headers = self.headers.copy()
            update_headers["Prefer"] = "return=representation"  # Yêu cầu trả về data sau khi cập nhật
            
            logger.debug(f"Đang gửi request update với data: {update_data}")
            update_response = requests.patch(update_url, headers=update_headers, json=update_data)
            logger.debug(f"API update response code: {update_response.status_code}")
            logger.debug(f"API update response: {update_response.text[:100]}...")
            
            if update_response.status_code == 200 or update_response.status_code == 204:
                logger.info(f"Xác thực tài khoản thành công: {user['email']}")
                return True
            else:
                error_msg = f"Lỗi cập nhật trạng thái: {update_response.text}"
                logger.error(f"Xác thực thất bại: {error_msg}")
                return False
                
        except Exception as e:
            error_msg = f"Lỗi xác thực: {str(e)}"
            logger.exception(error_msg)
            return False
    
    def reset_password_request(self, email):
        """Gửi yêu cầu đặt lại mật khẩu"""
        try:
            logger.info(f"Đang gửi yêu cầu đặt lại mật khẩu: {email}")
            
            # Kiểm tra kết nối internet
            if not self.check_internet_connection():
                error_msg = "Không có kết nối internet"
                logger.error(error_msg)
                self.password_reset_failed.emit(error_msg)
                return
                
            logger.debug("Kết nối internet OK")
            
            # Tìm user với email
            user = self._get_user_by_email(email)
            if not user:
                error_msg = "Email không tồn tại trong hệ thống"
                logger.error(f"Đặt lại mật khẩu thất bại: {error_msg}")
                self.password_reset_failed.emit(error_msg)
                return
                
            logger.debug(f"Tìm thấy tài khoản: {user['email']} (ID: {user['id']})")
            
            # Tạo token đặt lại mật khẩu
            reset_token = str(uuid.uuid4())
            logger.debug(f"Token đặt lại mật khẩu được tạo: {reset_token[:8]}...")
            
            # Cập nhật token vào DB
            update_data = {
                "reset_token": reset_token,
                "reset_token_expires": (datetime.datetime.now() + datetime.timedelta(hours=24)).isoformat(),
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            update_url = f"{self.supabase_url}/rest/v1/users?id=eq.{user['id']}"
            update_response = requests.patch(update_url, headers=self.headers, json=update_data)
            logger.debug(f"API update response code: {update_response.status_code}")
            
            if update_response.status_code == 200 or update_response.status_code == 204:
                # Gửi email đặt lại mật khẩu
                logger.info(f"Cập nhật token thành công, gửi email đặt lại mật khẩu cho: {email}")
                # TODO: Implement email sending function here
                
                # Phát signal thành công
                logger.info(f"Gửi yêu cầu đặt lại mật khẩu thành công: {email}")
                self.password_reset_sent.emit()
            else:
                error_msg = f"Lỗi cập nhật token: {update_response.text}"
                logger.error(f"Đặt lại mật khẩu thất bại: {error_msg}")
                self.password_reset_failed.emit(error_msg)
                
        except Exception as e:
            error_msg = f"Lỗi yêu cầu đặt lại mật khẩu: {str(e)}"
            logger.exception(error_msg)
            self.password_reset_failed.emit(error_msg)
    
    def logout(self):
        """Đăng xuất"""
        try:
            # Deactivate device
            if self.current_device:
                self._deactivate_device(self.current_device['id'])
            
            # Xóa thông tin người dùng hiện tại
            self.current_user = None
            self.current_device = None
            
            # Dừng timer
            self.check_timer.stop()
            
            # Xóa token xác thực
            self._delete_auth_token()
            
            # Phát signal đăng xuất thành công
            self.logout_success.emit()
            
            return True
        except Exception as e:
            print(f"Lỗi khi đăng xuất: {e}")
            return False
    
    def check_account_status(self):
        """Kiểm tra trạng thái tài khoản"""
        if not self.current_user:
            return
        
        try:
            # Lấy thông tin người dùng mới nhất
            user = self._get_user_by_id(self.current_user['id'])
            if not user:
                return
            
            # Cập nhật thông tin người dùng
            self.current_user = user
            
            # Kiểm tra thiết bị
            if self.current_device:
                device = self._get_active_device(user['id'], self.current_device['device_id'])
                if not device:
                    # Thiết bị đã bị đăng xuất từ thiết bị khác
                    self._delete_auth_token()
                    self.current_user = None
                    self.current_device = None
                    self.check_timer.stop()
                    self.logout_success.emit()
                    return
            
            # Kiểm tra trạng thái tài khoản
            status = user['status']
            
            # Nếu tài khoản đã hết hạn
            if status in ["trial", "premium"]:
                # Kiểm tra ngày hết hạn
                end_date = datetime.datetime.fromisoformat(user['subscription_end_date'])
                now = datetime.datetime.now()
                
                if end_date < now:
                    # Tài khoản đã hết hạn, cập nhật trạng thái
                    url = f"{self.supabase_url}/rest/v1/users?id=eq.{user['id']}"
                    data = {
                        "status": "expired",
                        "updated_at": now.isoformat()
                    }
                    
                    requests.patch(url, headers=self.headers, json=data)
                    
                    # Phát signal tài khoản hết hạn
                    self.account_expired.emit()
            
            # Cập nhật hoạt động thiết bị
            self.update_device_activity()
            
        except Exception as e:
            print(f"Lỗi khi kiểm tra trạng thái tài khoản: {e}")
    
    def get_subscription_days_left(self):
        """Lấy số ngày còn lại của gói dịch vụ"""
        if not self.current_user:
            return 0
        
        try:
            end_date = datetime.datetime.fromisoformat(self.current_user['subscription_end_date'])
            now = datetime.datetime.now()
            
            # Nếu đã hết hạn
            if end_date < now:
                return 0
            
            # Tính số ngày còn lại
            delta = end_date - now
            return delta.days
            
        except Exception as e:
            print(f"Lỗi khi tính ngày còn lại: {e}")
            return 0
    
    def upgrade_account(self, payment_data):
        """Nâng cấp tài khoản"""
        try:
            logger.info(f"Đang nâng cấp tài khoản")
            
            if not self.current_user:
                logger.error("Không thể nâng cấp: Chưa đăng nhập")
                return False, "Chưa đăng nhập"
                
            user_id = self.current_user['id']
            
            # Đảm bảo user_id là số nguyên
            if isinstance(user_id, str):
                try:
                    user_id = int(user_id)
                except ValueError:
                    logger.error("ID người dùng không hợp lệ")
                    return False, "ID người dùng không hợp lệ"
                    
            logger.debug(f"Nâng cấp tài khoản cho user_id: {user_id}")
            
            # Tạo thông tin thanh toán
            payment = {
                "user_id": user_id,
                "amount": payment_data.get('amount', 299000),
                "currency": payment_data.get('currency', 'VND'),
                "status": "completed",
                "payment_date": datetime.datetime.now().isoformat(),
                "created_at": datetime.datetime.now().isoformat(),
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            # Lưu thông tin thanh toán
            url = f"{self.supabase_url}/rest/v1/payments"
            headers = self.headers.copy()
            headers["Prefer"] = "return=representation"
            
            response = requests.post(url, headers=headers, json=payment)
            logger.debug(f"API payments response code: {response.status_code}")
            
            if response.status_code != 201 and response.status_code != 200:
                logger.error(f"Lỗi khi lưu thông tin thanh toán: {response.text}")
                return False, "Lỗi khi lưu thông tin thanh toán"
                
            # Cập nhật thông tin người dùng
            duration = payment_data.get('duration', 30) # Số ngày sử dụng
            today = datetime.date.today()
            end_date = today + datetime.timedelta(days=duration)
            
            update_data = {
                "subscription_type": "premium",
                "subscription_start_date": today.isoformat(),
                "subscription_end_date": end_date.isoformat(),
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            update_url = f"{self.supabase_url}/rest/v1/users?id=eq.{user_id}"
            update_headers = self.headers.copy()
            update_headers["Prefer"] = "return=representation"
            
            update_response = requests.patch(update_url, headers=update_headers, json=update_data)
            logger.debug(f"API update user response code: {update_response.status_code}")
            
            if update_response.status_code == 204 or update_response.status_code == 200:
                # Lấy thông tin người dùng đã cập nhật
                if update_response.status_code == 200 and update_response.json():
                    updated_user = update_response.json()
                    if isinstance(updated_user, list) and len(updated_user) > 0:
                        self.current_user = updated_user[0]
                    else:
                        self.current_user.update(update_data)
                else:
                    self.current_user.update(update_data)
                
                logger.info(f"Nâng cấp tài khoản thành công cho user: {self.current_user.get('email')}")
                return True, None
                
            logger.error(f"Lỗi khi cập nhật thông tin tài khoản: {update_response.text}")
            return False, "Lỗi khi cập nhật thông tin tài khoản"
            
        except Exception as e:
            logger.exception(f"Lỗi nâng cấp tài khoản: {str(e)}")
            return False, f"Lỗi nâng cấp tài khoản: {str(e)}"
    
    def activate_email_from_link(self, token):
        """
        Kích hoạt email từ link mà Supabase gửi
        Token truyền vào là mã xác thực từ link kích hoạt email
        """
        try:
            logger.info(f"Đang kích hoạt email từ link với token: {token[:8]}...")
            
            # Kiểm tra kết nối internet
            if not self.check_internet_connection():
                error_msg = "Không có kết nối internet"
                logger.error(error_msg)
                return False, error_msg
                
            logger.debug("Kết nối internet OK")
            
            # Tìm user với activation_token
            url = f"{self.supabase_url}/rest/v1/users?activation_token=eq.{token}&select=*"
            response = requests.get(url, headers=self.headers)
            logger.debug(f"API response code cho get user by token: {response.status_code}")
            
            if response.status_code != 200 or not response.json():
                error_msg = "Token kích hoạt không hợp lệ hoặc đã hết hạn"
                logger.error(f"Kích hoạt email thất bại: {error_msg}")
                return False, error_msg
                
            user = response.json()[0]
            user_id = user['id']  # ID sẽ là số nguyên từ Supabase
            email = user['email']
            logger.debug(f"Tìm thấy tài khoản: {email} (ID: {user_id})")
            
            # Nếu đã kích hoạt rồi
            if user['status'] != 'pending':
                logger.info(f"Tài khoản đã được kích hoạt trước đó: {email}")
                return True, "Tài khoản đã được kích hoạt"
                
            # Cập nhật trạng thái tài khoản
            timestamp = datetime.datetime.now().isoformat()
            today = datetime.date.today().isoformat()
            end_date = (datetime.date.today() + datetime.timedelta(days=7)).isoformat()
            
            update_data = {
                "status": "trial",
                "activation_token": None,  # Xóa token sau khi xác thực
                "subscription_type": "trial",
                "subscription_start_date": today,
                "subscription_end_date": end_date,
                "updated_at": timestamp
            }
            
            update_url = f"{self.supabase_url}/rest/v1/users?id=eq.{user_id}"
            update_headers = self.headers.copy()
            update_headers["Prefer"] = "return=representation"  # Yêu cầu trả về data sau khi cập nhật
            
            logger.debug(f"Đang gửi request kích hoạt cho email: {email}")
            update_response = requests.patch(update_url, headers=update_headers, json=update_data)
            logger.debug(f"API update response code: {update_response.status_code}")
            
            if update_response.status_code == 200 or update_response.status_code == 204:
                logger.info(f"Kích hoạt email thành công: {email}")
                return True, "Kích hoạt tài khoản thành công"
            else:
                error_msg = f"Lỗi cập nhật trạng thái: {update_response.text}"
                logger.error(f"Kích hoạt email thất bại: {error_msg}")
                return False, error_msg
                
        except Exception as e:
            error_msg = f"Lỗi kích hoạt email: {str(e)}"
            logger.exception(error_msg)
            return False, error_msg
    
    def verify_otp(self, otp, user_data):
        """
        Xác thực mã OTP
        
        Args:
            otp (str): Mã OTP 4 chữ số cần xác thực
            user_data (dict): Thông tin người dùng, phải có key 'id'
            
        Returns:
            bool: True nếu xác thực thành công, False nếu thất bại
        """
        try:
            # Kiểm tra dữ liệu đầu vào
            if not otp or not user_data or 'id' not in user_data:
                error_msg = "Thiếu thông tin xác thực"
                logger.error(error_msg)
                self.otp_verify_failed.emit(error_msg)
                return False
                
            user_id = user_data['id']
            
            # Kiểm tra OTP có đúng định dạng không
            if len(otp) != 4 or not otp.isdigit():
                error_msg = "Mã OTP không hợp lệ"
                logger.error(error_msg)
                self.otp_verify_failed.emit(error_msg)
                return False
            
            logger.debug(f"Kiểm tra OTP {otp} cho user ID: {user_id}")
                
            # Lấy thông tin OTP từ database
            url = f"{self.supabase_url}/rest/v1/users?id=eq.{user_id}&select=otp_code,otp_expiry,status"
            response = requests.get(url, headers=self.headers)
            
            if response.status_code != 200 or not response.json():
                error_msg = "Không tìm thấy thông tin xác thực"
                logger.error(error_msg)
                self.otp_verify_failed.emit(error_msg)
                return False
                
            stored_data = response.json()[0]
            stored_otp = stored_data.get('otp_code')
            expiry_time = stored_data.get('otp_expiry')
            current_status = stored_data.get('status', 'pending')
            
            logger.debug(f"OTP đã lưu: {stored_otp}, OTP nhập vào: {otp}")
            
            # Kiểm tra OTP có khớp không
            if not stored_otp or stored_otp != otp:
                error_msg = "Mã xác thực không đúng"
                logger.error(error_msg)
                self.otp_verify_failed.emit(error_msg)
                return False
                
            # Kiểm tra thời hạn
            if expiry_time:
                expiry = datetime.datetime.fromisoformat(expiry_time)
                if datetime.datetime.now() > expiry:
                    error_msg = "Mã xác thực đã hết hạn"
                    logger.error(error_msg)
                    self.otp_verify_failed.emit(error_msg)
                    return False
                    
            # Cập nhật trạng thái người dùng
            update_url = f"{self.supabase_url}/rest/v1/users?id=eq.{user_id}"
            
            # Chuẩn bị dữ liệu cập nhật
            current_time = datetime.datetime.now().isoformat()
            today = datetime.date.today().isoformat()
            end_date = (datetime.date.today() + datetime.timedelta(days=7)).isoformat()
            
            update_data = {
                "status": "trial",  # Đổi trạng thái thành trial (dùng thử)
                "verified_at": current_time,
                "updated_at": current_time,
                "subscription_start_date": today,
                "subscription_end_date": end_date
            }
            
            # Gửi yêu cầu cập nhật
            update_headers = self.headers.copy()
            update_headers["Prefer"] = "return=minimal"  # Không cần phản hồi đầy đủ
            
            logger.debug(f"Cập nhật trạng thái người dùng từ '{current_status}' sang 'trial' với data: {update_data}")
            update_response = requests.patch(update_url, headers=update_headers, json=update_data)
            
            if update_response.status_code == 204 or update_response.status_code == 200:
                logger.info(f"Xác thực OTP thành công cho user ID: {user_id}, trạng thái: trial")
                # Cập nhật thành công, trả về user data hiện tại
                self.otp_verify_success.emit(user_data)
                return True
            else:
                error_msg = f"Không thể cập nhật trạng thái người dùng. Error: {update_response.status_code} - {update_response.text}"
                logger.error(error_msg)
                self.otp_verify_failed.emit("Xác thực thành công nhưng không thể cập nhật trạng thái tài khoản")
                return False
                
        except Exception as e:
            error_msg = f"Lỗi khi xác thực OTP: {str(e)}"
            logger.exception(error_msg)
            self.otp_verify_failed.emit(error_msg)
            return False
    
    def resend_otp(self, user_data):
        """
        Gửi lại mã OTP
        
        Args:
            user_data (dict): Thông tin người dùng, phải có key 'id'
            
        Returns:
            bool: True nếu gửi lại thành công, False nếu thất bại
        """
        try:
            # Kiểm tra dữ liệu đầu vào
            if not user_data or 'id' not in user_data:
                error_msg = "Thiếu thông tin người dùng"
                logger.error(error_msg)
                self.otp_sent_failed.emit(error_msg)
                return False
                
            user_id = user_data['id']
            logger.info(f"Đang gửi lại mã OTP cho user ID: {user_id}")
            
            # Tạo mã OTP mới
            new_otp = self.generate_otp()
            logger.debug(f"Đã tạo mã OTP mới: {new_otp}")
            
            # Cập nhật mã OTP trong database
            result = self.save_otp_to_user(user_id, new_otp)
            if not result:
                error_msg = "Không thể lưu mã OTP mới"
                logger.error(error_msg)
                self.otp_sent_failed.emit(error_msg)
                return False
                
            # Gửi email với mã OTP mới
            send_result = self.send_otp(user_id)
            if not send_result:
                error_msg = "Không thể gửi email với mã OTP mới"
                logger.error(error_msg)
                self.otp_sent_failed.emit(error_msg)
                return False
                
            logger.info(f"Đã gửi lại mã OTP thành công cho user ID: {user_id}")
            
            # Cập nhật thông tin người dùng để trả về trong signal
            user = self._get_user_by_id(user_id)
            self.otp_sent_success.emit(user)
            
            return True
            
        except Exception as e:
            error_msg = f"Lỗi khi gửi lại mã OTP: {str(e)}"
            logger.exception(error_msg)
            self.otp_sent_failed.emit(error_msg)
            return False 