import socket
import requests
from PyQt5.QtWidgets import QMessageBox, QApplication
from PyQt5.QtCore import QTimer

def check_internet_connection():
    """Kiểm tra kết nối internet bằng cách ping Google"""
    try:
        # Thử kết nối đến Google với timeout ngắn
        requests.get("https://www.google.com", timeout=3)
        return True
    except (requests.ConnectionError, requests.Timeout):
        return False

def show_internet_error_dialog(parent, logger, unlock_callback, success_callback):
    """
    Hiển thị dialog thông báo lỗi kết nối internet
    
    Args:
        parent: Widget cha để hiển thị dialog
        logger: Logger để ghi log
        unlock_callback: Callback để mở khóa các tab
        success_callback: Callback để gọi khi khởi tạo thành công
    """
    # Chuyển logic sang parent.show_internet_error_dialog() để tránh trùng lặp
    # và đảm bảo giao diện đồng nhất
    if hasattr(parent, 'show_internet_error_dialog'):
        parent.show_internet_error_dialog()
    else:
        # Fallback nếu không có phương thức show_internet_error_dialog
        from form_base import BaseForm
        
        # Tạo một instance của BaseForm tạm thời 
        base_form = BaseForm(parent)
        
        # Tạo dialog lỗi kết nối internet với nút OK
        dialog = base_form.create_error_dialog(
            parent,
            "Không có kết nối internet",
            "Tool cần kết nối internet để hoạt động.\nVui lòng kiểm tra và thử lại!",
            "OK"
        )
        
        dialog.exec_() 