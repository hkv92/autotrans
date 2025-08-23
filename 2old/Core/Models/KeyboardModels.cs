using System;
using System.Collections.Generic;

namespace AutoTrans.Core.Models
{
    /// <summary>
    /// Shortcut definition với enterprise metadata (ported from 3old)
    /// </summary>
    public class ShortcutDefinition
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<KeyCode> Keys { get; set; } = new();
        public ShortcutAction Action { get; set; } = new();
        public bool IsEnabled { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastUsed { get; set; }
        public int UsageCount { get; set; }
        public Dictionary<string, object> Metadata { get; set; } = new();
    }

    /// <summary>
    /// Shortcut action definition (ported from 3old)
    /// </summary>
    public class ShortcutAction
    {
        public string ActionType { get; set; } = string.Empty;
        public Dictionary<string, object> Parameters { get; set; } = new();
        public string HandlerMethod { get; set; } = string.Empty;
    }

    /// <summary>
    /// Key code với modifier information (ported from 3old)
    /// </summary>
    public class KeyCode
    {
        public int VirtualKeyCode { get; set; }
        public string KeyName { get; set; } = string.Empty;
        public bool IsModifier { get; set; }
        public ModifierKeys Modifiers { get; set; }
    }

    /// <summary>
    /// Modifier keys enumeration (ported from 3old)
    /// </summary>
    [Flags]
    public enum ModifierKeys
    {
        None = 0,
        Ctrl = 1,
        Alt = 2,
        Shift = 4,
        Win = 8,
        Fn = 16
    }

    /// <summary>
    /// Shortcut pressed event arguments (ported from 3old, 2old compatible)
    /// </summary>
    public class ShortcutPressedEventArgs : EventArgs
    {
        public ShortcutDefinition Shortcut { get; set; } = new();
        public HashSet<int> Keys { get; set; } = new(); // 2old compatible: pressed VK codes
        public string ShortcutName { get; set; } = string.Empty; // 2old compatible
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public bool Handled { get; set; }
        public Dictionary<string, object> Context { get; set; } = new();
    }

    /// <summary>
    /// Fn key detected event arguments (ported from 3old)
    /// </summary>
    public class FnKeyDetectedEventArgs : EventArgs
    {
        public int VirtualKeyCode { get; set; }
        public string KeyName { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public bool IsLearningMode { get; set; }
        public Dictionary<string, object> Context { get; set; } = new();
    }

    /// <summary>
    /// Keyboard debug event arguments (ported from 3old)
    /// </summary>
    public class KeyboardDebugEventArgs : EventArgs
    {
        public string Message { get; set; } = string.Empty;
        public LogLevel Level { get; set; } = LogLevel.Information;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public Dictionary<string, object> Data { get; set; } = new();
    }

    /// <summary>
    /// Fn key learning result (ported from 3old)
    /// </summary>
    public class FnKeyLearningResult
    {
        public bool IsSuccess { get; set; }
        public int LearnedKeyCode { get; set; }
        public string KeyName { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }
        public TimeSpan LearningDuration { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public Dictionary<string, object> Metadata { get; set; } = new();
    }

    /// <summary>
    /// Generic service result (ported from 3old)
    /// </summary>
    public class ServiceResult
    {
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }
        public string? ErrorCode { get; set; }
        public TimeSpan Duration { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public Dictionary<string, object> Metadata { get; set; } = new();

        public static ServiceResult Success() => new() { IsSuccess = true };
        public static ServiceResult Success(TimeSpan duration) => new() { IsSuccess = true, Duration = duration };
        public static ServiceResult Failure(string errorMessage, string? errorCode = null) => 
            new() { IsSuccess = false, ErrorMessage = errorMessage, ErrorCode = errorCode };
    }

    /// <summary>
    /// Generic service result với data (ported from 3old)
    /// </summary>
    public class ServiceResult<T> : ServiceResult
    {
        public T? Data { get; set; }

        public static ServiceResult<T> Success(T data) => new() { IsSuccess = true, Data = data };
        public static ServiceResult<T> Success(T data, TimeSpan duration) => 
            new() { IsSuccess = true, Data = data, Duration = duration };
        public static new ServiceResult<T> Failure(string errorMessage, string? errorCode = null) => 
            new() { IsSuccess = false, ErrorMessage = errorMessage, ErrorCode = errorCode };
    }

    /// <summary>
    /// Log level enumeration (ported from 3old)
    /// </summary>
    public enum LogLevel
    {
        Trace,
        Debug,
        Information,
        Warning,
        Error,
        Critical
    }

    /// <summary>
    /// Key learning information (ported from 2old POC)
    /// </summary>
    public class KeyLearningInfo
    {
        public int VirtualKeyCode { get; set; }
        public string KeyName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public bool IsLearned { get; set; }
        public DateTime LearnedAt { get; set; }
        
        /// <summary>
        /// Laptop brand để track compatibility
        /// </summary>
        public string LaptopBrand { get; set; } = string.Empty; // HP, Dell, Lenovo, ASUS
        
        /// <summary>
        /// Success rate cho tracking reliability
        /// </summary>
        public double SuccessRate { get; set; } = 0.0;
    }

    /// <summary>
    /// Key press information (ported from 2old POC)
    /// </summary>
    public class KeyPressInfo
    {
        public int VirtualKeyCode { get; set; }
        public string KeyName { get; set; } = string.Empty;
        public bool IsKeyDown { get; set; }
        public bool IsSystemKey { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public ModifierKeys Modifiers { get; set; }
        public Dictionary<string, object> Context { get; set; } = new();
    }

    /// <summary>
    /// Fn key information (ported from 2old POC)
    /// </summary>
    public class FnKeyInfo
    {
        public int VirtualKeyCode { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string LaptopBrand { get; set; } = string.Empty;
        public bool IsConfirmedFnKey { get; set; }
        public string DetectionMethod { get; set; } = string.Empty;
        public Dictionary<string, object> Context { get; set; } = new();
    }

    /// <summary>
    /// Event args for shortcut captured event (3old pattern)
    /// </summary>
    public class ShortcutCapturedEventArgs : EventArgs
    {
        public HashSet<int> CapturedKeys { get; }

        public ShortcutCapturedEventArgs(HashSet<int> capturedKeys)
        {
            CapturedKeys = capturedKeys;
        }
    }
}
