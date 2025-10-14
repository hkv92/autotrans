import datetime
import requests
import logging

logger = logging.getLogger('supabase_auth')

class SupabaseAccount:
    def __init__(self, client):
        """
        Khởi tạo module quản lý tài khoản
        
        Args:
            client: SupabaseClient chính
        """
        self.client = client
    
    def check_account_status(self):
        """Kiểm tra trạng thái tài khoản"""
        if not self.client.current_user:
            return
        
        try:
            # Lấy thông tin người dùng mới nhất
            user = self.client.user._get_user_by_id(self.client.current_user['id'])
            if not user:
                return
            
            # Cập nhật thông tin người dùng
            self.client.current_user = user
            
            # Kiểm tra thiết bị
            if self.client.current_device:
                device = self.client.device._get_active_device(user['id'], self.client.current_device['device_id'])
                if not device:
                    # Thiết bị đã bị đăng xuất từ thiết bị khác
                    self.client.utils._delete_auth_token()
                    self.client.current_user = None
                    self.client.current_device = None
                    self.client.check_timer.stop()
                    self.client.logout_success.emit(True)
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
                    url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user['id']}"
                    data = {
                        "status": "expired",
                        "updated_at": now.isoformat()
                    }
                    
                    requests.patch(url, headers=self.client.headers, json=data)
                    
                    # Phát signal tài khoản hết hạn
                    self.client.account_expired.emit()
            
            # Cập nhật hoạt động thiết bị
            self.client.update_device_activity()
            
        except Exception as e:
            logger.error(f"Lỗi khi kiểm tra trạng thái tài khoản: {e}")
    
    def get_subscription_days_left(self):
        """Lấy số ngày còn lại của gói dịch vụ"""
        if not self.client.current_user:
            return 0
        
        try:
            end_date = datetime.datetime.fromisoformat(self.client.current_user['subscription_end_date'])
            now = datetime.datetime.now()
            
            # Nếu đã hết hạn
            if end_date < now:
                return 0
            
            # Tính số ngày còn lại
            delta = end_date - now
            return delta.days
            
        except Exception as e:
            logger.error(f"Lỗi khi tính ngày còn lại: {e}")
            return 0
    
    def upgrade_account(self, payment_data):
        """Nâng cấp tài khoản"""
        try:
            logger.info(f"Đang nâng cấp tài khoản")
            
            if not self.client.current_user:
                logger.error("Không thể nâng cấp: Chưa đăng nhập")
                return False, "Chưa đăng nhập"
                
            user_id = self.client.current_user['id']
            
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
            url = f"{self.client.supabase_url}/rest/v1/payments"
            headers = self.client.headers.copy()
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
            
            update_url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}"
            update_headers = self.client.headers.copy()
            update_headers["Prefer"] = "return=representation"
            
            update_response = requests.patch(update_url, headers=update_headers, json=update_data)
            logger.debug(f"API update user response code: {update_response.status_code}")
            
            if update_response.status_code == 204 or update_response.status_code == 200:
                # Lấy thông tin người dùng đã cập nhật
                if update_response.status_code == 200 and update_response.json():
                    updated_user = update_response.json()
                    if isinstance(updated_user, list) and len(updated_user) > 0:
                        self.client.current_user = updated_user[0]
                    else:
                        self.client.current_user.update(update_data)
                else:
                    self.client.current_user.update(update_data)
                
                logger.info(f"Nâng cấp tài khoản thành công cho user: {self.client.current_user.get('email')}")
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
            if not self.client.utils.check_internet_connection():
                error_msg = "Không có kết nối internet"
                logger.error(error_msg)
                return False, error_msg
                
            logger.debug("Kết nối internet OK")
            
            # Tìm user với activation_token
            url = f"{self.client.supabase_url}/rest/v1/users?activation_token=eq.{token}&select=*"
            response = requests.get(url, headers=self.client.headers)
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
            
            # Lấy số ngày dùng thử từ cấu hình    
            trial_days = int(self.client.get_config("trial_days", "3"))
                
            # Cập nhật trạng thái tài khoản
            timestamp = datetime.datetime.now().isoformat()
            today = datetime.date.today().isoformat()
            end_date = (datetime.date.today() + datetime.timedelta(days=trial_days)).isoformat()
            
            update_data = {
                "status": "trial",
                "activation_token": None,  # Xóa token sau khi xác thực
                "subscription_type": "trial",
                "subscription_start_date": today,
                "subscription_end_date": end_date,
                "updated_at": timestamp
            }
            
            update_url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}"
            update_headers = self.client.headers.copy()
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