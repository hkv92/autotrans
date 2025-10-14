import random
import datetime
import requests
import logging
from email_sender import send_verification_otp

logger = logging.getLogger('supabase_auth')

class SupabaseOTP:
    def __init__(self, client):
        """
        Khởi tạo module OTP
        
        Args:
            client: SupabaseClient chính
        """
        self.client = client
    
    def generate_otp(self):
        """Tạo mã OTP ngẫu nhiên 4 chữ số"""
        return str(random.randint(1000, 9999))  # 4 chữ số
    
    def save_otp_to_user(self, user_id, otp_code):
        """Lưu mã OTP vào thông tin người dùng"""
        try:
            logger.info(f"Đang lưu mã OTP {otp_code} cho người dùng ID: {user_id}")
            
            # Tính thời gian hết hạn (10 phút sau)
            expiry_time = (datetime.datetime.now() + datetime.timedelta(minutes=10)).isoformat()
            logger.debug(f"Thời gian hết hạn OTP: {expiry_time}")
            
            # Cập nhật thông tin người dùng
            url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}"
            logger.debug(f"URL cập nhật: {url}")
            
            data = {
                "otp_code": otp_code,
                "otp_expiry": expiry_time,
                "resend_count": "0",  # Reset số lần gửi lại
                "updated_at": datetime.datetime.now().isoformat()
            }
            logger.debug(f"Dữ liệu cập nhật: {data}")
            
            try:
                logger.debug("Đang gửi yêu cầu PATCH...")
                response = requests.patch(url, headers=self.client.headers, json=data)
                logger.debug(f"Mã phản hồi: {response.status_code}")
                logger.debug(f"Nội dung phản hồi: {response.text if response.text else 'Không có nội dung'}")
            except Exception as e:
                logger.exception(f"Lỗi khi gửi yêu cầu PATCH: {str(e)}")
                return False
            
            if response.status_code == 204:
                logger.info(f"Đã lưu mã OTP cho người dùng ID: {user_id}")
                return True
            else:
                logger.error(f"Lỗi khi lưu mã OTP: {response.status_code}")
                if response.text:
                    logger.error(f"Chi tiết lỗi: {response.text}")
                return False
            
        except Exception as e:
            logger.exception(f"Lỗi khi lưu mã OTP: {str(e)}")
            return False
        
    def send_otp(self, user_id):
        """Gửi mã OTP qua email"""
        try:
            logger.info(f"Đang gửi mã OTP cho người dùng ID: {user_id}")
            
            # Lấy thông tin người dùng
            logger.debug(f"Đang lấy thông tin người dùng ID: {user_id}...")
            user = self.client.user._get_user_by_id(user_id)
            if not user:
                logger.error(f"Không tìm thấy người dùng ID: {user_id}")
                return False
            logger.debug(f"Đã tìm thấy người dùng: {user.get('email', 'unknown')}")
            
            # Kiểm tra mã OTP
            otp_code = user.get('otp_code')
            if not otp_code:
                logger.error(f"Người dùng không có mã OTP: {user_id}")
                return False
            logger.debug(f"Mã OTP cần gửi: {otp_code}")
            
            # Gửi email
            email = user.get('email')
            name = user.get('full_name', email)
            logger.debug(f"Chuẩn bị gửi email đến: {email}, tên: {name}")
            
            # Sử dụng module gửi email
            logger.debug("Gọi hàm send_verification_otp...")
            try:
                result = send_verification_otp(email, name, otp_code)
                logger.debug(f"Kết quả gửi email: {result}")
            except Exception as e:
                logger.exception(f"Lỗi khi gọi hàm send_verification_otp: {str(e)}")
                return False
            
            if result:
                logger.info(f"Đã gửi mã OTP đến email: {email}")
                
                # Cập nhật số lần gửi
                resend_count = int(user.get('resend_count', '0')) + 1
                logger.debug(f"Cập nhật số lần gửi lại thành: {resend_count}")
                self.update_resend_count(user_id, resend_count)
                
                # Emit signal thành công
                if hasattr(self.client, 'otp_sent_success'):
                    logger.debug("Phát signal otp_sent_success")
                    self.client.otp_sent_success.emit(user)
                else:
                    logger.warning("Signal otp_sent_success không tồn tại")
                    
                return True
            else:
                logger.error(f"Không thể gửi email OTP đến: {email}")
                if hasattr(self.client, 'otp_sent_failed'):
                    logger.debug("Phát signal otp_sent_failed")
                    self.client.otp_sent_failed.emit("Không thể gửi email")
                return False
            
        except Exception as e:
            error_msg = f"Lỗi khi gửi OTP: {str(e)}"
            logger.exception(error_msg)
            if hasattr(self.client, 'otp_sent_failed'):
                self.client.otp_sent_failed.emit(error_msg)
            return False
        
    def update_resend_count(self, user_id, count):
        """Cập nhật số lần gửi lại OTP"""
        try:
            url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}"
            data = {
                "resend_count": str(count),
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            response = requests.patch(url, headers=self.client.headers, json=data)
            
            if response.status_code == 204:
                logger.debug(f"Đã cập nhật số lần gửi lại OTP: {count}")
                return True
            else:
                logger.error(f"Lỗi khi cập nhật số lần gửi lại OTP: {response.status_code}")
                return False
            
        except Exception as e:
            logger.error(f"Lỗi khi cập nhật số lần gửi lại OTP: {str(e)}")
            return False
    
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
            # Thêm log chi tiết ban đầu
            logger.info(f"=== BẮT ĐẦU XÁC THỰC OTP ===")
            logger.info(f"Dữ liệu nhận vào: OTP={otp}, user_data={user_data}")
            
            # Kiểm tra dữ liệu đầu vào
            if not otp or not user_data or 'id' not in user_data:
                error_msg = "Thiếu thông tin xác thực"
                logger.error(f"LỖI: {error_msg} - OTP={otp}, user_data={user_data}")
                self.client.otp_verify_failed.emit(error_msg)
                return False
                
            user_id = user_data['id']
            
            # Kiểm tra OTP có đúng định dạng không
            if len(otp) != 4 or not otp.isdigit():
                error_msg = "Mã OTP không hợp lệ"
                logger.error(f"LỖI: {error_msg} - OTP={otp}, định dạng không đúng")
                self.client.otp_verify_failed.emit(error_msg)
                return False
            
            logger.debug(f"Kiểm tra OTP {otp} cho user ID: {user_id}")
                
            # Lấy thông tin OTP từ database
            url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}&select=otp_code,otp_expiry,status"
            logger.debug(f"URL lấy thông tin OTP: {url}")
            response = requests.get(url, headers=self.client.headers)
            
            logger.debug(f"Phản hồi API: status={response.status_code}, response={response.text}")
            
            if response.status_code != 200 or not response.json():
                error_msg = "Không tìm thấy thông tin xác thực"
                logger.error(f"LỖI: {error_msg} - status code={response.status_code}, response={response.text}")
                logger.debug(f"Headers sử dụng: {self.client.headers}")
                self.client.otp_verify_failed.emit(error_msg)
                return False
                
            stored_data = response.json()[0]
            stored_otp = stored_data.get('otp_code')
            expiry_time = stored_data.get('otp_expiry')
            current_status = stored_data.get('status', 'pending')
            
            logger.info(f"Dữ liệu từ DB: stored_otp={stored_otp}, otp_nhập={otp}, hết_hạn={expiry_time}, status={current_status}")
            
            # Kiểm tra OTP có khớp không
            if not stored_otp:
                error_msg = "Không tìm thấy mã OTP trong hệ thống"
                logger.error(f"LỖI: {error_msg} - stored_otp={stored_otp}")
                self.client.otp_verify_failed.emit(error_msg)
                return False
                
            if stored_otp != otp:
                error_msg = "Mã xác thực không đúng"
                logger.error(f"LỖI: {error_msg} - stored_otp={stored_otp}, otp_nhập={otp}")
                self.client.otp_verify_failed.emit(error_msg)
                return False
                
            # Kiểm tra thời hạn
            if expiry_time:
                expiry = datetime.datetime.fromisoformat(expiry_time)
                now = datetime.datetime.now()
                logger.debug(f"Kiểm tra thời hạn: expiry={expiry}, now={now}")
                if now > expiry:
                    error_msg = "Mã xác thực đã hết hạn"
                    logger.error(f"LỖI: {error_msg} - expiry={expiry}, now={now}")
                    self.client.otp_verify_failed.emit(error_msg)
                    return False
            
            # ĐÃ XÁC THỰC THÀNH CÔNG, CẬP NHẬT THÔNG TIN NGƯỜI DÙNG
            
            # OTP hợp lệ, đánh dấu xác thực thành công
            self.client.otp_verify_success.emit(user_data)
            logger.info(f"Xác thực OTP thành công cho user ID: {user_id}")
            logger.info(f"=== KẾT THÚC XÁC THỰC OTP: THÀNH CÔNG ===")
            return True
            
        except Exception as e:
            error_msg = f"Lỗi khi xác thực OTP: {str(e)}"
            logger.exception(error_msg)
            import traceback
            logger.error(f"Chi tiết lỗi: {traceback.format_exc()}")
            self.client.otp_verify_failed.emit(error_msg)
            logger.info(f"=== KẾT THÚC XÁC THỰC OTP: LỖI EXCEPTION ===")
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
                self.client.otp_sent_failed.emit(error_msg)
                return False
                
            user_id = user_data['id']
            logger.info(f"Đang gửi lại mã OTP cho user ID: {user_id}")
            
            # Kiểm tra số lần gửi lại OTP
            url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}&select=otp_resend_count"
            response = requests.get(url, headers=self.client.headers)
            
            if response.status_code != 200 or not response.json():
                error_msg = "Không tìm thấy thông tin người dùng"
                logger.error(error_msg)
                self.client.otp_sent_failed.emit(error_msg)
                return False
            
            resend_count = response.json()[0].get('otp_resend_count', 0)
            max_resend = 5  # Giới hạn số lần gửi lại OTP
            
            if resend_count >= max_resend:
                error_msg = f"Đã vượt quá số lần gửi lại mã OTP cho phép ({max_resend})"
                logger.error(error_msg)
                self.client.otp_sent_failed.emit(error_msg)
                return False
            
            # Tăng số lần gửi lại OTP
            self.update_resend_count(user_id, resend_count + 1)
            
            # Tạo mã OTP mới
            new_otp = self.generate_otp()
            logger.debug(f"Đã tạo mã OTP mới: {new_otp}")
            
            # Cập nhật mã OTP trong database
            result = self.save_otp_to_user(user_id, new_otp)
            if not result:
                error_msg = "Không thể lưu mã OTP mới"
                logger.error(error_msg)
                self.client.otp_sent_failed.emit(error_msg)
                return False
                
            # Gửi email với mã OTP mới
            send_result = self.send_otp(user_id)
            if not send_result:
                error_msg = "Không thể gửi email với mã OTP mới"
                logger.error(error_msg)
                self.client.otp_sent_failed.emit(error_msg)
                return False
                
            logger.info(f"Đã gửi lại mã OTP thành công cho user ID: {user_id}")
            
            # Cập nhật thông tin người dùng để trả về trong signal
            user = self.client.user._get_user_by_id(user_id)
            self.client.otp_sent_success.emit(user)
            
            return True
            
        except Exception as e:
            error_msg = f"Lỗi khi gửi lại mã OTP: {str(e)}"
            logger.exception(error_msg)
            self.client.otp_sent_failed.emit(error_msg)
            return False
    
    def verify_device(self, otp, user_data):
        """
        Xác thực thiết bị mới với mã OTP
        
        Args:
            otp (str): Mã OTP 4 chữ số cần xác thực
            user_data (dict): Thông tin người dùng
            
        Returns:
            bool: True nếu xác thực thành công, False nếu thất bại
        """
        try:
            # Kiểm tra dữ liệu đầu vào
            if not otp or not user_data or 'id' not in user_data:
                error_msg = "Thiếu thông tin xác thực"
                logger.error(error_msg)
                self.client.otp_verify_failed.emit(error_msg)
                return False
                
            user_id = user_data['id']
            
            # Kiểm tra OTP có đúng định dạng không
            if len(otp) != 4 or not otp.isdigit():
                error_msg = "Mã OTP không hợp lệ"
                logger.error(error_msg)
                self.client.otp_verify_failed.emit(error_msg)
                return False
            
            # Lấy OTP đã lưu
            stored_otp = user_data.get('otp_code')
            
            # Kiểm tra OTP từ tham số
            if stored_otp and stored_otp != otp:
                error_msg = "Mã xác thực không đúng"
                logger.error(error_msg)
                self.client.otp_verify_failed.emit(error_msg)
                return False
            
            # Lấy thông tin thiết bị hiện tại
            device_info = self.client.device._get_device_info()
            
            # Lấy thiết bị từ database
            device = self.client.device._get_active_device(user_id, device_info['device_id'])
            
            if not device:
                logger.error(f"Không tìm thấy thiết bị để xác thực: {device_info['device_id']}")
                self.client.otp_verify_failed.emit("Không tìm thấy thiết bị để xác thực")
                return False
            
            # Cập nhật trạng thái xác thực thiết bị
            url = f"{self.client.supabase_url}/rest/v1/devices?id=eq.{device['id']}"
            update_data = {
                "is_verified": True,
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            response = requests.patch(url, headers=self.client.headers, json=update_data)
            
            if response.status_code == 204:
                logger.info(f"Đã xác thực thiết bị thành công: {device_info['device_id']}")
                
                # Cập nhật thông tin thiết bị hiện tại
                self.client.current_device = device
                
                # Phát signal thành công
                self.client.otp_verify_success.emit(user_data)
                return True
            else:
                error_msg = f"Lỗi khi cập nhật trạng thái thiết bị: {response.status_code}"
                logger.error(error_msg)
                self.client.otp_verify_failed.emit(error_msg)
                return False
                
        except Exception as e:
            error_msg = f"Lỗi khi xác thực thiết bị: {str(e)}"
            logger.error(error_msg)
            self.client.otp_verify_failed.emit(error_msg)
            return False
    
    def generate_and_send_new_otp(self, user_id):
        """
        Tạo và gửi OTP mới khi người dùng vượt quá số lần thử
        
        Args:
            user_id: ID của người dùng
            
        Returns:
            bool: True nếu gửi thành công, False nếu thất bại
        """
        try:
            # Tạo OTP mới
            new_otp = self.generate_otp()
            
            # Lưu OTP mới vào database với reset số lần thử
            url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}"
            
            # Thời gian hết hạn OTP (10 phút)
            expiry_minutes = 10
            expiry_time = (datetime.datetime.now() + datetime.timedelta(minutes=expiry_minutes)).isoformat()
            
            update_data = {
                "otp_code": new_otp,
                "otp_expiry": expiry_time,
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            response = requests.patch(url, headers=self.client.headers, json=update_data)
            
            if response.status_code != 204:
                logger.error(f"Không thể cập nhật OTP mới: {response.status_code}")
                return False
            
            # Gửi OTP mới qua email
            return self.send_otp(user_id)
            
        except Exception as e:
            logger.error(f"Lỗi khi tạo và gửi OTP mới: {str(e)}")
            return False 