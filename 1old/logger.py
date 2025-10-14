import os
import logging
import re
from datetime import datetime
from logging.handlers import RotatingFileHandler
from PyQt5.QtCore import QObject, pyqtSignal

class LoggerManager(QObject):
    """
    Quản lý logger của ứng dụng, ghi log trong bộ nhớ và gửi tín hiệu cho UI
    """
    # Tín hiệu để gửi log mới cho UI
    new_log_signal = pyqtSignal(str, str)  # (log_level, log_message)
    # Tín hiệu để gửi kết quả mới cho UI
    new_result_signal = pyqtSignal(str, str)  # (result_type, result_message)
    
    def __init__(self, log_dir=None):
        super().__init__()
        # Thiết lập logger
        self.logger = logging.getLogger('autoVideo')
        self.logger.setLevel(logging.DEBUG)
        
        # QUAN TRỌNG: Đặt propagate=False để tránh log trùng lặp
        self.logger.propagate = False
        
        # Thiết lập định dạng log
        formatter = logging.Formatter('%(asctime)s - autoVideo - %(levelname)s - %(message)s')
        
        # Xóa các handlers cũ nếu có
        for handler in self.logger.handlers[:]:
            self.logger.removeHandler(handler)
        
        # Thêm StreamHandler để log ra console thay vì file
        console_handler = logging.StreamHandler()
        console_handler.setLevel(logging.DEBUG)
        console_handler.setFormatter(formatter)
        self.logger.addHandler(console_handler)
        
        # Lưu trữ log trong bộ nhớ thay vì ghi ra file
        self.memory_logs = []
        self.memory_results = []
    
    def _remove_vietnamese_chars(self, text):
        """Loại bỏ các ký tự tiếng Việt và thay thế bằng ASCII tương đương"""
        # Bảng chuyển đổi cơ bản
        vietnamese_chars = {
            'à': 'a', 'á': 'a', 'ả': 'a', 'ã': 'a', 'ạ': 'a',
            'ă': 'a', 'ắ': 'a', 'ằ': 'a', 'ẳ': 'a', 'ẵ': 'a', 'ặ': 'a',
            'â': 'a', 'ấ': 'a', 'ầ': 'a', 'ẩ': 'a', 'ẫ': 'a', 'ậ': 'a',
            'đ': 'd',
            'è': 'e', 'é': 'e', 'ẻ': 'e', 'ẽ': 'e', 'ẹ': 'e',
            'ê': 'e', 'ế': 'e', 'ề': 'e', 'ể': 'e', 'ễ': 'e', 'ệ': 'e',
            'ì': 'i', 'í': 'i', 'ỉ': 'i', 'ĩ': 'i', 'ị': 'i',
            'ò': 'o', 'ó': 'o', 'ỏ': 'o', 'õ': 'o', 'ọ': 'o',
            'ô': 'o', 'ố': 'o', 'ồ': 'o', 'ổ': 'o', 'ỗ': 'o', 'ộ': 'o',
            'ơ': 'o', 'ớ': 'o', 'ờ': 'o', 'ở': 'o', 'ỡ': 'o', 'ợ': 'o',
            'ù': 'u', 'ú': 'u', 'ủ': 'u', 'ũ': 'u', 'ụ': 'u',
            'ư': 'u', 'ứ': 'u', 'ừ': 'u', 'ử': 'u', 'ữ': 'u', 'ự': 'u',
            'ỳ': 'y', 'ý': 'y', 'ỷ': 'y', 'ỹ': 'y', 'ỵ': 'y'
        }
        
        # Thay thế từng ký tự
        for vietnamese, ascii_char in vietnamese_chars.items():
            text = text.replace(vietnamese, ascii_char)
            text = text.replace(vietnamese.upper(), ascii_char.upper())
        
        # Loại bỏ các ký tự không phải ASCII còn lại
        return re.sub(r'[^\x00-\x7F]+', '?', text)
    
    def _log_and_emit(self, level, msg):
        """Log và emit signal cho UI"""
        try:
            # Phát tín hiệu với thời gian, level và message đầy đủ Unicode
            now = datetime.now().strftime('%Y-%m-%d %H:%M:%S')
            formatted_msg = f"{now} - {level.upper()} - {msg}"
            self.new_log_signal.emit(level, formatted_msg)
            
            # Lưu log vào bộ nhớ
            self.memory_logs.append(formatted_msg)
            
            # Giới hạn số lượng log lưu trong bộ nhớ
            if len(self.memory_logs) > 1000:
                self.memory_logs = self.memory_logs[-1000:]
            
            # Bản tin ASCII cho console (không có tiếng Việt)
            ascii_msg = self._remove_vietnamese_chars(msg)
            
            # Log với các handler thông qua logger
            if level == 'debug':
                self.logger.debug(ascii_msg)
            elif level == 'info':
                self.logger.info(ascii_msg)
            elif level == 'warning':
                self.logger.warning(ascii_msg)
            elif level == 'error':
                self.logger.error(ascii_msg)
            elif level == 'critical':
                self.logger.critical(ascii_msg)
        except Exception as e:
            # In ra lỗi không dùng tiếng Việt
            print(f"Log error: {str(e)}")
    
    def log_result(self, result_type, message):
        """
        Ghi kết quả vào bộ nhớ với loại cụ thể
        result_type: loại kết quả ('srt_result', 'video_list', 'model_ai', 'selected_videos')
        message: nội dung kết quả
        """
        # Xử lý tương thích ngược - nếu là claude_response, đổi thành model_ai
        if result_type == 'claude_response':
            result_type = 'model_ai'
        
        # Ghi thông tin vào log
        info_msg = f"Da ghi ket qua: {result_type}"  # Bản ASCII không dấu
        self.logger.info(info_msg)
        
        # Lưu kết quả vào bộ nhớ
        result_entry = f"[{result_type.upper()}] {message}\n\n"
        self.memory_results.append(result_entry)
        
        # Giới hạn số lượng kết quả lưu trong bộ nhớ
        if len(self.memory_results) > 100:
            self.memory_results = self.memory_results[-100:]
        
        # Phát tín hiệu kết quả riêng
        now = datetime.now().strftime('%Y-%m-%d %H:%M:%S')
        formatted_msg = f"{now} - RESULT - [{result_type.upper()}]\n{message}"
        self.new_result_signal.emit(result_type, formatted_msg)
    
    def debug(self, msg):
        """Ghi log debug"""
        self._log_and_emit('debug', msg)
    
    def info(self, msg):
        """Ghi log info"""
        self._log_and_emit('info', msg)
    
    def warning(self, msg):
        """Ghi log warning"""
        self._log_and_emit('warning', msg)
    
    def error(self, msg):
        """Ghi log error"""
        self._log_and_emit('error', msg)
    
    def critical(self, msg):
        """Ghi log critical"""
        self._log_and_emit('critical', msg)
    
    def get_logs(self):
        """Trả về tất cả log trong bộ nhớ"""
        return "\n".join(self.memory_logs)
    
    def get_results(self):
        """Trả về tất cả kết quả trong bộ nhớ"""
        return "".join(self.memory_results)

# Singleton instance
_logger_instance = None

def get_logger():
    """Trả về instance của LoggerManager"""
    global _logger_instance
    if _logger_instance is None:
        _logger_instance = LoggerManager()
    return _logger_instance