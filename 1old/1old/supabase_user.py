import requests
import logging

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