"""
Module quản lý kích hoạt của ứng dụng, tách biệt logic xử lý từ UI
"""
import logging
import traceback
import time
from datetime import datetime, timedelta

from supabase_module import get_supabase_manager

class ActivateService:
    """
    Lớp xử lý logic kích hoạt, đăng ký, kiểm tra trạng thái
    """
    
    def __init__(self, device_id=None, app_id="autovideo", cache=None):
        """
        Khởi tạo service
        
        Args:
            device_id (str): ID thiết bị
            app_id (str): ID ứng dụng, mặc định là "autovideo"
            cache: Đối tượng cache (tùy chọn)
        """
        self.logger = logging.getLogger("ActivateService")
        self.device_id = device_id
        self.app_id = app_id
        self.cache = cache
        self.supabase_service = get_supabase_manager()
        
        # Trạng thái mặc định
        self.activation_status = {
            'activated': False,
            'status': 'inactive',
            'active': False,
            'has_subscription': False,
            'trial': {
                'is_trial': False,
                'is_expired': False,
                'days_left': 0
            }
        }
        
    def check_activation_status(self):
        """
        Kiểm tra trạng thái kích hoạt của thiết bị
        
        Returns:
            dict: Trạng thái kích hoạt
        """
        try:
            if not self.supabase_service:
                return self.activation_status
            
            # Kiểm tra nếu có cache hợp lệ, sử dụng cache
            cache_key = f"activation_status_{self.device_id}"
            if self.cache and hasattr(self.cache, 'has_valid') and self.cache.has_valid(cache_key):
                cached_status = self.cache.get(cache_key)
                if cached_status:
                    return cached_status
            
            # Không có cache hoặc cache hết hạn, gọi API
            try:
                if hasattr(self.supabase_service, 'check_activation_status'):
                    status = self.supabase_service.check_activation_status(self.device_id, self.app_id)
                    
                    if status:
                        self.activation_status = status
                        # Lưu vào cache nếu có
                        if self.cache and hasattr(self.cache, 'set'):
                            self.cache.set(cache_key, status)
            except Exception as e:
                self.logger.error(f"Lỗi khi kiểm tra trạng thái kích hoạt: {str(e)}")
                traceback.print_exc()
            
            return self.activation_status
                
        except Exception as e:
            self.logger.error(f"Lỗi khi kiểm tra trạng thái kích hoạt: {str(e)}")
            traceback.print_exc()
            return self.activation_status
    
    def create_trial_subscription(self, trial_days):
        """
        Tạo tài khoản dùng thử
        
        Args:
            trial_days (int): Số ngày dùng thử
            
        Returns:
            dict: Thông tin đăng ký sau khi tạo, hoặc None nếu lỗi
        """
        try:
            if not self.supabase_service:
                self.logger.error("Không thể tạo tài khoản dùng thử: supabase_service chưa được khởi tạo")
                return None
                
            subscription = self.supabase_service.create_trial_subscription(
                self.device_id, 
                self.app_id, 
                trial_days
            )
            
            if subscription:
                # Cập nhật cache
                if self.cache and hasattr(self.cache, 'set'):
                    cache_key = f"subscription_info_{self.device_id}"
                    self.cache.set(cache_key, subscription)
                    
                    # Cập nhật cache trạng thái kích hoạt
                    self.check_activation_status()
                
                return subscription
                
            return None
        except Exception as e:
            self.logger.error(f"Lỗi khi tạo tài khoản dùng thử: {str(e)}")
            traceback.print_exc()
            return None
    
    def activate_device(self, activation_code):
        """
        Kích hoạt thiết bị bằng mã kích hoạt
        
        Args:
            activation_code (str): Mã kích hoạt
            
        Returns:
            tuple: (bool, dict) - (Thành công/thất bại, Thông tin kích hoạt hoặc thông báo lỗi)
        """
        try:
            if not self.supabase_service:
                self.logger.error("Không thể kích hoạt thiết bị: supabase_service chưa được khởi tạo")
                return False, {"error": "Chưa khởi tạo kết nối đến server"}
                
            result = self.supabase_service.activate_device(activation_code, self.device_id)
            
            if result and isinstance(result, dict) and not result.get('error'):
                # Kích hoạt thành công
                # Cập nhật cache
                if self.cache and hasattr(self.cache, 'set'):
                    cache_key = f"activation_status_{self.device_id}"
                    self.cache.set(cache_key, result)
                
                return True, result
            else:
                # Kích hoạt thất bại
                error_msg = result.get('error', 'Không rõ lỗi') if isinstance(result, dict) else str(result)
                return False, {"error": error_msg}
                
        except Exception as e:
            self.logger.error(f"Lỗi khi kích hoạt thiết bị: {str(e)}")
            traceback.print_exc()
            return False, {"error": str(e)}
    
    def get_subscription_info(self):
        """
        Lấy thông tin đăng ký
        
        Returns:
            dict: Thông tin đăng ký
        """
        try:
            if not self.supabase_service:
                self.logger.error("Không thể lấy thông tin đăng ký: supabase_service chưa được khởi tạo")
                return None
                
            # Kiểm tra cache
            cache_key = f"subscription_info_{self.device_id}"
            if self.cache and hasattr(self.cache, 'has_valid') and self.cache.has_valid(cache_key):
                return self.cache.get(cache_key)
                
            # Không có cache, gọi API
            subscription_info = self.supabase_service.get_subscription_info(self.device_id, self.app_id)
            
            if subscription_info:
                # Cập nhật cache
                if self.cache and hasattr(self.cache, 'set'):
                    self.cache.set(cache_key, subscription_info)
                
                return subscription_info
                
            return None
        except Exception as e:
            self.logger.error(f"Lỗi khi lấy thông tin đăng ký: {str(e)}")
            traceback.print_exc()
            return None
    
    def get_user_info(self):
        """
        Lấy thông tin người dùng
        
        Returns:
            dict: Thông tin người dùng
        """
        try:
            if not self.supabase_service:
                self.logger.error("Không thể lấy thông tin người dùng: supabase_service chưa được khởi tạo")
                return None
                
            # Kiểm tra cache
            cache_key = f"user_info_{self.device_id}"
            if self.cache and hasattr(self.cache, 'has_valid') and self.cache.has_valid(cache_key):
                return self.cache.get(cache_key)
                
            # Không có cache, gọi API
            user_info = self.supabase_service.get_user_info(self.device_id)
            
            if user_info:
                # Cập nhật cache
                if self.cache and hasattr(self.cache, 'set'):
                    self.cache.set(cache_key, user_info)
                
                return user_info
                
            return None
        except Exception as e:
            self.logger.error(f"Lỗi khi lấy thông tin người dùng: {str(e)}")
            traceback.print_exc()
            return None
    
    def update_user_info(self, name, email, phone):
        """
        Cập nhật thông tin người dùng
        
        Args:
            name (str): Tên người dùng
            email (str): Email
            phone (str): Số điện thoại
            
        Returns:
            bool: True nếu thành công, False nếu thất bại
        """
        try:
            if not self.supabase_service:
                self.logger.error("Không thể cập nhật thông tin người dùng: supabase_service chưa được khởi tạo")
                return False
                
            # Tạo dữ liệu cập nhật
            update_data = {
                'user_name': name,
                'user_email': email,
                'user_phone': phone
            }
            
            # Gọi API cập nhật
            if hasattr(self.supabase_service, 'update_user_info'):
                result = self.supabase_service.update_user_info(self.device_id, update_data)
                
                if result:
                    # Cập nhật cache
                    if self.cache and hasattr(self.cache, 'invalidate'):
                        cache_key = f"user_info_{self.device_id}"
                        self.cache.invalidate(cache_key)
                    
                    return True
            
            return False
        except Exception as e:
            self.logger.error(f"Lỗi khi cập nhật thông tin người dùng: {str(e)}")
            traceback.print_exc()
            return False
    
    def generate_license_key(self, customer_info):
        """
        Tạo mã kích hoạt từ thông tin khách hàng
        
        Args:
            customer_info (dict): Thông tin khách hàng, bao gồm name, email, purchase_date
            
        Returns:
            str: Mã kích hoạt
        """
        try:
            if not self.supabase_service:
                self.logger.error("Không thể tạo mã kích hoạt: supabase_service chưa được khởi tạo")
                return None
                
            # Kiểm tra nếu có API tạo mã kích hoạt
            if hasattr(self.supabase_service, 'generate_license_key'):
                return self.supabase_service.generate_license_key(customer_info)
                
            # Hoặc nếu có ở trong service user
            if hasattr(self.supabase_service, 'user') and hasattr(self.supabase_service.user, 'generate_license_key'):
                return self.supabase_service.user.generate_license_key(customer_info)
                
            # Hoặc tạo mã kích hoạt ngay trong service này
            import hashlib
            import time
            import random
            import string
            
            # Tạo chuỗi duy nhất từ thông tin khách hàng và thời gian hiện tại
            timestamp = int(time.time())
            random_str = ''.join(random.choices(string.ascii_uppercase + string.digits, k=8))
            
            data = f"{customer_info.get('name', '')}-{customer_info.get('email', '')}-{timestamp}-{random_str}"
            
            # Tạo hash từ chuỗi duy nhất
            hash_obj = hashlib.md5(data.encode())
            md5_hash = hash_obj.hexdigest()
            
            # Tạo mã kích hoạt theo format XXXX-XXXX-XXXX-XXXX
            license_key = '-'.join([md5_hash[i:i+4].upper() for i in range(0, 16, 4)])
            
            # Lưu thông tin vào database nếu có API
            if hasattr(self.supabase_service, 'create_license'):
                license_data = {
                    'license_key': license_key,
                    'customer_name': customer_info.get('name', ''),
                    'customer_email': customer_info.get('email', ''),
                    'purchase_date': customer_info.get('purchase_date', datetime.now().strftime('%Y-%m-%d')),
                    'created_at': datetime.now().strftime('%Y-%m-%d %H:%M:%S')
                }
                self.supabase_service.create_license(license_data)
            
            return license_key
        except Exception as e:
            self.logger.error(f"Lỗi khi tạo mã kích hoạt: {str(e)}")
            traceback.print_exc()
            return None 