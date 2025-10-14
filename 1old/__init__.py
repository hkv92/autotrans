"""
autoVideo - Phần mềm tự động hỗ trợ làm video
"""

import os
import sys
import platform
import socket
import uuid
import hashlib
import json
import logging
import datetime

# Đảm bảo rằng các đường dẫn tương đối hoạt động đúng
PROJECT_ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, PROJECT_ROOT)

# Cấu hình logging
logger = logging.getLogger('autoVideo')

# Chỉ thiết lập logger nếu chưa có handlers để tránh duplicate logs
if not logger.handlers:
    logger.setLevel(logging.DEBUG)
    logger.propagate = False  # Tránh log trùng lặp

    # Định dạng log
    formatter = logging.Formatter('%(asctime)s - %(name)s - %(levelname)s - %(message)s')

    # Thêm console handler
    console_handler = logging.StreamHandler()
    console_handler.setLevel(logging.INFO)
    console_handler.setFormatter(formatter)
    logger.addHandler(console_handler)

logger.info("Khởi động autoVideo")

# Lấy thông tin thiết bị
def get_device_info():
    """Lấy thông tin thiết bị"""
    try:
        device_id = get_device_id()
        hostname = socket.gethostname()
        os_info = f"{platform.system()} {platform.release()}"
        ip_address = socket.gethostbyname(socket.gethostname())
        
        return {
            "device_id": device_id,
            "device_name": hostname,
            "os_info": os_info,
            "ip_address": ip_address
        }
    except Exception as e:
        logger.error(f"Lỗi khi lấy thông tin thiết bị: {e}")
        return {
            "device_id": "unknown",
            "device_name": "unknown",
            "os_info": "unknown",
            "ip_address": "127.0.0.1"
        }

def get_device_id():
    """
    Lấy ID thiết bị dựa trên thông tin phần cứng.
    
    Returns:
        str: Chuỗi ID thiết bị duy nhất dưới dạng hash SHA-256
    """
    try:
        # Lấy hostname
        hostname = socket.gethostname()
        
        # Lấy MAC address
        mac_num = uuid.getnode()
        mac_hex = ':'.join(['{:02x}'.format((mac_num >> elements) & 0xff) 
                           for elements in range(0, 8*6, 8)][::-1])
        
        # Log thông tin để debug
        logger.debug(f"Hostname: {hostname}")
        logger.debug(f"MAC address: {mac_hex}")
        
        # Tạo chuỗi duy nhất từ hostname và MAC
        unique_string = f"{hostname}:{mac_hex}"
        
        # Tạo SHA-256 hash từ chuỗi duy nhất
        device_id = hashlib.sha256(unique_string.encode()).hexdigest()
        
        logger.info(f"Đã tạo device_id: {device_id[:8]}... (sử dụng SHA-256)")
        return device_id
    except Exception as e:
        # Nếu không thể lấy thông tin phần cứng, tạo UUID ngẫu nhiên
        logger.error(f"Lỗi khi lấy thông tin thiết bị: {str(e)}")
        logger.warning("Sử dụng UUID ngẫu nhiên thay thế")
        return str(uuid.uuid4())

def is_activated():
    """
    Kiểm tra xem thiết bị đã được kích hoạt chưa
    """
    try:
        # Kiểm tra flag bypass activation từ config
        config_file = os.path.join(os.path.expanduser('~'), '.autovideo_config.json')
        if os.path.exists(config_file):
            try:
                with open(config_file, 'r', encoding='utf-8') as f:
                    config = json.load(f)
                    if config.get('bypass_activation', False):
                        logger.info("BYPASS MODE: Tính năng kích hoạt đã được vô hiệu hóa tạm thời")
                        return True
            except Exception as e:
                logger.warning(f"Không thể đọc config bypass: {str(e)}")

        # Kiểm tra file kích hoạt (logic gốc)
        activation_file = os.path.join(PROJECT_ROOT, 'data', 'activation.json')
        if not os.path.exists(activation_file):
            logger.debug("Không tìm thấy file kích hoạt")
            return False
            
        # Đọc thông tin kích hoạt
        with open(activation_file, 'r') as f:
            activation_data = json.load(f)
            
        # Kiểm tra thông tin kích hoạt
        if not activation_data.get('activated', False):
            logger.debug("Thiết bị chưa được kích hoạt")
            return False
            
        # Kiểm tra device_id
        if activation_data.get('device_id') != get_device_id():
            logger.warning("Device ID không khớp với thông tin kích hoạt")
            return False
            
        # Kiểm tra ngày hết hạn
        expiry = activation_data.get('expiry', '')
        if expiry:
            expiry_date = datetime.datetime.fromisoformat(expiry.replace('Z', '+00:00'))
            if expiry_date < datetime.datetime.now():
                logger.debug("Kích hoạt đã hết hạn")
                return False
                
        logger.debug("Thiết bị đã được kích hoạt hợp lệ")
        return True
        
    except Exception as e:
        logger.error(f"Lỗi khi kiểm tra kích hoạt: {str(e)}")
        return False

def activate_device(activation_data):
    """
    Kích hoạt thiết bị
    
    Args:
        activation_data (dict): Thông tin kích hoạt
    
    Returns:
        bool: True nếu kích hoạt thành công, False nếu thất bại
    """
    try:
        # Tạo thư mục data nếu chưa tồn tại
        data_folder = os.path.join(PROJECT_ROOT, 'data')
        os.makedirs(data_folder, exist_ok=True)
        
        # Lưu thông tin kích hoạt
        activation_file = os.path.join(data_folder, 'activation.json')
        with open(activation_file, 'w') as f:
            json.dump(activation_data, f, indent=2)
            
        logger.info(f"Đã kích hoạt thiết bị thành công: {activation_data.get('device_id')}")
        return True
        
    except Exception as e:
        logger.error(f"Lỗi khi kích hoạt thiết bị: {str(e)}")
        return False

__all__ = [
    'get_device_id',
    'is_activated',
    'activate_device'
] 