using System;
using System.Collections.Generic;
using System.Linq;

namespace AutoTrans.Core.Models
{
    /// <summary>
    /// Model đại diện cho một bản dịch
    /// </summary>
    public class TranslationModel
    {
        public int Id { get; set; }
        public string SourceText { get; set; } = string.Empty;
        public string TranslatedText { get; set; } = string.Empty;
        public string SourceLanguage { get; set; } = string.Empty;
        public string TargetLanguage { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string TranslationEngine { get; set; } = string.Empty;
        public double ConfidenceScore { get; set; }
        public bool IsFavorite { get; set; }
    }

    /// <summary>
    /// Model cho cấu hình dịch thuật
    /// </summary>
    public class TranslationSettings
    {
        public string DefaultSourceLanguage { get; set; } = "auto";
        public string DefaultTargetLanguage { get; set; } = "vi";
        public string PreferredEngine { get; set; } = "google";
        public bool AutoDetectLanguage { get; set; } = true;
        public bool SaveHistory { get; set; } = true;
        public int MaxHistoryItems { get; set; } = 1000;
    }

    /// <summary>
    /// Model cho user settings - tương thích với 3old structure
    /// </summary>
    public class UserSettings
    {
        // Auto Translation Settings
        public bool IsAutoTranslationEnabled { get; set; } = false;
        public bool IsRememberPositionEnabled { get; set; } = false;

        // Language Settings
        public string Language1 { get; set; } = "vi";
        public string Language2 { get; set; } = "en";

        // Keyboard Shortcuts
        public string TranslationShortcut { get; set; } = "Ctrl+Shift+T";
        public string ReplaceShortcut { get; set; } = "Ctrl+Shift+R";

        // Popup Settings
        public int PopupAutoCloseSeconds { get; set; } = 10;

        // Fn Key Learning
        public int? LearnedFnKey { get; set; } = null;
        public bool IsFnKeyLearned { get; set; } = false;

        // Window Position (for remember position feature)
        public double WindowLeft { get; set; } = 100;
        public double WindowTop { get; set; } = 100;
        public double PopupLeft { get; set; } = -1; // -1 means center
        public double PopupTop { get; set; } = -1; // -1 means center

        // Application Settings
        public string Theme { get; set; } = "Light";
        public double FontSize { get; set; } = 14.0;
        public string Version { get; set; } = "1.0.0";

        // Popup Settings (từ 2old design) - extend existing properties
        public bool PopupIsPinned { get; set; } = false;
        public bool PopupIsLocked { get; set; } = true; // Default locked như 2old
        public double PopupWidth { get; set; } = 400;
    }

    /// <summary>
    /// Model cho language item trong combobox
    /// </summary>
    public class LanguageItem
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string NativeName { get; set; } = string.Empty;
        public bool IsSupported { get; set; } = true;

        public override string ToString()
        {
            return Name;
        }

        public override bool Equals(object? obj)
        {
            return obj is LanguageItem other && Code == other.Code;
        }

        public override int GetHashCode()
        {
            return Code.GetHashCode();
        }
    }

    /// <summary>
    /// Model cho keyboard shortcut configuration
    /// </summary>
    public class ShortcutConfiguration
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayText { get; set; } = string.Empty;
        public List<int> KeyCodes { get; set; } = new();
        public bool IsEnabled { get; set; } = true;
        public string Description { get; set; } = string.Empty;

        // Helper methods
        public bool ContainsKey(int keyCode)
        {
            return KeyCodes.Contains(keyCode);
        }

        public void AddKey(int keyCode)
        {
            if (!KeyCodes.Contains(keyCode))
            {
                KeyCodes.Add(keyCode);
            }
        }

        public void RemoveKey(int keyCode)
        {
            KeyCodes.Remove(keyCode);
        }

        public void ClearKeys()
        {
            KeyCodes.Clear();
        }
    }

    /// <summary>
    /// Model cho service status (enterprise monitoring)
    /// </summary>
    public class ServiceStatus
    {
        public string ServiceName { get; set; } = string.Empty;
        public bool IsRunning { get; set; } = false;
        public string Status { get; set; } = "Stopped";
        public DateTime LastUpdated { get; set; } = DateTime.Now;
        public string? ErrorMessage { get; set; }
        public TimeSpan Uptime { get; set; } = TimeSpan.Zero;
    }

    // ==================== ENTERPRISE TRANSLATION MODELS (from 3old) ====================

    /// <summary>
    /// Translation result với enterprise metadata (ported from 3old)
    /// </summary>
    public class TranslationResult
    {
        public string OriginalText { get; set; } = string.Empty;
        public string TranslatedText { get; set; } = string.Empty;
        public string SourceLanguage { get; set; } = string.Empty;
        public string TargetLanguage { get; set; } = string.Empty;
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }
        public TimeSpan Duration { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string TranslationProvider { get; set; } = string.Empty;
        public double ConfidenceScore { get; set; }
        public Dictionary<string, object> Metadata { get; set; } = new();
    }

    /// <summary>
    /// Smart translation result với routing information (2old compatible, ported from 3old)
    /// </summary>
    public class SmartTranslationResult : TranslationResult
    {
        public string DetectedLanguage { get; set; } = string.Empty;
        public double DetectionConfidence { get; set; }
        public string SmartRouting { get; set; } = string.Empty; // 2old compatible: "en → vi (confidence: 0.85)"
        public bool WasLanguageDetected { get; set; }
    }

    /// <summary>
    /// Smart routing decision information (ported from 3old)
    /// </summary>
    public class SmartRoutingDecision
    {
        public string ChosenRoute { get; set; } = string.Empty;
        public string Reasoning { get; set; } = string.Empty;
        public Dictionary<string, double> LanguageScores { get; set; } = new();
    }

    /// <summary>
    /// Language detection result (ported from 3old)
    /// </summary>
    public class LanguageDetectionResult
    {
        public string DetectedLanguage { get; set; } = string.Empty;
        public double Confidence { get; set; }
        public List<LanguageCandidate> Candidates { get; set; } = new();
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }
        public TimeSpan Duration { get; set; }
    }

    /// <summary>
    /// Language candidate với confidence score (ported from 3old)
    /// </summary>
    public class LanguageCandidate
    {
        public string LanguageCode { get; set; } = string.Empty;
        public string LanguageName { get; set; } = string.Empty;
        public double Confidence { get; set; }
    }

    /// <summary>
    /// Supported language information (ported from 3old)
    /// </summary>
    public class SupportedLanguage
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string NativeName { get; set; } = string.Empty;
        public bool IsSupported { get; set; } = true;
        public List<string> Aliases { get; set; } = new();
    }

    /// <summary>
    /// Translation request với enterprise context (ported from 3old)
    /// </summary>
    public class TranslationRequest
    {
        public string Text { get; set; } = string.Empty;
        public string SourceLanguage { get; set; } = string.Empty;
        public string TargetLanguage { get; set; } = string.Empty;
        public TranslationOptions Options { get; set; } = new();
        public string RequestId { get; set; } = Guid.NewGuid().ToString();
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string UserId { get; set; } = string.Empty;
        public Dictionary<string, object> Context { get; set; } = new();
    }

    /// <summary>
    /// Translation options và preferences (ported from 3old)
    /// </summary>
    public class TranslationOptions
    {
        public bool UseCache { get; set; } = true;
        public bool DetectLanguage { get; set; } = true;
        public int TimeoutSeconds { get; set; } = 30;
        public string PreferredProvider { get; set; } = string.Empty;
        public bool IncludeAlternatives { get; set; } = false;
        public bool PreserveFormatting { get; set; } = true;
    }

    /// <summary>
    /// Service health result (ported from 3old)
    /// </summary>
    public class ServiceHealthResult
    {
        public string ServiceName { get; set; } = string.Empty;
        public HealthStatus Status { get; set; }
        public string Description { get; set; } = string.Empty;
        public TimeSpan ResponseTime { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public Dictionary<string, object> Details { get; set; } = new();
    }

    /// <summary>
    /// Health status enumeration (ported from 3old)
    /// </summary>
    public enum HealthStatus
    {
        Healthy,
        Degraded,
        Unhealthy
    }

    // ==================== CLIPBOARD MODELS (from 3old) ====================

    /// <summary>
    /// Text copied event arguments (từ 3old)
    /// </summary>
    public class TextCopiedEventArgs : EventArgs
    {
        public string Text { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public Dictionary<string, object> Metadata { get; set; } = new();
        public bool IsTranslatable { get; set; } = true;
    }

    /// <summary>
    /// Clipboard debug event arguments (từ 3old)
    /// </summary>
    public class ClipboardDebugEventArgs : EventArgs
    {
        public string Message { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Clipboard text result (từ 3old)
    /// </summary>
    public class ClipboardTextResult
    {
        public string Text { get; set; } = string.Empty;
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Clipboard history item (từ 3old)
    /// </summary>
    public class ClipboardHistoryItem
    {
        public string Text { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string Source { get; set; } = string.Empty;
    }

}
