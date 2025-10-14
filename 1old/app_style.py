"""
app_style.py - Quản lý tập trung style cho ứng dụng AutoVideo
--------------------------------------------------------------------------------
File này định nghĩa tất cả các font, size và style được sử dụng trong ứng dụng.
Khi cần thay đổi font hoặc kích thước, chỉ cần sửa file này.
"""

from PyQt5.QtGui import QFont, QColor

# ============= FONT FAMILY =============
FONT_FAMILY = "Arial"  # Font chính cho toàn bộ ứng dụng

# ============= FORM DIMENSIONS =============
FORM_MIN_WIDTH = 350       # Chiều rộng tối thiểu của form
FORM_MIN_HEIGHT = 440      # Chiều cao tối thiểu của form (đặt là 440 để đảm bảo đồng bộ)
FORM_PADDING_TOP = 15      # Padding phía trên của form
FORM_PADDING_RIGHT = 12    # Padding phía phải của form
FORM_PADDING_BOTTOM = 25   # Padding phía dưới của form
FORM_PADDING_LEFT = 12     # Padding phía trái của form
FORM_MARGIN_TOP = 1        # Margin phía trên của form (em)
FORM_MARGIN_BOTTOM = 5     # Margin phía dưới của form (px)
FORM_BORDER_RADIUS = 8     # Bo góc của form (px)
FORM_BORDER_WIDTH = 1      # Độ dày viền của form (px)

# ============= FONT SIZE =============
# Base font sizes
BASE_FONT_SIZE = 11      # Kích thước font cơ bản

# Specific component font sizes
TITLE_FONT_SIZE = 14     # Form title (QGroupBox title)
HEADER_FONT_SIZE = 14    # Headers
BUTTON_FONT_SIZE = 12    # Buttons
LABEL_FONT_SIZE = 10     # Labels
STATUS_FONT_SIZE = 10    # Status bar

# ============= FONT WEIGHT =============
FONT_WEIGHT_NORMAL = 50  # Normal weight
FONT_WEIGHT_BOLD = 75    # Bold weight

# ============= COLORS =============
PRIMARY_COLOR = "#4361ee"   # Màu chính
SECONDARY_COLOR = "#3a56e4"  # Màu phụ
ERROR_COLOR = "#f44336"     # Màu lỗi
SUCCESS_COLOR = "#2e7d32"   # Màu thành công
WARNING_COLOR = "#ff9800"   # Màu cảnh báo
TEXT_COLOR = "#333333"      # Màu chữ thông thường
LIGHT_TEXT_COLOR = "#666666"  # Màu chữ nhạt
BORDER_COLOR = "#dddddd"    # Màu viền
BG_COLOR = "#ffffff"        # Màu nền
LIGHT_BG_COLOR = "#f9f9f9"  # Màu nền nhạt

# ============= DIALOG DIMENSIONS =============
DIALOG_ERROR_MIN_HEIGHT = 150      # Chiều cao tối thiểu của dialog thông báo lỗi
DIALOG_ERROR_MIN_WIDTH = 360       # Chiều rộng tối thiểu của dialog thông báo lỗi (bằng FORM_MIN_WIDTH + FORM_PADDING_LEFT + FORM_PADDING_RIGHT)
DIALOG_BORDER_RADIUS = 6           # Bo góc của dialog
DIALOG_TITLE_FONT_SIZE = 15        # Kích thước font tiêu đề dialog
DIALOG_CONTENT_FONT_SIZE = 11      # Kích thước font nội dung dialog
DIALOG_PADDING_TOP = 15            # Padding trên của dialog
DIALOG_PADDING_RIGHT = 20          # Padding phải của dialog
DIALOG_PADDING_BOTTOM = 15         # Padding dưới của dialog
DIALOG_PADDING_LEFT = 20           # Padding trái của dialog
DIALOG_SPACING = 8                 # Khoảng cách giữa các phần tử trong dialog

# ============= BUTTON DIMENSIONS =============
BUTTON_WIDTH = 300         # Chiều rộng chuẩn cho các nút
BUTTON_HEIGHT = 36         # Chiều cao chuẩn cho các nút (đã bằng với INPUT_HEIGHT)
BUTTON_DIALOG_WIDTH = 200  # Chiều rộng cho nút trong dialog
INPUT_WIDTH = 300          # Chiều rộng chuẩn cho ô input
INPUT_HEIGHT = 36          # Chiều cao chuẩn cho ô input
OTP_INPUT_SIZE = 50        # Kích thước ô nhập OTP (hình vuông)

# ============= FONT FUNCTIONS =============
def get_default_font():
    """Font mặc định cho ứng dụng"""
    return QFont(FONT_FAMILY, BASE_FONT_SIZE)

def get_bold_font():
    """Font in đậm mặc định"""
    font = QFont(FONT_FAMILY, BASE_FONT_SIZE)
    font.setBold(True)
    return font

def get_title_font():
    """Font cho tiêu đề form (QGroupBox title)"""
    font = QFont(FONT_FAMILY, TITLE_FONT_SIZE)
    font.setBold(True)
    return font

def get_header_font():
    """Font cho header"""
    font = QFont(FONT_FAMILY, HEADER_FONT_SIZE)
    font.setBold(True)
    return font

def get_button_font():
    """Font cho button"""
    font = QFont(FONT_FAMILY, BUTTON_FONT_SIZE)
    font.setBold(True)
    return font

def get_label_font():
    """Font cho label"""
    return QFont(FONT_FAMILY, LABEL_FONT_SIZE)

def get_status_font():
    """Font cho status bar"""
    return QFont(FONT_FAMILY, STATUS_FONT_SIZE)

# ============= STYLE FUNCTIONS =============
def _get_form_base_stylesheet(bg_color):
    """Style cơ bản cho form container với màu nền tùy chỉnh"""
    return f"""
        QGroupBox {{
            border: {FORM_BORDER_WIDTH}px solid {BORDER_COLOR};
            border-radius: {FORM_BORDER_RADIUS}px;
            margin-top: {FORM_MARGIN_TOP}em;
            margin-bottom: {FORM_MARGIN_BOTTOM}px;
            padding: {FORM_PADDING_TOP}px {FORM_PADDING_RIGHT}px {FORM_PADDING_BOTTOM}px {FORM_PADDING_LEFT}px;
            min-width: {FORM_MIN_WIDTH}px;
            min-height: {FORM_MIN_HEIGHT}px;
            background-color: {bg_color};
        }}
        QGroupBox::title {{
            subcontrol-origin: margin;
            subcontrol-position: top center;
            padding: 0 8px;
            background-color: {bg_color};
            top: 0.2em;
            color: {TEXT_COLOR};
            text-align: center;
            width: 100%;
            font-size: {TITLE_FONT_SIZE}pt;
            font-weight: bold;
        }}
    """

def get_form_stylesheet():
    """Style chung cho form container"""
    return _get_form_base_stylesheet(BG_COLOR)

def get_light_form_stylesheet():
    """Style cho form container có nền nhạt"""
    return _get_form_base_stylesheet(LIGHT_BG_COLOR)

def get_button_stylesheet():
    """Style chung cho nút thông thường"""
    return f"""
        QPushButton {{
            background-color: {PRIMARY_COLOR};
            color: white;
            border: none;
            border-radius: 4px;
            padding: 0 8px;
            min-height: {BUTTON_HEIGHT}px;
            font-weight: bold;
            font-size: {BUTTON_FONT_SIZE}pt;
        }}
        QPushButton:hover {{
            background-color: {SECONDARY_COLOR};
            font-size: {BUTTON_FONT_SIZE}pt;
        }}
        QPushButton:pressed {{
            background-color: #1e40af;
            font-size: {BUTTON_FONT_SIZE}pt;
        }}
    """

def get_danger_button_stylesheet():
    """Style cho nút nguy hiểm (đỏ)"""
    return f"""
        QPushButton {{
            background-color: {ERROR_COLOR};
            color: white;
            border: none;
            border-radius: 4px;
            padding: 0 8px;
            min-height: {BUTTON_HEIGHT}px;
            font-weight: bold;
            font-size: {BUTTON_FONT_SIZE}pt;
        }}
        QPushButton:hover {{
            background-color: #d32f2f;
            font-size: {BUTTON_FONT_SIZE}pt;
        }}
        QPushButton:pressed {{
            background-color: #b71c1c;
            font-size: {BUTTON_FONT_SIZE}pt;
        }}
    """

def get_link_stylesheet():
    """Style cho link button"""
    return f"""
        QPushButton {{
            background-color: transparent;
            color: {TEXT_COLOR};
            border: none;
            text-align: left;
            padding: 0;
            font-size: {BASE_FONT_SIZE}pt;
        }}
        QPushButton:hover {{
            text-decoration: underline;
            color: #333;
            font-size: {BASE_FONT_SIZE}pt;
        }}
    """

def get_input_stylesheet():
    """Style cho ô input"""
    return f"""
        QLineEdit {{
            padding: 8px;
            border: 1px solid {BORDER_COLOR};
            border-radius: 4px;
            min-height: 20px;
        }}
    """

def get_app_stylesheet():
    """Style chung cho toàn bộ ứng dụng"""
    return f"""
        QWidget {{
            background-color: {BG_COLOR};
            font-family: {FONT_FAMILY};
        }}
        QLabel {{
            color: {TEXT_COLOR};
        }}
        QStatusBar {{
            background-color: {LIGHT_BG_COLOR};
            color: {TEXT_COLOR};
        }}
        QTabWidget::pane {{
            border: 1px solid {BORDER_COLOR};
            background-color: {BG_COLOR};
        }}
        QTabBar::tab {{
            background-color: {LIGHT_BG_COLOR};
            border: 1px solid {BORDER_COLOR};
            padding: 8px 12px;
            margin-right: 2px;
        }}
        QTabBar::tab:selected {{
            background-color: {BG_COLOR};
            border-bottom-color: {BG_COLOR};
        }}
    """

def get_otp_input_style():
    """Style cho ô nhập OTP riêng biệt"""
    return f"""
        QLineEdit {{
            border: 1px solid {BORDER_COLOR};
            border-radius: 4px;
            background-color: {BG_COLOR};
            color: {TEXT_COLOR};
            font-size: 16pt;
            font-weight: bold;
            text-align: center;
        }}
        QLineEdit:focus {{
            border: 2px solid {PRIMARY_COLOR};
        }}
    """

def get_otp_input_error_style():
    """Style cho ô nhập OTP khi có lỗi"""
    return f"""
        QLineEdit {{
            border: 2px solid {ERROR_COLOR};
            border-radius: 4px;
            background-color: {BG_COLOR};
            color: {TEXT_COLOR};
            font-size: 16pt;
            font-weight: bold;
            text-align: center;
        }}
    """

def get_error_style():
    """Style cho thông báo lỗi"""
    return f"""
        color: {ERROR_COLOR};
        font-weight: bold;
        font-size: {BASE_FONT_SIZE}pt;
    """

def get_button_width():
    """Lấy chiều rộng chuẩn cho nút"""
    return BUTTON_WIDTH

def get_button_height():
    """Trả về chiều cao chuẩn cho nút"""
    return BUTTON_HEIGHT

def get_dialog_button_width():
    """Trả về chiều rộng chuẩn cho nút trong dialog"""
    return BUTTON_DIALOG_WIDTH

def get_input_width():
    """Trả về chiều rộng chuẩn cho ô input"""
    return INPUT_WIDTH

def get_input_height():
    """Trả về chiều cao chuẩn cho ô input"""
    return INPUT_HEIGHT

def get_form_min_width():
    """Trả về chiều rộng tối thiểu của form"""
    return FORM_MIN_WIDTH

def get_form_min_height():
    """Trả về chiều cao tối thiểu của form"""
    return FORM_MIN_HEIGHT

def get_form_margins():
    """Lấy các giá trị margin của form"""
    return {
        "top": FORM_MARGIN_TOP,
        "bottom": FORM_MARGIN_BOTTOM
    }

def get_form_paddings():
    """Lấy các giá trị padding của form"""
    return {
        "top": FORM_PADDING_TOP,
        "right": FORM_PADDING_RIGHT,
        "bottom": FORM_PADDING_BOTTOM,
        "left": FORM_PADDING_LEFT
    }

def get_dialog_title_font():
    """Trả về font cho tiêu đề dialog"""
    font = QFont(FONT_FAMILY, DIALOG_TITLE_FONT_SIZE)
    font.setBold(True)
    return font

def get_dialog_content_font():
    """Trả về font cho nội dung dialog"""
    return QFont(FONT_FAMILY, DIALOG_CONTENT_FONT_SIZE)

def get_dialog_paddings():
    """Trả về các giá trị padding của dialog"""
    return {
        "top": DIALOG_PADDING_TOP,
        "right": DIALOG_PADDING_RIGHT,
        "bottom": DIALOG_PADDING_BOTTOM,
        "left": DIALOG_PADDING_LEFT,
        "spacing": DIALOG_SPACING
    }

def get_dialog_error_stylesheet():
    """Style cho dialog thông báo lỗi"""
    return f"""
        QDialog {{
            background-color: {BG_COLOR};
            border-radius: {DIALOG_BORDER_RADIUS}px;
        }}
        QDialog QLabel {{
            color: {TEXT_COLOR};
        }}
        QDialog::title {{
            font-size: {DIALOG_TITLE_FONT_SIZE}pt;
            font-weight: bold;
        }}
    """

def get_dialog_dimensions():
    """Trả về kích thước cho dialog"""
    return {
        "min_height": DIALOG_ERROR_MIN_HEIGHT,
        "min_width": DIALOG_ERROR_MIN_WIDTH,
        "border_radius": DIALOG_BORDER_RADIUS
    }

def get_otp_input_size():
    """Trả về kích thước của ô OTP"""
    return OTP_INPUT_SIZE

def get_dialog_ok_button_width():
    """Lấy chiều rộng nút OK trong dialog"""
    return 80  # Chiều rộng mặc định cho nút trong dialog 