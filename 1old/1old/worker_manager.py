from PyQt5.QtCore import QObject, QThreadPool, QRunnable, pyqtSignal, QThread
import logging

class WorkerSignals(QObject):
    """Định nghĩa các tín hiệu cho worker"""
    finished = pyqtSignal()
    error = pyqtSignal(tuple)
    result = pyqtSignal(object)
    progress = pyqtSignal(int)

class Worker(QRunnable):
    """Worker base class để thực thi các tác vụ trong thread pool"""
    def __init__(self, fn, *args, **kwargs):
        super().__init__()
        self.fn = fn
        self.args = args
        self.kwargs = kwargs
        self.signals = WorkerSignals()
        self.is_running = True
        
    def run(self):
        """Thực thi hàm trong thread"""
        try:
            if self.is_running:
                result = self.fn(*self.args, **self.kwargs)
                if self.is_running:
                    self.signals.result.emit(result)
        except Exception as e:
            if self.is_running:
                self.signals.error.emit((type(e), str(e)))
        finally:
            if self.is_running:
                self.signals.finished.emit()
    
    def stop(self):
        """Dừng worker"""
        self.is_running = False

class WorkerManager:
    """Quản lý thread pool và các worker"""
    _instance = None
    
    def __new__(cls):
        if cls._instance is None:
            cls._instance = super().__new__(cls)
            cls._instance._initialized = False
        return cls._instance
    
    def __init__(self):
        if not self._initialized:
            self._initialized = True
            self.thread_pool = QThreadPool()
            self.thread_pool.setMaxThreadCount(5)  # Giới hạn số thread
            self.active_workers = []
            self.active_threads = []
            self.logger = logging.getLogger(__name__)
    
    def add_worker(self, worker, on_finished=None):
        """Thêm worker vào pool và quản lý"""
        self.active_workers.append(worker)
        if on_finished:
            worker.signals.finished.connect(
                lambda: self._on_worker_finished(worker, on_finished)
            )
        self.thread_pool.start(worker)
        self.logger.info(f"Đã thêm worker mới. Số worker đang chạy: {len(self.active_workers)}")
    
    def add_thread(self, thread):
        """Thêm QThread vào danh sách quản lý"""
        self.active_threads.append(thread)
        thread.finished.connect(lambda: self._on_thread_finished(thread))
        self.logger.info(f"Đã thêm thread mới. Số thread đang chạy: {len(self.active_threads)}")
    
    def _on_worker_finished(self, worker, callback=None):
        """Xử lý khi worker hoàn thành"""
        if worker in self.active_workers:
            self.active_workers.remove(worker)
            self.logger.info(f"Worker đã hoàn thành. Còn lại: {len(self.active_workers)}")
        if callback:
            callback()
    
    def _on_thread_finished(self, thread):
        """Xử lý khi thread hoàn thành"""
        if thread in self.active_threads:
            self.active_threads.remove(thread)
            self.logger.info(f"Thread đã hoàn thành. Còn lại: {len(self.active_threads)}")
    
    def stop_all(self, wait_timeout=1000):
        """Dừng tất cả worker và thread"""
        self.logger.info("Đang dừng tất cả worker và thread...")
        
        # Dừng các worker
        for worker in self.active_workers:
            if hasattr(worker, 'stop'):
                worker.stop()
        
        # Dừng và đợi các thread
        for thread in self.active_threads:
            if isinstance(thread, QThread):
                if hasattr(thread, 'stop'):
                    thread.stop()
                if thread.isRunning():
                    thread.quit()
                    thread.wait(wait_timeout)
        
        # Đợi thread pool hoàn thành
        self.thread_pool.waitForDone(wait_timeout)
        
        # Xóa danh sách
        self.active_workers.clear()
        self.active_threads.clear()
        
        self.logger.info("Đã dừng tất cả worker và thread")
    
    def get_active_count(self):
        """Lấy số lượng worker và thread đang chạy"""
        return {
            'workers': len(self.active_workers),
            'threads': len(self.active_threads),
            'total': len(self.active_workers) + len(self.active_threads)
        }

# Singleton instance
worker_manager = WorkerManager() 