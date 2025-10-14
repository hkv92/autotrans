import os
import re
import json
import shutil
import datetime
import subprocess
import uuid
import random
import requests
import sseclient
from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                          QFileDialog, QPushButton, QGroupBox, QCheckBox,
                          QLineEdit, QMessageBox, QApplication, QDialog)
from PyQt5.QtCore import Qt, pyqtSignal
from internet import check_internet_connection, show_internet_error_dialog

# Import logger
from logger import get_logger
from log_tab import LogTab

class ProjectTab(QWidget):
    # Tín hiệu để hiển thị thông báo trạng thái
    status_message = pyqtSignal(str, int)
    
    def __init__(self, config=None):
        super().__init__()
        # Khởi tạo logger
        self.logger = get_logger()
        self.logger.info("Khởi tạo ProjectTab")
        
        # Cấu hình API 
        self.api_key = ""
        self.model = "claude-3-7-sonnet-20250219"
        self.system_message = ""
        self.max_tokens = 8192
        self.temperature = 1.0
        self.role = "user"  # Thêm thuộc tính role và đặt giá trị mặc định là "user"
        self.api_provider = "claude"  # Mặc định là Claude
        
        # Đường dẫn file và thư mục
        self.srt_file_path = ""
        self.video_directory = ""
        self.capcut_template_directory = os.path.expanduser("~")
        self.capcut_project_directory = os.path.expanduser("~")
        
        # Cài đặt
        self.recursive_mode = True
        self.group_by_name = True  # Luôn bật chức năng nhóm
        self.show_id = True        # Luôn hiển thị ID
        
        # Dữ liệu tạm
        self.srt_content = ""
        self.converted_srt = ""
        self.video_list_content = ""
        self.claude_response = ""
        self.selected_file_paths = []
        self.is_processing = False
        
        # Thêm biến mới để lưu trữ danh sách file đã quét
        self.all_scanned_files = []
        # Thêm biến để lưu trữ ánh xạ ID -> tên hiển thị
        self.id_to_display_name = {}
        # Thêm biến để lưu trữ lịch sử video đã sử dụng
        self.used_videos = {}
        # Đường dẫn file cache để lưu lịch sử
        self.cache_file = os.path.join(os.path.expanduser('~'), '.autovideo_used_videos.json')
        # Tải lịch sử sử dụng
        self.load_used_videos()
        
        # Nếu có config, cập nhật các giá trị
        if config:
            self.api_key = config.get('api_key', '')
            self.model = config.get('model', self.model)
            self.system_message = config.get('system_message', '')
            self.max_tokens = config.get('max_tokens', self.max_tokens)
            self.temperature = config.get('temperature', self.temperature)
            self.role = config.get('role', self.role)  # Cập nhật role từ config
            self.api_provider = config.get('api_provider', self.api_provider)  # Cập nhật provider từ config
            self.srt_file_path = config.get('srt_file_path', '')
            self.video_directory = config.get('video_directory', '')
            self.capcut_template_directory = config.get('capcut_template_directory', os.path.expanduser("~"))
            self.capcut_project_directory = config.get('capcut_project_directory', os.path.expanduser("~"))
            
            self.logger.debug(f"Đã tải cấu hình: model={self.model}, role={self.role}, api_provider={self.api_provider}, max_tokens={self.max_tokens}, temperature={self.temperature}")
        
        self.initUI()
        
        # Khởi tạo trạng thái UI dựa trên cấu hình
        if self.srt_file_path and os.path.exists(self.srt_file_path):
            self.srt_path_label.setText(self.srt_file_path)
            self.logger.info(f"Đã tải SRT file: {self.srt_file_path}")
        
        if self.video_directory and os.path.exists(self.video_directory):
            self.dir_label.setText(self.video_directory)
            self.logger.info(f"Đã tải thư mục video: {self.video_directory}")
            
            self.load_settings()
    
    def initUI(self):
        layout = QVBoxLayout(self)
        
        # Phần nhập SRT
        srt_group = QGroupBox("Bước 1: Nhập SRT")
        srt_layout = QHBoxLayout(srt_group)
        
        self.import_srt_button = QPushButton("Nhập SRT")
        self.import_srt_button.setFixedWidth(160)  # Đặt chiều rộng 160 cho nút
        self.import_srt_button.clicked.connect(self.import_srt)
        
        self.srt_path_label = QLabel("Chưa chọn file SRT")
        
        srt_layout.addWidget(self.import_srt_button)
        srt_layout.addWidget(self.srt_path_label, 1)  # 1 là stretch factor
        
        layout.addWidget(srt_group)
        
        # Phần chọn thư mục video
        video_group = QGroupBox("Bước 2: Chọn thư mục video")
        video_layout = QVBoxLayout(video_group)
        
        # Dòng chọn thư mục - Đặt checkbox trên cùng một hàng với nút chọn thư mục
        dir_layout = QHBoxLayout()
        dir_button = QPushButton('Chọn Thư Mục')
        dir_button.setFixedWidth(160)  # Đặt chiều rộng 160 cho nút
        dir_button.clicked.connect(self.choose_directory)
        
        self.dir_label = QLabel('Chưa chọn thư mục')
        
        # Checkbox "Chỉ thư mục con" trên cùng hàng
        self.recursive_checkbox = QCheckBox('Chỉ thư mục con')
        self.recursive_checkbox.setChecked(self.recursive_mode)
        self.recursive_checkbox.stateChanged.connect(self.on_recursive_changed)
        
        # Thêm các thành phần vào layout
        dir_layout.addWidget(dir_button)
        dir_layout.addWidget(self.dir_label, 1)  # Stretch factor 1 để mở rộng
        dir_layout.addWidget(self.recursive_checkbox)  # Thêm checkbox vào cùng hàng
        
        video_layout.addLayout(dir_layout)
        
        layout.addWidget(video_group)
        
        # Phần cài đặt dự án
        capcut_group = QGroupBox("Bước 3: Cài đặt dự án")
        capcut_layout = QVBoxLayout(capcut_group)
        
        # Đường dẫn thư mục mẫu dự án CapCut
        template_dir_layout = QHBoxLayout()
        template_dir_label = QLabel("Thư mục mẫu:")
        template_dir_label.setFixedWidth(120)  # Giữ chiều rộng cố định cho label
        self.template_dir_input = QLineEdit(self.capcut_template_directory)
        self.template_dir_input.textChanged.connect(self.update_template_directory)
        template_dir_browse = QPushButton("Chọn Thư Mục")  # Đổi tên nút
        template_dir_browse.setFixedWidth(160)  # Đặt chiều rộng 160 cho nút
        template_dir_browse.clicked.connect(self.browse_template_directory)
        
        template_dir_layout.addWidget(template_dir_label)
        template_dir_layout.addWidget(self.template_dir_input, 1)
        template_dir_layout.addWidget(template_dir_browse)
        capcut_layout.addLayout(template_dir_layout)
        
        # Đường dẫn thư mục dự án
        project_dir_layout = QHBoxLayout()
        project_dir_label = QLabel("Thư mục dự án:")
        project_dir_label.setFixedWidth(120)  # Giữ chiều rộng cố định cho label
        self.project_dir_input = QLineEdit(self.capcut_project_directory)
        self.project_dir_input.textChanged.connect(self.update_project_directory)
        project_dir_browse = QPushButton("Chọn Thư Mục")  # Đổi tên nút
        project_dir_browse.setFixedWidth(160)  # Đặt chiều rộng 160 cho nút
        project_dir_browse.clicked.connect(self.browse_project_directory)
        
        project_dir_layout.addWidget(project_dir_label)
        project_dir_layout.addWidget(self.project_dir_input, 1)
        project_dir_layout.addWidget(project_dir_browse)
        capcut_layout.addLayout(project_dir_layout)
        
        layout.addWidget(capcut_group)
        
        # Phần nút điều khiển
        button_layout = QHBoxLayout()
        
        # Nút dừng
        self.stop_button = QPushButton("Dừng")
        self.stop_button.clicked.connect(self.stop_process)
        self.stop_button.setEnabled(False)  # Ban đầu disable
        
        # Nút tạo dự án
        self.create_project_button = QPushButton("Tạo dự án")  # Đổi tên
        self.create_project_button.clicked.connect(self.on_create_button_clicked)
        
        button_layout.addWidget(self.stop_button)
        button_layout.addWidget(self.create_project_button)
        
        layout.addLayout(button_layout)
        layout.addStretch()  # Thêm stretch để các thành phần dồn lên trên
    
    def update_template_directory(self):
        """Cập nhật đường dẫn thư mục mẫu dự án CapCut"""
        self.capcut_template_directory = self.template_dir_input.text()
        self.logger.debug(f"Cập nhật thư mục mẫu: {self.capcut_template_directory}")
        
        # Phát tín hiệu cập nhật cấu hình
        config = {
            'capcut_template_directory': self.capcut_template_directory
        }
        # Tìm parent để phát tín hiệu config_updated
        parent = self.parent()
        while parent is not None:
            if hasattr(parent, 'on_config_updated'):
                parent.on_config_updated(config)
                break
            parent = parent.parent()
    
    def update_project_directory(self):
        """Cập nhật đường dẫn thư mục dự án CapCut"""
        self.capcut_project_directory = self.project_dir_input.text()
        self.logger.debug(f"Cập nhật thư mục dự án: {self.capcut_project_directory}")
        
        # Phát tín hiệu cập nhật cấu hình
        config = {
            'capcut_project_directory': self.capcut_project_directory
        }
        # Tìm parent để phát tín hiệu config_updated
        parent = self.parent()
        while parent is not None:
            if hasattr(parent, 'on_config_updated'):
                parent.on_config_updated(config)
                break
            parent = parent.parent()
            
    # Các hàm xử lý sự kiện UI
    def on_recursive_changed(self, state):
        """Xử lý khi trạng thái checkbox recursive thay đổi"""
        self.recursive_mode = (state == Qt.Checked)
        self.logger.debug(f"Đã {'bật' if self.recursive_mode else 'tắt'} chế độ chỉ thư mục con")
        # Lưu cài đặt
        self.save_settings()
        
    def save_settings(self):
        """Lưu các cài đặt của tab"""
        settings = {
            'recursive_mode': self.recursive_mode
        }
        
        try:
            config_dir = os.path.join(os.path.expanduser('~'), '.autovideo_logs')
            os.makedirs(config_dir, exist_ok=True)
            
            settings_path = os.path.join(config_dir, 'project_settings.json')
            with open(settings_path, 'w', encoding='utf-8') as f:
                json.dump(settings, f, ensure_ascii=False, indent=2)
            
            self.logger.debug(f"Đã lưu cài đặt dự án vào: {settings_path}")
        except Exception as e:
            self.logger.error(f"Lỗi khi lưu cài đặt dự án: {str(e)}")

    def load_settings(self):
        """Tải các cài đặt của tab"""
        try:
            settings_path = os.path.join(os.path.expanduser('~'), '.autovideo_logs', 'project_settings.json')
            
            if os.path.exists(settings_path):
                with open(settings_path, 'r', encoding='utf-8') as f:
                    settings = json.load(f)
                
                # Cập nhật các cài đặt từ file
                if 'recursive_mode' in settings:
                    self.recursive_mode = settings['recursive_mode']
                    self.recursive_checkbox.setChecked(self.recursive_mode)
                
                self.logger.debug(f"Đã tải cài đặt dự án từ: {settings_path}")
        except Exception as e:
            self.logger.error(f"Lỗi khi tải cài đặt dự án: {str(e)}")
    
    def browse_template_directory(self):
        """Mở hộp thoại chọn thư mục mẫu dự án CapCut"""
        directory = QFileDialog.getExistingDirectory(
            self, "Chọn thư mục mẫu dự án CapCut", self.capcut_template_directory
        )
        if directory:
            self.capcut_template_directory = directory
            self.template_dir_input.setText(directory)
            self.logger.info(f"Đã chọn thư mục mẫu: {directory}")
            
            # Phát tín hiệu cập nhật cấu hình để lưu đường dẫn
            config = {
                'capcut_template_directory': directory
            }
            # Tìm parent để phát tín hiệu config_updated
            parent = self.parent()
            while parent is not None:
                if hasattr(parent, 'on_config_updated'):
                    parent.on_config_updated(config)
                    break
                parent = parent.parent()
    
    def browse_project_directory(self):
        """Mở hộp thoại chọn thư mục dự án CapCut"""
        directory = QFileDialog.getExistingDirectory(
            self, "Chọn thư mục dự án CapCut", self.capcut_project_directory
        )
        if directory:
            self.capcut_project_directory = directory
            self.project_dir_input.setText(directory)
            self.logger.info(f"Đã chọn thư mục dự án: {directory}")
            
            # Phát tín hiệu cập nhật cấu hình để lưu đường dẫn
            config = {
                'capcut_project_directory': directory
            }
            # Tìm parent để phát tín hiệu config_updated
            parent = self.parent()
            while parent is not None:
                if hasattr(parent, 'on_config_updated'):
                    parent.on_config_updated(config)
                    break
                parent = parent.parent()
    
    def import_srt(self):
        """Nhập file SRT"""
        # Xác định thư mục bắt đầu
        start_dir = os.path.dirname(self.srt_file_path) if self.srt_file_path else os.path.expanduser("~")
        
        # Mở hộp thoại chọn file
        file_path, _ = QFileDialog.getOpenFileName(
            self, "Chọn file SRT", start_dir, "SRT Files (*.srt);;All Files (*)"
        )
        
        if not file_path:
            self.logger.debug("Người dùng đã hủy chọn file SRT")
            return  # Người dùng đã hủy
        
        # Lưu đường dẫn file
        self.srt_file_path = file_path
        self.srt_path_label.setText(file_path)
        self.logger.info(f"Đã chọn file SRT: {file_path}")
        
        # Phát tín hiệu cập nhật cấu hình để lưu đường dẫn
        config = {
            'srt_file_path': file_path
        }
        # Tìm parent để phát tín hiệu config_updated
        parent = self.parent()
        while parent is not None:
            if hasattr(parent, 'on_config_updated'):
                parent.on_config_updated(config)
                break
            parent = parent.parent()
        
        # Thông báo
        self.status_message.emit(f"Đã chọn file SRT: {os.path.basename(file_path)}", 3000)
    
    def choose_directory(self):
        """Chọn thư mục video"""
        # Sử dụng thư mục đã lưu làm thư mục ban đầu nếu tồn tại
        start_directory = self.video_directory if self.video_directory and os.path.exists(self.video_directory) else os.path.expanduser('~')
        
        directory = QFileDialog.getExistingDirectory(self, 'Chọn Thư Mục Video', start_directory)
        if directory:
            self.video_directory = directory
            self.dir_label.setText(directory)
            self.logger.info(f"Đã chọn thư mục video: {directory}")
            
            # Phát tín hiệu cập nhật cấu hình để lưu đường dẫn
            config = {
                'video_directory': directory
            }
            # Tìm parent để phát tín hiệu config_updated
            parent = self.parent()
            while parent is not None:
                if hasattr(parent, 'on_config_updated'):
                    parent.on_config_updated(config)
                    break
                parent = parent.parent()
            
            # Thông báo
            self.status_message.emit(f"Đã chọn thư mục video: {os.path.basename(directory)}", 3000)
    
    def load_used_videos(self):
        """Tải danh sách video đã sử dụng từ cache"""
        if os.path.exists(self.cache_file):
            try:
                with open(self.cache_file, 'r', encoding='utf-8') as f:
                    self.used_videos = json.load(f)
                self.logger.debug(f"Đã tải lịch sử video đã sử dụng từ: {self.cache_file}")
            except Exception as e:
                self.logger.error(f"Lỗi khi tải lịch sử video: {str(e)}")
                self.used_videos = {}
        else:
            self.used_videos = {}
    
    def save_used_videos(self):
        """Lưu danh sách video đã sử dụng vào cache"""
        try:
            with open(self.cache_file, 'w', encoding='utf-8') as f:
                json.dump(self.used_videos, f, ensure_ascii=False, indent=2)
            self.logger.debug(f"Đã lưu lịch sử video đã sử dụng vào: {self.cache_file}")
        except Exception as e:
            self.logger.error(f"Lỗi khi lưu lịch sử video: {str(e)}")
    
    def clear_used_videos(self):
        """Xóa danh sách video đã sử dụng"""
        self.used_videos = {}
        if os.path.exists(self.cache_file):
            try:
                os.remove(self.cache_file)
                self.logger.info("Đã xóa lịch sử video đã sử dụng")
                self.status_message.emit("Đã xóa lịch sử video đã sử dụng", 3000)
            except Exception as e:
                self.logger.error(f"Lỗi khi xóa file lịch sử: {str(e)}")
                self.status_message.emit(f"Lỗi khi xóa lịch sử: {str(e)}", 3000)
        else:
            self.status_message.emit("Lịch sử video trống", 3000)
    
    def set_api_key(self, api_key):
        """Nhận API key từ tab cấu hình"""
        self.api_key = api_key
        self.logger.debug("Đã cập nhật API key")
    
    def set_system_message(self, system_message):
        """Nhận system message từ tab cấu hình"""
        self.system_message = system_message
        self.logger.debug("Đã cập nhật system message")
    
    def update_config(self, config):
        """Cập nhật cấu hình từ main window"""
        changes = []
        
        # Cập nhật API key dựa trên provider
        if 'api_provider' in config:
            old_provider = self.api_provider
            self.api_provider = config['api_provider']
            changes.append('api_provider')
            
            # Nếu provider thay đổi, cập nhật API key tương ứng
            if old_provider != self.api_provider and self.api_provider == 'claude' and 'claude_api_key' in config:
                self.api_key = config['claude_api_key']
                changes.append('api_key (claude)')
            elif old_provider != self.api_provider and self.api_provider == 'openai' and 'openai_api_key' in config:
                self.api_key = config['openai_api_key']
                changes.append('api_key (openai)')
        
        # Cập nhật API key trực tiếp nếu có
        if 'api_key' in config:
            self.api_key = config['api_key']
            changes.append('api_key')
        
        # Cập nhật API key riêng cho từng provider
        if 'claude_api_key' in config and self.api_provider == 'claude':
            self.api_key = config['claude_api_key']
            changes.append('claude_api_key')
        
        if 'openai_api_key' in config and self.api_provider == 'openai':
            self.api_key = config['openai_api_key']
            changes.append('openai_api_key')
        
        # Cập nhật system message
        if 'system_message' in config:
            self.system_message = config['system_message']
            changes.append('system_message')
        
        # Cập nhật model
        if 'model' in config:
            self.model = config['model']
            changes.append('model')
        
        # Cập nhật max_tokens
        if 'max_tokens' in config:
            self.max_tokens = config['max_tokens']
            changes.append('max_tokens')
        
        # Cập nhật temperature
        if 'temperature' in config:
            self.temperature = config['temperature']
            changes.append('temperature')
        
        # Cập nhật role
        if 'role' in config:
            self.role = config['role']
            changes.append('role')
        
        # Cập nhật các đường dẫn
        if 'srt_file_path' in config:
            self.srt_file_path = config['srt_file_path']
            if os.path.exists(self.srt_file_path):
                self.srt_path_label.setText(self.srt_file_path)
                changes.append('srt_file_path')
        
        if 'video_directory' in config:
            self.video_directory = config['video_directory']
            if os.path.exists(self.video_directory):
                self.dir_label.setText(self.video_directory)
                changes.append('video_directory')
        
        if 'capcut_template_directory' in config:
            self.capcut_template_directory = config['capcut_template_directory']
            self.template_dir_input.setText(self.capcut_template_directory)
            changes.append('capcut_template_directory')
        
        if 'capcut_project_directory' in config:
            self.capcut_project_directory = config['capcut_project_directory']
            self.project_dir_input.setText(self.capcut_project_directory)
            changes.append('capcut_project_directory')
            
        if changes:
            self.logger.debug(f"Đã cập nhật cấu hình: {', '.join(changes)}")
    
    def stop_process(self):
        """Dừng tất cả các quy trình đang chạy"""
        self.is_processing = False
        self.stop_button.setEnabled(False)
        self.create_project_button.setEnabled(True)
        self.logger.warning("Người dùng đã dừng quy trình")
        self.status_message.emit("Đã dừng quy trình", 3000)
    
    def start_process(self):
        """Bắt đầu quy trình tự động"""
        # Tìm và xóa log từ LogTab
        main_window = self.window()
        if main_window:
            log_tab = None
            # Tìm LogTab trong các tab của MainWindow
            for i in range(main_window.tabs.count()):
                tab = main_window.tabs.widget(i)
                if isinstance(tab, LogTab):
                    log_tab = tab
                    break
                    
            # Xóa log nếu tìm thấy LogTab
            if log_tab:
                log_tab.clear_log()
                self.logger.info("Đã xóa log cũ khi bắt đầu tạo dự án mới")
        # Kiểm tra tất cả điều kiện cần thiết
        if not self.api_key:
            self.logger.error("Thiếu API Key")
            QMessageBox.warning(self, "Cảnh báo", "Vui lòng cấu hình API Key trước!")
            return
        
        if not self.srt_file_path or not os.path.exists(self.srt_file_path):
            self.logger.error("Chưa chọn file SRT hoặc file không tồn tại")
            QMessageBox.warning(self, "Cảnh báo", "Vui lòng chọn file SRT trước!")
            return
        
        if not self.video_directory or not os.path.exists(self.video_directory):
            self.logger.error("Chưa chọn thư mục video hoặc thư mục không tồn tại")
            QMessageBox.warning(self, "Cảnh báo", "Vui lòng chọn thư mục video trước!")
            return
        
        if not self.capcut_template_directory or not os.path.exists(self.capcut_template_directory):
            self.logger.error("Chưa chọn thư mục mẫu CapCut hoặc thư mục không tồn tại")
            QMessageBox.warning(self, "Cảnh báo", "Vui lòng chọn thư mục mẫu CapCut trước!")
            return
        
        if not self.capcut_project_directory or not os.path.exists(self.capcut_project_directory):
            self.logger.error("Chưa chọn thư mục dự án CapCut hoặc thư mục không tồn tại")
            QMessageBox.warning(self, "Cảnh báo", "Vui lòng chọn thư mục dự án CapCut trước!")
            return
        
        # Lưu cài đặt từ checkbox (chỉ còn recursive_mode)
        if self.recursive_mode != self.recursive_checkbox.isChecked():
            self.recursive_mode = self.recursive_checkbox.isChecked()
            self.save_settings()
        
        # Không cần cập nhật self.group_by_name và self.show_id vì đã thiết lập là true trong __init__
        self.logger.info(f"Bắt đầu quy trình với cài đặt: recursive={self.recursive_mode}, group={self.group_by_name}, show_id={self.show_id}, api_provider={self.api_provider}")
        
        # Xóa thông báo hiện tại (nếu có) bằng cách phát một thông báo tạm thời
        self.status_message.emit("Đang khởi động quy trình...", 100)
        
        # Đặt trạng thái xử lý
        self.is_processing = True
        self.stop_button.setEnabled(True)
        self.create_project_button.setEnabled(False)
        
        # Bắt đầu xử lý theo trình tự
        QApplication.processEvents()  # Cập nhật giao diện trước khi bắt đầu
        
        # Chạy từng bước trong quy trình
        if self.process_srt() and self.is_processing:
            if self.generate_video_list() and self.is_processing:
                if self.send_to_ai() and self.is_processing:
                    if self.find_videos() and self.is_processing:
                        if self.create_capcut_project() and self.is_processing:
                            self.logger.info("Hoàn tất quy trình thành công")
                            # Không cần hiển thị thông báo ở đây nữa vì đã thay bằng thông báo trong create_capcut_project
        
        # Khôi phục trạng thái UI
        self.is_processing = False
        self.stop_button.setEnabled(False)
        self.create_project_button.setEnabled(True)
    
    def process_srt(self):
        """Xử lý file SRT"""
        self.status_message.emit("Đang xử lý SRT...", 2000)
        self.logger.info(f"Bắt đầu xử lý SRT: {self.srt_file_path}")
        QApplication.processEvents()
        
        try:
            # Đọc nội dung SRT
            try:
                with open(self.srt_file_path, 'r', encoding='utf-8') as f:
                    self.srt_content = f.read()
                    self.logger.debug("Đọc SRT thành công với encoding utf-8")
            except UnicodeDecodeError:
                # Thử lại với encoding khác
                with open(self.srt_file_path, 'r', encoding='latin-1') as f:
                    self.srt_content = f.read()
                    self.logger.debug("Đọc SRT thành công với encoding latin-1")
            
            # Chuyển đổi SRT
            self.converted_srt = self.convert_srt(self.srt_content)
            
            if not self.converted_srt:
                self.logger.error("Không thể chuyển đổi SRT, kết quả trống")
                self.status_message.emit("Không thể chuyển đổi SRT!", 3000)
                return False
            
            # Ghi kết quả SRT vào nhật ký
            self.logger.log_result('srt_result', f"Kết quả xử lý SRT từ file {os.path.basename(self.srt_file_path)}:\n\n{self.converted_srt}")
            
            newline_char = '\n'
            self.logger.info(f"Đã xử lý SRT thành công, số dòng: {len(self.converted_srt.split(newline_char))}")
            self.status_message.emit("Đã xử lý SRT thành công", 2000)
            return True
        
        except Exception as e:
            self.logger.error(f"Lỗi khi xử lý SRT: {str(e)}")
            self.status_message.emit(f"Lỗi khi xử lý SRT: {str(e)}", 3000)
            return False
    
    def convert_srt(self, srt_content):
        """Chuyển đổi nội dung SRT sang định dạng MM:SS Nội_dung"""
        self.logger.debug("Bắt đầu chuyển đổi nội dung SRT")
        # Mẫu regex để tìm khối SRT (số, thời gian, nội dung)
        pattern = r'(\d+)\s+(\d{2}:\d{2}:\d{2},\d{3})\s+-->\s+(\d{2}:\d{2}:\d{2},\d{3})\s+([\s\S]*?)(?=\n\s*\n\d+\s+\d{2}:|$)'
        
        matches = re.findall(pattern, srt_content)
        self.logger.debug(f"Tìm thấy {len(matches)} khối subtitles")
        converted_lines = []
        
        for match in matches:
            number, start_time, end_time, content = match
            
            # Chuyển đổi thời gian (bỏ phần giờ)
            start_minutes_seconds = self.convert_time_format(start_time)
            
            # Loại bỏ dấu xuống dòng và khoảng trắng dư thừa trong nội dung
            cleaned_content = ' '.join(content.strip().split())
            
            # Tạo dòng theo định dạng mới: "MM:SS Nội dung"
            new_line = f"{start_minutes_seconds} {cleaned_content}"
            converted_lines.append(new_line)
        
        self.logger.debug(f"Đã chuyển đổi thành {len(converted_lines)} dòng")
        return '\n'.join(converted_lines)
    
    def convert_time_format(self, time_str):
        """Chuyển đổi định dạng thời gian từ HH:MM:SS,mmm sang MM:SS"""
        # Trích xuất phút và giây từ chuỗi thời gian
        match = re.match(r'\d{2}:(\d{2}:\d{2}),\d{3}', time_str)
        if match:
            return match.group(1)
        self.logger.warning(f"Không thể chuyển đổi định dạng thời gian: {time_str}")
        return time_str  # Trả về nguyên chuỗi nếu không khớp
    
    def generate_video_list(self):
        """Tạo danh sách video từ thư mục"""
        self.status_message.emit("Đang tạo danh sách video...", 2000)
        self.logger.info(f"Bắt đầu quét video từ thư mục: {self.video_directory}")
        QApplication.processEvents()
        
        try:
            # Quét file trong thư mục
            file_info_list = self.scan_files_recursively(self.video_directory)
            self.logger.debug(f"Đã quét được {len(file_info_list)} files")
            
            # Lưu danh sách đầy đủ các file đã quét
            self.all_scanned_files = file_info_list
            
            # Xử lý danh sách
            displayed_files = []
            displayed_names = []
            
            # Reset ánh xạ ID-tên hiển thị
            self.id_to_display_name = {}
            
            # Xử lý nhóm nếu checkbox "Nhóm" được tích
            if self.group_by_name:
                self.logger.debug("Đang nhóm các file theo tên cơ sở")
                # Tạo từ điển nhóm các file có cùng tên base
                base_name_groups = {}
                for file_info in file_info_list:
                    file_path, filename, creation_time = file_info
                    # Lấy tên base (không có phần mở rộng và đuôi số)
                    base_name = self.get_base_name(filename)
                    
                    # Tạo khóa duy nhất cho nhóm
                    if base_name not in base_name_groups:
                        base_name_groups[base_name] = []
                    base_name_groups[base_name].append((file_path, filename, creation_time))
                
                self.logger.debug(f"Đã tạo {len(base_name_groups)} nhóm file")
                
                # Chỉ giữ lại một file đại diện cho mỗi nhóm (ưu tiên file không có đuôi số)
                for base_name, files in base_name_groups.items():
                    # Tạo danh sách file không có đuôi (số)
                    no_suffix_files = []
                    for f in files:
                        filepath, filename, creation_time = f
                        if not self.has_number_suffix(filename):
                            no_suffix_files.append(f)
                    
                    # Chọn file đại diện
                    representative_file = None
                    if no_suffix_files:
                        # Nếu có file không có đuôi số, lấy file đầu tiên theo thứ tự ngày tạo
                        no_suffix_files.sort(key=lambda f: f[2])  # Sắp xếp theo ngày tạo
                        representative_file = no_suffix_files[0]
                    else:
                        # Nếu tất cả đều có đuôi số, lấy file có đuôi số nhỏ nhất
                        def get_suffix_number(file_info):
                            filepath, filename, creation_time = file_info
                            name_without_ext = os.path.splitext(filename)[0]
                            match = re.search(r'\(([0-9]+)\)$', name_without_ext)
                            if match:
                                return int(match.group(1))
                            return float('inf')  # Giá trị vô cùng lớn nếu không tìm thấy
                        
                        files.sort(key=get_suffix_number)
                        representative_file = files[0]
                    
                    # Thêm file đại diện vào danh sách
                    if representative_file:
                        displayed_files.append(representative_file[0])  # Chỉ lấy đường dẫn file
                        # Lấy tên hiển thị đã loại bỏ đuôi số và phần mở rộng
                        display_name = self.get_display_name(representative_file[0], use_base_name=True, remove_extension=True)
                        displayed_names.append(display_name)
            else:
                # Không nhóm, hiển thị tất cả các file với tên không có phần mở rộng
                displayed_files = [file_info[0] for file_info in file_info_list]  # Lấy đường dẫn file
                displayed_names = [self.get_display_name(file, remove_extension=True) for file in displayed_files]
                self.logger.debug(f"Không nhóm, hiển thị tất cả {len(displayed_files)} files")
            
            # Tạo nội dung hiển thị với ID nếu được yêu cầu
            display_list = []
            for i, (name, file_path) in enumerate(zip(displayed_names, displayed_files)):
                if self.show_id:
                    # Đánh số ID theo format 00001.tên
                    id_str = f"{i+1:05d}"
                    display_list.append(f"{id_str}.{name}")
                    # Lưu ánh xạ ID -> tên hiển thị
                    self.id_to_display_name[id_str] = name
                else:
                    display_list.append(name)
                    # Trong trường hợp không hiển thị ID, sử dụng tên làm khóa
                    self.id_to_display_name[name] = name
            
            self.video_list_content = "\n".join(display_list)
            
            # Ghi kết quả danh sách video vào nhật ký
            self.logger.log_result('video_list', f"Danh sách video từ thư mục {os.path.basename(self.video_directory)}:\n\n{self.video_list_content}")
            
            self.logger.info(f"Đã tạo danh sách với {len(display_list)} video")
            self.status_message.emit(f"Đã tìm thấy {len(display_list)} video", 2000)
            return True
        
        except Exception as e:
            self.logger.error(f"Lỗi khi tạo danh sách video: {str(e)}")
            self.status_message.emit(f"Lỗi khi tạo danh sách video: {str(e)}", 3000)
            return False
    
    def scan_files_recursively(self, directory):
        """Quét tất cả file trong thư mục và các thư mục con dựa vào checkbox"""
        self.logger.debug(f"Bắt đầu quét files từ thư mục: {directory}")
        file_info_list = []
        only_subfolders = self.recursive_checkbox.isChecked()  # Chỉ quét thư mục con
        self.logger.debug(f"Chế độ chỉ quét thư mục con: {only_subfolders}")
        
        # Hàm quét thư mục con
        def scan_dir(dir_path, base_path, is_root=False):
            try:
                for entry in os.scandir(dir_path):
                    if entry.is_file():
                        # Nếu là thư mục gốc và checkbox "Chỉ thư mục con" được chọn thì bỏ qua
                        if only_subfolders and is_root:
                            continue
                            
                        # Lấy đường dẫn đầy đủ
                        full_path = entry.path
                        # Lấy tên file
                        filename = os.path.basename(full_path)
                        # Lấy thời gian tạo file
                        try:
                            creation_time = os.path.getctime(full_path)
                        except:
                            # Nếu không lấy được thời gian tạo, sử dụng thời gian sửa đổi
                            creation_time = os.path.getmtime(full_path)
                        
                        # Thêm vào danh sách với thông tin thời gian tạo
                        file_info_list.append((full_path, filename, creation_time))
                    elif entry.is_dir():
                        # Luôn quét các thư mục con, nhưng đánh dấu là không phải thư mục gốc
                        scan_dir(entry.path, base_path, False)
            except PermissionError:
                # Bỏ qua thư mục không có quyền truy cập
                self.logger.warning(f"Không có quyền truy cập vào thư mục: {dir_path}")
                pass
        
        # Bắt đầu quét từ thư mục gốc (đánh dấu là thư mục gốc)
        scan_dir(directory, directory, True)
        
        # Sắp xếp danh sách file theo ngày tạo (cũ đến mới)
        file_info_list.sort(key=lambda x: x[2])
        self.logger.debug(f"Đã quét xong, tìm thấy {len(file_info_list)} files")
        
        return file_info_list
    
    def get_base_name(self, filename):
        """Trích xuất tên cơ sở từ tên file, loại bỏ đuôi số và phần mở rộng"""
        name, ext = os.path.splitext(filename)
        # Loại bỏ đuôi (số) ở cuối tên
        base_name = re.sub(r'\([0-9]+\)$', '', name)
        return base_name.strip()
    
    def has_number_suffix(self, filename):
        """Kiểm tra xem tên file có đuôi (số) không"""
        name_without_ext = os.path.splitext(filename)[0]
        return bool(re.search(r'\([0-9]+\)$', name_without_ext))
    
    def get_display_name(self, filepath, use_base_name=False, remove_extension=False):
        """
        Tạo tên hiển thị cho file
        use_base_name: nếu True, sẽ loại bỏ đuôi số như (1), (2),...
        remove_extension: nếu True, sẽ loại bỏ phần mở rộng (.mp4, .jpg,...)
        """
        filename = os.path.basename(filepath)
        
        if remove_extension:
            # Loại bỏ phần mở rộng
            name, _ = os.path.splitext(filename)
            if use_base_name:
                # Loại bỏ cả đuôi số
                return self.get_base_name(filename)
            return name
        else:
            if use_base_name:
                # Giữ phần mở rộng nhưng loại bỏ đuôi số
                name, ext = os.path.splitext(filename)
                base_name = re.sub(r'\([0-9]+\)$', '', name)
                return base_name.strip() + ext
            return filename
    
    def send_to_ai(self):
        """Gửi dữ liệu đến API (Claude hoặc OpenAI)"""
        self.status_message.emit(f"Đang gửi dữ liệu đến {self.api_provider.upper()}...", 2000)
        self.logger.info(f"Bắt đầu gửi dữ liệu đến {self.api_provider.upper()}")
        QApplication.processEvents()
        
        # Đảm bảo đã có API key
        if not self.api_key:
            self.logger.error("API key chưa được cấu hình")
            self.status_message.emit("Lỗi: API key chưa được cấu hình", 3000)
            return False
        
        # Kiểm tra dữ liệu đầu vào
        if not self.converted_srt:
            self.logger.error("Dữ liệu SRT trống")
            self.status_message.emit("Lỗi: Dữ liệu SRT trống", 3000)
            return False
            
        if not self.video_list_content:
            self.logger.error("Danh sách video trống")
            self.status_message.emit("Lỗi: Danh sách video trống", 3000)
            return False
        
        try:
            # Tạo nội dung tin nhắn gửi đến AI theo cấu trúc thống nhất
            message = f"""[DANH SÁCH VIDEO THƯ VIỆN]
    {self.video_list_content}

    [NỘI DUNG TIMESTAMP ĐƯỢC THÊM Ở KHUNG CHAT]
    {self.converted_srt}
    """
            newline_char = '\n'
            self.logger.debug(f"Đã tạo nội dung tin nhắn với {len(self.video_list_content.split(newline_char))} video và {len(self.converted_srt.split(newline_char))} timestamps")
            
            # Gửi đến API tương ứng
            if self.api_provider == "claude":
                return self.send_to_claude(message)
            else:  # OpenAI
                return self.send_to_openai(message)
                
        except Exception as e:
            self.logger.error(f"Lỗi không xác định khi gửi đến {self.api_provider.upper()}: {str(e)}")
            self.status_message.emit(f"Lỗi không xác định: {str(e)}", 3000)
            return False
    
    def send_to_claude(self, message):
        """Gửi dữ liệu đến Claude AI"""
        try:
            # Chuẩn bị dữ liệu yêu cầu
            data = {
                "model": self.model,
                "max_tokens": self.max_tokens,
                "temperature": self.temperature,
                "messages": [{"role": "user", "content": message}]
            }
            
            # Thêm system message nếu có và role là system
            if self.role == 'system' and self.system_message:
                data["system"] = self.system_message
                self.logger.debug(f"Sử dụng system message với vai trò {self.role}, độ dài: {len(self.system_message)}")
            
            # Gửi yêu cầu đến API - KHÔNG sử dụng streaming để đơn giản hóa xử lý lỗi
            headers = {
                "x-api-key": self.api_key,
                "anthropic-version": "2023-06-01",
                "content-type": "application/json"
            }
            
            self.status_message.emit("Claude AI đang phản hồi...", 2000)
            self.logger.info(f"Đang gửi yêu cầu đến Claude API với model: {self.model}, max_tokens: {self.max_tokens}, temperature: {self.temperature}")
            QApplication.processEvents()
            
            try:
                # Thử gửi yêu cầu không dùng streaming để tránh lỗi
                self.logger.debug("Bắt đầu gửi request đến Claude API")
                response = requests.post(
                    "https://api.anthropic.com/v1/messages",
                    headers=headers,
                    json=data,
                    timeout=60  # Tăng timeout lên 60 giây
                )
                self.logger.debug(f"Đã nhận phản hồi từ Claude API, status code: {response.status_code}")
            except requests.exceptions.Timeout:
                self.logger.error("Kết nối tới Claude AI bị timeout")
                self.status_message.emit("Lỗi: Kết nối tới Claude AI bị timeout", 3000)
                return False
            except requests.exceptions.ConnectionError:
                self.logger.error("Không thể kết nối tới Claude AI - Kiểm tra kết nối mạng")
                self.status_message.emit("Lỗi: Không thể kết nối tới Claude AI - Kiểm tra kết nối mạng", 3000)
                return False
            except Exception as e:
                self.logger.error(f"Lỗi kết nối: {str(e)}")
                self.status_message.emit(f"Lỗi kết nối: {str(e)}", 3000)
                return False
                
            # Kiểm tra phản hồi
            if response.status_code == 200:
                try:
                    # Xử lý phản hồi không stream
                    response_data = response.json()
                    self.logger.debug("Đã parse phản hồi JSON thành công")
                    if "content" in response_data and len(response_data["content"]) > 0:
                        # Trích xuất nội dung từ phản hồi
                        for content in response_data["content"]:
                            if content["type"] == "text":
                                self.claude_response = content["text"]
                                self.logger.debug(f"Đã nhận được phản hồi văn bản từ Claude, độ dài: {len(self.claude_response)}")
                                break
                        
                        if not self.claude_response:
                            self.logger.error("Không tìm thấy nội dung hợp lệ trong phản hồi Claude")
                            self.status_message.emit("Không tìm thấy nội dung hợp lệ trong phản hồi Claude", 3000)
                            return False
                        
                        # Ghi phản hồi Claude vào nhật ký
                        self.logger.log_result('model_ai', f"Phản hồi từ Claude AI ({self.model}):\n\n{self.claude_response}")
                        
                        self.logger.info("Claude AI đã gửi xong dữ liệu")
                        self.status_message.emit("Claude AI đã gửi xong dữ liệu", 2000)
                        return True
                    else:
                        self.logger.error("Claude AI không trả về nội dung hợp lệ")
                        self.status_message.emit("Lỗi: Claude AI không trả về nội dung hợp lệ", 3000)
                        return False
                except json.JSONDecodeError as e:
                    self.logger.error(f"Không thể phân tích phản hồi JSON từ Claude AI: {str(e)}")
                    self.status_message.emit(f"Lỗi: Không thể phân tích phản hồi JSON từ Claude AI: {str(e)}", 3000)
                    return False
            else:
                # Xử lý các mã trạng thái lỗi
                error_message = f"Lỗi Claude API: {response.status_code}"
                
                # Cố gắng lấy thông tin lỗi chi tiết
                try:
                    error_data = response.json()
                    self.logger.debug(f"Phản hồi lỗi từ Claude: {str(error_data)}")
                    if "error" in error_data:
                        if "message" in error_data["error"]:
                            error_message += f" - {error_data['error']['message']}"
                        elif "type" in error_data["error"]:
                            error_message += f" - {error_data['error']['type']}"
                except:
                    # Nếu không thể phân tích JSON, thử lấy văn bản thô
                    if response.text:
                        error_message += f" - {response.text[:200]}"
                
                # Hiển thị thông báo lỗi cụ thể cho một số mã lỗi phổ biến
                if response.status_code == 401:
                    error_message = "Lỗi Claude API: 401 - API key không hợp lệ hoặc đã hết hạn"
                elif response.status_code == 429:
                    error_message = "Lỗi Claude API: 429 - Vượt quá giới hạn tốc độ, vui lòng thử lại sau"
                elif response.status_code == 500:
                    error_message = "Lỗi Claude API: 500 - Lỗi máy chủ Claude AI, vui lòng thử lại sau"
                
                self.logger.error(error_message)
                self.status_message.emit(error_message, 3000)
                return False
        except Exception as e:
            self.logger.error(f"Lỗi không xác định khi gửi đến Claude AI: {str(e)}")
            self.status_message.emit(f"Lỗi không xác định: {str(e)}", 3000)
            return False
            
    def send_to_openai(self, message):
        """Gửi dữ liệu đến OpenAI"""
        try:
            # Chuẩn bị dữ liệu yêu cầu
            messages = []
            
            # Danh sách model sử dụng max_completion_tokens
            completion_tokens_models = ["o3-mini-2025-01-31", "o1-2024-12-17", "o1-mini"]
            
            # Danh sách model không hỗ trợ system message
            no_system_support_models = ["o1-mini"]
            
            # Thêm system message CHỈ khi role là "system" và model hỗ trợ
            if self.role == 'system' and self.system_message and self.model not in no_system_support_models:
                messages.append({
                    "role": "system",
                    "content": self.system_message
                })
            
            # Thêm tin nhắn người dùng
            messages.append({
                "role": "user",
                "content": message
            })
            
            data = {
                "model": self.model,
                "messages": messages,
                "temperature": self.temperature
            }
            
            # Thêm tham số max_tokens phù hợp với model
            if self.model in completion_tokens_models:
                data["max_completion_tokens"] = self.max_tokens
            else:
                data["max_tokens"] = self.max_tokens
            
            # Gửi yêu cầu đến API
            headers = {
                "Authorization": f"Bearer {self.api_key}",
                "Content-Type": "application/json"
            }
            
            self.status_message.emit("OpenAI đang phản hồi...", 2000)
            self.logger.info(f"Đang gửi yêu cầu đến OpenAI API với model: {self.model}, max_tokens: {self.max_tokens}, temperature: {self.temperature}")
            QApplication.processEvents()
            
            try:
                self.logger.debug("Bắt đầu gửi request đến OpenAI API")
                response = requests.post(
                    "https://api.openai.com/v1/chat/completions",
                    headers=headers,
                    json=data,
                    timeout=60  # Tăng timeout lên 60 giây
                )
                self.logger.debug(f"Đã nhận phản hồi từ OpenAI API, status code: {response.status_code}")
            except requests.exceptions.Timeout:
                self.logger.error("Kết nối tới OpenAI bị timeout")
                self.status_message.emit("Lỗi: Kết nối tới OpenAI bị timeout", 3000)
                return False
            except requests.exceptions.ConnectionError:
                self.logger.error("Không thể kết nối tới OpenAI - Kiểm tra kết nối mạng")
                self.status_message.emit("Lỗi: Không thể kết nối tới OpenAI - Kiểm tra kết nối mạng", 3000)
                return False
            except Exception as e:
                self.logger.error(f"Lỗi kết nối đến OpenAI: {str(e)}")
                self.status_message.emit(f"Lỗi kết nối: {str(e)}", 3000)
                return False
            
            # Kiểm tra phản hồi
            if response.status_code == 200:
                try:
                    response_data = response.json()
                    self.logger.debug("Đã parse phản hồi JSON từ OpenAI thành công")
                    if "choices" in response_data and len(response_data["choices"]) > 0:
                        # Trích xuất nội dung từ phản hồi
                        self.claude_response = response_data["choices"][0]["message"]["content"]
                        self.logger.debug(f"Đã nhận được phản hồi văn bản từ OpenAI, độ dài: {len(self.claude_response)}")
                        
                        if not self.claude_response:
                            self.logger.error("Không tìm thấy nội dung hợp lệ trong phản hồi OpenAI")
                            self.status_message.emit("Không tìm thấy nội dung hợp lệ trong phản hồi OpenAI", 3000)
                            return False
                        
                        # Ghi phản hồi OpenAI vào nhật ký (đổi thành model_ai thay vì claude_response)
                        self.logger.log_result('model_ai', f"Phản hồi từ OpenAI ({self.model}):\n\n{self.claude_response}")
                        
                        self.logger.info("OpenAI đã gửi xong dữ liệu")
                        self.status_message.emit("OpenAI đã gửi xong dữ liệu", 2000)
                        return True
                    else:
                        self.logger.error("OpenAI không trả về nội dung hợp lệ")
                        self.status_message.emit("Lỗi: OpenAI không trả về nội dung hợp lệ", 3000)
                        return False
                except json.JSONDecodeError as e:
                    self.logger.error(f"Không thể phân tích phản hồi JSON từ OpenAI: {str(e)}")
                    self.status_message.emit(f"Lỗi: Không thể phân tích phản hồi JSON từ OpenAI: {str(e)}", 3000)
                    return False
            else:
                # Xử lý các mã trạng thái lỗi
                error_message = f"Lỗi OpenAI API: {response.status_code}"
                
                # Cố gắng lấy thông tin lỗi chi tiết từ OpenAI
                try:
                    error_data = response.json()
                    self.logger.debug(f"Phản hồi lỗi từ OpenAI: {str(error_data)}")
                    if "error" in error_data:
                        if "message" in error_data["error"]:
                            error_message += f" - {error_data['error']['message']}"
                        elif "type" in error_data["error"]:
                            error_message += f" - {error_data['error']['type']}"
                except:
                    # Nếu không thể phân tích JSON, thử lấy văn bản thô
                    if response.text:
                        error_message += f" - {response.text[:200]}"
                
                # Hiển thị thông báo lỗi cụ thể cho một số mã lỗi phổ biến
                if response.status_code == 401:
                    error_message = "Lỗi OpenAI API: 401 - API key không hợp lệ hoặc đã hết hạn"
                elif response.status_code == 429:
                    error_message = "Lỗi OpenAI API: 429 - Vượt quá giới hạn tốc độ, vui lòng thử lại sau"
                elif response.status_code == 500:
                    error_message = "Lỗi OpenAI API: 500 - Lỗi máy chủ OpenAI, vui lòng thử lại sau"
                
                self.logger.error(error_message)
                self.status_message.emit(error_message, 3000)
                return False
        except Exception as e:
            self.logger.error(f"Lỗi không xác định khi gửi đến OpenAI: {str(e)}")
            self.status_message.emit(f"Lỗi không xác định: {str(e)}", 3000)
            return False
        except Exception as e:
            self.logger.error(f"Lỗi không xác định khi gửi đến OpenAI: {str(e)}")
            self.status_message.emit(f"Lỗi không xác định: {str(e)}", 3000)
            return False
    
    def find_videos(self):
        """Tìm video dựa trên kết quả từ AI"""
        self.status_message.emit("Đang tìm video phù hợp...", 2000)
        self.logger.info("Bắt đầu tìm video phù hợp từ kết quả AI")
        QApplication.processEvents()
        
        try:
            # Phân tích kết quả từ AI để lấy timestamp và ID
            timestamp_pattern = r'(\d{2}:\d{2}:\d{2})\s+(\d{5})'
            timestamp_data = re.findall(timestamp_pattern, self.claude_response)
            
            if not timestamp_data:
                self.logger.error("Không tìm thấy timestamp và ID hợp lệ trong phản hồi của AI")
                self.status_message.emit("Không tìm thấy timestamp và ID hợp lệ trong phản hồi của AI", 3000)
                return False
            
            self.logger.debug(f"Đã trích xuất {len(timestamp_data)} cặp timestamp và ID từ phản hồi AI")
            
            # Reset danh sách file đã chọn
            self.selected_file_paths = []
            
            # Xử lý từng timestamp
            for i, (timestamp, video_id) in enumerate(timestamp_data):
                # Tìm tên video từ ID trong danh sách kết quả bước 2
                video_title = self.find_id_title_in_library(video_id)
                if not video_title:
                    self.logger.warning(f"Không tìm thấy tiêu đề cho ID {video_id}")
                    continue
                
                # Tìm các biến thể của video
                variants = self.find_video_variants(video_title)
                if not variants:
                    self.logger.warning(f"Không tìm thấy video cho tiêu đề '{video_title}'")
                    continue
                
                # Phân loại variant thành ảnh và video
                image_variants = [v for v in variants if self.is_image_file(v)]
                video_variants = [v for v in variants if not self.is_image_file(v)]
                
                # Lấy thời lượng cần thiết (nếu có timestamp tiếp theo)
                suitable_variants = []
                
                # Thêm tất cả ảnh vào danh sách phù hợp trước
                suitable_variants.extend(image_variants)
                
                # Xử lý các video nếu có
                if video_variants and i < len(timestamp_data) - 1:
                    # Tính thời lượng cần thiết
                    current_time = self.timestamp_to_seconds(timestamp)
                    next_time = self.timestamp_to_seconds(timestamp_data[i+1][0])
                    required_duration = max(next_time - current_time, 3)  # Tối thiểu 3 giây
                    
                    # Thêm tất cả video vào danh sách phù hợp
                    # (lý tưởng nhất là kiểm tra độ dài video thực tế, nhưng cần thư viện bổ sung)
                    suitable_variants.extend(video_variants)
                else:
                    # Nếu là timestamp cuối cùng hoặc không có video, thêm tất cả video
                    suitable_variants.extend(video_variants)
                
                # Nếu không có biến thể nào phù hợp, bỏ qua timestamp này
                if not suitable_variants:
                    self.logger.warning(f"Không tìm thấy video/ảnh phù hợp cho timestamp {timestamp} và ID {video_id}")
                    continue
                
                # Chọn ngẫu nhiên một biến thể (tránh lặp lại)
                selected_variant = self.select_random_variant(suitable_variants, video_id)
                if not selected_variant:
                    self.logger.warning(f"Không thể chọn file phù hợp cho ID {video_id}")
                    continue
                
                # Thêm vào danh sách kết quả
                self.selected_file_paths.append((timestamp, selected_variant))
                self.logger.debug(f"Đã chọn file: {os.path.basename(selected_variant)} cho timestamp {timestamp}")
            
            if not self.selected_file_paths:
                self.logger.error("Không tìm thấy video phù hợp")
                self.status_message.emit("Không tìm thấy video phù hợp", 3000)
                return False
            
            # Ghi danh sách video đã chọn vào nhật ký
            selected_videos_text = "Danh sách video đã chọn với timestamp tương ứng:\n\n"
            for i, (timestamp, filepath) in enumerate(self.selected_file_paths):
                filename = os.path.basename(filepath)
                selected_videos_text += f"{i+1}. {timestamp} - {filename}\n"
            
            self.logger.log_result('selected_videos', selected_videos_text)
            
            self.logger.info(f"Đã tìm thấy {len(self.selected_file_paths)} video phù hợp")
            self.status_message.emit(f"Đã tìm thấy {len(self.selected_file_paths)} video phù hợp", 2000)
            return True
        
        except Exception as e:
            self.logger.error(f"Lỗi khi tìm video: {str(e)}")
            self.status_message.emit(f"Lỗi khi tìm video: {str(e)}", 3000)
            return False
    
    def find_id_title_in_library(self, video_id):
        """Tìm tiêu đề video từ ID trong danh sách kết quả thư viện"""
        if not self.video_list_content:
            self.logger.error("Danh sách thư viện trống")
            return None
        
        # Trích xuất các dòng từ kết quả thư viện
        lines = self.video_list_content.strip().split('\n')
        
        if self.show_id:
            # Nếu hiển thị ID, tìm dòng bắt đầu bằng ID
            id_prefix = f"{video_id}."
            for line in lines:
                if line.startswith(id_prefix):
                    return line
        else:
            # Nếu không hiển thị ID, tìm trong ánh xạ id_to_display_name
            if video_id in self.id_to_display_name:
                return self.id_to_display_name[video_id]
            
            # Hoặc tìm ID trong tên hiển thị
            for line in lines:
                if video_id in line:
                    return line
        
        return None
    
    def find_video_variants(self, title):
        """Tìm tất cả các biến thể của video từ tiêu đề rút gọn"""
        if not title:
            return []
        
        variants = []
        
        # Nếu tiêu đề có ID ở đầu (định dạng: XXXXX.Tên), loại bỏ 6 ký tự đầu
        if re.match(r'^\d{5}\.', title):
            title_without_id = title[6:]  # Bỏ qua "00001."
        else:
            title_without_id = title
        
        # Tạo pattern regex để tìm các biến thể
        escaped_title = re.escape(title_without_id)
        pattern = re.compile(f'^{escaped_title}.*', re.IGNORECASE)
        
        # Tìm trong danh sách file đã quét
        if hasattr(self, 'all_scanned_files') and self.all_scanned_files:
            for file_path, file_name, _ in self.all_scanned_files:
                if pattern.match(os.path.basename(file_name)):
                    variants.append(file_path)
        
        return variants
    
    def select_random_variant(self, variants, video_id):
        """Chọn ngẫu nhiên một biến thể, tránh lặp lại nếu có thể"""
        if not variants:
            return None
        
        # Danh sách các biến thể chưa được sử dụng
        unused_variants = []
        
        # Lấy danh sách các biến thể đã sử dụng cho ID này
        used_for_id = self.used_videos.get(video_id, [])
        
        # Tìm các biến thể chưa được sử dụng
        for variant in variants:
            if variant not in used_for_id:
                unused_variants.append(variant)
        
        # Nếu đã sử dụng hết các biến thể, sử dụng tất cả các biến thể
        if not unused_variants:
            unused_variants = variants
            # Xóa danh sách đã sử dụng cho ID này để bắt đầu lại
            self.used_videos[video_id] = []
        
        # Chọn ngẫu nhiên một biến thể
        selected = random.choice(unused_variants)
        
        # Thêm vào danh sách đã sử dụng
        if video_id not in self.used_videos:
            self.used_videos[video_id] = []
        self.used_videos[video_id].append(selected)
        
        # Lưu lịch sử sử dụng
        self.save_used_videos()
        
        return selected
    
    def timestamp_to_seconds(self, timestamp):
        """Chuyển đổi timestamp (HH:MM:SS) thành số giây"""
        parts = timestamp.split(':')
        if len(parts) == 3:
            h, m, s = map(int, parts)
            return h * 3600 + m * 60 + s
        elif len(parts) == 2:
            m, s = map(int, parts)
            return m * 60 + s
        return 0
    
    def is_image_file(self, filename):
       """Kiểm tra xem một file có phải là ảnh hay không dựa trên phần mở rộng"""
       image_extensions = ['.jpg', '.jpeg', '.png', '.gif', '.bmp', '.tiff', '.webp']
       ext = os.path.splitext(filename)[1].lower()
       return ext in image_extensions
   
    def create_capcut_project(self):
        """Tạo dự án CapCut từ thư mục mẫu và mở"""
        self.status_message.emit("Đang tạo dự án...", 2000)
        self.logger.info("Bắt đầu tạo dự án")
        QApplication.processEvents()
        
        try:
            # Tìm file draft_content.json trong thư mục mẫu
            draft_path = None
            for root, dirs, files in os.walk(self.capcut_template_directory):
                if "draft_content.json" in files:
                    draft_path = os.path.join(root, "draft_content.json")
                    self.logger.debug(f"Tìm thấy draft_content.json tại: {draft_path}")
                    break
            
            if not draft_path:
                self.logger.error("Không tìm thấy file draft_content.json trong thư mục mẫu")
                self.status_message.emit("Không tìm thấy file draft_content.json trong thư mục mẫu!", 3000)
                return False
            
            # Tạo tên thư mục mới với prefix autoCreator thay vì makeproject
            now = datetime.datetime.now()
            folder_name = f"autoVideo {now.strftime('%m%d')}"
            target_dir = os.path.join(self.capcut_project_directory, folder_name)
            
            # Nếu thư mục đã tồn tại, thêm hậu tố
            suffix = 1
            original_target_dir = target_dir
            while os.path.exists(target_dir):
                target_dir = f"{original_target_dir}_{suffix}"
                suffix += 1
            
            self.logger.info(f"Tạo thư mục dự án mới: {target_dir}")
            
            # Tạo thư mục mới
            # Sao chép toàn bộ thư mục mẫu vào thư mục mới
            source_dir = os.path.dirname(draft_path)
            shutil.copytree(source_dir, target_dir)
            self.logger.debug(f"Đã sao chép thư mục mẫu vào {target_dir}")
            
            # Tìm file draft_content.json trong thư mục đã sao chép
            target_draft_path = os.path.join(target_dir, os.path.basename(draft_path))
            target_meta_path = os.path.join(target_dir, "draft_meta_info.json")
            
            if not os.path.exists(target_draft_path):
                self.logger.error("Không tìm thấy file draft_content.json trong thư mục đã sao chép")
                raise Exception("Không tìm thấy file draft_content.json trong thư mục đã sao chép!")
            
            # Đọc file draft_content.json
            with open(target_draft_path, 'r', encoding='utf-8') as f:
                draft_content = json.load(f)
                self.logger.debug("Đã đọc file draft_content.json")
            
            # Đọc file draft_meta_info.json nếu tồn tại
            meta_content = None
            if os.path.exists(target_meta_path):
                try:
                    with open(target_meta_path, 'r', encoding='utf-8') as f:
                        meta_content = json.load(f)
                    self.logger.debug("Đã đọc file draft_meta_info.json")
                except Exception as e:
                    self.logger.warning(f"Không thể đọc file draft_meta_info.json: {str(e)}")
            
            # Chỉnh sửa nội dung draft_content.json và đồng bộ với draft_meta_info.json
            self.logger.debug(f"Bắt đầu chỉnh sửa draft_content.json với {len(self.selected_file_paths)} videos")
            modified_draft, updated_meta = self.modify_draft_content(draft_content, meta_content)
            
            # Lưu lại file draft_content.json
            with open(target_draft_path, 'w', encoding='utf-8') as f:
                json.dump(modified_draft, f, ensure_ascii=False)
                self.logger.debug("Đã lưu file draft_content.json sau khi chỉnh sửa")
            
            # Lưu lại file draft_meta_info.json nếu cập nhật thành công
            if updated_meta and os.path.exists(target_meta_path):
                with open(target_meta_path, 'w', encoding='utf-8') as f:
                    json.dump(updated_meta, f, ensure_ascii=False)
                    self.logger.debug("Đã lưu file draft_meta_info.json sau khi cập nhật")
            
            # Ghi kết quả tạo dự án vào nhật ký
            project_result = f"Đã Tạo thành công dự án:\n\n"
            project_result += f"Tên dự án: {os.path.basename(target_dir)}\n"
            project_result += f"Đường dẫn: {target_dir}\n"
            project_result += f"Số lượng video: {len(self.selected_file_paths)}\n"
            
            self.logger.log_result('selected_videos', project_result)
            
            # Sau khi tạo dự án thành công, tự động xóa lịch sử video
            self.used_videos = {}
            if os.path.exists(self.cache_file):
                try:
                    os.remove(self.cache_file)
                    self.logger.info("Đã tự động xóa lịch sử video sau khi tạo dự án")
                except Exception as e:
                    self.logger.error(f"Không thể xóa file lịch sử: {str(e)}")
            
            # Tìm đường dẫn đến CapCut
            capcut_path = self.detect_capcut_path()
            
            # Lấy tên thư mục dự án để hiển thị
            project_folder_name = os.path.basename(target_dir)
            
            # Mở CapCut nếu có đường dẫn
            if capcut_path and os.path.exists(capcut_path):
                try:
                    self.logger.info(f"Mở CapCut tại đường dẫn: {capcut_path}")
                    if os.name == "nt":  # Windows
                        subprocess.Popen([capcut_path])
                    else:  # macOS
                        subprocess.Popen(["open", "-a", capcut_path])
                    
                    self.logger.info(f"Đã Tạo thành công dự án: {project_folder_name}")
                    # Thay đổi định dạng thông báo và đặt timeout là 0 để hiển thị vĩnh viễn
                    self.status_message.emit(f"Tạo thành công dự án: {project_folder_name}", 0)
                except Exception as e:
                    self.logger.warning(f"Đã tạo dự án nhưng không thể mở CapCut: {str(e)}")
                    # Hiển thị thông báo vĩnh viễn với định dạng mới
                    self.status_message.emit(f"Tạo thành công dự án: {project_folder_name}", 0)
            else:
                self.logger.info(f"Đã tạo dự án thành công, nhưng không tìm thấy CapCut: {project_folder_name}")
                # Hiển thị thông báo vĩnh viễn với định dạng mới
                self.status_message.emit(f"Tạo thành công dự án: {project_folder_name}", 0)
            
            return True
            
        except Exception as e:
            self.logger.error(f"Lỗi khi tạo dự án: {str(e)}")
            self.status_message.emit(f"Lỗi khi tạo dự án: {str(e)}", 3000)
            return False

    def modify_draft_content(self, draft_content, meta_content):
        """
        Chỉnh sửa nội dung draft_content.json và đồng bộ với draft_meta_info.json
        
        Args:
            draft_content (dict): Nội dung của file draft_content.json
            meta_content (dict): Nội dung của file draft_meta_info.json
        
        Returns:
            tuple: (draft_content cập nhật, meta_content cập nhật)
        """
        self.logger.debug("Bắt đầu chỉnh sửa nội dung draft_content.json và đồng bộ với meta_info")
        
        # Cập nhật thời gian tạo và sửa đổi
        current_time_ms = int(datetime.datetime.now().timestamp() * 1000)  # Thời gian hiện tại (milliseconds)
        current_time_micro = current_time_ms * 1000  # Microseconds cho meta_info
        
        # Cập nhật các trường thời gian nếu có
        for field in ['create_time', 'update_time']:
            if field in draft_content:
                draft_content[field] = current_time_ms
        
        # Lấy hoặc tạo các ID hỗ trợ
        support_ids = self.get_support_ids(draft_content, len(self.selected_file_paths))
        
        # Tạo các danh sách cho media và segments
        new_videos = []      # Media cho content
        meta_materials = []  # Media cho meta
        new_segments = []    # Segments cho tracks
        total_duration = 0   # Tổng thời lượng
        
        # Xử lý từng file
        for i, (timestamp, filepath) in enumerate(self.selected_file_paths):
            # Tính thời lượng cho media
            duration_seconds = self.get_media_duration(self.selected_file_paths, i, timestamp)
            duration_micro = duration_seconds * 1000000
            
            # Tạo ID chung cho media
            media_id = self.generate_uuid()
            
            # Tạo media cho content và meta 
            content_media, meta_media = self.create_media_entries(
                filepath, media_id, duration_micro, current_time_micro
            )
            
            # Thêm vào danh sách
            new_videos.append(content_media)
            meta_materials.append(meta_media)
            
            # Tạo segment
            segment = self.create_segment(
                media_id, duration_micro, total_duration,
                support_ids, i
            )
            new_segments.append(segment)
            
            # Cập nhật tổng thời lượng
            total_duration += duration_micro
            
            self.logger.debug(f"Đã xử lý file {i+1}/{len(self.selected_file_paths)}: {os.path.basename(filepath)}")
        
        # Cập nhật thời lượng dự án
        draft_content['duration'] = total_duration
        
        # Cập nhật danh sách videos
        if 'materials' in draft_content and 'videos' in draft_content['materials']:
            draft_content['materials']['videos'] = new_videos
        
        # Cập nhật segments trong tracks
        if 'tracks' in draft_content and len(draft_content['tracks']) > 0:
            for track in draft_content['tracks']:
                if track.get('type') == 'video':
                    track['segments'] = new_segments
                    self.logger.debug("Đã cập nhật segments cho track video hiện có")
                    break
            else:
                # Nếu không tìm thấy track video, thêm mới
                new_track = {
                    "id": self.generate_uuid(),
                    "segments": new_segments,
                    "type": "video",
                    "attribute": 0,
                    "flag": 0,
                    "is_default_name": True,
                    "name": ""
                }
                draft_content['tracks'].append(new_track)
                self.logger.debug("Đã thêm track video mới")
        
        # Cập nhật meta_content nếu có
        if meta_content:
            # Cập nhật thời gian
            meta_content['tm_draft_modified'] = current_time_micro
            meta_content['tm_duration'] = total_duration
            
            # Cập nhật danh sách media
            if 'draft_materials' in meta_content:
                # Tìm type 0 và cập nhật
                type0_updated = False
                for i, material in enumerate(meta_content['draft_materials']):
                    if isinstance(material, dict) and material.get('type') == 0:
                        meta_content['draft_materials'][i]['value'] = meta_materials
                        type0_updated = True
                        break
                
                # Thêm mới nếu không tìm thấy
                if not type0_updated:
                    meta_content['draft_materials'].append({"type": 0, "value": meta_materials})
                
                # Cập nhật kích thước
                meta_content['draft_timeline_materials_size_'] = self.calculate_total_size(self.selected_file_paths)
            
            self.logger.debug("Đã cập nhật meta_content")
        
        self.logger.info(f"Đã hoàn thành chỉnh sửa với {len(new_videos)} media, tổng thời lượng: {total_duration/1000000:.2f}s")
        return draft_content, meta_content

    def get_support_ids(self, draft_content, count):
        """Lấy hoặc tạo các ID hỗ trợ"""
        support_ids = {
            'canvas': [],
            'placeholder': [],
            'sound_channel': [],
            'speed': [],
            'vocal_separation': []
        }
        
        # Lấy các ID từ content nếu có
        if 'materials' in draft_content:
            materials = draft_content['materials']
            if 'canvases' in materials:
                support_ids['canvas'] = [c['id'] for c in materials['canvases']]
            if 'placeholder_infos' in materials:
                support_ids['placeholder'] = [p['id'] for p in materials['placeholder_infos']]
            if 'sound_channel_mappings' in materials:
                support_ids['sound_channel'] = [s['id'] for s in materials['sound_channel_mappings']]
            if 'speeds' in materials:
                support_ids['speed'] = [s['id'] for s in materials['speeds']]
            if 'vocal_separations' in materials:
                support_ids['vocal_separation'] = [v['id'] for v in materials['vocal_separations']]
        
        # Tạo thêm ID nếu cần
        for key in support_ids:
            while len(support_ids[key]) < count:
                support_ids[key].append(self.generate_uuid())
        
        return support_ids

    def get_media_duration(self, selected_files, index, timestamp):
        """Tính thời lượng cho video/ảnh dựa vào timestamp"""
        if index < len(selected_files) - 1:
            current_time = self.timestamp_to_seconds(timestamp)
            next_timestamp = selected_files[index+1][0]
            next_time = self.timestamp_to_seconds(next_timestamp)
            return max(next_time - current_time, 3)  # Tối thiểu 3s
        else:
            return 5  # Mặc định cho media cuối

    def create_media_entries(self, filepath, media_id, duration_micro, current_time_micro):
        """Tạo các entry cho cả content và meta"""
        is_image = self.is_image_file(filepath)
        filename = os.path.basename(filepath)
        normalized_path = filepath.replace("\\", "/")
        
        # Thông tin cho content
        content_entry = {
            "id": media_id,
            "path": normalized_path,
            "type": "photo" if is_image else "video",
            "material_name": filename,
            "has_audio": not is_image,
            "duration": 10800000000 if is_image else duration_micro,
            "width": 1920,
            "height": 1080,
            "crop": {
                "lower_left_x": 0.0, "lower_left_y": 1.0,
                "lower_right_x": 1.0, "lower_right_y": 1.0,
                "upper_left_x": 0.0, "upper_left_y": 0.0,
                "upper_right_x": 1.0, "upper_right_y": 0.0
            },
            "crop_ratio": "free",
            "crop_scale": 1.0
        }
        
        # Thông tin cho meta
        meta_entry = {
            "create_time": int(os.path.getctime(filepath)),
            "duration": 10000000 if is_image else duration_micro,
            "extra_info": filename,
            "file_Path": normalized_path,
            "height": 1080,
            "id": media_id,
            "import_time": int(datetime.datetime.now().timestamp()),
            "import_time_ms": current_time_micro,
            "item_source": 1,
            "md5": "",
            "metetype": "photo" if is_image else "video",
            "roughcut_time_range": {"duration": -1 if is_image else duration_micro, "start": -1 if is_image else 0},
            "sub_time_range": {"duration": -1, "start": -1},
            "type": 0,
            "width": 1920
        }
        
        return content_entry, meta_entry

    def create_segment(self, media_id, duration, position, support_ids, index):
        """Tạo segment cho video/ảnh"""
        return {
            "id": self.generate_uuid(),
            "material_id": media_id,
            "clip": {
                "alpha": 1.0,
                "flip": {"horizontal": False, "vertical": False},
                "rotation": 0.0,
                "scale": {"x": 1.0, "y": 1.0},
                "transform": {"x": 0.0, "y": 0.0}
            },
            "extra_material_refs": [
                support_ids['speed'][index],
                support_ids['placeholder'][index],
                support_ids['canvas'][index],
                support_ids['sound_channel'][index],
                support_ids['vocal_separation'][index]
            ],
            "source_timerange": {"duration": duration, "start": 0},
            "target_timerange": {"duration": duration, "start": position},
            "uniform_scale": {"on": True, "value": 1.0},
            "volume": 1.0,
            "visible": True
        }

    def calculate_total_size(self, file_paths):
        """Tính tổng kích thước của các file"""
        total_size = 0
        for _, path in file_paths:
            if os.path.exists(path):
                try:
                    total_size += os.path.getsize(path)
                except:
                    pass
        return total_size
   
    def generate_uuid(self):
       """Tạo UUID theo định dạng của CapCut"""
       return str(uuid.uuid4()).upper().replace('-', '')
   
    def detect_capcut_path(self):
       """Tự động phát hiện đường dẫn đến CapCut"""
       self.logger.debug(f"Phát hiện đường dẫn CapCut trên hệ điều hành: {os.name}")
       if os.name == "nt":  # Windows
           # Danh sách các đường dẫn có thể
           program_files_paths = [
               os.environ.get("ProgramFiles", "C:\\Program Files"),
               os.environ.get("ProgramFiles(x86)", "C:\\Program Files (x86)"),
               os.environ.get("LocalAppData", os.path.expanduser("~\\AppData\\Local"))
           ]
           
           # Tìm kiếm sử dụng Windows Search
           try:
               self.logger.debug("Tìm kiếm CapCut.exe với lệnh 'where'")
               result = subprocess.run(["where", "CapCut.exe"], capture_output=True, text=True, check=False)
               if result.returncode == 0 and result.stdout.strip():
                   path = result.stdout.strip().split('\n')[0]
                   self.logger.info(f"Tìm thấy CapCut tại: {path}")
                   return path
           except (subprocess.SubprocessError, FileNotFoundError):
               self.logger.debug("Không tìm thấy CapCut bằng lệnh 'where'")
               pass
           
           # Tìm kiếm trong Start Menu
           start_menu_paths = [
               os.path.join(os.environ.get("ProgramData", "C:\\ProgramData"), "Microsoft", "Windows", "Start Menu", "Programs"),
               os.path.join(os.environ.get("APPDATA", ""), "Microsoft", "Windows", "Start Menu", "Programs")
           ]

           for start_path in start_menu_paths:
               try:
                   self.logger.debug(f"Tìm kiếm shortcut CapCut trong: {start_path}")
                   for root, dirs, files in os.walk(start_path):
                       for file in files:
                           if "capcut" in file.lower() and file.endswith(".lnk"):
                               shortcut_path = os.path.join(root, file)
                               self.logger.debug(f"Tìm thấy shortcut: {shortcut_path}")
                               
                               # Tìm link đích của shortcut bằng PowerShell
                               try:
                                   ps_command = f'(New-Object -ComObject WScript.Shell).CreateShortcut("{shortcut_path}").TargetPath'
                                   result = subprocess.run(["powershell", "-Command", ps_command], 
                                                         capture_output=True, text=True, check=False)
                                                         
                                   if result.returncode == 0 and result.stdout.strip():
                                       target_path = result.stdout.strip()
                                       if os.path.exists(target_path):
                                           self.logger.info(f"Tìm thấy CapCut từ shortcut tại: {target_path}")
                                           return target_path
                               except Exception as e:
                                   self.logger.warning(f"Lỗi khi đọc shortcut: {str(e)}")
               except Exception as e:
                   self.logger.warning(f"Lỗi khi quét thư mục Start Menu: {str(e)}")
                   pass
                   
       elif os.name == "posix":  # macOS
           capcut_path = "/Applications/CapCut.app"
           if os.path.exists(capcut_path):
               self.logger.info(f"Tìm thấy CapCut tại đường dẫn mặc định: {capcut_path}")
               return capcut_path
       
       self.logger.warning("Không tìm thấy đường dẫn CapCut")
       return ""

    def on_start_button_clicked(self):
        """Xử lý khi người dùng nhấn nút 'Bắt đầu tạo'"""
        try:
            # Gửi signal cho MainWindow để kiểm tra internet
            if hasattr(self.parent(), 'on_action_button_clicked'):
                self.parent().on_action_button_clicked(self._process_start, "Tạo dự án")
            else:
                # Nếu không có phương thức kiểm tra internet, gọi trực tiếp
                self._process_start()
        except Exception as e:
            self.logger.error(f"Lỗi khi bắt đầu xử lý: {str(e)}")
            QMessageBox.critical(self, "Lỗi", f"Không thể bắt đầu: {str(e)}")
    
    def _process_start(self):
        """Xử lý thực tế khi tạo dự án"""
        if not self.validate_inputs():
            return
        
        file_path = self.file_path_input.text()
        self.subtitles = self.load_subtitles(file_path)
        if not self.subtitles:
            self.status_message.emit("Không thể tải phụ đề!")
            return
    
    def on_create_button_clicked(self):
        """Khi người dùng bấm nút tạo dự án"""
        # Kiểm tra kết nối internet
        if not check_internet_connection():
            result = show_internet_error_dialog(self)
            if result != QDialog.Accepted:
                return
                
        # Tiếp tục tạo dự án
        self._create_project()
        
    def _create_project(self):
        """Tạo dự án thực tế sau khi kiểm tra điều kiện"""
        # Tiến hành tạo dự án
        if not self.validate_inputs():
            return