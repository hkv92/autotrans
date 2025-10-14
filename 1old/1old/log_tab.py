import os
import re
import json
import datetime
import platform
import subprocess
from PyQt5.QtWidgets import (QWidget, QVBoxLayout, QHBoxLayout, QPushButton, 
                            QTextEdit, QLabel, QCheckBox, QFileDialog, QSpacerItem,
                            QGroupBox, QSizePolicy, QMessageBox)
from PyQt5.QtCore import Qt, QTimer
from PyQt5.QtGui import QTextCursor, QColor, QBrush, QTextCharFormat, QFont

from logger import get_logger

class LogEntry:
    """Class đại diện cho một mục log"""
    def __init__(self, level, message, is_result=False, result_type=None):
        self.level = level.lower()       # debug, info, warning, error, critical
        self.message = message           # Nội dung log
        self.is_result = is_result       # Có phải là kết quả hay không
        self.result_type = result_type   # Loại kết quả: srt_result, video_list, model_ai, selected_videos
    
    def __str__(self):
        if self.is_result:
            return f"[RESULT:{self.result_type}] {self.message}"
        return f"[{self.level.upper()}] {self.message}"

class LogTab(QWidget):
    """Tab hiển thị log của ứng dụng"""
    
    def __init__(self):
        super().__init__()
        self.logger = get_logger()
        self.auto_scroll = True
        
        # Cấu hình filter
        self.show_logs = True  # Thay thế cho filter_levels
        self.result_filters = {
            'srt_result': True,
            'video_list': True,
            'model_ai': True,    # Đổi claude_response thành model_ai
            'selected_videos': True
        }
        
        # Danh sách tất cả các mục log
        self.log_entries = []
        
        # Thêm biến đếm số thứ tự cho các loại kết quả
        self.result_counters = {
            'srt_result': 0,
            'video_list': 0,
            'model_ai': 0,
            'selected_videos': 0
        }
        
        self.max_log_lines = 1000  # Mặc dù không hiển thị UI, vẫn giữ giá trị nội bộ
        
        # Kết nối tín hiệu
        self.logger.new_log_signal.connect(self.add_log)
        self.logger.new_result_signal.connect(self.add_result)
        
        # Định dạng màu cho các loại log
        self.log_formats = {
            'debug': QTextCharFormat(),
            'info': QTextCharFormat(),
            'warning': QTextCharFormat(),
            'error': QTextCharFormat(),
            'critical': QTextCharFormat()
        }
        
        # Thiết lập màu cho từng cấp độ
        self.log_formats['debug'].setForeground(QBrush(QColor('gray')))
        self.log_formats['info'].setForeground(QBrush(QColor('black')))
        self.log_formats['warning'].setForeground(QBrush(QColor('orange')))
        self.log_formats['error'].setForeground(QBrush(QColor('red')))
        self.log_formats['critical'].setForeground(QBrush(QColor('darkred')))
        
        # Định dạng màu cho các loại kết quả
        self.result_formats = {
            'srt_result': QTextCharFormat(),      
            'video_list': QTextCharFormat(),      
            'model_ai': QTextCharFormat(),        # Đổi claude_response thành model_ai
            'selected_videos': QTextCharFormat()  
        }
        
        # Thiết lập màu và font cho kết quả
        self.result_formats['srt_result'].setForeground(QBrush(QColor('#0066cc')))  # Xanh dương
        self.result_formats['video_list'].setForeground(QBrush(QColor('#6600cc')))  # Tím
        self.result_formats['model_ai'].setForeground(QBrush(QColor('#006633')))    # Xanh lá (đổi claude_response)
        self.result_formats['selected_videos'].setForeground(QBrush(QColor('#663300')))  # Nâu
        
        # Thiết lập font đậm cho kết quả
        for fmt in self.result_formats.values():
            fmt.setFontWeight(QFont.Bold)  # Chỉ thiết lập trọng lượng font
        
        # Màu đặc biệt cho các thông báo liên quan đến model AI
        self.ai_model_format = QTextCharFormat()
        self.ai_model_format.setForeground(QBrush(QColor('#9900cc')))  # Tím đậm
        self.ai_model_format.setFontWeight(QFont.Bold)  # Chỉ thiết lập trọng lượng font
        
        self.initUI()
        
        # Tải cài đặt filter từ file
        self.load_filter_states()
        
        # Log thông tin khởi tạo
        self.logger.info("Tab log đã được khởi tạo")
    
    def get_result_count(self, result_type):
        """Lấy và tăng số thứ tự cho loại kết quả"""
        # Xử lý tương thích ngược - nếu là claude_response, đổi thành model_ai
        if result_type == 'claude_response':
            result_type = 'model_ai'
        
        # Tăng bộ đếm
        self.result_counters[result_type] += 1
        
        # Trả về giá trị mới
        return self.result_counters[result_type]
    
    def initUI(self):
        """Khởi tạo giao diện tab log"""
        layout = QVBoxLayout(self)
        
        # Tạo layout đơn với tất cả các nút điều khiển và checkbox trong cùng một hàng
        control_filter_layout = QHBoxLayout()
        
        # Các checkbox filter ở bên trái
        self.srt_result_checkbox = QCheckBox("SRT")
        self.srt_result_checkbox.setChecked(self.result_filters['srt_result'])
        self.srt_result_checkbox.stateChanged.connect(lambda state: self.toggle_result_filter('srt_result', state))
        control_filter_layout.addWidget(self.srt_result_checkbox)
        
        self.video_list_checkbox = QCheckBox("Video")
        self.video_list_checkbox.setChecked(self.result_filters['video_list'])
        self.video_list_checkbox.stateChanged.connect(lambda state: self.toggle_result_filter('video_list', state))
        control_filter_layout.addWidget(self.video_list_checkbox)
        
        # Đổi tên checkbox từ "Claude" thành "Model AI"
        self.model_ai_checkbox = QCheckBox("Model AI")
        self.model_ai_checkbox.setChecked(self.result_filters['model_ai'])
        self.model_ai_checkbox.stateChanged.connect(lambda state: self.toggle_result_filter('model_ai', state))
        control_filter_layout.addWidget(self.model_ai_checkbox)
        
        self.selected_videos_checkbox = QCheckBox("Kết quả")
        self.selected_videos_checkbox.setChecked(self.result_filters['selected_videos'])
        self.selected_videos_checkbox.stateChanged.connect(lambda state: self.toggle_result_filter('selected_videos', state))
        control_filter_layout.addWidget(self.selected_videos_checkbox)
        
        # Thêm checkbox Log
        self.log_checkbox = QCheckBox("Log")
        self.log_checkbox.setChecked(self.show_logs)
        self.log_checkbox.stateChanged.connect(self.toggle_logs)
        control_filter_layout.addWidget(self.log_checkbox)
        
        # Thêm spacer để đẩy các nút sang phải
        control_filter_layout.addStretch(1)
        
        # Các nút điều khiển ở bên phải
        self.clear_button = QPushButton("Xóa log")
        self.clear_button.clicked.connect(self.clear_log)
        control_filter_layout.addWidget(self.clear_button)
        
        self.reload_button = QPushButton("Tải lại")
        self.reload_button.clicked.connect(self.reload_log)
        control_filter_layout.addWidget(self.reload_button)
        
        self.export_button = QPushButton("Xuất file log")
        self.export_button.clicked.connect(self.export_log)
        control_filter_layout.addWidget(self.export_button)
        
        layout.addLayout(control_filter_layout)
        
        # TextEdit hiển thị log
        self.log_text = QTextEdit()
        self.log_text.setReadOnly(True)
        self.log_text.setLineWrapMode(QTextEdit.WidgetWidth)  # Thay đổi từ NoWrap thành WidgetWidth để tự động xuống dòng
        self.log_text.setMinimumHeight(200)
        
        layout.addWidget(self.log_text)
        
        # Thiết lập tự động cuộn luôn bật
        self.auto_scroll = True
    
    def save_filter_states(self):
        """Lưu trạng thái các checkbox filter"""
        settings = {
            'show_logs': self.show_logs,
            'result_filters': self.result_filters,
            'auto_scroll': self.auto_scroll,
            'max_log_lines': self.max_log_lines
        }
        
        try:
            config_dir = os.path.join(os.path.expanduser('~'), '.autovideo_logs')
            os.makedirs(config_dir, exist_ok=True)
            
            settings_path = os.path.join(config_dir, 'log_settings.json')
            with open(settings_path, 'w', encoding='utf-8') as f:
                json.dump(settings, f, ensure_ascii=False, indent=2)
            
            self.logger.debug(f"Đã lưu cài đặt log vào: {settings_path}")
        except Exception as e:
            self.logger.error(f"Lỗi khi lưu cài đặt log: {str(e)}")
    
    def load_filter_states(self):
        """Tải trạng thái các checkbox filter"""
        try:
            settings_path = os.path.join(os.path.expanduser('~'), '.autovideo_logs', 'log_settings.json')
            
            if os.path.exists(settings_path):
                with open(settings_path, 'r', encoding='utf-8') as f:
                    settings = json.load(f)
                
                # Cập nhật trạng thái filter từ settings
                if 'show_logs' in settings:
                    self.show_logs = settings['show_logs']
                elif 'filter_levels' in settings:
                    # Tương thích ngược với cài đặt cũ
                    # Nếu bất kỳ filter level nào được bật, show_logs = True
                    self.show_logs = any(settings['filter_levels'].values())
                
                if 'result_filters' in settings:
                    # Xử lý tương thích ngược - ánh xạ claude_response sang model_ai
                    if 'result_filters' in settings and 'claude_response' in settings['result_filters']:
                        self.result_filters['model_ai'] = settings['result_filters'].get('claude_response', True)
                        
                        # Cập nhật các filter khác
                        for filter_key in ['srt_result', 'video_list', 'selected_videos']:
                            if filter_key in settings['result_filters']:
                                self.result_filters[filter_key] = settings['result_filters'][filter_key]
                    else:
                        # Cập nhật bình thường nếu không có vấn đề tương thích
                        self.result_filters.update(settings['result_filters'])
                
                if 'auto_scroll' in settings:
                    self.auto_scroll = settings['auto_scroll']
                
                if 'max_log_lines' in settings:
                    self.max_log_lines = settings['max_log_lines']
                
                self.logger.debug(f"Đã tải cài đặt log từ: {settings_path}")
                
                # Cập nhật UI từ cài đặt đã tải
                self.update_ui_from_settings()
        except Exception as e:
            self.logger.error(f"Lỗi khi tải cài đặt log: {str(e)}")
    
    def update_ui_from_settings(self):
        """Cập nhật UI từ cài đặt đã tải"""
        # Cập nhật checkbox log
        self.log_checkbox.setChecked(self.show_logs)
        
        # Cập nhật checkbox result filters
        self.srt_result_checkbox.setChecked(self.result_filters.get('srt_result', True))
        self.video_list_checkbox.setChecked(self.result_filters.get('video_list', True))
        self.model_ai_checkbox.setChecked(self.result_filters.get('model_ai', True))
        self.selected_videos_checkbox.setChecked(self.result_filters.get('selected_videos', True))
    
    def extract_log_level(self, message):
        """Trích xuất level từ một chuỗi log, 
        ví dụ: "2023-01-01 12:00:00 - DEBUG - some message" -> "debug" """
        patterns = [
            (r'\s-\s(DEBUG)\s-\s', 'debug'),
            (r'\s-\s(INFO)\s-\s', 'info'),
            (r'\s-\s(WARNING)\s-\s', 'warning'),
            (r'\s-\s(ERROR)\s-\s', 'error'),
            (r'\s-\s(CRITICAL)\s-\s', 'critical')
        ]
        
        for pattern, level in patterns:
            if re.search(pattern, message):
                return level
                
        # Nếu không tìm thấy level, mặc định là info
        return 'info'
    
    def is_ai_model_message(self, message):
        """Kiểm tra xem tin nhắn có liên quan đến model AI không"""
        # Các pattern liên quan đến model AI
        ai_patterns = [
            r'model:\s+(claude|gpt|\w+-\d+|\w+-\d+-\w+|o\d+)',  # Model: tên model
            r'Đã chọn model:\s+(claude|gpt|\w+-\d+|\w+-\d+-\w+|o\d+)',  # Đã chọn model: tên model
            r'API provider:\s+(Claude|OpenAI)',  # API provider: tên provider
            r'Đã chọn API provider:\s+(Claude|OpenAI)',  # Đã chọn API provider: tên provider
            r'Đang gửi yêu cầu đến\s+(Claude|OpenAI)\s+API',  # Đang gửi yêu cầu đến Claude/OpenAI API
            r'Phản hồi từ\s+(Claude|OpenAI)\s+\(',  # Phản hồi từ Claude/OpenAI
            r'gpt-4\.5-preview|gpt-4o-2024-11-20|o3-mini-2025-01-31|o1-2024-12-17|o1-mini|gpt-4o-mini|gpt-4-turbo|gpt-3\.5-turbo-0125|gpt-4-0125-preview',  # OpenAI models
            r'claude-3-7-sonnet-20250219|claude-3-5-sonnet-20241022|claude-3-5-haiku-20241022|claude-3-opus-20240229|claude-3-sonnet-20240229|claude-3-haiku-20240307'  # Claude models
        ]
        
        for pattern in ai_patterns:
            if re.search(pattern, message, re.IGNORECASE):
                return True
        
        return False
    
    def add_log(self, level, message):
        """Thêm một dòng log mới"""
        # Trích xuất level từ tin nhắn log nếu có thể
        if message:
            extracted_level = self.extract_log_level(message)
        else:
            extracted_level = level
        
        # Tạo một LogEntry mới và thêm vào danh sách
        entry = LogEntry(extracted_level, message)
        self.log_entries.append(entry)
        
        # Giới hạn số lượng log nếu vượt quá max_log_lines
        if len(self.log_entries) > self.max_log_lines:
            self.log_entries = self.log_entries[-self.max_log_lines:]
        
        # Chỉ hiển thị nếu show_logs được bật
        if not self.show_logs:
            return
        
        # Hiển thị log
        self.display_log_entry(entry)
    
    def add_result(self, result_type, message):
        """Thêm một kết quả mới"""
        # Xử lý tương thích với các result_type cũ
        if result_type == 'claude_response':
            result_type = 'model_ai'  # Đổi từ 'claude_response' sang 'model_ai'
        
        # Tạo một LogEntry mới với loại là kết quả
        entry = LogEntry('info', message, is_result=True, result_type=result_type)
        self.log_entries.append(entry)
        
        # Giới hạn số lượng log nếu vượt quá max_log_lines
        if len(self.log_entries) > self.max_log_lines:
            self.log_entries = self.log_entries[-self.max_log_lines:]
        
        # Chỉ hiển thị nếu loại kết quả này được bật
        if not self.result_filters.get(result_type, True):
            return
        
        # Hiển thị log
        self.display_log_entry(entry)
    
    def display_log_entry(self, entry):
        """Hiển thị một mục log trên giao diện"""
        if entry.is_result:
            # Đếm số kết quả hiện có để xác định số thứ tự
            result_count = sum(1 for e in self.log_entries if e.is_result and 
                              self.result_filters.get(e.result_type if e.result_type != 'claude_response' else 'model_ai', True))
            self.display_log_entry_with_number(entry, result_count)
        else:
            self.display_log_entry_without_number(entry)
        
        # Luôn tự động cuộn xuống dưới
        cursor = self.log_text.textCursor()
        cursor.movePosition(QTextCursor.End)
        self.log_text.setTextCursor(cursor)
        self.log_text.ensureCursorVisible()
    
    def display_log_entry_with_number(self, entry, number):
        """Hiển thị một mục kết quả với số thứ tự"""
        cursor = self.log_text.textCursor()
        cursor.movePosition(QTextCursor.End)
        
        # Tách nội dung theo dòng
        lines = entry.message.split('\n')
        
        # Bỏ qua dòng đầu tiên (dòng timestamp)
        if len(lines) > 0 and ('RESULT' in lines[0] or 'SRT_RESULT' in lines[0] or 'VIDEO_LIST' in lines[0] 
                            or 'MODEL_AI' in lines[0] or 'CLAUDE_RESPONSE' in lines[0] or 'SELECTED_VIDEOS' in lines[0]):
            lines = lines[1:]
        
        if len(lines) > 0:
            # Định dạng dòng tiêu đề
            title_format = QTextCharFormat()
            title_format.setFontWeight(QFont.Bold)  # In đậm
            title_format.setForeground(QBrush(QColor('black')))
            
            # Hiển thị dòng tiêu đề với số thứ tự
            cursor.setCharFormat(title_format)
            cursor.insertText(f"{number}. {lines[0]}\n")
            
            # Định dạng nội dung còn lại
            content_format = QTextCharFormat()
            content_format.setForeground(QBrush(QColor('black')))
            
            # Hiển thị nội dung còn lại
            if len(lines) > 1:
                cursor.setCharFormat(content_format)
                cursor.insertText('\n'.join(lines[1:]) + '\n\n')
            else:
                cursor.insertText('\n')

    def display_log_entry_without_number(self, entry):
        """Hiển thị một mục log thông thường"""
        cursor = self.log_text.textCursor()
        cursor.movePosition(QTextCursor.End)
        
        # Định dạng cho log lỗi
        if entry.level in ['error', 'critical']:
            format = QTextCharFormat()
            format.setForeground(QBrush(QColor('red')))  # Màu đỏ cho log lỗi
            cursor.setCharFormat(format)
        else:
            # Định dạng mặc định (màu đen) cho tất cả log thông thường khác
            format = QTextCharFormat()
            format.setForeground(QBrush(QColor('black')))
            cursor.setCharFormat(format)
        
        cursor.insertText(entry.message + '\n')
    
    def toggle_logs(self, state):
        """Bật/tắt hiển thị log thông thường"""
        # Cập nhật trạng thái hiển thị log
        self.show_logs = (state == Qt.Checked)
        
        # Log thông báo
        self.logger.info(f"Đã {'hiển thị' if self.show_logs else 'ẩn'} log thông thường")
        
        # Vẽ lại toàn bộ log
        self.redraw_log()
        
        # Lưu trạng thái
        self.save_filter_states()
    
    def toggle_result_filter(self, result_type, state):
        """Bật/tắt filter cho loại kết quả"""
        # Cập nhật trạng thái filter
        self.result_filters[result_type] = (state == Qt.Checked)
        
        # Log thông báo
        self.logger.info(f"Đã {'hiển thị' if self.result_filters[result_type] else 'ẩn'} kết quả loại {result_type}")
        
        # Vẽ lại toàn bộ log
        self.redraw_log()
        
        # Lưu trạng thái
        self.save_filter_states()
    
    def redraw_log(self):
        """Vẽ lại toàn bộ log dựa trên filter hiện tại"""
        # Lưu vị trí cuộn hiện tại
        scrollbar = self.log_text.verticalScrollBar()
        current_scroll = scrollbar.value()
        
        # Xóa nội dung hiện tại
        self.log_text.clear()
        
        # Vẽ lại tất cả các log theo filter
        count = 0
        result_count = 0  # Biến đếm số thứ tự cho kết quả
        
        for entry in self.log_entries:
            # Kiểm tra filter
            if entry.is_result:
                # Xử lý tương thích với log cũ
                display_type = entry.result_type
                if display_type == 'claude_response':
                    display_type = 'model_ai'
                
                if not self.result_filters.get(display_type, True):
                    continue
                    
                # Tăng số thứ tự kết quả
                result_count += 1
                
                # Hiển thị với số thứ tự
                self.display_log_entry_with_number(entry, result_count)
                count += 1
            else:
                if not self.show_logs:
                    continue
                
                # Hiển thị log thường
                self.display_log_entry_without_number(entry)
                count += 1
        
        # Log thông báo
        self.logger.debug(f"Đã vẽ lại {count} dòng log theo filter")
        
        # Luôn cuộn xuống cuối
        cursor = self.log_text.textCursor()
        cursor.movePosition(QTextCursor.End)
        self.log_text.setTextCursor(cursor)
        self.log_text.ensureCursorVisible()
    
    def clear_log(self):
        """Xóa toàn bộ log"""
        self.log_entries = []
        self.log_text.clear()
        
        # Reset bộ đếm số thứ tự
        for key in self.result_counters:
            self.result_counters[key] = 0
        
        self.logger.info("Đã xóa log trên giao diện")
    
    def toggle_auto_scroll(self, state):
        """Bật/tắt tự động cuộn"""
        self.auto_scroll = (state == Qt.Checked)
        self.logger.info(f"Đã {'bật' if self.auto_scroll else 'tắt'} tự động cuộn log")
        
        # Nếu tự động cuộn được bật, cuộn xuống cuối
        if self.auto_scroll:
            cursor = self.log_text.textCursor()
            cursor.movePosition(QTextCursor.End)
            self.log_text.setTextCursor(cursor)
            
        # Lưu trạng thái
        self.save_filter_states()
    
    def export_log(self):
        """Xuất log hiện tại ra file"""
        try:
            # Hiển thị hộp thoại lưu file
            file_path, _ = QFileDialog.getSaveFileName(
                self, "Xuất log", 
                os.path.expanduser("~") + "/log_export_" + datetime.datetime.now().strftime("%Y%m%d_%H%M%S") + ".txt",
                "Text Files (*.txt);;All Files (*)"
            )
            
            if not file_path:
                return  # Người dùng đã hủy
            
            # Lọc các entry theo trạng thái filter hiện tại
            filtered_entries = []
            for entry in self.log_entries:
                if entry.is_result:
                    # Xử lý tương thích với log cũ
                    display_type = entry.result_type
                    if display_type == 'claude_response':
                        display_type = 'model_ai'
                    
                    if not self.result_filters.get(display_type, True):
                        continue
                else:
                    if not self.show_logs:
                        continue
                
                filtered_entries.append(entry)
            
            # Ghi ra file
            with open(file_path, 'w', encoding='utf-8') as f:
                # Thêm header
                f.write(f"# Log Export - {datetime.datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n")
                f.write(f"# Filters: Log={self.show_logs}, SRT={self.result_filters['srt_result']}, ")
                f.write(f"Video={self.result_filters['video_list']}, Model AI={self.result_filters['model_ai']}, ")
                f.write(f"Results={self.result_filters['selected_videos']}\n\n")
                
                # Ghi các entry
                for entry in filtered_entries:
                    if entry.is_result:
                        f.write("\n" + entry.message + "\n\n")
                    else:
                        f.write(entry.message + "\n")
            
            self.logger.info(f"Đã xuất {len(filtered_entries)} dòng log ra file: {file_path}")
            
        except Exception as e:
            self.logger.error(f"Lỗi khi xuất log: {str(e)}")
    
    def reload_log(self):
        """Tải lại log từ bộ nhớ của LoggerManager"""
        self.clear_log()
        
        try:
            # Lấy log từ bộ nhớ của logger
            logs_text = self.logger.get_logs()
            if not logs_text:
                self.logger.info("Không có log nào trong bộ nhớ")
                return
                
            # Xử lý từng dòng
            lines = logs_text.split('\n')
            
            # Giới hạn số dòng
            if len(lines) > self.max_log_lines:
                lines = lines[-self.max_log_lines:]
            
            # Xử lý từng dòng
            for line in lines:
                if not line.strip():
                    continue
                    
                # Xác định level từ dòng log
                level = self.extract_log_level(line)
                
                # Tạo LogEntry mới và thêm vào danh sách
                entry = LogEntry(level, line)
                self.log_entries.append(entry)
                
                # Hiển thị nếu cần
                if self.show_logs:
                    self.display_log_entry(entry)
            
            # Tải kết quả từ bộ nhớ
            self.reload_results()
            
            self.logger.info(f"Đã tải {len(self.log_entries)} dòng log từ bộ nhớ")
            
        except Exception as e:
            self.logger.error(f"Lỗi khi tải log từ bộ nhớ: {str(e)}")
    
    def reload_results(self):
        """Tải lại kết quả từ bộ nhớ của LoggerManager"""
        try:
            # Lấy kết quả từ bộ nhớ của logger
            results_text = self.logger.get_results()
            if not results_text:
                self.logger.info("Không có kết quả nào trong bộ nhớ")
                return
                
            # Xử lý từng dòng kết quả
            lines = results_text.split('\n')
            current_result = {'type': None, 'content': []}
            
            for line in lines:
                # Kiểm tra xem có phải là dòng bắt đầu kết quả hay không
                result_type_found = False
                
                # Kiểm tra các loại kết quả
                for result_type in ['srt_result', 'video_list', 'selected_videos']:
                    if f"[{result_type.upper()}]" in line:
                        # Lưu kết quả trước đó nếu có
                        if current_result['type'] and current_result['content']:
                            result_text = '\n'.join(current_result['content'])
                            
                            # Tạo LogEntry mới và thêm vào danh sách
                            entry_type = 'model_ai' if current_result['type'] == 'claude_response' else current_result['type']
                            entry = LogEntry('info', result_text, True, entry_type)
                            self.log_entries.append(entry)
                            
                            # Hiển thị nếu cần
                            if self.result_filters.get(entry_type, True):
                                self.display_log_entry(entry)
                        
                        # Bắt đầu kết quả mới
                        current_result = {'type': result_type, 'content': [line.strip()]}
                        result_type_found = True
                        break
                
                # Kiểm tra các phản hồi AI (hỗ trợ cả tag cũ CLAUDE_RESPONSE và tag mới MODEL AI)
                if not result_type_found:
                    if "[CLAUDE_RESPONSE]" in line or "[MODEL_AI]" in line:
                        # Lưu kết quả trước đó nếu có
                        if current_result['type'] and current_result['content']:
                            result_text = '\n'.join(current_result['content'])
                            
                            # Tạo LogEntry mới và thêm vào danh sách
                            entry_type = 'model_ai' if current_result['type'] == 'claude_response' else current_result['type']
                            entry = LogEntry('info', result_text, True, entry_type)
                            self.log_entries.append(entry)
                            
                            # Hiển thị nếu cần
                            if self.result_filters.get(entry_type, True):
                                self.display_log_entry(entry)
                        
                        # Bắt đầu kết quả mới (luôn sử dụng model_ai cho cả tag cũ và mới)
                        current_result = {'type': 'model_ai', 'content': [line.strip()]}
                    elif current_result['type']:
                        # Nếu không phải dòng bắt đầu kết quả mới, thêm vào kết quả hiện tại
                        current_result['content'].append(line.strip())
            
            # Xử lý kết quả cuối cùng
            if current_result['type'] and current_result['content']:
                result_text = '\n'.join(current_result['content'])
                
                # Tạo LogEntry mới và thêm vào danh sách
                entry_type = 'model_ai' if current_result['type'] == 'claude_response' else current_result['type']
                entry = LogEntry('info', result_text, True, entry_type)
                self.log_entries.append(entry)
                
                # Hiển thị nếu cần
                if self.result_filters.get(entry_type, True):
                    self.display_log_entry(entry)
            
            self.logger.info("Đã tải kết quả từ bộ nhớ")
            
        except Exception as e:
            self.logger.error(f"Lỗi khi tải kết quả từ bộ nhớ: {str(e)}")

    def view_log_directory(self):
        """Thông báo người dùng về việc log không còn lưu trong file"""
        QMessageBox.information(self, "Thông báo", "Log hiện không còn lưu trong file ngoài, mà chỉ lưu trong bộ nhớ chương trình.", QMessageBox.Ok)