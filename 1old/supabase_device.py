import uuid
import platform
import socket
import datetime
import requests
import logging
import hashlib

logger = logging.getLogger('supabase_auth')

class SupabaseDevice:
    def __init__(self, client):
        """
        Khởi tạo module quản lý thiết bị
        
        Args:
            client: SupabaseClient chính
        """
        self.client = client
    
    def _get_device_info(self):
        """
        Lấy thông tin thiết bị hiện tại
        
        Returns:
            dict: Thông tin thiết bị bao gồm device_id, device_name, os_info, ip_address
        """
        # Tạo device_id từ thông tin hostname và MAC address
        hostname = socket.gethostname()
        try:
            # Lấy MAC address
            mac_address = ':'.join(['{:02x}'.format((uuid.getnode() >> elements) & 0xff) for elements in range(0, 8*6, 8)][::-1])
            # Tạo chuỗi duy nhất từ thông tin
            unique_string = f"{hostname}:{mac_address}"
            # Hash thông tin để tạo ID
            device_id = hashlib.md5(unique_string.encode()).hexdigest()
        except:
            # Fallback nếu không lấy được MAC address
            device_id = str(uuid.uuid5(uuid.NAMESPACE_DNS, hostname))
        
        try:
            ip_address = socket.gethostbyname(hostname)
        except:
            ip_address = "127.0.0.1"
            
        logger.debug(f"Lấy thông tin thiết bị với device_id: {device_id}")
        
        return {
            "device_id": device_id,
            "device_name": hostname,
            "os_info": f"{platform.system()} {platform.version()}",
            "ip_address": ip_address
        }
    
    def _get_device_by_id(self, device_id):
        """Lấy thông tin thiết bị theo device_id"""
        try:
            url = f"{self.client.supabase_url}/rest/v1/devices?device_id=eq.{device_id}&select=*"
            response = requests.get(url, headers=self.client.headers)
            
            if response.status_code == 200 and response.json():
                return response.json()[0]
            return None
        except Exception as e:
            logger.error(f"Lỗi khi lấy thông tin thiết bị: {e}")
            return None
    
    def _get_active_device(self, user_id, device_id):
        """Lấy thông tin thiết bị đang hoạt động"""
        try:
            url = f"{self.client.supabase_url}/rest/v1/devices?user_id=eq.{user_id}&device_id=eq.{device_id}&is_active=eq.true&select=*"
            response = requests.get(url, headers=self.client.headers)
            
            if response.status_code == 200 and response.json():
                return response.json()[0]
            return None
        except Exception as e:
            logger.error(f"Lỗi khi lấy thông tin thiết bị: {e}")
            return None
    
    def _get_all_active_devices(self, user_id):
        """Lấy tất cả thiết bị đang hoạt động của người dùng"""
        try:
            url = f"{self.client.supabase_url}/rest/v1/devices?user_id=eq.{user_id}&is_active=eq.true&select=*"
            response = requests.get(url, headers=self.client.headers)
            
            if response.status_code == 200:
                return response.json()
            return []
        except Exception as e:
            logger.error(f"Lỗi khi lấy thiết bị hoạt động: {e}")
            return []
    
    def _deactivate_device(self, device_id):
        """Hủy kích hoạt thiết bị"""
        try:
            url = f"{self.client.supabase_url}/rest/v1/devices?id=eq.{device_id}"
            data = {
                "is_active": False,
                "updated_at": datetime.datetime.now().isoformat()
            }
            response = requests.patch(url, headers=self.client.headers, json=data)
            
            return response.status_code == 204
        except Exception as e:
            logger.error(f"Lỗi khi hủy kích hoạt thiết bị: {e}")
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
            if not self.client.utils.check_internet_connection():
                logger.error("Không có kết nối internet khi đăng ký thiết bị")
                return False
            
            # Kiểm tra thiết bị đã tồn tại chưa, không quan tâm user_id
            existing_device = self._get_device_by_id(device_info['device_id'])
            
            # Lấy cấu hình số ngày dùng thử
            trial_days = 3  # Mặc định 3 ngày
            try:
                # Lấy từ cấu hình nếu có
                trial_days = int(self.client.get_config("trial_days", "3"))
            except:
                pass
                
            if existing_device:
                # Thiết bị đã tồn tại
                logger.debug(f"Thiết bị đã tồn tại: {device_info['device_id']}")
                
                # Kiểm tra xem có thuộc về user hiện tại không
                if str(existing_device['user_id']) == str(user_id):
                    # Thiết bị thuộc về user hiện tại, chỉ cập nhật thời gian hoạt động
                    logger.debug(f"Thiết bị thuộc về user hiện tại, cập nhật thời gian hoạt động")
                    self.update_device_activity(existing_device['id'])
                    
                    # Đánh dấu thiết bị là active nếu chưa
                    if existing_device['is_active'] != "true":
                        self._activate_device(existing_device['id'])
                    
                    return True
                else:
                    # Thiết bị thuộc về user khác, chuyển sang user hiện tại
                    logger.debug(f"Thiết bị thuộc về user khác, chuyển sang user hiện tại")
                    
                    # Kiểm tra thời gian dùng thử
                    if existing_device.get('trial_start_date') and existing_device.get('trial_end_date'):
                        # Thiết bị đã có thời gian dùng thử, giữ nguyên
                        trial_start_date = existing_device['trial_start_date']
                        trial_end_date = existing_device['trial_end_date']
                    else:
                        # Thiết bị chưa có thời gian dùng thử, tạo mới
                        trial_start_date = datetime.datetime.now().isoformat()
                        trial_end_date = (datetime.datetime.now() + datetime.timedelta(days=trial_days)).isoformat()
                    
                    # Cập nhật thiết bị với user mới
                    url = f"{self.client.supabase_url}/rest/v1/devices?id=eq.{existing_device['id']}"
                    update_data = {
                        "user_id": str(user_id),
                        "is_active": "true",
                        "is_verified": False,  # Yêu cầu xác thực lại
                        "last_active_at": datetime.datetime.now().isoformat(),
                        "updated_at": datetime.datetime.now().isoformat(),
                        "trial_start_date": trial_start_date,
                        "trial_end_date": trial_end_date
                    }
                    response = requests.patch(url, headers=self.client.headers, json=update_data)
                    
                    if response.status_code == 204:
                        logger.info(f"Đã chuyển thiết bị sang user mới: {user_id}")
                        return True
                    else:
                        logger.error(f"Lỗi khi chuyển thiết bị: {response.status_code} - {response.text}")
                        return False
            
            # Tạo dữ liệu thiết bị mới với thời gian dùng thử
            now = datetime.datetime.now()
            trial_start_date = now.isoformat()
            trial_end_date = (now + datetime.timedelta(days=trial_days)).isoformat()
            
            device_data = {
                "user_id": str(user_id),
                "device_id": device_info['device_id'],
                "device_name": device_info['device_name'],
                "os_info": device_info['os_info'],
                "ip_address": device_info['ip_address'],
                "is_active": "true",
                "is_verified": False,  # Thiết bị mới cần xác thực
                "last_active_at": now.isoformat(),
                "created_at": now.isoformat(),
                "updated_at": now.isoformat(),
                "trial_start_date": trial_start_date,
                "trial_end_date": trial_end_date
            }
            
            logger.debug(f"Dữ liệu thiết bị mới: {device_data}")
            
            # Gọi API đăng ký thiết bị
            url = f"{self.client.supabase_url}/rest/v1/devices"
            response = requests.post(url, headers=self.client.headers, json=device_data)
            
            if response.status_code == 201:
                logger.info(f"Đăng ký thiết bị mới thành công: {device_info['device_name']}")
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
            if not device_id and self.client.current_device:
                device_id = self.client.current_device['id']
            
            if not device_id:
                logger.warning("Không có ID thiết bị để cập nhật thời gian hoạt động")
                return False
            
            # Cập nhật thời gian hoạt động
            url = f"{self.client.supabase_url}/rest/v1/devices?id=eq.{device_id}"
            data = {
                "last_active_at": datetime.datetime.now().isoformat(),
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            response = requests.patch(url, headers=self.client.headers, json=data)
            
            if response.status_code == 204:
                logger.debug(f"Đã cập nhật thời gian hoạt động cho thiết bị ID: {device_id}")
                return True
            else:
                logger.error(f"Lỗi khi cập nhật thời gian hoạt động: {response.status_code}")
                return False
            
        except Exception as e:
            logger.error(f"Lỗi khi cập nhật thời gian hoạt động thiết bị: {str(e)}")
            return False
        
    def _activate_device(self, device_id):
        """Kích hoạt thiết bị"""
        try:
            url = f"{self.client.supabase_url}/rest/v1/devices?id=eq.{device_id}"
            data = {
                "is_active": "true",
                "updated_at": datetime.datetime.now().isoformat(),
                "last_active_at": datetime.datetime.now().isoformat()
            }
            response = requests.patch(url, headers=self.client.headers, json=data)
            
            return response.status_code == 204
        except Exception as e:
            logger.error(f"Lỗi khi kích hoạt thiết bị: {str(e)}")
            return False
        
    def get_trial_days_left(self, device_id):
        """
        Lấy số ngày dùng thử còn lại của thiết bị
        
        Args:
            device_id: ID của thiết bị
            
        Returns:
            int: Số ngày dùng thử còn lại, 0 nếu đã hết hạn
        """
        try:
            # Lấy thông tin thiết bị
            device = self._get_device_by_id(device_id)
            if not device:
                return 0
                
            # Kiểm tra xem có thời gian dùng thử không
            if not device.get('trial_end_date'):
                return 0
                
            try:
                # Chuyển đổi chuỗi ngày thành đối tượng datetime
                end_date = datetime.datetime.fromisoformat(device['trial_end_date'].replace('Z', '+00:00'))
                
                # Tính số ngày còn lại
                now = datetime.datetime.now()
                if end_date > now:
                    days_left = (end_date - now).days + 1  # +1 để tính cả ngày hiện tại
                    return max(0, days_left)
                return 0
            except Exception as e:
                logger.error(f"Lỗi khi tính số ngày dùng thử còn lại: {e}")
                return 0
        except Exception as e:
            logger.error(f"Lỗi khi lấy số ngày dùng thử còn lại: {str(e)}")
            return 0 