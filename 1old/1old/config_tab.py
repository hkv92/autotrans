import requests
import os
import json
from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                           QLineEdit, QPushButton, QTextEdit, QGroupBox,
                           QMessageBox, QDialog, QDialogButtonBox, QSlider, QSpinBox,
                           QComboBox, QCheckBox)
from PyQt5.QtCore import Qt, pyqtSignal

# Import logger
from logger import get_logger

# Tạo class Dialog để hiển thị cửa sổ popup chỉnh sửa
class SystemMessageDialog(QDialog):
    def __init__(self, parent=None, title="Chỉnh sửa System Message", current_text=""):
        super().__init__(parent)
        self.setWindowTitle(title)
        self.resize(800, 600)  # Kích thước lớn hơn cho cửa sổ popup
        
        # Khởi tạo logger
        self.logger = get_logger()
        self.logger.debug(f"Mở dialog chỉnh sửa với title: {title}")
        
        # Layout chính
        layout = QVBoxLayout(self)
        
        # Tạo text edit lớn
        self.text_edit = QTextEdit()
        self.text_edit.setPlainText(current_text)
        layout.addWidget(self.text_edit)
        
        # Thêm các nút OK/Cancel
        button_box = QDialogButtonBox(QDialogButtonBox.Ok | QDialogButtonBox.Cancel)
        button_box.accepted.connect(self.accept)
        button_box.rejected.connect(self.reject)
        layout.addWidget(button_box)
    
    def get_text(self):
        return self.text_edit.toPlainText()

class ConfigTab(QWidget):
    # Tín hiệu để thông báo khi API key hoặc system message được cập nhật
    api_key_updated = pyqtSignal(str)
    system_message_updated = pyqtSignal(str)
    config_updated = pyqtSignal(dict)
    status_message = pyqtSignal(str, int)  # Thêm tín hiệu cho thông báo trạng thái
    
    def __init__(self, config=None):
        super().__init__()
        # Khởi tạo logger
        self.logger = get_logger()
        self.logger.info("Khởi tạo ConfigTab")
        
        # Thay đổi: Lưu trữ hai API key riêng biệt
        self.claude_api_key = ""
        self.openai_api_key = ""
        self.api_key = ""  # Vẫn giữ lại để tương thích
        
        self.system_message = ""
        self.system_message_parts = ["", "", ""]  # Khởi tạo mảng để lưu các phần system message
        self.role = "user"
        self.model = "claude-3-7-sonnet-20250219"
        self.max_tokens = 8192
        self.temperature = 1.0
        self.api_provider = "claude"  # Mặc định là Claude
        
        # Định nghĩa danh sách model với max tokens tương ứng
        self.model_max_tokens = {
            # OpenAI models
            "gpt-4.5-preview": 16384,
            "gpt-4-0125-preview": 8192,
            "o1-2024-12-17": 100000,
            "gpt-4-turbo": 4096,
            "gpt-4o-2024-11-20": 16384,
            "o3-mini-2025-01-31": 100000,
            "o1-mini": 65536,
            "gpt-3.5-turbo-0125": 4096,
            "gpt-4o-mini": 16384,
            # Claude models
            "claude-3-opus-20240229": 4096,
            "claude-3-7-sonnet-20250219": 8192,
            "claude-3-5-sonnet-20241022": 8192,
            "claude-3-5-haiku-20241022": 8192,
            "claude-3-haiku-20240307": 4096
        }
        
        # Định nghĩa model không hỗ trợ system message
        self.no_system_support_models = ["o1-mini"]
        
        # Nếu có config, cập nhật các giá trị
        if config:
            self.claude_api_key = config.get('claude_api_key', '')
            self.openai_api_key = config.get('openai_api_key', '')
            self.api_key = config.get('api_key', '')
            
            # Nếu chưa có claude_api_key nhưng có api_key và provider là claude, thì gán
            if not self.claude_api_key and self.api_key and config.get('api_provider', 'claude') == 'claude':
                self.claude_api_key = self.api_key
            
            # Nếu chưa có openai_api_key nhưng có api_key và provider là openai, thì gán
            if not self.openai_api_key and self.api_key and config.get('api_provider', 'claude') == 'openai':
                self.openai_api_key = self.api_key
            
            self.system_message = config.get('system_message', '')
            self.system_message_parts = config.get('system_message_parts', ["", "", ""])
            self.role = config.get('role', self.role)
            self.model = config.get('model', self.model)
            self.max_tokens = config.get('max_tokens', self.max_tokens)
            self.temperature = config.get('temperature', self.temperature)
            self.api_provider = config.get('api_provider', self.api_provider)
            
            self.logger.debug(f"Đã tải cấu hình: model={self.model}, role={self.role}, max_tokens={self.max_tokens}, temperature={self.temperature}, api_provider={self.api_provider}")
            self.logger.debug(f"System message có độ dài: {len(self.system_message)}")
        
        self.initUI()
    
    def initUI(self):
        """Khởi tạo giao diện tab log"""
        layout = QVBoxLayout(self)
        
        # Phần cấu hình AI (đổi tên từ Cấu hình Model)
        ai_group = QGroupBox("Cấu hình AI")
        ai_layout = QVBoxLayout(ai_group)
        
        # Đặt "Chọn AI", "Model", "Role" trên cùng một hàng và co giãn full theo tab
        ai_selection_layout = QHBoxLayout()
        
        # Chọn AI (đổi tên từ API Provider và đưa lên đầu)
        ai_label = QLabel("Chọn AI:")
        self.provider_combo = QComboBox()
        providers = ["Claude", "OpenAI"]
        self.provider_combo.addItems(providers)
        provider_index = 0 if self.api_provider == "claude" else 1
        self.provider_combo.setCurrentIndex(provider_index)
        self.provider_combo.currentTextChanged.connect(self.on_provider_changed)
        
        # Model dropdown
        model_label = QLabel("Model:")
        self.model_combo = QComboBox()
        
        # Hiển thị model phù hợp với provider
        self.update_model_list()
        
        model_index = self.model_combo.findText(self.model)
        if model_index >= 0:
            self.model_combo.setCurrentIndex(model_index)
        self.model_combo.currentTextChanged.connect(self.on_model_changed)
        
        # Role dropdown
        role_label = QLabel("Role:")
        self.role_combo = QComboBox()
        roles = ["user", "system"]
        self.role_combo.addItems(roles)
        role_index = 0 if self.role == "user" else 1
        self.role_combo.setCurrentIndex(role_index)
        self.role_combo.currentTextChanged.connect(self.on_role_changed)
        
        # Thêm các phần tử vào layout với co giãn phù hợp
        ai_selection_layout.addWidget(ai_label)
        ai_selection_layout.addWidget(self.provider_combo, 1)  # Provider combo co giãn nhiều hơn
        ai_selection_layout.addWidget(model_label)
        ai_selection_layout.addWidget(self.model_combo, 2)  # Model combo co giãn nhiều nhất 
        ai_selection_layout.addWidget(role_label)
        ai_selection_layout.addWidget(self.role_combo, 1)  # Role combo co giãn như provider
        
        ai_layout.addLayout(ai_selection_layout)
        
        # Max Tokens với thanh gạt và nút Reset cùng hàng
        max_tokens_layout = QHBoxLayout()
        max_tokens_label = QLabel("Max Tokens:")
        self.max_tokens_input = QSpinBox()
        self.max_tokens_input.setRange(1, 100000)
        self.max_tokens_input.setValue(self.max_tokens)
        self.max_tokens_input.setSingleStep(1024)
        self.max_tokens_input.valueChanged.connect(self.update_max_tokens)
        
        # Thanh gạt cho Max Tokens
        self.tokens_slider = QSlider(Qt.Horizontal)
        self.tokens_slider.setRange(1, self.model_max_tokens.get(self.model, 8192))
        self.tokens_slider.setValue(self.max_tokens)
        self.tokens_slider.valueChanged.connect(self.update_tokens_from_slider)
        
        # Nút Reset (đổi tên và di chuyển vào cùng hàng với thanh gạt)
        self.reset_tokens_button = QPushButton("Reset")
        self.reset_tokens_button.clicked.connect(self.reset_max_tokens)
        self.reset_tokens_button.setFixedWidth(80)  # Đặt độ rộng cố định cho nút
        
        # Thêm các widget vào layout
        max_tokens_layout.addWidget(max_tokens_label)
        max_tokens_layout.addWidget(self.max_tokens_input)
        max_tokens_layout.addWidget(self.tokens_slider, 1)  # Thanh gạt có độ co giãn
        max_tokens_layout.addWidget(self.reset_tokens_button)  # Nút Reset ở bên phải
        
        ai_layout.addLayout(max_tokens_layout)
        
        # Phần temperature đã bị loại bỏ
        # Đảm bảo temperature luôn là 1.0
        self.temperature = 1.0
        
        layout.addWidget(ai_group)
        
        # Phần API Key (di chuyển xuống dưới Cấu hình AI)
        api_group = QGroupBox("API Key")
        api_layout = QHBoxLayout(api_group)
        
        # Ô nhập API key và nút kiểm tra
        self.api_key_input = QLineEdit()
        self.api_key_input.setPlaceholderText("Nhập API key của bạn...")
        self.api_key_input.setEchoMode(QLineEdit.Password)
        self.api_key_input.setText(self.api_key)
        self.api_key_input.textChanged.connect(self.update_api_key)  # Cập nhật API key khi text thay đổi

        self.test_api_button = QPushButton("Kiểm tra")
        self.test_api_button.setFixedWidth(100)  # Giảm độ rộng của nút
        self.test_api_button.clicked.connect(self.test_api_key)

        api_layout.addWidget(self.api_key_input, 4)  # Tăng tỷ lệ co giãn cho API key input
        api_layout.addWidget(self.test_api_button)  # Không cần stretch nữa vì đã có setFixedWidth

        layout.addWidget(api_group)
        
        # Phần System Message
        self.system_group = QGroupBox("System Instructions")
        system_layout = QVBoxLayout(self.system_group)
        
        # Container cho phần 1
        part1_container = QHBoxLayout()
        # Ô nhập system message 1
        self.system_message_input1 = QTextEdit()
        self.system_message_input1.setPlaceholderText("Nhập phần 1 của system message...")
        self.system_message_input1.setMaximumHeight(100)
        part1_container.addWidget(self.system_message_input1)
        
        # Nút mở rộng cho phần 1
        self.expand_button1 = QPushButton("Mở rộng")
        self.expand_button1.setFixedWidth(80)
        self.expand_button1.clicked.connect(lambda: self.open_edit_dialog(1))
        part1_container.addWidget(self.expand_button1)
        system_layout.addLayout(part1_container)
        
        # Container cho phần 2
        part2_container = QHBoxLayout()
        # Ô nhập system message 2
        self.system_message_input2 = QTextEdit()
        self.system_message_input2.setPlaceholderText("Nhập phần 2 của system message (tùy chọn)...")
        self.system_message_input2.setMaximumHeight(100)
        part2_container.addWidget(self.system_message_input2)
        
        # Nút mở rộng cho phần 2
        self.expand_button2 = QPushButton("Mở rộng")
        self.expand_button2.setFixedWidth(80)
        self.expand_button2.clicked.connect(lambda: self.open_edit_dialog(2))
        part2_container.addWidget(self.expand_button2)
        system_layout.addLayout(part2_container)
        
        # Container cho phần 3
        part3_container = QHBoxLayout()
        # Ô nhập system message 3
        self.system_message_input3 = QTextEdit()
        self.system_message_input3.setPlaceholderText("Nhập phần 3 của system message (tùy chọn)...")
        self.system_message_input3.setMaximumHeight(100)
        part3_container.addWidget(self.system_message_input3)
        
        # Nút mở rộng cho phần 3
        self.expand_button3 = QPushButton("Mở rộng")
        self.expand_button3.setFixedWidth(80)
        self.expand_button3.clicked.connect(lambda: self.open_edit_dialog(3))
        part3_container.addWidget(self.expand_button3)
        system_layout.addLayout(part3_container)
        
        # Nút lưu system message và Reset
        save_system_layout = QHBoxLayout()
        
        # Thêm nút Reset
        self.reset_system_button = QPushButton("Reset")
        self.reset_system_button.clicked.connect(self.reset_config)
        save_system_layout.addWidget(self.reset_system_button)
        
        # Nút lưu system message
        self.save_system_button = QPushButton("Lưu System Instructions")
        self.save_system_button.clicked.connect(self.save_system_message)
        save_system_layout.addWidget(self.save_system_button, 1)
        
        # Thêm tất cả vào layout
        system_layout.addLayout(save_system_layout)
        
        layout.addWidget(self.system_group)
        layout.addStretch()
        
        # Thiết lập các giá trị ban đầu từ config
        system_message_parts = getattr(self, 'system_message_parts', ["", "", ""])
        if isinstance(system_message_parts, list) and len(system_message_parts) >= 3:
            if system_message_parts[0]:
                self.system_message_input1.setPlainText(system_message_parts[0])
            if system_message_parts[1]:
                self.system_message_input2.setPlainText(system_message_parts[1])
            if system_message_parts[2]:
                self.system_message_input3.setPlainText(system_message_parts[2])
                
        # Cập nhật system group title
        if self.api_provider == "claude":
            self.system_group.setTitle("System Message")
        else:
            self.system_group.setTitle("System Instructions")
            
        # Kiểm tra và vô hiệu hóa System Message nếu model không hỗ trợ
        self.update_system_message_availability()
                
        self.logger.debug("Đã khởi tạo UI cho ConfigTab")
    
    def update_model_list(self):
        """Cập nhật danh sách model theo provider"""
        self.model_combo.clear()
        
        if self.api_provider == "claude":
            models = [
                "claude-3-opus-20240229",
                "claude-3-7-sonnet-20250219",
                "claude-3-5-sonnet-20241022", 
                "claude-3-5-haiku-20241022",
                "claude-3-haiku-20240307"
            ]
        else:  # OpenAI
            models = [
                "gpt-4.5-preview",
                "gpt-4-0125-preview",
                "o1-2024-12-17",
                "gpt-4-turbo",
                "gpt-4o-2024-11-20",
                "o3-mini-2025-01-31",
                "o1-mini",
                "gpt-3.5-turbo-0125",
                "gpt-4o-mini"
            ]
            
        self.model_combo.addItems(models)
        
        # Chọn model phù hợp với provider
        if self.api_provider == "claude" and not self.model.startswith("claude"):
            self.model = "claude-3-7-sonnet-20250219"
        elif self.api_provider == "openai" and not (self.model.startswith("gpt") or self.model.startswith("o")):
            self.model = "gpt-4.5-preview"
            
        model_index = self.model_combo.findText(self.model)
        if model_index >= 0:
            self.model_combo.setCurrentIndex(model_index)
            
    def update_system_message_availability(self):
        """Vô hiệu hóa System Message nếu model hiện tại không hỗ trợ"""
        is_system_supported = True
        
        # Kiểm tra xem model hiện tại có hỗ trợ system message không
        if self.model in self.no_system_support_models:
            is_system_supported = False
        
        # Nếu model không hỗ trợ system message, vô hiệu hóa role system
        if not is_system_supported:
            # Nếu role hiện tại là system, đổi về user
            if self.role == "system":
                self.role = "user"
                self.role_combo.setCurrentIndex(0)  # 0 là vị trí của "user"
            
            # Vô hiệu hóa lựa chọn "system" trong combo box
            self.role_combo.model().item(1).setEnabled(False)  # 1 là vị trí của "system"
            
            # Cập nhật thông báo trong system group
            self.system_group.setTitle("System Instructions (không hỗ trợ cho model hiện tại)")
        else:
            # Nếu model hỗ trợ, bật lại lựa chọn "system"
            self.role_combo.model().item(1).setEnabled(True)
            
            # Cập nhật lại title tùy theo provider
            if self.api_provider == "claude":
                self.system_group.setTitle("System Message")
            else:
                self.system_group.setTitle("System Instructions")
            
    def on_provider_changed(self, provider):
        """Được gọi khi provider thay đổi"""
        self.api_provider = provider.lower()
        self.logger.info(f"Đã chọn API provider: {provider}")
        
        # Thay đổi: Cập nhật API key hiển thị dựa trên provider
        if self.api_provider == "claude":
            self.api_key = self.claude_api_key
            self.api_key_input.setText(self.claude_api_key)
        else:  # openai
            self.api_key = self.openai_api_key
            self.api_key_input.setText(self.openai_api_key)
        
        # Cập nhật danh sách model
        self.update_model_list()
        
        # Cập nhật system group title
        if self.api_provider == "claude":
            self.system_group.setTitle("System Message")
        else:
            self.system_group.setTitle("System Instructions")
            
        # Kiểm tra và vô hiệu hóa System Message nếu model không hỗ trợ
        self.update_system_message_availability()
            
        # Phát tín hiệu config_updated
        config = {
            'api_provider': self.api_provider,
            'model': self.model_combo.currentText(),
            'api_key': self.api_key  # Gửi API key hiện tại
        }
        self.config_updated.emit(config)
    
    def reset_max_tokens(self):
        """Reset max tokens về giá trị mặc định của model hiện tại"""
        current_model = self.model_combo.currentText()
        if current_model in self.model_max_tokens:
            default_tokens = self.model_max_tokens[current_model]
            self.max_tokens_input.setValue(default_tokens)
            self.logger.debug(f"Đã reset max_tokens cho model {current_model} về {default_tokens}")
            self.status_message.emit(f"Đã reset max tokens cho {current_model} về {default_tokens}", 3000)
    
    def update_max_tokens(self, value):
        """Được gọi khi max_tokens thay đổi"""
        self.max_tokens = value
        self.tokens_slider.setValue(value)  # Cập nhật giá trị trên thanh gạt
        self.logger.debug(f"Cập nhật max_tokens: {value}")
        
        # Phát tín hiệu config_updated
        config = {
            'max_tokens': value,
            'temperature': self.temperature,
            'role': self.role,
            'model': self.model,
            'system_message': self.system_message,
            'api_provider': self.api_provider
        }
        self.config_updated.emit(config)
    
    def update_tokens_from_slider(self, value):
        """Cập nhật giá trị max tokens từ thanh gạt"""
        self.max_tokens = value
        self.max_tokens_input.setValue(value)  # Cập nhật giá trị trong spin box
        
        # Phát tín hiệu config_updated
        config = {
            'max_tokens': value,
            'temperature': self.temperature,
            'role': self.role,
            'model': self.model,
            'system_message': self.system_message,
            'api_provider': self.api_provider
        }
        self.config_updated.emit(config)
    
    def update_temperature(self, value=None):
        """Được gọi khi temperature thay đổi - Luôn đặt về 1.0"""
        # Luôn gán temperature = 1.0 bất kể input là gì
        self.temperature = 1.0
        
        # Phát tín hiệu config_updated
        config = {
            'max_tokens': self.max_tokens,
            'temperature': self.temperature,
            'role': self.role,
            'model': self.model,
            'system_message': self.system_message,
            'api_provider': self.api_provider
        }
        self.config_updated.emit(config)
    
    def open_edit_dialog(self, part_number):
        """Mở cửa sổ popup để chỉnh sửa system message"""
        if part_number == 1:
            text = self.system_message_input1.toPlainText()
            title = "Chỉnh sửa System Instructions - Phần 1"
        elif part_number == 2:
            text = self.system_message_input2.toPlainText()
            title = "Chỉnh sửa System Instructions - Phần 2"
        else:
            text = self.system_message_input3.toPlainText()
            title = "Chỉnh sửa System Instructions - Phần 3"
        
        self.logger.debug(f"Mở dialog chỉnh sửa phần {part_number} của system message")    
        dialog = SystemMessageDialog(self, title, text)
        result = dialog.exec_()
        
        if result == QDialog.Accepted:
            new_text = dialog.get_text()
            self.logger.debug(f"Đã chỉnh sửa phần {part_number} của system message")
            if part_number == 1:
                self.system_message_input1.setPlainText(new_text)
            elif part_number == 2:
                self.system_message_input2.setPlainText(new_text)
            else:
                self.system_message_input3.setPlainText(new_text)
    
    def on_role_changed(self, role):
        """Được gọi khi role thay đổi"""
        self.role = role
        self.logger.info(f"Đã chuyển role thành: {self.role}")
        
        # Phát tín hiệu config_updated
        config = {
            'role': self.role,
            'model': self.model,
            'system_message': self.system_message,
            'max_tokens': self.max_tokens,
            'temperature': self.temperature,
            'api_provider': self.api_provider
        }
        self.config_updated.emit(config)
    
    def on_model_changed(self, model):
        """Được gọi khi model thay đổi"""
        self.model = model
        self.logger.info(f"Đã chọn model: {model}")
        
        # Cập nhật max tokens dựa trên model được chọn
        if model in self.model_max_tokens:
            default_tokens = self.model_max_tokens[model]
            self.max_tokens = default_tokens
            self.max_tokens_input.setValue(default_tokens)
            
            # Cập nhật phạm vi thanh gạt max tokens
            self.tokens_slider.setRange(1, default_tokens)
            self.tokens_slider.setValue(default_tokens)
            
            self.logger.debug(f"Đã cập nhật max_tokens cho model {model} thành {default_tokens}")
        
        # Kiểm tra và vô hiệu hóa System Message nếu model không hỗ trợ
        self.update_system_message_availability()
        
        # Phát tín hiệu config_updated
        config = {
            'role': self.role,
            'model': model,
            'system_message': self.system_message,
            'max_tokens': self.max_tokens,
            'temperature': self.temperature,
            'api_provider': self.api_provider
        }
        self.config_updated.emit(config)
    
    def update_api_key(self):
        """Cập nhật API key mỗi khi người dùng thay đổi nội dung"""
        new_api_key = self.api_key_input.text()
        
        # Thay đổi: Lưu API key vào biến tương ứng với provider hiện tại
        if self.api_provider == "claude":
            self.claude_api_key = new_api_key
        else:  # openai
            self.openai_api_key = new_api_key
        
        # Cập nhật biến api_key chung để tương thích với code khác
        self.api_key = new_api_key
        self.logger.debug(f"Đã cập nhật API key cho {self.api_provider}")
        
        # Phát tín hiệu để cập nhật API key cho tab project
        self.api_key_updated.emit(self.api_key)
        
        # Phát tín hiệu config_updated
        config = {
            'api_key': self.api_key,
            'claude_api_key': self.claude_api_key,
            'openai_api_key': self.openai_api_key,
            'role': self.role,
            'model': self.model,
            'system_message': self.system_message,
            'max_tokens': self.max_tokens,
            'temperature': self.temperature,
            'api_provider': self.api_provider
        }
        self.config_updated.emit(config)
    
    def test_api_key(self):
        """Kiểm tra tính hợp lệ của API key"""
        # Lấy API key từ ô nhập
        api_key_input = self.api_key_input.text()
        
        if not api_key_input:
            self.logger.warning("API key trống khi thử kiểm tra")
            QMessageBox.warning(self, "Cảnh báo", "Vui lòng nhập API Key!")
            return
        
        try:
            if self.api_provider == "claude":
                # Kiểm tra Claude API key
                headers = {
                    "x-api-key": api_key_input,
                    "anthropic-version": "2023-06-01",
                    "content-type": "application/json"
                }
                
                self.logger.info("Đang kiểm tra Claude API key...")
                response = requests.get(
                    "https://api.anthropic.com/v1/models",
                    headers=headers
                )
            else:
                # Kiểm tra OpenAI API key
                headers = {
                    "Authorization": f"Bearer {api_key_input}",
                    "Content-Type": "application/json"
                }
                
                self.logger.info("Đang kiểm tra OpenAI API key...")
                response = requests.get(
                    "https://api.openai.com/v1/models",
                    headers=headers
                )
            
            if response.status_code == 200:
                # Lưu API key nếu hợp lệ
                if self.api_provider == "claude":
                    self.claude_api_key = api_key_input
                else:
                    self.openai_api_key = api_key_input
                
                self.api_key = api_key_input
                self.api_key_updated.emit(self.api_key)
                self.logger.info(f"{self.api_provider.upper()} API key hợp lệ")
                
                # Phát tín hiệu config_updated
                config = {
                    'api_key': self.api_key,
                    'claude_api_key': self.claude_api_key,
                    'openai_api_key': self.openai_api_key,
                    'role': self.role,
                    'model': self.model,
                    'system_message': self.system_message,
                    'max_tokens': self.max_tokens,
                    'temperature': self.temperature,
                    'api_provider': self.api_provider
                }
                self.config_updated.emit(config)
                
                # Hiển thị thông báo trong thanh trạng thái
                self.status_message.emit(f"{self.api_provider.upper()} API Key hợp lệ và đã được lưu!", 3000)
            else:
                self.logger.warning(f"API key không hợp lệ, mã lỗi: {response.status_code}")
                QMessageBox.warning(self, "Lỗi", f"API Key không hợp lệ! Mã lỗi: {response.status_code}")
        
        except Exception as e:
            self.logger.error(f"Lỗi khi kiểm tra API key: {str(e)}")
            QMessageBox.critical(self, "Lỗi", f"Lỗi kết nối: {str(e)}")
    
    def save_system_message(self):
        """Lưu system message từ cả 3 ô input và phát tín hiệu để cập nhật cho tab project"""
        # Lấy nội dung từ 3 ô input
        system_message1 = self.system_message_input1.toPlainText().strip()
        system_message2 = self.system_message_input2.toPlainText().strip()
        system_message3 = self.system_message_input3.toPlainText().strip()
        
        # Lưu các phần riêng lẻ
        self.system_message_parts = [system_message1, system_message2, system_message3]
        
        # Kết hợp tất cả các phần, thêm khoảng trắng nếu cần
        combined_message = system_message1
        
        if system_message2:
            if combined_message:
                combined_message += "\n\n" + system_message2
            else:
                combined_message = system_message2
                
        if system_message3:
            if combined_message:
                combined_message += "\n\n" + system_message3
            else:
                combined_message = system_message3
        
        # Cập nhật system message
        self.system_message = combined_message
        
        # Log thông tin
        self.logger.info(f"Đã lưu system message (độ dài: {len(self.system_message)} ký tự)")
        
        # Phát tín hiệu để hiển thị thông báo trên thanh trạng thái
        if combined_message:
            self.status_message.emit("System Instructions đã được lưu!", 3000)
        else:
            self.status_message.emit("System Instructions trống!", 3000)
        
        # Phát tín hiệu để cập nhật system message cho tab project
        self.system_message_updated.emit(self.system_message)
        
        # Phát tín hiệu config_updated
        config = {
            'system_message': self.system_message,
            'system_message_parts': self.system_message_parts,
            'role': self.role,
            'model': self.model,
            'max_tokens': self.max_tokens,
            'temperature': self.temperature,
            'api_provider': self.api_provider
        }
        self.config_updated.emit(config)
        
    def reset_config(self):
        """Reset cấu hình về mặc định"""
        # Hiển thị hộp thoại xác nhận
        reply = QMessageBox.question(self, 'Xác nhận', 
                                    'Bạn có chắc chắn muốn đặt lại tất cả cài đặt về mặc định không?',
                                    QMessageBox.Yes | QMessageBox.No, QMessageBox.No)
        
        if reply == QMessageBox.Yes:
            # Reset các giá trị system message
            self.system_message = ""
            self.system_message_parts = ["", "", ""]
            self.system_message_input1.clear()
            self.system_message_input2.clear()
            self.system_message_input3.clear()
            
            # Reset API key
            self.claude_api_key = ""
            self.openai_api_key = ""
            self.api_key = ""
            self.api_key_input.clear()
            
            # Reset các cài đặt khác về mặc định
            self.role = "user"
            self.role_combo.setCurrentIndex(0)
            
            self.model = "claude-3-7-sonnet-20250219"
            self.update_model_list()  # Cập nhật danh sách model
            
            self.max_tokens = 8192
            self.max_tokens_input.setValue(self.max_tokens)
            
            self.temperature = 1.0  # Luôn giữ temperature = 1.0
            
            self.api_provider = "claude"
            self.provider_combo.setCurrentIndex(0)
            
            # Xóa file cấu hình
            try:
                config_file = os.path.join(os.path.expanduser('~'), '.autovideo_config.json')
                if os.path.exists(config_file):
                    os.remove(config_file)
                    self.logger.info("Đã xóa file cấu hình")
            except Exception as e:
                self.logger.error(f"Lỗi khi xóa file cấu hình: {str(e)}")
            
            # Phát tín hiệu config_updated để cập nhật tất cả các tab
            config = {
                'api_key': self.api_key,
                'claude_api_key': self.claude_api_key,
                'openai_api_key': self.openai_api_key,
                'system_message': self.system_message,
                'system_message_parts': self.system_message_parts,
                'role': self.role,
                'model': self.model,
                'max_tokens': self.max_tokens,
                'temperature': self.temperature,
                'api_provider': self.api_provider
            }
            self.config_updated.emit(config)
            
            # Phát tín hiệu system_message_updated và api_key_updated
            self.system_message_updated.emit(self.system_message)
            self.api_key_updated.emit(self.api_key)
            
            # Hiển thị thông báo thành công
            self.status_message.emit("Đã đặt lại tất cả cài đặt về mặc định", 3000)
            self.logger.info("Đã đặt lại tất cả cài đặt về mặc định")

    def save_config(self):
        """Lưu cấu hình vào file"""
        try:
            config = self.get_config()
            
            # Đường dẫn file cấu hình
            config_file = os.path.join(os.path.expanduser('~'), '.autovideo_config.json')
            
            # Ghi file cấu hình
            with open(config_file, 'w', encoding='utf-8') as f:
                json.dump(config, f, ensure_ascii=False, indent=2)
                
            self.logger.info(f"Đã lưu cấu hình vào: {config_file}")
            self.status_message.emit("Đã lưu cấu hình", 3000)
            return True
        except Exception as e:
            self.logger.error(f"Lỗi khi lưu cấu hình: {str(e)}")
            self.status_message.emit(f"Lỗi khi lưu cấu hình: {str(e)}", 5000)
            return False