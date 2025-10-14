import requests
import json
import sseclient  # Cần cài đặt: pip install sseclient-py
from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QLabel, 
                           QTextEdit, QPushButton, QComboBox, QMessageBox, QApplication)
from PyQt5.QtCore import QCoreApplication, pyqtSignal, Qt
from PyQt5.QtGui import QTextCursor

class ChatTab(QWidget):
    # Thêm các tín hiệu
    config_updated = pyqtSignal(dict)
    status_message = pyqtSignal(str, int)  # Thêm tín hiệu hiển thị thông báo
    
    def __init__(self, config=None):
        super().__init__()
        # Khởi tạo logger
        from logger import get_logger
        self.logger = get_logger()
        self.logger.info("Khởi tạo ChatTab")
        
        # Khởi tạo biến
        self.api_key = ""
        self.claude_api_key = ""
        self.openai_api_key = ""
        self.model = "claude-3-7-sonnet-20250219"
        self.role = "user"
        self.system_message = ""
        self.max_tokens = 8192  # Giá trị mặc định
        self.temperature = 1.0   # Giá trị mặc định
        self.api_provider = "claude"  # Mặc định là Claude
        self.messages = []
        
        # Định nghĩa danh sách model sử dụng max_completion_tokens thay vì max_tokens
        self.completion_tokens_models = ["o3-mini-2025-01-31", "o1-2024-12-17", "o1-mini"]
        
        # Định nghĩa model không hỗ trợ system message
        self.no_system_support_models = ["o1-mini"]
        
        # Biến để theo dõi việc stream
        self.is_streaming = False
        self.current_stream_client = None
        
        # Nếu có config, cập nhật các giá trị
        if config:
            self.api_key = config.get('api_key', '')
            self.claude_api_key = config.get('claude_api_key', '')
            self.openai_api_key = config.get('openai_api_key', '')
            self.model = config.get('model', self.model)
            self.role = config.get('role', self.role)
            self.system_message = config.get('system_message', '')
            self.max_tokens = config.get('max_tokens', self.max_tokens)
            self.temperature = config.get('temperature', self.temperature)
            self.api_provider = config.get('api_provider', self.api_provider)
            
            # Nếu api_key không được đặt nhưng có claude_api_key/openai_api_key
            if not self.api_key:
                if self.api_provider == "claude" and self.claude_api_key:
                    self.api_key = self.claude_api_key
                elif self.api_provider == "openai" and self.openai_api_key:
                    self.api_key = self.openai_api_key
            
            self.logger.debug(f"Đã tải cấu hình: model={self.model}, role={self.role}, api_provider={self.api_provider}")
        
        self.initUI()
    
    def initUI(self):
        layout = QVBoxLayout(self)
        
        # Phần hiển thị trò chuyện
        self.chat_display = QTextEdit()
        self.chat_display.setReadOnly(True)
        layout.addWidget(self.chat_display)
        
        # Layout cho tin nhắn
        message_input_layout = QVBoxLayout()
        
        self.message_input = QTextEdit()
        self.message_input.setPlaceholderText("Nhập tin nhắn của bạn...")
        self.message_input.setMaximumHeight(100)
        message_input_layout.addWidget(self.message_input)
        
        # Layout cho các nút
        button_layout = QHBoxLayout()
        
        # Nút "Xóa trò chuyện" bên trái
        self.clear_button = QPushButton("Xóa trò chuyện")
        self.clear_button.clicked.connect(self.clear_chat)
        
        # Nút "Dán" bên cạnh nút "Xóa trò chuyện"
        self.paste_button = QPushButton("Dán")
        self.paste_button.clicked.connect(self.paste_text)
        
        # Nút "Dừng" ở giữa
        self.stop_button = QPushButton("Dừng")
        self.stop_button.clicked.connect(self.stop_streaming)
        self.stop_button.setEnabled(False)  # Ban đầu disable nút dừng
        
        # Nút "Gửi" bên phải
        self.send_button = QPushButton("Gửi")
        self.send_button.clicked.connect(self.send_message)
        
        # Thêm các nút vào layout ngang
        button_layout.addWidget(self.clear_button)
        button_layout.addWidget(self.paste_button)
        button_layout.addWidget(self.stop_button)
        button_layout.addWidget(self.send_button)
        
        # Thêm layout nút vào layout nhập tin
        message_input_layout.addLayout(button_layout)
        
        # Thêm layout nhập tin vào layout chính
        layout.addLayout(message_input_layout)
        
        self.logger.info("Đã khởi tạo UI cho ChatTab")
    
    def paste_text(self):
        """Dán nội dung từ clipboard vào ô nhập tin nhắn"""
        clipboard = QApplication.clipboard()
        clipboard_text = clipboard.text()
        
        if clipboard_text:
            # Lấy vị trí con trỏ hiện tại
            cursor = self.message_input.textCursor()
            
            # Chèn văn bản vào vị trí con trỏ
            cursor.insertText(clipboard_text)
            
            # Phát tín hiệu thông báo thành công
            self.status_message.emit("Đã dán nội dung vào ô nhập!", 3000)
        else:
            # Phát tín hiệu thông báo không có nội dung để dán
            self.status_message.emit("Không có nội dung để dán!", 3000)
    
    def stop_streaming(self):
        """Dừng streaming đang diễn ra"""
        if self.is_streaming and self.current_stream_client:
            # Đóng kết nối stream
            self.current_stream_client.close()
            
            # Xóa phần tiêu đề AI (không còn dòng "Đang chờ phản hồi...")
            current_html = self.chat_display.toHtml()
            ai_name = "Claude" if self.api_provider == "claude" else "OpenAI"
            self.chat_display.setHtml(current_html.replace(f"<b>{ai_name}:</b><br>", ""))
            
            # Thêm thông báo đã dừng
            self.chat_display.insertHtml("<span style='color:red'><i>Đã dừng stream.</i></span><br>")
            
            # Reset trạng thái
            self.is_streaming = False
            self.stop_button.setEnabled(False)
            self.current_stream_client = None
    
    def update_config(self, config):
        """Cập nhật cấu hình từ ConfigTab"""
        changes = []
        
        # Cập nhật API provider
        if 'api_provider' in config:
            provider = config['api_provider']
            old_provider = self.api_provider
            self.api_provider = provider
            
            # Cập nhật API key tương ứng với provider
            if old_provider != provider:
                if provider == 'claude' and 'claude_api_key' in config:
                    self.api_key = config['claude_api_key']
                elif provider == 'openai' and 'openai_api_key' in config:
                    self.api_key = config['openai_api_key']
                    
            changes.append('api_provider')
        
        # Cập nhật model
        if 'model' in config:
            model = config['model']
            if model != self.model:
                self.model = model
                changes.append('model')
        
        # Cập nhật role
        if 'role' in config:
            role = config['role']
            if role != self.role:
                self.role = role
                changes.append('role')
        
        # Cập nhật max_tokens
        if 'max_tokens' in config and config['max_tokens'] != self.max_tokens:
            self.max_tokens = config['max_tokens']
            changes.append('max_tokens')
        
        # Cập nhật temperature
        if 'temperature' in config and config['temperature'] != self.temperature:
            self.temperature = config['temperature']
            changes.append('temperature')
            
        # Cập nhật system_message
        if 'system_message' in config:
            self.system_message = config['system_message']
            changes.append('system_message')
            
        # Cập nhật API keys
        if 'api_key' in config and config['api_key'] != self.api_key:
            self.api_key = config['api_key']
            changes.append('api_key')
            
        if 'claude_api_key' in config and config['claude_api_key'] != self.claude_api_key:
            self.claude_api_key = config['claude_api_key']
            if self.api_provider == 'claude':
                self.api_key = config['claude_api_key']
            changes.append('claude_api_key')
            
        if 'openai_api_key' in config and config['openai_api_key'] != self.openai_api_key:
            self.openai_api_key = config['openai_api_key']
            if self.api_provider == 'openai':
                self.api_key = config['openai_api_key']
            changes.append('openai_api_key')
        
        if changes:
            self.logger.debug(f"ChatTab đã cập nhật từ cấu hình: {', '.join(changes)}")
    
    def append_user_message(self, message):
        """Thêm tin nhắn của người dùng vào chat"""
        # Chuyển đến cuối văn bản
        self.chat_display.moveCursor(QTextCursor.End)
        
        # Nếu cần, thêm dấu xuống dòng giữa tin nhắn
        if self.chat_display.toPlainText().strip():
            self.chat_display.insertHtml("<br>")
        
        # Thêm phần "Bạn:" với phong cách đậm
        self.chat_display.insertHtml("<b>Bạn:</b><br>")
        
        # Thêm nội dung tin nhắn với định dạng xuống dòng được giữ nguyên
        formatted_message = message.replace('\n', '<br>')
        self.chat_display.insertHtml(f"{formatted_message}<br>")
        
        # Cuộn xuống cuối
        self.chat_display.moveCursor(QTextCursor.End)
        QCoreApplication.processEvents()

    def append_ai_waiting_message(self):
        """Thêm tiêu đề AI"""
        # Chuyển đến cuối văn bản
        self.chat_display.moveCursor(QTextCursor.End)
        
        # Thêm tiêu đề AI
        ai_name = "Claude" if self.api_provider == "claude" else "OpenAI"
        self.chat_display.insertHtml(f"<b>{ai_name}:</b><br>")
        
        # Cuộn xuống cuối
        self.chat_display.moveCursor(QTextCursor.End)
        QCoreApplication.processEvents()
        
    def send_message(self):
        """Gửi tin nhắn đến API"""
        if not self.api_key:
            QMessageBox.warning(self, "Cảnh báo", "Vui lòng cấu hình API Key trước!")
            return
        
        message = self.message_input.toPlainText().strip()
        if not message:
            return
        
        # Thêm tin nhắn của người dùng vào danh sách tin nhắn
        self.messages.append({"role": "user", "content": message})
        
        # Hiển thị tin nhắn của người dùng trong chat
        self.append_user_message(message)
        
        # Xóa nội dung input
        self.message_input.clear()
        
        # Thêm thông báo đang đợi phản hồi
        self.append_ai_waiting_message()
        
        # Cập nhật trạng thái streaming
        self.is_streaming = True
        self.stop_button.setEnabled(True)
        
        # Gửi tin nhắn đến API tương ứng
        if self.api_provider == "claude":
            self.send_to_claude(message)
        else:
            self.send_to_openai(message)
    
    def send_to_claude(self, message):
        """Gửi tin nhắn đến Claude API"""
        try:
            # Chuẩn bị dữ liệu yêu cầu
            data = {
                "model": self.model,
                "max_tokens": self.max_tokens,
                "temperature": self.temperature,
                "messages": self.messages,
                "stream": True  # Bật streaming
            }
            
            # Thêm system message CHỈ khi role là "system"
            if self.role == 'system' and self.system_message:
                data["system"] = self.system_message
            
            # Gửi yêu cầu đến API
            headers = {
                "x-api-key": self.api_key,
                "anthropic-version": "2023-06-01",
                "content-type": "application/json"
            }
            
            # Sử dụng stream=True trong requests để nhận dữ liệu theo luồng
            response = requests.post(
                "https://api.anthropic.com/v1/messages",
                headers=headers,
                json=data,
                stream=True
            )
            
            # Lưu client stream để có thể dừng sau này
            self.current_stream_client = sseclient.SSEClient(response)
            
            # Xử lý phản hồi stream
            if response.status_code == 200:
                # Biến này sẽ lưu toàn bộ phản hồi
                complete_response = ""
                accumulated_content = ""
                
                for event in self.current_stream_client.events():
                    # Kiểm tra xem có còn streaming không
                    if not self.is_streaming:
                        break
                    
                    if event.event == "content_block_delta":
                        # Nhận delta nội dung
                        data = json.loads(event.data)
                        if data["delta"]["type"] == "text_delta":
                            # Lấy đoạn văn bản mới
                            text_chunk = data["delta"]["text"]
                            complete_response += text_chunk
                            
                            # Tích lũy nội dung
                            accumulated_content += text_chunk
                            
                            # Hiển thị sau một lượng ký tự nhất định hoặc khi gặp ký tự xuống dòng
                            if len(accumulated_content) > 50 or '\n' in accumulated_content:
                                # Xử lý dấu cách và xuống dòng
                                html_content = accumulated_content.replace('\n', '<br>')
                                
                                # Hiển thị nội dung đã tích lũy
                                self.chat_display.insertHtml(html_content)
                                self.chat_display.moveCursor(QTextCursor.End)
                                QCoreApplication.processEvents()
                                
                                # Reset biến tích lũy
                                accumulated_content = ""
                
                # Hiển thị nội dung còn lại trong biến tích lũy (nếu có)
                if accumulated_content:
                    html_content = accumulated_content.replace('\n', '<br>')
                    self.chat_display.insertHtml(html_content)
                    self.chat_display.moveCursor(QTextCursor.End)
                    QCoreApplication.processEvents()
                
                # Thêm phản hồi vào danh sách tin nhắn
                self.messages.append({"role": "assistant", "content": complete_response})
                
                # Cuộn xuống cuối cùng
                self.chat_display.moveCursor(QTextCursor.End)
                QCoreApplication.processEvents()
                
                # Reset trạng thái streaming
                self.is_streaming = False
                self.stop_button.setEnabled(False)
                self.current_stream_client = None
                
                # Log thông báo
                self.logger.info("Đã nhận phản hồi từ Claude API")
            
            else:
                error_message = f"Lỗi Claude API: {response.status_code}"
                try:
                    error_data = response.json()
                    if "error" in error_data and "message" in error_data["error"]:
                        error_message += f" - {error_data['error']['message']}"
                except:
                    pass
                
                # Hiển thị thông báo lỗi
                self.chat_display.insertHtml(f"<span style='color:red'><b>Lỗi:</b> {error_message}</span><br>")
                
                # Reset trạng thái streaming
                self.is_streaming = False
                self.stop_button.setEnabled(False)
                self.current_stream_client = None
                
                # Log lỗi
                self.logger.error(error_message)
                
        except Exception as e:
            # Hiển thị thông báo lỗi
            self.chat_display.insertHtml(f"<span style='color:red'><b>Lỗi kết nối:</b> {str(e)}</span><br>")
            
            # Reset trạng thái streaming
            self.is_streaming = False
            self.stop_button.setEnabled(False)
            self.current_stream_client = None
            
            # Log lỗi
            self.logger.error(f"Lỗi khi gửi tin nhắn đến Claude API: {str(e)}")
    
    def send_to_openai(self, message):
        """Gửi tin nhắn đến OpenAI API"""
        try:
            # Chuẩn bị dữ liệu yêu cầu
            messages = []
            
            # Thêm system message CHỈ khi role là "system" và model hỗ trợ
            if self.role == 'system' and self.system_message and self.model not in self.no_system_support_models:
                messages.append({
                    "role": "system",
                    "content": self.system_message
                })
            
            # Thêm các tin nhắn từ lịch sử
            for msg in self.messages:
                messages.append(msg)
            
            data = {
                "model": self.model,
                "messages": messages,
                "temperature": self.temperature,
                "stream": True  # Bật streaming
            }
            
            # Thêm tham số max_tokens phù hợp với model
            if self.model in self.completion_tokens_models:
                data["max_completion_tokens"] = self.max_tokens
            else:
                data["max_tokens"] = self.max_tokens
            
            # Gửi yêu cầu đến API
            headers = {
                "Authorization": f"Bearer {self.api_key}",
                "Content-Type": "application/json"
            }
            
            # Sử dụng stream=True trong requests để nhận dữ liệu theo luồng
            response = requests.post(
                "https://api.openai.com/v1/chat/completions",
                headers=headers,
                json=data,
                stream=True
            )
            
            # Lưu response để có thể dừng sau này
            self.current_stream_client = response
            
            # Xử lý phản hồi stream
            if response.status_code == 200:
                # Biến này sẽ lưu toàn bộ phản hồi
                complete_response = ""
                accumulated_content = ""
                
                for line in response.iter_lines():
                    # Kiểm tra xem có còn streaming không
                    if not self.is_streaming:
                        break
                    
                    if line:
                        # Bỏ qua dòng bắt đầu bằng "data: [DONE]"
                        line_text = line.decode('utf-8')
                        if line_text == "data: [DONE]":
                            continue
                        
                        # Chỉ xử lý các dòng bắt đầu bằng "data: "
                        if line_text.startswith('data: '):
                            try:
                                json_data = json.loads(line_text[6:])  # Bỏ qua "data: "
                                
                                # Lấy đoạn văn bản trong phản hồi
                                if "choices" in json_data and len(json_data["choices"]) > 0:
                                    delta = json_data["choices"][0].get("delta", {})
                                    if "content" in delta:
                                        text_chunk = delta["content"]
                                        complete_response += text_chunk
                                        
                                        # Tích lũy nội dung
                                        accumulated_content += text_chunk
                                        
                                        # Hiển thị sau một lượng ký tự nhất định hoặc khi gặp ký tự xuống dòng
                                        if len(accumulated_content) > 50 or '\n' in accumulated_content:
                                            # Xử lý dấu cách và xuống dòng
                                            html_content = accumulated_content.replace('\n', '<br>')
                                            
                                            # Hiển thị nội dung đã tích lũy
                                            self.chat_display.insertHtml(html_content)
                                            self.chat_display.moveCursor(QTextCursor.End)
                                            QCoreApplication.processEvents()
                                            
                                            # Reset biến tích lũy
                                            accumulated_content = ""
                            except json.JSONDecodeError:
                                continue  # Bỏ qua các dòng không phải JSON
                
                # Hiển thị nội dung còn lại trong biến tích lũy (nếu có)
                if accumulated_content:
                    html_content = accumulated_content.replace('\n', '<br>')
                    self.chat_display.insertHtml(html_content)
                    self.chat_display.moveCursor(QTextCursor.End)
                    QCoreApplication.processEvents()
                
                # Thêm phản hồi vào danh sách tin nhắn
                self.messages.append({"role": "assistant", "content": complete_response})
                
                # Thêm xuống dòng sau phản hồi
                self.chat_display.insertHtml("<br>")
                
                # Cuộn xuống cuối cùng
                self.chat_display.moveCursor(QTextCursor.End)
                QCoreApplication.processEvents()
                
                # Reset trạng thái streaming
                self.is_streaming = False
                self.stop_button.setEnabled(False)
                self.current_stream_client = None
                
                # Log thông báo
                self.logger.info("Đã nhận phản hồi từ OpenAI API")
            
            else:
                error_message = f"Lỗi OpenAI API: {response.status_code}"
                try:
                    error_data = response.json()
                    if "error" in error_data and "message" in error_data["error"]:
                        error_message += f" - {error_data['error']['message']}"
                except:
                    pass
                
                # Hiển thị thông báo lỗi
                self.chat_display.insertHtml(f"<span style='color:red'><b>Lỗi:</b> {error_message}</span><br>")
                
                # Reset trạng thái streaming
                self.is_streaming = False
                self.stop_button.setEnabled(False)
                self.current_stream_client = None
                
                # Log lỗi
                self.logger.error(error_message)
                
        except Exception as e:
            # Hiển thị thông báo lỗi
            self.chat_display.insertHtml(f"<span style='color:red'><b>Lỗi kết nối:</b> {str(e)}</span><br>")
            
            # Reset trạng thái streaming
            self.is_streaming = False
            self.stop_button.setEnabled(False)
            self.current_stream_client = None
            
            # Log lỗi
            self.logger.error(f"Lỗi khi gửi tin nhắn đến OpenAI API: {str(e)}")
    
    def clear_chat(self):
        """Xóa toàn bộ nội dung trò chuyện"""
        # Dừng stream nếu đang diễn ra
        if self.is_streaming:
            self.stop_streaming()
        
        # Xóa nội dung chat
        self.chat_display.clear()
        
        # Xóa danh sách tin nhắn
        self.messages = []
        
        # Log thông báo
        self.logger.info("Đã xóa trò chuyện")
        self.status_message.emit("Đã xóa trò chuyện", 3000)