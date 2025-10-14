from PyQt5.QtCore import QThread, pyqtSignal, QObject
import requests
import json
import datetime
import uuid
import hashlib
import string
import random
import qrcode
import io
from PyQt5.QtGui import QImage, QPixmap
import time

# Lớp logger đơn giản hóa
class SimpleLogger:
    def info(self, message):
        print(f"[INFO] {message}")
    
    def debug(self, message):
        print(f"[DEBUG] {message}")
    
    def warning(self, message):
        print(f"[WARNING] {message}")
    
    def error(self, message):
        print(f"[ERROR] {message}")

def base36_encode(number):
    """Chuyển đổi số nguyên sang cơ số 36"""
    chars = "0123456789abcdefghijklmnopqrstuvwxyz"
    base = len(chars)
    result = ""
    
    while number > 0:
        result = chars[number % base] + result
        number //= base
    
    return result or "0"

def generate_unique_payment_code(device_id, app_id="autovideo"):
    """Tạo mã thanh toán độc nhất dạng base36"""
    # Lấy timestamp hiện tại bằng milliseconds
    timestamp = int(time.time() * 1000)
    
    # Chuyển đổi timestamp sang cơ số 36
    timestamp_base36 = base36_encode(timestamp)
    
    # Lấy 6 ký tự đầu từ device_id
    user_prefix = device_id[:6]
    
    # Tạo 2 ký tự ngẫu nhiên
    random_suffix = ''.join(random.choices(string.ascii_lowercase + string.digits, k=2))
    
    # Kết hợp tất cả thành phần (không dùng dấu gạch nối)
    return f"{app_id}{user_prefix}{timestamp_base36}{random_suffix}"

class SepayWorker(QObject):
    """Đối tượng xử lý các tác vụ SePay trong luồng riêng"""
    # Định nghĩa các tín hiệu để giao tiếp với thread
    transaction_created = pyqtSignal(dict)
    transaction_status = pyqtSignal(dict)
    error_occurred = pyqtSignal(str)
    
    def __init__(self, config=None, api_token=None):
        super().__init__()
        self.api_token = api_token or ""
        self.api_url = "https://api.sepay.vn/api/v1"
        self.headers = {
            "Content-Type": "application/json",
            "Accept": "application/json",
        }
        
        # Thông tin thanh toán mặc định
        self.bank_name = "Ngân Hàng OCB"
        self.bank_code = "OCB"
        self.bank_account = "SEP221292"
        self.account_name = "NGUYỄN LÊ THUẦN"
        self.default_amount = 199000
        
        # Thông tin giao dịch
        self.transactions = {}
        self.device_id = None
        
        # Thiết lập các thông tin từ config nếu có
        self._load_config_from_object(config)
        
        # Lưu trạng thái running
        self.is_running = True
        
    def set_config(self, config):
        """Cập nhật cấu hình"""
        self._load_config_from_object(config)
        
    def _load_config_from_object(self, config):
        """Đọc cấu hình từ đối tượng config"""
        if not config:
            return
            
        try:
            # Đọc API token từ config
            if hasattr(config, 'get') and callable(config.get):
                self.api_token = config.get("sepay_api_token", self.api_token)
            
                # Đọc thông tin thanh toán từ config
                self.bank_name = config.get("payment_bank_name", self.bank_name)
                self.bank_code = config.get("payment_bank_code", self.bank_code)
                self.bank_account = config.get("payment_bank_account", self.bank_account)
                self.account_name = config.get("payment_account_name", self.account_name)
                self.default_amount = int(config.get("payment_amount", self.default_amount))
            
            # Cập nhật headers với token
            if self.api_token:
                self.headers["Authorization"] = f"Bearer {self.api_token}"
                print("[DEBUG] Đã cập nhật token API SePay")
                
        except Exception as e:
            print(f"[ERROR] Lỗi khi đọc cấu hình SePay: {str(e)}")

    def create_transaction(self, device_id, amount=None, product_name="autoVideo", transaction_id=None, content=None, bank_info=None):
        """Tạo giao dịch mới"""
        try:
            # Lấy giá dịch vụ từ cấu hình nếu không có
            if not amount:
                amount = self.default_amount
                
            # Tạo ID giao dịch unique
            transaction_id = transaction_id or f"TX-{device_id[:8]}-{datetime.datetime.now().strftime('%Y%m%d%H%M%S')}"
            
            # Sử dụng nội dung đã cung cấp hoặc tạo nội dung theo định dạng mới
            if content:
                payment_content = content
            else:
                # Lấy app_id từ cấu hình nếu có
                app_id = "autovideo"  # Mặc định
                if config and hasattr(config, 'get') and callable(config.get):
                    try:
                        app_id = config.get("app_id", "autovideo")
                    except:
                        pass
                
                # Tạo mã thanh toán độc nhất dạng base36
                payment_content = generate_unique_payment_code(device_id, app_id)
            
            # Chuẩn bị thông tin thanh toán
            payment_info = {}
            
            if bank_info:
                payment_info = {
                    'bank_code': bank_info.get('bank_code', self.bank_code),
                    'account_number': bank_info.get('account_number', self.bank_account),
                    'account_name': bank_info.get('account_name', self.account_name),
                    'amount': amount,
                    'content': payment_content
                }
            else:
                payment_info = {
                    'bank_code': self.bank_code,
                    'account_number': self.bank_account,
                    'account_name': self.account_name,
                    'amount': amount,
                    'content': payment_content
                }
            
            print(f"[DEBUG] Tạo giao dịch: {transaction_id}, nội dung: {payment_content}, giá: {amount}")
            
            # Tạo QR code VietQR
            print("[DEBUG] Đang tạo VietQR URL")
            qr_url = f"https://img.vietqr.io/image/{payment_info['bank_code']}-{payment_info['account_number']}-compact.png?amount={amount}&addInfo={payment_content}"
            
            # Tải hình ảnh QR code
            try:
                response = requests.get(qr_url, timeout=10)
                if response.status_code == 200:
                    qr_image = QImage.fromData(response.content)
                    qr_pixmap = QPixmap.fromImage(qr_image)
                    print("[DEBUG] Đã tải QR code thành công từ SePay")
                else:
                    print(f"[ERROR] Không thể tải QR từ SePay, status: {response.status_code}")
                    # Tạo QR code offline nếu không tải được từ SePay
                    qr = qrcode.QRCode(version=1, box_size=10, border=5)
                    vietqr_content = f"https://img.vietqr.io/image/{self.bank_code}-{self.bank_account}-compact.png?amount={amount}&addInfo={payment_content}"
                    qr.add_data(vietqr_content)
                    qr.make(fit=True)
                    
                    img = qr.make_image(fill='black', back_color='white')
                    
                    # Chuyển đổi để hiển thị trong QLabel
                    buffer = io.BytesIO()
                    img.save(buffer, format="PNG")
                    qr_image = QImage.fromData(buffer.getvalue())
                    qr_pixmap = QPixmap.fromImage(qr_image)
                    print("[DEBUG] Đã tạo QR code offline từ VietQR")
            except Exception as e:
                print(f"[ERROR] Lỗi tạo mã QR: {str(e)}")
                # Tạo QR code offline
                qr = qrcode.QRCode(version=1, box_size=10, border=5)
                vietqr_text = f"Chuyển khoản đến {self.bank_code} - {self.bank_account} - {self.account_name} - {amount}đ - Nội dung: {payment_content}"
                qr.add_data(vietqr_text)
                qr.make(fit=True)
                
                img = qr.make_image(fill='black', back_color='white')
                
                # Chuyển đổi để hiển thị trong QLabel
                buffer = io.BytesIO()
                img.save(buffer, format="PNG")
                qr_image = QImage.fromData(buffer.getvalue())
                qr_pixmap = QPixmap.fromImage(qr_image)
                print("[DEBUG] Đã tạo QR code offline với text")
            
            # Lưu thông tin giao dịch để kiểm tra sau này
            transaction_info = {
                'transaction_id': transaction_id,
                'device_id': device_id,
                'amount': amount,
                'payment_content': payment_content,
                'created_at': datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
                'status': 'pending'
            }
            print(f"[DEBUG] Thông tin giao dịch: {transaction_info}")
            
            # Phát tín hiệu kết quả
            result = {
                'success': True,
                'transaction_id': transaction_id,
                'qr_pixmap': qr_pixmap,
                'payment_info': payment_info
            }
            print("[DEBUG] Emitting transaction_created signal")
            self.transaction_created.emit(result)
            print("[DEBUG] Signal emitted")
                
        except Exception as e:
            error_message = f"Lỗi tạo giao dịch: {str(e)}"
            print(f"[ERROR] {error_message}")
            import traceback
            traceback.print_exc()
            self.error_occurred.emit(error_message)
    
    def check_transaction_status(self, transaction_id=None, device_id=None, amount=None):
        """Kiểm tra trạng thái giao dịch từ SePay API"""
        try:
            print(f"[DEBUG] Bắt đầu kiểm tra giao dịch với transaction_id={transaction_id}, device_id={device_id}, amount={amount}")
            
            # Nếu có transaction_id, kiểm tra trực tiếp
            if transaction_id:
                # URL API lấy thông tin giao dịch
                url = f"{self.api_url}/transactions/{transaction_id}"
                
                print(f"[DEBUG] Gọi API: {url}")
                print(f"[DEBUG] Headers: {self.headers}")
                
                # Gọi API
                response = requests.get(url, headers=self.headers, timeout=10)
                
                print(f"[DEBUG] Status code: {response.status_code}")
                
                if response.status_code == 200:
                    data = response.json()
                    
                    if 'transaction' in data:
                        transaction = data['transaction']
                        print(f"[DEBUG] Tìm thấy giao dịch: {transaction.get('id')}, trạng thái: {transaction.get('status')}")
                        
                        # Kiểm tra trạng thái
                        if transaction.get('status') == 'success':
                            result = {
                                'success': True,
                                'status': 'success',
                                'transaction_id': transaction_id,
                                'amount': transaction.get('amount_in'),
                                'transaction_date': transaction.get('transaction_date')
                            }
                            self.transaction_status.emit(result)
                            return
                
                # Nếu không tìm thấy hoặc không thành công, tiếp tục kiểm tra theo device_id và amount
            
            # Tìm kiểm giao dịch theo nội dung thanh toán thay vì chỉ device_id
            # Sử dụng định dạng nội dung như đã định nghĩa: {app_id}{device_id_short}{timestamp}
            payment_content = None
            
            # Lấy app_id từ cấu hình nếu có
            app_id = "autovideo"  # Mặc định
            if config and hasattr(config, 'get') and callable(config.get):
                try:
                    app_id = config.get("app_id", "autovideo")
                except:
                    pass
            
            if device_id:
                # Chỉ tìm giao dịch có nội dung chứa app_id và device_id
                # Không cần tìm timestamp hoặc phần ngẫu nhiên
                payment_content = f"{app_id}{device_id[:6]}"
            
            print(f"[DEBUG] Tìm giao dịch với nội dung chứa: {payment_content}")
            
            # Thời gian 10 phút trước để lọc giao dịch gần đây
            current_time = datetime.datetime.now()
            ten_minutes_ago = current_time - datetime.timedelta(minutes=10)
            transaction_date_min = ten_minutes_ago.strftime("%Y-%m-%d %H:%M:%S")
            
            # URL API lấy danh sách giao dịch gần đây
            url = f"{self.api_url}/transactions/list"
            params = {
                'transaction_date_min': transaction_date_min,
                'amount_in': amount,
                'limit': 20
            }
            
            print(f"[DEBUG] Gọi API: {url} với params: {params}")
            print(f"[DEBUG] Headers: {self.headers}")
            
            # Gọi API
            response = requests.get(url, headers=self.headers, params=params, timeout=10)
            
            print(f"[DEBUG] Status code: {response.status_code}")
            print(f"[DEBUG] Response: {response.text[:200]}...")  # Chỉ in 200 ký tự đầu
            
            if response.status_code == 200:
                data = response.json()
                transactions_count = len(data.get('transactions', []))
                print(f"[DEBUG] Nhận được {transactions_count} giao dịch")
                
                if transactions_count > 0:
                    # In ra một số thông tin giao dịch đầu tiên để kiểm tra
                    first_transaction = data['transactions'][0]
                    print(f"[DEBUG] Giao dịch đầu tiên: ID={first_transaction.get('id')}, Nội dung={first_transaction.get('transaction_content', '')}")
                
                if 'transactions' in data and data['transactions']:
                    # Tìm giao dịch có nội dung chứa chuỗi payment_content
                    for transaction in data['transactions']:
                        transaction_content = transaction.get('transaction_content', '')
                        print(f"[DEBUG] Kiểm tra giao dịch: {transaction.get('id')}, nội dung: {transaction_content}")
                        
                        if payment_content and payment_content in transaction_content:
                            # Đã tìm thấy giao dịch phù hợp
                            print(f"[DEBUG] Tìm thấy giao dịch phù hợp: {transaction.get('id')}")
                            result = {
                                'success': True,
                                'status': 'success',
                                'transaction_id': transaction['id'],
                                'amount': transaction['amount_in'],
                                'transaction_date': transaction['transaction_date']
                            }
                            self.transaction_status.emit(result)
                            return
                
                # Không tìm thấy giao dịch phù hợp
                print("[DEBUG] Không tìm thấy giao dịch phù hợp")
                result = {
                    'success': False,
                    'status': 'pending',
                    'message': 'Không tìm thấy giao dịch'
                }
                self.transaction_status.emit(result)
                    
        except Exception as e:
            error_message = f"Lỗi kiểm tra giao dịch: {str(e)}"
            print(f"[DEBUG] {error_message}")
            import traceback
            traceback.print_exc()  # In ra stack trace đầy đủ
            self.error_occurred.emit(error_message)
    
    def generate_license_key(self):
        """Tạo mã kích hoạt ngẫu nhiên"""
        # Tạo 4 nhóm, mỗi nhóm 4 ký tự
        chars = string.ascii_uppercase + string.digits
        groups = []
        
        for _ in range(4):
            group = ''.join(random.choice(chars) for _ in range(4))
            groups.append(group)
        
        return '-'.join(groups)


class SepayThread(QThread):
    """Đối tượng quản lý luồng xử lý SePay API"""
    # Định nghĩa các tín hiệu
    transaction_created = pyqtSignal(dict)
    transaction_status = pyqtSignal(dict)
    error_occurred = pyqtSignal(str)
    
    def __init__(self, config=None):
        super().__init__()
        
        # Khởi tạo các thuộc tính
        self.is_running = True
        
        # Lấy token từ config nếu có
        api_token = ""
        if config and hasattr(config, 'get') and callable(config.get):
            api_token = config.get("sepay_api_token", "")
            
        # Khởi tạo worker
        self.worker = SepayWorker(config, api_token)
        
        # Kết nối signals
        self.worker.transaction_created.connect(self.transaction_created)
        self.worker.transaction_status.connect(self.transaction_status)
        self.worker.error_occurred.connect(self.error_occurred)
        
    def set_config(self, config):
        """Cập nhật cấu hình cho worker"""
        if config:
            self.worker.set_config(config)
            
    def run(self):
        """Chức năng chính của thread"""
        print("[INFO] SepayThread đã khởi động")
        
        # Kiểm tra xem đã có API token chưa
        if not self.worker.api_token:
            self.error_occurred.emit("API token SePay chưa được cấu hình")
            
        # Vòng lặp xử lý
        while self.is_running:
            # Xử lý công việc
            # ...
            
            # Ngủ một chút để giảm tải CPU
            self.msleep(100)
            
        print("[INFO] SepayThread đã kết thúc")

    def stop(self):
        """Dừng thread an toàn"""
        try:
            # Dừng thread worker
            if hasattr(self, 'worker_thread') and self.worker_thread.isRunning():
                self.worker_thread.quit()
                self.worker_thread.wait(1000)
            
            # Dừng thread này
            self.quit()
        except Exception as e:
            print(f"[ERROR] Lỗi khi dừng SepayThread: {str(e)}")

    def __del__(self):
        """Đảm bảo thread dừng lại khi bị hủy"""
        try:
            self.stop()
            if self.isRunning():
                self.wait(2000)  # Đợi tối đa 2 giây
        except:
            pass  # Bỏ qua lỗi khi hủy thread