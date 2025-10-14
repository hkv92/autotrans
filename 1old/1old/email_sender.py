import smtplib
import logging
from email.mime.text import MIMEText
from email.mime.multipart import MIMEMultipart
from email.header import Header
import sys
import time

# Thiết lập logger chi tiết hơn
logging.basicConfig(
    level=logging.DEBUG,
    format='%(asctime)s - %(name)s - %(levelname)s - %(message)s',
    handlers=[
        logging.StreamHandler(sys.stdout)
    ]
)
logger = logging.getLogger('email_sender')

class EmailSender:
    def __init__(self, smtp_server='smtp.gmail.com', smtp_port=587, 
                 sender_email='aiautotool@gmail.com', 
                 sender_password='xayo tukt uipw vqyc'):
        """
        Khởi tạo EmailSender với thông tin SMTP
        """
        self.smtp_server = smtp_server
        self.smtp_port = smtp_port
        self.sender_email = sender_email
        self.sender_password = sender_password
        logger.debug(f"EmailSender được khởi tạo với: server={smtp_server}, port={smtp_port}, email={sender_email}")
    
    def send_otp_email(self, recipient_email, recipient_name, otp_code, expires_in=10):
        """
        Gửi email có chứa mã OTP
        
        Args:
            recipient_email (str): Địa chỉ email người nhận
            recipient_name (str): Tên người nhận
            otp_code (str): Mã OTP 4 chữ số
            expires_in (int): Thời gian hết hạn tính bằng phút
        
        Returns:
            bool: True nếu gửi thành công, False nếu thất bại
        """
        try:
            logger.info(f"Đang gửi email OTP tới: {recipient_email}, mã: {otp_code}")
            logger.debug(f"Thông tin chi tiết: email={recipient_email}, tên={recipient_name}, mã={otp_code}, hết hạn sau={expires_in} phút")
            
            # Tạo message
            msg = MIMEMultipart('alternative')
            msg['Subject'] = Header('Mã OTP', 'utf-8')
            msg['From'] = f"AutoVideo <{self.sender_email}>"
            msg['To'] = recipient_email
            
            # Tạo nội dung HTML
            html_content = self._create_otp_email_template(recipient_name, otp_code, expires_in)
            
            # Đính kèm nội dung HTML
            html_part = MIMEText(html_content, 'html', 'utf-8')
            msg.attach(html_part)
            
            # Đính kèm cả phần plain text để tăng khả năng vượt qua bộ lọc spam
            text_content = f"Xin chào {recipient_name},\n\nMã xác thực của bạn là: {otp_code}\n\nMã này có hiệu lực trong {expires_in} phút.\nVui lòng không chia sẻ mã này với bất kỳ ai.\n\nTrân trọng,\naiautotool"
            text_part = MIMEText(text_content, 'plain', 'utf-8')
            msg.attach(text_part)
            
            logger.debug("Đã tạo message email thành công")
            
            # Thêm debug để xác định bước nào gặp lỗi
            logger.debug(f"Bắt đầu kết nối tới SMTP server: {self.smtp_server}:{self.smtp_port}")
            
            # Kết nối và gửi email với nhiều thông tin debug hơn
            try:
                server = smtplib.SMTP(self.smtp_server, self.smtp_port)
                logger.debug("Đã kết nối tới SMTP server")
                
                server.ehlo()
                logger.debug("EHLO thành công")
                
                server.starttls()
                logger.debug("STARTTLS thành công")
                
                server.login(self.sender_email, self.sender_password)
                logger.debug("Đăng nhập thành công")
                
                server.send_message(msg)
                logger.debug("Đã gửi message")
                
                server.quit()
                logger.debug("Đã đóng kết nối SMTP")
                
            except smtplib.SMTPAuthenticationError:
                logger.error("Lỗi xác thực khi đăng nhập vào tài khoản email. Kiểm tra lại email/mật khẩu")
                return False
            except smtplib.SMTPException as smtp_e:
                logger.error(f"Lỗi SMTP: {str(smtp_e)}")
                return False
                
            logger.info(f"Đã gửi email OTP thành công tới: {recipient_email}")
            return True
        
        except Exception as e:
            logger.exception(f"Lỗi khi gửi email OTP: {str(e)}")
            return False
    
    def _create_otp_email_template(self, recipient_name, otp_code, expires_in):
        """
        Tạo mẫu email HTML với mã OTP
        """
        # Tạo mẫu email HTML đơn giản nhưng chuyên nghiệp
        html_template = f"""
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset="UTF-8">
            <title>Mã xác thực đăng ký tài khoản</title>
            <style>
                body {{ font-family: Arial, sans-serif; margin: 0; padding: 0; background-color: #f4f4f4; }}
                .container {{ width: 100%; max-width: 600px; margin: 0 auto; background-color: #ffffff; padding: 20px; }}
                .header {{ text-align: center; padding: 10px; }}
                .content {{ padding: 20px; }}
                .otp-code {{ font-size: 32px; font-weight: bold; text-align: center; letter-spacing: 8px; 
                           margin: 30px 0; padding: 15px; background-color: #f0f0f0; border-radius: 5px; }}
                .footer {{ text-align: center; font-size: 12px; color: #888888; margin-top: 20px; }}
            </style>
        </head>
        <body>
            <div class="container">
                <div class="header">
                    <h2>Mã xác thực đăng ký tài khoản</h2>
                </div>
                <div class="content">
                    <p>Xin chào <strong>{recipient_name}</strong>,</p>
                    <p>Dưới đây là mã xác thực để hoàn tất việc đăng ký tài khoản của bạn:</p>
                    
                    <div class="otp-code">{otp_code}</div>
                    
                    <p>Mã này có hiệu lực trong <strong>{expires_in} phút</strong>.</p>
                    <p>Vui lòng không chia sẻ mã này với bất kỳ ai.</p>
                </div>
                <div class="footer">
                    <p>Email này được gửi tự động. Vui lòng không trả lời.</p>
                    <p>&copy; aiautotool - Công cụ tự động hóa video chuyên nghiệp</p>
                </div>
            </div>
        </body>
        </html>
        """
        return html_template

# Khởi tạo đối tượng EmailSender sẵn sàng để sử dụng với app password đúng
# Lưu ý: App Password phải được tạo từ tài khoản Google
email_sender = EmailSender(
    smtp_server='smtp.gmail.com',
    smtp_port=587,
    sender_email='aiautotool@gmail.com',
    sender_password='xayo tukt uipw vqyc'  # App password đúng
)

# Hàm tiện ích để gửi OTP
def send_verification_otp(email, name, otp):
    """
    Gửi mã OTP xác thực đến email người dùng
    
    Args:
        email (str): Email người nhận
        name (str): Tên người nhận
        otp (str): Mã OTP 4 chữ số
    
    Returns:
        bool: True nếu gửi thành công, False nếu thất bại
    """
    logger.info(f"Bắt đầu gửi mã OTP {otp} tới {email}")
    logger.debug(f"Chi tiết: Email={email}, Tên={name}, OTP={otp}")
    
    if not email or not otp:
        logger.error(f"Email hoặc OTP không hợp lệ: Email={email}, OTP={otp}")
        return False
    
    # Kiểm tra đối tượng email_sender
    if not email_sender:
        logger.error("Đối tượng email_sender không tồn tại")
        return False
    
    # Thêm xử lý lỗi để đảm bảo không crash
    max_retries = 3
    for attempt in range(max_retries):
        try:
            logger.debug(f"Lần thử {attempt+1}: Gọi email_sender.send_otp_email({email}, {name}, {otp})")
            result = email_sender.send_otp_email(email, name, otp)
            logger.info(f"Kết quả gửi OTP lần {attempt+1}: {'thành công' if result else 'thất bại'}")
            if result:
                logger.info(f"Đã gửi OTP thành công tới {email} sau {attempt+1} lần thử")
                return True
            
            # Nếu thất bại, đợi một chút rồi thử lại
            if attempt < max_retries - 1:
                logger.warning(f"Lần thử {attempt+1} thất bại, thử lại sau 2 giây")
                time.sleep(2)
        except Exception as e:
            logger.exception(f"Lỗi khi gửi OTP lần {attempt+1}: {str(e)}")
            if attempt < max_retries - 1:
                logger.warning(f"Thử lại sau 2 giây")
                time.sleep(2)
    
    logger.error(f"Không thể gửi OTP sau {max_retries} lần thử")
    return False 