"""
Module form_init cung cấp các hàm tiện ích để khởi tạo form
"""

from PyQt5.QtWidgets import QWidget, QApplication
from PyQt5.QtCore import QSettings

# Import các form
from form_auth import FormLoginWidget, FormRegisterWidget
# Sử dụng FormForgotPasswordWidget từ form_forgot_password.py (không phải form_forgot.py)
from form_forgot_password import FormForgotPasswordWidget
from form_verify import FormVerifyWidget
from form_reset_password import FormResetPasswordWidget
from form_account_status import AccountStatusWidget

# Import FormContainer từ module mới, không dùng alias để tránh xung đột
from form_container import FormContainer

import logging
import sys

# Import các module (không import class cụ thể)
import form_base
import form_auth
import form_verify
import form_reset
import activate_acc
# Không import form_forgot ở đây để tránh xung đột

# Định nghĩa lại các class để tiện sử dụng
FormState = form_base.FormState
# Không định nghĩa lại FormContainer vì đã import trực tiếp từ form_container.py
BaseForm = form_base.BaseForm
FormLoginWidget = form_auth.FormLoginWidget
FormRegisterWidget = form_auth.FormRegisterWidget
FormVerifyWidget = form_verify.FormVerifyWidget
FormResetPasswordWidget = form_reset.FormResetPasswordWidget
# AccountStatusWidget = activate_acc.AccountStatusWidget  # Đã import trực tiếp từ form_account_status.py, không cần alias
# Không định nghĩa lại FormForgotPasswordWidget để tránh xung đột

# Thiết lập logging
logger = logging.getLogger(__name__)

# Bỏ class FormContainerImpl và giữ định nghĩa ở form_base.py
# Tạo một hàm để khởi tạo FormContainer với đầy đủ các form
def create_full_form_container(parent, config=None):
    """Tạo container chứa tất cả các form"""
    # Tạo một instance SupabaseClient duy nhất để sử dụng cho tất cả các form
    from supabase_client import SupabaseClient
    supabase_client = SupabaseClient(config)
    
    # Tạo container từ form_container.py
    form_container = FormContainer(parent, config)
    
    # Tạo form con với việc truyền supabase_client
    login_widget = FormLoginWidget(form_container, config, supabase_client)
    register_widget = FormRegisterWidget(form_container, config, supabase_client)
    forgot_password_widget = FormForgotPasswordWidget(form_container, config, supabase_client)
    verify_widget = FormVerifyWidget(form_container, config, supabase_client)
    
    # FormResetPasswordWidget chỉ nhận 3 tham số (parent, config, supabase_client)
    reset_password_widget = FormResetPasswordWidget(form_container, config, supabase_client)
    
    # Thêm form con vào container
    form_container.add_forms(
        login_widget,
        register_widget,
        forgot_password_widget,
        verify_widget,
        reset_password_widget
    )
    
    # Kết nối signals
    form_container._connect_signals()
    
    return form_container 