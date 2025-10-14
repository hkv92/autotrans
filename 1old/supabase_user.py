import requests
import logging
import hashlib
import re

logger = logging.getLogger('supabase_auth')

class SupabaseUser:
    def __init__(self, client):
        """
        Khởi tạo module quản lý thông tin người dùng
        
        Args:
            client: SupabaseClient chính
        """
        self.client = client
    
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
                    
            url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}&select=*"
            response = requests.get(url, headers=self.client.headers)
            
            if response.status_code == 200 and response.json():
                return response.json()[0]
            return None
        except Exception as e:
            logger.error(f"Lỗi khi lấy thông tin người dùng: {e}")
            return None
    
    def _get_user_by_email(self, email):
        """Lấy thông tin người dùng theo email"""
        try:
            url = f"{self.client.supabase_url}/rest/v1/users?email=eq.{email}&select=*"
            response = requests.get(url, headers=self.client.headers)
            
            if response.status_code == 200 and response.json():
                return response.json()[0]
            return None
        except Exception as e:
            logger.error(f"Lỗi khi lấy thông tin người dùng: {e}")
            return None
    
    def set_verified(self, verified=True):
        """Đặt trạng thái xác thực cho người dùng"""
        self.client.is_verified = verified
        logger.info(f"Đã đặt trạng thái xác thực: {verified}")
        return self.client.is_verified
    
    def set_logged_in(self, logged_in=True, user_data=None):
        """Đặt trạng thái đăng nhập cho người dùng"""
        self.client.is_logged_in = logged_in
        
        if logged_in and user_data:
            # Cập nhật thông tin người dùng hiện tại
            self.client.current_user = user_data
            # Lưu token để đăng nhập tự động
            self.client.utils._save_auth_token(user_data)
            # Bắt đầu kiểm tra trạng thái tài khoản
            self.client.check_timer.start()
            
        logger.info(f"Đã đặt trạng thái đăng nhập: {logged_in} cho user: {user_data.get('email') if user_data else None}")
        return self.client.is_logged_in 
        
    def update_user_profile(self, user_id, update_data):
        """
        Cập nhật thông tin người dùng
        
        Args:
            user_id (int): ID của người dùng cần cập nhật
            update_data (dict): Dữ liệu cập nhật, có thể bao gồm:
                - full_name: Tên đầy đủ
                - phone: Số điện thoại
                - email: Email mới
                - password: Mật khẩu mới
                
        Returns:
            dict: Thông tin người dùng đã cập nhật nếu thành công
            False: Nếu cập nhật thất bại
        """
        try:
            # Kiểm tra kết nối internet
            if not self.client.utils.check_internet_connection():
                logger.error("Không có kết nối internet khi cập nhật thông tin người dùng")
                return False
                
            # Lấy thông tin người dùng hiện tại
            current_user = self._get_user_by_id(user_id)
            if not current_user:
                logger.error(f"Không tìm thấy người dùng với ID: {user_id}")
                return False
                
            # Chuẩn bị dữ liệu cập nhật
            user_update = {}
            
            # Cập nhật tên đầy đủ nếu có
            if 'full_name' in update_data and update_data['full_name']:
                user_update['full_name'] = re.sub(r'[\'";\\=]', '', update_data['full_name'].strip())
                
            # Cập nhật số điện thoại nếu có
            if 'phone' in update_data and update_data['phone']:
                user_update['phone'] = re.sub(r'[^0-9+]', '', update_data['phone'].strip())
                
            # Cập nhật email nếu có
            if 'email' in update_data and update_data['email']:
                # Kiểm tra định dạng email
                email = update_data['email'].strip().lower()
                if not re.match(r'^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$', email):
                    logger.error(f"Định dạng email không hợp lệ: {email}")
                    return False
                    
                # Kiểm tra xem email đã tồn tại chưa
                if email != current_user['email']:
                    existing_user = self._get_user_by_email(email)
                    if existing_user:
                        logger.error(f"Email đã tồn tại trong hệ thống: {email}")
                        return False
                        
                user_update['email'] = email
                
            # Cập nhật mật khẩu nếu có
            if 'password' in update_data and update_data['password']:
                # Hash mật khẩu
                password_hash = self.client.utils.hash_password(update_data['password'])
                user_update['password'] = password_hash
                
            # Nếu không có dữ liệu cập nhật, trả về False
            if not user_update:
                logger.warning("Không có dữ liệu cập nhật")
                return False
                
            # Cập nhật thời gian cập nhật
            from datetime import datetime
            user_update['updated_at'] = datetime.now().isoformat()
            
            # Cập nhật lên server
            url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}"
            response = requests.patch(url, headers=self.client.headers, json=user_update)
            
            if response.status_code != 204:
                logger.error(f"Lỗi khi cập nhật thông tin người dùng: {response.status_code} - {response.text}")
                return False
                
            # Lấy lại thông tin người dùng sau khi cập nhật
            updated_user = self._get_user_by_id(user_id)
            
            # Nếu đây là người dùng hiện tại, cập nhật thông tin
            if self.client.current_user and str(self.client.current_user.get('id')) == str(user_id):
                self.client.current_user = updated_user
                # Cập nhật lại token nếu email hoặc mật khẩu đã thay đổi
                if 'email' in user_update or 'password' in user_update:
                    self.client.utils._save_auth_token(updated_user)
                    
            logger.info(f"Đã cập nhật thông tin người dùng: {user_id}")
            return updated_user
            
        except Exception as e:
            logger.exception(f"Lỗi khi cập nhật thông tin người dùng: {str(e)}")
            return False 
            
    def verify_password(self, user_id, password):
        """
        Xác thực mật khẩu của người dùng
        
        Args:
            user_id (int): ID của người dùng cần xác thực
            password (str): Mật khẩu cần kiểm tra
            
        Returns:
            bool: True nếu mật khẩu đúng, False nếu sai
        """
        try:
            # Kiểm tra kết nối internet
            if not self.client.utils.check_internet_connection():
                logger.error("Không có kết nối internet khi xác thực mật khẩu")
                return False
                
            # Lấy thông tin người dùng hiện tại
            user = self._get_user_by_id(user_id)
            if not user:
                logger.error(f"Không tìm thấy người dùng với ID: {user_id}")
                return False
                
            # Hash mật khẩu để so sánh
            password_hash = hashlib.sha256(password.encode()).hexdigest()
            
            # So sánh với mật khẩu đã lưu
            if user['password'] == password_hash:
                logger.info(f"Xác thực mật khẩu thành công cho user: {user_id}")
                return True
            else:
                logger.warning(f"Xác thực mật khẩu thất bại cho user: {user_id}")
                return False
                
        except Exception as e:
            logger.exception(f"Lỗi khi xác thực mật khẩu: {str(e)}")
            return False 