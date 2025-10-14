from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                          QPushButton, QGroupBox, QLineEdit, QMessageBox,
                          QSizePolicy, QFrame, QApplication, QDialog, QDateTimeEdit, QDialogButtonBox, QGridLayout, QSpacerItem, QMainWindow)
from PyQt5.QtCore import Qt, pyqtSignal, QTimer, QDateTime, QThread, QObject
from PyQt5.QtGui import QPixmap, QImage, QMovie
import qrcode
import io
import datetime
import platform
from sepay_thread import SepayThread
import socket
# Thay đổi import để sử dụng các module form đã tách
from form_init import FormContainer, FormState, AccountStatusWidget
from supabase_client import SupabaseClient
from __init__ import get_device_id, is_activated, activate_device
from worker_manager import worker_manager, Worker, WorkerSignals
import time  # Thêm thư viện time để xử lý timeout
import uuid
import hashlib
import json
import sys
import os
import logging
import requests

# Sử dụng logger với encoding utf-8
logger = logging.getLogger('activate_tab')

# Đảm bảo sử dụng encoding utf-8 cho logger
for handler in logging.root.handlers:
    if isinstance(handler, logging.FileHandler):
        handler.encoding = 'utf-8'

# Thêm lớp cache để lưu trữ kết quả
class SheetCache:
    """Lớp cache lưu trữ kết quả để giảm số lần gọi API"""
    
    def __init__(self, default_ttl=300):  # TTL mặc định 5 phút (300 giây)
        self.cache = {}  # {key: (value, timestamp)}
        self.default_ttl = default_ttl
        
    def get(self, key, default=None):
        """Lấy giá trị từ cache, trả về default nếu không tồn tại hoặc đã hết hạn"""
        if key in self.cache:
            value, timestamp = self.cache[key]
            if time.time() - timestamp < self.default_ttl:
                return value
            else:
                # Xóa cache đã hết hạn
                del self.cache[key]
        return default
        
    def set(self, key, value, ttl=None):
        """Lưu giá trị vào cache với TTL tùy chọn"""
        if ttl is None:
            ttl = self.default_ttl
        self.cache[key] = (value, time.time())
        
    def invalidate(self, key=None):
        """Xóa một key cụ thể hoặc toàn bộ cache"""
        if key is not None:
            if key in self.cache:
                del self.cache[key]
        else:
            self.cache.clear()
            
    def has_valid(self, key):
        """Kiểm tra xem key có tồn tại và còn hạn không"""
        if key in self.cache:
            _, timestamp = self.cache[key]
            return time.time() - timestamp < self.default_ttl
        return False

class LoadingOverlay(QWidget):
    """Widget hiển thị overlay loading"""
    def __init__(self, parent=None):
        super().__init__(parent)
        
        # Ẩn hoàn toàn overlay
        self.setVisible(False)
        
        # Lưu trữ parent để truy cập main window
        self.parent = parent
        
    def show_loading(self, message="Đang xử lý..."):
        """Hiển thị thông báo trong status bar thay vì overlay"""
        # Tìm main window để cập nhật status bar
        main_window = self.find_main_window()
        if main_window and hasattr(main_window, 'statusBar'):
            main_window.statusBar().showMessage(message)
            print(f"[STATUS] {message}")
        
    def hide_loading(self):
        """Ẩn thông báo loading trong status bar"""
        main_window = self.find_main_window()
        if main_window and hasattr(main_window, 'statusBar'):
            main_window.statusBar().clearMessage()
            
    def find_main_window(self):
        """Tìm main window từ parent widget"""
        parent = self.parent
        while parent is not None:
            # Kiểm tra xem parent có phải là QMainWindow không
            if isinstance(parent, QMainWindow):
                return parent
                
            # Di chuyển lên parent widget tiếp theo
            parent = parent.parent()
            
        # Tìm main window từ QApplication
        from PyQt5.QtWidgets import QApplication
        for widget in QApplication.topLevelWidgets():
            if isinstance(widget, QMainWindow):
                return widget
                
        return None


class ActivateTab(QWidget):
    # Tạo signal bên ngoài __init__
    activation_changed = pyqtSignal(bool)
    signal_activation_status = pyqtSignal(dict)  # Signal để gửi kết quả kiểm tra trạng thái kích hoạt
    
    def __init__(self, parent=None):
        super().__init__(parent)
        self.config = parent.config if parent else None
        
        # Khởi tạo thuộc tính device_id và supabase
        self.device_id = None  # Khởi tạo giá trị mặc định
        self.supabase = SupabaseClient(config=self.config)
        self.activation_status = self._create_default_activation_status()
        
        # Khởi tạo giao diện
        self.setup_ui()
        
        # Khởi tạo device ID
        self.init_device_id()
        
        # Hiển thị form đăng nhập sau khi khởi tạo
        QTimer.singleShot(100, self.show_login_form)
        print("ActivateTab đã được khởi tạo")
        
    def _create_default_activation_status(self):
        """Tạo đối tượng trạng thái kích hoạt mặc định"""
        return {
            'success': False,
            'activated': False,
            'device_id': None,
            'message': "Chưa kích hoạt",
            'expiry': None,
            'subscription_type': None,
            'remaining_days': 0
        }
        
    def setup_ui(self):
        """Thiết lập giao diện"""
        print("Đang thiết lập UI cho ActivateTab")
        # Layout chính
        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 20, 20, 20)  # Thêm margins để nhìn đẹp hơn
        layout.setSpacing(20)  # Thêm spacing cho đẹp
        
        # Form container với config
        self.form_container = FormContainer(self, config=self.config)
        layout.addWidget(self.form_container, 0, Qt.AlignCenter)  # Căn giữa form
        
        # Account status widget (ẩn ban đầu)
        self.account_status = AccountStatusWidget(self)
        self.account_status.setVisible(False)
        # Kết nối signals
        self.account_status.logout_requested.connect(self.on_logout_clicked)
        self.account_status.upgrade_requested.connect(self.show_upgrade_dialog)
        layout.addWidget(self.account_status, 0, Qt.AlignCenter)  # Căn giữa thông tin tài khoản
        
        # Thêm loading overlay
        self.loading_overlay = LoadingOverlay(self)
        
        # Thêm stretch để đẩy nội dung lên trên
        layout.addStretch(1)
        
        # Kết nối signals
        self._connect_signals()
        print(f"Kích thước ActivateTab: {self.size()}")
        
    def _connect_signals(self):
        """Kết nối các signals"""
        # Form container signals
        self.form_container.login_widget.login_success.connect(self.on_login_success)
        self.form_container.register_widget.registration_completed.connect(self.on_registration_completed)
        
        # Kết nối signal thông báo trạng thái
        self.form_container.register_widget.status_message.connect(self.show_status_message)
        
    def show_login_form(self):
        """Hiển thị form đăng nhập"""
        print("Hiển thị form đăng nhập")
        
        # Reset trạng thái form đăng nhập
        if hasattr(self.form_container, 'login_widget'):
            self.form_container.login_widget.reset_form()
            
        # Hiển thị form và chuyển đến tab đăng nhập
        self.form_container.setVisible(True)
        self.form_container.switch_form(FormState.LOGIN)
        self.account_status.setVisible(False)
        
        print(f"Form container visible: {self.form_container.isVisible()}")
        print(f"Current form: {self.form_container.current_state}")
        
    def show_register_form(self):
        """Hiển thị form đăng ký"""
        print("Hiển thị form đăng ký")
        self.form_container.setVisible(True)
        self.form_container.switch_form(FormState.REGISTER)
        self.account_status.setVisible(False)
        print(f"Form container visible: {self.form_container.isVisible()}")
        print(f"Current form: {self.form_container.current_state}")
        
    def hideLoginForm(self):
        """Ẩn form và hiển thị trạng thái tài khoản"""
        print("Ẩn form đăng nhập/đăng ký")
        self.form_container.setVisible(False)
        self.account_status.setVisible(True)
        print(f"Form container visible: {self.form_container.isVisible()}")
        print(f"Account status visible: {self.account_status.isVisible()}")
        
    def on_login_success(self, user_data):
        """Xử lý khi đăng nhập thành công"""
        logger.info(f"ActivateTab.on_login_success với user_data: {user_data.get('email')}")
        
        # Lưu thông tin người dùng hiện tại
        self.supabase.current_user = user_data
        
        # Nếu người dùng đang trong trạng thái dùng thử, cập nhật thời gian dùng thử từ cấu hình
        if user_data.get('status') == 'trial' and user_data.get('id'):
            try:
                # Lấy số ngày dùng thử từ cấu hình
                trial_days = int(self.supabase.get_config("trial_days", "3"))
                
                # Tính toán ngày bắt đầu và kết thúc mới
                today = datetime.date.today()
                start_date = today.isoformat()
                end_date = (today + datetime.timedelta(days=trial_days)).isoformat()
                
                # Cập nhật thông tin trong cơ sở dữ liệu
                user_id = user_data['id']
                update_url = f"{self.supabase.supabase_url}/rest/v1/users?id=eq.{user_id}"
                update_data = {
                    "subscription_start_date": start_date,
                    "subscription_end_date": end_date,
                    "updated_at": datetime.datetime.now().isoformat()
                }
                
                update_headers = self.supabase.headers.copy()
                update_headers["Prefer"] = "return=representation"
                
                update_response = requests.patch(update_url, headers=update_headers, json=update_data)
                
                if update_response.status_code == 200 and update_response.json():
                    # Cập nhật thông tin người dùng hiện tại
                    updated_user = update_response.json()
                    if isinstance(updated_user, list) and len(updated_user) > 0:
                        self.supabase.current_user = updated_user[0]
                        user_data = updated_user[0]
                    
                logger.info(f"Đã cập nhật thời gian dùng thử cho user ID: {user_id}, trial_days: {trial_days}")
            except Exception as e:
                logger.error(f"Lỗi khi cập nhật thời gian dùng thử: {str(e)}")
        
        # Cập nhật trạng thái kích hoạt
        self.update_status_display()
        
        # Ẩn form đăng nhập
        self.hideLoginForm()
        
        # Hiển thị widget thông tin tài khoản
        if self.account_status:
            self.account_status.set_user_data(user_data)
            self.account_status.setVisible(True)
            
        # Cập nhật trạng thái đăng nhập
        status = user_data.get('status', '')
        activated = status in ["trial", "premium"]
        
        # Phát signal thông báo trạng thái kích hoạt
        self.activation_changed.emit(activated)
        
        # Cập nhật trạng thái kích hoạt
        self.activation_status = {
            'success': True,
            'activated': activated,
            'device_id': self.device_id,
            'message': f"Tài khoản {status}",
            'expiry': user_data.get('subscription_end_date', ''),
            'subscription_type': status,
            'trial': {
                'is_trial': status == 'trial',
                'days_left': self.supabase.get_subscription_days_left() if hasattr(self.supabase, 'get_subscription_days_left') else 0,
                'is_expired': False
            },
            'require_registration': False
        }
        
        self.signal_activation_status.emit(self.activation_status)
        logger.info(f"Đã phát tín hiệu activation_changed({activated}) và signal_activation_status")
        
    def on_registration_completed(self):
        """Xử lý khi đăng ký thành công"""
        # Chuyển sang form xác thực OTP
        self.form_container.switch_form(FormState.VERIFY)
        
    def on_verify_completed(self):
        """Xử lý khi xác thực OTP thành công"""
        # Ẩn form container
        self.form_container.setVisible(False)
        
        # Hiển thị thông báo thành công
        QMessageBox.information(
            self,
            "Xác thực thành công",
            "Tài khoản của bạn đã được xác thực thành công!"
        )
        
    def on_reset_completed(self):
        """Xử lý khi gửi yêu cầu khôi phục mật khẩu thành công"""
        # Chuyển về form đăng nhập
        self.form_container.switch_form(FormState.LOGIN)
        
        # Hiển thị thông báo
        QMessageBox.information(
            self,
            "Gửi yêu cầu thành công",
            "Hướng dẫn khôi phục mật khẩu đã được gửi đến email của bạn.\nVui lòng kiểm tra email và làm theo hướng dẫn."
        )

    def init_device_id(self):
        """Khởi tạo device ID và cập nhật giao diện"""
        try:
            # Sử dụng module mới để lấy device ID
            self.device_id = get_device_id()
            self.update_status_display()
            
            # Kiểm tra token xác thực Supabase
            if self.supabase.check_token_valid():
                # Đã có token hợp lệ
                self.on_login_success(self.supabase.current_user)
            else:
                # Không có token hoặc token không hợp lệ
                # Kiểm tra trạng thái kích hoạt thông qua phương thức cũ
                QTimer.singleShot(1000, self.check_activation_status)
                
                # Hiển thị form đăng nhập
                QTimer.singleShot(1500, self.show_login_form)
        except Exception as e:
            print(f"Lỗi khi khởi tạo device ID: {str(e)}")

    def update_user_info_display(self):
        """Cập nhật hiển thị thông tin người dùng"""
        # Không làm gì vì không còn sử dụng Supabase
        pass

    def update_subscription_info(self):
        """Cập nhật thông tin đăng ký"""
        # Không làm gì vì không còn sử dụng Supabase
        pass

    def update_subscription_display(self):
        """Cập nhật hiển thị thông tin đăng ký"""
        # Không làm gì vì không còn sử dụng Supabase
        pass

    def update_status_display(self):
        """Cập nhật hiển thị trạng thái kích hoạt"""
        try:
            # Kiểm tra nếu đã đăng nhập Supabase
            if self.supabase.current_user:
                # Cập nhật widget trạng thái tài khoản
                self.account_status.set_user_data(self.supabase.current_user)
                
                # Hiển thị widget tài khoản
                self.account_status.setVisible(True)
                self.form_container.setVisible(False)
            else:
                # Chưa đăng nhập, hiển thị form đăng nhập
                self.form_container.setVisible(True)
                self.account_status.setVisible(False)
        except Exception as e:
            print(f"Lỗi khi cập nhật hiển thị trạng thái: {str(e)}")

    def check_activation_status(self):
        """Kiểm tra trạng thái kích hoạt và cập nhật giao diện"""
        try:
            # Kiểm tra token Supabase
            if self.supabase.current_user:
                # Đã đăng nhập Supabase, sử dụng thông tin từ Supabase
                status = self.supabase.current_user.get('status', '')
                
                if status in ["trial", "premium"]:
                    is_active = True
                    message = f"Tài khoản {status}"
                    expiry = self.supabase.current_user.get('subscription_end_date', '')
                    subscription_type = status
                    remaining_days = self.supabase.get_subscription_days_left()
                else:
                    is_active = False
                    message = "Tài khoản đã hết hạn"
                    expiry = self.supabase.current_user.get('subscription_end_date', '')
                    subscription_type = status
                    remaining_days = 0
            else:
                # Sử dụng module cũ để kiểm tra kích hoạt
                is_active = is_activated()
                message = "Đã kích hoạt" if is_active else "Chưa kích hoạt"
                expiry = "2025-12-31" if is_active else None
                subscription_type = "Standard" if is_active else None
                remaining_days = 365 if is_active else 0
            
            # Tạo đối tượng trạng thái kích hoạt
            self.activation_status = {
                'success': True,
                'activated': is_active,
                'device_id': self.device_id,
                'message': message,
                'expiry': expiry,
                'subscription_type': subscription_type,
                'remaining_days': remaining_days
            }
            
            # Cập nhật giao diện
            self.update_status_display()
            
            # Emit signal để thông báo cho các thành phần khác
            self.activation_changed.emit(is_active)
            self.signal_activation_status.emit(self.activation_status)
        except Exception as e:
            print(f"Lỗi khi kiểm tra trạng thái kích hoạt: {str(e)}")
            self.activation_status = self._create_default_activation_status()
            self.update_status_display()

    def show_upgrade_dialog(self):
        """Hiển thị dialog nâng cấp tài khoản"""
        # Kiểm tra đã đăng nhập chưa
        if not self.supabase.current_user:
            QMessageBox.warning(self, "Lỗi", "Vui lòng đăng nhập trước khi nâng cấp tài khoản.")
            self.show_login_form()
            return
            
        # Kiểm tra kết nối internet
        if not self.supabase.check_internet_connection():
            QMessageBox.warning(self, "Lỗi kết nối", "Không có kết nối internet. Vui lòng kiểm tra lại kết nối.")
            return
            
        # Hiển thị dialog nâng cấp
        upgrade_dialog = UpdateAccountDialog(self)
        upgrade_dialog.account_updated.connect(self.on_account_updated)
        upgrade_dialog.exec_()
    
    def on_account_updated(self):
        """Xử lý khi tài khoản được cập nhật"""
        if self.supabase.current_user:
            # Cập nhật thông tin người dùng
            self.account_status.update_status()
            
            # Cập nhật trạng thái kích hoạt
            self.activation_status = {
                'success': True,
                'activated': True,
                'device_id': self.device_id,
                'message': f"Tài khoản premium",
                'expiry': self.supabase.current_user.get('subscription_end_date', ''),
                'subscription_type': "premium",
                'remaining_days': self.supabase.get_subscription_days_left()
            }
            
            # Cập nhật giao diện
            self.update_status_display()
            
            # Emit signal để thông báo cho các thành phần khác
            self.activation_changed.emit(True)
            self.signal_activation_status.emit(self.activation_status)

    def updateAccountInfo(self, user_data):
        """Cập nhật thông tin tài khoản từ bên ngoài"""
        logger.info(f"ActivateTab.updateAccountInfo được gọi với user_data: {user_data.get('email')}")
        # Cập nhật thông tin người dùng trong AccountStatusWidget
        if hasattr(self, 'account_status') and self.account_status:
            self.account_status.set_user_data(user_data)
            logger.info("Đã cập nhật thông tin trong account_status")
        
        # Cập nhật trạng thái Supabase
        if hasattr(self, 'supabase'):
            self.supabase.current_user = user_data
            logger.info("Đã cập nhật current_user trong supabase")
        
        # Cập nhật trạng thái kích hoạt
        status = user_data.get('status', '')
        if status in ["trial", "premium"]:
            # Cập nhật trạng thái kích hoạt
            self.activation_status = {
                'success': True,
                'activated': True,
                'device_id': self.device_id,
                'message': f"Tài khoản {status}",
                'expiry': user_data.get('subscription_end_date', ''),
                'subscription_type': status,
                'remaining_days': self.supabase.get_subscription_days_left() if hasattr(self.supabase, 'get_subscription_days_left') else 0
            }
            activated = True
        else:
            # Tài khoản đã hết hạn hoặc chưa kích hoạt
            self.activation_status = {
                'success': True,
                'activated': False,
                'device_id': self.device_id,
                'message': "Tài khoản đã hết hạn" if status == "expired" else "Tài khoản chưa kích hoạt",
                'expiry': user_data.get('subscription_end_date', ''),
                'subscription_type': status,
                'remaining_days': 0
            }
            activated = False
        
        # Cập nhật giao diện
        self.update_status_display()
        
        # Emit signal để thông báo cho các thành phần khác
        self.activation_changed.emit(activated)
        self.signal_activation_status.emit(self.activation_status)
        
        # Hiển thị giao diện đã đăng nhập
        self.showLoggedInUI(user_data)
        
        logger.info(f"Đã cập nhật thông tin tài khoản: {status}, activated={activated}")
        return activated
    
    def showLoggedInUI(self, user_data):
        """Hiển thị giao diện sau khi đăng nhập"""
        logger.info(f"ActivateTab.showLoggedInUI được gọi với user_data: {user_data.get('email')}")
        
        # Ẩn form đăng nhập nếu đang mở
        self.hideLoginForm()
        
        # Cập nhật thông tin tài khoản
        self.account_status.set_user_data(user_data)
        self.account_status.setVisible(True)
        
        logger.info("Đã hiển thị giao diện đăng nhập thành công")

    def on_account_expired(self):
        """Xử lý khi tài khoản hết hạn"""
        # Cập nhật trạng thái kích hoạt
        self.activation_status = {
            'success': True,
            'activated': False,
            'device_id': self.device_id,
            'message': "Tài khoản đã hết hạn",
            'expiry': self.supabase.current_user.get('subscription_end_date', ''),
            'subscription_type': "expired",
            'remaining_days': 0
        }
        
        # Cập nhật giao diện
        self.update_status_display()
        
        # Emit signal để thông báo cho các thành phần khác
        self.activation_changed.emit(False)
        self.signal_activation_status.emit(self.activation_status)
        
        # Hiển thị thông báo
        QMessageBox.warning(self, "Tài khoản hết hạn", 
                          "Tài khoản của bạn đã hết hạn. Vui lòng nâng cấp để tiếp tục sử dụng.")

    def check_device_status(self):
        """Kiểm tra trạng thái thiết bị và tài khoản"""
        status = self.supabase.get_account_status() if self.supabase else None
        
        if not status:
            self.set_status_inactive()
            return False
            
        if status in ["trial", "premium"]:
            self.set_status_active(status)
            return True
        else:
            self.set_status_inactive()
            return False

    def show_status_message(self, message):
        """Hiển thị thông báo trên thanh trạng thái"""
        # Kiểm tra loại thông báo để xác định màu sắc
        if message == "Email đã tồn tại!":
            # Sử dụng HTML để hiển thị màu đỏ không in đậm
            html_message = f"<span style='color: #f44336;'>{message}</span>"
            self.window().show_status_message(html_message, 5000)
        else:
            # Thông báo thông thường
            self.window().show_status_message(message, 5000)

    def on_logout_clicked(self):
        """Xử lý khi người dùng nhấn nút đăng xuất"""
        logger.info("Người dùng đã yêu cầu đăng xuất")
        
        try:
            # Gọi API đăng xuất
            if self.supabase:
                result = self.supabase.logout()
                if not result:
                    logger.error("Không thể đăng xuất từ API")
            
            # Xóa thông tin người dùng
            if hasattr(self, 'account_status'):
                self.account_status.clear_user_data()
                self.account_status.setVisible(False)
            
            # Cập nhật trạng thái kích hoạt
            self.activation_status = self._create_default_activation_status()
            
            # Hiển thị lại form đăng nhập (với form đã được reset)
            self.show_login_form()
            
            # Emit signal để thông báo cho các thành phần khác
            self.activation_changed.emit(False)
            self.signal_activation_status.emit(self.activation_status)
            
            logger.info("Đăng xuất thành công")
            
        except Exception as e:
            logger.error(f"Lỗi khi đăng xuất: {str(e)}")
            QMessageBox.warning(self, "Lỗi đăng xuất", 
                              f"Không thể đăng xuất: {str(e)}")