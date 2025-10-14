"""
Module quản lý thanh toán và xử lý QR code cho ứng dụng
"""
import logging
import traceback
import time
import json
import io
import qrcode
from datetime import datetime, timedelta
from PyQt5.QtGui import QPixmap, QImage
import uuid

from sepay_thread import SepayThread

class ActivatePaymentService:
    """
    Lớp xử lý thanh toán và quản lý giao dịch
    """
    
    def __init__(self, device_id=None, app_id="autovideo", cache=None):
        """
        Khởi tạo service thanh toán
        
        Args:
            device_id (str): ID thiết bị
            app_id (str): ID ứng dụng, mặc định là "autovideo"
            cache: Đối tượng cache (tùy chọn)
        """
        self.logger = logging.getLogger("ActivatePaymentService")
        self.device_id = device_id
        self.app_id = app_id
        self.cache = cache
        self.sepay_thread = None
        self.current_transaction = None
        self.transaction_timeout = 600  # Thời gian timeout cho giao dịch (giây)
        
    def create_transaction(self, amount, description=None, callback=None):
        """
        Tạo giao dịch thanh toán
        
        Args:
            amount (float): Số tiền thanh toán
            description (str, optional): Mô tả giao dịch
            callback (callable, optional): Hàm callback khi tạo giao dịch xong
            
        Returns:
            dict: Thông tin giao dịch hoặc None nếu lỗi
        """
        try:
            # Tạo SepayThread nếu chưa có
            if not self.sepay_thread:
                self.sepay_thread = SepayThread()
                self.sepay_thread.transaction_created.connect(callback if callback else self._on_transaction_created)
                self.sepay_thread.error_occurred.connect(self._on_error_occurred)
                
            # Chuẩn bị thông tin giao dịch
            if not description:
                description = f"Thanh toán kích hoạt app {self.app_id}"
                
            # Thêm thông tin thiết bị vào dữ liệu giao dịch
            transaction_data = {
                "amount": amount,
                "device_id": self.device_id,
                "app_id": self.app_id,
                "description": description,
                "create_time": datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
                "expiry_time": (datetime.now() + timedelta(seconds=self.transaction_timeout)).strftime("%Y-%m-%d %H:%M:%S")
            }
            
            # Tạo giao dịch
            self.sepay_thread.create_transaction(amount, description, transaction_data)
            return transaction_data
        except Exception as e:
            self.logger.error(f"Lỗi khi tạo giao dịch: {str(e)}")
            traceback.print_exc()
            return None
    
    def check_transaction_status(self, transaction_id, callback=None):
        """
        Kiểm tra trạng thái giao dịch
        
        Args:
            transaction_id (str): ID giao dịch cần kiểm tra
            callback (callable, optional): Hàm callback khi kiểm tra xong
            
        Returns:
            bool: True nếu đã bắt đầu kiểm tra, False nếu lỗi
        """
        try:
            # Tạo SepayThread nếu chưa có
            if not self.sepay_thread:
                self.sepay_thread = SepayThread()
                self.sepay_thread.transaction_status_updated.connect(callback if callback else self._on_transaction_status_updated)
                self.sepay_thread.error_occurred.connect(self._on_error_occurred)
            
            # Gọi kiểm tra
            self.sepay_thread.check_transaction_status(transaction_id)
            return True
        except Exception as e:
            self.logger.error(f"Lỗi khi kiểm tra trạng thái giao dịch: {str(e)}")
            traceback.print_exc()
            return False
    
    def create_subscription_from_transaction(self, transaction_id, amount, duration_months=1, callback=None):
        """
        Tạo đăng ký từ giao dịch đã thanh toán
        
        Args:
            transaction_id (str): ID giao dịch đã thanh toán
            amount (float): Số tiền đã thanh toán
            duration_months (int): Thời hạn đăng ký (tháng)
            callback (callable, optional): Hàm callback khi tạo đăng ký xong
            
        Returns:
            bool: True nếu đã bắt đầu tạo, False nếu lỗi
        """
        try:
            # Tạo SepayThread nếu chưa có
            if not self.sepay_thread:
                self.sepay_thread = SepayThread()
                self.sepay_thread.subscription_created.connect(callback if callback else self._on_subscription_created)
                self.sepay_thread.error_occurred.connect(self._on_error_occurred)
            
            # Tính thời gian hết hạn
            end_date = datetime.now() + timedelta(days=duration_months * 30)
            
            # Chuẩn bị dữ liệu đăng ký
            subscription_data = {
                "device_id": self.device_id,
                "app_id": self.app_id,
                "transaction_id": transaction_id,
                "amount": amount,
                "start_date": datetime.now().strftime("%Y-%m-%d"),
                "end_date": end_date.strftime("%Y-%m-%d"),
                "status": "trial"
            }
            
            # Tạo đăng ký
            self.sepay_thread.create_subscription(subscription_data)
            return True
        except Exception as e:
            self.logger.error(f"Lỗi khi tạo đăng ký từ giao dịch: {str(e)}")
            traceback.print_exc()
            return False
    
    def _on_transaction_created(self, result):
        """
        Xử lý khi tạo giao dịch xong
        
        Args:
            result (dict): Kết quả tạo giao dịch
        """
        try:
            if result and isinstance(result, dict) and result.get('transaction_id'):
                self.current_transaction = result
                self.logger.info(f"Đã tạo giao dịch: {result['transaction_id']}")
            else:
                self.logger.error(f"Tạo giao dịch thất bại: {result}")
        except Exception as e:
            self.logger.error(f"Lỗi khi xử lý kết quả tạo giao dịch: {str(e)}")
            traceback.print_exc()
    
    def _on_transaction_status_updated(self, result):
        """
        Xử lý khi cập nhật trạng thái giao dịch
        
        Args:
            result (dict): Kết quả kiểm tra trạng thái
        """
        try:
            if result and isinstance(result, dict):
                if result.get('status') == 'paid':
                    self.logger.info(f"Giao dịch {result.get('transaction_id')} đã thanh toán")
                elif result.get('status') == 'pending':
                    self.logger.info(f"Giao dịch {result.get('transaction_id')} đang chờ thanh toán")
                else:
                    self.logger.info(f"Giao dịch {result.get('transaction_id')} có trạng thái: {result.get('status')}")
            else:
                self.logger.error(f"Kiểm tra trạng thái giao dịch thất bại: {result}")
        except Exception as e:
            self.logger.error(f"Lỗi khi xử lý kết quả kiểm tra trạng thái giao dịch: {str(e)}")
            traceback.print_exc()
    
    def _on_subscription_created(self, result):
        """
        Xử lý khi tạo đăng ký xong
        
        Args:
            result (dict): Kết quả tạo đăng ký
        """
        try:
            if result and isinstance(result, dict) and result.get('subscription_id'):
                self.logger.info(f"Đã tạo đăng ký: {result['subscription_id']}")
            else:
                self.logger.error(f"Tạo đăng ký thất bại: {result}")
        except Exception as e:
            self.logger.error(f"Lỗi khi xử lý kết quả tạo đăng ký: {str(e)}")
            traceback.print_exc()
    
    def _on_error_occurred(self, error_message):
        """
        Xử lý khi có lỗi xảy ra
        
        Args:
            error_message (str): Thông báo lỗi
        """
        self.logger.error(f"Lỗi: {error_message}")
    
    def stop_all_threads(self):
        """
        Dừng tất cả các thread đang chạy
        """
        try:
            if self.sepay_thread and self.sepay_thread.isRunning():
                self.sepay_thread.stop()
                self.sepay_thread.wait(2000)  # Đợi tối đa 2 giây
        except Exception as e:
            self.logger.error(f"Lỗi khi dừng thread: {str(e)}")
            traceback.print_exc()

    def process_payment(self, payment_info):
        """Xử lý thanh toán và kích hoạt gói"""
        # Mô phỏng xử lý thanh toán
        self.payment_processing.emit()
        try:
            if not self.supabase:
                return False, "Không có kết nối Supabase"
            
            # Chuẩn bị dữ liệu thanh toán
            payment_data = {
                "package_id": payment_info.get('package_id', 1),
                "package_name": payment_info.get('package_name', 'Standard'),
                "amount": payment_info.get('amount', 299000),
                "currency": payment_info.get('currency', 'VND'),
                "payment_method": payment_info.get('payment_method', 'bank_transfer'),
                "transaction_id": payment_info.get('transaction_id', ''),
                "payment_date": datetime.datetime.now().isoformat(),
                "duration": payment_info.get('duration', 30),  # Thời hạn gói (ngày)
                "status": "completed"
            }
            
            # Gọi API để nâng cấp tài khoản
            status, message = self.supabase.upgrade_account(payment_data)
            
            if status:
                self.payment_success.emit()
                return True, "Thanh toán thành công"
            else:
                self.payment_failed.emit(message)
                return False, message
                
        except Exception as e:
            error_msg = f"Lỗi khi xử lý thanh toán: {str(e)}"
            print(error_msg)
            self.payment_failed.emit(error_msg)
            return False, error_msg
            
    def create_payment_data(self, user_id, package_info):
        """Tạo dữ liệu thanh toán"""
        payment_id = str(uuid.uuid4())
        timestamp = datetime.datetime.now().isoformat()
        today = datetime.date.today().isoformat()
        
        # Tính ngày hết hạn dựa trên thời hạn gói
        duration = package_info.get('duration', 30)  # Mặc định 30 ngày
        end_date = (datetime.date.today() + datetime.timedelta(days=duration)).isoformat()
        
        # Tạo dữ liệu thanh toán
        payment_data = {
            "id": payment_id,
            "user_id": user_id,
            "package_id": package_info.get('id', 1),
            "package_name": package_info.get('name', 'Standard'),
            "amount": package_info.get('price', 299000),
            "currency": "VND",
            "payment_method": "bank_transfer",
            "transaction_id": f"TX-{int(time.time())}",
            "status": "completed",
            "payment_date": timestamp,
            "created_at": timestamp,
            "updated_at": timestamp
        }
        
        # Dữ liệu cập nhật cho người dùng
        user_update = {
            "status": "premium",  # Đổi thành premium
            "subscription_type": "premium",
            "subscription_start_date": today,
            "subscription_end_date": end_date,
            "updated_at": timestamp
        }


class ActivateQRCodeHandler:
    """
    Lớp xử lý tạo và hiển thị QR code
    """
    
    def __init__(self):
        """
        Khởi tạo handler QR code
        """
        self.logger = logging.getLogger("ActivateQRCodeHandler")
        
    def create_qr_code(self, data, box_size=10, border=4):
        """
        Tạo QR code từ dữ liệu
        
        Args:
            data (str): Dữ liệu cần mã hóa thành QR code
            box_size (int): Kích thước điểm trong QR
            border (int): Kích thước viền
            
        Returns:
            QImage: Đối tượng QImage chứa QR code
        """
        try:
            # Tạo QR code
            qr = qrcode.QRCode(
                version=1,
                error_correction=qrcode.constants.ERROR_CORRECT_L,
                box_size=box_size,
                border=border,
            )
            qr.add_data(data)
            qr.make(fit=True)
            
            # Tạo hình ảnh
            qr_img = qr.make_image(fill_color="black", back_color="white")
            
            # Chuyển đổi sang QImage
            img_bytes = io.BytesIO()
            qr_img.save(img_bytes, format='PNG')
            img_bytes.seek(0)
            
            # Tạo QImage từ dữ liệu PNG
            q_img = QImage.fromData(img_bytes.getvalue())
            
            return q_img
        except Exception as e:
            self.logger.error(f"Lỗi khi tạo QR code: {str(e)}")
            traceback.print_exc()
            return None
    
    def create_qr_pixmap(self, data, width=300, height=300):
        """
        Tạo QR code dưới dạng QPixmap với kích thước cụ thể
        
        Args:
            data (str): Dữ liệu cần mã hóa thành QR code
            width (int): Chiều rộng yêu cầu
            height (int): Chiều cao yêu cầu
            
        Returns:
            QPixmap: Đối tượng QPixmap chứa QR code
        """
        try:
            # Tạo QImage với kích thước lớn
            q_img = self.create_qr_code(data, box_size=20, border=4)
            
            if not q_img:
                return None
                
            # Chuyển thành QPixmap và điều chỉnh kích thước
            pixmap = QPixmap.fromImage(q_img)
            
            # Scale nếu cần
            if width > 0 and height > 0:
                pixmap = pixmap.scaled(width, height)
                
            return pixmap
        except Exception as e:
            self.logger.error(f"Lỗi khi tạo QR pixmap: {str(e)}")
            traceback.print_exc()
            return None
    
    def create_payment_qr(self, payment_info, width=300, height=300):
        """
        Tạo QR code cho thanh toán
        
        Args:
            payment_info (dict): Thông tin thanh toán
            width (int): Chiều rộng yêu cầu
            height (int): Chiều cao yêu cầu
            
        Returns:
            QPixmap: Đối tượng QPixmap chứa QR code thanh toán
        """
        try:
            # Nếu payment_info là dict, chuyển thành chuỗi JSON
            if isinstance(payment_info, dict):
                payment_str = json.dumps(payment_info)
            else:
                payment_str = str(payment_info)
                
            # Tạo QR code
            return self.create_qr_pixmap(payment_str, width, height)
        except Exception as e:
            self.logger.error(f"Lỗi khi tạo QR code thanh toán: {str(e)}")
            traceback.print_exc()
            return None 