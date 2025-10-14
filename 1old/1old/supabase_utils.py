import json
import os
import hashlib
import requests
import logging

logger = logging.getLogger('supabase_auth')

class SupabaseUtils:
    def __init__(self, client):
        """
        Khởi tạo module tiện ích
        
        Args:
            client: SupabaseClient chính
        """
        self.client = client
    
    def _hash_password(self, password):
        """Mã hóa mật khẩu với SHA-256"""
        return hashlib.sha256(password.encode()).hexdigest()
    
    def _save_auth_token(self, user_data):
        """Lưu token xác thực vào file cục bộ"""
        try:
            with open(self.client.auth_path, 'w') as f:
                json.dump(user_data, f)
            return True
        except Exception as e:
            logger.error(f"Lỗi khi lưu token: {e}")
            return False
    
    def _load_auth_token(self):
        """Đọc token xác thực từ file cục bộ"""
        try:
            if os.path.exists(self.client.auth_path):
                with open(self.client.auth_path, 'r') as f:
                    return json.load(f)
            return None
        except Exception as e:
            logger.error(f"Lỗi khi đọc token: {e}")
            return None
    
    def _delete_auth_token(self):
        """Xóa file token xác thực"""
        try:
            if os.path.exists(self.client.auth_path):
                os.remove(self.client.auth_path)
            return True
        except Exception as e:
            logger.error(f"Lỗi khi xóa token: {e}")
            return False
    
    def check_internet_connection(self):
        """Kiểm tra kết nối internet"""
        try:
            requests.get("https://www.google.com", timeout=5)
            return True
        except:
            return False 