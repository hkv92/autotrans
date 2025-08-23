using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using AutoTrans.Infrastructure.Utils;

namespace AutoTrans.Infrastructure.Services
{
    /// <summary>
    /// Enhanced ShortcutService với GlobalKeyboardHook và Fn learning capabilities
    /// Migrated from 3old enterprise implementation
    /// </summary>
    public class ShortcutService : IShortcutService, IDisposable
    {
        private readonly ILogger<ShortcutService> _logger;
        private readonly GlobalKeyboardHook _keyboardHook;
        private readonly Dictionary<string, ShortcutConfiguration> _registeredShortcuts;
        
        // Service state
        private bool _isRunning = false;
        private bool _isDisposed = false;
        
        // Fn learning state
        private bool _isLearningMode = false;
        private int? _learnedFnKey = null;
        private CancellationTokenSource? _learningCancellation;
        private TaskCompletionSource<FnKeyLearningResult>? _learningTaskSource;

        // Capture state (3old pattern)
        private bool _isCapturingShortcut = false;
        private readonly HashSet<int> _pressedKeys = new();
        private readonly object _captureStateLock = new();

        // Events
        public event EventHandler<ShortcutPressedEventArgs>? ShortcutPressed;
        public event EventHandler<string>? DebugMessage;
        public event EventHandler<FnKeyDetectedEventArgs>? FnKeyDetected;
        public event EventHandler<KeyboardDebugEventArgs>? KeyboardDebugMessage;
        public event EventHandler<ShortcutCapturedEventArgs>? ShortcutCaptured;

        // Properties
        public bool IsRunning => _isRunning;
        public bool IsLearningMode => _isLearningMode;
        public int? LearnedFnKey => _learnedFnKey;

        public ShortcutService(ILogger<ShortcutService> logger)
        {
            _logger = logger;
            _registeredShortcuts = new Dictionary<string, ShortcutConfiguration>();
            
            // Initialize GlobalKeyboardHook
            _keyboardHook = new GlobalKeyboardHook(_logger);
            
            // Wire up events
            _keyboardHook.KeyEvent += OnKeyEvent;
            _keyboardHook.FnKeyDetected += OnFnKeyDetected;
            _keyboardHook.DebugMessage += OnKeyboardDebugMessage;
            
            _logger.LogInformation("✅ ShortcutService initialized with GlobalKeyboardHook");
        }

        /// <summary>
        /// Start shortcut monitoring service
        /// </summary>
        public async Task<bool> StartAsync()
        {
            try
            {
                if (_isRunning)
                {
                    _logger.LogWarning("ShortcutService already running");
                    return true;
                }

                _logger.LogInformation("Starting ShortcutService...");
                
                // Start keyboard hook
                var hookStarted = _keyboardHook.StartHook();
                if (!hookStarted)
                {
                    _logger.LogError("Failed to start GlobalKeyboardHook");
                    return false;
                }

                _isRunning = true;
                _logger.LogInformation("✅ ShortcutService started successfully");
                
                // Fire debug message
                DebugMessage?.Invoke(this, "🚀 ShortcutService started with global keyboard monitoring");
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting ShortcutService");
                return false;
            }
        }

        /// <summary>
        /// Stop shortcut monitoring service
        /// </summary>
        public async Task<bool> StopAsync()
        {
            try
            {
                if (!_isRunning)
                {
                    _logger.LogWarning("ShortcutService not running");
                    return true;
                }

                _logger.LogInformation("Stopping ShortcutService...");
                
                // Stop any ongoing Fn learning
                if (_isLearningMode)
                {
                    StopFnKeyLearning();
                }
                
                // Stop keyboard hook
                _keyboardHook.StopHook();
                
                _isRunning = false;
                _logger.LogInformation("✅ ShortcutService stopped");
                
                DebugMessage?.Invoke(this, "✅ ShortcutService stopped");
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping ShortcutService");
                return false;
            }
        }

        /// <summary>
        /// Learn Fn key functionality (enterprise pattern từ 3old)
        /// </summary>
        public async Task<FnKeyLearningResult> LearnFnKeyAsync(CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;
            
            try
            {
                if (_isLearningMode)
                {
                    return new FnKeyLearningResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "Fn key learning already in progress",
                        LearningDuration = DateTime.UtcNow - startTime
                    };
                }

                _logger.LogInformation("Starting Fn key learning...");
                
                // Set learning state
                _isLearningMode = true;
                _learningCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                _learningTaskSource = new TaskCompletionSource<FnKeyLearningResult>();
                
                // Fire debug events
                KeyboardDebugMessage?.Invoke(this, new KeyboardDebugEventArgs
                {
                    Message = "🔍 Fn key learning started - Press Fn key on your laptop",
                    Level = Core.Models.LogLevel.Information
                });
                
                DebugMessage?.Invoke(this, "🔍 FN KEY LEARNING: Started - Press Fn key now...");
                
                // Start keyboard hook learning mode
                _keyboardHook.StartFnKeyLearning();
                
                // Wait for result with 30s timeout
                using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                using var combinedCts = CancellationTokenSource.CreateLinkedTokenSource(
                    _learningCancellation.Token, timeoutCts.Token);
                
                try
                {
                    var result = await _learningTaskSource.Task.WaitAsync(combinedCts.Token);
                    return result;
                }
                catch (OperationCanceledException) when (timeoutCts.Token.IsCancellationRequested)
                {
                    _logger.LogWarning("Fn key learning timed out after 30 seconds");
                    
                    return new FnKeyLearningResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "Learning timed out after 30 seconds",
                        LearningDuration = DateTime.UtcNow - startTime
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during Fn key learning");
                
                return new FnKeyLearningResult
                {
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    LearningDuration = DateTime.UtcNow - startTime
                };
            }
            finally
            {
                // Cleanup learning state
                StopFnKeyLearning();
            }
        }

        /// <summary>
        /// Stop Fn key learning
        /// </summary>
        private void StopFnKeyLearning()
        {
            try
            {
                _isLearningMode = false;
                _keyboardHook.StopFnKeyLearning();
                
                _learningCancellation?.Cancel();
                _learningCancellation?.Dispose();
                _learningCancellation = null;
                
                _learningTaskSource = null;
                
                _logger.LogInformation("Fn key learning stopped");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping Fn key learning");
            }
        }

        /// <summary>
        /// Handle Fn key detected event from GlobalKeyboardHook
        /// </summary>
        private void OnFnKeyDetected(int keyCode)
        {
            try
            {
                _logger.LogInformation("Fn key detected: {KeyCode} (0x{KeyCode:X2})", keyCode, keyCode);
                
                // Store learned key
                _learnedFnKey = keyCode;
                
                // Fire event
                FnKeyDetected?.Invoke(this, new FnKeyDetectedEventArgs
                {
                    VirtualKeyCode = keyCode,
                    KeyName = GetKeyName(keyCode),
                    IsLearningMode = _isLearningMode,
                    Context = new Dictionary<string, object>
                    {
                        ["Source"] = "ShortcutService",
                        ["Method"] = "OnFnKeyDetected"
                    }
                });
                
                // Complete learning task if in learning mode
                if (_isLearningMode && _learningTaskSource != null)
                {
                    var result = new FnKeyLearningResult
                    {
                        IsSuccess = true,
                        LearnedKeyCode = keyCode,
                        KeyName = GetKeyName(keyCode),
                        LearningDuration = DateTime.UtcNow - DateTime.UtcNow, // Will be calculated properly
                        Metadata = new Dictionary<string, object>
                        {
                            ["DetectionMethod"] = "GlobalKeyboardHook",
                            ["Source"] = "ShortcutService"
                        }
                    };
                    
                    _learningTaskSource.TrySetResult(result);
                }
                
                DebugMessage?.Invoke(this, $"🎯 FN KEY DETECTED: {keyCode} (0x{keyCode:X2}) - {GetKeyName(keyCode)}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling Fn key detected");
            }
        }

        /// <summary>
        /// Handle keyboard events from GlobalKeyboardHook
        /// </summary>
        private void OnKeyEvent(int keyCode, bool isKeyDown)
        {
            try
            {
                // Skip processing during learning mode (handled by hook)
                if (_isLearningMode) return;

                // Handle capture mode (3old pattern)
                if (_isCapturingShortcut)
                {
                    HandleCaptureMode(keyCode, isKeyDown);
                    return;
                }

                // TODO: Implement shortcut matching logic
                // This will be enhanced in future iterations

                _logger.LogDebug("Key event: {KeyCode} ({Direction})", keyCode, isKeyDown ? "Down" : "Up");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling key event");
            }
        }

        /// <summary>
        /// Handle key events during capture mode (3old pattern)
        /// </summary>
        private void HandleCaptureMode(int keyCode, bool isKeyDown)
        {
            try
            {
                lock (_captureStateLock)
                {
                    if (isKeyDown)
                    {
                        // Add key to pressed set
                        _pressedKeys.Add(keyCode);
                        _logger.LogDebug("🔍 CAPTURE: Key pressed - {KeyCode} (0x{KeyCode:X2})", keyCode, keyCode);
                    }
                    else
                    {
                        // Key released - trigger capture if we have keys
                        if (_pressedKeys.Count > 0)
                        {
                            // Create copy of current pressed keys
                            var capturedKeys = new HashSet<int>(_pressedKeys);

                            // Fire capture event
                            ShortcutCaptured?.Invoke(this, new ShortcutCapturedEventArgs(capturedKeys));

                            _logger.LogInformation("🎯 CAPTURE: Shortcut captured with {Count} keys", capturedKeys.Count);
                        }

                        // Remove key from pressed set
                        _pressedKeys.Remove(keyCode);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling capture mode");
            }
        }

        /// <summary>
        /// Handle debug messages from GlobalKeyboardHook
        /// </summary>
        private void OnKeyboardDebugMessage(string message)
        {
            DebugMessage?.Invoke(this, $"🔧 KEYBOARD: {message}");
        }

        /// <summary>
        /// Get key name for display
        /// </summary>
        private string GetKeyName(int keyCode)
        {
            return keyCode switch
            {
                255 => "Fn",
                0x5B => "LWin",
                0x5C => "RWin",
                0x12 => "Alt",
                0x11 => "Ctrl",
                _ => $"Key_{keyCode}"
            };
        }

        /// <summary>
        /// Register a shortcut
        /// </summary>
        public async Task<bool> RegisterShortcutAsync(string shortcutName, ShortcutConfiguration configuration)
        {
            try
            {
                if (string.IsNullOrEmpty(shortcutName))
                {
                    _logger.LogWarning("Cannot register shortcut with empty name");
                    return false;
                }

                _registeredShortcuts[shortcutName] = configuration;
                _logger.LogInformation("Registered shortcut: {ShortcutName}", shortcutName);

                DebugMessage?.Invoke(this, $"📝 SHORTCUT REGISTERED: {shortcutName}");

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering shortcut: {ShortcutName}", shortcutName);
                return false;
            }
        }

        /// <summary>
        /// Unregister a shortcut
        /// </summary>
        public async Task<bool> UnregisterShortcutAsync(string shortcutName)
        {
            try
            {
                if (_registeredShortcuts.Remove(shortcutName))
                {
                    _logger.LogInformation("Unregistered shortcut: {ShortcutName}", shortcutName);
                    DebugMessage?.Invoke(this, $"🗑️ SHORTCUT REMOVED: {shortcutName}");
                    return true;
                }

                _logger.LogWarning("Shortcut not found for removal: {ShortcutName}", shortcutName);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unregistering shortcut: {ShortcutName}", shortcutName);
                return false;
            }
        }

        /// <summary>
        /// Get all registered shortcuts
        /// </summary>
        public async Task<Dictionary<string, ShortcutConfiguration>> GetRegisteredShortcutsAsync()
        {
            return new Dictionary<string, ShortcutConfiguration>(_registeredShortcuts);
        }

        /// <summary>
        /// Parse shortcut text to configuration
        /// </summary>
        public ShortcutConfiguration ParseShortcutText(string shortcutText)
        {
            try
            {
                // Basic parsing - can be enhanced later
                var config = new ShortcutConfiguration
                {
                    DisplayText = shortcutText,
                    KeyCodes = new List<int>(), // TODO: Parse actual keys
                    IsEnabled = true
                };

                return config;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing shortcut text: {ShortcutText}", shortcutText);
                return new ShortcutConfiguration { DisplayText = shortcutText, IsEnabled = false };
            }
        }

        /// <summary>
        /// Format shortcut configuration to display text
        /// </summary>
        public string FormatShortcutText(ShortcutConfiguration configuration)
        {
            return configuration?.DisplayText ?? "Unknown";
        }

        /// <summary>
        /// Validate shortcut configuration
        /// </summary>
        public bool ValidateShortcut(ShortcutConfiguration configuration)
        {
            return configuration != null && !string.IsNullOrEmpty(configuration.DisplayText);
        }

        /// <summary>
        /// Check for shortcut conflicts
        /// </summary>
        public async Task<bool> HasShortcutConflictAsync(ShortcutConfiguration configuration)
        {
            // Basic implementation - can be enhanced
            return false;
        }

        /// <summary>
        /// Health check for service
        /// </summary>
        public async Task<ServiceHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var startTime = DateTime.UtcNow;

                var isHealthy = _isRunning && !_isDisposed;

                return new ServiceHealthResult
                {
                    ServiceName = "ShortcutService",
                    Status = isHealthy ? HealthStatus.Healthy : HealthStatus.Unhealthy,
                    Description = isHealthy ? "Service running normally" : "Service not running or disposed",
                    ResponseTime = DateTime.UtcNow - startTime,
                    Details = new Dictionary<string, object>
                    {
                        ["IsRunning"] = _isRunning,
                        ["IsDisposed"] = _isDisposed,
                        ["IsLearningMode"] = _isLearningMode,
                        ["LearnedFnKey"] = _learnedFnKey,
                        ["RegisteredShortcuts"] = _registeredShortcuts.Count
                    }
                };
            }
            catch (Exception ex)
            {
                return new ServiceHealthResult
                {
                    ServiceName = "ShortcutService",
                    Status = HealthStatus.Unhealthy,
                    Description = ex.Message
                };
            }
        }

        /// <summary>
        /// Dispose resources
        /// </summary>
        public void Dispose()
        {
            if (!_isDisposed)
            {
                try
                {
                    StopAsync().Wait(1000);
                    _keyboardHook?.Dispose();
                    _learningCancellation?.Dispose();

                    _isDisposed = true;
                    _logger.LogInformation("ShortcutService disposed");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error disposing ShortcutService");
                }
            }
        }

        #region Shortcut Processing Control (3old pattern)

        /// <summary>
        /// Pause shortcut processing for capture mode (3old pattern)
        /// </summary>
        public async Task PauseShortcutProcessingAsync(string reason)
        {
            try
            {
                _logger.LogInformation("🔒 Pausing shortcut processing: {Reason}", reason);

                lock (_captureStateLock)
                {
                    _isCapturingShortcut = true;
                    _pressedKeys.Clear();
                }

                DebugMessage?.Invoke(this, $"🔒 Shortcut processing paused: {reason}");

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error pausing shortcut processing");
            }
        }

        /// <summary>
        /// Resume shortcut processing after capture mode (3old pattern)
        /// </summary>
        public async Task ResumeShortcutProcessingAsync(string reason)
        {
            try
            {
                _logger.LogInformation("🔓 Resuming shortcut processing: {Reason}", reason);

                lock (_captureStateLock)
                {
                    _isCapturingShortcut = false;
                    _pressedKeys.Clear();
                }

                DebugMessage?.Invoke(this, $"🔓 Shortcut processing resumed: {reason}");

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resuming shortcut processing");
            }
        }

        #endregion
    }
}
