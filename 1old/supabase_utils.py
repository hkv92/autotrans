import json
import os
import hashlib
import requests
import logging
import socket
import uuid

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
        """
        Mã hóa mật khẩu với bcrypt (an toàn hơn SHA-256)
        
        Args:
            password (str): Mật khẩu cần mã hóa
            
        Returns:
            str: Mật khẩu đã mã hóa
        """
        try:
            import bcrypt
            # Tạo salt ngẫu nhiên và hash mật khẩu với bcrypt
            salt = bcrypt.gensalt(rounds=12)  # 12 rounds là mức bảo mật tốt, cân bằng giữa an toàn và hiệu năng
            hashed = bcrypt.hashpw(password.encode(), salt)
            return hashed.decode()  # Chuyển bytes thành string để lưu vào database
        except ImportError:
            # Fallback về SHA-256 nếu không có bcrypt
            logger.warning("Không tìm thấy thư viện bcrypt, sử dụng SHA-256 để hash mật khẩu (kém an toàn hơn)")
            return hashlib.sha256(password.encode()).hexdigest()
    
    def verify_password(self, stored_password, provided_password):
        """
        Xác thực mật khẩu
        
        Args:
            stored_password (str): Mật khẩu đã hash lưu trong database
            provided_password (str): Mật khẩu người dùng nhập vào
            
        Returns:
            bool: True nếu mật khẩu đúng, False nếu sai
        """
        try:
            import bcrypt
            # Kiểm tra xem stored_password có phải là bcrypt hash không
            if stored_password.startswith('$2'):
                # Đây là bcrypt hash
                return bcrypt.checkpw(provided_password.encode(), stored_password.encode())
            else:
                # Đây là SHA-256 hash (từ phiên bản cũ)
                hashed = hashlib.sha256(provided_password.encode()).hexdigest()
                return hashed == stored_password
        except ImportError:
            # Fallback về SHA-256 nếu không có bcrypt
            hashed = hashlib.sha256(provided_password.encode()).hexdigest()
            return hashed == stored_password
    
    def _generate_encryption_key(self):
        """
        Tạo và lưu khóa mã hóa dựa trên thông tin phần cứng
        
        Returns:
            bytes: Khóa mã hóa 32 bytes
        """
        try:
            # Sử dụng kết hợp hostname + MAC address + chuỗi cố định để tạo khóa
            hostname = socket.gethostname()
            mac = ':'.join(['{:02x}'.format((uuid.getnode() >> elements) & 0xff) for elements in range(0, 8*6, 8)][::-1])
            
            # Thêm chuỗi salt cố định để tăng tính bảo mật (thay đổi chuỗi này sẽ vô hiệu hóa các file token cũ)
            base_string = f"{hostname}:{mac}:autovideo_salt_key"
            
            # Tạo khóa 32 bytes từ SHA-256 hash
            key = hashlib.sha256(base_string.encode()).digest()
            return key
        except Exception as e:
            logger.error(f"Lỗi khi tạo khóa mã hóa: {str(e)}")
            # Tạo khóa ngẫu nhiên
            return hashlib.sha256(str(uuid.uuid4()).encode()).digest()

    def _save_auth_token(self, user_data):
        """
        Lưu token xác thực vào file cục bộ có mã hóa
        
        Args:
            user_data (dict): Thông tin người dùng cần lưu
            
        Returns:
            bool: True nếu lưu thành công, False nếu thất bại
        """
        try:
            # Mã hóa dữ liệu trước khi lưu
            try:
                from cryptography.fernet import Fernet
                from cryptography.hazmat.primitives import hashes
                from cryptography.hazmat.primitives.kdf.pbkdf2 import PBKDF2HMAC
                import base64
                
                # Serialize dữ liệu thành JSON
                json_data = json.dumps(user_data).encode()
                
                # Tạo khóa mã hóa từ thông tin thiết bị
                key = self._generate_encryption_key()
                
                # Tạo Fernet cipher với khóa
                fernet_key = base64.urlsafe_b64encode(key)
                cipher = Fernet(fernet_key)
                
                # Mã hóa dữ liệu
                encrypted_data = cipher.encrypt(json_data)
                
                # Lưu vào file
                with open(self.client.auth_path, 'wb') as f:
                    f.write(encrypted_data)
                    
                logger.debug(f"Đã lưu và mã hóa token xác thực thành công")
                return True
                
            except ImportError:
                # Fallback nếu không có thư viện cryptography
                logger.warning("Không tìm thấy thư viện cryptography, lưu token không mã hóa (kém an toàn)")
                with open(self.client.auth_path, 'w') as f:
                    json.dump(user_data, f)
                return True
                
        except Exception as e:
            logger.error(f"Lỗi khi lưu token: {str(e)}")
            return False

    def _load_auth_token(self):
        """
        Đọc token xác thực từ file cục bộ và giải mã
        
        Returns:
            dict hoặc None: Thông tin người dùng nếu đọc thành công, None nếu thất bại
        """
        try:
            if not os.path.exists(self.client.auth_path):
                return None
            
            try:
                from cryptography.fernet import Fernet
                import base64
                
                # Thử đọc dưới dạng file mã hóa trước
                try:
                    with open(self.client.auth_path, 'rb') as f:
                        encrypted_data = f.read()
                    
                    # Tạo khóa mã hóa từ thông tin thiết bị
                    key = self._generate_encryption_key()
                    
                    # Tạo Fernet cipher với khóa
                    fernet_key = base64.urlsafe_b64encode(key)
                    cipher = Fernet(fernet_key)
                    
                    # Giải mã dữ liệu
                    try:
                        decrypted_data = cipher.decrypt(encrypted_data)
                        user_data = json.loads(decrypted_data.decode())
                        logger.debug(f"Đã đọc và giải mã token xác thực thành công")
                        return user_data
                    except Exception as decrypt_error:
                        logger.warning(f"Không thể giải mã token, có thể là định dạng cũ: {str(decrypt_error)}")
                        # Fallback về đọc file JSON không mã hóa
                        with open(self.client.auth_path, 'r') as f:
                            return json.load(f)
                except Exception as binary_error:
                    logger.warning(f"Không thể đọc dưới dạng file mã hóa: {str(binary_error)}")
                    # Fallback về đọc file JSON không mã hóa
                    with open(self.client.auth_path, 'r') as f:
                        return json.load(f)
                    
            except ImportError:
                # Fallback nếu không có thư viện cryptography
                logger.warning("Không tìm thấy thư viện cryptography, đọc token không mã hóa")
                with open(self.client.auth_path, 'r') as f:
                    return json.load(f)
                
        except Exception as e:
            logger.error(f"Lỗi khi đọc token: {str(e)}")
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