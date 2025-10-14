#!/usr/bin/env python3
"""
Script kiểm tra môi trường setup cho AutoVideo
"""

import sys
import importlib
import platform

def check_python_version():
    """Kiểm tra phiên bản Python"""
    version = sys.version_info
    print(f"Python version: {version.major}.{version.minor}.{version.micro}")
    
    if version.major != 3:
        print("❌ Cần Python 3.x")
        return False
    
    if version.minor == 13:
        print("⚠️  Python 3.13 có thể gây lỗi 'cgi' module")
        print("💡 Khuyến nghị: Sử dụng Python 3.11 hoặc 3.12")
        return False
    
    if version.minor < 8:
        print("❌ Cần Python 3.8+")
        return False
    
    print("✅ Python version OK")
    return True

def check_dependencies():
    """Kiểm tra các dependencies cần thiết"""
    required_packages = [
        'PyQt5',
        'supabase',
        'requests',
        'dotenv',
        'bcrypt',
        'cryptography'
    ]
    
    missing_packages = []
    
    for package in required_packages:
        try:
            importlib.import_module(package)
            print(f"✅ {package}")
        except ImportError:
            print(f"❌ {package} - MISSING")
            missing_packages.append(package)
    
    return len(missing_packages) == 0, missing_packages

def check_system():
    """Kiểm tra hệ thống"""
    print(f"OS: {platform.system()} {platform.release()}")
    print(f"Architecture: {platform.architecture()[0]}")
    
    if platform.system() != "Windows":
        print("⚠️  App được thiết kế cho Windows")
    else:
        print("✅ Windows OS")

def main():
    print("🔍 KIỂM TRA MÔI TRƯỜNG AUTOVIDEO")
    print("=" * 40)
    
    # Kiểm tra Python
    python_ok = check_python_version()
    print()
    
    # Kiểm tra hệ thống
    check_system()
    print()
    
    # Kiểm tra dependencies
    print("📦 Checking dependencies...")
    deps_ok, missing = check_dependencies()
    print()
    
    # Tổng kết
    if python_ok and deps_ok:
        print("🎉 MÔI TRƯỜNG SETUP THÀNH CÔNG!")
        print("💡 Có thể chạy: python main.py")
    else:
        print("❌ CẦN KHẮC PHỤC:")
        if not python_ok:
            print("   - Cài Python 3.11 hoặc 3.12")
        if missing:
            print("   - Cài packages: pip install " + " ".join(missing))

if __name__ == "__main__":
    main()
