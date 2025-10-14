import sys
import os
import json
import random
import traceback
import time
from PyQt5.QtWidgets import (QApplication, QMainWindow, QTabWidget, QWidget, QVBoxLayout, 
                            QStatusBar, QLabel, QMessageBox, QDialog, QPushButton, QHBoxLayout)
from PyQt5.QtCore import Qt, QTimer, QThread
from project_tab import ProjectTab
from config_tab import ConfigTab
from log_tab import LogTab
from chat_tab import ChatTab
from activate_tab import ActivateTab
from logger import get_logger
from __init__ import get_device_id, is_activated, activate_device
from worker_manager import worker_manager
from internet import check_internet_connection, show_internet_error_dialog
from form_init import FormContainer, FormState
import requests
from PyQt5.QtGui import QFont
import app_style
from form_base import BaseForm

def check_internet_connection():
    """Kiểm tra kết nối internet bằng cách ping Google"""
    try:
        # Thử kết nối đến Google với timeout ngắn
        requests.get("https://www.google.com", timeout=3)
        return True
    except (requests.ConnectionError, requests.Timeout):
        return False

class SimpleApp(QMainWindow):
    def __init__(self):
        super().__init__()
        # Khởi tạo logger
        self.logger = get_logger()
        self.logger.info("Khởi động ứng dụng autoVideo v1.0 by aiautotool")
        
        # Thiết lập giao diện ứng dụng
        self.setWindowTitle("autoVideo v1.0 by aiautotool")
        self.setGeometry(100, 100, 800, 600)
        
        # Thiết lập config file path
        self.config_file = os.path.join(os.path.expanduser('~'), '.autovideo_config.json')
        
        # Kiểm tra nếu là lần đầu sử dụng
        self.first_run = False
        if not os.path.exists(self.config_file):
            self.first_run = True
            self.logger.info("Đây là lần đầu sử dụng ứng dụng")
        
        # Tạo central widget và layout chính
        self.central_widget = QWidget()
        self.setCentralWidget(self.central_widget)
        self.main_layout = QVBoxLayout(self.central_widget)
        
        # Tạo TabWidget
        self.tabs = QTabWidget()
        self.main_layout.addWidget(self.tabs)
        
        # Tạo thanh trạng thái
        self.status_bar = QStatusBar()
        self.setStatusBar(self.status_bar)
        
        # Tải cấu hình trước khi tạo các tab
        self.config = self.load_config()
        
        # Lấy device_id từ module mới nếu chưa có trong config
        if 'device_id' not in self.config:
            try:
                device_id = get_device_id()
                self.config['device_id'] = device_id
                self.logger.info(f"Đã tạo device_id: {device_id}")
                self.save_config()
            except Exception as e:
                self.logger.error(f"Lỗi khi tạo device_id: {str(e)}")
        
        # Tạo các tab và truyền config vào
        self.config_tab = ConfigTab(config=self.config)
        self.project_tab = ProjectTab(config=self.config)
        self.log_tab = LogTab()
        self.chat_tab = ChatTab(config=self.config)
        self.chat_tab.config_updated.connect(self.on_config_updated)
        
        # Tạo tab kích hoạt
        self.activate_tab = ActivateTab(parent=self)
        self.activate_tab.activation_changed.connect(self.on_activation_changed)

        # Thêm các tab vào widget
        self.tabs.addTab(self.project_tab, "Tạo dự án")
        self.tabs.addTab(self.chat_tab, "Chat")
        self.tabs.addTab(self.config_tab, "Cấu hình")
        self.tabs.addTab(self.log_tab, "Nhật ký")
        self.tabs.addTab(self.activate_tab, "Kích hoạt")

        # Liên kết các tín hiệu
        self.project_tab.status_message.connect(self.show_status_message)
        self.config_tab.status_message.connect(self.show_status_message)
        self.config_tab.config_updated.connect(self.on_config_updated)
        self.config_tab.api_key_updated.connect(self.project_tab.set_api_key)
        self.config_tab.system_message_updated.connect(self.project_tab.set_system_message)
        
        # Hiển thị cửa sổ
        self.show()
        self.logger.info("Đã khởi tạo UI ứng dụng thành công")
        
        # Kiểm tra internet sau khi đã khởi tạo UI
        QTimer.singleShot(2000, self.check_internet_and_initialize)
        
        # Kiểm tra kích hoạt khi khởi động
        QTimer.singleShot(5000, self.check_activation)
        
        self.current_tab = "config"
        
        # File cấu hình
        config_dir = os.path.expanduser('~')
        self.config_file = os.path.join(os.path.expanduser('~'), '.autovideo_config.json')
        self.update_in_progress = False
        
    def check_internet_and_initialize(self):
        """Kiểm tra kết nối internet một lần và khởi tạo các dịch vụ nếu có kết nối"""
        # Kiểm tra kết nối internet
        internet_connected = check_internet_connection()
        if not internet_connected:
            self.logger.warning("Không có kết nối internet")
            # Khóa tất cả các tab
            self.lock_all_tabs()
            # Hiển thị dialog cảnh báo
            self.show_internet_error_dialog()
        else:
            # Nếu có kết nối internet, khởi tạo
            self.on_initialization_completed(True, "Khởi tạo thành công")
            
    def lock_all_tabs(self):
        """Khóa tất cả các tab khi không có kết nối internet"""
        for i in range(self.tabs.count()):
            self.tabs.setTabEnabled(i, False)
        self.logger.info("Đã khóa tất cả các tab do không có kết nối internet")
        
    def unlock_all_tabs(self):
        """Mở khóa tất cả các tab khi có kết nối internet"""
        for i in range(self.tabs.count()):
            self.tabs.setTabEnabled(i, True)
        self.logger.info("Đã mở khóa tất cả các tab")
        
    def show_internet_error_dialog(self):
        """Hiển thị dialog lỗi kết nối internet theo định dạng đồng nhất với form"""
        # Tạo một instance của BaseForm tạm thời để sử dụng phương thức create_error_dialog
        base_form = BaseForm(self)
        
        # Tạo dialog lỗi kết nối internet với nút OK
        dialog = base_form.create_error_dialog(
            self,
            "Không có kết nối internet",
            "Tool cần kết nối internet để hoạt động.\nVui lòng kiểm tra và thử lại!",
            "OK"
        )
        
        result = dialog.exec_()
        
        # Kiểm tra lại internet sau khi đóng dialog
        internet_connected = self.check_internet_connection()
        if internet_connected:
            # Có kết nối, mở khóa các tab và tiếp tục
            self.unlock_all_tabs()
            # Khởi tạo
            self.on_initialization_completed(True, "Khởi tạo thành công")
        else:
            # Vẫn không có kết nối, thoát ứng dụng
            self.logger.info("Không có kết nối internet, thoát ứng dụng")
            QApplication.quit()
    
    def switch_to_activation_tab(self):
        """Chuyển đến tab kích hoạt và vô hiệu hóa các tab khác khi chưa kích hoạt"""
        self.tabs.setCurrentWidget(self.activate_tab)
        
        # Vô hiệu hóa các tab khác
        for i in range(self.tabs.count()):
            if self.tabs.widget(i) != self.activate_tab:
                self.tabs.setTabEnabled(i, False)
                
        self.logger.info("Đã chuyển đến tab kích hoạt và vô hiệu hóa các tab khác")
    
    def initialize_sheet_in_background(self):
        """Khởi tạo cấu trúc dữ liệu trong một luồng riêng biệt"""
        self.logger.info("Bắt đầu khởi tạo kết nối trong background")
        self.show_status_message("Đang đồng bộ dữ liệu trong nền...", 10000)
        
        # Khởi tạo trong background
        self.on_initialization_completed(True, "Khởi tạo thành công")
    
    def on_initialization_completed(self, success, message):
        """Xử lý khi quá trình khởi tạo hoàn tất"""
        if success:
            self.logger.info(f"Khởi tạo thành công: {message}")
            self.unlock_all_tabs()
            # Kiểm tra kích hoạt sau khi khởi tạo
            self.check_activation()
        else:
            self.logger.warning(f"Lỗi khởi tạo: {message}")
            self.show_status_message(f"Lỗi kết nối: {message}", 10000)
            
            # Tạo một instance của BaseForm tạm thời để sử dụng phương thức create_error_dialog
            base_form = BaseForm(self)
            
            # Tạo dialog lỗi kết nối internet với nút OK
            dialog = base_form.create_error_dialog(
                self,
                "Lỗi kết nối",
                f"Không thể kết nối đến máy chủ.\nỨng dụng sẽ tiếp tục chạy ở chế độ offline.",
                "OK"
            )
            
            dialog.exec_()
            
            # Vẫn mở khóa các tab
            self.unlock_all_tabs()
    
    def show_status_message(self, message, timeout=3000):
        """Hiển thị thông báo trên thanh trạng thái với thời gian timeout (ms)"""
        # Xóa tất cả các widget hiện có trong status bar
        for i in range(len(self.status_bar.children())):
            child = self.status_bar.children()[i]
            if isinstance(child, QLabel):
                self.status_bar.removeWidget(child)
                child.deleteLater()
        
        # Xóa message hiện tại
        self.status_bar.clearMessage()
        
        # Phát hiện thông báo lỗi và đổi màu
        error_keywords = ["lỗi", "không hợp lệ", "thất bại", "không tìm thấy", "đã tồn tại"]
        is_error = any(keyword in message.lower() for keyword in error_keywords)
        
        # Tạo một message label căn phải
        label = QLabel(message)
        label.setAlignment(Qt.AlignRight)
        # Cho phép label hiển thị HTML
        label.setTextFormat(Qt.RichText)
        
        # Thêm padding bên phải và màu sắc phù hợp
        if is_error:
            label.setStyleSheet("padding-right: 10px; color: #e53935;")  # Màu đỏ cho thông báo lỗi
        else:
            label.setStyleSheet("padding-right: 10px;")
        
        # Thêm label vào status bar
        self.status_bar.addPermanentWidget(label)
        
        # Ghi log thông báo - loại bỏ các tag HTML nếu có
        log_message = message
        if "<" in message and ">" in message:
            # Lấy text thô không có HTML tags
            from re import sub
            log_message = sub('<[^<]+?>', '', message)
        
        self.logger.info(f"Status: {log_message}")
        
        # Chỉ tự động ẩn nếu timeout > 0
        if timeout > 0:
            # Tự động ẩn sau timeout
            def remove_label():
                try:
                    self.status_bar.removeWidget(label)
                    label.deleteLater()
                except:
                    pass
            
            # Sử dụng QTimer để xóa label sau khoảng thời gian timeout
            QTimer.singleShot(timeout, remove_label)
    
    def on_config_updated(self, config):
        """Được gọi khi cấu hình được cập nhật từ tab config hoặc tab chat"""
        # Cập nhật config hiện tại
        self.config.update(config)
        
        # Log thông tin cập nhật
        config_keys = ", ".join(config.keys())
        self.logger.info(f"Đã cập nhật cấu hình: {config_keys}")
        
        # Cập nhật các tab với config mới
        # Đầu tiên cập nhật tab gửi cấu hình
        sender = self.sender()
        if sender != self.project_tab:
            self.project_tab.update_config(self.config)
        if sender != self.chat_tab:
            self.chat_tab.update_config(self.config)
        if sender != self.config_tab and hasattr(self.config_tab, 'update_config'):
            self.config_tab.update_config(self.config)
        
        # Lưu cấu hình
        self.save_config()
    
    def check_activation(self):
        """Kiểm tra trạng thái kích hoạt"""
        try:
            # Kiểm tra flag bypass activation
            if self.config.get('bypass_activation', False):
                self.logger.info("BYPASS MODE: Bỏ qua kiểm tra kích hoạt - App luôn hoạt động")
                # Mở khóa tất cả tab ngay lập tức
                self.unlock_all_tabs()
                return

            # Sử dụng module mới để kiểm tra kích hoạt (logic gốc)
            is_active = is_activated()

            if is_active:
                self.logger.info("Thiết bị đã được kích hoạt")
                # Mở khóa tất cả tab
                self.unlock_all_tabs()
            else:
                self.logger.warning("Thiết bị chưa được kích hoạt")
                # Chuyển đến tab kích hoạt
                self.switch_to_activation_tab()
                
        except Exception as e:
            # Xử lý lỗi
            error_msg = f"Lỗi khi kiểm tra trạng thái kích hoạt: {str(e)}"
            self.logger.error(error_msg)
            self.logger.error(traceback.format_exc())
            self.show_status_message(error_msg, 5000)
            
            # Tạo một instance của BaseForm tạm thời để sử dụng phương thức create_error_dialog
            base_form = BaseForm(self)
            
            # Tạo dialog lỗi với nút OK
            dialog = base_form.create_error_dialog(
                self,
                "Lỗi kiểm tra kích hoạt",
                "Không thể kiểm tra trạng thái kích hoạt.\nỨng dụng sẽ tiếp tục chạy nhưng có thể gặp hạn chế.",
                "OK"
            )
            
            dialog.exec_()
    
    def show_registration_dialog(self):
        """Hiển thị dialog đăng ký dùng thử"""
        # Khóa tất cả các tab
        self.lock_all_tabs()
        
        # Tạo và hiển thị dialog
        dialog = QDialog(self)
        dialog.setWindowTitle("Đăng ký tài khoản")
        dialog.setMinimumWidth(450)
        dialog.setMinimumHeight(500)
        
        # Tạo layout
        layout = QVBoxLayout(dialog)
        
        # Tạo FormContainer
        form_container = FormContainer(dialog, self.config)
        form_container.form_switched.connect(lambda state: print(f"Form switched to {state}"))
        
        # Kết nối signal đăng ký hoàn tất
        if hasattr(form_container, 'register_widget'):
            form_container.register_widget.registration_completed.connect(self.on_registration_completed)
        
        # Chuyển đến form đăng ký
        form_container.switch_form(FormState.REGISTER)
        
        # Thêm form container vào layout
        layout.addWidget(form_container)
        
        # Hiển thị dialog
        dialog.exec_()
    
    def on_registration_completed(self, user_data):
        """Xử lý khi đăng ký thành công"""
        try:
            # Cập nhật thông tin người dùng
            self.activate_tab.update_user_info(
                user_data['name'],
                user_data['email'],
                user_data['phone']
            )
            
            # Lấy số ngày dùng thử từ Supabase thay vì từ user_data
            trial_days = int(self.activate_tab.supabase.get_config("trial_days", "3"))
            
            # Tạo tài khoản dùng thử
            self.activate_tab.create_trial_subscription(trial_days)
            
            # Mở khóa các tab
            self.unlock_all_tabs()
            
            # Hiển thị thông báo thành công
            self.show_status_message("Đăng ký dùng thử thành công", 3000)
            
            # Cập nhật trạng thái first_run
            self.first_run = False
            self.config['first_run'] = False
            self.save_config()
            
        except Exception as e:
            self.logger.error(f"Lỗi khi xử lý đăng ký: {str(e)}")
            
            # Tạo một instance của BaseForm tạm thời để sử dụng phương thức create_error_dialog
            base_form = BaseForm(self)
            
            # Tạo dialog lỗi với nút OK
            dialog = base_form.create_error_dialog(
                self,
                "Lỗi đăng ký",
                "Không thể hoàn tất đăng ký.\nVui lòng thử lại.",
                "OK"
            )
            
            dialog.exec_()
    
    def _apply_activation_status(self):
        """Áp dụng trạng thái kích hoạt sau khi app đã hiển thị"""
        # Kiểm tra xem activate_tab có thuộc tính activation_status không
        if not hasattr(self.activate_tab, 'activation_status'):
            self.logger.warning("activate_tab chưa có thuộc tính activation_status, bỏ qua việc áp dụng trạng thái kích hoạt")
            # Đảm bảo tất cả các tab đều được kích hoạt
            for i in range(self.tabs.count()):
                self.tabs.setTabEnabled(i, True)
            return
            
        # Nếu đã kích hoạt, giữ ở tab hiện tại hoặc chuyển đến tab đầu tiên
        if self.activate_tab.activation_status.get('activated', False):
            self.logger.info("Thiết bị đã kích hoạt, cho phép sử dụng tất cả tab")
            # Đảm bảo tất cả các tab đều được kích hoạt
            for i in range(self.tabs.count()):
                self.tabs.setTabEnabled(i, True)
            return
            
        # Nếu chưa kích hoạt hoặc là thiết bị mới
        if (not self.activate_tab.activation_status['activated'] and 
            self.activate_tab.activation_status.get('require_registration', False)):
            # Là thiết bị mới, cần đăng ký
            self.logger.info("Thiết bị mới chưa đăng ký, chuyển đến tab kích hoạt")
            self.switch_to_activation_tab()
        elif not self.activate_tab.activation_status['activated']:
            # Phiên bản dùng thử
            trial = self.activate_tab.activation_status.get('trial', {})
            
            if trial.get('is_expired', False):
                # Đã hết hạn dùng thử, chuyển đến tab kích hoạt
                self.logger.info("Phiên bản dùng thử đã hết hạn, chuyển đến tab kích hoạt")
                self.switch_to_activation_tab()
            else:
                # Đang trong thời gian dùng thử - Hiển thị thông báo và cho phép sử dụng tất cả các tab
                remaining_days = trial.get('days_left', 0)
                # Ghi log nhưng không hiển thị thông báo trên status bar
                self.logger.info(f"Phiên bản dùng thử - Còn {remaining_days} ngày")
                # Đảm bảo tất cả các tab đều được kích hoạt
                for i in range(self.tabs.count()):
                    self.tabs.setTabEnabled(i, True)
    
    def on_activation_changed(self, activated):
        """Xử lý khi trạng thái kích hoạt thay đổi"""
        if activated:
            # Kích hoạt thành công, mở lại tất cả các tab
            for i in range(self.tabs.count()):
                self.tabs.setTabEnabled(i, True)
            
            # Lưu trạng thái kích hoạt vào cấu hình
            self.config['activated'] = True
            self.save_config()
            
            # Không tự động chuyển tab, để người dùng tự chọn
            
    def load_config(self):
        """Tải cấu hình và trả về dictionary"""
        config = {
            'api_key': "",
            'claude_api_key': "",
            'openai_api_key': "",
            'system_message': "",
            'system_message_parts': ["", "", ""],
            'role': "user",
            'model': "claude-3-7-sonnet-20250219",
            'max_tokens': 8192,
            'temperature': 1.0,
            'srt_file_path': "",
            'video_directory': "",
            'capcut_template_directory': os.path.expanduser("~"),
            'capcut_project_directory': os.path.expanduser("~"),
            'api_provider': "claude",  # Mặc định là Claude
            'activated': False,  # Thêm trạng thái kích hoạt
            'trial_days': 3,  # Thêm trường trial_days - mặc định 3 ngày
            'first_run': True,  # Thêm trường first_run
            'device_id': "",  # Thêm trường device_id
            'bypass_activation': True  # Flag để tạm thời vô hiệu hóa tính năng kích hoạt
        }
        
        if os.path.exists(self.config_file):
            try:
                with open(self.config_file, 'r', encoding='utf-8') as f:
                    saved_config = json.load(f)
                    # Cập nhật config với giá trị đã lưu
                    config.update(saved_config)
                    
                    # Xử lý tương thích với phiên bản cũ 
                    # (nếu chỉ có api_key nhưng không có claude_api_key/openai_api_key)
                    if 'api_key' in saved_config and saved_config['api_key']:
                        if 'api_provider' in saved_config:
                            provider = saved_config['api_provider']
                            if provider == 'claude' and not config.get('claude_api_key'):
                                config['claude_api_key'] = saved_config['api_key']
                            elif provider == 'openai' and not config.get('openai_api_key'):
                                config['openai_api_key'] = saved_config['api_key']
                    
                    self.logger.info(f"Đã tải cấu hình từ: {self.config_file}")
            except Exception as e:
                self.logger.error(f"Lỗi khi tải cấu hình: {str(e)}")
        else:
            self.logger.info(f"Không tìm thấy file cấu hình, sử dụng cấu hình mặc định")
        
        return config
    
    def save_config(self):
        """Lưu cấu hình hiện tại ra file"""
        try:
            # Đảm bảo thư mục tồn tại
            os.makedirs(os.path.dirname(self.config_file), exist_ok=True)
            
            # Lưu lại file
            with open(self.config_file, 'w', encoding='utf-8') as f:
                json.dump(self.config, f, ensure_ascii=False, indent=2)
            
            self.logger.info(f"Đã lưu cấu hình vào: {self.config_file}")
                
        except Exception as e:
            self.logger.error(f"Lỗi khi lưu cấu hình: {str(e)}")
    
    def stop_all_timers(self):
        """Dừng tất cả các timer đang chạy"""
        try:
            self.logger.info("Đang dừng tất cả các timer...")
            
            # Dừng các timer trong project_tab
            if hasattr(self.project_tab, 'stop_all_timers'):
                self.project_tab.stop_all_timers()

            # Dừng các timer trong chat_tab
            if hasattr(self.chat_tab, 'stop_all_timers'):
                self.chat_tab.stop_all_timers()
            
            # Dừng các timer trong config_tab
            if hasattr(self.config_tab, 'stop_all_timers'):
                self.config_tab.stop_all_timers()
            
            # Dừng các timer trong log_tab
            if hasattr(self.log_tab, 'stop_all_timers'):
                self.log_tab.stop_all_timers()
            
            # Dừng các timer trong activate_tab
            if hasattr(self.activate_tab, 'stop_all_timers'):
                self.activate_tab.stop_all_timers()
            
            self.logger.info("Đã dừng tất cả các timer")
        except Exception as e:
            self.logger.error(f"Lỗi khi dừng các timer: {str(e)}")
        
    def closeEvent(self, event):
        """Xử lý sự kiện đóng ứng dụng"""
        try:
            self.logger.info("Người dùng đóng ứng dụng")
            
            # Dừng tất cả các timer và hoạt động đang chạy
            self.stop_all_timers()
            
            # Lưu dữ liệu trước khi thoát
            self.save_data_before_exit()
            
            # Chấp nhận sự kiện đóng
            event.accept()
            self.logger.info("Ứng dụng đã đóng")
            
        except Exception as e:
            self.logger.error(f"Lỗi khi đóng ứng dụng: {str(e)}")
            import traceback
            self.logger.error(traceback.format_exc())
            event.accept()

    def save_data_before_exit(self):
        """Lưu dữ liệu trước khi thoát"""
        self.logger.info("Đang lưu dữ liệu...")
        
        try:
            # Kiểm tra nếu đang dùng thử và còn hạn
            if (not self.config.get('activated', False) and 
                hasattr(self, 'activate_tab') and 
                hasattr(self.activate_tab, 'activation_status') and
                isinstance(self.activate_tab.activation_status, dict) and
                not self.activate_tab.activation_status.get('activated', False)):
                
                trial = self.activate_tab.activation_status.get('trial', {})
                if not trial.get('is_expired', False):
                    # Cập nhật lần cuối sử dụng
                    self.logger.info("Cập nhật thời gian sử dụng cho phiên bản dùng thử")
                    try:
                        if hasattr(self.activate_tab, 'update_last_usage'):
                            self.activate_tab.update_last_usage()
                    except Exception as e:
                        self.logger.error(f"Lỗi khi cập nhật thời gian sử dụng: {str(e)}")
            
            # Lưu cấu hình
            self.save_config()
            self.logger.info("Đã lưu cấu hình thành công")
            
        except Exception as e:
            self.logger.error(f"Lỗi khi lưu dữ liệu: {str(e)}")
            import traceback
            traceback.print_exc()

    def on_action_button_clicked(self, func_to_execute, func_name=""):
        """Kiểm tra kết nối internet trước khi thực hiện một chức năng quan trọng"""
        # Kiểm tra kết nối internet
        if not check_internet_connection():
            self.logger.warning(f"Không có kết nối internet khi thực hiện chức năng: {func_name}")
            
            # Tạo một instance của BaseForm tạm thời để sử dụng phương thức create_error_dialog
            base_form = BaseForm(self)
            
            # Tạo dialog lỗi kết nối internet với nút OK
            dialog = base_form.create_error_dialog(
                self,
                "Không có kết nối internet",
                "Tool cần kết nối internet để hoạt động.\nVui lòng kiểm tra và thử lại!",
                "OK"
            )
            
            dialog.exec_()
            
            # Kiểm tra lại kết nối sau khi đóng dialog
            QThread.sleep(1)  # Đợi 1 giây
            if check_internet_connection():
                # Nếu đã kết nối lại internet, thực hiện chức năng
                func_to_execute()
        else:
            # Có kết nối internet, thực hiện chức năng bình thường
            func_to_execute()

    def check_internet_connection(self):
        """Kiểm tra kết nối internet"""
        try:
            # Thử kết nối đến Google với timeout ngắn
            requests.get("https://www.google.com", timeout=3)
            return True
        except (requests.ConnectionError, requests.Timeout):
            return False

def initialize_activation_system():
    """
    Khởi tạo hệ thống kích hoạt và thông tin người dùng,
    trả về file config mặc định nếu chưa có
    """
    try:
        # Kiểm tra và tạo device_id
        device_id = get_device_id()
        
        # Đảm bảo các thư mục cần thiết tồn tại
        config_dir = os.path.expanduser('~')
        os.makedirs(config_dir, exist_ok=True)
        
        config_file = os.path.join(config_dir, '.autovideo_config.json')
        
        # Tạo config mặc định nếu chưa có
        if not os.path.exists(config_file):
            default_config = {
                'device_id': device_id,
                'api_key': '',
                'theme': 'dark',
                'language': 'vi',
                'first_run': True
            }
            
            with open(config_file, 'w', encoding='utf-8') as f:
                json.dump(default_config, f, indent=4)
                
        return config_file
    except Exception as e:
        print(f"Lỗi khởi tạo hệ thống kích hoạt: {str(e)}")
        traceback.print_exc()
        return None

if __name__ == "__main__":
    app = QApplication(sys.argv)
    
    # Thiết lập font mặc định cho toàn bộ ứng dụng từ app_style
    app.setFont(app_style.get_default_font())
    
    # Áp dụng stylesheet chung cho toàn bộ ứng dụng
    app.setStyleSheet(app_style.get_app_stylesheet())
    
    window = SimpleApp()
    sys.exit(app.exec_())