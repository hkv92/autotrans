import datetime
import uuid
import requests
import logging
import re
import os
import json
import hashlib

logger = logging.getLogger('supabase_auth')

class SupabaseAuth:
    def __init__(self, client):
        """
        Khởi tạo module xác thực
        
        Args:
            client: SupabaseClient chính
        """
        self.client = client
    
    def sanitize_input(self, input_data):
        """
        Khử trùng dữ liệu đầu vào để tránh các cuộc tấn công như SQL injection và XSS
        
        Args:
            input_data: Dữ liệu đầu vào cần khử trùng
            
        Returns:
            str: Dữ liệu đã được khử trùng
        """
        if input_data is None:
            return None
        
        if isinstance(input_data, dict):
            return {k: self.sanitize_input(v) for k, v in input_data.items()}
        
        if isinstance(input_data, list):
            return [self.sanitize_input(v) for v in input_data]
        
        if not isinstance(input_data, str):
            return input_data
        
        # Loại bỏ ký tự null
        input_data = input_data.replace('\0', '')
        
        # Loại bỏ các ký tự đặc biệt SQL
        input_data = re.sub(r'[\'";\-\\\=]', '', input_data)
        
        # Sanitize các thẻ HTML
        input_data = input_data.replace('<', '&lt;').replace('>', '&gt;')
        
        return input_data
    
    def login(self, email, password):
        """
        Đăng nhập với email và mật khẩu
        
        Args:
            email (str): Email đăng nhập
            password (str): Mật khẩu
            
        Returns:
            dict: Thông tin người dùng nếu thành công, False nếu thất bại
        """
        try:
            # Sanitize input
            email = self.sanitize_input(email).strip()
            # Mật khẩu không cần sanitize vì sẽ được hash
            
            # Ghi log
            logger.info(f"Đang thực hiện đăng nhập với email: {email}")
            
            # Kiểm tra kết nối internet
            if not self.client.utils.check_internet_connection():
                error_msg = "Không có kết nối internet"
                logger.error(error_msg)
                self.client.login_failed.emit(error_msg)
                return False
                
            logger.debug("Kết nối internet OK")
            
            # Tìm user với email
            user = self.client.user._get_user_by_email(email)
            if not user:
                error_msg = "Email không tồn tại trong hệ thống"
                logger.error(f"Đăng nhập thất bại: {error_msg}")
                self.client.login_failed.emit(error_msg)
                return False
                
            # Kiểm tra trạng thái tài khoản trước
            if user.get('status') == 'pending':
                # Xử lý như email không tồn tại để người dùng chuyển sang đăng ký mới
                error_msg = "Email không tồn tại trong hệ thống"
                logger.info(f"Tài khoản chưa xác thực, xử lý như email không tồn tại: {email}")
                self.client.login_failed.emit(error_msg)
                return False
                
            logger.debug(f"Tìm thấy người dùng với email: {email}")
            
            # Kiểm tra mật khẩu
            logger.debug(f"Kiểm tra mật khẩu cho email: {email}")

            if not self.client.utils.verify_password(user['password'], password):
                error_msg = "Mật khẩu không chính xác"
                logger.error(f"Đăng nhập thất bại: {error_msg}")
                self.client.login_failed.emit(error_msg)
                return False
                
            logger.debug("Mật khẩu chính xác")
            
            # Kiểm tra trạng thái tài khoản
            logger.debug(f"Trạng thái tài khoản: {user['status']}")
            
            # Lấy thông tin thiết bị hiện tại
            device_info = self.client.device._get_device_info()
            logger.debug(f"Thông tin thiết bị: {device_info['device_name']} ({device_info['device_id']})")
            
            # Kiểm tra xem thiết bị đã được đăng ký chưa
            device = self.client.device._get_active_device(user['id'], device_info['device_id'])
            
            # Nếu đang đăng nhập trên thiết bị mới
            if not device:
                logger.info(f"Đăng nhập trên thiết bị mới: {device_info['device_id']}")
                
                # Kiểm tra số lượng thiết bị đang hoạt động
                active_devices = self.client.device._get_all_active_devices(user['id'])
                logger.debug(f"Số thiết bị đang hoạt động: {len(active_devices)}")
                
                # Giới hạn cố định là 1 thiết bị, không đọc từ cấu hình
                max_devices = 1
                
                # Hủy kích hoạt tất cả thiết bị cũ nếu quá giới hạn
                if len(active_devices) >= max_devices:
                    logger.info(f"Đạt giới hạn thiết bị, hủy kích hoạt thiết bị cũ")
                    # Hủy kích hoạt tất cả thiết bị cũ
                    for old_device in active_devices:
                        result = self.client.device._deactivate_device(old_device['id'])
                        if result:
                            logger.info(f"Đã hủy kích hoạt thiết bị: {old_device['device_id']}")
                
                # Đăng ký thiết bị mới
                result = self.client.device.register_device(user['id'], device_info)
                if not result:
                    error_msg = "Không thể đăng ký thiết bị mới"
                    logger.error(f"Đăng nhập thất bại: {error_msg}")
                    self.client.login_failed.emit(error_msg)
                    return False
                
                # Lấy lại thông tin thiết bị sau khi đăng ký
                device = self.client.device._get_active_device(user['id'], device_info['device_id'])
                if not device:
                    error_msg = "Không thể lấy thông tin thiết bị sau khi đăng ký"
                    logger.error(f"Đăng nhập thất bại: {error_msg}")
                    self.client.login_failed.emit(error_msg)
                    return False
                
                # Kiểm tra xem thiết bị đã được xác thực chưa
                if device.get('is_verified') is False:
                    # Thiết bị chưa được xác thực, tạo và gửi mã OTP
                    otp_code = self.client.otp.generate_otp()
                    self.client.otp.save_otp_to_user(user['id'], otp_code)
                    send_result = self.client.otp.send_otp(user['id'])
                    
                    if send_result:
                        # Thông báo cần xác thực thiết bị mới
                        user['device_verification_required'] = True
                        user['otp_code'] = otp_code  # Thêm mã OTP vào dữ liệu người dùng
                        
                        # Phát signal thành công nhưng cần xác thực thiết bị
                        self.client.current_user = user
                        self.client.current_device = device
                        
                        # Lưu token để đăng nhập tự động
                        self.client.utils._save_auth_token(user)
                        
                        logger.info(f"Đăng nhập thành công, cần xác thực thiết bị: {email} (ID: {user['id']})")
                        self.client.login_success.emit(user)
                        return user
                    else:
                        error_msg = "Không thể gửi mã xác thực thiết bị mới. Vui lòng thử lại"
                        logger.error(f"Đăng nhập thất bại: {error_msg}")
                        self.client.login_failed.emit(error_msg)
                        return False
            else:
                # Đang đăng nhập trên thiết bị đã biết
                logger.info(f"Đăng nhập trên thiết bị đã biết: {device_info['device_id']}")
                
                # Cập nhật thời gian hoạt động
                self.client.device.update_device_activity(device['id'])
            
            # Cập nhật thông tin người dùng hiện tại
            self.client.current_user = user
            self.client.current_device = device
            
            # Cập nhật active_device_id trong bảng users
            try:
                # Đảm bảo device_id là string
                device_id_str = str(device_info['device_id']).strip()
                
                update_url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user['id']}"
                update_data = {
                    "active_device_id": device_id_str,
                    "updated_at": datetime.datetime.now().isoformat()
                }
                
                update_headers = self.client.headers.copy()
                update_headers["Prefer"] = "return=representation"
                
                logger.info(f"Cập nhật active_device_id: '{device_id_str}' cho user ID: {user['id']}")
                update_response = requests.patch(update_url, headers=update_headers, json=update_data)
                
                if update_response.status_code == 200 or update_response.status_code == 204:
                    logger.info(f"Đã cập nhật active_device_id cho user: {user['id']}")
                else:
                    logger.error(f"Lỗi khi cập nhật active_device_id: {update_response.status_code} - {update_response.text}")
            except Exception as e:
                logger.error(f"Lỗi khi cập nhật active_device_id: {str(e)}")
            
            # Lưu token để đăng nhập tự động
            self.client.utils._save_auth_token(user)
            
            # Bắt đầu kiểm tra trạng thái tài khoản
            self.client.check_timer.start()
            
            # Xóa thông báo trạng thái nếu có
            try:
                from PyQt5.QtWidgets import QApplication, QMainWindow
                for widget in QApplication.topLevelWidgets():
                    if isinstance(widget, QMainWindow):
                        if hasattr(widget, 'statusBar'):
                            widget.statusBar().clearMessage()
                            break
            except Exception as e:
                logger.debug(f"Không thể xóa thông báo trạng thái: {str(e)}")
            
            # Phát signal thành công
            logger.info(f"Đăng nhập thành công: {email} (ID: {user['id']})")
            self.client.login_success.emit(user)
            return user
            
        except Exception as e:
            error_msg = f"Lỗi khi đăng nhập: {str(e)}"
            logger.exception(error_msg)
            self.client.login_failed.emit(error_msg)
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
            if not self.client.utils.check_internet_connection():
                error_msg = "Không có kết nối internet"
                logger.error(error_msg)
                self.client.register_failed.emit(error_msg)
                return False
                
            # Sanitize dữ liệu đầu vào
            sanitized_data = self.sanitize_input(user_data.copy())
            
            # Validate dữ liệu đầu vào
            email = sanitized_data.get('email', '').strip()
            password = user_data.get('password', '').strip()  # Sử dụng password gốc, không sanitize
            full_name = sanitized_data.get('full_name', sanitized_data.get('fullname', '')).strip()
            phone = sanitized_data.get('phone', '').strip()
            
            # Log dữ liệu gửi đi (ẩn mật khẩu)
            masked_data = sanitized_data.copy()
            if 'password' in masked_data:
                masked_data['password'] = '********'
            logger.debug(f"Dữ liệu đăng ký: {masked_data}")
            
            # Kiểm tra email và password (bắt buộc)
            if not email or not password:
                error_msg = "Email và mật khẩu là bắt buộc"
                logger.error(error_msg)
                self.client.register_failed.emit(error_msg)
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
                self.client.register_failed.emit(error_msg)
                return False
                
            # Kiểm tra email đã tồn tại chưa
            existing_user = self.client.user._get_user_by_email(email)
            if existing_user:
                # Nếu tài khoản đã tồn tại và không ở trạng thái 'pending', báo lỗi
                if existing_user.get('status') != 'pending':
                    error_msg = "Email này đã được đăng ký"
                    logger.error(error_msg)
                    self.client.register_failed.emit(error_msg)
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
                        update_data['password'] = self.client.utils._hash_password(password)
                    
                    # Tạo activation_token mới
                    activation_token = self.client.utils._hash_password(f"{email}:{datetime.datetime.now().isoformat()}")
                    update_data['activation_token'] = activation_token
                    update_data['updated_at'] = datetime.datetime.now().isoformat()
                    
                    # Cập nhật dữ liệu nếu có thay đổi
                    if update_data:
                        user_id = existing_user.get('id')
                        url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}"
                        response = requests.patch(url, headers=self.client.headers, json=update_data)
                        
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
                    self.client.register_success.emit(existing_user)
                    return existing_user
                
            # Mã hóa mật khẩu
            hashed_password = self.client.utils._hash_password(password)
            
            # Tạo activation_token
            activation_token = self.client.utils._hash_password(f"{email}:{datetime.datetime.now().isoformat()}")
            
            # Lấy số ngày dùng thử từ cấu hình
            trial_days = int(self.client.get_config("trial_days", "3"))
            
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
                "subscription_end_date": (datetime.datetime.now() + datetime.timedelta(days=trial_days)).isoformat(),
                "activation_token": activation_token
            }
            
            logger.debug(f"Dữ liệu gửi đến API: {register_data}")
            
            # Gọi API đăng ký
            url = f"{self.client.supabase_url}/rest/v1/users"
            response = requests.post(url, headers=self.client.headers, json=register_data)
            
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
                        fetched_user = self.client.user._get_user_by_email(email)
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
                    self.client.register_success.emit(new_user)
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
                    fetched_user = self.client.user._get_user_by_email(email)
                    if fetched_user:
                        result_data['id'] = fetched_user['id']
                    
                    # Emit signal thành công
                    self.client.register_success.emit(result_data)
                    return result_data
                    
            else:
                # Xử lý lỗi chi tiết
                try:
                    error_data = response.json() if response.text else {"message": "Lỗi không xác định"}
                    error_msg = error_data.get("message", "Lỗi không xác định")
                except:
                    error_msg = f"Lỗi khi đăng ký: {response.status_code}"
                    
                logger.error(error_msg)
                self.client.register_failed.emit(error_msg)
                return False
                
        except Exception as e:
            error_msg = f"Lỗi khi đăng ký: {str(e)}"
            logger.exception(error_msg)
            self.client.register_failed.emit(error_msg)
            return False
    
    def check_token_valid(self):
        """Kiểm tra token xác thực còn hạn không"""
        user_data = self.client.utils._load_auth_token()
        if not user_data:
            return False
        
        # Lấy thông tin user từ Supabase để kiểm tra tính hợp lệ của token
        user_id = user_data.get('id')
        if not user_id:
            return False
        
        logger.info(f"Kiểm tra token cho user ID: {user_id}")
        
        response = self.client.user._get_user_by_id(user_id)
        if not response:
            return False
        
        # Kiểm tra trạng thái người dùng
        if response.get('status') not in ['trial', 'premium']:
            logger.warning(f"Trạng thái người dùng không hợp lệ: {response.get('status')}")
            return False
        
        # Cập nhật thông tin người dùng
        self.client.current_user = response
        
        # Kiểm tra thiết bị
        device_info = self.client.device._get_device_info()
        logger.info(f"Kiểm tra thiết bị: {device_info['device_id']} cho user ID: {user_id}")
        
        self.client.current_device = self.client.device._get_active_device(user_id, device_info['device_id'])
        
        # Nếu không tìm thấy thiết bị hoạt động, đăng ký thiết bị mới
        if not self.client.current_device:
            logger.info(f"Không tìm thấy thiết bị hoạt động, đăng ký thiết bị mới: {device_info['device_id']}")
            result = self.client.register_device(user_id, device_info)
            if result:
                # Đọc lại thông tin thiết bị sau khi đăng ký
                self.client.current_device = self.client.device._get_active_device(user_id, device_info['device_id'])
                logger.info(f"Đã đăng ký thiết bị mới thành công: {device_info['device_id']}")
            else:
                logger.error(f"Không thể đăng ký thiết bị mới: {device_info['device_id']}")
        else:
            logger.info(f"Đã tìm thấy thiết bị hoạt động: {device_info['device_id']}")
            # Cập nhật thời gian hoạt động của thiết bị
            self.client.update_device_activity()
        
        # Bắt đầu kiểm tra trạng thái tài khoản
        self.client.check_timer.start()
        
        return True
    
    def verify_account(self, user_id, activation_token):
        """Xác thực tài khoản"""
        try:
            logger.info(f"Đang xác thực tài khoản: {user_id}")
            logger.debug(f"Token kích hoạt: {activation_token[:8]}...")
            
            # Kiểm tra kết nối internet
            if not self.client.utils.check_internet_connection():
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
            
            url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}&select=*"
            response = requests.get(url, headers=self.client.headers)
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
        """
        Gửi yêu cầu đặt lại mật khẩu cho email.
        Phương thức mới sử dụng OTP thay vì token reset.
        
        Args:
            email (str): Email người dùng
            
        Returns:
            dict or None: Thông tin người dùng kèm theo OTP hoặc None nếu có lỗi
        """
        try:
            # Kiểm tra kết nối internet
            if not self.client.utils.check_internet_connection():
                logger.error("Không có kết nối internet")
                self.client.connection_error.emit("Không có kết nối internet")
                return None
            
            # Validate email
            if not email or not re.match(r"[^@]+@[^@]+\.[^@]+", email):
                logger.error(f"Email không hợp lệ: {email}")
                if hasattr(self.client, 'password_reset_error'):
                    self.client.password_reset_error.emit("Email không hợp lệ")
                return None
            
            logger.info(f"Đang gửi yêu cầu đặt lại mật khẩu cho email: {email}")
            
            # Kiểm tra email tồn tại
            user = self.client.user._get_user_by_email(email)
            if not user:
                logger.error(f"Email không tồn tại: {email}")
                if hasattr(self.client, 'password_reset_error'):
                    self.client.password_reset_error.emit("Email không tồn tại trong hệ thống")
                return None
            
            logger.debug(f"Tìm thấy tài khoản: {user['email']} (ID: {user['id']})")
            
            # Kiểm tra tài khoản bị khóa
            if user.get('is_locked', False):
                logger.warning(f"Tài khoản bị khóa: {email}")
                if hasattr(self.client, 'password_reset_error'):
                    self.client.password_reset_error.emit("Tài khoản đã bị khóa, vui lòng liên hệ quản trị viên")
                return None
            
            # Tạo mã OTP mới - sử dụng self.client.otp thay vì tạo mới
            otp_code = self.client.otp.generate_otp()
            logger.debug(f"Đã tạo mã OTP mới: {otp_code}")
            
            # Lưu OTP vào thông tin người dùng
            save_result = self.client.otp.save_otp_to_user(user['id'], otp_code)
            if not save_result:
                logger.error("Không thể lưu mã OTP")
                if hasattr(self.client, 'password_reset_error'):
                    self.client.password_reset_error.emit("Không thể lưu mã xác thực")
                return None
            
            # Gửi email OTP
            send_result = self.client.otp.send_otp(user['id'])
            if not send_result:
                logger.error("Không thể gửi mã xác thực")
                if hasattr(self.client, 'password_reset_error'):
                    self.client.password_reset_error.emit("Không thể gửi mã xác thực")
                return None
            
            # Đánh dấu user đang trong quá trình reset mật khẩu
            update_data = {
                "is_resetting_password": True,
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            update_url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user['id']}"
            update_response = requests.patch(update_url, headers=self.client.headers, json=update_data)
            
            if update_response.status_code not in [200, 204]:
                logger.error(f"Lỗi cập nhật trạng thái: {update_response.status_code}")
                if hasattr(self.client, 'password_reset_error'):
                    self.client.password_reset_error.emit("Không thể cập nhật trạng thái tài khoản")
                return None
            
            # Thêm OTP vào thông tin người dùng để trả về
            user['otp_code'] = otp_code
            
            # Phát signal thành công
            logger.info(f"Đã gửi yêu cầu đặt lại mật khẩu thành công cho: {email}")
            self.client.password_reset_sent.emit(user)
            
            return user
        
        except Exception as e:
            logger.exception(f"Lỗi khi gửi yêu cầu đặt lại mật khẩu: {str(e)}")
            if hasattr(self.client, 'password_reset_error'):
                self.client.password_reset_error.emit(f"Đã xảy ra lỗi: {str(e)}")
            else:
                # Nếu không có signal password_reset_error, thử dùng password_reset_failed
                if hasattr(self.client, 'password_reset_failed'):
                    self.client.password_reset_failed.emit(f"Đã xảy ra lỗi: {str(e)}")
            return None
    
    def set_new_password(self, user_id, new_password):
        """Đặt mật khẩu mới sau khi xác thực OTP"""
        try:
            logger.info(f"Đang đặt mật khẩu mới cho user ID: {user_id}")
            
            # Kiểm tra kết nối internet
            if not self.client.utils.check_internet_connection():
                error_msg = "Không có kết nối internet"
                logger.error(error_msg)
                self.client.password_reset_failed.emit(error_msg)
                return False
                
            # Mã hóa mật khẩu mới
            hashed_password = self.client.utils._hash_password(new_password)
            
            # Cập nhật mật khẩu và trạng thái reset
            update_data = {
                "password": hashed_password,
                "is_resetting_password": False,
                "updated_at": datetime.datetime.now().isoformat()
            }
            
            update_url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}"
            update_response = requests.patch(update_url, headers=self.client.headers, json=update_data)
            
            if update_response.status_code in [200, 204]:
                logger.info(f"Đặt mật khẩu mới thành công cho user ID: {user_id}")
                
                # Lấy thông tin người dùng mới nhất
                user = self.client.user._get_user_by_id(user_id)
                
                # Phát signal thành công
                self.client.password_reset_success.emit(user)
                return user
            else:
                error_msg = f"Lỗi cập nhật mật khẩu: {update_response.text}"
                logger.error(error_msg)
                self.client.password_reset_failed.emit(error_msg)
                return False
                
        except Exception as e:
            error_msg = f"Lỗi đặt mật khẩu mới: {str(e)}"
            logger.exception(error_msg)
            self.client.password_reset_failed.emit(error_msg)
            return False
    
    def logout(self, is_passive=False):
        """
        Đăng xuất
        
        Args:
            is_passive (bool): Đăng xuất bị động (do đăng nhập ở thiết bị khác) hay chủ động
        """
        try:
            # Lưu user_id trước khi xóa
            user_id = None
            if self.client.current_user:
                user_id = self.client.current_user.get('id')
            
            # Dừng tất cả phương thức theo dõi thay đổi
            if hasattr(self.client, 'stop_all_monitoring'):
                self.client.stop_all_monitoring()
            elif hasattr(self.client, 'stop_device_monitoring'):
                self.client.stop_device_monitoring()
            
            # Deactivate device
            if self.client.current_device:
                self.client.device._deactivate_device(self.client.current_device['id'])
            
            # Xóa thông tin người dùng hiện tại
            self.client.current_user = None
            self.client.current_device = None
            
            # Dừng timer
            self.client.check_timer.stop()
            
            # Xóa token xác thực
            self.client.utils._delete_auth_token()
            
            # Nếu có user_id, cập nhật active_device_id thành null 
            # khi đăng xuất chủ động (không phải do đăng nhập ở thiết bị khác)
            if user_id and not is_passive:
                try:
                    update_url = f"{self.client.supabase_url}/rest/v1/users?id=eq.{user_id}"
                    update_data = {
                        "active_device_id": None,
                        "updated_at": datetime.datetime.now().isoformat()
                    }
                    
                    update_headers = self.client.headers.copy()
                    requests.patch(update_url, headers=update_headers, json=update_data)
                    logger.info(f"Đã xóa active_device_id cho user: {user_id}")
                except Exception as e:
                    logger.error(f"Lỗi khi xóa active_device_id: {str(e)}")
            
            # Phát signal đăng xuất thành công với thông tin loại đăng xuất
            self.client.logout_success.emit(is_passive)
            
            return True
        except Exception as e:
            logger.error(f"Lỗi khi đăng xuất: {e}")
            return False 