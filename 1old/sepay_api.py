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

class SepayAPI:
    def __init__(self, activation_service=None, api_token=None):
        # Nếu có activation_service, đọc token từ đó
        if activation_service:
            try:
                self.api_token = activation_service.get_config_value("sepay_api_token", api_token)
                # Đọc thông tin thanh toán từ Config
                payment_info = activation_service.get_payment_info()
                self.bank_name = payment_info['bank_name']
                self.bank_code = payment_info['bank_code']
                self.bank_account = payment_info['bank_account']
                self.account_name = payment_info['account_name']
                self.default_amount = payment_info['amount']
            except Exception as e:
                # Xử lý ngoại lệ khi không thể đọc cấu hình
                print(f"Lỗi khi đọc cấu hình thanh toán: {str(e)}")
                # Sử dụng giá trị mặc định
                self.api_token = api_token or "YOUR_SEPAY_API_TOKEN"
                # Thông tin mặc định
                self.bank_name = "Ngân hàng OCB"
                self.bank_code = "OCB"
                self.bank_account = "SEP221292"
                self.account_name = "NGUYỄN LÊ THUẦN"
                self.default_amount = 199000
        else:
            # Nếu không, sử dụng token được truyền vào hoặc giá trị mặc định
            self.api_token = api_token or "YOUR_SEPAY_API_TOKEN"
            # Thông tin mặc định
            self.bank_name = "Ngân hàng OCB"
            self.bank_code = "OCB"
            self.bank_account = "SEP221292"
            self.account_name = "NGUYỄN LÊ THUẦN"
            self.default_amount = 199000
            
        self.api_base_url = "https://my.sepay.vn/userapi"
        self.headers = {
            "Content-Type": "application/json",
            "Authorization": f"Bearer {self.api_token}"
        }
    
    def create_transaction(self, device_id, amount=500000, product_name="autoVideo"):
        """Tạo giao dịch thanh toán và mã QR"""
        try:
            # Tạo transaction ID
            transaction_id = f"AV{int(datetime.datetime.now().timestamp())}{uuid.uuid4().hex[:6]}"
            
            # Tạo nội dung thanh toán có chứa device_id
            payment_content = f"AUTOVIDEO{device_id}"
            
            # Tạo URL QR code từ SePay
            qr_url = f"https://qr.sepay.vn/img?bank={self.bank_code}&acc={self.bank_account}&template=compact&amount={amount}&des={payment_content}"
            
            # Tải hình ảnh QR code
            try:
                response = requests.get(qr_url, timeout=10)
                if response.status_code == 200:
                    qr_image = QImage.fromData(response.content)
                    qr_pixmap = QPixmap.fromImage(qr_image)
                else:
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
            except Exception as e:
                print(f"Lỗi tạo mã QR: {str(e)}")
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
            
            # Lưu thông tin giao dịch để kiểm tra sau này
            transaction_info = {
                'transaction_id': transaction_id,
                'device_id': device_id,
                'amount': amount,
                'payment_content': payment_content,
                'created_at': datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
                'status': 'pending'
            }
            
            return {
                'success': True,
                'transaction_id': transaction_id,
                'qr_pixmap': qr_pixmap,
                'payment_info': {
                    'bank_code': self.bank_code,
                    'account_number': self.bank_account,
                    'account_name': self.account_name,
                    'amount': amount,
                    'content': payment_content
                }
            }
                
        except Exception as e:
            print(f"Lỗi tạo giao dịch: {str(e)}")
            return {
                'success': False,
                'error': str(e)
            }
    
    def check_transaction_status(self, device_id, amount, transaction_id=None):
        """Kiểm tra trạng thái giao dịch từ SePay API"""
        try:
            # Xây dựng nội dung thanh toán để tìm kiếm
            payment_content = f"AUTOVIDEO{device_id}"
            print(f"[DEBUG] Tìm giao dịch với nội dung: {payment_content}")
            
            # Thời gian 10 phút trước để lọc giao dịch gần đây
            current_time = datetime.datetime.now()
            ten_minutes_ago = current_time - datetime.timedelta(minutes=10)
            transaction_date_min = ten_minutes_ago.strftime("%Y-%m-%d %H:%M:%S")
            
            # URL API lấy danh sách giao dịch gần đây
            url = f"{self.api_base_url}/transactions/list"
            params = {
                'transaction_date_min': transaction_date_min,
                'amount_in': amount,
                'limit': 20
            }
            
            # Gọi API
            response = requests.get(url, headers=self.headers, params=params, timeout=10)
            
            if response.status_code == 200:
                data = response.json()
                if 'transactions' in data and data['transactions']:
                    # Tìm giao dịch có nội dung chứa chuỗi AUTOVIDEO{device_id}
                    for transaction in data['transactions']:
                        transaction_content = transaction.get('transaction_content', '')
                        if payment_content in transaction_content:
                            # Đã tìm thấy giao dịch phù hợp
                            return {
                                'success': True,
                                'status': 'success',
                                'transaction_id': transaction['id'],
                                'amount': transaction['amount_in'],
                                'transaction_date': transaction['transaction_date']
                            }
            
            # Không tìm thấy giao dịch phù hợp
            return {
                'success': False,
                'status': 'pending',
                'message': 'Không tìm thấy giao dịch'
            }
                
        except Exception as e:
            print(f"Lỗi kiểm tra giao dịch: {str(e)}")
            return {
                'success': False,
                'status': 'error',
                'error': str(e)
            }
    
    def _generate_license_key(self):
        """Tạo mã kích hoạt ngẫu nhiên"""
        # Tạo 4 nhóm, mỗi nhóm 4 ký tự
        chars = string.ascii_uppercase + string.digits
        groups = []
        
        for _ in range(4):
            group = ''.join(random.choice(chars) for _ in range(4))
            groups.append(group)
        
        return '-'.join(groups)