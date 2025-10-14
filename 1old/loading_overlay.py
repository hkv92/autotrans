from PyQt5.QtWidgets import QWidget, QMainWindow, QApplication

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
        for widget in QApplication.topLevelWidgets():
            if isinstance(widget, QMainWindow):
                return widget
                
        return None 